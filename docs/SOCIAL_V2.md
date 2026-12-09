# Social V2: New Social Blade, Discord Friends, Gatherings

Accessible navigation for the second social system that shipped with the November 2026 MTG Arena
client: a new friends blade with Discord friends and status, direct chat, and Gatherings
(player-run groups with their own chat, members and invite codes).

**Status: blade and Discord live since the December 2026 client (2026.66); Gatherings still off.**
The support was written blind on 2026-11-14 from decompiled code and offline prefab dumps, while the
whole system was switched off on the server. With 2026.66 the server switched on SocialBladeV2Status
and Discord, and the client moved the V2 types from `MTGA.Social` to `Wizards.Mtga.Social` (the old
chat types such as ChatManager stayed in `MTGA.Social`). The blade has not been walked through in a
live session yet, and Gatherings (SocialGatheringStatus) are still off. See "Verifying when it goes
live" at the end.

The old friends panel (SocialUI, FriendsWidget) is documented in SOCIAL_SYSTEM.md and keeps working
unchanged while the new system is off.

---

## When the new system is active

The game runs exactly one of the two social UIs. `PAPA.LoadWrapperRoutine` reads three server-side
switches:

- **SocialBladeV2Status** - on: the game loads the "Social" wrapper scene and the new blade; off:
  it creates the old SocialUI. Read by PAPA, SocialUI, UnifiedChallengeDisplay, ChallengePlayerDisplay,
  ChatController, MatchSceneManager.
- **SocialGatheringStatus** - shows the Gatherings tab inside the new blade
  (`SocialBladeTabPopulator.OnBeforeFirstSelection`).
- **Discord** - not a toggle: `DiscordManager` needs a DiscordAppId from the front door. Player.log
  says `[ExternalChatManager][Discord]: received invalid DiscordAppId from FD, exiting early` while it
  is off.

How to tell which one ran in a session:

- MelonLoader log: `SocialV2 blade is active (SocialBladeV2Status on)` from `SocialV2Access` the first
  time the corner icon is found. Without that line the old UI was used.
- Prefabs: `py tools/dump-prefab.py --find Gathering` lists the bundles carrying Gathering scripts.
  On 2026-11-14 only SocialBladePrefab did (the list rows); the Gathering home page, create wizard,
  join panel and members list prefabs had not been downloaded yet.

---

## Keys

### Social blade (F4 toggles it from any menu)

- **Main level:** the tabs (Friends, Gatherings), then "Your status: name, Online", then the game's
  own buttons ("Send Friend Request", "Find friends on Discord" with the Discord reward appended,
  "Create Challenge"), then the folders that have players (empty folders are left out; text-only
  rows such as "Magic is better with friends" are dropped). Button labels come from their loc keys:
  rows in a collapsed folder never ran Localize and still hold the prefab's English. The game files those buttons under a folder (Send Friend
  Request and Find friends on Discord under "Sent Friend Requests - 0"), where a zero count hid
  them; the mod lists them on the main level and the folders hold players only. Opening the blade
  lands on the first folder.
- Up/Down move. Enter on a tab switches to it and lands on its first entry.
- **Friends tab:** one entry per folder with the game's own title and count ("Online - 3", "Online
  Elsewhere - 1" for Discord friends not in Arena, "Offline", "Incoming Friend Requests",
  "Outgoing Friend Requests", "Challenges", "Blocked"). Enter opens the folder.
- **Inside a folder:** Up/Down for the entries. A player reads "name, status, what they are doing"
  (Discord rich presence such as "Playing Standard" when shared), plus "blocked".
  Left/Right cycle the player's actions:
  - friends: Chat, then the info panel's buttons
  - incoming friend request: Accept, Decline
  - outgoing friend request: Revoke
  - incoming challenge: Open, Accept, Decline; your own challenge: Open, Revoke
  - info panel buttons, as the game shows them for that player: Challenge, Add Game Friend,
    Add Discord Friend, Invite to Gathering, Promote/Demote/Kick (Gathering admins), Unfriend,
    Block/Unblock, Report
  Enter runs the selected action. Enter on the player itself runs the first action (Chat, Open);
  on a request it says to use Left/Right, so nothing is accepted or declined by accident.
