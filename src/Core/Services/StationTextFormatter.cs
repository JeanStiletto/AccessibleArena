using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AccessibleArena.Core.Models;
using AccessibleArena.Core.Utils;
using static AccessibleArena.Core.Utils.ReflectionUtils;

namespace AccessibleArena.Core.Services
{
    /// <summary>
    /// Builds the rules text of cards with Station (Spacecraft, Planets). The game shows one
    /// stripe per level below the Station keyword: charge requirement, power/toughness if the
    /// card becomes a creature there, and the granted abilities, dimmed while not active
    /// (AbilityTextData.FormatStationGrantedAbilities). The plain ability list loses all of that.
    /// </summary>
    public static class StationTextFormatter
    {
        private const uint StationAbilityId = 373;
        private const string StationLevelSubCategory = "StationIntrinsicLevel";

        /// <summary>One Station level with the abilities it grants.</summary>
        public class Level
        {
            public string Requirement;    // "8+"
            public string PowerToughness; // "6/7", null when the level does not make a creature
            public List<(uint id, string text)> Abilities = new List<(uint id, string text)>();
        }

        private sealed class AbilityHandles
        {
            public PropertyInfo Id;
            public PropertyInfo SubCategory;
            public PropertyInfo LevelRequirement;
            public PropertyInfo Power;
            public PropertyInfo Toughness;
            public PropertyInfo HiddenAbilities;
            public FieldInfo DefinedValue; // StringBackedInt.DefinedValue, null when there is no value
        }

        private static readonly ReflectionCache<AbilityHandles> _abilityCache = new ReflectionCache<AbilityHandles>(
            builder: t =>
            {
                var h = new AbilityHandles
                {
                    Id = t.GetProperty("Id", PublicInstance),
                    SubCategory = t.GetProperty("SubCategory", PublicInstance),
                    LevelRequirement = t.GetProperty("LevelRequirement", PublicInstance),
                    Power = t.GetProperty("Power", PublicInstance),
                    Toughness = t.GetProperty("Toughness", PublicInstance),
                    HiddenAbilities = t.GetProperty("HiddenAbilities", PublicInstance),
                };
                h.DefinedValue = h.Power?.PropertyType.GetField("DefinedValue", PublicInstance);
                return h;
            },
            validator: h => h.Id != null && h.SubCategory != null && h.LevelRequirement != null
                && h.Power != null && h.Toughness != null && h.HiddenAbilities != null && h.DefinedValue != null,
            logTag: "Station",
            logSubject: "AbilityPrintingData");

        /// <summary>
        /// Rules lines with the Station levels written out, or the given lines unchanged for
        /// cards without Station levels.
        /// </summary>
        /// <param name="lines">The card's current abilities with their texts.</param>
        /// <param name="intrinsicAbilities">Ability list that holds the level definitions.</param>
        /// <param name="onBattlefield">Only there can a level be inactive.</param>
        /// <param name="getText">Text lookup for abilities the card does not currently have.</param>
        internal static List<string> Format(List<(uint id, string text)> lines, IEnumerable intrinsicAbilities,
            bool onBattlefield, Func<object, uint, string> getText)
        {
            if (intrinsicAbilities != null && lines.Any(l => l.id == StationAbilityId))
            {
                try
                {
                    var levels = ReadLevels(lines, intrinsicAbilities, getText);
                    if (levels.Count > 0)
                        return BuildLines(lines, levels, onBattlefield, Strings.StationLevel, Strings.StationLevelInactive);
                }
                catch (Exception ex)
                {
                    Log.Warn("Station", $"Could not read Station levels: {ex.Message}");
                }
            }
            return lines.Select(l => l.text).ToList();
        }

        private static List<Level> ReadLevels(List<(uint id, string text)> lines, IEnumerable abilities,
            Func<object, uint, string> getText)
        {
            var levels = new List<Level>();
            foreach (var ability in abilities)
            {
                if (ability == null || !_abilityCache.EnsureInitialized(ability.GetType())) continue;
                var h = _abilityCache.Handles;
                if (h.SubCategory.GetValue(ability)?.ToString() != StationLevelSubCategory) continue;

                var level = new Level { Requirement = h.LevelRequirement.GetValue(ability) as string };

                object power = h.Power.GetValue(ability);
                object toughness = h.Toughness.GetValue(ability);
                if (h.DefinedValue.GetValue(power) is int p && h.DefinedValue.GetValue(toughness) is int t && t > 0)
                    level.PowerToughness = $"{p}/{t}";

                if (h.HiddenAbilities.GetValue(ability) is IEnumerable granted)
                {
                    foreach (var grantedAbility in granted)
                    {
                        if (grantedAbility == null) continue;
                        uint id = (uint)h.Id.GetValue(grantedAbility);
                        string text = lines.Find(l => l.id == id).text ?? getText(grantedAbility, id);
                        if (!string.IsNullOrEmpty(text))
                            level.Abilities.Add((id, text));
                    }
                }
                levels.Add(level);
            }
            return levels;
        }

        /// <summary>
        /// Moves every granted ability out of the plain list into its level, placed after Station.
        /// A level is active when the card currently has its first granted ability, which is the
        /// rule the game dims its stripes by.
        /// </summary>
        public static List<string> BuildLines(List<(uint id, string text)> lines, List<Level> levels, bool onBattlefield,
            Func<string, string> formatRequirement, string inactiveText)
        {
            var rest = new List<(uint id, string text)>(lines);
            var levelLines = new List<string>();
            foreach (var level in levels)
            {
                bool active = !onBattlefield;
                for (int i = 0; i < level.Abilities.Count; i++)
                {
                    int index = rest.FindIndex(l => l.id == level.Abilities[i].id);
                    if (index < 0) continue;
                    rest.RemoveAt(index);
                    if (i == 0) active = true;
                }

                string header = formatRequirement((level.Requirement ?? "").Replace("+", ""));
                if (level.PowerToughness != null) header += $", {level.PowerToughness}";
                if (!active) header += $", {inactiveText}";
                string effects = JoinAbilities(level.Abilities.Select(a => a.text));
                levelLines.Add(EndSentence(effects.Length > 0 ? $"{header}: {effects}" : header));
            }

            var result = new List<string>();
            foreach (var (id, text) in rest)
            {
                if (id != StationAbilityId)
                {
                    result.Add(text);
                    continue;
                }
                result.Add(EndSentence(text));
                result.AddRange(levelLines);
            }
            return result;
        }

        /// <summary>Keywords are separated by commas, full sentences just follow each other.</summary>
        private static string JoinAbilities(IEnumerable<string> texts)
        {
            string joined = "";
            foreach (var text in texts)
            {
                if (joined.Length > 0) joined += EndsSentence(joined) ? " " : ", ";
                joined += text.Trim();
            }
            return joined;
        }

        private static bool EndsSentence(string text) =>
            text.Length > 0 && ".!?)。）\"”“»".IndexOf(text[text.Length - 1]) >= 0;

        private static string EndSentence(string text) => EndsSentence(text) ? text : text + ".";
    }
}
