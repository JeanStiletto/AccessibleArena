using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using MelonLoader;
using AccessibleArena.Core.Utils;
using AccessibleArena.Core.Interfaces;
using AccessibleArena.Core.Models;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using static AccessibleArena.Core.Utils.ReflectionUtils;

namespace AccessibleArena.Core.Services
{
    /// <summary>
    /// Unified navigator for all HotHighlight-based navigation.
    /// Replaces TargetNavigator, HighlightNavigator, and DiscardNavigator.
    ///
    /// Key insight: The game correctly manages HotHighlight to show only what's
    /// relevant in the current context. We detect "selection mode" (discard, etc.)
    /// by checking for Submit buttons with counts, and use a plain single click instead
    /// of the play click for hand cards in that mode.
    ///
    /// Cost payments made while casting (ward, additional costs) show neither a counted
    /// button nor a HotHighlight, so for those we ask the game's active workflow directly
    /// which cards it would accept a click on — see GetPaymentClickTargets.
    ///
    /// - Hand cards in selection mode = single-click to toggle selection
    /// - Hand cards normally = double-click to play (see UIActivator.PlayCard)
    /// - Battlefield/Stack cards with HotHighlight = valid targets (single-click)
    /// - Player portraits with HotHighlight = player targets (single-click)
    /// </summary>
    public class HotHighlightNavigator
    {
        private readonly IAnnouncementService _announcer;
        private readonly ZoneNavigator _zoneNavigator;
        private BattlefieldNavigator _battlefieldNavigator;

        // Reports whether PlayerPortraitNavigator currently holds the player info zone (V).
        // That zone only moves EventSystem focus onto a portrait button, it does not change
        // ZoneNavigator ownership, so Enter must be handed back to it explicitly.
        private Func<bool> _playerInfoZoneCheck;

        private List<HighlightedItem> _items = new List<HighlightedItem>();

        // Text of the primary button Tab last stopped on ("" when there was none), null when Tab
        // stopped elsewhere. Only the current choice while this navigator still owns the zone
        // (ZoneNavigator.CurrentZoneOwner).
        private string _heardPrimaryButton;
        private int _currentIndex = -1;
        private int _opponentIndex = -1;
        private bool _isActive;
        private bool _wasInSelectionMode;
        private bool _snapshotValid;

        // Track last zone/row to detect zone changes on Tab
        private string _lastItemZone;

        // Track prompt button text to announce when meaningful choices appear
        private string _lastPromptButtonText;

        // The payment step the game offers no automatic payment for, while it is on screen
        private object _unpaidWorkflow;

        // Prompt instruction last spoken by the button monitor or the selection-mode entry,
        // so the other one does not repeat it. Cleared when the prompt buttons go away.
        private string _lastSpokenInstruction;

        // Time of the last prompt announcement, so PriorityAnnouncer can stay silent when a
        // prompt just told the user they can act. Large negative = "never announced yet".
        private float _lastPromptAnnounceTime = -100f;

        /// <summary>Seconds since the last prompt-button announcement (large if none yet).</summary>
        public float TimeSinceLastPromptAnnounce => UnityEngine.Time.time - _lastPromptAnnounceTime;

        // Default primary-button text seen at start of the current combat phase
        // (e.g. "All Attack" / "Alle greifen an"). Used to suppress re-announcing the
        // default when the user deselects the last attacker/blocker, which would
        // otherwise sound like an action the user took.
        private string _combatPhaseDefaultButtonText;

        // Selection mode detection (discard, choose cards to exile, etc.)
        // Matches any number in button text: "Submit 2", "2 abwerfen", "0 bestätigen"
        private static readonly Regex ButtonNumberPattern = new Regex(@"(\d+)", RegexOptions.IgnoreCase);

        // Cost-payment click targets (see GetPaymentClickTargets). Frame-cached because
        // each entry costs a reflected CanClick call into the game's active workflow.
        private readonly List<GameObject> _paymentTargets = new List<GameObject>();
        private int _paymentTargetsFrame = -1;

        // Previous DIAG counts - only log when changed
        private int _lastDiagHandHighlighted = -1;
        private int _lastDiagBattlefieldHighlighted = -1;
        private int _lastDiscoveryCount = -1;

        // Avatar targeting reflection cache
        private sealed class AvatarViewHandles
        {
            public FieldInfo HighlightSystem;  // DuelScene_AvatarView._highlightSystem
            public PropertyInfo IsLocalPlayer; // DuelScene_AvatarView.IsLocalPlayer
            public FieldInfo PortraitButton;   // DuelScene_AvatarView.PortraitButton
        }

        private sealed class HighlightSystemHandles
        {
            public FieldInfo CurrentHighlight; // HighlightSystem._currentHighlightType
        }

        private static Type _avatarViewType;
        private static bool _avatarReflectionInitialized;

        private static readonly ReflectionCache<AvatarViewHandles> _avatarCache = new ReflectionCache<AvatarViewHandles>(
            builder: t => new AvatarViewHandles
            {
                HighlightSystem = t.GetField("_highlightSystem", PrivateInstance),
                IsLocalPlayer = t.GetProperty("IsLocalPlayer", PublicInstance),
                PortraitButton = t.GetField("PortraitButton", PrivateInstance),
            },
            validator: h => h.HighlightSystem != null && h.IsLocalPlayer != null && h.PortraitButton != null,
            logTag: "HotHighlightNavigator",
            logSubject: "DuelScene_AvatarView");

        private static readonly ReflectionCache<HighlightSystemHandles> _highlightSystemCache = new ReflectionCache<HighlightSystemHandles>(
            builder: t => new HighlightSystemHandles
            {
                CurrentHighlight = t.GetField("_currentHighlightType", PrivateInstance),
            },
            validator: h => h.CurrentHighlight != null,
            logTag: "HotHighlightNavigator",
            logSubject: "HighlightSystem");

        // Cached avatar view references (only 2 per duel: local + opponent)
        private readonly List<MonoBehaviour> _cachedAvatarViews = new List<MonoBehaviour>();

        public bool IsActive => _isActive;
        public int ItemCount => _items.Count;
        public HighlightedItem CurrentItem =>
            (_currentIndex >= 0 && _currentIndex < _items.Count)
                ? _items[_currentIndex]
                : null;

        /// <summary>
        /// Returns true if any battlefield/stack targets are highlighted.
        /// Used by other systems that need to know if targeting is active.
        /// </summary>
        public bool HasTargetsHighlighted => _items.Any(i =>
            i.Zone == "Battlefield" || i.Zone == "Stack" || i.IsPlayer);

        /// <summary>
        /// Returns true if hand cards are highlighted (playable).
        /// </summary>
        public bool HasPlayableHighlighted => _items.Any(i => i.Zone == "Hand");

        /// <summary>
        /// True while the game is asking for targets or a selection. Enter on a player then means
        /// "target this player" and nothing else, so callers must not fall back to emotes or mute.
        /// Reflects the last discovery, so refresh highlights before relying on it.
        /// </summary>
        public bool IsChoosingTargets => _isActive && (IsAnySelectionActive() || HasTargetsHighlighted);

        public HotHighlightNavigator(IAnnouncementService announcer, ZoneNavigator zoneNavigator)
        {
            _announcer = announcer;
            _zoneNavigator = zoneNavigator;
        }

        public void SetBattlefieldNavigator(BattlefieldNavigator battlefieldNavigator)
        {
            _battlefieldNavigator = battlefieldNavigator;
        }

        /// <summary>
        /// Registers the check that tells this navigator when the player info zone (V) is open,
        /// so Enter is left to PlayerPortraitNavigator instead of being consumed here.
        /// </summary>
        public void SetPlayerInfoZoneCheck(Func<bool> check)
        {
            _playerInfoZoneCheck = check;
        }

        public void Activate()
        {
            _isActive = true;
            Log.Msg("HotHighlightNavigator", "Activated");
        }

        public void Deactivate()
        {
            _isActive = false;
            _heardPrimaryButton = null;
            _wasInSelectionMode = false;
            _lastSpokenInstruction = null;
            _snapshotValid = false;
            _items.Clear();
            _currentIndex = -1;
            _opponentIndex = -1;
            _lastItemZone = null;
            _lastPromptButtonText = null;
            _unpaidWorkflow = null;
            _combatPhaseDefaultButtonText = null;
            _cachedAvatarViews.Clear();
            PhaseSkipGuard.Reset();
            Log.Msg("HotHighlightNavigator", "Deactivated");
        }

        /// <summary>
        /// Clears any stale highlight state without deactivating.
        /// Called when user navigates to a zone using shortcuts (C/G/X/S).
        /// </summary>
        public void ClearState()
        {
            if (_items.Count > 0)
            {
                Log.Msg("HotHighlightNavigator", "Clearing state due to zone navigation");
                _items.Clear();
                _currentIndex = -1;
                _opponentIndex = -1;
                _lastItemZone = null;
                _snapshotValid = false;
            }
        }

