using System;
using UnityEngine;
using MelonLoader;
using AccessibleArena.Core.Interfaces;
using AccessibleArena.Core.Models;
using AccessibleArena.Core.Utils;

namespace AccessibleArena.Core.Services
{
    /// <summary>
    /// Guards against accidental phase-skip in two situations:
    ///   (a) Untapped lands during the player's own main phase.
    ///   (b) Untapped creatures with no blockers assigned during Declare Blockers.
    ///
    /// Intercepts at TWO levels:
    /// 1. SendSubmitEventToSelectedObject prefix — blocks Unity EventSystem's Submit dispatch.
    ///    This is the method that actually clicks the pass button. MTGA's input module may
    ///    NOT use Input.GetButtonDown, so patching Input methods alone is insufficient.
    /// 2. KeyInput.GetKeyDown(Space) postfix — blocks KeyboardManager and direct callers.
    ///
    /// Uses release-tracking to prevent oscillation: after showing warning, blocks all
    /// frames until Space is released. Next press after release confirms pass.
    /// </summary>
    public static class PhaseSkipGuard
    {
        private struct GuardContext
        {
            public string Key;            // Identifier for state tracking; differs across guarded contexts.
            public string WarningMessage; // Localized message announced when warning fires.
            public bool BypassFullControl;
        }

        private static bool _warningShown;
        private static string _warningPhase;
        private static bool _waitingForRelease;
        private static bool _confirmed;       // Pass was confirmed — suppress until phase changes
        private static string _confirmedPhase;
        private static bool _modalActiveDuringPress; // True if a modal was active at any point during the current Space hold
        private static bool _selectionDuringPress;   // Same for a selection prompt (discard, choose cards)
        private static PriorityController _priorityController;
        private static Func<bool> _isModalNavigatorActive;

        // Frame-cached decision so multiple calls per frame are consistent
        private static int _lastDecisionFrame = -1;
        private static bool _blockThisFrame;

        public static void SetPriorityController(PriorityController pc) => _priorityController = pc;

        /// <summary>
        /// Sets a callback that returns true when a modal sub-navigator (browser, chooseX)
        /// is active. Space should pass through to those navigators, not trigger the guard.
        /// </summary>
        public static void SetModalNavigatorCheck(Func<bool> check) => _isModalNavigatorActive = check;

        /// <summary>
        /// Sets a callback that returns true when an in-place selection prompt (discard,
        /// sacrifice, choose cards in hand or on the battlefield) is up, i.e. the primary
        /// prompt button is a counted submit rather than a pass. Space then submits the
        /// selection, so the mana warning must not fire.
        /// </summary>
        public static void SetSelectionPromptCheck(Func<bool> check) => _isSelectionPromptActive = check;
        private static Func<bool> _isSelectionPromptActive;

        /// <summary>
        /// Per-frame release poll. Must be called every frame (from OnUpdate) so
        /// `_waitingForRelease` clears even when none of the hook-driven paths
        /// (PublishKeyUp, SendSubmit, GetKeyDown) happen to fire on the release frame.
        /// Without this, blocking `KeyInput.GetKeyDown(Space)` globally can prevent MTGA's
        /// KeyboardManager from tracking the press, so it never fires a matching KeyUp,
        /// and `_waitingForRelease` stays stuck until the turn timer forces a phase change.
        /// </summary>
        public static void Poll()
        {
            bool spaceDown = KeyInput.GetKey(KeyCode.Space);

            // Track modal-active-during-press: if a modal was up at any point
            // while Space is held, the whole press belongs to that modal. Guards
            // against the browser-closes-mid-press race (see ShouldBlock).
            if (!spaceDown)
                _selectionDuringPress = false;
            else if (!_selectionDuringPress && _isSelectionPromptActive?.Invoke() == true)
                _selectionDuringPress = true;

            if (!spaceDown)
                _modalActiveDuringPress = false;
            else if (_isModalNavigatorActive?.Invoke() == true)
                _modalActiveDuringPress = true;

            if (_waitingForRelease && !spaceDown)
            {
                _waitingForRelease = false;
                Log.Msg("PhaseSkipGuard", "Space released (polled) — next press will confirm");
            }
        }

