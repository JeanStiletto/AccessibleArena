using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using AccessibleArena.Core.Models;
using AccessibleArena.Core.Utils;
using static AccessibleArena.Core.Utils.ReflectionUtils;

namespace AccessibleArena.Core.Services
{
    /// <summary>One chat message, oldest first.</summary>
    public sealed class SocialChatLine
    {
        public ulong Id;
        public string Label;
        public bool FromLocalUser;
    }

    /// <summary>
    /// Tracks which messages of one chat window were already seen, so a navigator can announce
    /// only what arrived since (incoming messages; your own are confirmed when sent).
    /// </summary>
    public sealed class SocialChatWatch
    {
        private readonly HashSet<ulong> _seen = new HashSet<ulong>();
        private MonoBehaviour _window;

        /// <summary>Start watching a window; everything already in it counts as seen.</summary>
        public void Reset(MonoBehaviour window)
        {
            _window = window;
            _seen.Clear();
            foreach (var line in SocialChatReader.ReadMessages(window)) _seen.Add(line.Id);
        }

        /// <summary>Messages from others that arrived since the last call.</summary>
        public List<SocialChatLine> TakeNewIncoming()
        {
            var fresh = new List<SocialChatLine>();
            if (_window == null) return fresh;
            foreach (var line in SocialChatReader.ReadMessages(_window))
            {
                if (_seen.Add(line.Id) && !line.FromLocalUser) fresh.Add(line);
            }
            return fresh;
        }

        public int SeenCount => _seen.Count;
    }

    /// <summary>
    /// Reads a SocialV2 chat window (<c>MTGA.Social.SocialUserChatWindow</c>). The same component
    /// serves a direct-message conversation (opened from the social blade, Discord friends included)
    /// and a Gathering's Chat tab (a lobby). Messages come from the window's model dictionary,
    /// ordered by their bubbles' sibling index.
    ///
    /// Written against decompiled code and the SocialChatWindowPrefab dump, not yet run in game.
    /// </summary>
    public static class SocialChatReader
    {
        private const string Tag = "SocialV2";
        public const string ChatWindowTypeName = "Wizards.Mtga.Social.SocialUserChatWindow";
        private const string ChatInputTypeName = "Wizards.Mtga.Social.SocialUserChatInput";
        private const string SocialMessageTypeName = "Wizards.Mtga.Social.ISocialMessage";

        private sealed class Handles
        {
            public FieldInfo ModelsById;          // Dictionary<ulong, ISocialMessage>
            public FieldInfo InstancesById;       // Dictionary<ulong, SocialUserChatMessage>
            public FieldInfo ChatInput;           // SocialUserChatInput
            public FieldInfo CloseButton;         // AdvancedButton
            public FieldInfo ChatTitle;           // string
            public FieldInfo IsLobby;             // bool

            public FieldInfo InputField;          // SocialUserChatInput._inputField
            public FieldInfo SendButton;          // SocialUserChatInput._sendButton

            public MethodInfo GetMessageContents;
            public MethodInfo GetAuthorName;
            public MethodInfo GetSentFromLocalUser;
            public MethodInfo GetIsDisclosure;
        }

        private static readonly ReflectionCache<Handles> _cache = new ReflectionCache<Handles>(
            builder: windowType =>
            {
                var h = new Handles
                {
                    ModelsById = windowType.GetField("_modelsById", PrivateInstance),
                    InstancesById = windowType.GetField("_messageIdToInstances", PrivateInstance),
                    ChatInput = windowType.GetField("_chatInput", PrivateInstance),
                    CloseButton = windowType.GetField("_closeButton", PrivateInstance),
                    ChatTitle = windowType.GetField("_chatTitle", PrivateInstance),
                    IsLobby = windowType.GetField("_isLobby", PrivateInstance),
                };
                var inputType = GameServices.ResolveType(ChatInputTypeName);
                if (inputType != null)
                {
                    h.InputField = inputType.GetField("_inputField", PrivateInstance);
                    h.SendButton = inputType.GetField("_sendButton", PrivateInstance);
                }
                var messageType = GameServices.ResolveType(SocialMessageTypeName);
                if (messageType != null)
                {
                    h.GetMessageContents = messageType.GetMethod("GetMessageContents");
                    h.GetAuthorName = messageType.GetMethod("GetAuthorName");
                    h.GetSentFromLocalUser = messageType.GetMethod("GetSentFromLocalUser");
                    h.GetIsDisclosure = messageType.GetMethod("GetIsDisclosure");
                }
                return h;
            },
            validator: h => h.ModelsById != null && h.ChatInput != null && h.InputField != null
                            && h.GetMessageContents != null,
            logTag: Tag,
            logSubject: "SocialUserChatWindow");

