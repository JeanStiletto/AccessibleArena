using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using MelonLoader;
using AccessibleArena.Core.Interfaces;
using AccessibleArena.Core.Models;
using static AccessibleArena.Core.Utils.ReflectionUtils;
using AccessibleArena.Core.Utils;

namespace AccessibleArena.Core.Services
{
    /// <summary>
    /// Detects and navigates the View_ChooseXInterface popup that appears when
    /// casting X-cost spells, choosing any amount, or choosing a die roll.
    /// Polled from DuelNavigator at high priority (between mana picker and browser).
    /// Up/Down adjust by 1, PageUp/PageDown adjust by 5, Enter submits, Backspace cancels.
    /// Zone shortcuts (B, A, C, G, etc.) release focus so the user can browse zones;
    /// Tab reclaims ChooseX focus.
    /// </summary>
    public class ChooseXNavigator
    {
        private readonly IAnnouncementService _announcer;

        // Reflection cache
        private sealed class ChooseXHandles
        {
            public FieldInfo Root;
            public FieldInfo UpArrow;
            public FieldInfo DownArrow;
            public FieldInfo UpFiveArrow;
            public FieldInfo DownFiveArrow;
            public FieldInfo ButtonLabel;
            public FieldInfo ConfirmButton;
        }

        private static Type _viewType;
        private static bool _reflectionInitialized;
        private static bool _reflectionFailed;

        private static readonly ReflectionCache<ChooseXHandles> _chooseXCache = new ReflectionCache<ChooseXHandles>(
            builder: t => new ChooseXHandles
            {
                Root = t.GetField("_root", PrivateInstance),
                UpArrow = t.GetField("_upArrowButton", PrivateInstance),
                DownArrow = t.GetField("_downArrowButton", PrivateInstance),
                UpFiveArrow = t.GetField("_upFiveArrowButton", PrivateInstance),
                DownFiveArrow = t.GetField("_downFiveArrowButton", PrivateInstance),
                ButtonLabel = t.GetField("_buttonLabel", PrivateInstance),
                ConfirmButton = t.GetField("_confirmationButton", PrivateInstance),
            },
            validator: h => h.Root != null && h.UpArrow != null && h.DownArrow != null
                         && h.ButtonLabel != null && h.ConfirmButton != null,
            logTag: "ChooseXNavigator",
            logSubject: "View_ChooseXInterface");

        // State
        private bool _isActive;
        private bool _hasAnnounced;
        private bool _hasFocus; // Whether ChooseX has input focus (vs zone navigation)
        private MonoBehaviour _viewInstance;
        private object _workflow; // The game workflow behind the view, holds value and limits

        // Polling interval
        private float _lastScanTime;
        private const float ScanInterval = 0.1f;

        private const uint MaxAnnouncedLimit = 100;

        public bool IsActive => _isActive;

        public ChooseXNavigator(IAnnouncementService announcer)
        {
            _announcer = announcer;
        }

        /// <summary>
        /// Called every frame from DuelNavigator. Polls for open View_ChooseXInterface.
        /// </summary>
        public void Update()
        {
            if (_reflectionFailed)
                return;

            if (!_reflectionInitialized)
                InitializeReflection();

            if (_reflectionFailed || _viewType == null)
                return;

            float time = Time.time;
            if (time - _lastScanTime < ScanInterval)
                return;
            _lastScanTime = time;

            // Find active View_ChooseXInterface with active _root
            MonoBehaviour activeView = FindActiveView();

            if (activeView != null && !_isActive)
            {
                Enter(activeView);
            }
            else if (activeView == null && _isActive)
            {
                Exit();
            }
        }

