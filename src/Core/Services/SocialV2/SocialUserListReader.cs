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
    /// <summary>What a row in a SocialV2 list is.</summary>
    public enum SocialRowKind
    {
        /// <summary>A player or challenge (SocialUser view with an ISocialUser model).</summary>
        User,
        /// <summary>A custom button row: Send Friend Request, Create Challenge, Find friends on Discord.</summary>
        Button,
        /// <summary>A custom text row: "Magic is better with friends", the Discord reward note.</summary>
        Static,
    }

    /// <summary>One row of a <c>SocialUserFolder</c>, in display order.</summary>
    public sealed class SocialRow
    {
        public MonoBehaviour View;   // SocialUser / SocialUser_ButtonListItem / SocialUser_StaticListItem
        public object Model;         // ISocialUser for User rows, null otherwise
        public SocialRowKind Kind;
        public string Label;
        public GameObject Target;    // what the navigator focuses: the row button, or the row itself
    }

    /// <summary>One <c>SocialUserFolder</c> ("Online - 3", "Incoming Friend Requests", ...).</summary>
    public sealed class SocialFolder
    {
        public MonoBehaviour Folder;
        public string Title;
        public readonly List<SocialRow> Rows = new List<SocialRow>();
    }

    /// <summary>
    /// One action of a player row. Ids are interaction names (LeftClick, Accept, Decline) or
    /// "panel:&lt;field&gt;" for an info panel button; labels are localized.
    /// </summary>
    public sealed class SocialRowAction
    {
        public const string PanelPrefix = "panel:";
        public string Id;
        public string Label;
        public bool IsDecision => Id == "Accept" || Id == "Decline";
    }

    /// <summary>An action button of the player info panel that is visible for the current player.</summary>
    public sealed class SocialPanelAction
    {
        public string FieldName;     // stable id: the panel's serialized field (e.g. "_blockButton")
        public string Label;         // the button's own localized text
        public Button Button;
    }

    /// <summary>
    /// Reads the SocialV2 list widget (<c>MTGA.Social.SocialUserList</c>) used by the new social blade
    /// (friends) and by a Gathering's member list. Model-driven: rows come from the folders'
    /// dictionaries rather than the scene hierarchy, and interactions go through the row's own
    /// <c>_onUserInteraction</c> callback, so this works whatever the layout ends up being.
    ///
    /// Shipped with the November 2026 client but gated by the SocialBladeV2Status feature toggle;
    /// written against decompiled code and the SocialBladePrefab dump, not yet run in game.
    /// See docs/SOCIAL_V2.md.
    /// </summary>
    public static class SocialUserListReader
    {
        private const string Tag = "SocialV2";

        private const string SocialUserFolderTypeName = "Wizards.Mtga.Social.SocialUserFolder";
        private const string SocialUserTypeName = "Wizards.Mtga.Social.SocialUser";
        private const string ButtonItemTypeName = "Wizards.Mtga.Social.SocialUser_ButtonListItem";
        private const string StaticItemTypeName = "Wizards.Mtga.Social.SocialUser_StaticListItem";
        private const string InfoPanelTypeName = "Wizards.Mtga.Social.SocialUserInfoPanel";
        private const string ChatControllerTypeName = "Core.Meta.MainNavigation.SocialV2.ChatController";
        private const string ISocialUserTypeName = "Wizards.Mtga.Social.ISocialUser";
        private const string InteractionEnumName = "Wizards.Mtga.Social.eSocialUserInteractionType";
        private const string ChallengeDataTypeName = "Wizards.Mtga.Social.SocialUser_ChallengeData";

        /// <summary>Info panel buttons in their prefab order (positive actions, then negative ones).</summary>
        private static readonly string[] PanelButtonFields =
        {
            "_muteButton", "_unmuteButton", "_challengeButton", "_gatheringPromoteButton",
            "_gatheringInviteButton", "_addGameFriendButton", "_addPlatformFriendButton",
            "_gatheringDemoteButton", "_gatheringKickButton", "_unfriendButton",
            "_blockButton", "_unblockButton", "_reportButton",
        };

        private sealed class Handles
        {
            // SocialUserList
            public FieldInfo Folders;            // Dictionary<SocialUserFolderType, SocialUserFolder>
            public FieldInfo FolderOrder;        // List<SocialUserFolderInfo>
            public FieldInfo InspectInstance;    // SocialUserInfoPanel
            public FieldInfo FolderInfoType;     // SocialUserFolderInfo.folderType

            // SocialUserFolder
            public FieldInfo UserObjects;        // Dictionary<ulong, ISocialUserListItem>
            public FieldInfo ExpandButton;       // Button _expandButton (active while the folder is collapsed)
            public FieldInfo CustomObjects;      // Dictionary<int, ISocialUserCustomListItem>
            public FieldInfo FolderName;         // Localize _folderNameLocalizeComponent

            // Rows
            public FieldInfo UserData;           // SocialUser._socialUserData
            public FieldInfo UserInteraction;    // SocialUser._onUserInteraction
            public FieldInfo UserButton;         // SocialUser._socialUserButton
            public FieldInfo ButtonItemButton;   // SocialUser_ButtonListItem.genericButton
            public FieldInfo ButtonItemInteraction;
            public MethodInfo ButtonItemType;    // ItemType()

            // ISocialUser
            public MethodInfo GetDisplayName;
            public MethodInfo GetUserId;
            // ChatController (Pantry service): unread-message state per user
            public MethodInfo HasUnreadFrom;     // GetHasUnreadMessagesFromUser(ulong)
            public MethodInfo GetRichPresence;
            public MethodInfo GetOnlineStatus;
            public MethodInfo ShowOnlineStatus;
            public MethodInfo GetFolderType;
            public MethodInfo IsPendingIncoming;
            public MethodInfo IsPendingOutgoing;
            public MethodInfo IsBlocked;

            // Info panel
            public Type InfoPanelType;
            public MethodInfo PanelHide;
            public readonly Dictionary<string, FieldInfo> PanelButtons = new Dictionary<string, FieldInfo>();

            public Type InteractionEnum;
            public Type ChallengeDataType;
            public Type SocialUserType;
            public Type ButtonItemTypeT;
            public Type StaticItemType;
        }

        private static readonly ReflectionCache<Handles> _cache = new ReflectionCache<Handles>(
            builder: listType =>
            {
                var h = new Handles
                {
                    Folders = listType.GetField("_folders", PrivateInstance),
                    FolderOrder = listType.GetField("_folderOrder", PrivateInstance),
                    InspectInstance = listType.GetField("_inspectInstance", PrivateInstance),
                };

                var folderInfoType = GameServices.ResolveType("Wizards.Mtga.Social.SocialUserFolderInfo");
                h.FolderInfoType = folderInfoType?.GetField("folderType", PublicInstance);

                var folderType = GameServices.ResolveType(SocialUserFolderTypeName);
                if (folderType != null)
                {
                    h.UserObjects = folderType.GetField("_userObjects", PrivateInstance);
                    h.CustomObjects = folderType.GetField("_customObjects", PrivateInstance);
                    h.ExpandButton = folderType.GetField("_expandButton", PrivateInstance);
                    h.FolderName = folderType.GetField("_folderNameLocalizeComponent", PrivateInstance);
                }

                h.SocialUserType = GameServices.ResolveType(SocialUserTypeName);
                if (h.SocialUserType != null)
                {
                    h.UserData = h.SocialUserType.GetField("_socialUserData", PrivateInstance);
                    h.UserInteraction = h.SocialUserType.GetField("_onUserInteraction", PrivateInstance);
                    h.UserButton = h.SocialUserType.GetField("_socialUserButton", PrivateInstance);
                }

                h.ButtonItemTypeT = GameServices.ResolveType(ButtonItemTypeName);
                if (h.ButtonItemTypeT != null)
                {
                    h.ButtonItemButton = h.ButtonItemTypeT.GetField("genericButton", PrivateInstance);
                    h.ButtonItemInteraction = h.ButtonItemTypeT.GetField("_onUserInteraction", PrivateInstance);
                    h.ButtonItemType = h.ButtonItemTypeT.GetMethod("ItemType", PublicInstance);
                }
                h.StaticItemType = GameServices.ResolveType(StaticItemTypeName);

                var userInterface = GameServices.ResolveType(ISocialUserTypeName);
                if (userInterface != null)
                {
                    h.GetDisplayName = userInterface.GetMethod("GetDisplayName");
                    h.GetUserId = userInterface.GetMethod("GetUserId");
                    h.GetRichPresence = userInterface.GetMethod("GetRichPresence");
                    h.GetOnlineStatus = userInterface.GetMethod("GetOnlineStatus");
                    h.ShowOnlineStatus = userInterface.GetMethod("ShowOnlineStatus");
                    h.GetFolderType = userInterface.GetMethod("GetFolderType");
                    h.IsPendingIncoming = userInterface.GetMethod("IsPendingIncoming");
                    h.IsPendingOutgoing = userInterface.GetMethod("IsPendingOutgoing");
                    h.IsBlocked = userInterface.GetMethod("IsBlocked");
                }

                h.HasUnreadFrom = GameServices.ResolveType(ChatControllerTypeName)
                    ?.GetMethod("GetHasUnreadMessagesFromUser", PublicInstance, null, new[] { typeof(ulong) }, null);

                h.InfoPanelType = GameServices.ResolveType(InfoPanelTypeName);
                if (h.InfoPanelType != null)
                {
                    h.PanelHide = h.InfoPanelType.GetMethod("Hide", PublicInstance);
                    foreach (var name in PanelButtonFields)
                    {
                        var f = h.InfoPanelType.GetField(name, PrivateInstance);
                        if (f != null) h.PanelButtons[name] = f;
                    }
                }

                h.InteractionEnum = GameServices.ResolveType(InteractionEnumName);
                h.ChallengeDataType = GameServices.ResolveType(ChallengeDataTypeName);
                return h;
            },
            validator: h => h.Folders != null && h.UserObjects != null && h.UserData != null
                            && h.UserInteraction != null && h.GetDisplayName != null && h.InteractionEnum != null,
            logTag: Tag,
            logSubject: "SocialUserList");

        private static Handles H => _cache.Handles;

        /// <summary>Bind the reflection handles. False when the game's types don't match.</summary>
        public static bool EnsureInitialized(MonoBehaviour socialUserList)
            => socialUserList != null && _cache.EnsureInitialized(socialUserList.GetType());

        #region Reading

        /// <summary>
        /// The list's visible folders in the game's folder order, each with its rows in display order.
        /// Collapsed folders are included: the game builds every row up front and only folds the view
        /// (Foldout switches off the mask that holds the rows, so rows are judged by activeSelf).
        /// </summary>
        public static List<SocialFolder> ReadFolders(MonoBehaviour socialUserList)
        {
            var result = new List<SocialFolder>();
            if (!EnsureInitialized(socialUserList)) return result;

            var folders = H.Folders.GetValue(socialUserList) as IDictionary;
            if (folders == null || folders.Count == 0) return result;

            foreach (var folder in OrderedFolders(socialUserList, folders))
            {
                if (folder == null || !folder.gameObject.activeInHierarchy) continue;
                var entry = new SocialFolder { Folder = folder, Title = ReadFolderTitle(folder) };
                ReadRows(folder, entry.Rows);
                result.Add(entry);
            }
            return result;
        }

        private static IEnumerable<MonoBehaviour> OrderedFolders(MonoBehaviour list, IDictionary folders)
        {
            // _folderOrder is the designer's order; fall back to sibling order if it can't be read.
            var order = H.FolderOrder?.GetValue(list) as IEnumerable;
            if (order != null && H.FolderInfoType != null)
            {
                var seen = new HashSet<MonoBehaviour>();
                foreach (var info in order)
                {
                    var type = H.FolderInfoType.GetValue(info);
                    if (type != null && folders.Contains(type) && folders[type] is MonoBehaviour mb && seen.Add(mb))
                        yield return mb;
                }
                yield break;
            }

            foreach (var mb in folders.Values.OfType<MonoBehaviour>().OrderBy(f => f.transform.GetSiblingIndex()))
                yield return mb;
        }

        private static string ReadFolderTitle(MonoBehaviour folder)
        {
            // The Localize component renders into a TMP_Text on the same object.
            var localize = H.FolderName?.GetValue(folder) as Component;
            var text = localize != null ? localize.GetComponent<TMP_Text>() : null;
            string title = text != null ? UITextExtractor.CleanText(text.text) : null;
            return string.IsNullOrEmpty(title) ? folder.gameObject.name : title;
        }

        private static void ReadRows(MonoBehaviour folder, List<SocialRow> rows)
        {
            var views = new List<MonoBehaviour>();
            if (H.UserObjects.GetValue(folder) is IDictionary users)
                views.AddRange(users.Values.OfType<MonoBehaviour>());
            if (H.CustomObjects?.GetValue(folder) is IDictionary customs)
                views.AddRange(customs.Values.OfType<MonoBehaviour>());

            // activeSelf, not activeInHierarchy: a collapsed folder deactivates the mask above its
            // rows. Rows the game hides itself (custom items whose condition is off) are SetActive(false).
            foreach (var view in views.Where(v => v != null && v.gameObject.activeSelf)
                                      .OrderBy(v => v.transform.GetSiblingIndex()))
            {
                var row = BuildRow(view);
                if (row != null) rows.Add(row);
            }
        }

        /// <summary>Unfolds a collapsed folder the way a sighted click on its header does.</summary>
        public static void ExpandFolder(MonoBehaviour folder)
        {
            if (folder == null || H?.ExpandButton == null) return;
            if (H.ExpandButton.GetValue(folder) is UnityEngine.UI.Button expand && expand.gameObject.activeInHierarchy)
                expand.onClick.Invoke();
        }

        private static SocialRow BuildRow(MonoBehaviour view)
        {
            var type = view.GetType();
            if (H.SocialUserType != null && H.SocialUserType.IsAssignableFrom(type))
            {
                var model = H.UserData.GetValue(view);
                if (model == null) return null;
                var button = H.UserButton?.GetValue(view) as Component;
                return new SocialRow
                {
                    View = view,
                    Model = model,
                    Kind = SocialRowKind.User,
                    Label = GetUserLabel(model),
                    Target = button != null ? button.gameObject : view.gameObject,
                };
            }

            string text = UITextExtractor.CleanText(string.Join(" ",
                view.GetComponentsInChildren<TMP_Text>(false).Select(t => t.text)));

            if (H.ButtonItemTypeT != null && H.ButtonItemTypeT.IsAssignableFrom(type))
            {
                // Translation from the loc key first: a row in a collapsed folder never ran its
                // Localize, so its TMP text is the prefab's English ("Create Challenge").
                text = UITextExtractor.GetTextFromLocKeys(view.gameObject) ?? text;
                var button = H.ButtonItemButton?.GetValue(view) as Component;
                return new SocialRow
                {
                    View = view,
                    Kind = SocialRowKind.Button,
                    Label = string.IsNullOrEmpty(text) ? view.gameObject.name : text,
                    Target = button != null ? button.gameObject : view.gameObject,
                };
            }

            if (string.IsNullOrEmpty(text)) return null;
            return new SocialRow { View = view, Kind = SocialRowKind.Static, Label = text, Target = null };
        }

        /// <summary>"name, status[, what they're doing]" for a player; the challenge title for a challenge.</summary>
        public static string GetUserLabel(object model)
        {
            if (model == null || H == null) return string.Empty;
            string name = UITextExtractor.CleanText(Call<string>(H.GetDisplayName, model));
            if (IsChallenge(model)) return name;

            var parts = new List<string> { name };
            if (Call<bool>(H.ShowOnlineStatus, model))
            {
                var status = H.GetOnlineStatus?.Invoke(model, null);
                string statusText = LocalizeStatus(status?.ToString());
                if (!string.IsNullOrEmpty(statusText)) parts.Add(statusText);

                // Rich presence ("Playing Standard") replaces the raw enum name when the friend shares it.
                string presence = UITextExtractor.CleanText(Call<string>(H.GetRichPresence, model));
                if (!string.IsNullOrEmpty(presence) && presence != status?.ToString())
                    parts.Add(presence);
            }
            if (Call<bool>(H.IsBlocked, model)) parts.Add(Strings.SocialBlocked);
            if (HasUnreadMessages(model)) parts.Add(Strings.SocialUnreadMessages);
            return string.Join(", ", parts.Where(p => !string.IsNullOrEmpty(p)));
        }

        /// <summary>
        /// The marker the game puts on a friend's avatar for messages not read yet
        /// (SocialUser.UpdateUnreadMessagesNotification), from the same source it uses.
        /// </summary>
        private static bool HasUnreadMessages(object model)
        {
            if (H.HasUnreadFrom == null || H.GetUserId == null) return false;
            var chat = GameServices.Get(ChatControllerTypeName);
            if (chat == null) return false;
            try
            {
                var id = H.GetUserId.Invoke(model, null);
                return id is ulong && H.HasUnreadFrom.Invoke(chat, new[] { id }) is bool unread && unread;
            }
            catch { return false; }
        }

        /// <summary>Localized presence for an <c>eSocialUserStatus</c> name, using the game's own strings.</summary>
        public static string LocalizeStatus(string statusName)
        {
            string key;
            switch (statusName)
            {
                case "Online": key = "Social/Friends/ConnectionState/Online"; break;
                case "Idle": key = "Social/Friends/ConnectionState/Idle"; break;
                case "DoNotDisturb": key = "Social/Friends/ConnectionState/DoNotDisturb"; break;
                case "Offline": key = "Social/Friends/ConnectionState/Offline"; break;
                default: return statusName;
            }
            string text = UITextExtractor.ResolveLocKey(key);
            return string.IsNullOrEmpty(text) || text == key ? statusName : text;
        }

        public static bool IsChallenge(object model)
            => model != null && H?.ChallengeDataType != null && H.ChallengeDataType.IsInstanceOfType(model);

        public static bool IsPendingIncoming(object model) => Call<bool>(H?.IsPendingIncoming, model);
        public static bool IsPendingOutgoing(object model) => Call<bool>(H?.IsPendingOutgoing, model);

        /// <summary>
        /// The game's folder type for a player (ExternalRelationshipGroupType name), e.g.
        /// "PendingFriendRequestIncoming". Pending rows and challenges have no info panel.
        /// </summary>
        public static string GetFolderTypeName(object model) => H?.GetFolderType?.Invoke(model, null)?.ToString();

        /// <summary>Whether right-clicking the row opens the info panel (mirrors SocialUserList.OnUserInteraction).</summary>
        public static bool HasInfoPanel(object model)
        {
            if (model == null || IsChallenge(model)) return false;
            switch (GetFolderTypeName(model))
            {
                case "PendingFriendRequestIncoming":
                case "PendingFriendRequestOutgoing":
                case "Challenge":
                    return false;
                default:
                    return true;
            }
        }

        #endregion

        #region Interaction

        /// <summary>
        /// Fire the row's own interaction callback, exactly as its button would:
        /// <c>LeftClick</c> (chat / open challenge / custom row), <c>RightClick</c> (info panel),
        /// <c>Accept</c>, <c>Decline</c>.
        /// </summary>
        public static bool Interact(SocialRow row, string interactionName)
        {
            if (row?.View == null || H == null) return false;

            FieldInfo callbackField = row.Kind == SocialRowKind.User ? H.UserInteraction : H.ButtonItemInteraction;
            var callback = callbackField?.GetValue(row.View) as Delegate;
            if (callback == null)
            {
                Log.Warn(Tag, $"No interaction callback on {row.View.gameObject.name}");
                return false;
            }

            try
            {
                object interaction = Enum.Parse(H.InteractionEnum, interactionName);
                callback.DynamicInvoke(row.Model, row.View, interaction);
                return true;
            }
            catch (Exception ex)
            {
                Log.Warn(Tag, $"Interaction {interactionName} on {row.Label} failed: {ex.InnerException?.Message ?? ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Open the info panel for a player (the game's right-click) and return its visible actions.
        /// The panel's own SetUser decides which buttons apply, so the list always matches what a
        /// sighted player would see.
        /// </summary>
        public static List<SocialPanelAction> OpenInfoPanel(MonoBehaviour socialUserList, SocialRow row)
        {
            var actions = new List<SocialPanelAction>();
            if (row == null || !HasInfoPanel(row.Model) || !Interact(row, "RightClick")) return actions;

            var panel = H.InspectInstance?.GetValue(socialUserList) as MonoBehaviour;
            if (panel == null) return actions;

            foreach (var name in PanelButtonFields)
            {
                if (!H.PanelButtons.TryGetValue(name, out var field)) continue;
                var button = field.GetValue(panel) as Button;
                if (button == null || !button.gameObject.activeInHierarchy) continue;

                string label = UITextExtractor.CleanText(button.GetComponentInChildren<TMP_Text>(false)?.text);
                actions.Add(new SocialPanelAction
                {
                    FieldName = name,
                    Label = string.IsNullOrEmpty(label) ? name.Trim('_') : label,
                    Button = button,
                });
            }
            return actions;
        }

        /// <summary>
        /// The row's own actions, before the info panel is consulted: Open/Accept/Decline/Revoke for
        /// challenges, Accept/Decline or Revoke for friend requests, Chat for everyone else when
        /// <paramref name="allowChat"/> (a Gathering's member list has no chat on click).
        /// </summary>
        public static List<SocialRowAction> GetRowActions(SocialRow row, bool allowChat)
        {
            var actions = new List<SocialRowAction>();
            if (row?.Kind != SocialRowKind.User) return actions;
            var model = row.Model;

            if (IsChallenge(model))
            {
                actions.Add(new SocialRowAction { Id = "LeftClick", Label = Strings.FriendActionOpenChallenge });
                if (IsPendingIncoming(model))
                {
                    actions.Add(new SocialRowAction { Id = "Accept", Label = Strings.FriendActionAccept });
                    actions.Add(new SocialRowAction { Id = "Decline", Label = Strings.FriendActionDecline });
                }
                else
                {
                    // Decline on your own challenge leaves it (SocialUserFriendsList.OnSocialUserInteract).
                    actions.Add(new SocialRowAction { Id = "Decline", Label = Strings.FriendActionRevoke });
                }
                return actions;
            }

            switch (GetFolderTypeName(model))
            {
                case "PendingFriendRequestIncoming":
                    actions.Add(new SocialRowAction { Id = "Accept", Label = Strings.FriendActionAccept });
                    actions.Add(new SocialRowAction { Id = "Decline", Label = Strings.FriendActionDecline });
                    break;
                case "PendingFriendRequestOutgoing":
                    actions.Add(new SocialRowAction { Id = "Decline", Label = Strings.FriendActionRevoke });
                    break;
                default:
                    if (allowChat)
                        actions.Add(new SocialRowAction { Id = "LeftClick", Label = Strings.FriendActionChat });
                    break;
            }
            return actions;
        }

        /// <summary>The info panel's visible buttons for this player, as row actions (opens the panel).</summary>
        public static List<SocialRowAction> LoadPanelActions(MonoBehaviour socialUserList, SocialRow row)
            => OpenInfoPanel(socialUserList, row)
                .Select(a => new SocialRowAction { Id = SocialRowAction.PanelPrefix + a.FieldName, Label = a.Label })
                .ToList();

        /// <summary>Run a row action by id. False when it could not be run.</summary>
        public static bool RunRowAction(MonoBehaviour socialUserList, SocialRow row, string actionId)
        {
            if (string.IsNullOrEmpty(actionId)) return false;
            if (!actionId.StartsWith(SocialRowAction.PanelPrefix, StringComparison.Ordinal))
                return Interact(row, actionId);

            // Re-open the panel for this player: it may show someone else or be closed by now.
            string field = actionId.Substring(SocialRowAction.PanelPrefix.Length);
            var button = OpenInfoPanel(socialUserList, row).FirstOrDefault(a => a.FieldName == field)?.Button;
            if (button == null) return false;
            button.onClick.Invoke();
            return true;
        }

        /// <summary>Hide the info panel if it is open (it only closes itself on a mouse click).</summary>
        public static void HideInfoPanel(MonoBehaviour socialUserList)
        {
            if (socialUserList == null || H?.InspectInstance == null) return;
            var panel = H.InspectInstance.GetValue(socialUserList) as MonoBehaviour;
            if (panel != null && panel.gameObject.activeSelf)
                H.PanelHide?.Invoke(panel, null);
        }

        #endregion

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