- **Your status:** Enter opens Online / Idle / Do Not Disturb / Invisible; Enter sets one.
- **Gatherings tab:** Create a Gathering, Incoming Gathering Invites, Enter Gathering Code, then
  every Gathering you belong to by name. Enter on a Gathering opens its page.
- Backspace goes up one level; on the main level it closes the blade.
- Lists refresh by themselves while the blade is open (friends coming online, requests arriving).

### Notification toasts (SocialToastNavigator, priority 83)

- While the blade is closed, the game shows a toast per incoming message, friend request or challenge
  (`SocialUserNotification`, spawned by `SocialUserNotificationViewController`, removed by its own
  animation after a few seconds).
- Friend request and challenge toasts open as a popup: "Popup: sender, message", then Accept and
  Close. The toast's animators are paused while the popup is open. Accept calls the toast's
  `OnAcceptButtonClicked` (friend request: `AddGameFriendById` / `AddPlatformFriendById` by sender id;
  challenge: `AcceptChallengeInvite` + open the challenge blade). Close and Backspace call
  `OnBubbleButtonClicked`, which only removes the toast (the game's click handler is empty).
- Chat message toasts are only spoken (SocialNotificationWatcher). Never in a duel.
- The Discord logo (`SocialUserUtils.DISCORD_ICON`, after names in "Online Elsewhere"; end of the
  "Find friends on" button) is spoken as "Discord" by `UITextExtractor`.
  Focus stays on the same entry; something is only said if that entry disappeared.

### Send Friend Request

The panel runs through the mod's popup mode like the old one: Up/Down for the title, description,
your name and the result message, Enter on the name field to type "name#12345", Enter again to send
(the game submits on Enter; its visual Send control is not a real button). Backspace closes it.

### Direct chat (Arena and Discord friends)

- Opens from a friend's Chat action. Lands on the newest message.
- Up/Down: messages oldest first ("name: text", "You: text"), the message field, Send.
- Enter on the field starts typing; Enter again sends ("Message sent"). Shift+Enter stays a new line.
- Messages from the other person are spoken as they arrive.
- Backspace closes the chat and returns to the blade, on the friend you came from.

### Gathering page

- **Overview:** "Name, x/y Online", the tabs (About, Chat, and role-gated tabs such as admin tabs),
  Members with a count, Invite to Gathering, Close Gathering.
- Enter on a tab opens it: About reads Title, Description, Access, Language and Focus as lines;
  Chat works like the direct chat (the Gathering's lobby); other tabs are read generically.
- Enter on Members lists them under their status folders; Left/Right on a member cycles the info
  panel actions, which for admins include Promote to Admin, Demote to Member and Kick.
- Invite to Gathering opens the invite popup (shared with the challenge invite): the invite code
  (hidden until "Click to unhide"), Copy Code, Copy QR, Share Link, friend checkboxes, "Recent
  invitees", Send.
- Backspace goes back to the overview; on the overview it closes the Gathering page.

### Create a Gathering (wizard)

- Reads "Step 1/4" (the game's own text), then the step's fields and controls in screen order,
  then Previous and Next. The steps are About (title, description), Focus, Language, Icon
  (icons read as "Icon 1" to "Icon 30": the art is still placeholder art in this client).
- When Next loads another step its progress and first field are announced. Next on the last step
  creates the Gathering. Backspace cancels.

### Enter Gathering Code

- Lands on the code field. Enter to type, Enter again joins (the game's own submit). Backspace
  cancels. An error message is read if the code is rejected.

### Notifications

While no conversation is shown, incoming messages (Arena, Discord, Gathering lobbies) and challenge
invites are announced as "name: text", the corner toast a sighted player sees. The game itself
already drops them while your status is Do Not Disturb.

---

## Architecture

All files live in `src/Core/Services/SocialV2/` (namespace `AccessibleArena.Core.Services`).

- **SocialV2Access** - is the new system running (finds `GatheringCornerIconControl`, once a
  second while not found), open/close/toggle the blade via `SocialV2_SocialBladeController`
  (Pantry), the player's Gatherings from `GatheringManager.Gatherings`, open a Gathering by raising
  `Message_SocialBladeGatheringSelection` on the MessageBus.
- **SocialUserListReader** - reads a `SocialUserList` (friends blade and Gathering members):
  folders in `_folderOrder`, rows from each folder's `_userObjects`/`_customObjects` dictionaries,
  player labels from `ISocialUser`, row actions, interactions through the row's own
  `_onUserInteraction` callback (LeftClick, RightClick, Accept, Decline), and the info panel's
  visible buttons after a RightClick.
- **SocialChatReader** - reads a `SocialUserChatWindow` (direct chat and a Gathering's Chat tab):
  `_modelsById` ordered by bubble sibling index, the input field and send button of
  `SocialUserChatInput`. `SocialChatWatch` tracks seen message ids for "new message" speech.
- **SocialListNavigatorBase** - shared base: entry records aligned with `_elements`, player rows
  with Left/Right actions (info panel actions are loaded on the first arrow press so browsing does
  not open the panel for every row), silent refresh keeping focus by entry key, chat entries and
  the Enter-to-send check.
- **SocialBladeNavigator** (priority 61) - the blade: Main, Folder and Status levels.
- **GatheringNavigator** (priority 63) - home page, create wizard, join panel.
- **SocialChatV2Navigator** (priority 64) - direct conversation window (a non-lobby chat window).
- **SocialNotificationWatcher** - gained a SocialV2 path subscribing to
  `SocialNotificationController.NotifyMessage`.
- **F4** - `GeneralMenuNavigator.ToggleFriendsPanel` and `BaseNavigator.OpenChat` call
  `SocialV2Access.ToggleBlade()` first and fall back to the old SocialUI.
- **Popups** - `BaseNavigator.Popup` handles `SocialV2FriendInvitePanel` like the old
  FriendInvitePanel (no button discovery, close via `CloseInvitePanel()`), and names the invite
  popup's dropdown "Recent invitees" for a `GatheringInvitePopup`.

### Design decisions

- **Model, not hierarchy.** The blade frame and every list row exist in prefabs we could dump, but
  the Gathering pages did not. Everything is located through component types and their fields
  (`GetComponentInChildren(type)`, serialized fields) and never through object names, so the code
  does not depend on a layout nobody has seen.
- **Interactions through the game's callbacks.** Row buttons are `AdvancedButton`s whose click,
  right click and accept/decline all funnel into one `_onUserInteraction` delegate. Invoking it
  directly works whatever the row looks like and avoids simulated right clicks.
- **The info panel decides the actions.** `SocialUserInfoPanel.SetUser` shows and hides its buttons
  from the player's state and your permissions. The mod opens the panel and reads its visible
  buttons and their localized text, instead of copying those rules.
- **Recycled lists read from the model.** The Gatherings list is a `RecyclableScrollRect`, so its
  rows only exist while visible. The mod lists `GatheringManager.Gatherings` (sorted by name like
  the game) and opens one by raising the same message the row's button raises.
- **The game's words.** Folder titles, tab names, button labels, About labels, member count and the
  wizard's step text come from the game, so they follow the game language. Mod strings cover only
  what the game has no text for (hints, "Your status", "blocked", "Close Gathering", icon numbers).

---

## Game Types

Full index in `llm-docs/type-index.md` ("Social V2 Blade, Gatherings, Discord"); sources in
`llm-docs/decompiled/`.

- `Wizards.Arena.Gathering.GatheringCornerIconControl` - nav bar social icon, owns the blade:
  `Show()` instantiates `SocialBladeTabPopulator` from SocialBladePrefab, `Hide()` destroys it and
  clears the Gathering content container.
- `SocialV2_SocialBladeController` (Pantry) - `SocialBladeOpened`, `SocialBladeOpen()`,
  `SocialBladeClose()`.
- `Wizards.Arena.Gathering.SocialBladeTabPopulator : TabController` - the blade; tabs via
  `Tabs`/`TabEntry.Header` (`SocialBladeTabHeader`, `_selected`, `_notificationPip`).
- `Wizards.Mtga.Social.SocialUserFriendsList` - friends tab; `_socialUserList`, all actions in
  `OnSocialUserInteract`/`OnSocialUserInspect` (ChatController / PVPChallengeController calls).
- `Wizards.Mtga.Social.SocialUserList` - `_folders`, `_folderOrder`, `_inspectInstance`; `HydratePopup`
  on RightClick; pending requests and challenges have no info panel.
- `Wizards.Mtga.Social.SocialUserFolder` - `_userObjects`, `_customObjects`,
  `_folderNameLocalizeComponent`; every row is built up front, the fold is visual only.
- `Wizards.Mtga.Social.SocialUser` - `_socialUserData` (ISocialUser), `_onUserInteraction`,
  `_socialUserButton`.
- `Wizards.Mtga.Social.SocialUser_ButtonListItem` / `SocialUser_StaticListItem` - custom rows
  (`eSocialUserItemType`: CreateChallenge, AddFriendByName, MergeAccount, AccountReward, NoFriends).
- `Wizards.Mtga.Social.SocialUserInfoPanel` - the action buttons listed above; closes itself on any real
  mouse click outside it.
- `Wizards.Mtga.Social.ISocialUser` / `UnifiedSocialUser` - `GetDisplayName()` appends a Discord
  sprite for friends online elsewhere; `GetRichPresence()` falls back to the English enum name.
- `Wizards.Mtga.Social.LocalPlayerStatusDisplay` - `_localUserName_text`, `_localUserStatus`,
  `StatusHitbox`, `OnlineButton`/`IdleButton`/`DoNotDisturbButton`/`InvisibleButton`.
- `Wizards.Mtga.Social.SocialUserChatWindow` - `_modelsById`, `_messageIdToInstances`, `_chatInput`,
  `_closeButton`, `_chatTitle`, `_isLobby`. `SocialUserChatInput.SendClicked` does not check for an
  empty field.
- `Wizards.Arena.Gathering.GatheringsContentController` - swaps the content area on
  `Message_SocialBladeGatheringSelection` (home page), `Message_GatheringActionSelection`
  (create wizard; join panel goes to the popup parent) and `Message_ClearCurrentGatheringContent`.
- `GatheringHomePageTabPopulator : TabController` - `_closeButton`, `_gatheringMembersList`,
  `_gatheringName`, `_memberCount`, role-gated tabs.
- `GatheringAboutTab`, `GatheringChatTab` (`_chatWindow`), `SocialGatheringMembersList`
  (`_socialUserList`, `_invitePopupButton`).
- `GatheringCreateController` - `_activeStepObject`; steps derive `GatheringCreateStep`
  (`_nextButton`, `_previousButton`, `_progressText`).
- `GatheringInviteCodePanel` - `_inputField` (submits on Enter), `_errorText`, `Close()`.
- `GatheringInvitePopup : InviteWindowPopupBase` - same base as the challenge invite popup.
- `Core.Meta.MainNavigation.SocialV2.SocialNotificationController` - `NotifyMessage` is a public
  `Action<ISocialMessage>` field, not an event.
- `_3rdParty.Discord.DiscordManager` (Discord.dll), `_3rdParty.ExternalChat.IExternalChatManager`
  (SharedClientCore).

---

## Known gaps

- **Not run in game.** Expect fixes once the server switches it on.
- **Gathering page layout unknown.** The create wizard steps and unknown tabs are read generically
  (texts and controls in hierarchy order). Labels of the focus and language toggles and the
  position of texts may need tuning.
- **Duels.** In a duel the friends key still opens the old duel chat path; with the new blade the
  duel's social behaviour is untested and not wired.
- **Discord linking.** "Find friends on Discord" calls the game's merge, which hands over to the
  Discord app or a browser for the OAuth consent. That part happens outside Arena; the result
  dialogs ("Discord Account Connected", "Failed to Connect") are ordinary SystemMessageViews.
- **Icon picker.** Icons are numbered; the art has no names yet.

---

## Verifying when it goes live

1. Start the game, open the friends key (F4) on the home page. The MelonLoader log should show
   `SocialV2 blade is active (SocialBladeV2Status on)`, then `SocialBlade preempting ...` or
   `SocialBlade activated`, and `SocialBladeTabPopulator reflection initialized`.
2. `Could not resolve required handles for <type>: <names>` or `Failed to initialize <type>
   reflection` from the `SocialV2` tag means a field name changed: run
   `tools\check-game-update.ps1` and compare against `llm-docs/decompiled/`.
3. Walk the Friends tab: folder titles, a friend's actions with Left/Right, Chat, Backspace.
4. Run `py tools/dump-prefab.py --find Gathering`. Once the Gathering page prefabs appear, dump
   them and replace the generic reading in GatheringNavigator with named fields where it helps.
