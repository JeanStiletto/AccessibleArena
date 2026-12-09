using System;
using System.Reflection;
using UnityEngine;
using TMPro;
using AccessibleArena.Core.Utils;
using static AccessibleArena.Core.Utils.ReflectionUtils;

namespace AccessibleArena.Core.Services
{
    public static partial class UITextExtractor
    {
        // Cached reflection for Localize component text extraction. The Localize type itself
        // is needed at match sites (component type check), so it's tracked alongside the cache.
        private sealed class LocalizeHandles
        {
            public FieldInfo TextTarget;
            public FieldInfo SerializedCmp;
            public FieldInfo LocKey;
        }

        private static Type _localizeType;
        private static readonly ReflectionCache<LocalizeHandles> _localizeCache = new ReflectionCache<LocalizeHandles>(
            builder: t =>
            {
                var h = new LocalizeHandles { TextTarget = t.GetField("TextTarget", PublicInstance) };
                if (h.TextTarget != null)
                {
                    var targetType = h.TextTarget.FieldType;
                    h.SerializedCmp = targetType.GetField("serializedCmp", PublicInstance);
                    h.LocKey = targetType.GetField("locKey", PublicInstance);
                }
                return h;
            },
            validator: h => h.TextTarget != null,
            logTag: "UITextExtractor",
            logSubject: "Localize");

        /// <summary>
        /// Tries to read localized text from Localize components (Wotc.Mtga.Loc.Localize).
        /// Two strategies: (1) read TMP_Text.text from serializedCmp on inactive children that
        /// GetComponentInChildren(false) misses, (2) resolve the locKey directly via the game's
        /// loc provider when the TMP_Text is empty or null (e.g. icon-only buttons with a
        /// Localize component that hasn't fired DoLocalize yet).
        /// </summary>
        private static string TryGetLocalizeText(GameObject gameObject)
            => TryGetLocalizeTextExcluding(gameObject, null);

