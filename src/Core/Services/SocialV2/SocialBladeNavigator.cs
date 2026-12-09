using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AccessibleArena.Core.Interfaces;
using AccessibleArena.Core.Models;
using AccessibleArena.Core.Utils;
using static AccessibleArena.Core.Utils.ReflectionUtils;

namespace AccessibleArena.Core.Services
{
    /// <summary>
    /// Navigator for the SocialV2 blade (the friends panel that replaces SocialUI when the
    /// SocialBladeV2Status feature toggle is on; Discord friends and Gatherings live here).
    ///
    ///   Main:   tabs (Friends, Gatherings) → your status → the current tab's content
    ///           Friends tab: one entry per folder ("Online - 3", "Incoming Friend Requests", ...)
    ///           Gatherings tab: Create a Gathering, Incoming Gathering Invites, Enter Gathering Code,
    ///           then every Gathering by name (Enter opens its page → GatheringNavigator)
    ///   Folder: the folder's rows. Left/Right cycle a player's actions (Chat, Accept, Decline,
    ///           Revoke, then the info panel's own buttons: Challenge, Add Friend, Unfriend, Block,
    ///           Report, ...). Enter runs the selected action; on the row itself, its main action.
    ///   Status: Online / Idle / Do Not Disturb / Invisible.
    ///
    /// Backspace goes up a level; on Main it closes the blade. Lists change in the background
    /// (friends come online, requests arrive) and are refreshed silently.
    ///
    /// Written against decompiled code and the SocialBladePrefab dump; the blade was not live for
    /// players when this was written, so it has not run in game yet. See docs/SOCIAL_V2.md.
    /// </summary>
    public class SocialBladeNavigator : SocialListNavigatorBase
    {
        #region Constants

        // Above the content screens the blade opens over. Below GatheringNavigator (63) and the
        // SocialV2 chat (64), which open on top of the blade.
        private const int BladePriority = 61;

        private const float DetectIntervalSeconds = 0.25f;
        private const float PollSeconds = 0.5f;
        private const float TabSwitchDelaySeconds = 0.25f;

        private const string FriendsListTypeName = "Wizards.Mtga.Social.SocialUserFriendsList";
        private const string GatheringListTypeName = "Wizards.Arena.Gathering.SocialGatheringList";
        private const string CreateOrJoinTypeName = "Wizards.Arena.Gathering.GatheringCreateOrJoin";
        private const string StatusDisplayTypeName = "Wizards.Mtga.Social.LocalPlayerStatusDisplay";
        private const string FriendInvitePanelTypeName = "Wizards.Arena.Gathering.SocialV2FriendInvitePanel";
        private const string TabControllerTypeName = "Wizards.GeneralUtilities.TabSystem.TabController";
        private const string TabEntryTypeName = "Wizards.GeneralUtilities.TabSystem.TabEntry";

        #endregion

        #region Navigator Identity

        public override string NavigatorId => "SocialBlade";
        public override string ScreenName => Strings.ScreenSocial;
        public override int Priority => BladePriority;
        protected override bool SupportsCardNavigation => false;
        protected override bool AcceptSpaceKey => false;

        #endregion

        #region State

        private enum Level { Main, Folder, Status }

        private enum EntryKind { Tab, Status, Folder, GatheringAction, Gathering, Row, StatusOption, Placeholder }

        private sealed class Entry : SocialEntry
        {
            public EntryKind Kind;
            public SocialFolder Folder;
            public object Gathering;
            public Button Button;
        }

        private Level _level = Level.Main;
        private MonoBehaviour _blade;           // SocialBladeTabPopulator
        private MonoBehaviour _socialUserList;  // friends tab SocialUserList (null on the Gatherings tab)
        private string _openFolderKey;
        private float _detectTimer;
        private float _pollTimer;
        private string _signature;
        private float _tabSwitchTimer = -1f;

        protected override MonoBehaviour CurrentSocialUserList => _socialUserList;

        private Entry EntryAt(int index) => index >= 0 && index < _entries.Count ? _entries[index] as Entry : null;