        /// <summary>
        /// Called from SendSubmitEventToSelectedObject prefix and GetKeyDown postfix.
        /// Returns true if Space should be blocked (warning shown or key still held).
        /// Returns false if Space should pass through (not applicable, or confirming press).
        /// </summary>
        public static bool ShouldBlock()
        {
            // Cache decision per frame — called from multiple hooks
            int frame = Time.frameCount;
            if (frame == _lastDecisionFrame) return _blockThisFrame;
            _lastDecisionFrame = frame;
            _blockThisFrame = false;

            // Setting disabled — clear any pending state to avoid stuck blocking
            if (!(AccessibleArenaMod.Instance?.Settings?.PhaseSkipWarning ?? true))
            {
                if (_warningShown || _waitingForRelease)
                    Reset();
                return false;
            }

            // Track key release: once Space is released after warning, allow next press.
            // Block on the release frame too — the confirm must be a NEW key-down.
            if (_waitingForRelease)
            {
                if (!KeyInput.GetKey(KeyCode.Space))
                {
                    _waitingForRelease = false;
                    Log.Msg("PhaseSkipGuard", "Space released — next press will confirm");
                }
                // Block whether still held OR just released (require new press to confirm)
                _blockThisFrame = true;
                return true;
            }

            // Don't interfere when a modal sub-navigator (browser, chooseX) owns Space.
            // Also bypass if a modal was active at any point during the current Space
            // press — the browser can confirm+close within the same press, and by the
            // time KeyboardManager's pass-phase hook runs, IsActive is already false.
            if (_isModalNavigatorActive?.Invoke() == true) return false;
            if (_modalActiveDuringPress) return false;

            var duelAnnouncer = DuelAnnouncer.Instance;
            if (duelAnnouncer == null) return false;

            var context = GetGuardContext(duelAnnouncer);
            string contextKey = context?.Key;

            // After user confirmed pass, suppress until context actually changes.
            // The server takes ~200ms to process the pass — state is still warning-worthy
            // during that window, which would re-trigger the warning.
            if (_confirmed)
            {
                if (contextKey != _confirmedPhase)
                    _confirmed = false; // Context changed, allow future warnings
                else
                    return false; // Same context, don't re-warn
            }

            // Auto-clear warning if context changed since it was shown
            if (_warningShown && contextKey != _warningPhase)
            {
                _warningShown = false;
                _waitingForRelease = false;
            }

            if (context == null) return false;
            var ctx = context.Value;

            // This press submitted a selection, which closed while Space was still down. It is
            // used up: keep it from the game, but there is no pass to warn about.
            if (_selectionDuringPress && ctx.Key.StartsWith("Main:"))
            {
                _blockThisFrame = true;
                return true;
            }

            if (_warningShown)
            {
                // Second press after release — confirm pass, suppress re-evaluation
                _warningShown = false;
                _warningPhase = null;
                _confirmed = true;
                _confirmedPhase = contextKey;
                Log.Msg("PhaseSkipGuard", $"Confirmed ({contextKey}) — allowing pass");
                return false;
            }

            // Don't warn when full control is already active (only for contexts where
            // full control implies the user is intentionally managing each priority pass).
            if (!ctx.BypassFullControl && _priorityController != null &&
                (_priorityController.IsFullControlEnabled() || _priorityController.IsFullControlLocked()))
                return false;

            // First press while in a guarded context — warn and block until released
            _warningShown = true;
            _warningPhase = contextKey;
            _waitingForRelease = true;
            _blockThisFrame = true;

            var announcer = AccessibleArenaMod.Instance?.Announcer;
            announcer?.Announce(ctx.WarningMessage, AnnouncementPriority.High);
            Log.Msg("PhaseSkipGuard", $"Warning shown ({contextKey}) — blocking until Space released and pressed again");
            return true;
        }