        /// <summary>
        /// Same as <see cref="TryGetLocalizeText"/> but skips any Localize component inside
        /// <paramref name="excludeSubtree"/>. Used to look up a sibling label while ignoring
        /// a wrapped widget's own Localize (e.g., an input field's placeholder).
        /// </summary>
        private static string TryGetLocalizeTextExcluding(GameObject gameObject, GameObject excludeSubtree)
        {
            if (gameObject == null) return null;

            if (_localizeType == null)
                _localizeType = FindType("Wotc.Mtga.Loc.Localize");
            if (_localizeType == null) return null;

            if (!_localizeCache.EnsureInitialized(_localizeType)) return null;
            var h = _localizeCache.Handles;

            Transform excludeRoot = excludeSubtree != null ? excludeSubtree.transform : null;

            // Search element and children (including inactive) for Localize components
            var behaviours = gameObject.GetComponentsInChildren<MonoBehaviour>(true);
            foreach (var mb in behaviours)
            {
                if (mb == null || mb.GetType() != _localizeType)
                    continue;

                if (excludeRoot != null && mb.transform.IsChildOf(excludeRoot))
                    continue;

                var textTarget = h.TextTarget.GetValue(mb);
                if (textTarget == null)
                    continue;

                // Strategy 1: read TMP_Text.text directly (works when Localize has already run)
                if (h.SerializedCmp != null)
                {
                    var cmp = h.SerializedCmp.GetValue(textTarget) as TMP_Text;
                    if (cmp != null)
                    {
                        string text = CleanText(cmp.text);
                        if (!string.IsNullOrWhiteSpace(text))
                            return text;
                    }
                }

                // Strategy 2: resolve locKey via ActiveLocProvider (works even if TMP_Text
                // is inactive/empty or DoLocalize hasn't fired yet)
                if (h.LocKey != null)
                {
                    string locKey = h.LocKey.GetValue(textTarget) as string;
                    if (!string.IsNullOrEmpty(locKey))
                    {
                        string resolved = ResolveLocKey(locKey);
                        if (!string.IsNullOrEmpty(resolved))
                            return resolved;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Text of the Localize components under <paramref name="gameObject"/> (inactive ones
        /// included), resolved from their loc keys rather than read from the TMP text. For views
        /// the game built but never showed: Localize only writes the translation on enable, so
        /// the TMP text still holds the prefab's English placeholder (a SocialV2 folder row inside
        /// a collapsed folder read "Create Challenge" in a German client). Null when no key resolves.
        /// </summary>
        public static string GetTextFromLocKeys(GameObject gameObject)
        {
            if (gameObject == null) return null;
            if (_localizeType == null)
                _localizeType = FindType("Wotc.Mtga.Loc.Localize");
            if (_localizeType == null || !_localizeCache.EnsureInitialized(_localizeType)) return null;
            var h = _localizeCache.Handles;
            if (h.LocKey == null) return null;

            var parts = new System.Collections.Generic.List<string>();
            foreach (var mb in gameObject.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb.GetType() != _localizeType) continue;
                var textTarget = h.TextTarget.GetValue(mb);
                string locKey = textTarget != null ? h.LocKey.GetValue(textTarget) as string : null;
                if (string.IsNullOrEmpty(locKey)) continue;
                string text = CleanText(ResolveLocKey(locKey));
                if (!string.IsNullOrEmpty(text)) parts.Add(text);
            }
            return parts.Count > 0 ? string.Join(" ", parts) : null;
        }

        // Cached reflection for Languages.ActiveLocProvider.GetLocalizedText(string, params (string,string)[])
        private sealed class LanguagesHandles
        {
            public FieldInfo ActiveLocProvider;    // public static field on Languages
            public MethodInfo GetLocalizedText;    // instance method on provider's field type
        }

        private static Type _languagesType;
        private static bool _languagesTypeSearched;

        private static readonly ReflectionCache<LanguagesHandles> _languagesCache = new ReflectionCache<LanguagesHandles>(
            builder: t =>
            {
                var h = new LanguagesHandles
                {
                    ActiveLocProvider = t.GetField("ActiveLocProvider", BindingFlags.Public | BindingFlags.Static),
                };
                if (h.ActiveLocProvider != null)
                {
                    h.GetLocalizedText = h.ActiveLocProvider.FieldType.GetMethod("GetLocalizedText",
                        new[] { typeof(string), typeof(ValueTuple<string, string>[]) });
                }
                return h;
            },
            validator: h => h.ActiveLocProvider != null && h.GetLocalizedText != null,
            logTag: "UITextExtractor",
            logSubject: "Languages");

        /// <summary>
        /// Resolves a localization key via Languages.ActiveLocProvider.GetLocalizedText().
        /// Returns null if the key can't be resolved or resolves to itself.
        /// </summary>
        public static string ResolveLocKey(string locKey)
            => ApplyTemporaryLocFix(locKey, ResolveLocKey(locKey, Array.Empty<ValueTuple<string, string>>()));

        // ------------------------------------------------------------------------------------
        // TEMPORARY EXCEPTIONS - game keys Wizards shipped without translations.
        // Each entry: game loc key -> (the English text the game returns in every language,
        // the mod's own translation). The mod's text is used only while the game still returns
        // that English text, so an entry switches itself off once Wizards translates the key.
        // Remove an entry when the game's own translation has arrived (check the deDE column of
        // Downloads/Raw/Raw_ClientLocalization_*.mtga, table Loc).
        // ------------------------------------------------------------------------------------
        private static readonly System.Collections.Generic.Dictionary<string, (string English, Func<string> ModText)> TemporaryLocFixes =
            new System.Collections.Generic.Dictionary<string, (string, Func<string>)>
        {
            // 2026.66: SocialV2 blade button, "Create Challenge" in every language.
            { "Social/Friends/UI/Headers/CreateChallenge", ("Create Challenge", () => Models.Strings.TempFixCreateChallenge) },
        };

        private static string ApplyTemporaryLocFix(string locKey, string resolved)
        {
            if (resolved == null || !TemporaryLocFixes.TryGetValue(locKey, out var fix)) return resolved;
            return resolved == fix.English ? fix.ModText() : resolved;
        }

        /// <summary>
        /// Resolves a localization key with named parameters (the game's
        /// <c>MTGALocalizedString.Parameters</c> equivalent), e.g.
        /// <c>ResolveLocKey("MainNav/EventsPage/WinsStringPlural", ("quantity", "3"))</c>.
        /// Returns null if the key can't be resolved or resolves to itself.
        /// </summary>
        public static string ResolveLocKey(string locKey, params ValueTuple<string, string>[] args)
        {
            if (string.IsNullOrEmpty(locKey)) return null;
            if (!_languagesTypeSearched)
            {
                _languagesTypeSearched = true;
                _languagesType = FindType("Wotc.Mtga.Loc.Languages");
            }
            if (_languagesType == null) return null;
            if (!_languagesCache.EnsureInitialized(_languagesType)) return null;
            var h = _languagesCache.Handles;

            try
            {
                var locProvider = h.ActiveLocProvider.GetValue(null);
                if (locProvider == null) return null;

                string result = h.GetLocalizedText.Invoke(locProvider,
                    new object[] { locKey, args ?? Array.Empty<ValueTuple<string, string>>() }) as string;

                // Localization returns the key itself if not found
                if (string.IsNullOrEmpty(result) || result == locKey)
                    return null;

                return CleanText(result);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Gets a localized set name from the game's localization system.
        /// Uses the key pattern "General/Sets/{setCode}".
        /// </summary>
        private static string GetLocalizedSetName(string setCode)
        {
            return ResolveLocKey("General/Sets/" + setCode);
        }

        /// <summary>
        /// Maps a set code to a human-readable set name.
        /// Tries the game's localization system first (supports all languages),
        /// then falls back to the set code itself.
        /// </summary>
        public static string MapSetCodeToName(string setCode)
        {
            // Try the game's localization system: "General/Sets/{setCode}"
            var localized = GetLocalizedSetName(setCode);
            if (localized != null)
                return localized;

            // If no localization found, return the set code itself
            return setCode;
        }
    }
}