        #endregion

        #region Reflection

        private sealed class BladeHandles
        {
            public PropertyInfo Tabs;            // TabController.Tabs
            public PropertyInfo TabHeader;       // TabEntry.Header
            public FieldInfo FriendsListInner;   // SocialUserFriendsList._socialUserList
            public FieldInfo CreateOrJoinButton; // GatheringCreateOrJoin._actionButton
            public FieldInfo StatusName;         // LocalPlayerStatusDisplay._localUserName_text
            public FieldInfo StatusText;         // LocalPlayerStatusDisplay._localUserStatus (Localize)
            public FieldInfo StatusHitbox;       // public AdvancedButton StatusHitbox
            public FieldInfo[] StatusButtons;    // OnlineButton, IdleButton, DoNotDisturbButton, InvisibleButton
            public Type FriendsListType;
            public Type GatheringListType;
            public Type CreateOrJoinType;
            public Type StatusDisplayType;
        }

        private static readonly ReflectionCache<BladeHandles> _cache = new ReflectionCache<BladeHandles>(
            builder: bladeType =>
            {
                var h = new BladeHandles
                {
                    FriendsListType = GameServices.ResolveType(FriendsListTypeName),
                    GatheringListType = GameServices.ResolveType(GatheringListTypeName),
                    CreateOrJoinType = GameServices.ResolveType(CreateOrJoinTypeName),
                    StatusDisplayType = GameServices.ResolveType(StatusDisplayTypeName),
                };
                h.Tabs = GameServices.ResolveType(TabControllerTypeName)?.GetProperty("Tabs", PublicInstance);
                h.TabHeader = GameServices.ResolveType(TabEntryTypeName)?.GetProperty("Header", PublicInstance);
                h.FriendsListInner = h.FriendsListType?.GetField("_socialUserList", PrivateInstance);
                h.CreateOrJoinButton = h.CreateOrJoinType?.GetField("_actionButton", PrivateInstance);
                if (h.StatusDisplayType != null)
                {
                    h.StatusName = h.StatusDisplayType.GetField("_localUserName_text", PrivateInstance);
                    h.StatusText = h.StatusDisplayType.GetField("_localUserStatus", PrivateInstance);
                    h.StatusHitbox = h.StatusDisplayType.GetField("StatusHitbox", PublicInstance);
                    h.StatusButtons = new[] { "OnlineButton", "IdleButton", "DoNotDisturbButton", "InvisibleButton" }
                        .Select(n => h.StatusDisplayType.GetField(n, PublicInstance)).ToArray();
                }
                return h;
            },
            validator: h => h.Tabs != null && h.TabHeader != null && h.FriendsListInner != null,
            logTag: "SocialV2",
            logSubject: "SocialBladeTabPopulator");

        private static BladeHandles H => _cache.Handles;

        #endregion

        public SocialBladeNavigator(IAnnouncementService announcer) : base(announcer) { }

        #region Screen Detection

        protected override bool DetectScreen()
        {
            if (_blade != null && _blade.gameObject.activeInHierarchy) return true;
            _blade = null;

            _detectTimer -= Time.deltaTime;
            if (_detectTimer > 0) return false;
            _detectTimer = DetectIntervalSeconds;

            var blade = SocialV2Access.FindOpenBlade();
            if (blade == null || !_cache.EnsureInitialized(blade.GetType())) return false;
            // A freshly opened blade always starts at the top.
            _blade = blade;
            _level = Level.Main;
            _openFolderKey = null;
            _resumeKey = null;
            return true;
        }

        #endregion

        #region Element Discovery

        protected override void DiscoverElements()
        {
            _entries.Clear();
            _socialUserList = FindFriendsSocialUserList();

            switch (_level)
            {
                case Level.Folder: DiscoverFolder(); break;
                case Level.Status: DiscoverStatusOptions(); break;
                default: DiscoverMain(); break;
            }

            // BaseNavigator needs one element to stay active while a list is still loading.
            if (_elements.Count == 0 && _blade != null)
                AddEntry(new Entry { Kind = EntryKind.Placeholder, Target = _blade.gameObject, Key = "placeholder" }, ScreenName);

            _signature = BuildSignature();
        }

