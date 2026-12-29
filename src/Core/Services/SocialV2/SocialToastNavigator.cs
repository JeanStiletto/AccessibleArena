using System;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using AccessibleArena.Core.Constants;
using AccessibleArena.Core.Interfaces;
using AccessibleArena.Core.Models;
using AccessibleArena.Core.Utils;
using static AccessibleArena.Core.Utils.ReflectionUtils;

namespace AccessibleArena.Core.Services
{
    /// <summary>
    /// Reads a SocialV2 friend request or challenge toast like any other popup:
    /// "Popup: sender, message", then Accept and Close. The game's toast
    /// (SocialUserNotification, shown by SocialUserNotificationViewController while the blade
    /// is closed) has an Accept button and removes itself after a few seconds; its animators
    /// are paused while the popup is open so it waits for the player.
    ///
    /// Accept runs the toast's own OnAcceptButtonClicked: friend request = add the sender as
    /// Arena or Discord friend, challenge = accept the invite and open the challenge screen.
    /// Close runs OnBubbleButtonClicked, which only removes the toast (the game's click handler
    /// is empty). Plain chat message toasts stay spoken announcements (SocialNotificationWatcher).
    /// Never in a duel: challenge toasts are not shown there, and a popup must not take the board.
    /// </summary>
    public class SocialToastNavigator : BaseNavigator
    {
        // Above every menu screen and the social blade/chat (61-64), below overlays (85),
        // reward popups (86) and the settings menu (90).
        private const int ToastPriority = 83;
        private const float DetectIntervalSeconds = 0.25f;
        private const string ToastTypeName = "Wizards.Mtga.Social.SocialUserNotification";

        public override string NavigatorId => "SocialToast";
        public override string ScreenName => Strings.Popup;
        public override int Priority => ToastPriority;
        protected override bool SupportsCardNavigation => false;
        protected override bool AcceptSpaceKey => false;
        protected override bool SupportsLetterNavigation => false;

        private sealed class ToastHandles
        {
            public FieldInfo Message;       // ISocialMessage _message
            public FieldInfo SenderText;    // TMP_Text _senderNameText
            public FieldInfo MessageText;   // TMP_Text _messageText
            public FieldInfo AcceptButton;  // AdvancedButton _acceptButton
            public FieldInfo BubbleButton;  // AdvancedButton _bubbleButton
            public MethodInfo OnAccept;     // OnAcceptButtonClicked()
            public MethodInfo OnBubble;     // OnBubbleButtonClicked()
        }

        private static readonly ReflectionCache<ToastHandles> _cache = new ReflectionCache<ToastHandles>(
            builder: t => new ToastHandles
            {
                Message = t.GetField("_message", PrivateInstance),
                SenderText = t.GetField("_senderNameText", PrivateInstance),
                MessageText = t.GetField("_messageText", PrivateInstance),
                AcceptButton = t.GetField("_acceptButton", PrivateInstance),
                BubbleButton = t.GetField("_bubbleButton", PrivateInstance),
                OnAccept = t.GetMethod("OnAcceptButtonClicked", PublicInstance),
                OnBubble = t.GetMethod("OnBubbleButtonClicked", PublicInstance),
            },
            validator: h => h.Message != null && h.OnAccept != null && h.OnBubble != null,
            logTag: "SocialToast",
            logSubject: "SocialUserNotification");

        private static ToastHandles H => _cache.Handles;

        private MonoBehaviour _toast;
        private float _detectTimer;
        private string _text;

        public SocialToastNavigator(IAnnouncementService announcer) : base(announcer) { }

        #region Detection

        protected override bool DetectScreen()
        {
            if (IsAlive(_toast)) return true;
            _toast = null;

            _detectTimer -= Time.deltaTime;
            if (_detectTimer > 0) return false;
            _detectTimer = DetectIntervalSeconds;

            if (!SocialV2Access.IsActive || SceneManager.GetActiveScene().name == SceneNames.DuelScene) return false;
            var type = GameServices.ResolveType(ToastTypeName);
            if (type == null || !_cache.EnsureInitialized(type)) return false;

            _toast = UnityEngine.Object.FindObjectsOfType(type).OfType<MonoBehaviour>()
                .FirstOrDefault(t => t.gameObject.activeInHierarchy && IsActionable(t));
            return _toast != null;
        }

