using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using AccessibleArena.Core.Interfaces;
using AccessibleArena.Core.Models;
using AccessibleArena.Core.Utils;

namespace AccessibleArena.Core.Services
{
    /// <summary>
    /// Shared plumbing for navigators that list SocialV2 players (the social blade's folders and
    /// a Gathering's member list): an entry record per element, player rows whose actions are
    /// cycled with Left/Right (the info panel's buttons are fetched on the first arrow press, so
    /// browsing a list doesn't pop the panel open for every row), and a silent refresh that keeps
    /// focus on the same entry while the list changes in the background.
    /// </summary>
    public abstract class SocialListNavigatorBase : BaseNavigator
    {
        /// <summary>Per-element record, index-aligned with <c>_elements</c>.</summary>
        protected class SocialEntry
        {
            public GameObject Target;
            public string Key;          // stable identity across refreshes
            public SocialRow Row;       // set for player/custom rows
            public bool PanelLoaded;
        }

        protected readonly List<SocialEntry> _entries = new List<SocialEntry>();

        protected SocialListNavigatorBase(IAnnouncementService announcer) : base(announcer) { }

        /// <summary>The SocialUserList the current rows belong to (needed for the info panel).</summary>
        protected abstract MonoBehaviour CurrentSocialUserList { get; }

        /// <summary>
        /// Add an element. Bypasses AddElement's duplicate check on purpose: several entries may
        /// share one target object (Gatherings in a recycled list, text lines of one tab).
        /// </summary>
        protected void AddEntry(SocialEntry entry, string label,
            UIElementClassifier.ElementRole role = UIElementClassifier.ElementRole.Unknown,
            List<SocialRowAction> actions = null)
        {
            _entries.Add(entry);
            _elements.Add(new NavigableElement
            {
                GameObject = entry.Target,
                Label = label,
                Role = role,
                AttachedActions = actions?.Select(a => new AttachedAction { Id = a.Id, Label = a.Label }).ToList(),
            });
        }

        /// <summary>Add a list row (player, custom button or static text) with its own actions.</summary>
        protected void AddRow(SocialEntry entry, SocialRow row, bool allowChat)
        {
            entry.Row = row;
            entry.Target = row.Target ?? row.View.gameObject;
            entry.Key = entry.Key ?? "row:" + row.View.GetInstanceID();
            var role = row.Kind == SocialRowKind.Static ? UIElementClassifier.ElementRole.TextBlock : UIElementClassifier.ElementRole.Button;
            AddEntry(entry, row.Label, role, SocialUserListReader.GetRowActions(row, allowChat));
        }

        protected SocialEntry CurrentEntry => IsValidIndex && _currentIndex < _entries.Count ? _entries[_currentIndex] : null;

        /// <summary>Call from HandleCustomInput: on Left/Right over a player, append the info panel's actions first.</summary>
        protected void LoadPanelActionsOnArrow()
        {
            if (!KeyInput.GetKeyDown(KeyCode.LeftArrow) && !KeyInput.GetKeyDown(KeyCode.RightArrow)) return;
            var entry = CurrentEntry;
            if (entry?.Row == null || entry.PanelLoaded || entry.Row.Kind != SocialRowKind.User) return;
            entry.PanelLoaded = true;

            var panelActions = SocialUserListReader.LoadPanelActions(CurrentSocialUserList, entry.Row);
            if (panelActions.Count == 0) return;

            var element = _elements[_currentIndex];
            var actions = element.AttachedActions ?? new List<AttachedAction>();
            actions.AddRange(panelActions.Select(a => new AttachedAction { Id = a.Id, Label = a.Label }));
            element.AttachedActions = actions;
            _elements[_currentIndex] = element;
        }

        protected override void ActivateCurrentElement()
        {
            var entry = CurrentEntry;
            if (entry?.Key == "chat:send" && ActiveChatWindow != null)
            {
                // The game's send button does not check for an empty field.
                if (SocialChatReader.Send(ActiveChatWindow))
                    _announcer.Announce(Strings.ChatMessageSent, AnnouncementPriority.High);
                return;
            }
            if (entry?.Row == null)
            {
                base.ActivateCurrentElement();
                return;
            }

            var actions = _elements[_currentIndex].AttachedActions;
            if (_currentActionIndex > 0 && actions != null && _currentActionIndex <= actions.Count)
            {
                RunRowAction(entry.Row, actions[_currentActionIndex - 1].Id);
                _currentActionIndex = 0;
                return;
            }

            switch (entry.Row.Kind)
            {
                case SocialRowKind.Button:
                    SocialUserListReader.Interact(entry.Row, "LeftClick");
                    break;
                case SocialRowKind.Static:
                    _announcer.AnnounceInterrupt(entry.Row.Label);
                    break;
                default:
                    // Enter on the row runs its main action (Chat, Open). Requests have no single
                    // obvious one, and members only have panel actions: ask for an explicit choice.
                    string firstId = actions != null && actions.Count > 0 ? actions[0].Id : null;
                    if (firstId == null || firstId == "Accept" || firstId == "Decline")
                        _announcer.AnnounceInterrupt(Strings.SocialUseActions);
                    else
                        RunRowAction(entry.Row, firstId);
                    break;
            }
        }

        private void RunRowAction(SocialRow row, string actionId)
        {
            if (!SocialUserListReader.RunRowAction(CurrentSocialUserList, row, actionId))
                _announcer.AnnounceInterrupt(Strings.ActionNotAvailable);
        }