        private void DiscoverMain()
        {
            foreach (var header in GetTabHeaders())
                AddEntry(new Entry { Kind = EntryKind.Tab, Target = header, Key = "tab:" + header.GetInstanceID() },
                    UITextExtractor.GetText(header), UIElementClassifier.ElementRole.Tab);

            var status = FindStatusDisplay();
            if (status != null)
            {
                // The game hides the hitbox when status changes are disabled (Init(disableInteractions));
                // the status is then read-only and Enter just repeats it.
                var hitbox = H.StatusHitbox?.GetValue(status) as Component;
                bool canChange = hitbox != null && hitbox.gameObject.activeInHierarchy;
                AddEntry(new Entry { Kind = canChange ? EntryKind.Status : EntryKind.Placeholder,
                                     Target = canChange ? hitbox.gameObject : status.gameObject, Key = "status" },
                    GetStatusLabel(status), canChange ? UIElementClassifier.ElementRole.Button : UIElementClassifier.ElementRole.Unknown);
            }

            if (_socialUserList != null)
            {
                var folders = SocialUserListReader.ReadFolders(_socialUserList);

                // The game files its own buttons under a folder ("Send Friend Request" and "Find
                // friends on Discord" sit in "Sent Friend Requests - 0", "Create Challenge" in
                // "Challenges"), where a folder reading "0" hides them. List the buttons up front;
                // folders then hold players only, and a folder without players is left out.
                // Text-only rows are decoration ("Magic is better with friends"), except the
                // Discord reward line, which is read as part of the Discord button.
                var rows = folders.SelectMany(f => f.Rows).ToList();
                string reward = rows.FirstOrDefault(r => r.Kind == SocialRowKind.Static && r.View != null
                                                         && r.View.gameObject.name.Contains("Reward"))?.Label;
                foreach (var row in rows.Where(r => r.Kind == SocialRowKind.Button))
                {
                    if (reward != null && row.View != null && row.View.gameObject.name.Contains("Merge"))
                        row.Label = $"{row.Label}, {Strings.SocialDiscordReward(reward)}";
                    AddRow(new Entry { Kind = EntryKind.Row }, row, allowChat: false);
                }

                foreach (var folder in folders.Where(f => f.Rows.Any(r => r.Kind == SocialRowKind.User)))
                {
                    // Keyed by object, not title: titles carry a live count ("Online - 3").
                    AddEntry(new Entry { Kind = EntryKind.Folder, Target = folder.Folder.gameObject, Folder = folder, Key = FolderKey(folder) },
                        folder.Title);
                }
                return;
            }

            var gatheringList = FindInBlade(H.GatheringListType);
            if (gatheringList == null) return;

            if (H.CreateOrJoinType != null)
            {
                foreach (var action in gatheringList.GetComponentsInChildren(H.CreateOrJoinType, false).OfType<MonoBehaviour>()
                                                    .OrderBy(c => c.transform.GetSiblingIndex()))
                {
                    var button = H.CreateOrJoinButton?.GetValue(action) as Button;
                    if (button == null || !button.gameObject.activeInHierarchy) continue;
                    AddEntry(new Entry { Kind = EntryKind.GatheringAction, Target = button.gameObject, Button = button, Key = "gaction:" + action.GetInstanceID() },
                        UITextExtractor.GetText(action.gameObject), UIElementClassifier.ElementRole.Button);
                }
            }

            // The list is a recycling scroll view; read the model instead of its rows.
            foreach (var (gathering, name) in SocialV2Access.GetGatherings())
                AddEntry(new Entry { Kind = EntryKind.Gathering, Target = gatheringList.gameObject, Gathering = gathering, Key = "gathering:" + name },
                    name, UIElementClassifier.ElementRole.Button);
        }