        /// <summary>
        /// Handles keyboard input when active. Returns true if key was consumed.
        /// When ChooseX has focus: Up/Down = +1/-1, PageUp/PageDown = +5/-5.
        /// Tab always reclaims focus. Zone shortcuts release focus and pass through.
        /// Enter/Space = submit, Backspace = cancel (always consumed).
        /// </summary>
        public bool HandleInput()
        {
            if (!_isActive)
                return false;

            // Announce on first frame after entering
            if (!_hasAnnounced)
            {
                AnnounceEntry();
                _hasAnnounced = true;
            }

            // Tab always reclaims ChooseX focus
            if (KeyInput.GetKeyDown(KeyCode.Tab))
            {
                _hasFocus = true;
                AnnounceCurrentValue();
                AccessibleArenaMod.Instance?.CardNavigator?.Deactivate();
                return true;
            }

            // Enter/Space = submit (always consumed when active)
            if (KeyInput.GetKeyDown(KeyCode.Return) || KeyInput.GetKeyDown(KeyCode.KeypadEnter) || KeyInput.GetKeyDown(KeyCode.Space))
            {
                Submit();
                return true;
            }

            // Backspace = cancel (always consumed, but let Shift/Ctrl modifiers pass through)
            if (KeyInput.GetKeyDown(KeyCode.Backspace))
            {
                bool shift = KeyInput.GetKey(KeyCode.LeftShift) || KeyInput.GetKey(KeyCode.RightShift);
                bool ctrl = KeyInput.GetKey(KeyCode.LeftControl) || KeyInput.GetKey(KeyCode.RightControl);
                if (!shift && !ctrl)
                {
                    Cancel();
                    return true;
                }
                return false;
            }

            // If ChooseX doesn't have focus (user navigated to a zone), only consume the above.
            // Let zone navigation keys pass through.
            if (!_hasFocus)
                return false;

            var h = _chooseXCache.Handles;

            // Up arrow = increment by 1
            if (KeyInput.GetKeyDown(KeyCode.UpArrow))
            {
                ClickButton(h.UpArrow, 1);
                return true;
            }

            // Down arrow = decrement by 1
            if (KeyInput.GetKeyDown(KeyCode.DownArrow))
            {
                ClickButton(h.DownArrow, -1);
                return true;
            }

            // Page Up = increment by 5
            if (KeyInput.GetKeyDown(KeyCode.PageUp))
            {
                ClickButton(h.UpFiveArrow, 5);
                return true;
            }

            // Page Down = decrement by 5
            if (KeyInput.GetKeyDown(KeyCode.PageDown))
            {
                ClickButton(h.DownFiveArrow, -5);
                return true;
            }

            // Zone shortcuts release focus and pass through
            if (IsZoneShortcut())
            {
                _hasFocus = false;
                return false;
            }

            return false;
        }

        /// <summary>
        /// Returns true if a zone navigation shortcut key is being pressed.
        /// </summary>
        private bool IsZoneShortcut()
        {
            return Keybinds.AnyZoneFocusReleaseKeyDown();
        }

        private MonoBehaviour FindActiveView()
        {
            var instances = UnityEngine.Object.FindObjectsOfType(_viewType);
            var rootField = _chooseXCache.Handles.Root;
            foreach (var inst in instances)
            {
                try
                {
                    var mb = inst as MonoBehaviour;
                    if (mb == null) continue;

                    var root = rootField.GetValue(mb) as GameObject;
                    if (root != null && root.activeInHierarchy)
                        return mb;
                }
                catch (Exception ex)
                {
                    Log.Warn("ChooseXNavigator", $"Error checking view: {ex.Message}");
                }
            }
            return null;
        }

        private void Enter(MonoBehaviour view)
        {
            _viewInstance = view;
            _isActive = true;
            _hasFocus = true;
            _hasAnnounced = false;
            _workflow = FindWorkflow();

            // Deactivate card info navigator so Up/Down controls the spinner, not card blocks
            AccessibleArenaMod.Instance?.CardNavigator?.Deactivate();

            Log.Msg("ChooseXNavigator", $"Entered ChooseX mode ({(TryGetRange(out uint current, out uint min, out uint max) ? $"value={current}, min={min}, max={max}" : "range unknown")})");
        }

        private void Exit()
        {
            _isActive = false;
            _hasFocus = false;
            _hasAnnounced = false;
            _viewInstance = null;
            _workflow = null;
            Log.Msg("ChooseXNavigator", "Exited ChooseX mode");
        }