        private static Handles H => _cache.Handles;

        public static bool EnsureInitialized(MonoBehaviour chatWindow)
            => chatWindow != null && _cache.EnsureInitialized(chatWindow.GetType());

        /// <summary>True for a Gathering's lobby chat, false for a direct conversation.</summary>
        public static bool IsLobby(MonoBehaviour chatWindow)
            => EnsureInitialized(chatWindow) && H.IsLobby?.GetValue(chatWindow) is bool lobby && lobby;

        /// <summary>The conversation partner's name, or null for a Gathering lobby.</summary>
        public static string GetTitle(MonoBehaviour chatWindow)
        {
            if (!EnsureInitialized(chatWindow)) return null;
            if (H.IsLobby?.GetValue(chatWindow) is bool lobby && lobby) return null;
            string title = UITextExtractor.CleanText(H.ChatTitle?.GetValue(chatWindow) as string);
            return string.IsNullOrEmpty(title) ? null : title;
        }

        /// <summary>All messages, oldest first.</summary>
        public static List<SocialChatLine> ReadMessages(MonoBehaviour chatWindow)
        {
            var lines = new List<SocialChatLine>();
            if (!EnsureInitialized(chatWindow)) return lines;
            if (!(H.ModelsById.GetValue(chatWindow) is IDictionary models) || models.Count == 0) return lines;
            var instances = H.InstancesById?.GetValue(chatWindow) as IDictionary;

            var ordered = new List<(int order, SocialChatLine line)>();
            int fallback = 0;
            foreach (DictionaryEntry entry in models)
            {
                var id = (ulong)entry.Key;
                var message = entry.Value;
                int order = fallback++;
                if (instances != null && instances.Contains(id) && instances[id] is Component bubble && bubble != null)
                    order = bubble.transform.GetSiblingIndex();
                ordered.Add((order, BuildLine(id, message)));
            }
            lines.AddRange(ordered.OrderBy(o => o.order).Select(o => o.line).Where(l => !string.IsNullOrEmpty(l.Label)));
            return lines;
        }

        private static SocialChatLine BuildLine(ulong id, object message)
        {
            string text = UITextExtractor.CleanText(Call<string>(H.GetMessageContents, message));
            bool fromLocal = Call<bool>(H.GetSentFromLocalUser, message);
            string label;
            if (Call<bool>(H.GetIsDisclosure, message))
                label = text;
            else if (fromLocal)
                label = Strings.ChatMessageOutgoing(text);
            else
                label = Strings.ChatMessageIncoming(UITextExtractor.CleanText(Call<string>(H.GetAuthorName, message)), text);
            return new SocialChatLine { Id = id, Label = label, FromLocalUser = fromLocal };
        }

        public static TMP_InputField GetInputField(MonoBehaviour chatWindow)
        {
            if (!EnsureInitialized(chatWindow)) return null;
            var input = H.ChatInput.GetValue(chatWindow);
            return input != null ? H.InputField.GetValue(input) as TMP_InputField : null;
        }

        public static Button GetSendButton(MonoBehaviour chatWindow)
        {
            if (!EnsureInitialized(chatWindow)) return null;
            var input = H.ChatInput.GetValue(chatWindow);
            return input != null ? H.SendButton?.GetValue(input) as Button : null;
        }

        public static Button GetCloseButton(MonoBehaviour chatWindow)
            => EnsureInitialized(chatWindow) ? H.CloseButton?.GetValue(chatWindow) as Button : null;

        /// <summary>
        /// Send what is in the input field through the game's own send button. Returns false
        /// (and sends nothing) for an empty field - the game's SendClicked does not check.
        /// </summary>
        public static bool Send(MonoBehaviour chatWindow)
        {
            var field = GetInputField(chatWindow);
            var send = GetSendButton(chatWindow);
            if (field == null || send == null || string.IsNullOrWhiteSpace(UITextExtractor.CleanText(field.text)))
                return false;
            send.onClick.Invoke();
            return true;
        }

        private static TResult Call<TResult>(MethodInfo method, object target)
        {
            if (method == null || target == null) return default;
            try
            {
                return method.Invoke(target, null) is TResult r ? r : default;
            }
            catch (Exception ex)
            {
                Log.Warn(Tag, $"{method.Name} failed: {ex.InnerException?.Message ?? ex.Message}");
                return default;
            }
        }
    }
}