        private void DiscoverFolder()
        {
            var folder = FindOpenFolder();
            if (folder == null)
            {
                _level = Level.Main;
                DiscoverMain();
                return;
            }
            // Buttons and notes are listed on the main level (DiscoverMain).
            foreach (var row in folder.Rows.Where(r => r.Kind == SocialRowKind.User))
                AddRow(new Entry { Kind = EntryKind.Row }, row, allowChat: true);
        }

        private void DiscoverStatusOptions()
        {
            var status = FindStatusDisplay();
            if (status == null || H.StatusButtons == null)
            {
                _level = Level.Main;
                DiscoverMain();
                return;
            }

            foreach (var field in H.StatusButtons)
            {
                var button = field?.GetValue(status) as Button;
                if (button == null) continue;
                string label = UITextExtractor.CleanText(button.GetComponentInChildren<TMP_Text>(true)?.text);
                AddEntry(new Entry { Kind = EntryKind.StatusOption, Target = button.gameObject, Button = button, Key = field.Name },
                    string.IsNullOrEmpty(label) ? field.Name : label, UIElementClassifier.ElementRole.Button);
            }
        }

        private static string FolderKey(SocialFolder folder) => "folder:" + folder.Folder.GetInstanceID();

        #endregion

        #region Lookups

        private MonoBehaviour FindInBlade(Type type)
        {
            if (_blade == null || type == null) return null;
            var found = _blade.GetComponentInChildren(type, false) as MonoBehaviour;
            return found != null && found.gameObject.activeInHierarchy ? found : null;
        }

        private MonoBehaviour FindFriendsSocialUserList()
        {
            var friendsList = FindInBlade(H.FriendsListType);
            return friendsList != null ? H.FriendsListInner.GetValue(friendsList) as MonoBehaviour : null;
        }

        private MonoBehaviour FindStatusDisplay() => FindInBlade(H.StatusDisplayType);

        private List<GameObject> GetTabHeaders()
        {
            var headers = new List<GameObject>();
            if (_blade == null || !(H.Tabs.GetValue(_blade) is IEnumerable tabs)) return headers;
            foreach (var tab in tabs)
            {
                var header = tab != null ? H.TabHeader.GetValue(tab) as Component : null;
                // The Gatherings tab hides itself while SocialGatheringStatus is off.
                if (header != null && header.gameObject.activeInHierarchy)
                    headers.Add(header.gameObject);
            }
            return headers;
        }

        private SocialFolder FindOpenFolder()
        {
            if (_socialUserList == null || _openFolderKey == null) return null;
            return SocialUserListReader.ReadFolders(_socialUserList).FirstOrDefault(f => FolderKey(f) == _openFolderKey);
        }

        private string GetStatusLabel(MonoBehaviour status)
        {
            string name = UITextExtractor.CleanText((H.StatusName?.GetValue(status) as TMP_Text)?.text);
            var localize = H.StatusText?.GetValue(status) as Component;
            string state = UITextExtractor.CleanText(localize != null ? localize.GetComponent<TMP_Text>()?.text : null);
            return Strings.SocialYourStatus(name, state);
        }

        private string SelectedTabName()
        {
            var tab = GetTabHeaders().FirstOrDefault(t => UIElementClassifier.TryGetTabHeaderState(t, out bool s, out _) && s);
            return tab != null ? UITextExtractor.GetText(tab) : ScreenName;
        }

        #endregion

        #region Activation