        private void AnnounceEntry()
        {
            string labelText = GetLabelText();
            if (string.IsNullOrEmpty(labelText))
                labelText = "0";

            // Check which buttons are available to determine max range
            bool hasFiveButtons = IsButtonActive(_chooseXCache.Handles.UpFiveArrow);
            string rangeInfo = hasFiveButtons ? $". {Strings.ChooseXPageHint}" : "";

            // X spells come with a huge placeholder maximum: only name a meaningful one
            string entryText = TryGetRange(out _, out _, out uint max) && max <= MaxAnnouncedLimit
                ? Strings.ChooseXEntryWithMax(labelText, max)
                : Strings.ChooseXEntry(labelText);

            _announcer.AnnounceInterrupt(entryText + rangeInfo);
        }

        private void AnnounceCurrentValue()
        {
            string labelText = GetLabelText();
            if (!string.IsNullOrEmpty(labelText))
            {
                _announcer.AnnounceInterrupt(labelText);
            }
        }

        private void ClickButton(FieldInfo buttonField, int direction)
        {
            if (_viewInstance == null || buttonField == null) return;

            try
            {
                // The game leaves its arrows enabled at the limits, so ask the workflow
                string limit = GetLimitReached(direction);
                if (limit != null)
                {
                    _announcer.AnnounceInterrupt(limit);
                    return;
                }

                // The five-step arrows are hidden for small ranges: then the value just stays
                var button = buttonField.GetValue(_viewInstance) as Button;
                if (button != null && button.interactable)
                    button.onClick.Invoke();

                string newLabel = GetLabelText();
                if (string.IsNullOrEmpty(newLabel)) return;

                limit = GetLimitReached(direction);
                _announcer.AnnounceInterrupt(limit != null ? $"{newLabel}, {limit}" : newLabel);
            }
            catch (Exception ex)
            {
                Log.Warn("ChooseXNavigator", $"Error clicking button: {ex.Message}");
            }
        }

        /// <summary>The limit message when the value cannot go further in this direction, else null.</summary>
        private string GetLimitReached(int direction)
        {
            if (!TryGetRange(out uint current, out uint min, out uint max)) return null;
            if (direction > 0) return current >= max ? Strings.ChooseXAtMax : null;
            return current <= min ? Strings.ChooseXAtMin : null;
        }

        private void Submit()
        {
            if (_viewInstance == null) return;

            try
            {
                var confirmButton = _chooseXCache.Handles.ConfirmButton.GetValue(_viewInstance) as Button;
                if (confirmButton == null || !CanSubmit())
                {
                    _announcer.AnnounceInterrupt(Strings.ChooseXCannotSubmit);
                    return;
                }

                string currentValue = GetLabelText() ?? "?";
                confirmButton.onClick.Invoke();
                if (IsAskingToConfirmZero())
                {
                    // Nothing sent yet: the game closed the window and shows Confirm and Back instead
                    string back = UITextExtractor.ResolveLocKey("DuelScene/ClientPrompt/ClientPrompt_Button_Back");
                    _announcer.AnnounceInterrupt($"{currentValue}. {Strings.BrowserConfirmGuard} {Strings.BackspaceAction(back)}");
                    Log.Msg("ChooseXNavigator", "Zero needs a second confirmation");
                    return;
                }
                _announcer.AnnounceInterrupt(Strings.ChooseXConfirmed(currentValue));
                Log.Msg("ChooseXNavigator", $"Submitted: {currentValue}");
            }
            catch (Exception ex)
            {
                Log.Warn("ChooseXNavigator", $"Error submitting: {ex.Message}");
            }
        }

        private void Cancel()
        {
            // Cancel via the prompt button (Abbrechen) - same mechanism as other workflows
            try
            {
                foreach (var go in GameObject.FindObjectsOfType<GameObject>())
                {
                    if (go == null || !go.activeInHierarchy) continue;
                    if (go.name.Contains("PromptButton_Secondary") || go.name.Contains("PromptButton_Primary"))
                    {
                        // Find the cancel button - check text for cancel-like content
                        var button = go.GetComponent<Button>();
                        if (button != null && button.interactable)
                        {
                            button.onClick.Invoke();
                            _announcer.AnnounceInterrupt(Strings.ChooseXCancelled);
                            Log.Msg("ChooseXNavigator", "Cancelled");
                            return;
                        }
                    }
                }

                _announcer.AnnounceInterrupt(Strings.ChooseXCancelled);
            }
            catch (Exception ex)
            {
                Log.Warn("ChooseXNavigator", $"Error cancelling: {ex.Message}");
            }
        }

