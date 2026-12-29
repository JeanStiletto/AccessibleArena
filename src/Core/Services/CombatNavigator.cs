using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MelonLoader;
using AccessibleArena.Core.Interfaces;
using AccessibleArena.Core.Models;
using System.Collections.Generic;
using AccessibleArena.Core.Utils;

namespace AccessibleArena.Core.Services
{
    /// <summary>
    /// Handles combat phase navigation.
    /// During Declare Attackers phase:
    /// - Space presses "All Attack" or "X Attack" button
    /// - Backspace presses "No Attacks" button
    /// - Announces attacker selection state when navigating battlefield cards
    /// During Declare Blockers phase:
    /// - Space presses confirm button (X Blocker / Next)
    /// - Backspace presses "No Blocks" or "Cancel Blocks" button
    /// - Tracks selected blockers and announces combined power/toughness
    /// </summary>
    public class CombatNavigator
    {
        private readonly IAnnouncementService _announcer;
        private readonly DuelAnnouncer _duelAnnouncer;

        // Track selected blockers by instance ID for change detection
        private HashSet<int> _previousSelectedBlockerIds = new HashSet<int>();
        private Dictionary<int, GameObject> _previousSelectedBlockerObjects = new Dictionary<int, GameObject>();

        // Track assigned blockers (IsBlocking) by instance ID for change detection
        private HashSet<int> _previousAssignedBlockerIds = new HashSet<int>();
        private Dictionary<int, GameObject> _previousAssignedBlockerObjects = new Dictionary<int, GameObject>();

        // Track if we were in blockers phase last frame (to reset on phase change)
        private bool _wasInBlockersPhase = false;

        // Throttle blocker scanning (expensive FindObjectsOfType + GetComponentsInChildren)
        private const float BlockerScanIntervalSeconds = 0.15f;
        private float _lastBlockerScanTime;

        // Delayed confirm hint for NPE blocker assignment
        private float _confirmHintTime;
        private bool _confirmHintPending;

        public bool IsInCombatPhase => _duelAnnouncer.IsInDeclareAttackersPhase || _duelAnnouncer.IsInDeclareBlockersPhase;

        public CombatNavigator(IAnnouncementService announcer, DuelAnnouncer duelAnnouncer)
        {
            _announcer = announcer;
            _duelAnnouncer = duelAnnouncer;
        }

        // Debug flag for logging attacker card children (set to true for debugging)
        private bool _debugAttackerCards = false;