        protected override bool OnElementActivated(int index, GameObject element)
        {
            var entry = EntryAt(index);
            if (entry == null) return false;

            switch (entry.Kind)
            {
                case EntryKind.Tab:
                    UIElementClassifier.TryGetTabHeaderState(entry.Target, out bool selected, out _);
                    if (!selected) UIActivator.Activate(entry.Target);
                    // The new tab's content is built at the end of the frame.
                    _tabSwitchTimer = TabSwitchDelaySeconds;
                    return true;

                case EntryKind.Status:
                    EnterLevel(Level.Status, null);
                    return true;

                case EntryKind.Folder:
                    _openFolderKey = entry.Key;
                    SocialUserListReader.ExpandFolder(entry.Folder?.Folder);
                    EnterLevel(Level.Folder, entry.Folder?.Title);
                    return true;

                case EntryKind.GatheringAction:
                    entry.Button?.onClick.Invoke();
                    return true;

                case EntryKind.Gathering:
                    if (!SocialV2Access.OpenGathering(entry.Gathering))
                        _announcer.AnnounceInterrupt(Strings.ActionNotAvailable);
                    return true;

                case EntryKind.StatusOption:
                    entry.Button?.onClick.Invoke();
                    _announcer.AnnounceInterrupt(Strings.SocialStatusSet(_elements[index].Label));
                    EnterLevel(Level.Main, null, announce: false);
                    return true;

                case EntryKind.Placeholder:
                    _announcer.AnnounceInterrupt(_elements[index].Label);
                    return true;
            }
            return false;
        }

        #endregion

        #region Levels and Input

        private void EnterLevel(Level level, string title, bool announce = true)
        {
            // Coming back up lands on the folder or status line the user came from.
            string returnKey = _level == Level.Folder ? _openFolderKey : (_level == Level.Status ? "status" : null);
            if (level != Level.Folder) SocialUserListReader.HideInfoPanel(_socialUserList);
            _level = level;
            RebuildAt(level == Level.Main ? returnKey : null);
            if (!announce) return;

            string current = GetElementAnnouncement(_currentIndex);
            switch (level)
            {
                case Level.Folder:
                    _announcer.AnnounceInterrupt(Strings.WithHint($"{title}. {current}", "SocialFolderHint"));
                    break;
                case Level.Status:
                    _announcer.AnnounceInterrupt(Strings.WithHint(current, "SocialStatusHint"));
                    break;
                default:
                    _announcer.AnnounceInterrupt(current);
                    break;
            }
        }

        protected override bool HandleCustomInput()
        {
            if (_level == Level.Folder) LoadPanelActionsOnArrow();

            if (!KeyInput.GetKeyDown(KeyCode.Backspace)) return false;

            if (_level != Level.Main)
            {
                EnterLevel(Level.Main, null);
                return true;
            }

            SocialUserListReader.HideInfoPanel(_socialUserList);
            if (SocialV2Access.CloseBlade())
                _announcer.AnnounceInterrupt(Strings.SocialClosed);
            return true;
        }

        #endregion

        #region Update

        public override void Update()
        {
            base.Update();
            if (!_isActive) return;

            if (_tabSwitchTimer >= 0)
            {
                _tabSwitchTimer -= Time.deltaTime;
                if (_tabSwitchTimer < 0) AnnounceTabSwitched();
                return;
            }

            _pollTimer -= Time.deltaTime;
            if (_pollTimer > 0) return;
            _pollTimer = PollSeconds;

            if (IsInPopupMode) return;

            // "Send Friend Request" opens SocialV2FriendInvitePanel - not a PopupBase, so the panel
            // detectors don't report it. Run it through popup mode by hand; popup mode notices
            // when it is destroyed and returns here.
            var invitePanel = FindFriendInvitePanel();
            if (invitePanel != null)
            {
                EnterPopupMode(invitePanel);
                return;
            }

            if (BuildSignature() != _signature)
            {
                Log.Msg("{NavigatorId}", $"{_level} changed, refreshing");
                RebuildPreservingFocus();
            }
        }

        private void AnnounceTabSwitched()
        {
            _level = Level.Main;
            RebuildAt(null);
            // Land on the new tab's content, after the tab strip and the status line.
            int content = FirstContentIndex();
            if (content >= 0) _currentIndex = content;
            _announcer.AnnounceInterrupt($"{SelectedTabName()}. {GetElementAnnouncement(_currentIndex)}");
        }