        /// <summary>
        /// Handles Tab/Enter/Backspace input for highlight navigation.
        /// Returns true if input was consumed.
        /// </summary>
        public bool HandleInput()
        {
            if (!_isActive) return false;

            // Ctrl+Tab / Ctrl+Shift+Tab - cycle through opponent targets only
            if (KeyInput.GetKeyDown(KeyCode.Tab) &&
                (KeyInput.GetKey(KeyCode.LeftControl) || KeyInput.GetKey(KeyCode.RightControl)))
            {
                bool shift = KeyInput.GetKey(KeyCode.LeftShift) || KeyInput.GetKey(KeyCode.RightShift);
                _heardPrimaryButton = null;
                RefreshOrRebuildHighlights();

                var opponentItems = new List<int>();
                for (int i = 0; i < _items.Count; i++)
                {
                    if (_items[i].IsOpponent)
                        opponentItems.Add(i);
                }

                if (opponentItems.Count == 0)
                    return true; // No opponent targets, consume input silently

                // Cycle forward or backward through opponent items
                if (shift)
                {
                    _opponentIndex--;
                    if (_opponentIndex < 0)
                        _opponentIndex = opponentItems.Count - 1;
                }
                else
                {
                    _opponentIndex++;
                    if (_opponentIndex >= opponentItems.Count)
                        _opponentIndex = 0;
                }

                _currentIndex = opponentItems[_opponentIndex];
                AnnounceCurrentItem();
                return true;
            }

            // Tab - cycle through highlighted items
            if (KeyInput.GetKeyDown(KeyCode.Tab))
            {
                bool shift = KeyInput.GetKey(KeyCode.LeftShift) || KeyInput.GetKey(KeyCode.RightShift);

                _heardPrimaryButton = null;
                RefreshOrRebuildHighlights();

                if (_items.Count == 0)
                {
                    // Check if there's a primary button to show game state (Pass, Resolve, Next, etc.)
                    // The button is the focus now: take ownership like the other Tab stops, but
                    // stay in the zone, so the arrow keys go on where the player was
                    AnnouncePrimaryButton();
                    _zoneNavigator.SetCurrentZone(_zoneNavigator.CurrentZone, "HotHighlightNavigator");
                    AccessibleArenaMod.Instance?.CardNavigator?.Deactivate();
                    return true;
                }

                // Cycle through items
                if (shift)
                {
                    _currentIndex--;
                    if (_currentIndex < 0)
                        _currentIndex = _items.Count - 1;
                }
                else
                {
                    _currentIndex = (_currentIndex + 1) % _items.Count;
                }

                AnnounceCurrentItem();
                return true;
            }

            // Enter - activate current item (only if we still have zone ownership)
            if (KeyInput.GetKeyDown(KeyCode.Return) || KeyInput.GetKeyDown(KeyCode.KeypadEnter))
            {
                // The player info zone (V) owns Enter while it is open - PlayerPortraitNavigator
                // decides between targeting that player, the emote wheel and the mute toggle.
                // Entering that zone does not change ZoneNavigator ownership, so without this the
                // selection-mode shortcut below would keep clicking whichever battlefield card the
                // user was parked on before pressing V, silently targeting the wrong thing.
                if (_playerInfoZoneCheck != null && _playerInfoZoneCheck())
                    return false;

                // Tab stopped on the primary button: Enter presses it, like any other Tab stop.
                // If the game changed the button meanwhile, read the new one instead. The button
                // keeps the focus afterwards, so a second Enter never reaches the hand.
                if (_heardPrimaryButton != null && _zoneNavigator.CurrentZoneOwner == ZoneOwner.HighlightNavigator)
                {
                    string buttonText = GetPrimaryButtonText();
                    if (string.IsNullOrEmpty(buttonText) || buttonText != _heardPrimaryButton || !PressPrimaryButton())
                        AnnouncePrimaryButton();
                    return true;
                }

                // Ctrl+Enter is the stack-selection shortcut owned by BattlefieldNavigator.
                // Don't intercept it here, even if the primary button has a count (e.g. "3 Angreifer"
                // during Declare Attackers makes IsSelectionModeActive return true).
                bool ctrl = KeyInput.GetKey(KeyCode.LeftControl) || KeyInput.GetKey(KeyCode.RightControl);

                // In selection mode, handle Enter even if BattlefieldNavigator has zone ownership.
                // Tab navigates to battlefield cards which delegates to BattlefieldNavigator (Left/Right work),
                // but Enter should toggle selection rather than doing a regular click.
                var submitInfo = (!ctrl && IsSelectionModeActive()) ? GetSubmitButtonInfo() : null;
                if (submitInfo != null && _zoneNavigator.CurrentZoneOwner == ZoneOwner.BattlefieldNavigator
                    && _battlefieldNavigator != null)
                {
                    var card = _battlefieldNavigator.GetCurrentCard();
                    if (card != null)
                    {
                        int preClickCount = submitInfo.Value.count;
                        string cardName = CardDetector.GetCardName(card) ?? card.name;
                        bool wasSelected = IsCardSelected(card);
                        Log.Msg("HotHighlightNavigator", $"Toggling battlefield selection: {cardName} on {card.name} (was selected: {wasSelected}, preCount: {preClickCount})");
                        var result = ClickBattlefieldCard(card);
                        // Game may reshuffle stack membership in response to selection — invalidate
                        // BattlefieldNavigator's cached row layout and stack-size index.
                        _battlefieldNavigator?.MarkDirty();
                        if (result.Success)
                            MelonCoroutines.Start(AnnounceSelectionToggleDelayed(cardName, wasSelected, preClickCount, card.name));
                        else
                            _announcer.Announce(Strings.CouldNotSelect(cardName), AnnouncementPriority.High);
                        return true;
                    }
                }

                // Check if we still have zone ownership - user may have navigated away
                // using zone shortcuts (C, G, X, S) or battlefield shortcuts (A, B, R)
                if (_zoneNavigator.CurrentZoneOwner != ZoneOwner.HighlightNavigator)
                {
                    // We lost ownership - clear stale state and let other handlers process Enter
                    if (_items.Count > 0)
                    {
                        Log.Msg("HotHighlightNavigator", $"Clearing stale state - zone owner is {_zoneNavigator.CurrentZoneOwner}");
                        _items.Clear();
                        _currentIndex = -1;
                        _opponentIndex = -1;
                        _snapshotValid = false;
                    }
                    return false;
                }

                if (_currentIndex >= 0 && _currentIndex < _items.Count)
                {
                    ActivateCurrentItem();
                    return true;
                }
                return false; // Let other handlers deal with Enter
            }

            // Space - click primary button when no highlights are available,
            // or when in selection mode (to submit the selection/discard).
            if (KeyInput.GetKeyDown(KeyCode.Space))
            {
                if (_items.Count == 0 || IsSelectionModeActive())
                {
                    if (PressPrimaryButton())
                        return true;
                }
            }

            // Backspace - undo/cancel during mana payment or auto-tap mode
            if (KeyInput.GetKeyDown(KeyCode.Backspace))
            {
                // 1. Try UndoButton (undo a specific mana tap)
                var undoButton = FindUndoButton();
                if (undoButton != null)
                {
                    Log.Msg("HotHighlightNavigator", "Backspace - clicking UndoButton");
                    UIActivator.SimulatePointerClick(undoButton);
                    _announcer.Announce(Strings.SpellCancelled, AnnouncementPriority.Normal);
                    return true;
                }

                // 2. Try secondary button (Cancel in dual-button layout)
                var secondaryButton = FindSecondaryButton();
                if (secondaryButton != null && IsButtonVisible(secondaryButton))
                {
                    string text = GetButtonTextWithMana(secondaryButton);
                    Log.Msg("HotHighlightNavigator", $"Backspace - clicking secondary button: {text}");
                    UIActivator.SimulatePointerClick(secondaryButton);
                    _announcer.Announce(text ?? Strings.SpellCancelled, AnnouncementPriority.Normal);
                    return true;
                }

                // 3. No highlights and only primary button = Cancel (e.g. 0 lands to pay).
                // At a payment step without automatic payment that button is always Cancel.
                if (_items.Count == 0 || _unpaidWorkflow != null)
                {
                    var primaryButton = FindPrimaryButton();
                    if (primaryButton != null && IsButtonVisible(primaryButton))
                    {
                        string text = GetButtonTextWithMana(primaryButton);
                        Log.Msg("HotHighlightNavigator", $"Backspace - clicking sole primary button: {text}");
                        UIActivator.SimulatePointerClick(primaryButton);
                        _announcer.Announce(text ?? Strings.SpellCancelled, AnnouncementPriority.Normal);
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Reads out the primary prompt button (Pass, Resolve, Next, ...), or that there is nothing
        /// to do, and remembers it as the current Tab stop.
        /// </summary>
        private void AnnouncePrimaryButton()
        {
            _heardPrimaryButton = GetPrimaryButtonText() ?? "";
            _announcer.Announce(_heardPrimaryButton.Length > 0 ? _heardPrimaryButton : Strings.NoPlayableCards,
                AnnouncementPriority.High);
        }

        /// <summary>
        /// Clicks the primary prompt button (Space, or Enter after Tab read it out). Returns false
        /// when there is none.
        /// </summary>
        private bool PressPrimaryButton()
        {
            // Ask the guard directly: SimulatePointerClick bypasses the
            // KeyboardManager/EventSystem hooks, and the GetKeyDown-level hook
            // this path once relied on was removed in the v1.6 input port.
            if (PhaseSkipGuard.ShouldBlock())
                return true;

            var primaryButton = FindPrimaryButton();
            if (primaryButton == null) return false;

            string buttonText = GetPrimaryButtonText();
            Log.Msg("HotHighlightNavigator", $"Clicking primary button: {buttonText}");
            UIActivator.SimulatePointerClick(primaryButton);
            _announcer.Announce(buttonText, AnnouncementPriority.Normal);
            // Invalidate snapshot so next selection phase gets a full rebuild
            // (e.g. discard → untap lands are completely different contexts)
            _snapshotValid = false;
            return true;
        }

        /// <summary>
        /// Decides whether to do a full rebuild or stable refresh of highlights.
        /// Full rebuild on first discovery, selection mode change, or after invalidation.
        /// Stable refresh preserves Tab order when cards move due to selection animations.
        /// </summary>
        private void RefreshOrRebuildHighlights()
        {
            bool selectionMode = IsAnySelectionActive();
            bool modeChanged = (selectionMode != _wasInSelectionMode);

            if (_items.Count == 0 || !_snapshotValid || modeChanged)
            {
                DiscoverAllHighlights();
            }
            else
            {
                RefreshHighlightsStable();
            }
        }

        /// <summary>
        /// Scans the scene for all currently highlighted objects (cards, avatars, selected).
        /// Returns a dictionary keyed by instance ID. Does not modify _items.
        /// Shared scanning logic used by both full discovery and stable refresh.
        /// </summary>
        private Dictionary<int, HighlightedItem> ScanCurrentHighlights(bool selectionMode)
        {
            var result = new Dictionary<int, HighlightedItem>();

            // Cache avatar views once, then reuse (only 2 per duel)
            if (_cachedAvatarViews.Count == 0 || _cachedAvatarViews.Any(v => v == null))
            {
                FindAndCacheAvatarViews();
                if (!_avatarReflectionInitialized && _avatarViewType != null)
                    InitializeAvatarReflection(_avatarViewType);
            }

            // Single scene scan: find HotHighlight objects by name, then walk up to the card
            foreach (var t in GameObject.FindObjectsOfType<Transform>())
            {
                if (t == null) continue;
                if (!t.gameObject.name.Contains("HotHighlight")) continue;

                string highlightName = t.gameObject.name;

                Transform ancestor = t.parent;
                GameObject cardGo = null;
                while (ancestor != null)
                {
                    if (CardDetector.IsCard(ancestor.gameObject))
                    {
                        cardGo = ancestor.gameObject;
                        break;
                    }
                    ancestor = ancestor.parent;
                }
                if (cardGo == null) continue;

                int id = cardGo.GetInstanceID();
                if (result.ContainsKey(id)) continue;

                var item = CreateHighlightedItem(cardGo, highlightName);
                if (item != null)
                    result[id] = item;
            }

            // Check cached player avatars for highlight state (2 objects, no scene scan needed)
            if (_avatarReflectionInitialized)
            {
                foreach (var avatar in _cachedAvatarViews)
                {
                    if (avatar == null || !avatar.gameObject.activeInHierarchy) continue;
                    var item = CreateAvatarTargetItem(avatar);
                    if (item != null)
                    {
                        int id = item.GameObject.GetInstanceID();
                        if (!result.ContainsKey(id))
                            result[id] = item;
                    }
                }
            }

            // Selection mode fallback: find cards that lost HotHighlight after being selected
            if (selectionMode)
            {
                foreach (var go in GameObject.FindObjectsOfType<GameObject>())
                {
                    if (go == null || !go.activeInHierarchy) continue;
                    if (!CardDetector.IsCard(go)) continue;

                    int id = go.GetInstanceID();
                    if (result.ContainsKey(id)) continue;
                    if (!IsCardSelected(go)) continue;

                    var item = CreateHighlightedItem(go, "Selected");
                    if (item != null)
                        result[id] = item;
                }

                // Cost-payment supplement: a ward or additional cost paid while casting
                // gives its hand cards no HotHighlight at all, so everything above finds
                // nothing and Tab lands on the lone Cancel button. Add whatever the active
                // workflow says it would take a click on. See GetPaymentClickTargets.
                foreach (var go in GetPaymentClickTargets())
                {
                    int id = go.GetInstanceID();
                    if (result.ContainsKey(id)) continue;

                    var item = CreateHighlightedItem(go, "CostPayment");
                    if (item != null)
                        result[id] = item;
                }
            }

            // Hand-castable supplement: MTGA's visual HotHighlight isn't reliably refreshed on
            // hand cards in transitional states (notably immediately after a land play, where the
            // activated ability of a battlefield creature stays highlighted but the player's
            // still-castable hand cards lose their visual cue). We look up MTGA's own answer
            // instead — the active ActionsAvailableWorkflow tracks GreInteractions per card with
            // CanAffordToCast pre-computed for each — and add any hand card the workflow says is
            // currently castable. Hand cards also accept Play/PlayMdfc (land drops): since game
            // 2026.62 the hand-land glow is contextual (suppressed while an untapped land sits on
            // the battlefield), so the visual scan alone no longer covers playable lands.
            // Selection mode (discard pick, etc.) keeps the existing
            // visual-scan-only behavior since arbitrary castable cards would just be noise there.
            if (!selectionMode)
            {
                var handHolder = DuelHolderCache.GetHolder("LocalHand");
                if (handHolder != null)
                {
                    foreach (Transform t in handHolder.GetComponentsInChildren<Transform>(true))
                    {
                        if (t == null || !t.gameObject.activeInHierarchy) continue;
                        var go = t.gameObject;
                        if (!CardDetector.IsCard(go)) continue;

                        int id = go.GetInstanceID();
                        if (result.ContainsKey(id)) continue;

                        if (!IsCardCastableByGameState(go, includeLandPlays: true)) continue;

                        var item = CreateHighlightedItem(go, "CastableNow");
                        if (item != null)
                            result[id] = item;
                    }
                }

                // Battlefield supplement: the same staleness pattern affects the player's own
                // permanents with activated abilities (e.g., a creature with a `{T}: do X` ability
                // whose HotHighlight didn't refresh after an opposing spell resolved into the
                // graveyard). Opponent permanents are skipped — the workflow's
                // GetInteractionsForId never returns actions for them, so the per-card reflection
                // would just be wasted work. Battlefield-stacking dedup runs on the merged result
                // below, so we don't need to filter stack children here.
                var battlefieldHolder = DuelHolderCache.GetHolder("BattlefieldCardHolder");
                if (battlefieldHolder != null)
                {
                    foreach (Transform t in battlefieldHolder.GetComponentsInChildren<Transform>(true))
                    {
                        if (t == null || !t.gameObject.activeInHierarchy) continue;
                        var go = t.gameObject;
                        if (!CardDetector.IsCard(go)) continue;

                        int id = go.GetInstanceID();
                        if (result.ContainsKey(id)) continue;

                        var (_, _, isOpponent) = CardDetector.GetCardCategory(go);
                        if (isOpponent) continue;

                        if (!IsCardCastableByGameState(go)) continue;

                        var item = CreateHighlightedItem(go, "ActivatableNow");
                        if (item != null)
                            result[id] = item;
                    }
                }
            }

            // Battlefield stacking: drop highlighted children of multi-card stacks so
            // Tab cycles through stack heads only (mirrors B/A/R row navigation).
            // The head card stays — its highlight represents the whole stack.
            if (AccessibleArenaMod.Instance?.Settings?.BattlefieldStacking == true)
            {
                BattlefieldStackProvider.BuildStackIndex();
                var childIds = BattlefieldStackProvider.StackChildIds;
                if (childIds.Count > 0)
                {
                    var toRemove = new List<int>();
                    foreach (var kvp in result)
                    {
                        var item = kvp.Value;
                        if (item?.Zone != "Battlefield" || item.GameObject == null) continue;
                        uint cardId = CardStateProvider.GetCardInstanceId(item.GameObject);
                        if (cardId != 0 && childIds.Contains(cardId))
                            toRemove.Add(kvp.Key);
                    }
                    foreach (var key in toRemove)
                        result.Remove(key);
                }
            }

            return result;
        }

        /// <summary>
        /// Full discovery: clears items, scans scene, sorts by zone/position.
        /// Used on first Tab press or when snapshot is invalidated.
        /// </summary>
        private void DiscoverAllHighlights()
        {
            _items.Clear();

            // Only log discovery if the previous pass found something, or this one will —
            // avoids a pair of "Discovering... / Found 0 items" every phase change with nothing to highlight.
            bool logThisPass = _lastDiscoveryCount != 0;
            if (logThisPass)
                Log.Nav("HotHighlightNavigator", "Discovering highlights (full rebuild)...");

            bool selectionMode = IsAnySelectionActive();
            CheckSelectionModeTransition(selectionMode);

            var scanned = ScanCurrentHighlights(selectionMode);
            _items.AddRange(scanned.Values);

            // Diagnostic counters
            int handHighlights = _items.Count(i => i.Zone == "Hand");
            int battlefieldHighlights = _items.Count(i => i.Zone == "Battlefield");
            if (handHighlights != _lastDiagHandHighlighted ||
                battlefieldHighlights != _lastDiagBattlefieldHighlighted)
            {
                Log.Nav("HotHighlightNavigator", $"Highlight state: hand={handHighlights}, battlefield={battlefieldHighlights}");
                _lastDiagHandHighlighted = handHighlights;
                _lastDiagBattlefieldHighlighted = battlefieldHighlights;
            }

            // When no card/player highlights, check for prompt button choices
            if (_items.Count == 0)
                DiscoverPromptButtons();

            // Sort: Hand cards first, then your permanents, then opponent's, then players
            _items = _items
                .OrderBy(i => IsPlayFromZone(i) ? 0 : 1)
                .ThenBy(i => i.IsPlayer ? 1 : 0)
                .ThenBy(i => i.IsOpponent ? 1 : 0)
                .ThenBy(i => i.GameObject?.transform.position.x ?? 0)
                .ToList();

            AppendResolveAllButton();

            if (logThisPass || _items.Count > 0)
                Log.Nav("HotHighlightNavigator", $"Found {_items.Count} highlighted items");
            _lastDiscoveryCount = _items.Count;

            // Reset indices if out of range
            if (_currentIndex >= _items.Count)
                _currentIndex = _items.Count > 0 ? 0 : -1;

            _snapshotValid = true;
        }

        /// <summary>
        /// Stable refresh: validates existing items and inserts new ones at the
        /// correct sorted position.  Preserves the Tab order established by
        /// DiscoverAllHighlights — existing items never move, so selection
        /// animations cannot cause cards to be skipped or revisited.
        /// New items are inserted into the correct ownership group so that
        /// own cards always come before opponent cards.
        /// </summary>
        private void RefreshHighlightsStable()
        {
            Log.Nav("HotHighlightNavigator", "Refreshing highlights (stable snapshot)...");

            bool selectionMode = IsAnySelectionActive();
            CheckSelectionModeTransition(selectionMode);

            var scanned = ScanCurrentHighlights(selectionMode);

            // Remove items that are no longer valid (destroyed or lost highlight)
            var survivingIds = new HashSet<int>();
            _items.RemoveAll(item =>
            {
                if (item.GameObject == null) return true;
                int id = item.GameObject.GetInstanceID();
                if (!scanned.ContainsKey(id)) return true;
                survivingIds.Add(id);
                return false;
            });

            // Insert new items at the correct sorted position (preserves grouping)
            int newCount = 0;
            foreach (var kvp in scanned)
            {
                if (survivingIds.Contains(kvp.Key)) continue;
                int insertAt = FindSortedInsertionIndex(kvp.Value);
                _items.Insert(insertAt, kvp.Value);
                // Adjust _currentIndex if insertion was before or at current position
                if (_currentIndex >= 0 && insertAt <= _currentIndex)
                    _currentIndex++;
                newCount++;
            }

            // Prompt buttons if empty
            if (_items.Count == 0)
                DiscoverPromptButtons();
            else
                AppendResolveAllButton();

            Log.Nav("HotHighlightNavigator", $"Stable refresh: {_items.Count} items ({survivingIds.Count} kept, {newCount} new)");

            // Fix index bounds
            if (_currentIndex >= _items.Count)
                _currentIndex = _items.Count > 0 ? 0 : -1;
        }

        /// <summary>
        /// Returns a sort key tuple matching the order used in DiscoverAllHighlights.
        /// Lower values come first: Hand before Battlefield, own before opponent, etc.
        /// Position.x is NOT included — existing items keep their snapshot position,
        /// new items just need to land in the correct ownership group.
        /// </summary>
        private static (int zone, int player, int opponent) GetSortKey(HighlightedItem item)
        {
            return (
                IsPlayFromZone(item) ? 0 : 1,
                item.IsPlayer ? 1 : 0,
                item.IsOpponent ? 1 : 0
            );
        }

        /// <summary>
        /// Finds the index at which a new item should be inserted to maintain
        /// the sort order (Hand → own cards → opponent cards → players).
        /// Scans existing items and returns the first index where the new item's
        /// sort key is less than or equal to the existing item's key.
        /// </summary>
        private int FindSortedInsertionIndex(HighlightedItem newItem)
        {
            var newKey = GetSortKey(newItem);
            for (int i = 0; i < _items.Count; i++)
            {
                var existingKey = GetSortKey(_items[i]);
                if (newKey.CompareTo(existingKey) < 0)
                    return i;
            }
            return _items.Count;
        }

        /// <summary>
        /// Finds and caches DuelScene_AvatarView instances from the scene.
        /// Only 2 exist per duel (local + opponent). Caches both the type and references.
        /// </summary>
        private void FindAndCacheAvatarViews()
        {
            _cachedAvatarViews.Clear();
            foreach (var mb in GameObject.FindObjectsOfType<MonoBehaviour>())
            {
                if (mb != null && mb.GetType().Name == "DuelScene_AvatarView")
                {
                    if (_avatarViewType == null)
                        _avatarViewType = mb.GetType();
                    _cachedAvatarViews.Add(mb);
                }
            }
        }

        /// <summary>
        /// Creates a HighlightedItem for a player avatar if it has a valid highlight.
        /// Returns null if no valid highlight.
        /// </summary>
        private HighlightedItem CreateAvatarTargetItem(MonoBehaviour avatarView)
        {
            var ah = _avatarCache.Handles;
            var highlightSystem = ah.HighlightSystem.GetValue(avatarView);
            if (highlightSystem == null) return null;

            if (!_highlightSystemCache.EnsureInitialized(highlightSystem.GetType()))
                return null;

            int highlightValue = (int)_highlightSystemCache.Handles.CurrentHighlight.GetValue(highlightSystem);

            // Accept Hot(3), Tepid(2), Cold(1) — skip None(0), Selected(5), others
            if (highlightValue != 1 && highlightValue != 2 && highlightValue != 3)
                return null;

            bool isLocal = (bool)ah.IsLocalPlayer.GetValue(avatarView);

            var portraitButton = ah.PortraitButton.GetValue(avatarView) as MonoBehaviour;
            if (portraitButton == null)
            {
                Log.Nav("HotHighlightNavigator", $"AvatarView has highlight={highlightValue} but no PortraitButton");
                return null;
            }

            string name = isLocal ? Strings.You : Strings.Opponent;
            Log.Nav("HotHighlightNavigator", $"Added {(isLocal ? "local" : "opponent")} player as target (highlight={highlightValue})");
            return new HighlightedItem
            {
                GameObject = portraitButton.gameObject,
                Name = name,
                Zone = "Player",
                HighlightType = $"AvatarHighlight({highlightValue})",
                IsOpponent = !isLocal,
                IsPlayer = true,
                CardType = "Player"
            };
        }

        // GreInteraction lookup cache — used by the hand-castable supplement to read MTGA's own
        // pre-computed affordability flag rather than the visual HotHighlight prefab. Each
        // GreInteraction is constructed by ActionsAvailableWorkflow with CanAffordToCast already
        // captured from Action.CanAffordToCast(), so we get the game's exact answer per card.
        private static bool _greInteractionCacheSearched;
        private static MethodInfo _getInteractionsForIdMethod;
        private static PropertyInfo _gameManagerCurrentInteractionProp;
        private static FieldInfo _greInteractionTypeField;
        private static FieldInfo _greInteractionCanAffordField;
        private static PropertyInfo _greInteractionIsActiveProp;
        private static MonoBehaviour _cachedGameManager;

        /// <summary>
        /// Scans loaded assemblies for the named types, tolerating ReflectionTypeLoadException
        /// (the mod's reduced dependency set causes some game-DLL types to fail to load, which
        /// makes Assembly.GetTypes() throw; ReflectionUtils.FindType's generic catch then swallows
        /// the whole assembly's type list). Returns the first match per requested name.
        /// </summary>
        private static (Type a, Type b) ResolveGlobalTypesByName(string nameA, string nameB)
        {
            Type a = null, b = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); }
                catch (ReflectionTypeLoadException rtle)
                {
                    types = rtle.Types?.Where(x => x != null).ToArray() ?? Array.Empty<Type>();
                }
                catch { continue; }

                foreach (var ty in types)
                {
                    if (ty == null) continue;
                    if (a == null && ty.Name == nameA) a = ty;
                    else if (b == null && ty.Name == nameB) b = ty;
                    if (a != null && b != null) return (a, b);
                }
            }
            return (a, b);
        }

        private void InitInteractionLookup()
        {
            try
            {
                // ActionsAvailableWorkflow and GreInteraction are both global-namespace types,
                // and at least one of the assemblies they live in throws ReflectionTypeLoadException
                // on GetTypes() against the mod's reduced dependency set — so FindType (which only
                // catches the generic Exception) silently skips them. A single robust scan
                // tolerates the partial-load case and resolves both types in one pass.
                var (workflowType, greType) = ResolveGlobalTypesByName("ActionsAvailableWorkflow", "GreInteraction");
                if (workflowType != null)
                {
                    _getInteractionsForIdMethod = workflowType.GetMethod(
                        "GetInteractionsForId", BindingFlags.Public | BindingFlags.Static);
                }
                if (greType != null)
                {
                    _greInteractionTypeField = greType.GetField("Type", PublicInstance);
                    _greInteractionCanAffordField = greType.GetField("CanAffordToCast", PublicInstance);
                    // IsActive is a PROPERTY (get; private set;), not a field like Type/CanAffordToCast.
                    _greInteractionIsActiveProp = greType.GetProperty("IsActive", PublicInstance);
                }

                // GameManager exposes WorkflowBase CurrentInteraction => WorkflowController.CurrentWorkflow.
                var gmType = FindType("GameManager");
                if (gmType != null)
                    _gameManagerCurrentInteractionProp = gmType.GetProperty("CurrentInteraction", PublicInstance);

                bool ok = _getInteractionsForIdMethod != null
                       && _gameManagerCurrentInteractionProp != null
                       && _greInteractionTypeField != null
                       && _greInteractionCanAffordField != null
                       && _greInteractionIsActiveProp != null;
                Log.Nav("HotHighlightNavigator",
                    ok ? "Hand-castable supplement: GreInteraction pipeline ready"
                       : $"Hand-castable supplement: GreInteraction pipeline NOT fully resolvable " +
                         $"(GetInteractionsForId={_getInteractionsForIdMethod != null}, " +
                         $"GameManager.CurrentInteraction={_gameManagerCurrentInteractionProp != null}, " +
                         $"GreInteraction.Type={_greInteractionTypeField != null}, " +
                         $"GreInteraction.CanAffordToCast={_greInteractionCanAffordField != null}, " +
                         $"GreInteraction.IsActive={_greInteractionIsActiveProp != null}) — disabled");
            }
            catch (Exception ex)
            {
                Log.Msg("HotHighlightNavigator", $"InitInteractionLookup failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Returns true when MTGA's <c>ActionsAvailableWorkflow</c> has a playable
        /// <see cref="GreInteraction"/> for this card that is <c>IsActive</c> AND has
        /// <c>CanAffordToCast == true</c> — "playable" being any Cast variant, plain
        /// <c>Activate</c> (cycling, channel, foretell-the-card, plot-the-card, ninjutsu, …),
        /// or non-payment <c>Special</c> actions (see <see cref="IsPlayableActionType"/>).
        /// With <paramref name="includeLandPlays"/> (hand cards only) <c>Play</c>/<c>PlayMdfc</c>
        /// land drops count as playable too.
        /// That's the game's own answer to "is the user able to do something with this card
        /// right now?", computed when the workflow built each interaction (via
        /// <c>Action.CanAffordToCast()</c> against the current <c>AutoTapSolution</c>).
        ///
        /// The <c>IsActive</c> gate is essential: <c>ApplyInteractionInternal</c> adds BOTH
        /// <c>_request.Actions</c> (IsActive=true) and <c>_request.InactiveActions</c>
        /// (IsActive=false, disqualified) to the per-card interaction list. A disqualified
        /// action — e.g. a planeswalker that already used loyalty this turn, or a tapped
        /// creature's <c>{T}:</c> ability — keeps a playable Type and (for free abilities)
        /// <c>CanAffordToCast == true</c>, so without the IsActive check it would wrongly
        /// surface in Tab. The game's own <c>HighlightUtil.GetHighlightForAction</c> (which
        /// produces the visual glow) and <c>CanClick</c> both gate on <c>IsActive</c>, so
        /// requiring it here makes this supplement match the game exactly.
        /// </summary>
        private bool IsCardCastableByGameState(GameObject card, bool includeLandPlays = false)
        {
            if (!_greInteractionCacheSearched)
            {
                _greInteractionCacheSearched = true;
                InitInteractionLookup();
            }
            if (_getInteractionsForIdMethod == null
                || _gameManagerCurrentInteractionProp == null
                || _greInteractionTypeField == null
                || _greInteractionCanAffordField == null
                || _greInteractionIsActiveProp == null)
                return false;

            if (_cachedGameManager == null || !_cachedGameManager)
            {
                foreach (var mb in GameObject.FindObjectsOfType<MonoBehaviour>())
                {
                    if (mb != null && mb.GetType().Name == "GameManager")
                    {
                        _cachedGameManager = mb;
                        break;
                    }
                }
                if (_cachedGameManager == null) return false;
            }

            object currentInteraction = _gameManagerCurrentInteractionProp.GetValue(_cachedGameManager);
            if (currentInteraction == null) return false;

            uint instanceId = CardStateProvider.GetCardInstanceId(card);
            if (instanceId == 0) return false;

            object result;
            try { result = _getInteractionsForIdMethod.Invoke(null, new object[] { instanceId, currentInteraction }); }
            catch (Exception ex)
            {
                Log.Msg("HotHighlightNavigator", $"GetInteractionsForId invoke failed: {ex.Message}");
                return false;
            }
            if (!(result is IEnumerable interactions)) return false;

            foreach (var interaction in interactions)
            {
                if (interaction == null) continue;

                // Skip disqualified actions (already-used loyalty, tapped {T}: ability, etc.).
                // These live in _request.InactiveActions but still carry a playable Type and
                // (for free abilities) CanAffordToCast == true. The game itself never lets you
                // click them (CanClick gates on IsActive), so they must not appear in Tab.
                var activeVal = _greInteractionIsActiveProp.GetValue(interaction);
                if (!(activeVal is bool active && active)) continue;

                var typeVal = _greInteractionTypeField.GetValue(interaction);
                if (typeVal == null) continue;
                string typeName = typeVal.ToString();
                if (!IsPlayableActionType(typeName, includeLandPlays)) continue;

                var afford = _greInteractionCanAffordField.GetValue(interaction);
                if (afford is bool b && b) return true;
            }
            return false;
        }

        /// <summary>
        /// Returns true for <c>ActionType</c> values that represent a player-initiated action
        /// the user would want surfaced in Tab. The enum lives in
        /// <c>Wotc.Mtgo.Gre.External.Messaging.ActionType</c> (24 values total) and covers a
        /// lot more than just casting:
        /// <list type="bullet">
        /// <item>All <c>Cast*</c> variants — normal cast, split halves (<c>CastLeft/Right</c>),
        /// adventure, MDFC back-face, prototype, Rooms (DSK), Omens (BLB). All put a card on
        /// the stack from hand / graveyard / exile / command zone.</item>
        /// <item><c>Activate</c> — hand-side and battlefield-side activated abilities. This is
        /// the big one beyond Cast: cycling, channel, ninjutsu, foretell-the-card,
        /// plot-the-card, transmute, etc. Excluded: <c>ActivateMana</c> (mana abilities; tabbing
        /// to one is noise — the auto-tap solution handles them) and <c>ActivateTest</c>
        /// (internal/debug).</item>
        /// <item><c>Special</c> + <c>SpecialTurnFaceUp</c> — generic special actions (conspire,
        /// monarch claim, dungeon advance) and morph/manifest face-up. Excluded:
        /// <c>SpecialPayment</c> (payment subaction, never standalone).</item>
        /// <item><c>Play</c> + <c>PlayMdfc</c> — land drops, only when
        /// <paramref name="includeLandPlays"/> is set (the hand supplement). Game 2026.62
        /// suppresses the hand-land glow while an untapped land is on the battlefield, so the
        /// visual scan no longer covers playable lands; the Play interaction stays IsActive and
        /// clickable throughout, making it the reliable signal.</item>
        /// </list>
        /// Everything else (<c>Pass</c>, <c>None</c>; payment subactions <c>MakePayment</c> /
        /// <c>CombatCost</c> / <c>ResolutionCost</c> / <c>FloatMana</c> /
        /// <c>OpeningHandAction</c>) is filtered out.
        /// </summary>
        private static bool IsPlayableActionType(string typeName, bool includeLandPlays)
        {
            if (typeName.StartsWith("Cast")) return true;
            if (includeLandPlays && (typeName == "Play" || typeName == "PlayMdfc")) return true;
            return typeName == "Activate"
                || typeName == "Special"
                || typeName == "SpecialTurnFaceUp";
        }

        /// <summary>
        /// Creates a HighlightedItem from a card GameObject.
        /// </summary>
        private HighlightedItem CreateHighlightedItem(GameObject go, string highlightType)
        {
            string zone = DetectZone(go);
            string cardName = CardDetector.GetCardName(go);

            if (cardName == Strings.NPE_UnknownCard) return null;

            var item = new HighlightedItem
            {
                GameObject = go,
                Name = cardName,
                Zone = zone,
                HighlightType = highlightType,
                IsOpponent = CardDetector.IsOpponentCard(go),
                IsPlayer = false
            };

            // Get additional info for battlefield cards
            if (zone == "Battlefield" || zone == "Stack")
            {
                var cardInfo = CardDetector.ExtractCardInfo(go);
                item.PowerToughness = cardInfo.PowerToughness;
                item.CardType = DetermineCardType(go);
            }

            return item;
        }

        /// <summary>
        /// <summary>
        /// Initializes reflection cache for DuelScene_AvatarView fields.
        /// </summary>
        private static void InitializeAvatarReflection(Type avatarType)
        {
            _avatarViewType = avatarType;
            if (_avatarCache.EnsureInitialized(avatarType))
                _avatarReflectionInitialized = true;
        }

        /// <summary>
        /// Announces the current highlighted item by syncing with zone/battlefield navigators.
        /// For card items, delegates to the appropriate navigator so Left/Right works afterwards.
        /// For player targets and prompt buttons, announces directly.
        /// </summary>
        private void AnnounceCurrentItem()
        {
            if (_currentIndex < 0 || _currentIndex >= _items.Count) return;

            var item = _items[_currentIndex];

            // Prompt buttons and player targets - announce directly (not in any zone)
            // Must claim zone ownership so Enter is handled by HotHighlightNavigator
            if (item.IsPromptButton)
            {
                int position = _currentIndex + 1;
                int total = _items.Count;
                string announcement = Strings.ItemPositionOf(position, total, item.Name, force: true);
                _announcer.Announce(announcement, AnnouncementPriority.High);
                _zoneNavigator.SetCurrentZone(ZoneType.Hand, "HotHighlightNavigator");
                _lastItemZone = "Button";
                return;
            }

            if (item.IsPlayer)
            {
                int position = _currentIndex + 1;
                int total = _items.Count;
                string name = item.IsOpponent ? Strings.Opponent : Strings.You;
                string pos = Strings.PositionOf(position, total, force: true);
                _announcer.Announce($"{name}, {Strings.PlayerType}" + (pos != "" ? $", {pos}" : ""), AnnouncementPriority.High);
                _zoneNavigator.SetCurrentZone(ZoneType.Hand, "HotHighlightNavigator");
                _lastItemZone = "Player";
                return;
            }

            // Card items - delegate to zone/battlefield navigators for proper sync
            bool zoneChanged = _lastItemZone != item.Zone;

            if (item.Zone == "Battlefield" && _battlefieldNavigator != null)
            {
                // Delegate to BattlefieldNavigator - it finds the row, syncs index, announces
                if (_battlefieldNavigator.NavigateToSpecificCard(item.GameObject, zoneChanged))
                {
                    _lastItemZone = item.Zone;
                    return;
                }
            }

            // Non-battlefield zones (Hand, Stack, Graveyard, Exile) or battlefield fallback
            var zoneType = ToZoneType(item);
            if (_zoneNavigator.NavigateToSpecificCard(zoneType, item.GameObject, zoneChanged))
            {
                _lastItemZone = item.Zone;
                return;
            }

            // Fallback: card not found in navigator lists (shouldn't happen normally)
            Log.Warn("HotHighlightNavigator", $"Card {item.Name} not found in zone navigators, using direct announcement");
            _announcer.Announce($"{item.Name}", AnnouncementPriority.High);

            if (item.GameObject != null)
                ZoneNavigator.SetFocusedGameObject(item.GameObject, "HotHighlightNavigator");

            _zoneNavigator.SetCurrentZone(zoneType, "HotHighlightNavigator");
            _lastItemZone = item.Zone;
        }

        /// <summary>
        /// Activates the current item based on its zone and current game mode.
        /// In selection mode (discard, etc.), hand cards use single-click to toggle.
        /// Otherwise, hand cards are played through UIActivator.PlayCard.
        /// </summary>
        private void ActivateCurrentItem()
        {
            if (_currentIndex < 0 || _currentIndex >= _items.Count) return;

            var item = _items[_currentIndex];

            // Prompt button - click and clear
            if (item.IsPromptButton)
            {
                var result = UIActivator.SimulatePointerClick(item.GameObject);
                if (result.Success)
                {
                    _announcer.Announce(item.Name, AnnouncementPriority.Normal);
                    Log.Msg("HotHighlightNavigator", $"Clicked prompt button: {item.Name}");
                }
                _items.Clear();
                _currentIndex = -1;
                _snapshotValid = false;
                return;
            }

            bool selectionMode = IsAnySelectionActive();
            int preClickCount = selectionMode ? (GetSubmitButtonInfo()?.count ?? -1) : -1;
            Log.Msg("HotHighlightNavigator", $"Activating: {item.Name} in {item.Zone} (selection mode: {selectionMode})");

            // Library/command cards in selection mode (e.g. choosing a revealed card) fall
            // through to the generic click-to-toggle branch below; only hand cards toggle here.
            if (item.Zone == "Hand" || (!selectionMode && IsPlayFromZone(item)))
            {
                if (selectionMode)
                {
                    // Selection mode (discard, etc.) - single click to toggle selection
                    // Check current state before clicking
                    bool wasSelected = IsCardSelected(item.GameObject);
                    Log.Msg("HotHighlightNavigator", $"Toggling selection on: {item.Name} (was selected: {wasSelected})");

                    bool refused = StackInteractionBridge.WorkflowRefusesClick(item.GameObject);
                    var result = UIActivator.SimulatePointerClick(item.GameObject);
                    if (result.Success)
                    {
                        // Announce toggle result after game updates
                        MelonCoroutines.Start(AnnounceSelectionToggleDelayed(item.Name, wasSelected, preClickCount,
                            refusedCard: refused ? item.GameObject : null));
                    }
                    else
                    {
                        _announcer.Announce(Strings.CouldNotSelect(item.Name), AnnouncementPriority.High);
                    }
                }
                else
                {
                    // Normal mode - play the card
                    UIActivator.PlayCard(item.GameObject, (success, message) =>
                    {
                        if (success)
                        {
                            Log.Msg("HotHighlightNavigator", $"Card play initiated");
                        }
                        else
                        {
                            _announcer.Announce(Strings.CouldNotPlay(item.Name), AnnouncementPriority.High);
                            Log.Msg("HotHighlightNavigator", $"Card play failed: {message}");
                        }
                    });
                }
            }
            else
            {
                // Battlefield/Stack/Player target - single click to select/toggle
                if (selectionMode && !item.IsPlayer)
                {
                    // Selection mode on battlefield - toggle selection with count announcement
                    // Use position-aware click to avoid hitting wrong card in stacks
                    bool wasSelected = IsCardSelected(item.GameObject);
                    Log.Msg("HotHighlightNavigator", $"Toggling selection on: {item.Name} on {item.GameObject.name} (was selected: {wasSelected})");

                    var result = (item.Zone == "Battlefield")
                        ? ClickBattlefieldCard(item.GameObject)
                        : UIActivator.SimulatePointerClick(item.GameObject);
                    if (item.Zone == "Battlefield")
                        _battlefieldNavigator?.MarkDirty();
                    if (result.Success)
                        MelonCoroutines.Start(AnnounceSelectionToggleDelayed(item.Name, wasSelected, preClickCount, item.Zone == "Battlefield" ? item.GameObject.name : null));
                    else
                        _announcer.Announce(Strings.CouldNotSelect(item.Name), AnnouncementPriority.High);
                }
                else
                {
                    var result = UIActivator.SimulatePointerClick(item.GameObject);

                    if (result.Success)
                    {
                        string announcement = item.IsPlayer ? Strings.Target_Targeted(item.Name) : Strings.Target_Selected(item.Name);
                        _announcer.Announce(announcement, AnnouncementPriority.Normal);
                        Log.Msg("HotHighlightNavigator", $"{announcement}");
                    }
                    else
                    {
                        _announcer.Announce(Strings.CouldNotTarget(item.Name), AnnouncementPriority.High);
                        Log.Warn("HotHighlightNavigator", $"Click failed: {result.Message}");
                    }
                }
            }

            // In selection mode, preserve position so next Tab advances to the next card
            // Items will be refreshed via DiscoverAllHighlights() on next Tab press
            if (selectionMode)
                return;

            // Clear state after activation - highlights will update
            _items.Clear();
            _currentIndex = -1;
            _opponentIndex = -1;
            _snapshotValid = false;
        }

        /// <summary>
        /// Attempts to commit the given player (local or opponent) as the current target,
        /// if the game currently highlights that player's portrait as a valid target.
        /// Used by PlayerPortraitNavigator so Enter on a focused player in the player info
        /// zone targets that player during targeting, instead of opening the emote/mute menu.
        /// Returns true if a highlighted player target was found and clicked (input consumed).
        /// </summary>
        public bool TryTargetPlayer(bool isLocal)
        {
            if (!_isActive) return false;

            RefreshOrRebuildHighlights();

            // IsOpponent is false for the local player, true for the opponent.
            var item = _items.FirstOrDefault(i => i.IsPlayer && i.IsOpponent != isLocal);
            if (item == null || item.GameObject == null)
                return false;

            var result = UIActivator.SimulatePointerClick(item.GameObject);
            if (result.Success)
            {
                _announcer.Announce(Strings.Target_Targeted(item.Name), AnnouncementPriority.Normal);
                Log.Msg("HotHighlightNavigator", $"Targeted player from info zone: {item.Name}");
            }
            else
            {
                _announcer.Announce(Strings.CouldNotTarget(item.Name), AnnouncementPriority.High);
                Log.Warn("HotHighlightNavigator", $"Player target click failed: {result.Message}");
            }

            // Clear state after activation - highlights will update
            _items.Clear();
            _currentIndex = -1;
            _opponentIndex = -1;
            _snapshotValid = false;
            return true;
        }

        /// <summary>
        /// Detects zone from parent hierarchy.
        /// </summary>
        private string DetectZone(GameObject obj)
        {
            Transform current = obj.transform;
            while (current != null)
            {
                string name = current.name;

                if (name.Contains("LocalHand") || name.Contains("Hand"))
                    return "Hand";
                if (name.Contains("StackCardHolder") || name.Contains("Stack"))
                    return "Stack";
                if (name.Contains("BattlefieldCardHolder") || name.Contains("Battlefield"))
                    return "Battlefield";
                if (name.Contains("Graveyard"))
                    return "Graveyard";
                if (name.Contains("Exile"))
                    return "Exile";
                // Top-of-library plays (Traveling Chocobo, Future Sight, ...) and commanders
                if (name.Contains("Library"))
                    return "Library";
                if (name.Contains("Command"))
                    return "Command";

                current = current.parent;
            }
            return "Unknown";
        }

        /// <summary>
        /// Determines card type from model enum values (language-agnostic).
        /// </summary>
        private string DetermineCardType(GameObject go)
        {
            var (isCreature, isLand, _) = CardDetector.GetCardCategory(go);
            if (isCreature) return "Creature";
            if (isLand) return "Land";
            return "Permanent";
        }

        /// <summary>
        /// Clicks a battlefield card by finding and invoking CardInput directly.
        /// CardInput (the game's click handler) may be on a child object (e.g. collider child),
        /// not the CDC root. ExecuteEvents.Execute only searches the target object, not children,
        /// so sending events to the CDC root misses CardInput entirely. Instead, we find the
        /// actual IPointerClickHandler in the hierarchy and send events directly to its GameObject.
        /// CardInput uses its cached _cardViewCache (the DuelScene_CDC) to identify the card,
        /// NOT the pointer position, so this correctly selects the intended card even in stacks.
        /// </summary>
        private static ActivationResult ClickBattlefieldCard(GameObject card)
        {
            // Find the actual click handler (CardInput) which may be on a child object
            var clickHandler = card.GetComponentInChildren<IPointerClickHandler>();
            if (clickHandler != null)
            {
                var handlerGo = (clickHandler as MonoBehaviour)?.gameObject ?? card;

                // Use a valid screen position (only needed for CardInput's ScreenRect bounds check)
                Vector2 screenPos = Camera.main != null
                    ? (Vector2)Camera.main.WorldToScreenPoint(card.transform.position)
                    : new Vector2(Screen.width / 2f, Screen.height / 2f);

                var pointer = new PointerEventData(EventSystem.current)
                {
                    button = PointerEventData.InputButton.Left,
                    clickCount = 1,
                    pointerPress = handlerGo,
                    pointerEnter = handlerGo,
                    position = screenPos,
                    pressPosition = screenPos
                };

                Log.Msg("HotHighlightNavigator", $"Direct CardInput click: handler on {handlerGo.name} for card {card.name}");

                // Set EventSystem selection to CDC root for mod's focus tracking
                var eventSystem = EventSystem.current;
                if (eventSystem != null)
                    eventSystem.SetSelectedGameObject(card);

                // Send full click sequence to the handler's GameObject
                ExecuteEvents.Execute(handlerGo, pointer, ExecuteEvents.pointerEnterHandler);
                ExecuteEvents.Execute(handlerGo, pointer, ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(handlerGo, pointer, ExecuteEvents.pointerUpHandler);
                ExecuteEvents.Execute(handlerGo, pointer, ExecuteEvents.pointerClickHandler);

                return new ActivationResult(true, Strings.ActivatedBare, ActivationType.PointerClick);
            }

            // Fallback: standard click if no CardInput found
            Log.Warn("HotHighlightNavigator", $"No IPointerClickHandler found on {card.name}, using fallback click");
            if (Camera.main != null)
            {
                Vector2 screenPos = Camera.main.WorldToScreenPoint(card.transform.position);
                return UIActivator.SimulatePointerClick(card, screenPos);
            }
            return UIActivator.SimulatePointerClick(card);
        }

        /// <summary>
        /// Converts zone string to ZoneType enum.
        /// </summary>
        private static ZoneType ToZoneType(HighlightedItem item)
        {
            bool opp = item.IsOpponent;
            return item.Zone switch
            {
                "Hand" => ZoneType.Hand,
                "Battlefield" => ZoneType.Battlefield,
                "Stack" => ZoneType.Stack,
                "Graveyard" => opp ? ZoneType.OpponentGraveyard : ZoneType.Graveyard,
                "Exile" => opp ? ZoneType.OpponentExile : ZoneType.Exile,
                "Library" => opp ? ZoneType.OpponentLibrary : ZoneType.Library,
                "Command" => opp ? ZoneType.OpponentCommand : ZoneType.Command,
                _ => ZoneType.Battlefield
            };
        }

        /// <summary>
        /// Cards Enter should play (cast / land drop) rather than click: hand cards, plus your
        /// own library-top and command-zone cards. Mirrors ZoneNavigator.ActivateCurrentCard,
        /// which plays Hand/Command/Library through UIActivator.PlayCard - a single click on a
        /// library card only selects it and the game never plays it (issue #130).
        /// </summary>
        private static bool IsPlayFromZone(HighlightedItem item)
        {
            return item.Zone == "Hand"
                || (!item.IsOpponent && (item.Zone == "Library" || item.Zone == "Command"));
        }

        /// <summary>
        /// Gets the text of the primary prompt button if one exists.
        /// This indicates game state like "Pass", "Resolve", "Next", "End Turn", etc.
        /// Provides useful context when there are no playable cards.
        /// </summary>
        private string GetPrimaryButtonText()
        {
            return GetButtonTextWithMana(FindPrimaryButton());
        }

        /// <summary>
        /// Gets button text with mana sprite tags converted to readable names.
        /// Unlike UITextExtractor.GetButtonText which strips all tags (losing mana info),
        /// this method parses sprite tags into readable mana symbol names first.
        /// </summary>
        private string GetButtonTextWithMana(GameObject button)
        {
            if (button == null) return null;

            var tmpText = button.GetComponentInChildren<TMP_Text>();
            if (tmpText != null)
            {
                string text = tmpText.text?.Trim();
                if (!string.IsNullOrEmpty(text) && text != "Ctrl")
                    return CardDetector.ReplaceSpriteTagsWithText(text);
            }

            var uiText = button.GetComponentInChildren<Text>();
            if (uiText != null)
            {
                string text = uiText.text?.Trim();
                if (!string.IsNullOrEmpty(text) && text != "Ctrl")
                    return CardDetector.ReplaceSpriteTagsWithText(text);
            }

            return null;
        }

        /// <summary>
        /// Finds the primary prompt button GameObject if one exists.
        /// </summary>
        private GameObject FindPrimaryButton()
        {
            foreach (var go in GameObject.FindObjectsOfType<GameObject>())
            {
                if (go == null || !go.activeInHierarchy) continue;
                if (go.name.Contains("PromptButton_Primary"))
                    return go;
            }
            return null;
        }

        /// <summary>
        /// Finds the secondary prompt button GameObject if one exists.
        /// </summary>
        private GameObject FindSecondaryButton()
        {
            foreach (var go in GameObject.FindObjectsOfType<GameObject>())
            {
                if (go == null || !go.activeInHierarchy) continue;
                if (go.name.Contains("PromptButton_Secondary"))
                    return go;
            }
            return null;
        }

        /// <summary>
        /// Finds the game's UndoButton if it exists and is visible.
        /// Present during mana payment / auto-tap when the player can undo the cast.
        /// </summary>
        private GameObject FindUndoButton()
        {
            var go = GameObject.Find("UndoButton");
            if (go != null && go.activeInHierarchy && IsButtonVisible(go))
                return go;
            return null;
        }

        /// <summary>
        /// Language-agnostic heuristic: short text without spaces = keyboard hints (Strg, Ctrl, Z, etc.)
        /// </summary>
        private bool IsMeaningfulButtonText(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (text.Length <= 4 && !text.Contains(" ")) return false;
            return true;
        }

        /// <summary>
        /// Checks if a button is visible and interactable via its CanvasGroup.
        /// The game hides inactive buttons by setting CanvasGroup alpha=0 and
        /// interactable=false while keeping Selectable.interactable true.
        /// </summary>
        private bool IsButtonVisible(GameObject button)
        {
            return UIElementClassifier.IsVisibleViaCanvasGroup(button);
        }

        /// <summary>
        /// Discovers prompt buttons as navigable items when no card/player highlights exist.
        /// Only adds buttons when BOTH primary and secondary have meaningful text AND
        /// neither has a native keyboard hint (which indicates standard duel buttons
        /// already accessible via mod keybindings).
        /// </summary>
        private void DiscoverPromptButtons()
        {
            var primaryButton = FindPrimaryButton();
            string primaryText = GetButtonTextWithMana(primaryButton);

            var secondaryButton = FindSecondaryButton();
            string secondaryText = GetButtonTextWithMana(secondaryButton);

            // Only add when BOTH have meaningful text (sacrifice vs pay mana, etc.)
            if (!IsMeaningfulButtonText(primaryText) || !IsMeaningfulButtonText(secondaryText))
                return;

            // Check CanvasGroup visibility - the game hides inactive/status buttons by setting
            // CanvasGroup alpha=0 and interactable=false. Without this check, phase status
            // buttons like "Opponent's Turn" + "Cancel Attacks" appear as tappable choices.
            // Note: YesNo browser buttons are handled by BrowserNavigator, not here.
            if (!IsButtonVisible(primaryButton) || !IsButtonVisible(secondaryButton))
                return;

            _items.Add(new HighlightedItem
            {
                GameObject = primaryButton,
                Name = primaryText,
                Zone = "Button",
                IsPromptButton = true
            });

            _items.Add(new HighlightedItem
            {
                GameObject = secondaryButton,
                Name = secondaryText,
                Zone = "Button",
                IsPromptButton = true
            });

            Log.Msg("HotHighlightNavigator", $"Added prompt buttons: '{primaryText}' and '{secondaryText}'");
        }

        /// <summary>
        /// Puts Resolve All behind the highlighted cards while the game offers it. Resolve
        /// itself is left out: Space presses it from any card.
        /// </summary>
        private void AppendResolveAllButton()
        {
            if (_items.Count == 0 || _items.Any(i => i.IsPromptButton)) return;

            var button = FindSecondaryButton();
            if (!IsResolveAllButton(button) || !IsButtonVisible(button)) return;

            string text = GetButtonTextWithMana(button);
            if (string.IsNullOrEmpty(text)) return;

            _items.Add(new HighlightedItem
            {
                GameObject = button,
                Name = text,
                Zone = "Button",
                IsPromptButton = true
            });
            Log.Msg("HotHighlightNavigator", $"Added prompt button behind cards: '{text}'");
        }

        /// <summary>
        /// True if the game tagged this prompt button (StyledButton.Tag) as Resolve All.
        /// </summary>
        private static bool IsResolveAllButton(GameObject button)
        {
            if (button == null) return false;
            var styledButton = button.GetComponent<Selectable>();
            if (styledButton == null) return false;
            return styledButton.GetType().GetProperty("Tag", PublicInstance)?.GetValue(styledButton)?.ToString() == "ResolveAll";
        }

        /// <summary>
        /// Announces a payment step the game offers no automatic payment for, once per step.
        /// </summary>
        private void MonitorManaPayment()
        {
            var workflow = CardPlayVerifier.GetCurrentInteraction();
            if (!ManaPaymentProbe.HasNoAutoPayment(workflow))
            {
                _unpaidWorkflow = null;
                return;
            }
            if (ReferenceEquals(workflow, _unpaidWorkflow)) return;
            _unpaidWorkflow = workflow;

            _announcer.Announce(Strings.NoAutoPayment, AnnouncementPriority.High);
            _lastPromptAnnounceTime = UnityEngine.Time.time;
        }

        private const string DeclineButtonLocKey = "DuelScene/ClientPrompt/ClientPrompt_Button_Decline";

        /// <summary>
        /// Polls prompt button state each frame. Announces the primary button text
        /// when meaningful choices first appear (both buttons visible with real text).
        /// During combat phases, suppresses the initial button appearance (null → text)
        /// since the phase announcement already informed the user. Subsequent text changes
        /// (e.g. "1 Angreifer" after clicking, or triggered ability prompts) are announced.
        /// Called from DuelNavigator's HandleCustomInput.
        /// </summary>
        public void MonitorPromptButtons(float timeSincePhaseChange, bool isInCombatPhase)
        {
            if (!_isActive) return;

            MonitorManaPayment();

            string currentText = null;

            var primaryButton = FindPrimaryButton();
            var secondaryButton = FindSecondaryButton();
            string primaryText = GetButtonTextWithMana(primaryButton);
            string secondaryText = GetButtonTextWithMana(secondaryButton);

            if (IsMeaningfulButtonText(primaryText) && IsMeaningfulButtonText(secondaryText)
                && IsButtonVisible(primaryButton) && IsButtonVisible(secondaryButton))
            {
                currentText = primaryText;
            }

            // Reset combat-phase default once we leave combat so a future combat phase
            // can capture its own default text (it may differ between attackers/blockers).
            if (!isInCombatPhase)
                _combatPhaseDefaultButtonText = null;

            if (currentText != _lastPromptButtonText)
            {
                bool shouldAnnounce = currentText != null;

                // During combat phases, suppress the initial button appearance (null → text).
                // The phase change already announced "Declare Attackers/Blockers".
                // Real changes (text → different text) like triggered ability prompts still announce.
                if (shouldAnnounce && isInCombatPhase && _lastPromptButtonText == null)
                {
                    // Capture this default text so we can suppress later transitions back to it
                    // (e.g. user deselects the last attacker → button reverts to "All Attack").
                    _combatPhaseDefaultButtonText = currentText;
                    shouldAnnounce = false;
                }

                // Suppress transitions back to the captured combat-phase default. The user
                // already gets per-card feedback ("can attack") from BattlefieldNavigator;
                // re-announcing "All Attack" sounds like an action they took, not a deselect.
                if (shouldAnnounce && isInCombatPhase
                    && _combatPhaseDefaultButtonText != null
                    && currentText == _combatPhaseDefaultButtonText)
                {
                    shouldAnnounce = false;
                }

                if (shouldAnnounce)
                {
                    // Enrich the button with the game's own prompt instruction (e.g. "Bezahle 2"
                    // / "Pay 2" for a ward cost, "Choose a target", etc.). This is localized text
                    // straight from the game, so it tells the user what they're paying/doing and
                    // how much. Empty for some prompts (e.g. plain pass/"Resolve"), in which case
                    // we just announce the bare button. Dedup stays on the raw button text below,
                    // so the suffix adds context without extra chatter.
                    // Skip during combat: the phase is already announced and the count button
                    // ("2 Angreifer") changes on every toggle, so repeating "Bestimme Angreifer"
                    // would be noise.
                    string instruction = isInCombatPhase ? null : GetPromptInstructionText();
                    bool hasInstruction = !string.IsNullOrEmpty(instruction)
                        && !string.Equals(instruction, currentText, StringComparison.OrdinalIgnoreCase);

                    // A zero count ("0 bestätigen" when targeting starts) carries no information:
                    // every selection starts at 0. Speak only the instruction, and nothing at all
                    // if it was just spoken (e.g. deselecting back to 0). Non-zero counts keep the button.
                    var countMatch = ButtonNumberPattern.Match(currentText);
                    bool zeroCount = hasInstruction && countMatch.Success && int.Parse(countMatch.Value) == 0;

                    string announcement = currentText;
                    if (zeroCount)
                        announcement = instruction == _lastSpokenInstruction ? null : instruction;
                    else if (hasInstruction)
                        announcement = $"{currentText}, {instruction}";

                    if (hasInstruction)
                        _lastSpokenInstruction = instruction;

                    // An optional selection ("Discard a creature card?") can be turned down: name
                    // the game's Decline button, which Backspace clicks
                    if (zeroCount && announcement != null
                        && secondaryText == UITextExtractor.ResolveLocKey(DeclineButtonLocKey))
                        announcement = $"{announcement} {Strings.BackspaceAction(secondaryText)}";

                    if (announcement != null)
                    {
                        _announcer.Announce(announcement, AnnouncementPriority.High);
                        _lastPromptAnnounceTime = UnityEngine.Time.time;
                    }
                }
                else if (currentText == null)
                {
                    _lastSpokenInstruction = null;
                }
                _lastPromptButtonText = currentText;
            }
        }

        #region Selection Mode (Discard, etc.)

        /// <summary>
        /// Checks if we're in selection mode (discard, choose cards to exile, etc.).
        /// Selection mode is detected by a Submit button showing a count AND
        /// no valid targets on battlefield/stack (to distinguish from targeting mode).
        /// </summary>
        internal bool IsSelectionModeActive()
        {
            var buttonInfo = GetSubmitButtonInfo();
            if (buttonInfo == null)
                return false;

            return true;
        }

        /// <summary>
        /// Hand cards the game's currently active workflow says it would accept a plain
        /// primary click on, when that workflow is not the ordinary priority workflow.
        ///
        /// Cost payments that happen while casting — ward ("discard a card"), additional
        /// costs — run under PayCostWorkflow, whose SetButtons promotes Cancel to the
        /// *primary* prompt button whenever its child workflows contribute no buttons of
        /// their own. There is then no counted submit button for IsSelectionModeActive to
        /// find, and the affected hand cards carry no visual HotHighlight either, so both
        /// of our detection channels come up empty: Tab reported "0 highlighted items" and
        /// Enter fell through to UIActivator.PlayCard, whose double-click the game ignores
        /// while it is waiting to be paid. The user could only cancel.
        ///
        /// So we ask the workflow itself, through the same IClickableWorkflow.CanClick gate
        /// GameInteractionSystem applies before forwarding a real mouse click, and treat
        /// whatever it accepts as selectable.
        ///
        /// ActionsAvailable* is excluded: there a primary click on a hand card starts
        /// casting it, which is exactly what the existing PlayCard path handles.
        /// </summary>
        private List<GameObject> GetPaymentClickTargets()
        {
            if (_paymentTargetsFrame == UnityEngine.Time.frameCount) return _paymentTargets;
            _paymentTargetsFrame = UnityEngine.Time.frameCount;
            _paymentTargets.Clear();

            string workflow = StackInteractionBridge.GetCurrentWorkflowName();
            if (string.IsNullOrEmpty(workflow) || workflow.Contains("ActionsAvailable"))
                return _paymentTargets;

            var handHolder = DuelHolderCache.GetHolder("LocalHand");
            if (handHolder == null) return _paymentTargets;

            foreach (Transform t in handHolder.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                var go = t.gameObject;
                if (!CardDetector.IsCard(go)) continue;
                if (!StackInteractionBridge.WorkflowAcceptsClick(go, permissiveOnFailure: false)) continue;
                _paymentTargets.Add(go);
            }

            return _paymentTargets;
        }

        /// <summary>
        /// True while a non-priority workflow is waiting for a hand card to be clicked but
        /// shows no counted submit button — the cost-payment case IsSelectionModeActive
        /// cannot see. See GetPaymentClickTargets.
        /// </summary>
        private bool IsCardPaymentModeActive() => GetPaymentClickTargets().Count > 0;

        /// <summary>True if this exact card is one the active workflow would take a click on.</summary>
        private bool IsPaymentClickTarget(GameObject card)
        {
            if (card == null) return false;
            var targets = GetPaymentClickTargets();
            for (int i = 0; i < targets.Count; i++)
            {
                if (ReferenceEquals(targets[i], card)) return true;
            }
            return false;
        }

        /// <summary>
        /// Selection mode in the broad sense: either the counted-submit-button kind
        /// (discard on resolution, choose N to exile) or a cost payment. Both mean the same
        /// thing for input handling — Enter on a hand card is a single click, not a play.
        /// </summary>
        private bool IsAnySelectionActive() => IsSelectionModeActive() || IsCardPaymentModeActive();

        /// <summary>
        /// Gets the Submit button info: selected count and button GameObject.
        /// Returns null if no Submit button with a number found.
        /// </summary>
        private (int count, GameObject button)? GetSubmitButtonInfo()
        {
            foreach (var selectable in GameObject.FindObjectsOfType<Selectable>())
            {
                if (selectable == null || !selectable.gameObject.activeInHierarchy || !selectable.interactable)
                    continue;

                if (!selectable.gameObject.name.Contains("PromptButton_Primary"))
                    continue;

                string buttonText = UITextExtractor.GetButtonText(selectable.gameObject);
                if (string.IsNullOrEmpty(buttonText))
                    continue;

                // Match any number in the button text
                var match = ButtonNumberPattern.Match(buttonText);
                if (match.Success)
                {
                    int count = int.Parse(match.Groups[1].Value);
                    return (count, selectable.gameObject);
                }
            }

            return null;
        }

        /// <summary>
        /// After toggling a card selection, announces the toggle result and current count.
        /// Compares post-click count with pre-click count to detect single-target targeting
        /// (where the game resolves immediately and the count doesn't change).
        /// </summary>
        /// <param name="cardName">Name of the card that was toggled</param>
        /// <param name="wasSelected">Whether the card was selected before the click</param>
        /// <param name="preClickCount">The submit button count before the click (-1 if unknown)</param>
        /// <param name="refusedCard">The clicked hand card when the game's workflow refused it beforehand, else null</param>
        private IEnumerator AnnounceSelectionToggleDelayed(string cardName, bool wasSelected, int preClickCount = -1, string clickedCdcName = null, GameObject refusedCard = null)
        {
            yield return new WaitForSeconds(0.2f);

            // The click opened the attachment window instead of selecting the card: the choice
            // is made there, and BrowserNavigator announces it
            if (BrowserNavigator.ActiveBrowserTypeStatic == BrowserDetector.BrowserTypeAttachments)
                yield break;

            // Diagnostic: log which CDCs have selection indicators after the click
            if (clickedCdcName != null)
                LogSelectionIndicatorScan(clickedCdcName);

            var info = GetSubmitButtonInfo();

            // Refused beforehand, and the result agrees: nothing counted, card not marked
            if (refusedCard != null && info != null && info.Value.count == preClickCount && !IsCardSelected(refusedCard))
            {
                Log.Msg("HotHighlightNavigator", $"Game refused {cardName} ({StackInteractionBridge.GetCurrentWorkflowName()})");
                _announcer.Announce(Strings.CouldNotSelect(cardName), AnnouncementPriority.High);
                yield break;
            }

            if (info != null)
            {
                // If the count didn't change from pre-click, the game processed immediately
                // (single-target like Eluge's flood counter). Just announce "selected".
                if (preClickCount >= 0 && info.Value.count == preClickCount)
                {
                    string action = wasSelected ? Strings.Deselected : Strings.Selected;
                    _announcer.Announce($"{cardName} {action}", AnnouncementPriority.Normal);
                }
                else
                {
                    // Count changed = real multi-select (discard, untap lands, etc.)
                    int required = GetRequiredCountFromPrompt();
                    string progress = Strings.SelectionProgress(info.Value.count, required);
                    if (wasSelected)
                        _announcer.Announce($"{cardName} {Strings.Deselected}, {progress}", AnnouncementPriority.Normal);
                    else
                        _announcer.Announce($"{cardName}, {progress}", AnnouncementPriority.Normal);
                }
            }
            else
            {
                // Button gone = game resolved and moved on. Just announce "selected".
                string action = wasSelected ? Strings.Deselected : Strings.Selected;
                _announcer.Announce($"{cardName} {action}", AnnouncementPriority.Normal);
            }
        }

        /// <summary>
        /// Checks if a card is currently selected (for discard, exile, etc.).
        /// The game adds visual indicator children to selected cards with names containing
        /// "select", "chosen", or "pick".
        /// </summary>
        private bool IsCardSelected(GameObject card)
        {
            if (card == null) return false;

            foreach (Transform child in card.GetComponentsInChildren<Transform>(true))
            {
                if (!child.gameObject.activeInHierarchy)
                    continue;

                string childName = child.name.ToLower();
                if (childName.Contains("select") || childName.Contains("chosen") || childName.Contains("pick"))
                {
                    Log.Msg("HotHighlightNavigator", $"Found selection indicator: {child.name} on {card.name}");
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Diagnostic: after clicking a battlefield card for selection, scan all battlefield CDCs
        /// to log which ones have selection indicators. Helps trace click-targeting mismatches
        /// where the game selects a different card than what we clicked.
        /// </summary>
        private void LogSelectionIndicatorScan(string clickedCdcName)
        {
            var battlefieldHolder = DuelHolderCache.GetHolder("BattlefieldCardHolder");
            if (battlefieldHolder == null) return;

            var selected = new List<string>();
            foreach (Transform child in battlefieldHolder.GetComponentsInChildren<Transform>(true))
            {
                if (child == null || !child.gameObject.activeInHierarchy) continue;
                if (!CardDetector.IsCard(child.gameObject)) continue;

                if (IsCardSelected(child.gameObject))
                    selected.Add(child.gameObject.name);
            }

            Log.Msg("HotHighlightNavigator", $"DIAG click-target: clicked={clickedCdcName}, cards with selection indicators: [{string.Join(", ", selected)}]");
        }

        /// <summary>
        /// Detects transition into/out of selection mode and announces on entry.
        /// Uses the submit button's full text (language-agnostic since it comes from the game).
        /// </summary>
        private void CheckSelectionModeTransition(bool isActive)
        {
            if (isActive && !_wasInSelectionMode)
            {
                _wasInSelectionMode = true;

                // Find the prompt instruction text (e.g. "Discard a card" / "Wirf eine Karte ab")
                // Lives in PromptText_Desktop_16x9(Clone) - the game's localized instruction for the player
                string promptText = GetPromptInstructionText();
                if (!string.IsNullOrEmpty(promptText))
                {
                    Log.Msg("HotHighlightNavigator", $"Selection mode entered, prompt: {promptText}");
                    // The button monitor usually announced this instruction a moment ago.
                    if (promptText != _lastSpokenInstruction)
                    {
                        _announcer.Announce(promptText, AnnouncementPriority.High);
                        _lastSpokenInstruction = promptText;
                    }
                }
                else
                {
                    // Fallback to submit button text if no prompt found
                    var info = GetSubmitButtonInfo();
                    if (info != null)
                    {
                        string buttonText = UITextExtractor.GetButtonText(info.Value.button);
                        Log.Msg("HotHighlightNavigator", $"Selection mode entered, button fallback: {buttonText}");
                        _announcer.Announce(buttonText, AnnouncementPriority.High);
                    }
                }
            }
            else if (!isActive && _wasInSelectionMode)
            {
                _wasInSelectionMode = false;
                Log.Msg("HotHighlightNavigator", "Selection mode exited");
            }
        }

        /// <summary>
        /// Finds the game's prompt instruction text (e.g. "Discard a card" / "Wirf eine Karte ab").
        /// The game displays this in a PromptText element that is language-agnostic.
        /// </summary>
        private string GetPromptInstructionText()
        {
            foreach (var go in GameObject.FindObjectsOfType<GameObject>())
            {
                if (go == null || !go.activeInHierarchy) continue;
                if (!go.name.Contains("PromptText_")) continue;

                var tmp = go.GetComponentInChildren<TMP_Text>();
                if (tmp != null)
                {
                    string text = tmp.text?.Trim();
                    if (!string.IsNullOrEmpty(text))
                        return CardDetector.ReplaceSpriteTagsWithText(text);
                }
            }
            return null;
        }

        /// <summary>
        /// Extracts the required selection count from the game's prompt text.
        /// First tries digit match (\d+), then falls back to number words from
        /// the "NumberWords" key in the language file (e.g. "zwei"=2 in German).
        /// Returns 1 if nothing found (prompts like "Discard a card" mean 1).
        /// </summary>
        private int GetRequiredCountFromPrompt()
        {
            string promptText = GetPromptInstructionText();
            if (!string.IsNullOrEmpty(promptText))
            {
                // Try digits first
                var match = Regex.Match(promptText, @"\d+");
                if (match.Success)
                    return int.Parse(match.Value);

                // Fall back to number words from language file
                int wordNum = LocaleManager.Instance.TryParseNumberWord(promptText);
                if (wordNum > 0)
                    return wordNum;
            }
            return 1;
        }

        /// <summary>
        /// Returns the selection state suffix for a card (e.g. ", selected" or "").
        /// Used by ZoneNavigator to announce selection state during zone navigation.
        /// Also checks for selection mode transition to announce on first detection.
        /// </summary>
        public string GetSelectionStateText(GameObject card)
        {
            bool active = IsAnySelectionActive();
            CheckSelectionModeTransition(active);
            if (!active) return "";
            return IsCardSelected(card) ? $", {Strings.Selected}" : "";
        }

        /// <summary>
        /// Returns true if selection mode (discard, exile choice, etc.) is currently active.
        /// Used by ZoneNavigator to adjust card indexing.
        /// </summary>
        public bool IsInSelectionMode() => IsSelectionModeActive();

        /// <summary>
        /// Returns true if the given card is currently selected (has visual selection indicator).
        /// Used by ZoneNavigator to determine selectable card count during discard.
        /// </summary>
        public bool IsCardCurrentlySelected(GameObject card) => IsCardSelected(card);

        /// <summary>
        /// Attempts to toggle selection on a card if selection mode (discard, exile, etc.) is active.
        /// Called by ZoneNavigator when the user presses Enter on a hand card navigated via zone shortcuts.
        /// Returns true if selection was handled, false if not in selection mode.
        /// </summary>
        public bool TryToggleSelection(GameObject card)
        {
            // Per-card rather than mode-wide for the payment case: only take over Enter for
            // a card the workflow actually accepts, so anything else still falls through to
            // ZoneNavigator's normal play path.
            if (!IsSelectionModeActive() && !IsPaymentClickTarget(card)) return false;

            int preClickCount = GetSubmitButtonInfo()?.count ?? -1;
            string cardName = CardDetector.GetCardName(card) ?? card.name;
            bool wasSelected = IsCardSelected(card);
            Log.Msg("HotHighlightNavigator", $"Zone nav toggling selection: {cardName} on {card.name} (was selected: {wasSelected})");

            // Use position-aware click for battlefield cards to avoid hitting
            // wrong card in visual stacks (e.g. multiple Islands)
            string zone = DetectZone(card);
            bool refused = zone == "Hand" && StackInteractionBridge.WorkflowRefusesClick(card);
            var result = (zone == "Battlefield")
                ? ClickBattlefieldCard(card)
                : UIActivator.SimulatePointerClick(card);
            if (zone == "Battlefield")
                _battlefieldNavigator?.MarkDirty();
            if (result.Success)
                MelonCoroutines.Start(AnnounceSelectionToggleDelayed(cardName, wasSelected, preClickCount, zone == "Battlefield" ? card.name : null,
                    refusedCard: refused ? card : null));
            else
                _announcer.Announce(Strings.CouldNotSelect(cardName), AnnouncementPriority.High);

            return true;
        }

        #endregion
    }

    /// <summary>
    /// Represents a highlighted item (card or player).
    /// </summary>
    public class HighlightedItem
    {
        public GameObject GameObject { get; set; }
        public string Name { get; set; }
        public string Zone { get; set; }
        public string HighlightType { get; set; }
        public bool IsOpponent { get; set; }
        public bool IsPlayer { get; set; }
        public string CardType { get; set; }
        public string PowerToughness { get; set; }
        public bool IsPromptButton { get; set; }
    }
}