        private string GetLabelText()
        {
            var labelField = _chooseXCache.Handles?.ButtonLabel;
            if (_viewInstance == null || labelField == null) return null;

            try
            {
                var label = labelField.GetValue(_viewInstance);
                if (label == null) return null;

                // TextMeshProUGUI.text
                var textProp = label.GetType().GetProperty("text", PublicInstance);
                if (textProp != null)
                    return textProp.GetValue(label) as string;
            }
            catch (Exception ex)
            {
                Log.Warn("ChooseXNavigator", $"Error reading label: {ex.Message}");
            }
            return null;
        }

        private bool IsButtonActive(FieldInfo buttonField)
        {
            if (_viewInstance == null || buttonField == null) return false;

            try
            {
                var button = buttonField.GetValue(_viewInstance) as Button;
                return button != null && button.gameObject.activeInHierarchy;
            }
            catch
            {
                return false;
            }
        }

        #region Workflow state

        /// <summary>
        /// The object behind the view (ChooseXWorkflow, NumericInputWorkflow or ReplicateInterface):
        /// the subscriber of the view's ValueModified event.
        /// </summary>
        private object FindWorkflow()
        {
            try
            {
                var subscribers = _viewType.GetField("ValueModified", PrivateInstance)?.GetValue(_viewInstance) as Delegate;
                if (subscribers == null) return null;

                foreach (var d in subscribers.GetInvocationList())
                {
                    if (d.Target?.GetType().GetField("_current", PrivateInstance) != null)
                        return d.Target;
                }
            }
            catch (Exception ex)
            {
                Log.Warn("ChooseXNavigator", $"Error finding workflow: {ex.Message}");
            }
            return null;
        }

        /// <summary>Reads the chosen value and the limits the game clamps it to.</summary>
        private bool TryGetRange(out uint current, out uint min, out uint max)
        {
            current = min = max = 0;
            if (_workflow == null) return false;

            try
            {
                var type = _workflow.GetType();
                current = (uint)type.GetField("_current", PrivateInstance).GetValue(_workflow);
                max = (uint)type.GetField("_max", PrivateInstance).GetValue(_workflow);
                // Replicate has no _min, it starts at 0
                min = (uint)(type.GetField("_min", PrivateInstance)?.GetValue(_workflow) ?? 0u);
                return true;
            }
            catch (Exception ex)
            {
                Log.Warn("ChooseXNavigator", $"Error reading range: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// The game's own check behind the greyed-out confirm button. That button stays
        /// interactable, only its look changes. Replicate accepts every value.
        /// </summary>
        private bool CanSubmit()
        {
            try
            {
                var requestType = FindType("INumericInputRequest");
                var request = _workflow == null ? null
                    : ReflectionWalk.FindField(_workflow.GetType(), "_request", PrivateInstance)?.GetValue(_workflow);
                if (requestType == null || !requestType.IsInstanceOfType(request)) return true;

                var check = FindType("NumericInputValidation")?.GetMethod("CanSubmit", new[] { typeof(uint), requestType });
                if (check == null || !TryGetRange(out uint current, out _, out _)) return true;
                return (bool)check.Invoke(null, new[] { current, request });
            }
            catch (Exception ex)
            {
                Log.Warn("ChooseXNavigator", $"Error checking value: {ex.Message}");
                return true;
            }
        }

        /// <summary>True when the game answered a zero with its "Confirm 0 / Back" question.</summary>
        private bool IsAskingToConfirmZero()
        {
            var type = _workflow?.GetType();
            var field = type?.GetField("_confirmZero", PrivateInstance)
                ?? type?.GetField("_displayingConfirmation", PrivateInstance);
            return field != null && (bool)field.GetValue(_workflow);
        }

        #endregion

        private static void InitializeReflection()
        {
            _reflectionInitialized = true;

            _viewType = FindType("View_ChooseXInterface");
            if (_viewType == null)
            {
                Log.Warn("ChooseXNavigator", "View_ChooseXInterface type not found");
                _reflectionFailed = true;
                return;
            }

            if (!_chooseXCache.EnsureInitialized(_viewType))
                _reflectionFailed = true;
        }
    }
}
