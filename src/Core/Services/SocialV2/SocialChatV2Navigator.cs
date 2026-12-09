using System.Linq;
using UnityEngine;
using AccessibleArena.Core.Interfaces;
using AccessibleArena.Core.Models;
using AccessibleArena.Core.Utils;

namespace AccessibleArena.Core.Services
{
    /// <summary>
    /// Direct conversation in the SocialV2 blade (Arena and Discord friends alike), opened with
    /// Chat on a friend. Messages oldest first, then the message field and Send. Enter on the
    /// field starts typing, Enter again sends. New messages from the other person are spoken as
    /// they arrive. Backspace closes the conversation and returns to the blade.
    ///
    /// The old SocialUI chat is ChatNavigator; a Gathering's lobby chat is a tab of
    /// GatheringNavigator. Not yet run in game (see docs/SOCIAL_V2.md).
    /// </summary>
    public class SocialChatV2Navigator : SocialListNavigatorBase
    {
        // Above the blade (61) and a Gathering page (63) it can open over.
        private const int ChatV2Priority = 64;
        private const float DetectIntervalSeconds = 0.25f;
        private const float PollSeconds = 0.5f;

        public override string NavigatorId => "SocialChatV2";
        public override string ScreenName => Strings.ScreenChat;
        public override int Priority => ChatV2Priority;
        protected override bool SupportsCardNavigation => false;
        protected override bool AcceptSpaceKey => false;
        protected override bool SupportsLetterNavigation => false;

        private MonoBehaviour _window;     // SocialUserChatWindow
        private float _detectTimer;
        private float _pollTimer;
        private int _messageCount;

        /// <summary>
        /// True while any instance shows a conversation. DuelNavigator runs its own instance
        /// outside NavigatorManager, so IsNavigatorActive("SocialChatV2") misses that one.
        /// </summary>
        public static bool AnyOpen { get; private set; }

        protected override MonoBehaviour CurrentSocialUserList => null;
        protected override MonoBehaviour ActiveChatWindow => _window;

        public SocialChatV2Navigator(IAnnouncementService announcer) : base(announcer) { }

        protected override bool DetectScreen()
        {
            if (_window != null && _window.gameObject.activeInHierarchy) return true;
            _window = null;

            _detectTimer -= Time.deltaTime;
            if (_detectTimer > 0) return false;
            _detectTimer = DetectIntervalSeconds;
            if (!SocialV2Access.IsActive) return false;

            var type = GameServices.ResolveType(SocialChatReader.ChatWindowTypeName);
            if (type == null) return false;
            // A Gathering's chat tab uses the same component as a lobby; GatheringNavigator owns it.
            _window = Object.FindObjectsOfType(type).OfType<MonoBehaviour>()
                .FirstOrDefault(w => w.gameObject.activeInHierarchy && !SocialChatReader.IsLobby(w));
            return _window != null;
        }

        protected override void DiscoverElements()
        {
            _entries.Clear();
            AddChatEntries(_window, null);
            _messageCount = _entries.Count(e => e.Key.StartsWith("msg:"));
            if (_elements.Count == 0)
                AddEntry(new SocialEntry { Target = _window.gameObject, Key = "window" }, ScreenName);
        }

        protected override void OnActivated()
        {
            EnablePopupDetection();
            AnyOpen = true;
            _chatWatch.Reset(_window);
            _pollTimer = PollSeconds;
            // Land on the newest message, or on the message field when there are none.
            int input = _entries.FindIndex(e => e.Key == "chat:input");
            _currentIndex = _messageCount > 0 ? _messageCount - 1 : System.Math.Max(0, input);
        }

        protected override string GetActivationAnnouncement()
        {
            string title = SocialChatReader.GetTitle(_window) ?? ScreenName;
            string core = Strings.ChatWith(title);
            if (_messageCount > 0) core += ". " + Strings.ChatMessages(_messageCount);
            return Strings.WithHint($"{core}. {GetElementAnnouncement(_currentIndex)}", "SocialChatHint");
        }

        protected override bool HandleCustomInput()
        {
            if (!KeyInput.GetKeyDown(KeyCode.Backspace)) return false;
            var close = SocialChatReader.GetCloseButton(_window);
            if (close != null)
            {
                close.onClick.Invoke();
                _announcer.AnnounceInterrupt(Strings.ChatClosed);
            }
            return true;
        }

        public override void Update()
        {
            base.Update();
            if (!_isActive) return;

            UpdateChatSend();

            _pollTimer -= Time.deltaTime;
            if (_pollTimer > 0) return;
            _pollTimer = PollSeconds;

            int count = SocialChatReader.ReadMessages(_window).Count;
            if (count == _messageCount) return;
            AnnounceNewChatMessages();
            RebuildPreservingFocus();
        }

        protected override bool ValidateElements()
        {
            if (_window == null || !_window.gameObject.activeInHierarchy)
            {
                _window = null;
                return false;
            }
            return base.ValidateElements();
        }

        protected override void OnDeactivating()
        {
            AnyOpen = false;
            base.OnDeactivating();
        }

        public override void OnSceneChanged(string sceneName)
        {
            if (_isActive) Deactivate();
            _window = null;
        }
    }
}