        private static bool IsAlive(MonoBehaviour toast) => toast != null && toast.gameObject.activeInHierarchy;

        /// <summary>Friend requests and challenge invites; chat message toasts are only spoken.</summary>
        private static bool IsActionable(MonoBehaviour toast)
        {
            string typeName = H.Message.GetValue(toast)?.GetType().Name;
            return typeName == "SocialMessage_FriendRequest" || typeName == "SocialUser_ChallengeMessage";
        }

        #endregion

        #region Elements

        protected override void DiscoverElements()
        {
            string sender = ReadText(H.SenderText);
            string message = ReadText(H.MessageText);
            _text = string.IsNullOrEmpty(sender) ? message
                  : string.IsNullOrEmpty(message) ? sender
                  : $"{sender}, {message}";

            var accept = (H.AcceptButton?.GetValue(_toast) as Component)?.gameObject;
            AddElement(_toast.gameObject, _text ?? "", UIElementClassifier.ElementRole.TextBlock);
            AddElement(accept != null ? accept : _toast.gameObject, Strings.FriendActionAccept, UIElementClassifier.ElementRole.Button);
            AddElement(_toast.gameObject, Strings.SocialToastClose, UIElementClassifier.ElementRole.Button);
        }

        private void AddElement(GameObject target, string label, UIElementClassifier.ElementRole role)
        {
            _elements.Add(new NavigableElement { GameObject = target, Label = label, Role = role });
        }

        private string ReadText(FieldInfo field)
        {
            var tmp = field?.GetValue(_toast) as TMP_Text;
            return tmp != null ? UITextExtractor.CleanText(tmp.text) : null;
        }

        #endregion

        #region Lifecycle

        protected override void OnActivated()
        {
            // The toast's animation removes it after a few seconds (OnComplete); hold it open.
            // (Animator lives in UnityEngine.AnimationModule, which the mod does not reference.)
            foreach (var behaviour in _toast.GetComponentsInChildren<Behaviour>(true))
            {
                if (behaviour == null || behaviour.GetType().Name != "Animator") continue;
                behaviour.GetType().GetProperty("speed")?.SetValue(behaviour, 0f);
            }
            // Land on Accept: the toast text is part of the activation announcement.
            _currentIndex = 1;
            Log.Msg("SocialToast", $"Toast popup: {_text}");
        }

        protected override string GetActivationAnnouncement()
            => $"{Strings.PopupEntry(_text, _elements.Count)} {GetElementAnnouncement(_currentIndex)}";

        protected override void ActivateCurrentElement()
        {
            InputManager.ConsumeKey(KeyCode.Return);
            InputManager.ConsumeKey(KeyCode.KeypadEnter);
            switch (_currentIndex)
            {
                case 1:
                    _announcer.AnnounceInterrupt(Strings.Activating(Strings.FriendActionAccept));
                    Invoke(H.OnAccept);
                    break;
                case 2:
                    Close();
                    break;
                default:
                    _announcer.AnnounceInterrupt(_text);
                    break;
            }
        }

        protected override bool HandleCustomInput()
        {
            if (!KeyInput.GetKeyDown(KeyCode.Backspace) && !KeyInput.GetKeyDown(KeyCode.Escape)) return false;
            InputManager.ConsumeKey(KeyCode.Backspace);
            InputManager.ConsumeKey(KeyCode.Escape);
            Close();
            return true;
        }

        private void Close()
        {
            _announcer.AnnounceInterrupt(Strings.PopupClosed);
            Invoke(H.OnBubble);
        }

        private void Invoke(MethodInfo method)
        {
            try { method.Invoke(_toast, null); }
            catch (Exception ex) { Log.Warn("SocialToast", $"{method.Name} failed: {ex.InnerException?.Message ?? ex.Message}"); }
        }

        protected override bool ValidateElements()
        {
            if (!IsAlive(_toast))
            {
                _toast = null;
                return false;
            }
            return _elements.Count > 0;
        }

        public override void OnSceneChanged(string sceneName)
        {
            if (_isActive) Deactivate();
            _toast = null;
        }

        #endregion
    }
}