        /// <summary>
        /// Checks if a creature is currently selected/declared as an attacker.
        /// Uses model data first, falls back to UI child scan for transitional states.
        /// </summary>
        public bool IsCreatureAttacking(GameObject card)
        {
            if (card == null) return false;

            // Model-based check (authoritative)
            if (CardStateProvider.GetIsAttackingFromCard(card))
                return true;

            // Debug: Log relevant children to find the exact indicator
            if (_debugAttackerCards && _duelAnnouncer.IsInDeclareAttackersPhase)
            {
                LogAttackerRelevantChildren(card);
            }

            // UI fallback for transitional states (Lobbed animations, etc.)
            foreach (Transform child in card.GetComponentsInChildren<Transform>(true))
            {
                if (!child.gameObject.activeInHierarchy)
                    continue;

                if (child.name.Contains("Declared") ||
                    child.name.Contains("Selected") ||
                    child.name.Contains("Lobbed"))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Debug: Logs children related to attack state to find the right indicator.
        /// Only logs children within CombatIcon_AttackerFrame and other relevant areas.
        /// </summary>
        private void LogAttackerRelevantChildren(GameObject card)
        {
            Log.Msg("CombatNavigator", $"=== ATTACKER DEBUG: {card.name} ===");

            foreach (Transform child in card.GetComponentsInChildren<Transform>(true))
            {
                string childName = child.name;

                // Only log potentially relevant children to reduce noise
                if (childName.Contains("Combat") ||
                    childName.Contains("Attack") ||
                    childName.Contains("Select") ||
                    childName.Contains("Declare") ||
                    childName.Contains("Lob") ||
                    childName.Contains("Tap") ||
                    childName.Contains("Is"))
                {
                    string status = child.gameObject.activeInHierarchy ? "ACTIVE" : "inactive";
                    Log.Msg("CombatNavigator", $"  [{status}] {childName}");
                }
            }
        }

        /// <summary>
        /// Checks if a creature is currently assigned as a blocker.
        /// Uses model data first, falls back to UI child scan.
        /// </summary>
        public bool IsCreatureBlocking(GameObject card)
        {
            if (card == null) return false;

            // Model-based check (authoritative)
            if (CardStateProvider.GetIsBlockingFromCard(card))
                return true;

            // UI fallback - "IsBlocking" child is ACTIVE when assigned as a blocker
            foreach (Transform child in card.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "IsBlocking" && child.gameObject.activeInHierarchy)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Checks if a creature is currently selected (highlighted) as a potential blocker.
        /// This is different from IsCreatureBlocking - selected means the player clicked on it
        /// but hasn't yet assigned it to block a specific attacker.
        /// </summary>
        public bool IsCreatureSelectedAsBlocker(GameObject card)
        {
            if (card == null) return false;

            // A creature is selected as a blocker if it has both:
            // 1. CombatIcon_BlockerFrame (can block)
            // 2. SelectedHighlightBattlefield (currently selected)
            bool hasBlockerFrame = false;
            bool hasSelectedHighlight = false;

            foreach (Transform child in card.GetComponentsInChildren<Transform>(true))
            {
                if (!child.gameObject.activeInHierarchy)
                    continue;

                if (child.name.Contains("CombatIcon_BlockerFrame"))
                    hasBlockerFrame = true;

                if (child.name.Contains("SelectedHighlightBattlefield"))
                    hasSelectedHighlight = true;
            }

            return hasBlockerFrame && hasSelectedHighlight;
        }

        private List<GameObject> FindSelectedBlockers() => FindCardsByPredicate(IsCreatureSelectedAsBlocker);
        private List<GameObject> FindAssignedBlockers() => FindCardsByPredicate(IsCreatureBlocking);

        /// <summary>
        /// Finds all CDC (card) GameObjects on the battlefield matching a predicate.
        /// Uses DuelHolderCache to avoid full scene scan.
        /// </summary>
        private List<GameObject> FindCardsByPredicate(System.Func<GameObject, bool> predicate)
        {
            var results = new List<GameObject>();
            var holder = DuelHolderCache.GetHolder("BattlefieldCardHolder");
            if (holder == null) return results;

            foreach (Transform child in holder.GetComponentsInChildren<Transform>(true))
            {
                if (child == null || !child.gameObject.activeInHierarchy)
                    continue;
                if (!child.name.StartsWith("CDC "))
                    continue;
                if (predicate(child.gameObject))
                    results.Add(child.gameObject);
            }
            return results;
        }

        /// <summary>
        /// Parses power and toughness from a card.
        /// Returns (power, toughness) or (0, 0) if not a creature or can't parse.
        /// </summary>
        private (int power, int toughness) GetPowerToughness(GameObject card)
        {
            if (card == null) return (0, 0);

            var info = CardDetector.ExtractCardInfo(card);
            if (string.IsNullOrEmpty(info.PowerToughness))
                return (0, 0);

            // Parse "X/Y" format
            var parts = info.PowerToughness.Split('/');
            if (parts.Length != 2)
                return (0, 0);

            if (int.TryParse(parts[0].Trim(), out int power) &&
                int.TryParse(parts[1].Trim(), out int toughness))
            {
                return (power, toughness);
            }

            return (0, 0);
        }

        /// <summary>
        /// Calculates combined power and toughness for a list of blockers.
        /// </summary>
        private (int totalPower, int totalToughness) CalculateCombinedStats(List<GameObject> blockers)
        {
            int totalPower = 0;
            int totalToughness = 0;

            foreach (var blocker in blockers)
            {
                var (power, toughness) = GetPowerToughness(blocker);
                totalPower += power;
                totalToughness += toughness;
            }

            return (totalPower, totalToughness);
        }

        /// <summary>
        /// Updates blocker selection tracking and announces changes.
        /// Should be called each frame during declare blockers phase.
        /// Tracks both selected blockers (potential) and assigned blockers (confirmed).
        /// </summary>
        public void UpdateBlockerSelection()
        {
            bool isInBlockersPhase = _duelAnnouncer.IsInDeclareBlockersPhase;

            // Reset tracking only when ENTERING blockers phase, not when exiting.
            // The game can momentarily fire phase events during blocker assignment
            // that make IsInDeclareBlockersPhase return False briefly. If we reset
            // on "exit", we lose track of assigned blockers and can't assign more.
            if (isInBlockersPhase && !_wasInBlockersPhase)
            {
                _previousSelectedBlockerIds.Clear();
                _previousSelectedBlockerObjects.Clear();
                _previousAssignedBlockerIds.Clear();
                _previousAssignedBlockerObjects.Clear();
                _confirmHintPending = false;
                Log.Msg("CombatNavigator", "Entering blockers phase, tracking reset");
            }
            _wasInBlockersPhase = isInBlockersPhase;

            // Fire delayed confirm hint after blocker assignment (NPE only)
            if (_confirmHintPending && isInBlockersPhase && Time.time >= _confirmHintTime)
            {
                _confirmHintPending = false;
                string confirmText = LocaleManager.Instance.Get("NPE_Hint_ConfirmBlocks");
                if (!string.IsNullOrEmpty(confirmText))
                {
                    Log.Msg("CombatNavigator", "Announcing blocker confirm hint");
                    _announcer.Announce(confirmText, AnnouncementPriority.High);
                }
            }

            // Only track during blockers phase
            if (!isInBlockersPhase)
                return;

            // Throttle: blocker scans are expensive, only run every ~150ms
            if (Time.time - _lastBlockerScanTime < BlockerScanIntervalSeconds)
                return;
            _lastBlockerScanTime = Time.time;

            // Get current assigned blockers (IsBlocking active)
            var currentAssigned = FindAssignedBlockers();
            var currentAssignedIds = new HashSet<int>();
            foreach (var blocker in currentAssigned)
            {
                currentAssignedIds.Add(blocker.GetInstanceID());
            }

            // Check if assigned blockers changed
            if (!currentAssignedIds.SetEquals(_previousAssignedBlockerIds))
            {
                // Find newly assigned blockers
                var newlyAssigned = new List<GameObject>();
                foreach (var blocker in currentAssigned)
                {
                    if (!_previousAssignedBlockerIds.Contains(blocker.GetInstanceID()))
                    {
                        newlyAssigned.Add(blocker);
                    }
                }

                // Newly assigned blockers - just log and clear selected tracking
                // (state change watcher on the attacker announces "blocked by X" which is more informative)
                if (newlyAssigned.Count > 0)
                {
                    Log.Msg("CombatNavigator", $"Blockers assigned: {newlyAssigned.Count}");
                    _previousSelectedBlockerIds.Clear();
                    _previousSelectedBlockerObjects.Clear();

                    // In NPE, schedule a delayed confirm hint so the user knows how to submit
                    if (_duelAnnouncer.IsNPETutorial)
                    {
                        _confirmHintPending = true;
                        _confirmHintTime = Time.time + 1.0f;
                    }
                }

                // Find removed assigned blockers and announce
                foreach (var prevId in _previousAssignedBlockerIds)
                {
                    if (!currentAssignedIds.Contains(prevId) && _previousAssignedBlockerObjects.TryGetValue(prevId, out var removedBlocker) && removedBlocker != null)
                    {
                        var info = CardDetector.ExtractCardInfo(removedBlocker);
                        string blockerName = info.Name ?? Models.Strings.GameCreature;
                        Log.Msg("CombatNavigator", $"Blocker unassigned: {blockerName}");
                        _announcer.Announce($"{blockerName}, {Models.Strings.Combat_CanBlock}", AnnouncementPriority.High);
                    }
                }

                // Update assigned tracking
                _previousAssignedBlockerIds = currentAssignedIds;
                _previousAssignedBlockerObjects.Clear();
                foreach (var blocker in currentAssigned)
                    _previousAssignedBlockerObjects[blocker.GetInstanceID()] = blocker;
            }

            // Get current selected blockers (not yet assigned)
            var currentSelected = FindSelectedBlockers();
            var currentSelectedIds = new HashSet<int>();
            foreach (var blocker in currentSelected)
            {
                // Only track if not already assigned
                if (!currentAssignedIds.Contains(blocker.GetInstanceID()))
                {
                    currentSelectedIds.Add(blocker.GetInstanceID());
                }
            }

            // Check if selection changed
            if (!currentSelectedIds.SetEquals(_previousSelectedBlockerIds))
            {
                // Get the blockers that are selected but not assigned
                var selectedNotAssigned = new List<GameObject>();
                foreach (var blocker in currentSelected)
                {
                    if (!currentAssignedIds.Contains(blocker.GetInstanceID()))
                    {
                        selectedNotAssigned.Add(blocker);
                    }
                }

                // Selection changed - announce new combined stats
                if (selectedNotAssigned.Count > 0)
                {
                    var (totalPower, totalToughness) = CalculateCombinedStats(selectedNotAssigned);
                    string announcement = Models.Strings.Combat_PTBlocking(totalPower, totalToughness);
                    Log.Msg("CombatNavigator", $"Blocker selection changed: {selectedNotAssigned.Count} blockers, {announcement}");
                    _announcer.Announce(announcement, AnnouncementPriority.High);
                }
                else if (_previousSelectedBlockerIds.Count > 0)
                {
                    // Announce deselected blockers by name
                    foreach (var prevId in _previousSelectedBlockerIds)
                    {
                        if (_previousSelectedBlockerObjects.TryGetValue(prevId, out var deselected) && deselected != null)
                        {
                            var info = CardDetector.ExtractCardInfo(deselected);
                            string blockerName = info.Name ?? Models.Strings.GameCreature;
                            Log.Msg("CombatNavigator", $"Blocker deselected: {blockerName}");
                            _announcer.Announce($"{blockerName}, {Models.Strings.Combat_CanBlock}", AnnouncementPriority.High);
                        }
                    }
                }

                // Update tracking
                _previousSelectedBlockerIds = currentSelectedIds;
                _previousSelectedBlockerObjects.Clear();
                foreach (var blocker in currentSelected)
                {
                    if (!currentAssignedIds.Contains(blocker.GetInstanceID()))
                        _previousSelectedBlockerObjects[blocker.GetInstanceID()] = blocker;
                }
            }
        }

        /// <summary>
        /// Gets text to append to card announcement indicating active states.
        /// Uses model data for attacking/blocking/tapped with relationship names,
        /// and UI scan for frames and selection state.
        /// </summary>
        public string GetCombatStateText(GameObject card)
        {
            if (card == null) return "";

            var states = new List<string>();
            bool hasAttackerFrame = false;
            bool hasBlockerFrame = false;
            bool isSelected = false;

            // Model-based state (authoritative)
            bool isAttacking = CardStateProvider.GetIsAttackingFromCard(card);
            bool isBlocking = CardStateProvider.GetIsBlockingFromCard(card);
            bool isTapped = CardStateProvider.GetIsTappedFromCard(card);

            // UI scan for frames, selection (still needed for "can block"/"can attack" etc.)
            foreach (Transform child in card.GetComponentsInChildren<Transform>(true))
            {
                // UI fallback for attacking/blocking if model didn't detect
                if (!isAttacking && child.name == "IsAttacking" && child.gameObject.activeInHierarchy)
                    isAttacking = true;
                if (!isBlocking && child.name == "IsBlocking" && child.gameObject.activeInHierarchy)
                    isBlocking = true;

                if (!child.gameObject.activeInHierarchy)
                    continue;

                if (child.name.Contains("CombatIcon_AttackerFrame"))
                    hasAttackerFrame = true;
                if (child.name.Contains("CombatIcon_BlockerFrame"))
                    hasBlockerFrame = true;
                if (child.name.Contains("SelectedHighlightBattlefield"))
                    isSelected = true;
            }

            // Attacking states (priority: is attacking > selected to attack > can attack)
            if (isAttacking)
            {
                // Determine attacking text: "attacking" or "attacking {target}" for non-player targets
                string attackText = GetAttackTargetText(card) ?? Models.Strings.Combat_Attacking;

                // Try to resolve who is blocking this attacker
                string blockedByText = GetBlockedByText(card);
                if (!string.IsNullOrEmpty(blockedByText))
                    states.Add($"{attackText}, {blockedByText}");
                else
                    states.Add(attackText);
            }
            else if (hasAttackerFrame && isSelected && _duelAnnouncer.IsInDeclareAttackersPhase)
                states.Add(Models.Strings.Combat_Attacking);
            else if (hasAttackerFrame && _duelAnnouncer.IsInDeclareAttackersPhase)
                states.Add(Models.Strings.Combat_CanAttack);
            // Model-based fallback: CombatIcon_AttackerFrame can be delayed on newly created tokens.
            // Check model data directly - creature can attack if no summoning sickness and not tapped.
            else if (!hasAttackerFrame && _duelAnnouncer.IsInDeclareAttackersPhase
                     && !isTapped && !CardStateProvider.GetHasSummoningSicknessFromCard(card))
                states.Add(Models.Strings.Combat_CanAttack);

            // Blocking states (priority: is blocking > selected to block > can block)
            if (isBlocking)
            {
                // Try to resolve what this blocker is blocking
                string blockingText = GetBlockingText(card);
                if (!string.IsNullOrEmpty(blockingText))
                    states.Add(blockingText);
                else
                    states.Add(Models.Strings.Combat_BlockingSimple);
            }
            else if (hasBlockerFrame && isSelected)
                states.Add(Models.Strings.Combat_SelectedToBlock);
            else if (hasBlockerFrame && _duelAnnouncer.IsInDeclareBlockersPhase)
                states.Add(Models.Strings.Combat_CanBlock);

            // Show tapped state only if not attacking (attackers are always tapped)
            if (isTapped && !isAttacking)
                states.Add(Models.Strings.Combat_Tapped);

            // Show summoning sickness on creatures and vehicles (relevant for attack/tap eligibility)
            // Skip during declare blockers - summoning sickness doesn't affect blocking
            if (!_duelAnnouncer.IsInDeclareBlockersPhase
                && CardStateProvider.GetHasSummoningSicknessFromCard(card)
                && CardStateProvider.IsCreatureOrVehicleCard(card))
                states.Add(Models.Strings.Combat_SummoningSickness);

            if (states.Count == 0)
                return "";

            return ", " + string.Join(", ", states);
        }

        /// <summary>
        /// Gets the attack target text for an attacking creature.
        /// Returns null if the creature is attacking the opponent (default case).
        /// Returns "attacking {CardName}" if attacking a planeswalker or battle.
        /// </summary>
        private string GetAttackTargetText(GameObject card)
        {
            try
            {
                var cdc = CardModelProvider.GetDuelSceneCDC(card);
                if (cdc == null) return null;
                var model = CardModelProvider.GetCardModel(cdc);
                if (model == null) return null;
                uint targetId = CardStateProvider.GetAttackTargetId(model);
                if (targetId == 0) return null;

                // Try to resolve as a card on the battlefield (planeswalker, battle)
                string targetName = CardStateProvider.ResolveInstanceIdToName(targetId);
                if (!string.IsNullOrEmpty(targetName))
                    return Models.Strings.Combat_AttackingTarget(targetName);
            }
            catch { /* Reflection may fail on different game versions */ }
            return null;
        }

        private string GetBlockingText(GameObject card)
            => GetCombatRelationText(card, CardStateProvider.GetBlockingIds, Models.Strings.Combat_Blocking);

        private string GetBlockedByText(GameObject card)
        {
            try
            {
                var cdc = CardModelProvider.GetDuelSceneCDC(card);
                if (cdc == null) return null;
                var model = CardModelProvider.GetCardModel(cdc);
                if (model == null) return null;
                var ids = CardStateProvider.GetBlockedByIds(model);
                if (ids.Count == 0) return null;
                var names = new List<string>();
                foreach (var id in ids)
                {
                    string nameWithPT = CardStateProvider.ResolveInstanceIdToNameWithPT(id);
                    if (!string.IsNullOrEmpty(nameWithPT))
                        names.Add(nameWithPT);
                }
                if (names.Count == 0) return null;
                if (names.Count == 1)
                    return Models.Strings.Combat_BlockedBy(names[0]);
                if (names.Count == 2)
                    return Models.Strings.Combat_BlockedByTwo(names[0], names[1]);
                string allButLast = string.Join(", ", names.GetRange(0, names.Count - 1));
                return Models.Strings.Combat_BlockedByMany(allButLast, names[names.Count - 1]);
            }
            catch { return null; }
        }

        /// <summary>
        /// Resolves combat relationship IDs (blocking/blocked-by) to card names.
        /// Returns formatted text like "blocking Angel" or "blocked by Cat and Bear".
        /// </summary>
        private string GetCombatRelationText(
            GameObject card,
            System.Func<object, List<uint>> getIds,
            System.Func<string, string> formatText)
        {
            try
            {
                var cdc = CardModelProvider.GetDuelSceneCDC(card);
                if (cdc == null) return null;
                var model = CardModelProvider.GetCardModel(cdc);
                if (model == null) return null;

                var ids = getIds(model);
                if (ids.Count == 0) return null;

                var names = new List<string>();
                foreach (var id in ids)
                {
                    string name = CardStateProvider.ResolveInstanceIdToNameWithPT(id);
                    if (!string.IsNullOrEmpty(name))
                        names.Add(name);
                }

                if (names.Count == 0) return null;
                return formatText(Models.Strings.ListAnd(names));
            }
            catch { /* Combat state reflection may fail if card model changed */ }
            return null;
        }

        /// <summary>
        /// Handles input during combat phases and main phase pass/next.
        /// Returns true if input was consumed.
        /// </summary>
        public bool HandleInput()
        {
            // Track blocker selection changes per frame
            UpdateBlockerSelection();

            // Handle Declare Attackers phase
            if (_duelAnnouncer.IsInDeclareAttackersPhase)
            {
                if (KeyInput.GetKeyDown(KeyCode.Backspace) || KeyInput.GetKeyDown(KeyCode.Space))
                {
                    // Guard: if primary button has no text, the UI is in a transitional state
                    // (e.g. NPE tutorial animation in progress). Clicking buttons now can
                    // desync game state and lock the tutorial. Consume the key and wait.
                    if (!HasPrimaryButtonText())
                    {
                        Log.Msg("CombatNavigator", "Ignoring combat input - primary button has no text (UI transitioning)");
                        return true;
                    }

                    if (KeyInput.GetKeyDown(KeyCode.Backspace))
                        return TryClickSecondaryButton();
                    return TryClickPrimaryButton();
                }
            }

            // Handle Declare Blockers phase
            if (_duelAnnouncer.IsInDeclareBlockersPhase)
            {
                bool backspaceDown = KeyInput.GetKeyDown(KeyCode.Backspace);
                bool spaceDown = KeyInput.GetKeyDown(KeyCode.Space);
                if (backspaceDown || spaceDown)
                {
                    if (!HasPrimaryButtonText())
                    {
                        Log.Msg("CombatNavigator", "Ignoring combat input - primary button has no text (UI transitioning)");
                        return true;
                    }

                    if (backspaceDown)
                        return TryClickSecondaryButton();

                    // The guard announces its own warning; consume the press so our click
                    // can't pass the phase underneath it. Frame-cached, so this stays
                    // consistent with the KeyboardManager/EventSystem hooks.
                    if (PhaseSkipGuard.ShouldBlock())
                        return true;

                    return TryClickPrimaryButton();
                }
            }

            // NOTE: Space during main phase is NOT handled here - the game handles it natively.
            // Previously we clicked the primary button on Space, but this caused double-pass
            // because both our click AND the game's native handler triggered.

            return false;
        }

        private bool TryClickPrimaryButton() => TryClickPromptButton(isPrimary: true);
        private bool TryClickSecondaryButton() => TryClickPromptButton(isPrimary: false);

        private bool HasPrimaryButtonText()
        {
            var button = FindPromptButton(isPrimary: true);
            if (button == null) return false;
            string text = UITextExtractor.GetButtonText(button);
            return !string.IsNullOrWhiteSpace(text);
        }

        /// <summary>
        /// Finds and clicks a prompt button (primary or secondary).
        /// Language-agnostic: identifies button by GameObject name, announces localized text.
        /// </summary>
        private bool TryClickPromptButton(bool isPrimary)
        {
            string kind = isPrimary ? "primary" : "secondary";
            var button = FindPromptButton(isPrimary);
            if (button == null)
            {
                Log.Msg("CombatNavigator", $"No {kind} button found");
                return false;
            }

            string buttonText = UITextExtractor.GetButtonText(button);
            Log.Msg("CombatNavigator", $"Clicking {kind} button: {buttonText}");

            var result = UIActivator.SimulatePointerClick(button);
            if (result.Success)
            {
                _announcer.Announce(buttonText, AnnouncementPriority.Normal);
                return true;
            }

            Log.Msg("CombatNavigator", $"{kind} button click failed");
            return false;
        }

        /// <summary>
        /// Finds a prompt button by type (primary or secondary).
        /// Language-agnostic: uses GameObject name pattern, not button text.
        /// When multiple buttons match (stale from previous phase + current),
        /// prefers the one with full parent CanvasGroup alpha (not fading out).
        /// </summary>
        private GameObject FindPromptButton(bool isPrimary)
        {
            string pattern = isPrimary ? "PromptButton_Primary" : "PromptButton_Secondary";

            GameObject bestMatch = null;
            float bestAlpha = -1f;

            foreach (var selectable in GameObject.FindObjectsOfType<Selectable>())
            {
                if (selectable == null || !selectable.gameObject.activeInHierarchy || !selectable.interactable)
                    continue;

                // Skip emote panel buttons
                if (IsInEmotePanel(selectable.gameObject))
                    continue;

                if (selectable.gameObject.name.Contains(pattern))
                {
                    // Check parent CanvasGroup alpha to skip stale buttons from previous phase
                    float alpha = GetParentCanvasGroupAlpha(selectable.gameObject);
                    if (alpha > bestAlpha)
                    {
                        bestAlpha = alpha;
                        bestMatch = selectable.gameObject;
                    }
                }
            }

            return bestMatch;
        }

        /// <summary>
        /// Gets the minimum CanvasGroup alpha from the button's parent hierarchy.
        /// Returns 1.0 if no CanvasGroup is found (fully visible).
        /// Stale buttons from previous phases typically have a parent fading to alpha 0.
        /// </summary>
        private float GetParentCanvasGroupAlpha(GameObject obj)
        {
            float minAlpha = 1f;
            Transform current = obj.transform.parent;
            int depth = 0;
            while (current != null && depth < 10)
            {
                var cg = current.GetComponent<CanvasGroup>();
                if (cg != null && cg.alpha < minAlpha)
                    minAlpha = cg.alpha;
                current = current.parent;
                depth++;
            }
            return minAlpha;
        }


        /// <summary>
        /// Checks if a GameObject is part of the emote/communication panel UI.
        /// Used to filter out emote buttons from combat button searches.
        /// </summary>
        private bool IsInEmotePanel(GameObject obj)
        {
            if (obj == null) return false;

            Transform current = obj.transform;
            int depth = 0;
            while (current != null && depth < 8)
            {
                string name = current.name;
                if (name.Contains("EmoteOptionsPanel") ||
                    name.Contains("CommunicationOptionsPanel") ||
                    name.Contains("EmoteView") ||
                    name.Contains("NavArrow"))
                {
                    return true;
                }
                current = current.parent;
                depth++;
            }
            return false;
        }
    }
}