        private static GuardContext? GetGuardContext(DuelAnnouncer duelAnnouncer)
        {
            string phase = duelAnnouncer.CurrentPhase;

            // Main phase + user turn + untapped lands
            if ((phase == "Main1" || phase == "Main2") && duelAnnouncer.IsUserTurn)
            {
                // A selection prompt's Space submits the selection, it doesn't pass
                // priority — nothing to warn about. Only the mana warning is exempted;
                // the declare-blockers context below keeps its own rules.
                if (_isSelectionPromptActive?.Invoke() == true)
                    return null;

                if (HasUntappedPlayerLands())
                {
                    return new GuardContext
                    {
                        Key = "Main:" + phase,
                        WarningMessage = Strings.PhaseSkipGuard_Warning,
                        BypassFullControl = false,
                    };
                }
                return null;
            }

            // Declare blockers + untapped creatures + no blocker yet assigned.
            // Only fires on the opponent's turn — that's when the user is the defending
            // player and can actually declare blockers. On the user's own turn the
            // opponent does the blocking, so a Space-skip there isn't a missed action.
            if (duelAnnouncer.IsInDeclareBlockersPhase && !duelAnnouncer.IsUserTurn)
            {
                var (hasUntappedCreature, hasAssignedBlocker) = ScanPlayerCreaturesForBlockerGuard();
                if (hasUntappedCreature && !hasAssignedBlocker)
                {
                    return new GuardContext
                    {
                        Key = "DeclareBlock",
                        WarningMessage = Strings.BlockSkipGuard_Warning,
                        BypassFullControl = true,
                    };
                }
                return null;
            }

            return null;
        }

        /// <summary>
        /// Reset state on duel end or deactivation.
        /// </summary>
        public static void Reset()
        {
            _warningShown = false;
            _warningPhase = null;
            _waitingForRelease = false;
            _confirmed = false;
            _confirmedPhase = null;
            _modalActiveDuringPress = false;
            _blockThisFrame = false;
            _lastDecisionFrame = -1;
            // Do not clear _isModalNavigatorActive — it is wired once from DuelNavigator's
            // constructor and must survive duel-end resets. Clearing it caused browsers
            // to lose their Space bypass in every duel after the first.
        }

        private static bool HasUntappedPlayerLands()
        {
            var battlefieldHolder = DuelHolderCache.GetHolder("BattlefieldCardHolder");
            if (battlefieldHolder == null) return false;

            foreach (Transform child in battlefieldHolder.GetComponentsInChildren<Transform>(true))
            {
                if (child == null || !child.gameObject.activeInHierarchy) continue;
                var go = child.gameObject;
                if (!CardDetector.IsCard(go)) continue;
                var (_, isLand, isOpponent) = CardDetector.GetCardCategory(go);
                if (!isLand || isOpponent) continue;
                if (!CardStateProvider.GetIsTappedFromCard(go)) return true;
            }
            return false;
        }

        private static (bool hasUntappedCreature, bool hasAssignedBlocker) ScanPlayerCreaturesForBlockerGuard()
        {
            var battlefieldHolder = DuelHolderCache.GetHolder("BattlefieldCardHolder");
            if (battlefieldHolder == null) return (false, false);

            bool hasUntappedCreature = false;
            foreach (Transform child in battlefieldHolder.GetComponentsInChildren<Transform>(true))
            {
                if (child == null || !child.gameObject.activeInHierarchy) continue;
                var go = child.gameObject;
                if (!CardDetector.IsCard(go)) continue;
                var (isCreature, _, isOpponent) = CardDetector.GetCardCategory(go);
                if (!isCreature || isOpponent) continue;
                // Any blocker already assigned → user is committing real blocks, not "no blocks".
                if (CardStateProvider.GetIsBlockingFromCard(go))
                    return (false, true);
                if (!CardStateProvider.GetIsTappedFromCard(go))
                    hasUntappedCreature = true;
            }
            return (hasUntappedCreature, false);
        }
    }
}