        private string BuildSignature()
        {
            if (_blade == null) return string.Empty;
            switch (_level)
            {
                case Level.Folder:
                    var folder = FindOpenFolder();
                    return folder == null ? "gone" : string.Join("|", folder.Rows.Select(r => r.Label));
                case Level.Status:
                    return "status";
                default:
                    var parts = new List<string>();
                    parts.AddRange(GetTabHeaders().Select(t =>
                        (UIElementClassifier.TryGetTabHeaderState(t, out bool s, out _) && s ? "*" : "") + t.GetInstanceID()));
                    var status = FindStatusDisplay();
                    if (status != null) parts.Add(GetStatusLabel(status));
                    var list = FindFriendsSocialUserList();
                    if (list != null)
                        parts.AddRange(SocialUserListReader.ReadFolders(list).Select(f => f.Title + ":" + f.Rows.Count));
                    else
                        parts.AddRange(SocialV2Access.GetGatherings().Select(g => g.name));
                    return string.Join("|", parts);
            }
        }

        #endregion

        #region Announcements

        protected override string GetActivationAnnouncement()
            => Strings.WithHint($"{ScreenName}, {SelectedTabName()}. {GetElementAnnouncement(_currentIndex)}", "SocialBladeHint");

        protected override string GetElementAnnouncement(int index)
        {
            var entry = EntryAt(index);
            if (entry == null || entry.Kind != EntryKind.Tab)
                return base.GetElementAnnouncement(index);

            var tabs = _entries.OfType<Entry>().Where(e => e.Kind == EntryKind.Tab).ToList();
            UIElementClassifier.TryGetTabHeaderState(entry.Target, out bool selected, out bool hasNew);
            string label = _elements[index].Label;
            if (selected) label += $", {Strings.Selected}";
            if (hasNew) label += $", {Strings.TabNew}";
            return Strings.TabPositionOf(tabs.IndexOf(entry) + 1, tabs.Count, label);
        }

        public override string GetTutorialHint() => LocaleManager.Instance.Get("SocialBladeHint");

        #endregion

        #region Lifecycle

        protected override void OnActivated()
        {
            EnablePopupDetection();
            _pollTimer = PollSeconds;
            _tabSwitchTimer = -1f;

            // Back from a conversation or a Gathering page: resume on the entry the user left.
            int resume = _resumeKey != null ? _entries.FindIndex(e => e.Key == _resumeKey) : -1;
            _resumeKey = null;
            if (resume >= 0)
            {
                _currentIndex = resume;
                return;
            }
            // Fresh open: the current tab's content rather than the tab strip.
            int content = FirstContentIndex();
            if (content >= 0) _currentIndex = content;
        }

        protected override void OnDeactivating()
        {
            // Pre-empted by a navigator opened on top (chat, Gathering page): keep the level and
            // focus so the blade resumes there. A closed blade resets in DetectScreen.
            _resumeKey = CurrentEntry?.Key;
            base.OnDeactivating();
            _signature = null;
        }

        /// <summary>
        /// Where a fresh open or a tab switch lands: the first folder (the friends themselves),
        /// else the first entry after the tab strip and the status line.
        /// </summary>
        private int FirstContentIndex()
        {
            int folder = _entries.FindIndex(e => (e as Entry)?.Kind == EntryKind.Folder);
            return folder >= 0 ? folder
                : _entries.FindIndex(e => (e as Entry)?.Kind != EntryKind.Tab && (e as Entry)?.Key != "status");
        }

        private string _resumeKey;

        private GameObject FindFriendInvitePanel()
        {
            var type = GameServices.ResolveType(FriendInvitePanelTypeName);
            var panel = type != null ? UnityEngine.Object.FindObjectOfType(type) as MonoBehaviour : null;
            return panel != null && panel.gameObject.activeInHierarchy ? panel.gameObject : null;
        }

        protected override bool ValidateElements()
        {
            if (_blade == null || !_blade.gameObject.activeInHierarchy)
            {
                _blade = null;
                return false;
            }
            return base.ValidateElements();
        }

        public override void OnSceneChanged(string sceneName)
        {
            if (_isActive) Deactivate();
            _blade = null;
            SocialV2Access.Reset();
        }

        #endregion
    }
}
