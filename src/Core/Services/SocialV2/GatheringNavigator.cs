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
    /// The Gathering pages the SocialV2 blade opens in its content area (GatheringsContentController):
    ///
    /// Home page (a Gathering selected in the blade):
    ///   Overview: name and "x/y Online" → tabs (About, Chat, role-gated ones) → Members → Invite → Close
    ///   Tab:      About as text lines; Chat as messages + field + Send; any other tab read generically
    ///   Members:  grouped by status folder; Left/Right cycle a member's info panel actions
    ///             (Promote to Admin, Demote, Kick, Add Friend, Block, Report ...)
    /// Create wizard: the current step's fields (name, description, focus, language, icon) with
    ///   Previous/Next; announces "Step x/y" when the step changes.
    /// Join panel: the invite code field; Enter on it joins.
    ///
    /// Backspace goes up a level, then closes the page. The invite popup (GatheringInvitePopup, a
    /// PopupBase) is handled by BaseNavigator's popup mode.
    ///
    /// The Gathering page prefabs were not in the downloaded bundles when this was written (only
    /// their code), so this is built from decompiled code alone and reads controls generically
    /// where the layout is unknown. Not yet run in game; see docs/SOCIAL_V2.md.
    /// </summary>
    public class GatheringNavigator : SocialListNavigatorBase
    {
        #region Constants

        // Above the blade (61); below the SocialV2 direct chat (64).
        private const int GatheringPriority = 63;
        private const float DetectIntervalSeconds = 0.25f;
        private const float PollSeconds = 0.5f;

        private const string HomePageTypeName = "Wizards.Arena.Gathering.GatheringHomePageTabPopulator";
        private const string CreateControllerTypeName = "Wizards.Arena.Gathering.GatheringCreateController";
        private const string CreateStepTypeName = "Wizards.Arena.Gathering.GatheringCreateStep";
        private const string JoinPanelTypeName = "GatheringInviteCodePanel";
        private const string AboutTabTypeName = "Wizards.Arena.Gathering.GatheringAboutTab";
        private const string ChatTabTypeName = "Wizards.Arena.Gathering.GatheringChatTab";
        private const string MembersListTypeName = "Wizards.Mtga.Social.SocialGatheringMembersList";
        private const string TileIconTypeName = "Wizards.Arena.Gathering.GatheringTileIcon";
        private const string ClearContentMessageTypeName = "Wizards.Arena.Gathering.Message_ClearCurrentGatheringContent";
        private const string TabControllerTypeName = "Wizards.GeneralUtilities.TabSystem.TabController";
        private const string TabEntryTypeName = "Wizards.GeneralUtilities.TabSystem.TabEntry";
        private const string TabSectionTypeName = "Wizards.GeneralUtilities.TabSystem.ITabSection";

        #endregion

        #region Identity

        public override string NavigatorId => "Gathering";
        public override string ScreenName => _mode == Mode.Home && !string.IsNullOrEmpty(_gatheringName)
            ? Strings.ScreenGathering(_gatheringName)
            : (_pageTitle ?? Strings.ScreenSocial);
        public override int Priority => GatheringPriority;
        protected override bool SupportsCardNavigation => false;
        protected override bool AcceptSpaceKey => false;

        #endregion

        #region State

        private enum Mode { Home, Create, Join }
        private enum Level { Overview, Tab, Members }
        private enum EntryKind { Text, TabHeader, MembersEntry, InviteButton, CloseButton, Control, Row, IconTile, Field }

        private sealed class Entry : SocialEntry
        {
            public EntryKind Kind;
            public Button Button;
        }

        private Mode _mode;
        private Level _level = Level.Overview;
        private MonoBehaviour _page;            // home page populator / create controller / join panel
        private MonoBehaviour _membersList;     // SocialUserList inside SocialGatheringMembersList
        private MonoBehaviour _chatWindow;      // the Chat tab's SocialUserChatWindow, when it is shown
        private string _gatheringName;
        private string _pageTitle;
        private string _returnKey;
        private float _detectTimer;
        private float _pollTimer;
        private const float TabOpenDelaySeconds = 0.25f;
        private float _tabOpenTimer = -1f;
        private string _pendingTabTitle;
        private string _signature;


        protected override MonoBehaviour CurrentSocialUserList => _membersList;
        protected override MonoBehaviour ActiveChatWindow => _level == Level.Tab ? _chatWindow : null;

        private Entry EntryAt(int index) => index >= 0 && index < _entries.Count ? _entries[index] as Entry : null;

        #endregion

        #region Reflection

        private sealed class Handles
        {
            public Type HomePageType, CreateControllerType, CreateStepType, JoinPanelType;
            public Type AboutTabType, ChatTabType, MembersListType, TileIconType;

            // Home page
            public FieldInfo HomeClose, HomeMembers, HomeName, HomeMemberCount;
            public PropertyInfo Tabs, CurrentTab, TabHeader, TabSection, SectionActiveObject;
            // About tab: name, description, access, language, focus (rendered Localize/TMP)
            public FieldInfo[] AboutFields;
            public FieldInfo ChatTabWindow;
            public FieldInfo MembersInner, MembersInvite;
            // Create wizard
            public FieldInfo ActiveStepObject, StepNext, StepPrevious, StepProgress;
            // Join panel
            public FieldInfo JoinInput, JoinError;
            public MethodInfo JoinClose;
        }

        private static Handles _h;

        private static Handles H
        {
            get
            {
                if (_h != null) return _h;
                var h = new Handles
                {
                    HomePageType = GameServices.ResolveType(HomePageTypeName),
                    CreateControllerType = GameServices.ResolveType(CreateControllerTypeName),
                    CreateStepType = GameServices.ResolveType(CreateStepTypeName),
                    JoinPanelType = GameServices.ResolveType(JoinPanelTypeName),
                    AboutTabType = GameServices.ResolveType(AboutTabTypeName),
                    ChatTabType = GameServices.ResolveType(ChatTabTypeName),
                    MembersListType = GameServices.ResolveType(MembersListTypeName),
                    TileIconType = GameServices.ResolveType(TileIconTypeName),
                };
                if (h.HomePageType != null)
                {
                    h.HomeClose = h.HomePageType.GetField("_closeButton", PrivateInstance);
                    h.HomeMembers = h.HomePageType.GetField("_gatheringMembersList", PrivateInstance);
                    h.HomeName = h.HomePageType.GetField("_gatheringName", PrivateInstance);
                    h.HomeMemberCount = h.HomePageType.GetField("_memberCount", PrivateInstance);
                }
                var tabController = GameServices.ResolveType(TabControllerTypeName);
                h.Tabs = tabController?.GetProperty("Tabs", PublicInstance);
                h.CurrentTab = tabController?.GetProperty("CurrentTab", PublicInstance);
                var tabEntry = GameServices.ResolveType(TabEntryTypeName);
                h.TabHeader = tabEntry?.GetProperty("Header", PublicInstance);
                h.TabSection = tabEntry?.GetProperty("Section", PublicInstance);
                h.SectionActiveObject = GameServices.ResolveType(TabSectionTypeName)?.GetProperty("ActiveObject");

                h.AboutFields = h.AboutTabType == null ? new FieldInfo[0] : new[]
                {
                    "_gatheringName", "_gatheringDescription", "_gatheringAccess", "_gatheringLanguage", "_gatheringFocuses",
                }.Select(n => h.AboutTabType.GetField(n, PrivateInstance)).ToArray();
                h.ChatTabWindow = h.ChatTabType?.GetField("_chatWindow", PrivateInstance);
                h.MembersInner = h.MembersListType?.GetField("_socialUserList", PrivateInstance);
                h.MembersInvite = h.MembersListType?.GetField("_invitePopupButton", PrivateInstance);

                h.ActiveStepObject = h.CreateControllerType?.GetField("_activeStepObject", AllInstanceFlags);
                if (h.CreateStepType != null)
                {
                    h.StepNext = h.CreateStepType.GetField("_nextButton", AllInstanceFlags);
                    h.StepPrevious = h.CreateStepType.GetField("_previousButton", AllInstanceFlags);
                    h.StepProgress = h.CreateStepType.GetField("_progressText", AllInstanceFlags);
                }
                if (h.JoinPanelType != null)
                {
                    h.JoinInput = h.JoinPanelType.GetField("_inputField", PrivateInstance);
                    h.JoinError = h.JoinPanelType.GetField("_errorText", PrivateInstance);
                    h.JoinClose = h.JoinPanelType.GetMethod("Close", PublicInstance);
                }
                return _h = h;
            }
        }

        /// <summary>Game labels for the About tab lines, in AboutFields order.</summary>
        private static readonly string[] AboutLabelKeys =
        {
            "Gatherings/About/Title", "Gatherings/About/Description", "Gatherings/About/Access",
            "Gatherings/About/Language", "Gatherings/About/Focus",
        };

        #endregion

        public GatheringNavigator(IAnnouncementService announcer) : base(announcer) { }

        #region Detection

        protected override bool DetectScreen()
        {
            if (_page != null && _page.gameObject.activeInHierarchy) return true;
            _page = null;

            _detectTimer -= Time.deltaTime;
            if (_detectTimer > 0) return false;
            _detectTimer = DetectIntervalSeconds;
            if (!SocialV2Access.IsActive) return false;

            if (TryFind(H.HomePageType, Mode.Home) || TryFind(H.CreateControllerType, Mode.Create) || TryFind(H.JoinPanelType, Mode.Join))
            {
                _level = Level.Overview;
                _returnKey = null;
                return true;
            }
            return false;
        }

        private bool TryFind(Type type, Mode mode)
        {
            if (type == null) return false;
            var found = UnityEngine.Object.FindObjectOfType(type) as MonoBehaviour;
            if (found == null || !found.gameObject.activeInHierarchy) return false;
            _page = found;
            _mode = mode;
            return true;
        }

        #endregion

        #region Discovery

        protected override void DiscoverElements()
        {
            _entries.Clear();
            _chatWindow = null;
            switch (_mode)
            {
                case Mode.Home: DiscoverHome(); break;
                case Mode.Create: DiscoverCreateStep(); break;
                case Mode.Join: DiscoverJoin(); break;
            }
            if (_elements.Count == 0 && _page != null)
                AddEntry(new Entry { Kind = EntryKind.Text, Target = _page.gameObject, Key = "placeholder" }, ScreenName, UIElementClassifier.ElementRole.TextBlock);
            _signature = BuildSignature();
        }

        private void DiscoverHome()
        {
            _gatheringName = ReadText(H.HomeName?.GetValue(_page));
            var membersWidget = H.HomeMembers?.GetValue(_page) as MonoBehaviour;
            _membersList = membersWidget != null ? H.MembersInner?.GetValue(membersWidget) as MonoBehaviour : null;

            switch (_level)
            {
                case Level.Tab: DiscoverCurrentTab(); return;
                case Level.Members: DiscoverMembers(); return;
            }

            string memberCount = ReadText(H.HomeMemberCount?.GetValue(_page));
            AddText(string.IsNullOrEmpty(memberCount) ? _gatheringName : $"{_gatheringName}, {memberCount}", "header");

            foreach (var header in GetTabHeaders())
                AddEntry(new Entry { Kind = EntryKind.TabHeader, Target = header, Key = "tab:" + header.GetInstanceID() },
                    UITextExtractor.GetText(header), UIElementClassifier.ElementRole.Tab);

            if (_membersList != null)
            {
                int count = SocialUserListReader.ReadFolders(_membersList).Sum(f => f.Rows.Count(r => r.Kind == SocialRowKind.User));
                string title = UITextExtractor.ResolveLocKey("Gatherings/Header/Members");
                AddEntry(new Entry { Kind = EntryKind.MembersEntry, Target = _membersList.gameObject, Key = "members" },
                    string.IsNullOrEmpty(title) ? count.ToString() : $"{title}, {count}", UIElementClassifier.ElementRole.Button);
            }

            var invite = membersWidget != null ? H.MembersInvite?.GetValue(membersWidget) as Button : null;
            if (invite != null && invite.gameObject.activeInHierarchy)
                AddEntry(new Entry { Kind = EntryKind.InviteButton, Target = invite.gameObject, Button = invite, Key = "invite" },
                    UITextExtractor.ResolveLocKey("Social/Gatherings/InviteToGathering") ?? UITextExtractor.GetText(invite.gameObject),
                    UIElementClassifier.ElementRole.Button);

            var close = H.HomeClose?.GetValue(_page) as Button;
            if (close != null)
                AddEntry(new Entry { Kind = EntryKind.CloseButton, Target = close.gameObject, Button = close, Key = "close" },
                    Strings.GatheringClose, UIElementClassifier.ElementRole.Button);
        }

        private void DiscoverCurrentTab()
        {
            var section = CurrentSectionObject();
            if (section == null) { _level = Level.Overview; DiscoverHome(); return; }

            var about = H.AboutTabType != null ? section.GetComponent(H.AboutTabType) as MonoBehaviour : null;
            if (about != null)
            {
                for (int i = 0; i < H.AboutFields.Length; i++)
                {
                    string value = ReadText(H.AboutFields[i]?.GetValue(about));
                    if (string.IsNullOrEmpty(value)) continue;
                    string label = UITextExtractor.ResolveLocKey(AboutLabelKeys[i]);
                    AddText(string.IsNullOrEmpty(label) ? value : $"{label} {value}", "about:" + i, about.gameObject);
                }
                return;
            }

            var chatTab = H.ChatTabType != null ? section.GetComponent(H.ChatTabType) as MonoBehaviour : null;
            if (chatTab != null)
            {
                _chatWindow = H.ChatTabWindow?.GetValue(chatTab) as MonoBehaviour;
                // Messages get no target: Enter on one re-reads it instead of clicking the tab.
                if (_chatWindow != null) AddChatEntries(_chatWindow, null);
                return;
            }

            // A tab this code doesn't know (an admin tab, say): read its texts and controls in order.
            AddGenericControls(section.transform);
        }

        private void DiscoverMembers()
        {
            if (_membersList == null) { _level = Level.Overview; DiscoverHome(); return; }
            foreach (var folder in SocialUserListReader.ReadFolders(_membersList))
            {
                if (folder.Rows.Count == 0) continue;
                AddText(folder.Title, "mfolder:" + folder.Folder.GetInstanceID(), folder.Folder.gameObject);
                foreach (var row in folder.Rows)
                    AddRow(new Entry { Kind = EntryKind.Row }, row, allowChat: false);
            }
        }

        private void DiscoverCreateStep()
        {
            var stepObject = H.ActiveStepObject?.GetValue(_page) as GameObject;
            if (stepObject == null) return;
            var step = H.CreateStepType != null ? stepObject.GetComponent(H.CreateStepType) as MonoBehaviour : null;

            _pageTitle = UITextExtractor.ResolveLocKey("Gatherings/Button/CreateAGathering");
            string progress = step != null ? ReadText(H.StepProgress?.GetValue(step)) : null;
            if (!string.IsNullOrEmpty(progress)) AddText(progress, "progress", stepObject);

            // Navigation buttons last, in reading order Previous, Next.
            var navButtons = new List<Button>();
            if (step != null)
            {
                foreach (var field in new[] { H.StepPrevious, H.StepNext })
                    if (field?.GetValue(step) is Button b && b != null) navButtons.Add(b);
            }

            AddGenericControls(stepObject.transform, navButtons);

            foreach (var button in navButtons.Where(b => b.gameObject.activeInHierarchy))
                AddEntry(new Entry { Kind = EntryKind.Control, Target = button.gameObject, Button = button, Key = "nav:" + button.GetInstanceID() },
                    UITextExtractor.GetText(button.gameObject), UIElementClassifier.ElementRole.Button);
        }

        private void DiscoverJoin()
        {
            _pageTitle = UITextExtractor.ResolveLocKey("Gatherings/Button/EnterGatheringCode");
            string instruction = UITextExtractor.ResolveLocKey("Gatherings/Invite/Instruction");
            if (!string.IsNullOrEmpty(instruction)) AddText(instruction, "instruction", _page.gameObject);

            var field = H.JoinInput?.GetValue(_page) as TMP_InputField;
            if (field != null)
                AddEntry(new Entry { Kind = EntryKind.Field, Target = field.gameObject, Key = "code" },
                    BuildLabel(field.gameObject) ?? _pageTitle, UIElementClassifier.ElementRole.TextField);

            var error = H.JoinError?.GetValue(_page) as Component;
            if (error != null && error.gameObject.activeInHierarchy)
                AddText(ReadText(error), "error", error.gameObject);
        }

        /// <summary>
        /// Texts and controls under <paramref name="root"/> in hierarchy order. Used where the
        /// layout is unknown (create wizard steps, unrecognised tabs). Icon tiles of the create
        /// wizard have no text and are numbered.
        /// </summary>
        private void AddGenericControls(Transform root, ICollection<Button> skip = null)
        {
            int iconNumber = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(false))
            {
                var go = t.gameObject;
                if (H.TileIconType != null && go.GetComponent(H.TileIconType) != null)
                {
                    var tile = go.GetComponentInChildren<Button>(false);
                    if (tile != null)
                        AddEntry(new Entry { Kind = EntryKind.IconTile, Target = tile.gameObject, Button = tile, Key = "icon:" + (++iconNumber) },
                            Strings.GatheringIcon(iconNumber), UIElementClassifier.ElementRole.Button);
                    continue;
                }
                if (IsInsideIconTile(t, root)) continue;

                var selectable = go.GetComponent<Selectable>();
                if (selectable != null)
                {
                    if (skip != null && selectable is Button b && skip.Contains(b)) continue;
                    if (!selectable.IsInteractable() || IsInsideOtherSelectable(t, root)) continue;
                    var classification = UIElementClassifier.Classify(go);
                    if (classification == null || !classification.IsNavigable) continue;
                    AddEntry(new Entry { Kind = EntryKind.Control, Target = go, Key = "ctl:" + go.GetInstanceID() },
                        BuildElementLabel(classification), classification.Role);
                    continue;
                }

                // Loose text not belonging to a control (headings, descriptions). Skip text already
                // listed, e.g. the step progress read from its field above.
                var text = go.GetComponent<TMP_Text>();
                if (text != null && !IsInsideOtherSelectable(t, root) && go.GetComponentInParent<TMP_InputField>() == null)
                {
                    string value = UITextExtractor.CleanText(text.text);
                    if (!string.IsNullOrEmpty(value) && !_elements.Any(e => e.Label == value))
                        AddText(value, "txt:" + go.GetInstanceID(), go);
                }
            }
        }

        private bool IsInsideIconTile(Transform t, Transform root)
        {
            if (H.TileIconType == null) return false;
            for (var p = t.parent; p != null && p != root; p = p.parent)
                if (p.GetComponent(H.TileIconType) != null) return true;
            return false;
        }

        private static bool IsInsideOtherSelectable(Transform t, Transform root)
        {
            for (var p = t.parent; p != null && p != root; p = p.parent)
                if (p.GetComponent<Selectable>() != null) return true;
            return false;
        }

        private string BuildLabel(GameObject go)
        {
            var classification = UIElementClassifier.Classify(go);
            return classification != null ? BuildElementLabel(classification) : null;
        }

        private void AddText(string text, string key, GameObject target = null)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            AddEntry(new Entry { Kind = EntryKind.Text, Target = target, Key = key }, text, UIElementClassifier.ElementRole.TextBlock);
        }

        private static string ReadText(object component)
        {
            var c = component as Component;
            if (c == null) return null;
            var tmp = c as TMP_Text ?? c.GetComponent<TMP_Text>();
            return tmp != null ? UITextExtractor.CleanText(tmp.text) : null;
        }

        private List<GameObject> GetTabHeaders()
        {
            var headers = new List<GameObject>();
            if (_page == null || H.Tabs == null || H.TabHeader == null) return headers;
            if (!(H.Tabs.GetValue(_page) is IEnumerable tabs)) return headers;
            foreach (var tab in tabs)
            {
                // Role-gated tabs the player may not see are hidden by the game.
                var header = tab != null ? H.TabHeader.GetValue(tab) as Component : null;
                if (header != null && header.gameObject.activeInHierarchy) headers.Add(header.gameObject);
            }
            return headers;
        }

        private GameObject CurrentSectionObject()
        {
            var current = H.CurrentTab?.GetValue(_page);
            var section = current != null ? H.TabSection?.GetValue(current) : null;
            return section != null ? H.SectionActiveObject?.GetValue(section) as GameObject : null;
        }

        private string CurrentTabName()
        {
            var current = H.CurrentTab?.GetValue(_page);
            var header = current != null ? H.TabHeader?.GetValue(current) as Component : null;
            return header != null ? UITextExtractor.GetText(header.gameObject) : null;
        }

        #endregion

        #region Activation

        protected override bool OnElementActivated(int index, GameObject element)
        {
            var entry = EntryAt(index);
            if (entry == null) return false;

            switch (entry.Kind)
            {
                case EntryKind.TabHeader:
                    UIElementClassifier.TryGetTabHeaderState(entry.Target, out bool selected, out _);
                    if (!selected) UIActivator.Activate(entry.Target);
                    _returnKey = entry.Key;
                    // The tab's section may be built at the end of the frame: read it shortly after.
                    _pendingTabTitle = UITextExtractor.GetText(entry.Target);
                    _tabOpenTimer = TabOpenDelaySeconds;
                    return true;

                case EntryKind.MembersEntry:
                    _returnKey = entry.Key;
                    EnterLevel(Level.Members, _elements[index].Label);
                    return true;

                case EntryKind.InviteButton:
                case EntryKind.CloseButton:
                    entry.Button?.onClick.Invoke();
                    return true;

                case EntryKind.IconTile:
                    entry.Button?.onClick.Invoke();
                    _announcer.AnnounceInterrupt($"{_elements[index].Label}, {Strings.Selected}");
                    return true;

                case EntryKind.Text:
                    _announcer.AnnounceInterrupt(_elements[index].Label);
                    return true;
            }
            return false;
        }

        private void EnterLevel(Level level, string title)
        {
            if (level != Level.Members) SocialUserListReader.HideInfoPanel(_membersList);
            _level = level;
            RebuildAt(level == Level.Overview ? _returnKey : null);

            if (level == Level.Tab && _chatWindow != null)
            {
                _chatWatch.Reset(_chatWindow);
                // Land on the newest message, or the message field.
                int input = _entries.FindIndex(e => e.Key == "chat:input");
                int messages = _entries.Count(e => e.Key != null && e.Key.StartsWith("msg:"));
                _currentIndex = messages > 0 && input > 0 ? input - 1 : Math.Max(0, input);
            }

            string current = GetElementAnnouncement(_currentIndex);
            if (level == Level.Overview)
                _announcer.AnnounceInterrupt(current);
            else
                _announcer.AnnounceInterrupt(Strings.WithHint($"{title}. {current}", "GatheringContentHint"));
        }

        #endregion

        #region Input

        protected override bool HandleCustomInput()
        {
            if (_level == Level.Members) LoadPanelActionsOnArrow();
            if (!KeyInput.GetKeyDown(KeyCode.Backspace)) return false;

            if (_mode == Mode.Home && _level != Level.Overview)
            {
                EnterLevel(Level.Overview, null);
                return true;
            }
            ClosePage();
            return true;
        }

        // The join panel's code field needs no special Enter handling: Enter while editing reaches
        // the field's own onSubmit (→ JoinGatheringByInviteCode, then the panel closes), the same
        // way the old FriendInvitePanel submits (see BaseNavigator.Popup).

        private void ClosePage()
        {
            SocialUserListReader.HideInfoPanel(_membersList);
            switch (_mode)
            {
                case Mode.Home:
                    (H.HomeClose?.GetValue(_page) as Button)?.onClick.Invoke();
                    break;
                case Mode.Join:
                    H.JoinClose?.Invoke(_page, null);
                    break;
                default:
                    var messageType = GameServices.ResolveType(ClearContentMessageTypeName);
                    if (messageType != null) GameServices.Raise(Activator.CreateInstance(messageType));
                    break;
            }
            _announcer.AnnounceInterrupt(Strings.NavigatingBack);
        }

        #endregion

        #region Update

        public override void Update()
        {
            base.Update();
            if (!_isActive) return;

            UpdateChatSend();

            if (_tabOpenTimer >= 0)
            {
                _tabOpenTimer -= Time.deltaTime;
                if (_tabOpenTimer < 0) EnterLevel(Level.Tab, _pendingTabTitle);
                return;
            }

            _pollTimer -= Time.deltaTime;
            if (_pollTimer > 0) return;
            _pollTimer = PollSeconds;

            if (BuildSignature() == _signature) return;

            if (_mode == Mode.Create)
            {
                // A new wizard step was loaded: announce its progress and first field.
                RebuildAt(null);
                _announcer.AnnounceInterrupt(Strings.WithHint($"{ScreenName}. {GetElementAnnouncement(_currentIndex)}", "GatheringCreateHint"));
                return;
            }

            if (ActiveChatWindow != null) AnnounceNewChatMessages();
            RebuildPreservingFocus();
        }

        private string BuildSignature()
        {
            if (_page == null) return string.Empty;
            switch (_mode)
            {
                case Mode.Create:
                    var step = H.ActiveStepObject?.GetValue(_page) as GameObject;
                    return step != null ? step.GetInstanceID().ToString() : "none";
                case Mode.Join:
                    var error = H.JoinError?.GetValue(_page) as Component;
                    return error != null && error.gameObject.activeInHierarchy ? "error:" + ReadText(error) : "ok";
                default:
                    switch (_level)
                    {
                        case Level.Members:
                            return _membersList == null ? "none" : string.Join("|",
                                SocialUserListReader.ReadFolders(_membersList).SelectMany(f => f.Rows).Select(r => r.Label));
                        case Level.Tab:
                            var chat = _chatWindow;
                            return (CurrentTabName() ?? "") + ":" + (chat != null ? SocialChatReader.ReadMessages(chat).Count.ToString() : "");
                        default:
                            return ReadText(H.HomeMemberCount?.GetValue(_page)) + "|" + GetTabHeaders().Count
                                   + "|" + (_membersList != null ? SocialUserListReader.ReadFolders(_membersList).Sum(f => f.Rows.Count) : 0);
                    }
            }
        }

        #endregion

        #region Announcements and Lifecycle

        protected override string GetActivationAnnouncement()
        {
            string core = $"{ScreenName}. {GetElementAnnouncement(_currentIndex)}";
            switch (_mode)
            {
                case Mode.Create: return Strings.WithHint(core, "GatheringCreateHint");
                case Mode.Join: return Strings.WithHint(core, "GatheringJoinHint");
                default: return Strings.WithHint(core, "GatheringTabsHint");
            }
        }

        protected override void OnActivated()
        {
            EnablePopupDetection();
            _pollTimer = PollSeconds;
            _tabOpenTimer = -1f;
            // The join panel opens with its code field already selected: land on it.
            if (_mode == Mode.Join)
            {
                int field = _entries.FindIndex(e => e.Key == "code");
                if (field >= 0) _currentIndex = field;
            }
        }

        protected override void OnDeactivating()
        {
            base.OnDeactivating();
            _signature = null;
            _chatWindow = null;
            _membersList = null;
            _level = Level.Overview;
            _pageTitle = null;
        }

        protected override bool ValidateElements()
        {
            if (_page == null || !_page.gameObject.activeInHierarchy)
            {
                _page = null;
                return false;
            }
            return base.ValidateElements();
        }

        public override void OnSceneChanged(string sceneName)
        {
            if (_isActive) Deactivate();
            _page = null;
        }

        #endregion
    }
}