        /// <summary>
        /// Rediscover the current level. Focus stays on the entry with the same key; only when that
        /// entry is gone is the new current element announced.
        /// </summary>
        protected void RebuildPreservingFocus()
        {
            string key = CurrentEntry?.Key;
            int oldIndex = _currentIndex;
            _elements.Clear();
            _entries.Clear();
            DiscoverElements();

            int restored = key != null ? _entries.FindIndex(e => e.Key == key) : -1;
            if (restored >= 0)
            {
                _currentIndex = restored;
                return;
            }
            _currentIndex = _elements.Count == 0 ? -1 : Math.Max(0, Math.Min(oldIndex, _elements.Count - 1));
            _currentActionIndex = 0;
            AnnounceCurrentElement();
        }

        /// <summary>Rediscover and put focus on the entry with <paramref name="key"/> (or the first).</summary>
        protected void RebuildAt(string key)
        {
            _elements.Clear();
            _entries.Clear();
            DiscoverElements();
            int index = key != null ? _entries.FindIndex(e => e.Key == key) : -1;
            _currentIndex = _elements.Count == 0 ? -1 : Math.Max(0, index);
            _currentActionIndex = 0;
        }

        #region Chat (direct conversation window and a Gathering's Chat tab)

        protected readonly SocialChatWatch _chatWatch = new SocialChatWatch();

        // Enter in the message field: the game's own submit may already have sent and cleared it,
        // so the outcome is checked one frame later (see UpdateChatSend).
        private string _pendingSendText;
        private MonoBehaviour _pendingSendWindow;

        /// <summary>The chat window whose message field Enter should send from, or null.</summary>
        protected virtual MonoBehaviour ActiveChatWindow => null;

        /// <summary>Messages (oldest first), then the message field and the Send button.</summary>
        protected void AddChatEntries(MonoBehaviour window, GameObject textTarget)
        {
            foreach (var line in SocialChatReader.ReadMessages(window))
                AddEntry(new SocialEntry { Target = textTarget, Key = "msg:" + line.Id }, line.Label, UIElementClassifier.ElementRole.TextBlock);

            var field = SocialChatReader.GetInputField(window);
            if (field != null)
                AddEntry(new SocialEntry { Target = field.gameObject, Key = "chat:input" }, Strings.ChatInputField, UIElementClassifier.ElementRole.TextField);

            var send = SocialChatReader.GetSendButton(window);
            if (send != null)
                AddEntry(new SocialEntry { Target = send.gameObject, Key = "chat:send" }, Strings.ChatSendButton, UIElementClassifier.ElementRole.Button);
        }

        protected override void HandleInputFieldNavigation()
        {
            var window = ActiveChatWindow;
            if (window != null && (KeyInput.GetKeyDown(KeyCode.Return) || KeyInput.GetKeyDown(KeyCode.KeypadEnter))
                && !KeyInput.GetKey(KeyCode.LeftShift) && !KeyInput.GetKey(KeyCode.RightShift))
            {
                var field = SocialChatReader.GetInputField(window);
                _pendingSendText = field != null ? field.text : null;
                _pendingSendWindow = window;
                return;
            }
            base.HandleInputFieldNavigation();
        }

        /// <summary>Call every frame from Update while a chat is shown.</summary>
        protected void UpdateChatSend()
        {
            if (_pendingSendWindow == null) return;
            var window = _pendingSendWindow;
            string before = UITextExtractor.CleanText(_pendingSendText);
            _pendingSendWindow = null;
            _pendingSendText = null;

            var field = SocialChatReader.GetInputField(window);
            bool stillThere = field != null && !string.IsNullOrWhiteSpace(UITextExtractor.CleanText(field.text));
            if (stillThere)
            {
                // The game did not submit (e.g. the field lost focus first): send through its button.
                if (SocialChatReader.Send(window))
                    _announcer.Announce(Strings.ChatMessageSent, AnnouncementPriority.High);
            }
            else if (!string.IsNullOrWhiteSpace(before))
            {
                _announcer.Announce(Strings.ChatMessageSent, AnnouncementPriority.High);
            }
        }

        /// <summary>Speak messages from others that arrived since the last call.</summary>
        protected void AnnounceNewChatMessages()
        {
            foreach (var line in _chatWatch.TakeNewIncoming())
                _announcer.Announce(Strings.SocialNewMessage(line.Label), AnnouncementPriority.High);
        }

        #endregion

        /// <summary>
        /// The social panels act on everything through the mod (row interactions, button
        /// onClick), never through Unity's Submit. The blade also moves the EventSystem
        /// selection on its own (list refreshes), so a leaked Submit clicks whatever row or
        /// button was selected last: Enter on "Your status" opened a direct challenge through
        /// the Challenges folder's create button. Keep the game's Submit blocked while a social
        /// navigator has focus; BaseNavigator clears the flag on deactivation.
        /// </summary>
        protected override void UpdateEventSystemSelection()
        {
            base.UpdateEventSystemSelection();
            InputManager.BlockSubmitForToggle = true;
        }

        protected override void OnDeactivating()
        {
            SocialUserListReader.HideInfoPanel(CurrentSocialUserList);
            _entries.Clear();
            _pendingSendWindow = null;
            _pendingSendText = null;
        }
    }
}
