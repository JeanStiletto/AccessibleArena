# Changelog

All notable changes to Accessible Arena.

## v1.7.3

<h3>Overview</h3>

- Tab now also offers "Resolve All" when you have a card you could use.
- When your time runs out and the game acts for you, the mod now says so.

<h3>Details</h3>

**Duel - Resolve All:**

- With several abilities on the stack, Tab offered "Resolve" and "Resolve All" only if no card was highlighted. A single usable permanent was enough to hide both buttons, so a long chain of triggers had to be resolved one by one. "Resolve All" now comes after the cards in the Tab order; Space still resolves a single one.

**Duel - time runs out:**

- When your turn time is up and no timeouts are left, the server answers in your place: it passes your main phase and can also submit your attackers, so the rest of the turn is over within a moment. The mod only read the phases that followed, so the skip seemed to come from nowhere. It now says once that the time is up and the game acted for you. Every such server action is also written to the log with the remaining turn time.

## v1.7.2

<h3>Overview</h3>

- The daily deal shown in the store's Featured tab now says which tab it switches to.
- When the game switches to another store tab by itself, the mod now follows and reads the new tab.
- After a purchase, the store list is now up to date without reopening the tab.
- Cards with Station now read every level with its counter number, power/toughness and effects, and on the battlefield whether it is not active yet.
- "Free" is now only read for cards you can currently cast for no mana although they normally cost some.
- Creatures in drafts and opened boosters now read their power/toughness.
- Variable power/toughness is now read as printed, for example "*/*".
- Planeswalker abilities that cost X loyalty now read their cost.
- Selecting one of several attachments on a creature no longer says "selected" before you made the choice, and the attachment window starts on the card you pressed Enter on.
- Optional selections such as "Discard a creature card?" now say that Backspace declines.
- A hand card the game does not accept for a selection is no longer announced as "selected"; the mod says that it could not be selected.
- Playing a card is no longer announced as failed when the server takes a moment to answer.
- When Tab reads out a button such as "Resolve", Enter now presses it, the same as Space.
- Enter no longer plays a card you have not heard after the focused card has left your hand; it reads that card out first.
- Backspace now cancels the mode selection of modal spells such as Mystic Confluence.
- Confirming a discard or another selection with Space no longer triggers the warning about unspent mana.
- When you choose cards from several zones, the mod now starts on the zone the game has open instead of always naming the first one.
- The card count of the zone is now read in your language.
- In that window only Up/Down switch the zone; Left/Right go straight to the zone's cards.
- In the same window, Shift+Tab now continues from the card you moved to with Left/Right, not from the button you were on before.
- When you look at another zone while a card asks you to choose, Tab now returns to the option you were on instead of skipping to the next one.
- When the game cannot pay a spell automatically, the mod now says "Not enough mana".
- When choosing X, "maximum" and "minimum" are now announced only at the real limits.
- Choosing 0 for X now says that the game asks for a second confirmation.
- Several mana symbols in a row are now read separately in prompts and on buttons.
- Rarities, ranks, play modes, buttons, counts, store entries and many other words that were always read in English are now read in your language, with the game's own wording wherever it has one.
- The card style picker, the deck details and the deck builder help are now translated in every language.
- "Reset" and "OK" in the advanced filters and "Change payment method" in the store now work the same in every language.
- The achievements screen has a new "Ready to Claim" tab that lists every claimable achievement; Enter claims it.
- Opening an achievement group right after switching to another set no longer freezes the achievements screen.

<h3>Details</h3>

**Store - tab switches made by the game:**

- The Featured tab shows one of the day's deals, for example "550 Gold, 90 % off", whose only button opens the Daily Deals tab. The entry now ends with "switches to ... tab", using the game's own tab name. The Prize Wall entry works the same way.
- After Enter on it the game changed the tab, but the mod kept reading the Featured list. The old entries pointed at tiles that were gone or already held another offer, so Details did nothing. The same happened when the game sent a player without enough gems to the Gems tab. The mod now loads the new tab like one chosen in the tab list, and lands on the same offer when it is listed there.

**Store - list after a purchase:**

- The game rebuilds the current tab after a purchase or another inventory change, and removes offers that are sold out. The mod kept its old list until the tab was opened again. It now reloads the list whenever the game rebuilds it and stays on the same offer. It only speaks when the current entry has changed, for example because it was sold out.

**Cards - Station levels:**

- Spacecraft and Planets show one stripe per Station level: the number of charge counters, the power/toughness if the card becomes a creature there, and the abilities gained. The mod read only the bare abilities, as if they always applied, and on the battlefield it left out those not reached yet. The size of a ship was not readable anywhere before it became a creature. The card text now reads, for example, "Station. From 2 counters: ... From 8 counters, 6/7: Flying, Vigilance, Haste, ...".
- On the battlefield, levels the game shows dimmed are read with "not active".

**Cards - "Free" mana cost:**

- Lands in drafts and opened boosters still read "Free", because the check that skips lands looked for a card type field that printed card data does not have. Tokens, transformed backs and abilities on the stack read it too, since they have no mana cost either. Cards without a mana cost now read none.
- Cards with a printed cost of 0, for example Ornithopter, read "0" like the card shows. "Free" stays for cards the game currently lets you cast for no mana, for example through a cost reduction or a flashback without mana.

**Cards - power/toughness:**

- In drafts and opened boosters creatures had no power/toughness entry. The mod looked for the card types under a name that printed card data does not use, so it never recognised a creature there.
- Variable values such as "*/*" or "1+*" were read as 0 where the game has no current value for the card. They are now read as printed. During a duel the actual values are read as before.
- The same fix makes planeswalker abilities with a loyalty cost of X read "Minus X". Their cost was left out before.
- Linked tokens and other card faces in the I menu use the same card data, so they can now show power/toughness too.

**Duel - targeting attachments:**

- When a card has more than one attachment, the game does not target the one you click. It opens a window with all of them, and the choice is made there. The mod announced the clicked card as "selected" although nothing was chosen, and put the focus on the first attachment. A second Enter then targeted the wrong card, for example another equipment on the same creature.
- The false "selected" is gone, the window starts on the card you pressed Enter on, and a pick in the window is announced with the card's name.

**Duel - optional selections and refused cards:**

- Some effects first ask for an optional pick, for example "Discard a creature card?" before the normal two-card discard. The prompt read like an ordinary discard and did not mention the game's Decline button. It now ends with "Backspace: Decline", using the game's own button text.
- When Enter on a hand card left the count unchanged, the mod said "selected" even if the game had ignored the card, for example a planeswalker when a creature card was asked for. The mod now asks the active prompt whether it accepts the card. It only says "could not select" when the prompt refused the card, the count did not change and the card is not marked as selected. The click itself is sent as before.

**Duel - "could not play":**

- After a play the mod waited half a second for the card to leave its zone and otherwise announced that it could not be played. The game moves a card at once only for normal land plays and normal casts. Other plays, such as the land side of a double-faced card, stay in place until the server answers, so a slow answer was announced as a failure.
- The mod now reads what the game did with the click: sent to the server, opened a choice, or refused. No waiting time is involved, and a refused card is announced right away.

**Duel - Enter and the hand focus:**

- With nothing to select, Tab reads out the main button, but Enter still acted on the last hand position. After casting a card, that position belonged to the next card in hand, so Enter could cast a spell that was never read out. Enter now presses the button Tab read out, including the warning before passing with mana available. If the button has changed in the meantime, the new text is read instead. The button keeps the focus until you move to a card, so a second Enter does not reach your hand.
- The focus in hand and the other card zones is now tied to the card, as it already was on the battlefield. If the card moves, the focus follows. If it has left the zone, the first Enter reads the card at that position, the next one plays it. The arrow keys work as before.

**Duel - modal spells:**

- In the mode selection Backspace said "Cancel" but clicked the button of the normal duel screen behind the window, which did nothing. The only way out was to pick all modes. It now uses the window's own cancel button, and Space its own Done button.

**Duel - warning about unspent mana:**

- The selection closes while Space is still held down, and the mod then took the same key press for a pass. A key press that submits a selection now counts only for that selection. The warning before a real pass is unchanged.

**Duel - choosing from several zones:**

- Some effects let you choose cards from more than one zone, for example from both graveyards, with one button per zone. The game often opens the window on the opponent's graveyard, but the mod always named the first zone, usually your own. The cards read after that belonged to the other zone, and your own graveyard could only be reached by switching away and back. The mod now reads from the game which zone is open.
- The number of cards was always read in English ("2 cards"). It now uses your language and comes before the position: "Zone: Your graveyard, 2 cards, 1 of 2".
- Left/Right on the zone line switched the zone like Up/Down, while on a card they moved between cards. They now always mean cards: from the zone line, Right goes to the first card of the zone and Left to the last.
- After moving from a button back to a card with Left/Right, the mod still remembered the button, so Shift+Tab continued from there. It now continues from the card.

**Duel - returning to a choice:**

- While a card offers a choice, for example the two modes of Abrade, you can look at the battlefield or another zone and come back with Tab. That Tab also moved one option further, so the option you had left was skipped. The first Tab now only returns and reads that option. After that, Tab and Left/Right move through the options as before.

**Duel - X spells and missing mana:**

- The game lets you choose any X, even one you cannot pay, and shows no maximum. The problem only appears after the target: the button for automatic payment is missing and only Cancel is left. The mod said nothing there. It now says "Not enough mana"; Backspace cancels the spell. This also covers other mana costs the game cannot pay automatically. Paying by hand can still work in rare cases.
- In the X window the mod waited for the game's arrows to be disabled, but they stay enabled at the limits. So "Maximum reached" was missing at the maximum, and Page Up could say it at 0 when the range was small. The limits now come from the game's own values.
- Enter on a number the game does not allow said "Confirmed". It now says that the value cannot be submitted. For 0 the game can ask again; the mod now says so instead of "Confirmed".
- The Page Up/Page Down hint was always English.
- Mana symbols next to each other ran together, for example "Pay 3Blue". They are now separated: "Pay 3, Blue".

**Announcements in your language:**

- About 50 places had English text written into the code, so it was read in English in every language: the rarity of a card, the opponent's rank, "Ranked", "Open Play" and "Brawl" in the play menu, the word "button" on many screens, "4 items", "Pack Contents", "Checked", "player" for a player you can target, and more.
- Where the game has a text for it, the mod now reads exactly that text, so you hear what is written on screen. The second play mode is therefore called "Play" like on its tab, no longer "Open Play". Everything else uses the mod's translations, with new ones for words the game does not have.
- The card style picker, the deck details, the cosmetics tiles and parts of the deck builder help existed in the language files but were still in English. They are translated now, using the game's official terms.
- The filter bar of the collection read internal names for controls that only show an icon: "advanced filters icon" is now "Advanced Filters", "Toggle Magnify" is "Large cards", and the multicolor filter is translated.
- Opening the advanced filters no longer starts with "Popup" and a count of over 100 entries before the filters themselves are read.
- Some code recognised a button by its English text. In other languages, the advanced filters did not announce a reset and did not refresh, "Change payment method" took a different path than in English, without the explanation Steam players should hear, and Enter on the bonus pack progress was handled like a button. This no longer depends on the language.

**Achievements - "Ready to Claim" tab:**

- Claiming finished achievements meant going through every set and group. The first tab now lists all claimable achievements from all sets, read the same way as in a group. Enter claims the focused one, Backspace returns to the tabs. The tab is only there while something can be claimed. The game contains such a section too, but has it switched off; the title and the list come from the game.

**Achievements - freeze when opening a group:**

- The game builds the groups of a newly chosen set at once, but removes the previous set's groups only at the end of the frame. The mod read the list in between, so it also listed groups of the previous set. Opening one of those failed and left the screen without any reaction to keys. The mod now reads the list after the old groups are gone.

## v1.7.1

<h3>Overview</h3>

- When the speech library is missing from the game folder, the mod now downloads it again and restarts the game, so speech comes back without running the installer.
- With more than one MTGA installation (for example WotC and Steam), the installer asks which ones to install into and remembers the choice for next time.
- The installer checks that the mod and the speech library really arrived in the game folder and reports an error instead of "Installation complete" when they did not.
- The installer downloads from GitHub's normal release links first and retries failed downloads, so GitHub's API limit no longer stops it.
- Uninstalling removes the mod from every folder it was installed into.
- The installer now updates itself: when a newer installer is published, it offers the update before anything else, downloads it and restarts.

<h3>Details</h3>

**Speech - self-repair:**

- A player on a Steam install updated to v1.7 and found the game "not launching". It did launch, but `prism.dll` was gone from the game folder, so the mod ran silent and nothing could tell them. F5 did not help either: it only checks prism.dll as part of a real update, and v1.7 was already current. The installer was the only way back.
- Now, when speech fails at start-up and prism.dll is not in the game folder, the mod fetches the prism.dll of the installed version's own release (the latest release if that one has none) and copies it into place. A Steam library is normally writable; a WotC install under Program Files that refuses the copy gets one elevated retry, which shows a UAC prompt that the screen reader reads. This runs even with "Check for updates" off, since it is a repair, not an update. It does not run under Wine/Proton or when prism.dll is present and speech failed for another reason.
- After the copy the game closes and starts again by itself about 8 seconds later, the same way an F5 update does. Speech cannot be brought up in the same session: the game's runtime remembers the first failed load of prism.dll, and a second attempt with the file present still failed (tested in game). On the second start speech comes up normally.

**Installer - several MTGA installations:**

- The installer took the first folder that contained MTGA.exe, and the WotC default folder came first. A player who had moved to Steam but still had the old WotC folder got every install and update put into the WotC folder, with no error, while the game they played from Steam never received prism.dll. This is the likely cause of the silent-mod report above.
- It now finds every installation: folders it installed into before, both WotC default folders, Steam (MTGA's own Steam entry in both registry views, plus every Steam library listed in libraryfolders.vdf, so other drives count) and Epic's install manifests. Only folders that contain MTGA.exe count.
- With one installation found it is used as before. With two or more a new page asks where to install, one checkbox per installation. Each checkbox reads the store, the folder and its state: which mod version is installed there, whether the speech library is missing, and whether it was chosen last time. Space ticks, Enter continues, Escape cancels. Several can be ticked; the installer then runs once per folder, and the launch and readme options appear only after the last one.
- The choice is remembered (registry value `InstallLocations`) after a run that installed into at least one folder, and the same boxes are ticked next time. Without a remembered choice, every installation that already has the mod is ticked. The old single "last installed" entry is now only a detection hint, never a choice. A remembered folder that no longer exists is ignored.
- The update check reads the mod version of each chosen folder, and the lowest one decides whether an update is offered.
- A command-line folder still wins over detection and the choice page.

**Installer - install check and downloads:**

- After copying, the installer reads the mod DLL and prism.dll back from the game folder and compares their sizes. If one is missing or wrong (an antivirus removing it is the usual reason), the installer reports an error naming the folder instead of "Installation complete".
- The latest version is read from GitHub's "latest release" redirect and the mod DLL comes from the direct download link, each with three attempts. The GitHub API, which allows only 60 unauthenticated requests an hour per address, is now only the fallback. This is the same fix the KOTOR installer needed.
- Uninstalling removes the mod from the folder in the uninstall command and from every remembered folder, not only from one.

**Installer - self-update:**

- The mod DLL was always fetched fresh, but everything else came out of the installer file itself: the speech library, the folder detection, the install steps. Players keep that file and run it again months later, so fixes like the folder choice above would never reach them.
- On start the installer now reads a small `installer-version.txt` from the latest release (version, SHA-256 and size of the installer, written by `installer/release.ps1`). When a newer installer is published, a screen offers the update before any other screen. Updating is the default button; continuing with the current version stays possible. The download's progress is spoken in ten-percent steps.
- The download is only run when its SHA-256 matches the published one and its own version is newer. The running installer file is then replaced in place (renamed aside, the new file moved into its name), so the file the player starts next time is the new one, and the installer restarts. A message box says it updated itself. If the file cannot be replaced, the new version still runs and says that the started file is still the old one.
- Nothing about it can stop an install: offline, GitHub down, a wrong checksum or "no" all continue with the current installer. Uninstalling and quiet runs never check.
- The installer is now stamped with the release version and needs .NET Framework 4.8 (part of Windows 10 and 11), for the spoken status messages. The code sits in `installer/AccessibleArenaInstaller/InstallerKit`, written to be shared with other installers later.
- This works from the v1.7.1 installer on. Anyone with an older installer downloads the new one once.

## v1.7

<h3>Overview</h3>

- The mod starts again after the December 2026 game update; without this fix it loaded without speech or keyboard support.
- Real-money purchases and payment method changes now open in your normal web browser, so every payment method works with a screen reader, PayPal included.
- The in-game message shown during a browser purchase is read out, and Enter on "Return to Arena" closes it.
- The store lists every item on a tab again after the game started loading items only as they scroll into view.
- Switching store tabs no longer briefly drops you into the general menu navigation.
- Deck and bundle offers in the store read their name, tags and price instead of the rules text of every card inside them.
- The purchase confirmation names the item you are buying, in your language, instead of a leftover placeholder such as "Welcome Bundle".
- The new social panel is supported: Arena and Discord friends, your online status, friend requests, challenges and direct chat, opened with F4.
- Friend request and challenge notifications open as a normal popup with Accept and Close.
- Discord friends and the "Find friends on Discord" button now say "Discord" where the game shows the Discord logo.
- The social panel lists "Send Friend Request", "Find friends on Discord" and "Create Challenge" right after your status instead of hiding them inside folders.
- "Create Challenge" is read in your language until the game ships its own translation.
- Friends who sent you messages you have not read yet are announced with "unread messages".
- F4 during a match opens the new social panel and its chat, and closing it returns you to the exact spot in the duel.
- Gatherings, the new player groups with their own chat, members and invite codes, are supported for when Wizards switches them on.

<h3>Details</h3>

**Game update 2026.66 - startup:**

- The update removed the game's embedded Chromium browser (ZFBrowser.dll). The mod linked against it for its own payment-page navigation, so service setup threw a TypeLoadException at start and the mod ran without navigators. The embedded-browser layer (WebBrowserAccessibility, its JavaScript helpers and the CAPTCHA/3-D Secure detection) is removed, together with its strings in all languages.

**Store - Payments:**

- Arena now opens Xsolla checkout and the "Change payment method" page in the Windows default browser. Screen readers handle a real browser natively, so the mod no longer needs its own page reader, and the PayPal login CAPTCHA that blocked blind players inside the embedded browser is no longer in the way. Tested with a real purchase: a PayPal account was registered through "Change payment method" and gems were bought with it, with no sighted help.
- While the browser is open, the game shows an overlay: "An external browser has been opened for your purchase. Once finished, click below to return to the game." with a "Return to Arena" button. The mod reads it like any other store popup. After the purchase the usual reward screen lists what you bought.

**Store - Item list:**

- The store carousel now builds item widgets only near the visible area and drops them again when they scroll away (StoreCarouselVirtualizer), and the old display queue the mod watched to know when a tab had finished loading is gone. Without a fix the store navigator could not start at all. While the store navigator is active, the mod widens the carousel's build window to the whole tab, so every item exists as before, and only reads the list once all of them are built. The game's own window size is restored when you leave the store.
- The "all items built" check first also ran in the store's per-frame validity check, so every tab switch and the first store visit deactivated the store navigator for a moment and the general menu announced itself ("Shop. Spielen"). The check now only runs before the store navigator activates; tab switches use the existing tab loading wait again.

**Store - Item descriptions:**

- Deck and bundle tiles now contain real card views. The item description collected every visible text in the tile, so a Brawl deck read the name, type line and full rules text of each card shown on it. Text inside a card (BASE_CDC / MetaCardView) is now skipped; the cards stay available in the item's Details view.

**Store - Purchase confirmation:**

- The confirmation dialog hides its title for items without one, such as gem packs, but keeps the prefab's placeholder text, so buying 750 gems was announced as "Confirm purchase: Welcome Bundle". The title is now only read while it is visible, and otherwise the name of the item you started the purchase from is used. "Confirm purchase" is translated into all languages, and the extra option count is dropped, because the first option is announced with its position right after.

**New social panel and Discord:**

- The December 2026 update switched on the second social system that shipped with the November client: a new friends panel with Arena and Discord friends, an online status (Online, Idle, Do Not Disturb, Invisible), Discord rich presence, direct chat, and Discord account linking. It replaces the old friends panel. F4 opens it from any menu. It lists its tabs, your status and the friend folders ("Online - 3", "Online Elsewhere" for Discord friends not in Arena, requests, challenges, blocked). Inside a folder, Left and Right cycle a player's actions: Chat, Accept, Decline or Revoke for requests and challenges, then exactly the buttons the game's own player panel shows (Challenge, Add Game Friend, Add Discord Friend, Unfriend, Block, Unblock, Report). Enter on a pending request asks for an explicit choice, so nothing is accepted or declined by accident. Direct chat reads the conversation oldest first, sends with Enter, and speaks new messages as they arrive; incoming messages, friend requests and challenge invites are announced while no conversation is shown.
- Support was written in November from the game's code and offline dumps of the panel's layout while the panel was still switched off. The live client then moved all social types from the MTGA.Social namespace to Wizards.Mtga.Social, which the mod now follows; before that the panel, the friend lists and the new notifications stayed silent.
- Friend request and challenge notifications are small toasts with an Accept button, and they vanish after a few seconds. The mod now opens them as a popup like any other: "Popup: sender, message", then Accept and Close; Backspace closes. The toast's timer is paused while the popup is open, so it waits for you. Accept does what the toast's button does: it adds the sender as Arena or Discord friend, or accepts the challenge and opens the challenge screen. Plain chat messages stay spoken announcements, and no popup opens during a duel.
- The game marks Discord friends who are not in Arena ("Online Elsewhere") with a Discord logo after their name, and the "Find friends on Discord" button ends in the logo instead of the word. The mod dropped these images, so the button read "Find friends on" and the friends looked like Arena friends. The logo is now spoken as "Discord", and the gems icon in the Discord reward line as "gems". Where the text already says Discord, such as "Unlink Discord Account" in the account settings, the logo stays silent.
- Enter inside the panel also reached the game's own submit, which clicks whatever the panel last selected on its own. Enter on "Your status" opened the status choice and at the same time started a direct challenge through the Challenges folder's create button. The game's submit is now blocked while the panel has focus; the mod performs every action itself.
- In a match the game also uses the new social system, so the old duel chat, which drove the old friends panel, only answered "Chat unavailable". F4 in a duel now opens the new panel; friends, their actions and direct chat work as in the menus, F4 again closes it from anywhere inside, and Backspace steps back. The duel stays where you left it: the panel runs inside the duel navigator instead of replacing it.
- The game files its own buttons under a folder: "Send Friend Request" and "Find friends on Discord" sit inside "Sent Friend Requests - 0", "Create Challenge" inside "Challenges". A folder announced with 0 entries gave no reason to open it, so the Discord button was effectively hidden. These buttons are now listed on the main level after your status, and the Discord reward is read as part of the Discord button. Folders hold only players, and a folder without players is left out, so an empty "Challenges" folder no longer appears next to the "Create Challenge" button. Text-only lines such as "Magic is better with friends" are left out. Opening the panel lands on the first folder.
- Buttons inside a folded folder kept the English text of the game's layout file ("Create Challenge" in a German client), because the game only translates a label when it becomes visible. The mod now takes these labels from the game's translation keys.
- The game marks a friend's avatar when they sent messages you have not read. The friend's line now ends in "unread messages", taken from the same unread state the game uses (ChatController.GetHasUnreadMessagesFromUser); it goes away once you open the conversation.
- Temporary: the game ships "Create Challenge" (key Social/Friends/UI/Headers/CreateChallenge) untranslated in every language, so sighted players see English too. The mod brings its own translation for this one key, listed as an exception in UITextExtractor.Localization.cs. It is used only while the game still returns the English text, so it steps aside on its own once Wizards translates the key.
- The panel's folders are the game's own: title with count, order, and which folders exist (empty ones such as "Incoming Friend Requests" are hidden until something arrives). The game can fold a folder shut, which switches off its rows; the mod read a folded folder as empty. Rows are now read whether the folder is folded or not, and entering a folded folder unfolds it in the game as a click on its header would.
- The game only allows changing your status while Discord chat is connected; otherwise it hides the status button, and the mod reads the status line without offering the choice.
- The challenge invite popup's "Recent opponents" dropdown is also found on the Gathering invite popup, where it is called "Recent invitees".

**Gatherings (not yet live):**

- Gatherings are player-made groups with an About page, a group chat, a member list with Leader, Admin and Member roles, and invite codes. The Gatherings tab of the new panel lists Create a Gathering, Incoming Gathering Invites, Enter Gathering Code and your Gatherings. A Gathering's page reads its name and online count, its tabs (About as lines, Chat like the direct chat), its members with their actions (Promote to Admin, Demote, Kick for admins), Invite to Gathering and Close. The create wizard reads its step ("Step 1/4"), the step's fields and Previous and Next; the join panel lands on the code field.
- Wizards still has Gatherings switched off, and the layout of their pages is not in the game files yet, only their code, so the wizard steps and unknown tabs are read generically. Expect adjustments once Gatherings go live.

**Game update 2026.66 - Pack War (not live yet):**

- The update adds a new event format, Pack War: you open a single sealed booster and play it directly, without deck building; the Done button on the opening screen joins the match queue instead of opening the deck builder. Wizards only has test versions of it so far. The mod now notes in its log whether a Pack War event is live, and the update check reports it, so its support can be finished as soon as it opens.

**README:**

- The PayPal warnings are replaced by a description of the browser purchase flow, in all 12 languages.

## v1.6.6

<h3>Overview</h3>

- The mastery pass can be bought again: the purchase popup offers its real purchase button instead of only buttons that close it.
- Enter on a card Tab found on top of your library now plays it, as D then Enter already did.
- Tab now announces the opponent's graveyard and exile cards in their own zone instead of only by name.
- Older ZDSR versions speak through ZDSR again instead of falling back to the Windows voice.
- Confirming a card selection (discard, sacrifice, choose cards) during your main phase takes one Space press again instead of first warning about available mana.
- Emblems such as The Ring no longer read out a "no translation needed" line.

<h3>Details</h3>

**Store - Mastery pass purchase:**

- Fixed by lilmike (PR #129). The purchase popup (BattlePassPurchaseConfirmation) has two invisible edge buttons, TopFade and BottomFade, that only close it. They have no text of their own, so the mod borrowed a label from the neighbouring content pane, and the first text there is the gem price on the purchase button. TopFade sits higher on screen, so it was listed first as "3400" and the real purchase button with the same label was dropped as a duplicate. Every reachable button closed the popup. Popup discovery now skips these edge fades before removing duplicates, using the same TopFade/BottomFade name list the menu navigation already filters. The popup's code is unchanged; its layout changed with a game update around late October 2026, which made the price the first text the fades pick up.

**Duel - Tab and playing from the library:**

- Reported by Daggershade (issue #130). With a card like Traveling Chocobo on the battlefield, which lets you play the top card of your library, Tab found that card but Enter only said "Selected" and never played it. Going to the library with D and pressing Enter worked. The Tab navigator works out a card's zone from the names of its parent objects and knew Hand, Stack, Battlefield, Graveyard and Exile, but not Library, so the card counted as "Unknown" and got a single click, which the game ignores for a library card. Tab now recognises your library and command zone and plays those cards through the same play routine as the hand and the D and W keys, which double-clicks library cards and reports "could not play" if nothing happens. While the game is asking you to choose cards, Enter on them still selects or deselects them. Playable library cards now come right after the hand cards in the Tab order. A castable commander is not affected: the game moves it into the hand area, so Tab and W already played it as a hand card.
- Tab now looks up the opponent's graveyard, exile, library and command cards in the opponent's zones. Before, it looked in your own zones, missed, and just said the card name, for example when you could target a card in the opponent's graveyard.

**Duel - Phase skip warning and card selections:**

- With the phase skip warning on, choosing cards in your hand or on the battlefield during your own main phase (discard, sacrifice and similar prompts) said "Mana available. Press Space again to pass." on the first Space, and only the second Space submitted the selection. The warning only checked for your main phase and an untapped land, not what Space was about to do. It now stays quiet while the game shows a counted selection button, because Space then submits the selection and does not pass. The warning before passing with untapped lands, the warning before declaring no blocks, and the double-press guards in multi-zone browsers and on declining "may" triggers are unchanged.

**Duel - Card info placeholders:**

- An opponent's The Ring emblem in the command zone read a line saying "no translation needed". The game's text table fills fields that have no text, such as an emblem's subtype or flavor text, with the placeholder "#NoTranslationNeeded". The mod already discarded such placeholders for ability text, but the shared lookup used for card names, type lines, subtypes, flavor text and chosen values only discarded "$"-prefixed keys. Both lookups now use one check that discards empty text and anything starting with "$" or "#", so the line is skipped or falls back to the English type line.

**Speech - ZDSR:**

- Prism 0.18.3, which came with v1.6.5, required ZDSR's braille function, so ZDSR versions without it failed to load and speech fell back to the Windows voice. The mod's earlier patch had made that function optional. The upstream Prism fix (ethindp/prism#181) is now included in the shipped `prism.dll`, so older ZDSR versions speak again and only lose braille. The v1.6.5 release downloads were already replaced with this fixed build; v1.6.6 includes it in a tagged release.

## v1.6.5

<h3>Overview</h3>

- The challenge invite popup reads already-invited players and the "Recent opponents" list again after the November 2026 game update.
- The mod runs on Linux under Steam/Proton, Lutris and Wine, with an installer, and speaks through Orca, Speech Dispatcher or Spiel, chosen in the mod settings.
- The speech library Prism is updated to version 0.18.3.
- "UIA" is no longer offered as speech output, because it stayed silent in the game.

<h3>Details</h3>

**Challenge invite (November 2026 game update):**

- The game rebuilt the challenge invite popup on a new shared base class for invite windows. The entry for an already-invited player was renamed (InviteWindowEntityInvited) and the recent-opponents dropdown moved to the base class under a new name, so invited players and the dropdown's label went silent. Both are read again. The dropdown is now found on any invite popup built on that base.

**Linux:**

- New: Linux support, contributed by borys22blinddev (PR #128). MTG Arena runs under Steam/Proton, Lutris or plain Wine, and `linux/install.sh` sets everything up: it finds the game, installs MelonLoader, builds the mod against the player's own game files (with a private .NET SDK if none is installed, no root), installs the speech pieces, creates a desktop shortcut, and writes the Steam launch options while Steam is closed. See docs/LINUX.md.
- Players choose what speaks in F2, "Speech output", as on Windows: Orca with their own voice and rate, Speech Dispatcher, Spiel, or "Speech Dispatcher (direct)", the mod's own route to speech-dispatcher, which needs no extra files and also talks to an nvda2speechd server. Automatic selection tries Orca, Speech Dispatcher and Spiel first, then the direct route, then anything else Prism offers, so the mod speaks whenever anything can.
- Under Wine, Ctrl stops speech, as NVDA does on Windows, and a "Speech rate" setting appears in F2 for Speech Dispatcher and Spiel; Orca keeps its own rate.
- Linux builds made by the installer are updated by running the installer again; F5 says so instead of downloading a Windows release DLL.

**Speech library:**

- Prism, the library behind all speech and braille output, is updated from 0.17.3 to 0.18.3. On Windows nothing should sound different: the same screen readers are found in the same order. The new version adds the Linux bridges above and makes SAPI work under Wine/Proton. The mod's crash protection for broken ZDSR, PC-Talker and BoyPC installations is carried over, and part of it is now built into Prism itself.
- "UIA" is gone from the "Speech output" list in F2. It hands each announcement to the screen reader as a UI Automation notification, and NVDA and JAWS ignore those from the game window, which has no accessibility tree, so choosing it made the mod silent. A saved UIA choice now falls back to automatic selection. OneCore still gives Narrator's voices. Prism 0.18.3's Linux-only entries are also hidden on Windows.

## v1.6.4

<h3>Overview</h3>

- The profile has a new Favorite Stores screen listing your Wizards Play Network stores with their messages switch and website, plus the event carousel and store message settings.
- The mailbox opens on its MTG: Arena Inbox and Store Messages tabs; Enter on a tab opens its letters as their own list, Backspace goes back up.
- Letters loading or changing in the background no longer move your position in the mailbox.
- An empty mailbox tab now says why it is empty before its Store Locator or Enable Store Messages button.
- Home page carousel slides now read their description too, which for a store event is its date and time.
- E, Shift+E, T and the V player info zone read the turn timer again in timed matches instead of saying "No timer running" (issue #126).
- The low-time warning is announced again when your or your opponent's turn timer runs short.
- Remaining timer time is now spoken in the mod's language, with correct singular and plural ("1 minute").
- Buttons that open a web page now say "opens a web browser".
- Tabs in menus now say "tab", "selected", and "new" while they show a notification dot.
- Choosing targets now starts with just the game's instruction, without a "0" count in front, and the instruction is no longer repeated.
- Locked avatars in the profile no longer all say they are available in the store after the MTG Arena 2026.64 update.

<h3>Details</h3>

**Wizards Play Network (MTG Arena 2026.63.10):**

- The 2026.63.10 update connected Arena to local game stores: a Favorite Stores tab in the player profile, a Store Messages tab in the inbox, and store-event slides in the home page carousel. None of the three was reachable or fully readable. The update checklist found no broken game names; these are new screens, which the checks cannot see, and the player-facing patch notes are what pointed at them.
- Favorite Stores: the profile gets a "Favorite Stores" line (only while the game shows the tab, which it gates behind a server-side feature switch). Enter opens a new screen. Each favorited store is one stop: name, address, whether it is a Wizards Play Network premium store, and whether its messages are on. Left and Right on a store reach its buttons: turn this store's messages on or off (the bell; the mod waits for the server and announces the new state, or that it could not be changed), open the store's website, and show the address on a map if the game offers that link. After the stores come the three info tiles (Find A Store, Play Events, Get Rewards) as one block each, the "Allow WPN Event Carousels" and "Allow WPN Store Messages" settings with the game's own explanation, the Store Locator, and Refresh store list. With no favorite stores the screen reads the game's "No stores favorited" text and offers the Store Locator. The list is read from the game's store manager rather than from the screen, since the scrolling list only builds rows that are visible; stores added or removed while the screen is open are picked up and announced. Backspace returns to the profile overview.
- Mailbox: the new tab strip above the letter list could not be reached at all. The mailbox now has its own navigator, with the tabs as a layer of their own like the store's: opening it lands on the tabs, focused on the selected one, with "selected" and "new" for the game's notification dot; Enter on a tab switches to it and opens its letters once the game has filled them ("MTG: Arena Inbox, 2 letters", then the first letter; "Loading" only if that takes a moment); Backspace in the letters returns to the tabs, Backspace on the tabs closes the mailbox. Enter on a letter opens it as its own level (title, date, body, then its buttons), Backspace returns to the list, and after claiming rewards you come back to the open letter. When the game hides the tab strip, the mailbox opens on the letters and Backspace there closes it, as before.
- The game fills and swaps its letter lists without any notice (inbox loading, tab switches, store messages being switched on). The mailbox now notices these changes and refreshes the list in place and silently, keeping your position; something is only said if the element you were on disappeared.
- An empty tab used to offer only its button. The notice above it is now read first: "No Messages." on the Arena tab; on the Store Messages tab either that messages from your favorite stores will appear there (with the Store Locator) or that store messages are switched off (with Enable Store Messages). Store letters open and read like any other letter.
- Home carousel: every slide now reads its description after the title; before, only the title was read. For a store event slide the description carries the event's date and time. Slides that link to a web page say "opens a web browser".

**Duel timer (issue #126):**

- In timed matches E, Shift+E, T and the V player info zone said "No timer running" for the whole game, even while the fuse was burning and timeouts were being used up. Best-of-one queues have no match clock, only the turn timer, and the mod looked for the turn timer's display exactly once, when the duel navigator activated. The game builds that part of the duel screen a few seconds later, so the lookup found nothing and was never repeated. The mod now keeps looking once a second (and immediately on E, Shift+E, T or V) until both players' turn timers are found, and never binds the same one twice.
- The same missed lookup had silenced the low-time warning ("Low time" / "Opponent low time"), which now fires again when a turn timer enters its last 30 seconds.
- Remaining time was always spoken in English and always in the plural, whatever the mod language: a German player heard "Zugtimer: 1 minutes 58 seconds". Minutes and seconds now come from the language files, with the singular, few (Russian, Polish) and plural forms, and the "no time" case is translated too.

**General:**

- Any button using the game's open-a-web-page behaviour (Store Locator, help links) now says "opens a web browser", the same wording the Arena Direct prize popup and the Codex already used.
- Tab headers of the game's shared tab system announce "tab" and "selected", and "new" while they show a notification dot, wherever the generic menu navigation lists them.
- The game-update check (tools/check-game-update.ps1) now also scans Wizards.GeneralUtilities.dll, which holds the game's shared tab system the mailbox relies on.

**Duel targeting:**

- When a spell or ability started asking for targets, the mod read the game's confirm button before the instruction, with its count of chosen targets: "0 bestätigen, Bestimme ein beliebiges Ziel." in German. Every selection starts at 0, so the number said nothing. A zero count is now left out and only the game's instruction is read. Counts above zero are unchanged: picking targets in a multi-target spell, or cards to discard, still announces progress such as "1 of 2 selected", and the confirm button is still read with its count when it changes.
- The same instruction was spoken a second time on the first zone key or Tab press during the selection, because the selection check announced it again on its own. It is now spoken once per selection.

**MTG Arena 2026.64 update:**

- Every locked avatar in the profile's avatar selection was announced as "Locked, in store", including avatars that cannot be bought. The update replaced the store-section value the hint reads with a new one in which "None" moved from the first position to the last, so the mod's check for "not sold" no longer matched. The check now compares the value's name instead of its number.
- The update also removed the game's dedicated workflow for additional costs chosen while casting (kicker, bonus costs and similar). The mod never depended on it: these choices still open as a card selection, and casting Burst Lightning with its bonus cost was checked in game, from the choice through the target to 4 damage dealt. The game-update checklist (docs/GAME_UPDATE_CHECKLIST.md) found nothing else affecting the mod.

## v1.6.3

<h3>Overview</h3>

- The draw screen shown when matchmaking times out without an opponent is now navigable instead of leaving only the queue tip and timer (issue #124).
- E and Shift+E now say "No timer running" instead of "No match clock" when no timer is counting down.
- Opening the player info zone with V no longer silently fails on the first press.
- Timeouts used by you or your opponent are announced again after the MTG Arena 2026.63 update.
- Opening and closing a letter in the mailbox works again after the 2026.63 update.

<h3>Details</h3>

**Matchmaking timeout draw (issue #124, found and reported by [Daggershade](https://github.com/Daggershade)):**

- When the game gives up looking for an opponent (seen in a draft event queue and in Standard Best-of-One ranked), it ends the match as a draw and shows the regular end-of-match screen with the result message and a continue button. The mod kept presenting the waiting screen instead: only the loading tip and the timer were navigable, and getting out needed sighted help. Cause: the game's MatchEnd sub-scene leaves the waiting screen's PreGameScene loaded (in a normal match it is already unloaded once the duel starts), and the loading-screen navigator only re-checked whether the waiting screen was still there, never whether the end-of-match screen had appeared on top. MatchEnd now takes over from the waiting screen as soon as its scene loads, both on the scene-change event and in the per-frame validation, so the draw result, the continue button and the game log entry are available as after any other match.

**Duel timer and player info (issue #125, reported by [Daggershade](https://github.com/Daggershade)):**

- E and Shift+E said "No match clock" whenever neither the match clock nor the turn timer (rope) was counting down, which sounded like the mod had failed to find the clock. In a Bot Match there is no timer at all, so every press gave that answer. The message is now "No timer running" in all languages. The Timer line in the V player info zone still only appears while a timer is running.
- The first V press in a duel could do nothing and log a NullReferenceException. When the focused element had just been destroyed, the check meant to drop the stale reference never fired (Unity's overloaded `!=` already treats a destroyed object as null), so the log line that reads its name threw before the zone opened. The stale reference is now cleared with Unity's own destroyed check.

**MTG Arena 2026.63 update:**

- Using a timeout extension was no longer announced. The game moved timeout handling out of GameManager into a new TimeoutNotificationHandler, and the notification now names the seat of the player who used the timeout instead of saying whether it was you. The mod now hooks the new handler and compares that seat with your own, looked up from the live game state if needed.
- Opening a letter in the mailbox no longer added its title, date and body to the navigation, and Backspace in an open letter fell back to the generic back button instead of returning to the letter list. The game rebuilt the inbox around its message bus: the mod now listens where the letter view actually opens (so re-selecting the already open letter, which the game ignores, stays quiet too) and closes letters through the game's new CloseOpenLetter.
- Mastery pass reward names are looked up under the reward data type's new namespace, falling back to the old short name.
- Removed a card-name lookup fallback that relied on GameManager.LocManager, which the update deleted. The primary lookup through CardTitleProvider is unaffected.
- The timeout and inbox breaks first showed up in the log attached to issue #125. The game-update checklist (docs/GAME_UPDATE_CHECKLIST.md) caught both, plus the removed members behind the other two entries.

## v1.6.2

<h3>Overview</h3>

- Deck builder Tab/Shift+Tab group cycling no longer breaks on quick key taps at low frame rates (issues #120, #122).
- Fixed the same quick-tap trap for Space in duels, the friends-panel Tab block and arrow-key hold-repeat before anyone hit it.
- The deck builder announces when a deck stops or starts being legal, with the game's own reasons.
- The Deck Info group has a new legality status row that also names the active format.
- Deck-list and sideboard cards that do not fit the format now say why in their tile label.
- The "Suggest Lands" toggle now announces which basic lands the game added and removed.
- The mod announces when the game silently switches "Suggest Lands" off after a manual land edit.
- The Deck Info card count line no longer speaks a duplicate "Cards" prefix.
- The Deck Info Cards row now has one entry per card type, each with its subtype counts.
- The Deck Info Lands entry now includes the basic-land count.
- New Colors row in the Deck Info group with non-land card counts and percentages per color.
- Mana curve bucket labels are localized.
- Deck Info rows are always current after an edit instead of stale or missing.
- New deck-builder hotkey: Ctrl+Page Down / Ctrl+Page Up jump between sections of the focused card group.
- The F1 help and the deck builder's Ctrl+F1 hint now cover page turning, section jumps and clipboard copy.
- The event page's win-reward ladder is now spoken as a "Rewards" group with one entry per tier.
- Event page description paragraphs now live in an "Event Info" group, and Tab/Shift+Tab cycle entry button, Event Info and Rewards.
- A greyed-out event pay button now says "not available", and Enter on any disabled tooltip button says "Item is disabled" instead of "Activated".
- Ctrl+F1 in simple button browsers speaks its hint again instead of the word "BrowserHint".
- An invalid advanced-search query now announces "Invalid search, results not updated." when leaving the field.
- A search with no results is announced on every exit path, and "No search results" is localized.
- Deck entries inside deck folders no longer repeat the word "deck" after every name.
- Deck tiles now announce the deck's colors and favorite state.
- Codex table-of-contents entries say "unread" while the game shows its unread badge on them.
- Codex articles are read in the order they are laid out, with example cards described in place and bullet lists split at their line breaks.
- Mana symbols inside Codex article text are spoken as words instead of vanishing.
- Codex article link buttons are announced as links and open with Enter.
- The Codex credits roll is split into navigable blocks, and Enter jumps to the Universes Beyond section like the game's own button.
- Opening a Codex category responds immediately instead of after a fixed delay.

<h3>Details</h3>

**Deck builder Tab cycling fix (issue #120, found and reported by [Daggershade](https://github.com/Daggershade)):**

- Tab/Shift+Tab group cycling in the deck builder no longer breaks on quick key taps at low frame rates. The Unity 6 input port (v1.6) changed the "is Tab held" check semantics: the new Input System reports a key that was pressed and released within a single frame as *not* pressed (legacy input guaranteed at least one frame of "held"). On slower machines a brisk Tab tap therefore fell through to per-item navigation — Tab walked the deck list one card at a time and dead-ended at "End of list" instead of cycling Filters / Collection / Deck List / Deck Info. The Tab checks in the menu navigator and the EventSystem move-blocking patch now also accept a same-frame press. A second log from [sandraloga21-del](https://github.com/sandraloga21-del) (issue #122) showed the same fall-through on another machine: after a card search, Tab walked the filter row one control at a time and never reached the results, which read as "the deck builder cannot add cards".

- An audit for the same frame-rate trap fixed three more spots before anyone hit them: a quick Space tap in a duel could slip past the phase-skip warning and the browser Space-block (the game's Submit would fire even though the mod meant to intercept it), the friends-panel Tab-block could miss a deferred toggle, and a same-frame release-and-repress of an arrow key could swallow the new press in the hold-repeat tracker.

**Deck legality:**

- The mod runs the game's own deck validator after every add or remove, and announces transitions: "Deck no longer legal:" followed by the game's localized reasons (below minimum size, contains banned cards, more than 4 copies, cards not legal in the format, commander problems, restricted-list quota), and "Deck is now legal." when the problem is fixed. Only transitions are spoken — building up a fresh deck stays quiet. Sighted players get this signal as a color-coded card count (yellow/red) plus modal popups when pressing Done; neither channel reached a screen reader before the deck was already rejected.

- The Deck Info group gained a status row: "Deck is legal in Standard." or "Not legal in Standard:" plus the reasons — also the first time the active format is announced anywhere in the builder.

- Deck-list and sideboard cards that do not fit the format now say why, right in the tile label: "gebannt" (banned, including emergency bans), "nicht legal im Format" (rotated out or never legal), "eingeschränkt, maximal N" (restricted list), or "nicht in der Farbidentität des Commanders" (Brawl). The checks are the same ones the game's own tile-tint code runs. This matters because the game renders an illegal deck card with exactly the same tint as an unowned one — even sighted players cannot tell those apart — and because the pool deliberately keeps banned cards visible (red-tinted) and lets them be clicked into the deck without any error.

**Suggest Lands feedback:**

- The "Suggest Lands" toggle finally says what it did. The game's land suggester rewrites the mana base silently — when the toggle is turned on, and again after every deck edit while it stays on (where the deck total often doesn't change at all, so even the card-count announcement stayed quiet). The mod now snapshots the basic lands around every deck-builder refresh and speaks the game-made difference: "Hinzugefügt: 9 Gebirge, 8 Wald. Entfernt: 4 Insel." A toggle press that changes nothing says "Länder unverändert." (Totals stay available in the Deck Info group's Lands entry.)

- The suggester's silent self-disable is announced too. The game switches the toggle off by itself the moment a basic land is edited manually — sighted players at least see the checkbox clear; everyone else kept believing the mana base was still being managed. The mod now says "Länder vorschlagen hat sich selbst deaktiviert: Standardländer wurden manuell geändert." The user's own off-press is recognized and does not trigger this message.

**Deck Info group:**

- The card count line lost its double label. It used to say "Cards. 100/100 Karten" — a hardcoded English prefix glued onto the game's own localized count. Now only the game's text is spoken ("100/100 Karten").

- The type breakdown is a real breakdown now. Instead of the three coarse lines (Creatures, a single opaque "Others" block, Lands), the Cards row has one entry per card type in the game's own display order — Creature, Instant, Sorcery, Artifact, Enchantment, Planeswalker, Battle, Land — each with the game-localized type name. Every entry lists its subtype counts (creature tribes, Auras and Equipment under their types, land types), sorted by quantity so the biggest groups come first. No percentages on type entries — with per-type counts they added noise, not information.

- The Lands entry answers "how many basics": it appends the basic-land count ("40 Länder, 32 Standardländer, 20 Gebirge, ..."), translated for all 12 locales.

- New Colors row, mirroring the game's color-distribution widget the mod never read before: non-land card counts and percentages per color, plus Multicolor and Colorless, using the existing localized color names. Zero colors are skipped, like the game hides their rows.

- The mana curve's bucket labels ("1 or less", "6 or more", "Average") are localized now instead of hardcoded English.

- All of this is computed live from the game's deck model — the identical list the game feeds its own stats widgets — instead of scraping the popup's text fields. The old scrape only refreshed when the popup was (re)opened, which is why subtype and type-split details were usually stale or missing entirely. The same rows appear as text blocks when the deck details popup itself is open.

**Section jumps (Ctrl+Page Up/Down):**

- New deck-builder shortcut: Ctrl+Page Down jumps to the start of the next section in the focused card group, Ctrl+Page Up back to the start of the current section (press again for the previous one). Plain Page Up/Down keeps turning collection pages one at a time.

- In the Collection group the sections are the game's own sort buckets, read from the game's full sorted pool rather than recomputed by the mod: basic lands first, then White, Blue, Black, Red, Green, multicolor, and colorless last. Artifacts and nonbasic lands live in the section of their color identity, exactly as the game sorts them — colorless artifacts are the colorless section at the end. A jump may turn several pages at once (using the game's own page-jump call) and announces the section followed by the card it landed on, e.g. "Mehrfarbig: Karte 1 von 8: ...".

- In the Deck List and Sideboard groups the sections follow the blade's own sort: one section per mana value, X spells after them, lands as the final section. Announced as "Manabetrag 2: ..." or "Länder: ...".

- At the outer edges the familiar end-of-list / beginning-of-list messages are spoken. A new help entry in F1 documents the shortcut, and the deck builder's Ctrl+F1 hint now covers page turning (Page Up/Down), section jumps (Ctrl+Page Up/Down) and copying the current entry to the clipboard (Ctrl+Right Arrow).

- Verified against the live game: the jumps follow exactly the visible, filtered pool. One game quirk to know: the header color filters match on color identity, not cast color, so a White+Red filter can leave a handful of blue or black cards visible (cards with white or red in their color identity) — the jump announces those few-card runs as their own sections because that is genuinely what is on screen, for sighted players too.

**Events:**

- The event page's win-reward ladder is finally spoken. Sighted players see a row of prize bubbles ("0 wins: 25 gold, 1 win: 50 gold, ... 7 wins: 2 packs + 1,000 gold") with hover popups; a screen reader got nothing, because the bubbles are filed under the home page's Objectives subgroup, which the event page never shows, and the event-info text sweep deliberately skips everything under an "Objective" parent. The mod now reads the ladder's reward data straight from the game's track component and offers it as a new "Rewards" group with one entry per tier: "3 wins: 1,000 Gold, 2 Booster Packs". The win count uses the game's own localized strings; the reward wording is the same popup text sighted players hover to read. Cumulative tracks mark reached tiers as "earned", by-course tracks mark the tier matching the current record as "current" — mirroring which bubble the game highlights. Asked for by the reporter of issue #122.

- The event page is organized like the deck builder now. The description text used to be injected as one top-level entry per paragraph; together with an eight-tier ladder a plain Bo3 event page would have become a 20-entry list. Description paragraphs now live in one "Event Info" group and the ladder in the "Rewards" group — Enter opens a group, Up/Down walk its entries, Backspace returns to the buttons — and Tab/Shift+Tab cycle entry button → Event Info → Rewards from anywhere on the page, so the Play or Pay button is never more than one Tab away. Entries inside the Info group no longer repeat the "Info:" prefix on every paragraph; the group name carries that context. The screen announcement gains a key hint for this, repeatable with Ctrl+F1.

- A pay button the game has greyed out now says so: "6000 gems, not available". The game disables the entry button until the event actually opens (and once a token entry is used up), while still printing the price on it — sighted players see the grey, a screen reader heard a normal price. Pressing Enter on it announced "Activated" and did nothing, because the activator's disabled-button guard only recognized the plain CustomButton type and the event page's buttons are the tooltip subclass. The guard now covers both, so Enter on any disabled tooltip button says "Item is disabled" instead of claiming success.

**Duel:**

- Ctrl+F1 in simple button browsers (yes/no prompts, dungeon rooms, optional actions, large scroll lists) speaks its hint again instead of the literal word "BrowserHint". The locale key had been removed as dead by an April audit — its only reference is built dynamically, which the audit's text scan cannot see — and a missing key falls back to speaking the key name. Restored in all 12 locales (reusing the established "Tab to navigate. Enter or Space to select" wording) and allow-listed in the audit so it cannot be removed again.

**Search field:**

- An invalid advanced-search query is announced instead of failing silently. The game validates the query when the search field is left (its CardMatcher grammar: `t:creature cmc>3 o:"draw a card"` and so on) — on a parse failure it only turns the field text red and quietly keeps the previous results, so a blind player heard nothing at all: no result change, no error, no hint the filter was never applied. The mod now reads that red validation state after leaving the field and says "Invalid search, results not updated." (translated for all 12 locales), also when tabbing straight into the collection, where it is prefixed to the position announcement. The "No search results" announcement is now localized too instead of hardcoded English.

- A search that matches nothing is announced on every exit path. Most nonsense input is not an invalid query — a bare word is a valid name search that simply filters the pool to zero. Leaving the field with Tab or Enter announced only the landing position, and with zero cards the Collection group ceases to exist, so there was no position and therefore total silence; "No search results" was only ever spoken when leaving with Escape, and only when the count actually changed. The search outcome (invalid query, no results, or the new result count) is now spoken on the Tab/Enter path too, in front of the landing position, and an already-empty pool that stays empty after refining the query repeats "No search results" instead of saying nothing.

**Decks screen:**

Deck tiles in the Decks screen and deck-selection blades now speak the identity information sighted players get at a glance: the deck's colors and its favorite star. At the same time the redundant "deck" suffix inside deck folders is gone, and where it remains it is finally localized.

- Deck entries inside deck folders no longer say the word "deck" after every name. In a folder everything is a deck, so the suffix was noise on each of up to a hundred entries. It is still spoken - now localized for all 12 languages instead of hardcoded English - in mixed contexts where the type actually disambiguates: the challenge screen's selected-deck button and the Recent tab's tiles. Internally the suffix doubled as the marker by which the mod recognized deck buttons; detection is now structural (the tile's own UI hierarchy), so renaming a deck to something containing ", deck" can no longer confuse navigation either.

- Deck tiles now announce the deck's colors and favorite state. Sighted players see mana symbols and a favorite star on every deck box in the Decks screen and deck-selection blades; the tile announcement now carries the same information ("Angels, deck, White Blue, favorite, selected, ..."). Colors are read from the game's own tile model in the game's WUBRG display order and use the existing localized color names; "favorite" is translated for all 12 locales. Favorited decks sort to the top of every deck list, so hearing the star also explains the ordering.

- The navbar's open-vault button now says "Open vault (100.0%)" instead of a bare number (PR #123 by Michael Taboada, @lilmike — thanks!). The game only shows this button once vault progress reaches 100%, and its label was just the percentage, so a screen reader heard something like "98.9" with no hint of what it was or that pressing it opens the vault. The percentage is read from the vault's own progress tooltip, falling back to the vault line of the wildcard tooltip; "Open vault" is translated for all 12 locales. The build also gained a `-p:DeployToMtga=false` switch that skips the copy into the game's Mods folder, so the mod can be compiled while the game is running.

**Codex of the Multiverse:**

The Codex navigator dated from March and had not been revisited since. A suspicion that its category drill-down was silently dropping articles turned out to be unfounded: the game's own hierarchy dump in `Player.log` shows the whole Codex is ten articles under six subcategories, and eight of them are hidden until New Player Experience milestones are reached (the game shows sighted players no locked marker either, so there is nothing to announce for them; details in KNOWN_ISSUES). What the pass did find was information the game shows that the mod never spoke:

- Table-of-contents entries now say "unread" while the game shows its unread badge on them. The flag is read live from the game's own entry component, so it clears the moment an article is opened, and a category reports unread until every child has been read.

- Articles are now read in layout order by walking the article view, instead of collecting text components in scan order. Embedded example cards, which the old code skipped entirely, become one block each in the place where a sighted reader sees them: name, mana cost, type line, power/toughness and rules text, via the same card extraction the rest of the mod uses. Bullet lists that the game writes with line-break tags are split at those breaks instead of running together into one sentence, and long paragraphs stand alone while runs of short lines are grouped with speech pauses. World-space text inside the animated demos (the tapping illustration is a 3D mock Plains) is no longer picked up, which removes a stray "Plains" from the Game Actions article.

- Mana symbols inside article text ("the cost is {2}{U}{R}") were sprite tags and vanished when the rich text was stripped. They are now converted to the mod's localized mana words first.

- The Game Actions article ends in two web-link buttons ("How to play", "The full course"). They read as bare text before; they are now announced as "Link: label, opens a web browser" and Enter on the block presses the game's button.

- The credits roll is a single text component holding the entire credits; the old code announced it as one block, which made Up/Down useless. It now goes through the same line splitter, and Enter mirrors the game's only control in the roll, the Universes Beyond button: it clicks the button so the visual scroll follows, and moves the cursor to the first block containing the game's own search text. The opening announcement names the button.

- Opening a category responds on the next frame instead of after a fixed 0.4 second delay. The game builds and activates the children synchronously inside the button's click handler, so the wait was never needed.

- A diagnostic switch in the navigator (`DumpArticlesOnActivate`, off in release) opens every visible article once through the game's own code path and logs the article hierarchy and the blocks the mod would announce. This is how the pass was verified without anyone reading the screen, and it is the tool to re-check the article prefabs after a game update.

## v1.6.1

Wine/Proton compatibility. On Linux and Steam Deck installs the mod loaded and spoke normally, but its entire key-blocking layer was silently inactive — so keys the mod owns also reached the game's own duel handlers.

- Fixed the turn ending by itself right after playing a shockland and paying 2 life (reported from a Wine/Proton setup, but possible on any install where MelonLoader's automatic patching fails). The mod's key-blocking layer — the Harmony patches that keep Enter, Ctrl and Tab away from the game's own duel handlers — was applied through MelonLoader's automatic attribute-patching pass, and in the reported session (MelonLoader 0.7.2-ci under Wine/Proton) that pass silently never ran. Every manually-applied patch worked, so the mod appeared healthy, but each Enter key-up reached the game's native duel binding: `GameManager.HandleKeyUp` calls `AutoResponseManager.ToggleAutoPass()`, which arms "pass priority until opponent action" for the current turn. In the shockland flow the Enter that answers the pay-2-life prompt lands after the prompt interaction completes, so its key-up fell through to that binding — the client then auto-passed every remaining priority stop and the turn ended on the spot. The auto-pass is scoped to the turn, which is why the next turn always behaved normally and the problem looked shockland-specific. The two attribute-based patch classes (KeyboardManagerPatch, EventSystemPatch) are now applied explicitly at startup, one class at a time, with a log line per class; MelonLoader's automatic pass is opted out via `[assembly: HarmonyDontPatchAll]` so the patches apply exactly once on every loader version. If a class fails to apply, the mod announces a warning ("mod component X failed to install...") instead of failing silently — translated for all 12 locales.

- The log now opens with a `Host:` line naming the MelonLoader version, the Unity version and the MTGA version. All three were previously only readable from MelonLoader's own log header, which is not always right — a Wine/Proton session reported Unity 2022.3.62f2 for a client that was demonstrably Unity 6. The Unity version is now read from the running engine, and the loader version matters because nightly loader builds (`0.7.2-ci.2388` and the like) are not a configuration we can reproduce.

- The installer now reads the whole release-tag segment when resolving the latest MelonLoader version, instead of stopping at the first non-digit. A tag such as `v0.7.4-rc1` was previously truncated to `v0.7.4`, and the download 404'd.

- The same root cause also let Ctrl and Tab through to the game on affected installs: Ctrl toggled the game's native full control (it is blocked in duels precisely because blind players press it to silence the screen reader), and Tab toggled the friends panel underneath the mod's own Tab navigation, which stole input-field focus. Both are fixed by the same change.

- Confirmation guards actually guard again (PR #121 by Michael Taboada, @lilmike — thanks!). Declaring no blockers spoke its "press again to confirm" prompt but carried on and declared no blockers immediately, and the confirmation for spending a draft token was reset every frame, so it could never be passed — an event could not be entered with a token at all. A follow-up closed the one remaining hole of the same kind: the Space shortcut that clicks the duel's primary prompt button had lost its phase-skip warning check in the v1.6 input-port rewrite (the old protection lived in a patch that the port removed), so Space could act through a warning that was never spoken. That path now asks the guard first, like every other confirm path.

- An empty deck no longer hides the Deck List group in the deck builder (#120). Groups without entries are normally dropped, so a freshly created deck offered filters and collection but no deck list at all — which reads as a broken screen when you cannot see that the list area is simply empty. The group now stays in the Tab cycle with a single entry saying the deck has no cards yet and how to add one, in all 12 locales; it disappears again the moment the first card is added. The log now also states why a deck list came back empty (genuinely empty deck, sideboard blade active, or the game-side holder missing — the last one is a loud warning, so a future game rename can never masquerade as an empty deck). Thanks to @Daggershade for the report and the log.

## v1.6

Everything since v1.5 in one release: the mod runs again on the game's Unity 6 update (a complete port of the keyboard layer), every mod shortcut is now rebindable through a new keybinds menu, and pack opening no longer plays two songs at once.

Ports the mod's entire keyboard layer to Unity's new Input System. Required by the game's August 2026 update, which moved MTGA to Unity 6 and removed the legacy input backend the mod was built on.

With the old mod version, the game announced the mod's startup and then froze until killed via Task Manager. The cause: every one of the mod's key reads — about thirty per frame — threw an exception the moment it was called, because the engine no longer services the legacy input API at all. Each exception was logged with a full stack trace, sixty times a second, which is what ground the window to a halt. The same update also rewrote the game's own input handling, so several of the mod's interception points were patching methods that no longer run.

- All keyboard reads now go through one mod service (`KeyInput`) backed by the Input System package. No mod code touches the legacy API anymore, and the legacy assembly reference is gone entirely, so a stray legacy call can no longer compile.

- Letter shortcuts follow the keyboard layout deliberately. The new engine API identifies keys by physical position, not by what they type — mapped naively, Y and Z would have swapped on a German QWERTZ layout. The mod resolves letter keys by the character they produce on the current layout, matching how the old system behaved on Windows, and re-resolves them when Windows switches layouts mid-session.

- The key blocking that keeps the game's own handlers out of the mod's way was rebuilt for the new game internals. The game's KeyboardManager was rewritten by WotC on the Input System and now publishes physical key codes — the mod's blocking patch translates them back before deciding. The Unity EventSystem now runs on the Input System UI module, so the blocks against unwanted Submit dispatch (toggles, dropdowns, browsers, the phase-skip warning) and against focus-stealing move events (editing input fields, Tab held) were moved to that module's dispatch path.

- Removed two mechanisms that only existed for the legacy backend: the Harmony patch on the legacy per-key poll (nothing calls it anymore), and the "Enter pressed while blocked" recovery flag, which compensated for the mod's own reads passing through that patched poll. Mod reads are independent of the game's input path now, so the direct read is always correct.

- Typed text (web store checkout, search fields in the embedded browser) now arrives through the Input System's text event, which also covers on-screen keyboards.

- Arrow navigation inside an opened dropdown works again. Dropdown item navigation rides on the EventSystem's move dispatch, and the first cut of the Submit block skipped that dispatch entirely while a dropdown was open. The block now engages only on the frames where the module would actually deliver a Submit — it reads the same action state the module itself checks — so arrow frames pass through untouched.

- The Tab block on the friends panel works again. The game's panel receives keys through a handler whose parameter changed from KeyCode to the physical Key type; both are plain numbers underneath, so the old comparison didn't error — it just compared Tab against the wrong number and never matched, letting Tab toggle the friends panel behind the mod's own Tab navigation.



Custom keybinds. A new "Mod keybinds" submenu in the mod settings (F2) lets every letter- and function-key shortcut be reassigned; the input-system port above is what made this possible.

- The submenu mirrors the F1 help structure: four categories (Global shortcuts, Duel zones, Battlefield rows, Duel information) plus a "Restore all default keybinds" action. Up/Down navigate, Enter opens, Backspace goes back.
- Each entry reads its action and current key, the automatic Shift variant where one exists (opponent zones, locked full control), and whether it has been customized. Enter starts key capture: press the new key, optionally holding Ctrl or Shift. Delete restores the single default, Escape cancels.
- Assigning a key that another shortcut already uses speaks a warning first; pressing the same key again moves it and the other shortcut becomes unbound (announced). Unbound shortcuts can be restored per-entry with Delete or all at once.
- Shift-paired shortcuts move as a pair: rebinding Graveyard from G to H makes Shift+H the opponent graveyard automatically. Shift itself can therefore not be part of such a binding.
- Lockout protection: the navigation primitives — arrows, Enter, Space, Backspace, Escape, Tab, Home/End, Page keys, Insert/Delete, the digit keys (phase stops, filters, mana picker) — plus F2, F11/F12 and the game's own Y (undo) and Q (float mana) can neither be rebound nor assigned. F2 always stays the way back into the settings.
- Global shortcuts (help, current screen, friends, update, repeat, tutorial hint, copy) additionally refuse plain or shifted letters and numpad keys, because menus jump by first letter and text fields would type them; they need Ctrl or a function key.
- Bindings live in their own file, `UserData/AccessibleArenaKeybinds.json`, separate from the settings, storing only what differs from the defaults. It is written after every change, survives a settings reset, and can be backed up or shared as a profile; deleting it restores all defaults. Hand-edited files are validated on load — entries that would shadow a navigation key or collide fall back safely and are logged.
- The F1 help still lists the default keys; when any binding is customized, a notice at the top of the help says so and points at the keybinds menu, which always speaks the current keys.
- The Bo3 sideboard pile keys, browser top/bottom zone keys and London mulligan pile keys follow the Hand and Library bindings, so a rebound hand key keeps meaning "your/top pile" everywhere.



Fixes the two-songs-at-once music during pack opening, and adds audio logging so music bugs of this kind can be diagnosed from the log instead of by ear.

The booster chamber's music is built from layers, each controlled by a volume knob the game turns via hover events: a base track per screen, an expansion theme per hovered pack, and a third knob tied to hovering a card in an opened pack. Every knob left up means that layer keeps playing — and the mod drives hover with simulated pointer events, which sent "mouse entered" but never "mouse left".

- Revealing a card no longer starts a second music layer that never stops. Pressing Enter on a face-down card simulates a click on the card tile, and the click's enter event turned the card-hover music knob up; a real mouse eventually leaves the card and turns it back down, the simulated pointer never did. From the first reveal onward that layer played on top of the expansion theme — two songs at once until the pack was closed. The reveal now sends the matching exit event immediately after the click, as does Enter on an already-revealed card, which routes through the same tile.

- Leaving the pack screen with Backspace now turns the expansion theme off. Same cause, other knob: navigating the pack carousel hovers the centered pack to get its music, and a sighted player's mouse always leaves the pack on the way to any button — the simulated pointer never did, so the expansion theme kept playing over the next screen's music.

- The expansion theme surviving the opening animation no longer depends on timing. The game's animation turns the theme off at an unpredictable moment partway through, and the mod restored it once, early — if the animation's turn-off came later, the music died anyway. The restore is now re-asserted every half second for the first four seconds, and never after closing, where the game legitimately silences everything.

- New: music-related audio calls are logged. Every booster music knob change, music state switch and music event lands in the MelonLoader log under "AudioLog", and a warning names the layers whenever more than one plays for longer than a quarter second. Grep the log for "AudioLog" after a pack opening to verify the music behaved.

## v1.5

Events and drafts that were previously left alone are now covered, the constructed sideboard is navigable, and playable lands are back in the duel Tab cycle.

### Events and drafts

Coverage for the event types that were previously left alone: Cube drafts, Pick Two drafts, Midweek Magic, and the paid events (Arena Direct, Arena Open, Qualifiers). The decompilation behind this is written up in `docs/investigations/unsupported-events.md`; the short version is that none of them has a screen of its own. They all run through the event page, the draft pick screen and the draft queue that the mod already handles, and what differs between them is data. So the work below is not new screens — it is closing the places where a familiar-looking screen was quietly telling you the wrong thing, or where one keypress could spend something you cannot get back.

#### Draft

- The draft pick screen says where you are: "Draft Pick, 15 cards, pack 2, pick 5". Sighted players read the pack and pick number off the header above the pack; there was no way to hear it, so after a few picks you had no idea how far into the draft you were or whether a new pack had started. Both draft types store this differently — the bot draft keeps its own counters, the human draft carries them in the pick message from the server — and the mod reads whichever applies.

- Enter on a card can no longer submit your pick by accident. The game runs its own double-click detector on pack cards: two clicks on the same card within half a second do not toggle it twice, they *lock it in*, and a locked-in card completes the pick immediately once you have selected as many as the pick calls for — no confirm button, no undo. Pressing Enter twice in quick succession, which is exactly what you do when you mean to deselect a card you just chose, went straight through that path. The mod now calls the game's own select/deselect routine directly instead of simulating a click, so the double-click detector is never involved at all. Where that routine cannot be reached, a second Enter on the same card within the danger window is refused with "Too fast, press Enter again in a moment" rather than risking it.

- Deselecting a card says so. Enter on an already-selected card announced nothing at all, so you could not tell whether the key had registered.

- Pick Two drafts work. In these events every pick takes two cards, and the game does not label its button "Confirm Pick" until you have both — below that it reads "Select (1/2)". The mod looked for the confirm button by searching for the word "confirm", so in a Pick Two draft there was no confirm button at all until the second card was in: Space did nothing and said nothing. The button is now found by asking the deck view which button it is, so it is reachable and readable the whole time. If you press Space too early you hear how many more cards to select instead of silence, and the button itself announces that it is unavailable.

- Selection counts are announced only where they mean something. In an ordinary draft you pick one card per pack and hearing "1 of 1 selected" after every single pick is noise, so you just hear "selected". In a Pick Two draft you hear "selected, 1 of 2" — how many the pick still owes you is precisely what is otherwise invisible. The pick quota is announced in the screen name for the same reason: "take 2 cards" only appears when it is not the usual one.

- In a multi-pick draft, a card dropped to make room is announced. Selecting a third card when the pick only takes two silently deselects one of your earlier choices. You now hear "Sundering Eruption was deselected to make room". In a one-card draft this is left silent, because swapping your single pick for another is what you obviously just did.

- Cube drafts needed no separate work and are covered. A cube draft is an ordinary bot or human draft with a different card pool — it uses the same pick screen, the same queue lobby and the same deck builder, all of which the mod already handles. The improvements above apply to it like any other draft.

#### Event pages (this includes Midweek Magic)

- The event page keeps up with itself. The page you land on after clicking an event is built once and then reused: revisiting an event re-activates the same screen rather than rebuilding it, and the page reconfigures itself in place — after a match it swaps through a quest bar, then the event state, then possibly a rewards panel. None of that opens or closes a panel, which is the only thing the mod was watching, so it kept describing the state the page had when you last opened it. This is the "sometimes the opening screen does not refresh" that Midweek Magic showed most often, because Midweek Magic is the event you leave and come back to repeatedly. The mod now hooks the game's own two refresh points and re-reads the screen, telling you what changed without repeating itself when nothing did. It is not a Midweek Magic fix specifically — every event page benefits, including the paid ones.

#### Paid events

- Paying an entry fee takes two presses. Only gem entries get a confirmation dialog from the game; gold and every kind of event token are charged the instant the button is clicked, with no dialog and no undo. The button often shows nothing but a bare number, with the currency conveyed by an icon a screen reader cannot see — so a single Enter on a button reading "750" could enter a paid event you had not identified. The first Enter now reads the fee back to you ("Entry fee 750 gold. Press Enter again to pay, or move away to cancel.") and the second one pays it. Gem entries are untouched: the game already asks, and that dialog is navigable.

- The physical-prize confirmation no longer sends you to a browser on Backspace. When you claim an Arena Direct prize, the game shows a popup with your registered email and country so you can check them before the prize is shipped. Its two buttons are "Contact Customer Support" and "Confirm", and because neither is marked as the cancel button the game treats the *first* one as cancel — so the universal back key would have opened a support form in a web browser. Backspace now does nothing on this popup and says so; the support button is announced as opening a web browser. Nothing is at risk either way, since the prize is claimed regardless of which button you press, but the details in that popup are worth reading rather than dismissing by reflex.

Note on testing: the Midweek Magic event page is confirmed to load properly again. The rest of this section is derived from the game's own decompiled code rather than from play — these events are expensive to enter and the maintainer cannot run them, which is precisely why they had been left uncovered until the code behind them could be read directly. Every claim above is traceable to a specific method in `docs/investigations/unsupported-events.md`. The changes are shaped so that being wrong is cheap: the entry-fee confirmation only ever *withholds* a click, the physical-prize popup change only ever *declines* to press a button, and the draft selection path calls the game's own select routine rather than second-guessing it. If you do run a Cube, Pick Two, Arena Direct or Arena Open event, a report either way is worth a lot.

### Deck builder

- The sideboard in the deck builder works. Switching the Sideboard toggle on used to leave you with nothing: the "Sideboard" header appeared, Enter on it did nothing useful, and no sideboard cards were ever reachable. The reason is that the constructed deck builder does not open a second list next to your deck — it swaps the whole deck blade over, hiding the main deck list and showing a separate sideboard list in its place. The mod's sideboard detection was written for the draft and sealed layout and looked for a differently named holder that exposes its cards through a property the constructed sideboard does not have, so it always came back empty. It now finds the real sideboard list through the deck view that owns it, and reads its cards out of the field they are actually stored in. With the toggle on, the Deck List group is replaced by a Sideboard group in the Tab cycle: Left/Right walks the cards, Up/Down reads card details, Enter removes a copy, Shift+Enter opens the card viewer, and cards you activate in the Collection group go to the sideboard.

- The Sideboard header now says how many cards are in it — "Sideboard, 4 cards". An empty sideboard is the state you are in the moment you switch the toggle on, and with no cards there was no group and therefore no feedback at all; the count means the screen answers you either way.

- The card count is announced after sideboard edits too. Adding or removing a card normally reads back the new deck total, but nothing was ever spoken while the Sideboard toggle was on. The count is read off the main deck's header, and the game only hides that header's button when it switches to the sideboard — the header itself keeps displaying the unchanged main deck total, so every sideboard edit looked like "nothing changed" and the announcement was suppressed. While the toggle is on you now hear the sideboard's own count instead. The Sideboard header line counts the same way, and both count copies rather than rows, so a card sitting at three copies counts as three.

- Ctrl+Enter on a card in the deck list or the sideboard adds one more copy, without going back to the collection. Every row in the deck blade is really two buttons — the card name removes a copy, the "4x" quantity chip next to it adds one — and only the first of the two was ever reachable, so bumping a card from two copies to three meant leaving the deck list, finding the card in the collection and coming back. Ctrl+Enter now presses the chip, which is the same control a sighted player clicks. Enter still removes a copy. The copy lands in whichever pile the blade is showing, so the same key adds to your deck with the Sideboard toggle off and to your sideboard with it on. You hear the new card count read back, the same as any other add, and "Cannot add another copy" in the cases where the game has that button switched off. On collection cards Ctrl+Enter keeps its existing meaning of fanning out the art styles.

- Turning the sideboard on no longer leaves a phantom deck list behind. When the game hides the main deck list, the mod would find the hidden list anyway and — because it assumed a hidden list meant a loading glitch — force it back on, so you were offered a Deck List group whose cards were not on screen and which was drawn on top of the sideboard. The mod now tells the two situations apart and only revives the list when it is genuinely the loading case.

### Home screen

- The Play button no longer goes missing from the Play group. Every time the home page finishes opening it runs a notification flow — the coroutine behind the season payouts, login grants, set announcements and the rest — and for as long as that flow is running the game deactivates the big Play button outright. If the mod scanned the screen in that window, and on a slow home page it usually did, the Play group came up one item short and stayed that way: the button reappearing is not a panel opening or closing, so nothing told the mod to look again. Backspacing out of the group and back in did not help either, because that is pure navigation and never rescans. The only thing that fixed it was some other navigator taking over and handing back — opening and closing the escape menu, say — which forced a fresh scan by accident. The mod now watches the button itself and rescans the moment it comes back.

### Duel

- Playable lands in hand are back in the Tab cycle. The 13 August game update made the glow on hand lands contextual — it disappears as soon as you control an untapped land — and Tab discovered hand lands only through that glow, so from turn two onward Tab skipped a land you were still allowed to play while you cycled through everything else. Tab now asks the game's own action list whether the land drop is available (the same source already used for castable spells), so a playable land always shows up in the cycle regardless of what the game chooses to glow. The same update also started highlighting your untapped battlefield lands, which Tab mirrors; that stays in as a feature — it tells you which mana sources are ready.

## v1.4.9

Compatibility with the 13 August game update, which rebuilt the Profile screen, split the play blade into two separate classes, and renamed the field behind the duel timeout counter.

Profile screen:

- The Profile screen speaks again. The update rebuilt the screen from the ground up: the player name and the avatar blurb moved into two new components, and the five cosmetic buttons — avatar, title, emote, pet, sleeve — were replaced by a shared customization panel that the game can lay out in either of two ways. Nothing the mod looked for existed any more, so it failed to read the screen and then hit an error on every check, which stopped announcements dead. The mod now reads the new components, and finds the cosmetic categories through the customization panel the screen is actually using rather than assuming one layout. Reported and diagnosed by **@patricus3** (issue #117, PR #118), who traced the freeze to the reflection lookups coming back empty and identified the two new display components and the customization panel that replaced them; reimplemented here against the live game so that all five cosmetics share one open, detect and close path, and so that the screen degrades rather than falls silent if these pieces move again.

- Backspace closes every cosmetic selector again. The method the mod used to back out of a selector was removed in the update, and selectors are no longer screen modes at all — each one is a panel that the game shows and hides on demand. Backspace now closes them the same way the game's own back button does, which also brings the cosmetic buttons back with it. This covers all five categories; previously only the emote panel had a working close path.

- Opening a cosmetic category no longer relies on its button being visible. The new layout hides the whole button row while a selector is open, so the mod asks the game to open the selector directly. If that fails, or if the panel never appears, you now hear that it could not be opened instead of being left on a screen that says nothing.

- The set collection line on the Profile screen reads its numbers again, and Enter on it opens the full Set Collection screen again. The update split the game's collection code into a new class and moved two of its inner types out to the top level, which broke both the reading and the screen detection — the Set Collection screen's position in the game's own screen list shifted by one, so the mod was watching for the pet selector instead.

- All five cosmetic panels are now opened, detected and closed by one code path. The game used to present them as two different kinds of thing and the mod followed suit, recognising three of them by matching text in the panel's internal name — so a renamed panel would have gone unnoticed. The rework gave all five a common owner, and the mod now identifies them by asking that owner directly, which is exact rather than a guess.

- If a future update moves these pieces again, the Profile screen degrades instead of going silent, and the log names what it could not find.

Play blade and duel timer:

- The Play blade is tracked again. The update split the play blade and the challenge blade into two separate classes, and removed the two switches on the home screen that the mod watched to know when either one opened — one of them no longer exists, the other became read-only. The mod now follows the play blade's own show and hide, and reads the challenge blade through the state it already shared with it, so both report opening and closing through one path instead of three.

- Timeout announcements work again. The same update renamed the field the mod reads to find out how many timeouts a player has left, so the timer patch gave up at start-up and every timeout in a duel passed silently. The mod now reads the new name and keeps the old one as a fallback.

Opening a deck from the Colour Challenge:

- The read-only deck view no longer lists two controls you cannot use from there. Its Back button is what Backspace now presses, so arrowing onto it only repeated a key that works everywhere, and the "Spieloptionen" controls behind the view belong to the screen the deck was opened from and did nothing while the deck was showing. Both are gone from that view; editable deck building still lists them, where they are real targets.

- Backspace out of a read-only deck now returns you to where you opened it. Opening the Colour Challenge deck — or any precon or starter deck — shows it in a read-only view, which has no "Fertig" button because there is nothing to confirm on a deck you cannot change. The mod looked for that button anyway, did not find it, and fell back to jumping to the home screen, so you lost the screen you came from. It now leaves through the read-only view's own Back button and only falls back to the home screen if there is no exit button at all.

- Pressing Enter on a deck no longer claims "Deck Selected" when it did something else. The same click selects the deck in the play blade but opens it read-only in the Colour Challenge, and the mod announced a selection either way. It now confirms the activation plainly and lets the screen announcement that follows say which of the two happened. The old message was also the last hardcoded English text on an activation path, so it was spoken in English regardless of your language setting.

## v1.4.8

Braille output restored:

- Braille displays show announcements again. Tolk sent every announcement to speech and braille together, and the switch to Prism unknowingly dropped the braille half — Prism separates the two, and the mod was only calling the speech function. Braille users got nothing at all from v1.4.6 on. The mod now uses Prism's combined speech-plus-braille call where the screen reader offers it, and speech plus a separate braille message otherwise, which restores exactly what Tolk did: each announcement appears on the display as a flash message until the next one replaces it.

- Critical alerts reach the braille display too. When "Critical alerts via system voice" is on, the alert is spoken by the Windows voice, which has no braille — the mod now additionally sends the alert text to your screen reader's braille display, so an alert is never audio-only. Nothing is spoken twice; the braille call makes no sound.

- The start-up log line now records braille capability. `MelonLoader\Latest.log` shows "ready — normal backend = NVDA (braille via output())" or "(no braille)", so whether braille is expected to work on a given setup is one grep away.

**Press F5 in the game to update.** This release replaces the speech library again, and unlike the
v1.4.5 to v1.4.6 step, F5 carries it: v1.4.6's updater fetches the speech library alongside the mod
and installs both together. Downloading the installer again works too, but is not needed. If you
are still on v1.4.5 or earlier, use the installer — those versions only ever update the mod file.

Silence fixed for everyone not running NVDA:

- The mod is no longer silent for anyone who is not running NVDA. This is the bug behind the "installed 1.4.6, still hear nothing" reports, and it hit every user whose screen reader was something other than NVDA, as well as anyone who started the game before their reader. The speech library picks an output by asking each one in turn whether it started up successfully, from the highest-priority reader downwards, and takes the first that says yes. Its NVDA support said yes whether or not NVDA was there: the check for a running NVDA sat behind a query that itself only works when NVDA is running, so with NVDA absent the check was skipped and start-up counted as successful. NVDA is asked first, so on a machine without it the mod adopted an output that then refused every single announcement — the log filled up with "Backend not available" while the game said nothing at all. The mod now also asks each output whether its reader is genuinely running, which is a live check the library answers correctly, and moves on to the next one when the answer is no. Anyone without a screen reader running lands on Narrator's voice or the Windows system voice, as v1.4.6 promised.

- Speech now recovers if your screen reader stops and starts again. If the reader carrying announcements disappears mid-session, the mod picks a new output and speaks the announcement that would otherwise have been the first one lost, instead of staying quiet until you restart the game. Closing NVDA and opening JAWS mid-game moves the speech across.

- Critical alerts were never affected, because they go through the system voice on a separate channel. If you ran v1.4.6 and heard the Steam overlay warning at start-up and then nothing whatsoever for the rest of the session, that was this bug exactly.

Speech library updated to Prism 0.17.3:

- The bundled speech library moves from Prism 0.16.5 to 0.17.3, which fixes the same bug at its source: its NVDA support now confirms NVDA is running before reporting that it started up. The mod keeps its own check as well. The two are independent, so speech no longer depends on either one of them being right on its own.

- The local fixes the shipped library carries were re-applied on top of the new version rather than assumed to have been adopted upstream — they have not been. That includes the one that keeps the game from crashing at start-up for users who have ZDSR, PC-Talker or BoyPC Reader installed at a version whose files do not match, which is now applied in a second place as well, covering the path the mod itself uses to start an output.

- Two smaller things came with the update. ZDSR braille output is supported where the installed ZDSR provides it, and an older ZDSR that does not provide it now loses only braille rather than failing to load at all. BoyPC Reader keeps working across a function rename in the new library that would otherwise have disabled it outright.

## v1.4.6

**Update with the installer, not with F5.** This release replaces the speech library — Tolk is gone, Prism takes its place — and the in-game F5 update in v1.4.5 only ever fetches the mod file. It would install this version without the new library, and the mod would then start up with nothing to speak through: silent, unable to say what went wrong, and unable to update itself out of it again, since F5 also lives in the part that has gone quiet. Download AccessibleArenaInstaller.exe from this release and run it instead. It puts both files in place, and it takes the old Tolk files out. From this version on, F5 carries the speech library along with it and this stops being something you have to think about.

Speech:

- Speech now goes through the Prism library instead of Tolk. Tolk reached NVDA, JAWS and Narrator; Prism reaches those plus ZDSR, PC-Talker, BoyPC Reader, Sense Reader, ZoomText, UIA and SAPI through one interface — the Asian screen readers that were the whole reason this switch sat on the wish list are now supported. Nothing about how the mod speaks changed: announcement priorities still decide what interrupts and what queues, and your screen reader's own queue still does the sequencing. The old blocker turned out not to apply — the official Prism .NET binding needs .NET 10, but the mod does not use it; it talks to Prism's C interface directly, which .NET Framework 4.7.2 handles fine.

- The mod now speaks even when no screen reader is running. Prism falls through to Narrator's voice or the Windows system voice, where Tolk simply went silent. That makes the mod usable while a screen reader is restarting, and gives a new user something to hear before they have one set up.

- New setting "Speech output" (F2). Leave it on Automatic to use whichever screen reader is running, or pick a specific output. The read-back names what is actually speaking, so choosing a reader that is not running says so instead of leaving you guessing — for example "JAWS, not available, using NVDA".

- New setting "Critical alerts via system voice", on by default. Critical alerts are spoken by the Windows voice rather than your screen reader, so your own keypresses cannot cut them short. They arrive in a second, different voice; turn the setting off (F2) if you would rather have everything in one voice. "System voice volume" sets how loud that second voice is.

- One file instead of two: `prism.dll` replaces `Tolk.dll` and `nvdaControllerClient64.dll`. Prism links its NVDA bridge in and finds the other readers' client libraries itself. Installing removes the old Tolk pair, and uninstalling removes whichever of them is present, so upgrading leaves nothing behind. The shipped build carries crash-safety fixes for users who have ZDSR, PC-Talker or BoyPC Reader installed at a version that would otherwise take the game down during startup.

- Updating to this version brings the speech library with it. Both update paths used to move the mod file alone, which was correct for every release until this one — and wrong for exactly this one, because it is the release that swaps Tolk for Prism. The installer's "update only" option deliberately skipped the speech files on the grounds that they never change, and F5 inside the game downloads the mod file and nothing else. Either would have left you with a mod that has no library to speak through: it would have started up, found nothing, and gone silent, with no way to tell you why or to be updated again from inside the game. The installer now refreshes the speech library on an update as well as a fresh install, and F5 fetches it alongside the mod, replacing it only when it actually differs from the one you have. If the library cannot be fetched, the update stops instead of finishing into silence.

- Card names with accents, umlauts or non-Latin scripts are handled explicitly on the way to the speech library. Prism rejects text that is not valid UTF-8 and drops the whole announcement when it sees any, which is a silent failure — so the encoding is now pinned down by tests rather than by luck.

Duel:

- Battlefield focus no longer slides onto a different card behind your back. Position in a row was a plain counter into a list that gets rebuilt and re-sorted left-to-right on every refresh — and pressing Enter forces exactly such a refresh. So acting on one of several identical permanents moved the ground under you: the stack split into two entries, or the game simply slid the permanents around as one tapped or stepped forward to attack, and "the third one" now meant a different creature. You could not work through five tokens by pressing Enter and arrowing along; every press meant working out where you had ended up. Focus is now pinned to the card itself rather than to its slot, and is re-found after each rebuild — including when the game merges your card back into a stack, where focus follows to the entry that now represents it. This is the same approach that has been keeping the Tab order stable. Position numbers can still shift as the board re-sorts; what changed is that the card under your focus stays the card you were on.

- Ctrl+Enter on a stacked entry now works everywhere, not just in combat. Only the declare-attackers and declare-blockers steps accept the game's stack-count badge — every other situation refuses it outright, so choosing four of your six Tentacles as targets, or tapping three of five identical creatures, meant one press per copy with a re-orientation in between. Where the badge is refused, the mod now clicks the stack's cards one after another instead: the same clicks a sighted player makes on a fanned-out stack, sent one at a time and each one accepted or refused by the game's own logic exactly as a mouse click would be. Each click waits for the game to be ready for it rather than going out on a timer — picking targets is a round trip to the server, and the game refuses every click made while one is still in flight, so clicks sent on a fixed rhythm were thrown away and only the first of them selected anything. Copies you already picked yourself are left alone instead of being un-picked. The run stops the moment the game moves on — once an effect has the number of targets it asked for, the remaining clicks are dropped rather than landing in whatever came next — and reports what actually happened ("3 of 5 clicked"). Any key press cancels a run in progress. Needs the "Battlefield stacking" setting; on a card that is not stacked, Ctrl+Enter is still just Enter.

- Stepping to the next copy after acting on one no longer hands you back a copy you already used. When you press Enter on one of several identical permanents, focus moves on to the next one — but it moved to the next card that merely shared the *name*, with no check on what state that card was in. Once a few copies were declared, that regularly meant landing back on a creature already set to attack, where the next Enter quietly took it out of combat again. Which copy is untouched is now decided by comparing states: a copy still sitting in the state the clicked card was in before you pressed Enter is one you have not used, and a copy already in the state it ended up in is one you have. When every copy is done, focus simply stays where it is instead of moving somewhere wrong.

- Selection state moved to the front of the battlefield announcement, straight after the card name. When you are picking several targets out of a wide row, whether a copy is already chosen is the one thing you are listening for, and it used to sit behind combat state, attachments and targeting — far enough back that checking it cost a full read of the line.

- Costs you pay while casting a spell — ward, and additional costs like "discard a card" — can now actually be paid. Targeting a creature with "Ward — discard a card" and answering Yes left you stuck: Tab reported nothing to choose from, Enter on a card in hand said it could not be played, and cancelling the spell was the only way out. The mod recognized "pick a card" states by the game's counted confirm button ("1 confirm"), but a cost paid mid-cast shows no such button — the game promotes Cancel to the primary button instead — and it puts no visible highlight on the cards either, so both of the ways the mod looks for a choice came up empty and Enter fell back to trying to cast the card. The mod now asks the game's own interaction logic which cards it would accept a click on, the same question a mouse click answers, so those cards are listed on Tab and a single Enter pays the cost. The instruction the game shows ("Discard a card") is read out when the payment starts, as it already was for discards that happen on resolution.

- Space during a Yes/No prompt no longer clicks a button belonging to something else. On prompts like the ward question, Space fell through to the duel's main prompt button, which at that moment was still the targeting confirm underneath the dialog — so the answer you had focused was never sent and the prompt just sat there. Space now activates the focused answer, the same as Enter, matching how it already worked for the other direct-choice prompts.

- "You may cast the exiled card" prompts can be turned down again. Chandra, Torch of Defiance's plus one exiles a card and offers it to you; if you could not pay for it, there was no way to say no. Space cast it, the spell then asked for a target you did not have, cancelling put the card back, and the offer came straight back — round and round. Two things were wrong. First, the confirm safety on these prompts was only pretending: it announced "press Space again to confirm", but the game's own keyboard handling had already taken that same press and cast the card, so the warning described a decision that was over. The mod now keeps the game out of Space for the whole visit to that prompt, so the first press really does only warn. Second, the escape hatch added in v1.2 for Tinybones-style "may cast" triggers only recognised the trap when a target had already been picked for you. On Chandra's version nothing is selected, so it did not match, and Backspace fell through to a cancel button that these prompts do not have — it did nothing at all. Backspace now covers both shapes: press it twice and the trigger is declined, which for Chandra means she deals her two damage instead. The prompt's hint (Ctrl+F1) mentions Backspace now, which it previously did not.

- The card a "you may cast" prompt is offering can now be heard. Tab in a card-selection browser walks only the cards the game will accept a click on, which is right in a library search where three cards out of eighty are legal picks — but when the exiled card turns out to be uncastable, nothing at all is legal, and the filter hid the browser's entire contents. Tab was a dead key: press after press produced silence, and the only thing that eventually happened was Tab leaving for another zone. So you were asked whether to cast a card you were never told the name of. When no card in the browser passes the filter, all of them are offered instead, and the card is read out on entry rather than waiting for a keypress. Where some cards are legal, Tab still skips the rest exactly as before.

- Targeting a player with V, Arrow Right, Enter no longer hits whatever was on the battlefield instead. Whether this worked came down to which zone you happened to be in before pressing V. The player info zone only moves focus onto a portrait; it does not take over the duel's zone ownership. So if you were last on the battlefield, the handler that runs first still believed the battlefield owned Enter, and during a targeting prompt it clicked the card you had been parked on — announcing that card as selected, which sounds exactly like a confirmation. A "choose any target" burn spell went into your own blocker; you found out when the damage resolved. Coming from your hand via Tab, that same handler stood aside and the press reached the player, which is why the shortcut looked reliable most of the time. The player info zone now holds on to Enter for as long as it has focus.

- Enter on a player who is not a legal target no longer toggles the opponent's mute. Once the press above had spent the targeting prompt, pressing V, Arrow Right, Enter again fell through to the mute switch, so a second attempt at targeting silently muted your opponent and a third unmuted them, with nothing said either way. While the game is asking for targets, Enter on a player either targets that player or says it cannot — it never reaches emotes or mute.

- Cards your opponent reveals are now spoken — "Opponent Revealed Llanowar Elves", with the rules text for up to three cards at a time. Explore, "reveal the top card of your library", and the hand peeks that some black spells cause all show the card face-up to both players, and all of them were silent: a sighted opponent-facing display appeared, sat there, and vanished again with nothing said, so a public piece of information was simply not available to you. The reveal announcement had in fact been written long ago, but it read a `CardName` field off the event that no reveal event has ever carried, so it could never produce a single word. Reveals are also not card movements — the card never leaves the library or hand, the game only shows a copy of it — so the zone-transfer machinery that announces draws, plays and deaths never saw them either. They are now read from the reveal event itself. Only the opponent's reveals are announced; your own already come through the browser you are looking at, and saying them twice would be worse than not at all. On a mass reveal, names only — a whole revealed hand with every ability text attached is not something anyone can listen through — and the "Brief opponent announcements" setting (F2) drops the rules text entirely, as it does elsewhere. Found and diagnosed by Michael Taboada (**@lilmike**, PR #113), who identified the event and the exact fields it hides the card behind; reimplemented here on the announcer's existing reflection helpers so that the second reveal event type the game sends cannot break it.

## v1.4.5

Deck builder / popups:

- Fixed Enter on "OK" (and other items) going dead in the Advanced Filters popup after changing the format dropdown. Picking a new format triggers a rescan that re-arms the mod's own Enter-blocking guard for the dropdown item, and the popup's grid navigation never released it when you moved to another item — so the mod's keyboard patch swallowed every following Enter press, including on OK, until you left the popup via the settings menu. The popup's Enter handling now uses the same recovery path as the rest of the mod (it sees presses even while the guard is armed), and logs when that recovery kicks in so it's visible in the MelonLoader log. Space already worked as an activation key here and is unchanged.

- Fixed getting permanently stuck after cancelling the "excluded card" warning while crafting. Crafting a card that isn't legal in the deck's format opens a warning dialog on top of the craft popup; cancelling the warning and then the craft popup left the mod re-announcing the already-closed warning forever — Enter on Cancel, Escape and Backspace all appeared dead, and rescans were refused, so the only way out was restarting the game. Two bugs conspired: when the warning closed, the mod pushed the craft popup onto its popup stack instead of popping the warning off (burying the closed dialog as a "live" entry), and the check that discards dead stacked popups trusted the Unity hierarchy, where the game leaves closed warning dialogs active. Popup close is now recognized as a return to the parent popup, and stacked entries are additionally validated against the game's own panel tracking. As a last-resort escape hatch, if a popup's buttons are dead because the game no longer considers it open, the second Escape/Backspace force-exits popup mode instead of looping — with diagnostic logging (popup stack contents, panel state) so any remaining edge case can be pinned down from the log.

Duel:

- Fixed Enter on a card in hand doing nothing, sometimes for a whole match, while the mod still reported the card as played. Cards were played the way a sighted player drags them: click to pick the card up, click again to drop it. The game only turns that drop into a cast when the *physical* mouse pointer sits in the upper 70% of the window — so the mod nudged the cursor to the middle of the screen once when a duel started, and everything worked as long as nobody touched the mouse afterwards. Bump the mouse into the lower third at any point (or have anything else move it) and every card play from then on silently did nothing, with no announcement, until the next duel. That is exactly what happened in issue #110, where the log shows fifteen plays reported as successful while the board never changed. Cards are now played the way the game actually gates it — hand and library cards with a double click, the command zone with a single one — which needs no drag, no mouse position and no cursor nudging at all. Thanks to @patricus3 for the report and the log.
- The mod no longer claims a card was played without checking. It now confirms against the game's own state that the card left your hand, or that the game opened something waiting on you (target selection, mana colour picker, a confirmation or a "which action?" chooser). If nothing happened — an already-used land drop, a card you can't cast right now because something is on the stack — you hear "could not play <card>" instead of silence. The message comes within half a second, and holding Enter down gives you one announcement rather than one per press.

Profile:

- Emotes can actually be equipped now. Previously the emote panel was reachable and you could press Enter on an emote, but nothing you did there ever survived leaving the panel. The emote picker is the one cosmetic selector that batches changes and only writes them when its confirm button is pressed — and that button was never in the mod's item list, so Backspace always went out through the game's plain "close" path, which drops every pending change without a word. Backspace now stands in for the confirm button and commits through the game's own save. If the game refuses the save because you're over the equip cap, you're told why and a second Backspace discards instead, so a rejected save can't leave you stuck in the panel.
- Emotes now announce whether they're equipped. The mod was checking an animator flag named "Selected" that emote tiles simply don't have, so the state was silently missing on every emote. It now reads the equipped state the game itself drives, and the fixed Classic emotes — which are permanently granted and can't be toggled — say "always equipped" instead of appearing changeable. After each toggle the game's own "Phrases 3/15" and "Stickers 2/10" counters are read out, so the equip caps are noticeable while you work rather than only when a save is refused. Thanks to Michael Taboada (@lilmike) for reporting and diagnosing this one.
- Companion variants with the same base name are told apart again in the pet list. Where the game only has one generic localized name for several variants of a pet, the variant number is appended, matching what the profile screen already did elsewhere.

- The profile's collection line finally says what it is about. It used to read as a bare percentage with no set name — not sloppiness in the game, but a dead end in its code: the profile badge is built through `SetBadge.Init()`, the parameterless overload that only grabs the animator, so the tooltip the mod was reading the set name from is never filled in, and neither is the badge's own expansion code. The line is now read from the same `SetCollectionController` the badge is fed from, and says the set name and the actual card counts: "Collection: Tarkir Dragonstorm, 187 of 286 cards, 65 percent." It also stops being ambiguous about what the percentage measures — once you own one of every card in a set, the game silently reuses the same label for playset (4-of) completion, so a set at that stage now announces "complete, playsets 412 of 1144" instead of a percentage that quietly changed meaning.

- The navigation instructions on both are tutorial messages, like everywhere else in the mod — the profile line's "Press Enter for all sets" and the set collection screen's opening "Up and down for filters…" are appended through the same gate as every other hint, so switching tutorial messages off in F2 leaves just the data. Ctrl+F1 still repeats the full screen hint on demand.

- **The whole Set Collection screen is now usable.** That percentage on the profile was never meant to be the feature — it is a button, and clicking it opens a screen sighted players have had all along: every set you can collect, each with its own completion, and for the selected set eleven separate meters (total, the four rarities, and the six colours) showing exactly how many of how many cards you own. None of it carries any text — the game draws fill bars and icons — so it was completely invisible. Press Enter on the profile's collection line to open it. It follows the same drill-down shape as the store: you land on the filters (sort order, format, and the Standard / Historic / Alchemy quick filters), Up and Down walk them, Left and Right change them, and each change tells you how many sets are left. Enter goes into the set list, where Left and Right move between sets and Up and Down read out that set's meters, plus its release date and whether it's Standard, Historic, Alchemy or Universes Beyond. A to Z jumps to a set by name. Enter on a set offers its two actions — open it in the deck builder pre-filtered, or jump to its packs in the store. Backspace steps back up a level, and back out of the screen.

## v1.4.4

Global:

- New global shortcut **Ctrl+Right Arrow** copies the current item to the clipboard. It copies whatever was last announced — the thing you're currently on — so it works on every screen: your own name and ID in the friends list (handy since the "#" and the number aren't voiced but are copied intact), a card name in the deck builder or a duel zone, a menu item, anything. It confirms with "Copied: …" (or "Nothing to copy" if nothing has been announced yet). Because it reuses the last announcement, no per-screen wiring is needed and it applies everywhere automatically.

Duel:

- New optional **priority alarm sound** (F2 → "Priority alarm sound", off by default). When you hold priority to respond to something on the stack and haven't acted yet, a soft tone repeats every 2 seconds until your first key press, so a window you're meant to respond in can't pass unnoticed while you're reading. It only arms when there is actually something on the stack, waits 4 seconds first so quick responses stay silent, and stops on any key, when you lose priority, or after 20 seconds. The tone plays through the Windows default device rather than the game's audio mixer — the game's own priority sound is silent in the shipped build. The tone itself is a placeholder and will likely change.

Rewards:

- The rewards popup (daily win, quest and mail claims) now lists what you actually won, straight away. Previously it announced a lumped-together placeholder like "275 XP, Cards" and only revealed the real items — each reward separately, with the card readable — after you pressed the claim button once. The mod was activating on an empty popup: it treated the rewards container as "content ready", but the game creates that container the moment the popup becomes visible, before it has placed a single reward in it. It now waits for the actual reward tiles and for the reveal to finish, so the first announcement is the complete one. Rewards arriving late (or a second page behind a "More" button) are picked up automatically instead of needing a keypress.
- Claiming takes one press again. The game's first claim click only flips the reward cards face-up and leaves the popup open — worth an animation if you can see it, but by then the mod has already read every reward aloud. The cards are now turned over as soon as they're announced, and if the flip doesn't take, the mod issues the closing click itself once the reveal ends. A "More" page still advances one page at a time, as it should.
- Reward names are localized. "Gold", "Gems", "Cards", "Booster Packs", "Card Sleeve", "Card Styles", "Sleeves", "Avatars", "Emotes", "Titles" and "Mastery Orbs" are read from the game's own localization, so they match what's on screen in every language rather than being spoken in English. The wording the mod adds around them ("Card 1: …", "Emote: …", "Reward 3") is translated too, as is the popup's opening line, which used to be a hardcoded "Rewards. 2 rewards." A few reward types the game has no generic wording for — XP, Deck Box, Voucher, Event Token, Event Ticket, Mythic Qualifier, Prize Wall Token, Complete Set, Pet — stay in English in the one-line summary.

## v1.4.3

Duel:

- Players can now be targeted from the Player Info Zone. While a spell or ability is targeting, pressing Enter on a player you've focused with **V** selects that player as the target — previously Enter there only opened the emote wheel (you) or toggled mute (opponent), so players could only be targeted by tabbing to their portrait. Falls back to the old emote/mute behavior when nothing is targeting.
- Drawn cards are now announced by name. A draw speaks "<card> drawn" for one card, or "<N> cards drawn" followed by the names for multiple — instead of just a count. Your draws only; opponent draws stay a count (hidden information). The pre-game opening hand and mulligan redraws stay silent here, since the Mulligan browser already lists those cards.
- The **T** shortcut now also reads the active timer, so you only need one hotkey for the full picture. On top of the turn and phase, it appends whichever player is currently on the clock and their remaining time and timeouts — e.g. "Opponent's first main phase, turn 5. Opponent timer: 1 minute 2 seconds, 1 timeout." Only the player holding priority has a running timer, so the announced owner is the one actually counting down (often you, during the opponent's turn). When no one is on a clock (for example against the AI), the timer part is omitted. The standalone **E** / **Shift+E** shortcuts for querying a specific side are unchanged.
- Zone transfers (cards changing zones — dying, being destroyed, sacrificed, exiled, milled, discarded, returned) read consistently now. Every event maps to the game's own reason, so the wording matches what actually happened — "destroyed" for a destroyed permanent, "sacrificed" for a sacrifice, "milled"/"discarded" for those, and "died" only for creatures (non-creatures and planeswalkers read "put into the graveyard" rather than being mislabeled as dying). When several cards leave for the same reason at once — a board wipe, a mass mill — they are grouped into a single counted announcement ("Opponent's 2 cards milled: …", "3 creatures died: …") split by owner, instead of a string of separate lines or a generic "N permanents left battlefield". Combat deaths are named the same way. Previously the wording was driven by mismatched reason strings that never matched the game's values, so almost everything leaving the battlefield was announced as "died" regardless of how it actually left.

Season end / rewards:

- The end-of-season screen (shown once per monthly rank reset) is now accessible through its whole sequence. It has three phases — your final rank, the rewards you earned, then your new-season placement — advanced by one action. Previously only the two rank screens read correctly: the middle "rewards" phase went silent (it never listed what you won) and the reveal surfaced as a row of unlabeled "Button" elements, so the screen was effectively a dead end. The phase is now detected from which display objects are actually active rather than the game's `_endOfSeasonDisplayState` field, which was observed stuck on the first phase for the entire sequence — so the rewards phase is enumerated like any other reward popup (pack set names, card names, currencies).
- The rewards phase now actually reads what you earned. The reveal is animated, so when you advance into it the reward tiles don't exist yet for the first fraction of a second — the earlier build scanned once at that instant, found nothing, and read only the "Season Rewards" title. It now announces "Season Rewards, revealing, please wait" and keeps watching until the reveal finishes, then re-announces with the full list (pack set names, card names, currencies), the same way a normal reward popup reads.
- One clear action to move through it: **Enter** (or **Space**) advances to the next screen, announced as "Continuing". While the game is still playing a reveal animation — during which it silently absorbs clicks — pressing Enter now says "Revealing, please wait" instead of appearing to do nothing. **Left/Right** still browse multiple reward items. **Backspace** re-reads the current screen instead of acting as a "dismiss" (the sequence can't be dismissed mid-way, and the old behavior could silently skip an unread screen). Advancing routes through the game's background-click path, so the final screen closes cleanly without pressing "Play" (which would queue a match).
- No more repetition: identical season announcements are suppressed, so re-scans after each keypress no longer re-read the same rank/placement line over and over.
- This handling was rebuilt from a real end-of-season log and should now work, but the screen only appears once a month so it hasn't been verified live yet. Extra diagnostic logging was added around phase detection to make the next occurrence easy to check — if anything still misbehaves at your next season reset, please send the MelonLoader log so it can be fixed.

What's New popup (set releases / announcements):

- The "What's New" popup now reads the actual content of each page. Previously navigating it announced only "Page 1 of 4", "Page 2 of 4", … with no text — the page title was extracted internally but only written to the log and never spoken, and the descriptions were never read at all, so the whole screen was a dead end for a screen reader. Now the current page's title and body are announced when the popup opens, are re-read whenever you move to a different page (via the page dots), and are available as a text item you can re-read with Enter. Content is read from the popup panel itself (menu chrome behind the modal is excluded) and only the visible page is read. Note: any art, or text baked into an image rather than real text, still can't be read.

Packs:

- Wildcards opened in booster packs now read as wildcards with their rarity — "Rare Wildcard", "Mythic Rare Wildcard", and so on — instead of falling back to the navbar's vault-progress text (e.g. "+99"). A wildcard tile has no card name of its own, so the name lookup used to come up empty and the on-screen vault-progress text was read in its place. The tile's group id is now checked against the game's own `CardCategory.IsWildcard`, and the rarity is read from the pack entry's `CardData.Rarity`. The label prefers the game's localized wildcard term (`MainNav/General/{Rarity}Wildcard`, translated in some languages and English in others) and falls back to English; the Packs-screen wildcard-progress readout uses the same wording for consistency. Contributed by **@lilmike** (PR #108).
- Gems from duplicate protection now read as gems. When a pack contains a card you already own the maximum copies of, the game replaces it with a gems award tile — these were reading as "Unknown card". They now announce the amount, e.g. "250 Gems". The game stores such tiles as a reward card with no group id and the awarded number tucked into the card's rules-text override, so the amount is read from there and paired with the localized "Gems" currency word (the same wording used elsewhere for gem prices).
- Pack tiles now include the game's own reveal tags — the small badges sighted players see on a freshly revealed card. There are exactly two, appended after the name and type line and read from the pack entry's already-localized tag list (so they appear in your game language — e.g. "Erste" and "Zeitversetzte Karten" in German — rather than always in English):
  - **First** (`MainNav/NewTags/First_label`) — this copy is new to your collection: you owned none of this card before opening the pack. It appears on most cards from a set you're still completing, so expect to hear it often.
  - **Bonus Sheet** (`MainNav/NewTags/BonusSheet_Label`) — the card belongs to the set's bonus/special-guests sheet (a separate sub-set of reprints), not the main set.
  Wildcards and gems tiles carry no tags, so they read exactly as before.
- Wildcard detection now uses the game's own `CardData.IsWildcard` property (which also excludes non-wildcard "boon" objects) rather than a bare group-id check, and the stale on-screen "Vault Progress" text scraping — which misread a percentage bar as a duplicate count and belonged to a display that lives elsewhere — was removed.
- The wildcard-progress bars on the pack-opening screen now read correct, meaningful numbers. The game's wildcard track is a countdown — how many more packs you must open before your next wildcard — but the earlier build scraped the visual fill bars instead, producing inconsistent and misleading output: one bar read as a fraction ("1/6") and the other as a raw fill percentage ("83%"), neither of which is the packs-remaining figure the game actually shows, and the Mythic wildcard was never mentioned at all. There are only two rings — an Uncommon ring and a shared Rare/Mythic ring — not one per rarity. Both now read as "packs to go", derived from the game's own track position (`WildcardTrack._trackPosition`, i.e. `Inventory.wcTrackPosition`) using the game's exact arithmetic: the Uncommon bar reads e.g. "Uncommon Wildcard in 5 packs", and the Rare bar reads both countdowns it tracks, e.g. "Rare Wildcard in 1 pack, Mythic Rare Wildcard in 12 packs" (so whichever number is smaller is the one coming next). The rarity terms use the game's own localized wildcard words, and the "in N packs" wording is translated into all supported languages (with correct plural forms, including the separate 2–4 form used in Russian and Polish).

Bug fixes:

- Phase stops (keys 1-0) no longer break for the rest of a match if pressed during the mulligan. The phase-stop button map is built lazily on the first press and cached for the whole scene; during the mulligan the phase timeline isn't in the scene, so that first build produced an empty map — which then stayed cached and non-null, so it never rebuilt and every later press silently did nothing for the entire duel. The build now commits to the cache only when it actually resolved at least one phase button; a build that finds no ladder (mulligan) or no buttons leaves the cache uninitialized, so the map self-heals on the next press once the phase timeline exists. Presses during the mulligan are now harmless no-ops instead of poisoning the feature.
- Filled in the missing translations for the v1.4.2 "Announce priority" strings, which had shipped only in English and German. The other ten languages no longer fall back to English for the priority announcement and its setting.
- Turn timers read again in best-of-three. The **E** / **Shift+E** timer shortcut preferred the match clock, which in Bo3 (and other timed events) runs for the whole match and counts a large 20+ minute figure — so it drowned out the per-turn rope timer and you could never hear how much time was left on the current turn. The readout now prefers whichever player's turn (rope) timer is actually running and falls back to the match clock only when no turn timer is active. The **T** shortcut, which shares this logic, benefits too. Contributed by **@lilmike** (PR #107).
- The battle pass progress tile now reports the correct current level. It read the first numeric text box on the tile, which could actually be the pending reward value — so when the next reward was a number like Gold or an ICR count, the level was announced as e.g. "2000" instead of your real level. It now reads the tile's dedicated level label (`_eppLevelLabel` on the `ObjectiveBubble`), falling back to the old circle text only when that label is missing. Contributed by **@lilmike** (PR #107).

## v1.4.2

Duel:

- New "you have priority" announcement for the moments the game otherwise only signals silently. When you gain a window to act and nothing else already told you, the mod now speaks "Du hast Priorität" / "You have priority". This targets the easy-to-miss case where the opponent casts a spell or activates an ability and you could respond with an instant, but no phase change or prompt announced it — so without a visual cue you could sit there not realizing you could act. The signal is the game's own: MTGA wraps each free-priority window in an `ActionsAvailableWorkflow` (it plays a "gain priority" sound and logs `PriorityReceived()` when that workflow applies), and that workflow is *only* the "respond or pass" state — forced decisions (choose targets, declare attackers/blockers, discard) are separate workflows that already carry their own prompts. The mod watches `GameManager.CurrentInteraction` for that workflow and announces on the rising edge. To stay helpful rather than chatty it announces only when there is something on the stack to react to — your own just-cast spell (so you can protect or chain it) or the opponent's spell/ability — read live via the existing timing-safe stack-holder count; an empty stack (after a land, at the start of your phase, or passed to you with nothing pending) stays silent. It also suppresses within ~2 s of a phase/turn change or a prompt (those already imply you can act) and debounces rapid re-fires. Fires on both your turn and the opponent's. New setting **Announce priority** (F2, on by default) turns it off.
- The opponent's command zone (Shift+W) now reads the opponent's commander as a full, live card — actual cost (including commander tax) rather than just the printed cost, with the extended-info menu (I), counters (K), and attachment/target jumps (J) all working, exactly as on any other card. Partner commanders are supported: Shift+W lists both and Left/Right walks between them. The old approach read the commander identity from `MatchManager.PlayerInfo.CommanderGrpIds`, a private property the game removed in update 2026.60 — so since the v1.4.1 hotfix the opponent command zone announced "empty" even in Brawl. It also relied on a secondary zone-event tracker that mis-tagged opponent commanders as the player's own (their `ControllerId` is 0). The zone is now sourced live from the game state, mirroring Arena's own commander-examine path: `GameManager.CurrentGameState.Opponent.CommanderIds` gives the commander instance IDs, `ViewManager.TryGetCardView` resolves each to the real card view (the same `DuelScene_CDC` object the mod drives everywhere, so the whole card pipeline works for free), and the card database is the fallback by GrpId when no live view exists. Only commanders actually in the command zone are shown — once cast, the commander correctly drops off Shift+W and is found on the battlefield. These are central, long-lived APIs, so the feature is far less fragile to future game updates than the removed private property was.
- Duel action prompts now carry the game's own instruction text when it adds context. When the highlighted prompt button is announced (e.g. on a ward cost, a "may" trigger, or a target step), the mod now appends the localized instruction the game itself shows — for example "Bezahle 2" / "Pay 2" for a ward cost, or "Choose a target" — so you hear not just the button label but what you're paying or doing and how much. The suffix is only added when it differs from the button text (no duplicate chatter) and is skipped during combat, where the phase is already announced and the changing attacker/blocker count button would otherwise repeat the instruction as noise. Deduplication still keys on the raw button text, so the extra context never adds repeats.
- Emblems in the command zone are now readable as cards (untested — well-founded but not yet verified in-game). Emblems (e.g. from planeswalker ultimates, or "The Ring") live in the command zone but have no dedicated examine widget — they are ordinary card objects (`MtgCardInstance` with `ObjectType == Emblem`). They now appear in command-zone navigation alongside the commander: **W** picks up your emblems, **Shift+W** the opponent's, each as a full navigable card (rules text via the I menu, etc.). They are read live from `MtgGameState.Command.VisibleCards`, split by controller and resolved to their card view the same way the commander is, and deduplicated against the commander so nothing is listed twice. This reuses the (confirmed-working) commander plumbing, but the emblem path itself has not been exercised in a live game, so treat it as speculative until tested with an emblem-producing card.

Bug fixes:

- Modal "choose one" cards now read each mode's specific rules text again, not just the card name. After game update 2026.60 a card's `AbilityIds` can arrive as a collection of wrapper objects/tuples (the ability id sitting on an `Id` / `Item1` member) rather than a plain `uint[]`; the extraction only recognized the plain-uint shapes and dropped the wrapped one to `null`, so the abilities couldn't be resolved and cards like split/modal "pick one" spells read as just their name with no rules text. A new `ExtractAbilityIds` helper now normalizes all three shapes (uint array, `IEnumerable<uint>`, and the wrapped-object collection), and the modal `RulesTextOverride` path was likewise loosened from `IList` to a plain `IEnumerable` so a non-`IList` backing collection no longer silently yields empty override text. Contributed by **@lilmike** (PR #105).
- Lands being played now read again. The game can fire a single `ZoneTransferUXEvent` directly rather than wrapped inside a `ZoneTransferGroup` — e.g. a land entering the battlefield — and the bare event wasn't classified, so it fell through to "ignored" and nothing was announced. The event type map now routes a lone `ZoneTransferUXEvent` through the same handler, which detects it has no `_zoneTransfers` list to unwrap and processes it directly as the individual transfer. Contributed by **@lilmike** (PR #105).
- Already-used permanents no longer appear in the Tab cycle of playable/activatable things. A planeswalker that already used a loyalty ability this turn, or a creature whose only ability is a `{T}:` ability that is now tapped, would still be offered when tabbing — pressing Enter on it then did nothing, since the game won't accept the action. The cause was in the battlefield/hand "what can I do?" supplement, which reads MTGA's own per-card interaction list (`ActionsAvailableWorkflow.GetInteractionsForId`) instead of the flaky visual highlight. That list contains both available actions (`_request.Actions`, `IsActive=true`) and disqualified ones (`_request.InactiveActions`, `IsActive=false`); a disqualified free ability still carries a playable action type and `CanAffordToCast=true`, so the supplement — which checked only those two — surfaced it. The check now also requires `GreInteraction.IsActive`, matching the game's own `HighlightUtil.GetHighlightForAction` (which produces the visual glow) and `CanClick` gate exactly. This is a strict tightening of the supplement only (the visual-highlight scan is untouched, so targeting and selection highlights are unaffected): genuinely usable cards — the ones the supplement exists to recover when their glow fails to render — are always `IsActive=true` and still appear; only unusable entries are dropped.

## v1.4.1

Fixes for game update 2026.60 (provider API changes):

- Rules/ability text reads again — `IAbilityTextProvider` was refactored (`GetAbilityTextByCardGrpIds` / `GetKeywordText`); resolve the method by name instead of "first string(uint) method".
- Card names in the deck details popup (and other grp-id name lookups) read again — `ICardTitleProvider.GetCardTitle` gained a `skinCode` param; resolve it by name + uint first arg instead of an exact signature match.

## v1.4

Deck builder:

- The "Suggest Lands" / Ländervorschlagen control now works and reads as a checkbox. It is the game's `AutoLandsToggle` — a `CustomToggle` (a `CustomButton`-backed on/off switch, not a Unity `Toggle`) that, when turned on, runs `BasicLandSuggester.SuggestLand()` to auto-fill the deck with the right basic lands. Because the prefab is styled like a pool tile and sits next to the basic-land cards, `CardDetector.IsCard` mis-detected it as a card: pressing Enter opened the card-info viewer and read info blocks instead of flipping the toggle, so nothing happened to the deck. `CardDetector` now bails out early when a `CustomToggle` is present (self or child), `UIElementClassifier` classifies a bare `CustomToggle` as a checkbox and announces its on/off state from the `Value` field, and `UIActivator` clicks the toggle's backing `CustomButton` (which flips `Value` → the game observes the change next frame and suggests lands), announcing the resulting checked/unchecked state.

Draft (human / table draft):

- The pick timer is now communicated to blind players. In human drafts the game auto-picks for you when a per-pick countdown expires; sighted players see a shrinking timer bar and "auto-select" tags appear on the cards in the last 5 seconds, but there is no sound, so a blind player had no warning before the game chose a card for them. The mod now polls the pod's live `PickSecondsRemaining` while a pack is shown and announces escalating warnings as the deadline approaches: a gentle, non-interrupting nudge at 30 seconds, an interrupting "10 seconds to pick" at 10 seconds, and an urgent "5 seconds, pick now or the game will choose" at 5 seconds. Each warning fires once per pick window and re-arms when the next pack arrives (detected by the timer jumping back up); warnings already passed at the start of a window — e.g. when rejoining a draft mid-pick — are suppressed. A new **E** key reads the remaining pick time on demand ("23 seconds to pick"), matching the duel timer key. Bot/quick drafts are untimed, so timer announcements are suppressed there and E reports "No pick timer in this draft". Read off `DraftContentController.DraftPod` (`IDraftPod`) — `DraftMode`, `PickSecondsRemaining` (live, computed from the pick deadline), and `PickSecondsTotal`; mirrors the data the game's own `DraftContentController.Coroutine_StartTimer` / `DraftTimer.UpdateTime` use.
- The table-draft "ready up" lobby (waiting for a human pod to fill) is now presented as a proper loading screen instead of a static button menu. Previously `GeneralMenuNavigator` handled it as a flat set of buttons — no pod fill count, no timer, no state — and the Cancel→Ready swap stayed unreachable until a forced rescan. `LoadingScreenNavigator` now owns it as a new `TableDraftQueue` mode (priority 65, preempting GeneralMenu at 15) and surfaces four navigable blocks via Arrow Up/Down: status (finding table → ready up → you are ready → starting), pod fill ("3 of 8 players in pod" plus "N ready"), a live timer (counting up while queueing, down while readying), and the current action button (Cancel → Ready). Space readies up, Backspace cancels, and change-only announcements fire as players join, the table forms, the ready count climbs, you confirm, and the draft starts. Data comes from the game's own update path, decompiled from `TableDraftQueueContentController`: `PodQueueNotification` (`NumInPod`/`PodCapacity`) and `DraftNotification` (`ReadyReq`/`ReadyUpdate`/`TableInfo`/`Close`, `NumReady`, `TimeoutSec`) are captured by read-only Harmony postfixes into a new `TableDraftQueueState`; the timer is read live off the controller's `TextChronometer`; the Ready button keys off the same `ReadyReq`/animator signal the game uses, so it appears without a manual rescan. All game reads are reflection in try/catch with safe fallbacks, and the prior `GeneralMenuNavigator` button-menu handling is left intact so the screen degrades gracefully if detection ever fails.
- Two human-draft detection gaps that previously required forcing a rescan (opening and closing the options menu) are now handled automatically. First, on the ready-up screen the game swaps the Cancel button for a Ready button in place without firing a panel event, so the Ready button stayed unreachable — `GeneralMenuNavigator` now polls the active button signature while only the `TableDraftQueueContentController` panel is open and rescans on change. Second, between picks the pack empties (0 cards) until other players pass the next one, and nothing polled for it — `DraftNavigator` now announces "waiting for other players" once and polls for the next pack (requiring a stable non-zero count), then force-rescans to announce the new pack automatically.

Mastery / rewards track:

- Reward tiers now read as consistent Free and Premium columns on every level (issue #104). The per-level reward array is positionally aligned — index 0 = Free, 1 = Premium, 2 = Renewal, with a `null` meaning "empty slot" (confirmed against the game's own `RewardTrackItemView.SetRewards`, which maps `rewards[i]` straight onto reward-icon slot `i`). The mod was skipping `null` entries, which collapsed the columns: on a premium-only level (no free reward) the premium reward slid into the free position and was announced as the level's reward — so a blind player without the premium pass heard a reward they couldn't claim and had no way to tell which tier it belonged to. `ExtractLevelData` now keeps every slot, labels empty ones "No reward" with their correct positional tier name, and `BuildLevelData` pads every level to the same column count so the tiers line up across the whole track. Arrow Left/Right selects a column (Free / Premium / Renewal) and that column is now preserved as you arrow Up/Down between levels (new `GoToLevel` / column-aware `AnnounceCurrentLevel`), so you can walk a single Free or Premium column top to bottom and hear "No reward" on the levels that have nothing in that slot. The column resets to Free only when entering or leaving the virtual status row. As a deliberate choice, locked-premium rewards are not flagged as "locked" — the "Premium" tier label already makes the unlock requirement clear. (The second half of the report — multi-quantity rewards like "2 packs" reading the player's level as the count — could not be reproduced; the reward count was correct in every case, including the localized names that embed their own count, so no code change was needed there.)

Duel:

- The F1 duel help menu now documents the two turn-skip shortcuts, which previously worked but were absent from the in-app help. A new entry under "General duel commands" reads "Shift plus Backspace: Pass until opponent acts, Ctrl plus Backspace: Skip turn", localized into all 12 languages. (Shift+Backspace soft-skips until the opponent acts; Ctrl+Backspace force-skips the whole turn — both already announced their on/off state when toggled.)

## v1.3

PlayBlade / Events tab:

- The Events tab is now a proper drill-down hierarchy: Tabs → Filter chips → Event tiles, parallel to how other tabs go Tabs → Folders → Decks. Filter chips ("Alle", "In Arbeit", "Neu", "Limited", "Constructed", and any format-specific chips) were previously mixed into a single 23-item flat list with the actual event tiles, sorted by screen position so they ended up between in-progress events and the rest — confusing to read and prone to misactivations (the chip would trigger a "navigate to folders list" path that had no folders, leaving the navigator stuck). Filter chips now form their own group between the tabs and the event tiles. Enter on the Events tab lands on the chip row, Enter on a chip drills into the filtered event list, Backspace climbs back up one level each press, and position restore remembers which chip and which tab the user came from. Chip detection uses the game's own `EventBladeContentView._eventTileContainer` reference: anything inside that container is a tile, anything else inside the events panel is a chip.
- Activating an event tile no longer asks the navigator to enter a non-existent folders list. The mode/queue-type code path that called `RequestFoldersEntry()` for every `PlayBladeContent` activation now skips that step for event tiles (detected via the same `_eventTileContainer` ancestry check) and lets panel detection handle the event-page transition naturally.

Duel:

- Card info readout now surfaces chosen / named-card data. Cards that record a creature type (Cavern of Souls, Engineered Plague), a color (Iona, Shield of Emeria), or a card name (Pithing Needle, Meddling Mage, Cabal Therapy) display that pick in their on-card rules text for sighted players; the mod was dropping it. Arrow Down past rules text now reads "Chosen: Wizard" and "Named card: Cabal Therapy" sourced from `MtgCardInstance.LinkedInfoText` and `LinkedInfoTitleLocIds` via the same `IGreLocProvider` path the game's own `LinkedInfoTextParser` / `LinkedInfoTitleTextParser` use, so the resolved strings match what's rendered on the card face. Contributed by **@LordLuceus** (PR #99).
- New **N** hotkey announces what's currently resolving on the stack — the topmost stack item with its rules text, in the same format the mod uses when something newly hits the stack. Workflow prompts during long combos ("Submit 0", target select, "you may discard a card") often give no clue which trigger they belong to: the auto-fired stack announcement runs once per zone update, so a prompt that opens several beats later has no spoken trace. N closes that gap on demand. Announces "Nothing on the stack" when the stack is empty. Contributed by **@LordLuceus** (PR #102).

Bug fixes:

- Surveil zone tracking was broken: the mod's `_bottomCards` list was always empty, so every card read as "keep" regardless of where the player had moved it, Tab announcements lied about the selection, and Tab → Enter on a "milled" card retried the same direction instead of toggling it back to the library (no way to deselect short of cancelling the whole browser). Root cause: `RefreshSurveilCardLists` walked `BrowserCardHolder_ViewDismiss` for the bottom zone, a holder Surveil doesn't have — Surveil keeps both zones in a single `cardHolder` with `libraryGroup` / `graveyardGroup` lists tracking the split. The refresh now reads those lists directly via the public `GetLibraryCards()` / `GetGraveyardCards()` getters on `SurveilBrowser`, matching what the game itself queries when laying out the cards. As a belt-and-braces fix the tracked lists are also updated eagerly the moment an Enter-driven move succeeds, so `DetectCardZone` is correct during the 0.2 s window before the reconciling refresh coroutine fires (this also closes the equivalent gap for Scry, where the lists were correct after the delay but stale within it). Contributed by **@LordLuceus** (PR #100).
- 0-cost cards are now announced correctly. PR #91 wired in the live cast-action cost so reducers (Warden of Evos Isle, Goblin Electromancer, etc.) would be reflected, but treated a length-0 `Action.ManaCost` as "not yet resolved" and skipped past it — falling all the way back to `PrintedCastingCost`. The result: a card discounted to 0 still read its printed cost, so a "free" cast announced as costing one mana the player would never actually pay. Empty live-action cost is now the real 0-cost signal (cost reducers brought the spell to free, or it's a Suspend/Cascade exile cast, or it's a printed-0 artifact like Memnite); `ParseManaQuantityArray` renders an empty mana-quantity array as the localized `ManaFree` ("Free" in English), short-circuiting the fallback chain. Mana-cost block is now read for printed-0-cost cards too (Memnite, Mox Amber, Ornithopter) instead of being silently omitted. Contributed by **@LordLuceus** (PR #101).
- Surveil browser no longer announces "moved to put on bottom" when you press Enter on a card. Surveil mills the chosen cards to the graveyard rather than putting them on the bottom of the library, but `GetZoneName` / `GetShortZoneName` were sharing the Scry phrasing. The bottom zone now reads as "Graveyard" for Surveil (announcements become "X moved to graveyard", "Graveyard: empty", etc.); Scry, Read Ahead, and Split keep their existing wording. Contributed by **@LordLuceus** (PR #98).
- Shift+Enter on a deck-builder card with the Craft filter on no longer auto-spends a wildcard. `TryOpenCardViewerForFocusedCard` invoked `DeckBuilderActionsHandler.OpenCardViewer` via reflection without setting `InputManager.BlockNextEnterKeyUp`, so the trailing Return KeyUp leaked to `PopupManager.HandleKeyUp` → `CardViewerController.OnEnter()` → `OnCraftClicked()`, crafting the card with no second confirmation. The plain-Enter and right-click activation paths already set the guard via `CardTileActivator` / `UIActivator`; the reflection-driven Shift+Enter path now sets it too, matching the same fix applied for the challenge-invite popup in v0.9.4.
- Lands no longer announce "Mana cost: Free" after the v1.3 0-cost-cards fix. Lands have no casting cost, so the empty-array path always rendered them as Free — useless noise that added an Arrow Down press before the player reached the type line and rules text. Suppressed specifically when `CardTypes` contains `Land`; Memnite, Mox Amber, and discounted-to-0 spells still announce "Free" because they can actually be cast. Contributed by **@LordLuceus** (PR #103).

## v1.2

Duel:

- Emote, mute, and pet interaction during a duel are now functional from the player info zone (V key). Enter on yourself opens the equipped emote wheel — read straight from `EmoteOptionsController._equippedEmoteOptions` and sent through `UIMessageHandler.TrySendEmote`, so the wheel doesn't need to be visually open. Enter on the opponent toggles per-duel mute via `OpponentDialogController.UpdateIsMuted`, mirroring the in-game mute icon. Shift+Enter on yourself opens a pet-interaction menu (Stroke, Tap, or Chest/Arm/Leg/Head depending on the pet) routed through the active `AccessoryController`. Incoming opponent emotes are announced via `UIMessageHandler.EmoteRecievedCallback`, localized through `EmoteUtils.GetFullLocKey`, and gated by your current mute state. Opponent emote announcements use High priority so they aren't drowned by Immediate-priority card reads while you're arrowing through cards.
- Pet action menu hides actions whose prefab UnityEvent has no persistent listeners. Some pets (e.g. the ONE_Skitterling mastery pet) wire hover events to nothing — surfacing "Stroke" would have announced "Streicheln ausgelöst" with no in-game effect at all. The menu now only surfaces actions wired to actually do something (Animator trigger, audio event, etc.); a pet with nothing wired announces "This pet has no interactions" instead of misleading the user with phantom options.
- Ctrl+F1 inside the player info zone reads a targeted hint (Left/Right to switch between you and the opponent, Up/Down to cycle through values, Enter for emote / mute, Shift+Enter for pet, Backspace to leave) instead of the full duel-keybindings dump.

Cosmetics:

- Per-deck cosmetic selection (avatar, pet, sleeve) is now fully accessible. Activating the deck-title button opens the deck-details popup; tiles announce the current selection ("Avatar: Standard, press Enter to change") and Enter opens the matching selector. Pet and sleeve sub-popups stack on top — pets, sleeves, and avatar busts are read with their localized names plus status (selected, default, owned, locked) instead of the unlabeled hitboxes the screen reader used to encounter. Backspace closes the active selector and returns to the deck-details tiles.
- Profile pet selector now actually applies the selection on Enter. The `PetPopUpV2` uses a two-step flow (preview, then explicit Confirm); the mod now invokes `OnConfirm` after the preview click so the chosen pet is persisted instead of dropped when the popup closes.
- Avatar selector is inline rather than a separate popup. Activating an avatar bust now triggers a silent rescan so the title and bio TMP_Text on the right side update for each preview — arrow Up reads the new bio without leaving the selector.
- Cosmetic value labels refresh after closing a sub-selector so the deck-details tile reflects the just-picked avatar / pet / sleeve.
- New popup-mode infrastructure underneath: stacked-popup support in `BaseNavigator` lets any sub-popup opening on top of an existing popup be navigated cleanly, then return to the parent popup with refreshed labels. Benefits any future flow that nests popups, not just cosmetics.
- Deck-builder card info blocks (Arrow Down) end with a "Style" line (e.g. "Style: Showcase Etched") read live from each tile — on both the deck side and the collection pool. Skin codes are read per row from the tile's own `MtgCardInstance.SkinCode` (deck tiles) or `_lastDisplayInfo.Skin` (pool tiles) rather than the deck-level skin dictionary, so two rows of the same card with different skins read distinctly. When no skin override is applied, the line falls back to the printing identity (set name + collector number, e.g. "Style: Dominaria 26") so two rows of the same card from different printings — different `GrpId`s — can be told apart by ear too.
- New `Shift+Enter` on a focused deck-builder card opens the card viewer popup, mirroring the sighted right-click. Works on collection cards, deck-list entries, sideboard, commanders, and read-only deck cards. The craft popup itself now leads with a "Style:" header so the user gets immediate confirmation of which printing they're spending wildcards on (different printings of the same card live in the inventory as separate `GrpId`s; the popup is single-style by design).
- New `Ctrl+Enter` on a focused pool card expands the title into one adjacent tile per available art-style or printing variant — invokes the game's preferred-printing expand chevron under the hood (`PagesMetaCardView.ExpandClicked()` → `PreferredPrintingState.ExpandCard` / `CollapseCard`), so the same fan-out a sighted player gets by clicking the tile's ribbon. Press again to collapse. Inside an active fan-out, each variant tile announces its differentiator up-front (e.g. "Sagenumwobener Durchgang, Showcase Etched" vs "Sagenumwobener Durchgang, Avatar TFTUR Extra 57") instead of repeating the bare name on every sibling; the announce reads `_lastDisplayInfo.ExpandedStyle` (`Expanded_First/Mid/Last` vs `Solo`/`Stacked`) so normal browsing stays quiet. Solo cards (no alternates) announce "No alternative styles available" instead of a misleading expanded/collapsed cue. `Shift+Enter` on the chosen variant then opens the craft popup for that exact (printing, skin). F1 help has a new "Deck builder card shortcuts" category covering both shortcuts; the deck-builder `Ctrl+F1` hint mentions them too.

Bug fixes:

- Generic mana in card costs is now read as "generic" instead of "colorless" (e.g. `{5}{U}{B}` → "5 generic, blue, black"). "Colorless" has a specific Magic meaning — `{C}` and the Colorless color enum still read as "colorless". Contributed by **@LordLuceus** (PR #90).
- Repeated mana symbols inside one brace pair no longer drop tokens. The game encodes pairs like `{B}{B}` as `{oBoB}`, and the regex consumed the leading `o` before tokenizing — so Spree's `+ {B}{B} —` line read as `+ Black —`. Now reads `+ Black, Black —`. Contributed by **@LordLuceus** (PR #90).
- Evoke and similar hybrid alternative costs are no longer dropped. The game encodes `{U/B}{U/B}` as `{o(U/B)o(U/B)}`, which the parser couldn't tokenize at all (parens weren't recognized) — so Deceit's "Evoke {U/B}{U/B}" line read as just "Evoke". Now reads "Evoke Blue or Black, Blue or Black". Braced-form parser fix contributed by **@LordLuceus** (PR #90); subsequently extended to bare-text and parameterized hanger sequences for parity.
- Store / offline: opening the store while disconnected no longer reads out the empty Welcome Bundle modal ("000000 Edelsteine, $X.XX, ..."). The store's confirmation modal is now ignored while its currency buttons hold placeholder values, so the real "Store-Fehler" / "Could not retrieve items" SystemMessage popup announces and is keyboard-navigable instead.
- SystemMessageView popups (offline / error / restart-required dialogs) now outrank routine confirmation modals that opened in the same frame, so the system message becomes the active panel instead of being masked.
- Pack reward popup no longer reads the previous purchase's set name. The rewards GameObject lives on Canvas - Screenspace Popups and stays active across purchases, so the pack-name cache and `_revealingWasSeen` flag survived between popups — the second pack reused the first pack's set name and a 2 s timeout fallback briefly re-activated the navigator after each claim. Per-popup state is now reset on the True→False detection transition so each purchase re-extracts pack set names cleanly.
- Translated the four 1.1 battlefield-stacking strings (`StackSelect_Unavailable`, `SettingBattlefieldStacking` + Desc, `HelpCtrlEnterStack`) into es, fr, it, ja, ko, pl, pt-BR, ru, zh-CN, zh-TW — they were English-only.
- Ctrl+F1 in a duel now reads the hint for the active sub-state (Choose X, spinner, mana color picker, declare blockers, browser) instead of always reading the full duel keybindings list.
- Phase-skip warning now also fires during Declare Blockers: pressing Space to confirm "no blocks" while you still have untapped creatures and nothing assigned warns once and requires a second press to confirm. The warning is gated to the opponent's turn — that's when the user is the defending player and can actually declare blockers — so attacking on your own turn no longer triggers a false-positive guard during the opponent's blocker step.
- Mana pool announcements now reflect the real amount when one ability taps for multiple mana of the same color. The game packs same-color mana into a single `MtgMana` entry with `Count=N` (Rofellos = one entry with `Count=3`); the parser was incrementing by 1 per entry, so a Rofellos tap announced "1 green" instead of "3 green". Now sums `MtgMana.Count` per color.
- Optional-trigger target-select prompts (Tinybones-style "may cast target" triggers) no longer trap the player. The browser presented a `SelectCardsMultiZone` scaffold with `AllowCancel.No` and a `DoneButton`-only provider dict; selecting the only valid target and then cancelling the cast looped back into the browser with a sticky selection that auto-resubmitted, with no escape reachable through the existing CancelButton path. Backspace now mirrors the Space-confirm guard: first press warns, second press deselects via per-card `SimulatePointerClick` and invokes `OnButtonCallback("DoneButton")`, which the game flips to the FailToFind face once the count drops to 0. The two guards mutually clear their warning bits on first-press so a Space-then-Backspace intent change can't leak armed state across a later same-key press.
- `SelectCardsMultiZone` browsers with `AllowCancel.No` and a disabled `DoneButton` (count below minimum, no zone tab to flip to) no longer trap the player in an Exit→Re-enter churn. `ClickConfirmButton` was setting `_pendingRescan = true` unconditionally up front; every provider/workflow path then failed to click anything, but the rescan still fired on next `Update` — re-announcing the browser entry and teleporting focus back to card 1, drowning the failure feedback. The fall-through path now clears `_pendingRescan` (no click happened, no scaffold-reuse to track), and the previously generic "No confirm button found" announcement is replaced with the already-translated "No target selected" when the provider dict reports `DoneButton` disabled — so the player hears the actionable game-state cause instead of a mod-error string.
- Card cost announcements now reflect active cost reductions instead of always reading the printed cost. With a Warden of Evos Isle on the battlefield, a second Warden in hand now reads `1 generic, blue` (matching the in-hand tile) instead of `2 generic, blue` (the printed cost). The mod now reads the live cast-action cost (`Action.ManaCost` on the per-card `Actions` list, converted via `GreClient.CardData.ManaUtilities.ConvertManaCostsToList`) — the same source MTGA's own card-tile renderer uses — and falls back to `PrintedCastingCost` when no cast action is available. Library / collection / deck-builder views (no live instance, so no actions) still read the printed cost as before. Contributed by **@LordLuceus** (PR #91).
- Stack additions now announce every new item, not just the visible top. When the opponent responds to your spell with their own (so two things land on the stack near-simultaneously — their response plus, often, one of their triggered abilities that fires off the same cost or trigger), the response cast used to go silent: the mod inspected only the top CDC, which was usually the trigger, and never spoke the response itself. The mod now tracks announced stack items by `MtgCardInstance.InstanceId` and announces every newly-added CDC on each Stack zone-count update, clearing the tracker when the stack drains.
- Deck-builder Arrow Down on the first card after a search/filter now reads the card's details instead of jumping to the next card. The post-search rescan was overriding EventSystem focus to the first overall element (e.g. the Wildcards row) instead of the restored grouped element, which deactivated CardInfoNavigator and turned the first Arrow Down into a navigation step.
- Damage assignment browser is no longer hijacked by the generic SpinnerNavigator. Both navigators were activating on `SpinnerAnimated` widgets, but SpinnerNavigator ran first and stole input — announcing blockers as `Card #483` (its battlefield-only resolver missed cards moved into the browser), reporting "Verteile 0" (no parent SpinnerGroup → max=0), and submitting via `PromptButton_Primary` instead of the browser's `DoneAction` so confirming the default lethal assignment did nothing. SpinnerNavigator now yields when an AssignDamage browser is active, letting `BrowserNavigator.AssignDamage` handle it cleanly (proper card names, total damage, lethal status, Space → DoneAction, Backspace → UndoAction).
- Mutate Yes/No prompt (e.g. Huntmaster Liger asking "mutate onto X?") no longer locks the player out. The scaffold `BrowserScaffold_YesNo_Mutate_…` was being collapsed to plain `YesNo` by `ExtractBrowserTypeFromScaffold`, losing the variant: Tab cycled only the mutation-pile cards (never reaching the Yes/No buttons), Space fell through to the duel-level `PromptButton_Primary` (the pass button — wrong target, browser stayed stuck), the entry hint announced the literal locale key `BrowserHint`, and the friendly name read "Choose yes or no" instead of "Mutate choice". `BrowserDetector` now flags the Mutate variant on `BrowserInfo`, and `BrowserNavigator` mirrors the OptionalAction flow for it: Tab cycles cards then buttons, Space routes through the provider's logical `DoneButton` (resolves to `2Button_Right` = Yes), Backspace through `CancelButton` (= No), with a proper `BrowserHint_Mutate` hint translated for all 12 locales.
- Yes/No browser prompts now read the actual question instead of just "Choose yes or no". Ancestral Recall's "Are You Sure?" popup (and any other button-only browser like Optional-action / Mutate prompts) reads `Do you want to target your opponent with Ancestral Recall? Choose yes or no` — the scaffold's subheader text is pulled via the existing `ExtractBrowserHeaderText` helper and prepended to the type label. Contributed by **@LordLuceus** (PR #93).
- Battlefield creature P/T now announces live damage as a separate piece after counters, matching how the game shows the red number next to the toughness for sighted players. A 3/3 that took 2 damage reads `3/3, 2 damage` (or with counters: `4/4, 1 +1/+1, 2 damage`); the printed/effect-modified toughness stays intact so it's clear how the value was built. Reads `MtgCardInstance.Damage` off the model — 0 when there's no live instance, so deck builder / collection / library reveals stay unaffected. Feature originally contributed by **@LordLuceus** (PR #92, as a toughness adjustment); reworked to surface damage as its own line so the announcement mirrors the game's visual layout.
- Opponent's hand (Shift+C) no longer lists cards that have left the hand. Cards the opponent has cast (their CDC lingers under the OpponentHand holder with `IsDisplayedFaceUp=true` even after moving to graveyard / exile / battlefield) used to stay in the revealed-cards list, producing a "Opponent's hand, 2 cards. … 1 of 3" mismatch where the displayed count and the navigable list disagreed and a card the opponent had already cast still appeared as if it were in their hand. The OpponentHand list now applies the same `IsRealHandCard` model-zone check the hand count already used, so list and count agree. Contributed by **@LordLuceus** (PR #95).
- Tab navigation no longer drops cards with affordable actions. MTGA's visual HotHighlight isn't reliably refreshed in transitional states — both on castable hand cards (notably immediately after a land play, where the battlefield creature's activated-ability highlight stays but the player's still-castable hand cards lose their visual cue) and on the player's own battlefield permanents with activated abilities (e.g. a creature with `{T}: do X` whose glow didn't refresh after an opposing spell resolved into the graveyard). The mod's scan only matched GameObjects whose names contained the literal substring `"HotHighlight"`, so Tab would cycle whichever item happened to still have its glow. Both hand and player-side battlefield are now supplemented with a lookup into MTGA's own `ActionsAvailableWorkflow`: the workflow tracks a `GreInteraction` per available action with a pre-computed `CanAffordToCast` bool (set when the interaction is constructed from `Action.CanAffordToCast()`), and we include any card that has a playable interaction — any `Cast*` variant (split halves, adventure, MDFC, prototype, Rooms, Omens), plain `Activate` (cycling, channel, foretell-the-card, plot-the-card, ninjutsu, on-battlefield activated abilities, planeswalker abilities), or non-payment `Special`/`SpecialTurnFaceUp` (conspire, monarch, dungeon advance, morph/manifest flip) — that the workflow itself considers affordable. Mana abilities (`ActivateMana`), land drops (`Play*`), opponent permanents, and payment subactions are filtered out so Tab still only cycles meaningful actions. No mod-side affordability heuristics — the game answers the question. Castable-hand foundation contributed by **@LordLuceus** (PR #96); subsequently widened to `Activate`/`Special` action types and extended to player-side battlefield permanents.

## v1.1

Duel:

- New optional "Battlefield stacking" setting (F2, off by default) groups identical battlefield cards into one navigable entry ("N Cardname"), mirroring the game's visual stacking. Land Summary keeps the true count. When targeting splits a stack, focus auto-advances to the next unselected copy; announcements include selection state.
- New Ctrl+Enter on a stacked card toggles the whole stack at once — assigns/removes all copies as attackers or blockers in combat, and works in any workflow that accepts stack clicks (targets, group/selection). Falls back to plain Enter for non-stacked cards.
- New J hotkey jumps between attachments and targets — cycles through attachment parent, attached children, targets, and things targeting the focused card.

Bug fixes:

- Faction-based sealed events (e.g. Strixhaven Mystical Archive Sealed) now work end-to-end. The V2 `FactionalizedEventTemplate` was previously unknown to the mod, leaving the entire event screen with no title, no event context, and an unreadable wall of faction descriptions. Now: the screen is recognized as an event page; the description splits into a generic intro plus one info block per faction (language-agnostic via shared loc keys); faction tiles announce which faction is selected and rescan on switch.
- Event-page payment buttons now include the currency name (e.g. "2000 Gems" / "2000 Gold") — the game conveys currency only via sprite icon, invisible to screen readers.
- Mastery reward levels no longer double-announce quantity (e.g. "600x 600 Gems" → "600 Gems") when the localized text already embeds the count.
- Opponent's exile (Shift+X) and command zone (Shift+W) now find their content via per-player sub-holders. Revealed opponent-hand cards and castable-from-exile cards (Plot/Foretell) are navigable under Shift+C.
- I (extended card info) shows the mana cost of castable linked faces — Adventure, Prepared Spell, Split, MDFC back, Room, Omen, Prototype.
- Browser confirm with a non-zero selection (e.g. Starfield Shepherd's library search) now actually submits when the game collapses to a single button.
- Hand size and index count only real hand cards; flashback/foretell/commander cards no longer inflate the count. Applies to C and Shift+C.
- Combat phase no longer re-announces "All Attack" as if it were an action after deselecting the last attacker.
- Deck-screen filter checkboxes labeled correctly again (no leaked search placeholder / event-pool tooltips).
- Game-loading status steps are spoken once each instead of being silenced.
- System message popups during game loading (e.g. "Arena must be restarted") are now announced.
- Friends panel reliably shows incoming/outgoing request groups when invites exist.
- Pack opening: revealing an off-screen card no longer announces its name twice (inline announcement + post-rescan label-change announcement collided).
- Spanish localization: pack type names and "Timer" label translated.
- French localization: 24 strings with double-encoded accents fixed (Land Summary, Full Control, Phase Stop, Loyalty, etc.).

Documentation:

- README translated into French, Italian, Japanese, Korean, Polish, Brazilian Portuguese, Russian, Simplified Chinese, and Traditional Chinese — joining the existing German and Spanish translations.

## v1.0.0

First stable release. Accessible Arena 1.0 makes Magic: The Gathering Arena playable end-to-end by blind users — login, tutorial, deck builder, store, duels, draft, events, mastery, and social features — through full keyboard navigation and screen reader integration.

### What 1.0 means

After just over three months of development across 44 point releases, the mod is feature-complete for its core use case: a blind user can install Accessible Arena and play Magic: The Gathering Arena independently, without sighted assistance, for the vast majority of activities. Remaining gaps and known bugs are tracked openly in [KNOWN_ISSUES.md](KNOWN_ISSUES.md).

### Changes since 0.9.4 (release candidate)

Bug fixes:

- Registration page improvements: fixes for dropdowns and input fields (tooltips read on icon-glyph buttons, hover-help password rules, localized labels from sibling Localize / TMP_Text, feedback deduplication, panel-load artifact suppression)
- Improved localisation and error messages across registration and account flows
- Fixed problems with cancelling of some browsers (SelectCards scaffolds — cancel and Space handling)
- Fixed Prepare-mechanic cards appearing in mulligans as a spurious 8th card (the attached spell CDC glued to the creature was being counted as a separate hand card)

Documentation and release process:

- README rewritten for public 1.0
- Added SECURITY.md and GitHub issue / pull request templates
- Release notes now publish SHA256 checksums for both the installer and the DLL so downloads can be verified
- Known Issues list edited for clarity (active bugs given user-facing descriptions, stale entries moved to "Not Reproducible")

### Thanks

A 1.0 release for an accessibility mod is not the work of one person. Special thanks to [blindndangerous](https://github.com/blindndangerous), who contributed as a de facto co-author — dozens of pull requests ranging from small polish fixes to full-screen accessibility work, across most of the mod's lifespan.

Deep thanks also to all the blind testers who reported bugs, validated fixes, and shaped the UX through months of feedback; to the sighted testers who helped confirm visual workflows I couldn't verify myself; and to the accessibility modding community that gave me the technical grounding, the tools, and the social space to build this project in the first place.

The full list of people who made this release possible is credited in the [README](../README.md#credits). This mod exists because of them.

## v0.9.4

### Internal
- Large-scale code refactoring round 2: split 11 oversized files into topical partial classes, introduced strongly-typed `ReflectionCache<THandles>` for all reflection-heavy services, extracted `CardTileActivator` / `ManaTextFormatter` / `WebBrowserScripts` helpers, removed significant dead code, and expanded the test suite from 105 to 150 tests. No user-visible behavior changes.

## v0.9.3

### Duel
- Fixed creature-type / choice picker browser ("bestimme einen Kreaturentyp", Patchwork Banner etc.) announcing 0 options and getting stuck on "Alle anzeigen" — a game update renamed the underlying `KeywordFilter` class to `ChoiceFilter` (with `Keyword` → `Choice` struct and matching field renames), which broke our reflection lookup
- Fixed rare case where the phase-skip warning could leave Space blocked until the turn timer expired — when our global `Input.GetKeyDown` block consumed the press before MTGA's KeyboardManager saw it, the matching KeyUp never fired, so the "waiting for release" state never cleared; now polled every frame as a safety net
- Fixed phase-skip warning also firing when confirming a browser with Space — the browser closed mid-press, so by the time the guard's hook ran the modal bypass no longer applied; guard now tracks whether a modal was active at any point during the current Space hold

### Pack Opening
- Refactored pack opening internally to read all cards from the game's data list instead of only viewport-visible cards — Open All packs now reveal all cards (e.g., 16 of 16 in an ECL pack) instead of only the ~12 that fit on screen
- Fixed booster carousel getting permanently stuck after closing an Open All pack opening — unrevealed off-screen cards left the game's animator in an invalid state, now force-revealed before dismiss

### Player Counters & Effects
- Player counters (poison, energy, experience, etc.) are now appended to life total announcements (L key and V key Life property) — e.g., "Sparky, 15 Leben, 2 Gift"
- Added new "Effects" property to the V key player info cycle — shows designations (Monarch, Speed, Day/Night, City's Blessing), player abilities (Ring levels), and dungeon state; empty rows are automatically skipped when neither player has active effects

### Counter Localization
- Named counters on cards and players now display localized names instead of English enum names — e.g., "Gift" instead of "Poison" in German, resolved via the game's client localization provider

### Friends Panel
- Friend panel section headers (Friends, Incoming, Outgoing, Blocked, Challenges) now announce their entry count — e.g., "Friends 5"

### Web Browser / Payment Methods
- Fixed each keystroke being delivered twice (and Backspace deleting two characters) when typing into web fields after the EventSystem had selected the WebBrowserObject — `PointerUIGUI`'s automatic Unity-input forwarding to CEF is now suppressed while our edit mode owns the typing path

### Challenge Invite Popup
- Friend tiles in the challenge invite popup are now navigable as Toggle elements — each friend reads their name and current invite state, Enter/Space toggles them
- Already-invited players appear under a dedicated "Eingeladen:" / "Invited:" section heading that's announced before the entries it labels, giving the list proper screen-reader structure
- Labeled the recent-challenges dropdown with a localized "Recent opponents" prefix in all 12 supported languages (was previously reading just the first name with no context)
- Fixed popup auto-closing after toggling a friend — the game's PopupManager fires the popup's OnEnter on Return KeyUp, which submitted the invite immediately; Return/KeypadEnter KeyUp is now blocked from game subscribers throughout popup mode
- EventSystem focus now follows the mod's popup navigation cursor so focus stays on the item the user is actually on, preventing side effects like input-field onEndEdit firing when Enter leaves the text field

## v0.9.2

### Auto-Update
- Added automatic version check on startup — the mod queries GitHub releases in the background and announces when a new version is available
- Added F5 shortcut to download and install updates from menu screens — downloads the new DLL, replaces it via elevated batch script, and relaunches the game
- Added "Check for updates" toggle in mod settings (F2) to disable the startup check
- F5 is only active on loading screens and menu screens to prevent accidental game closure mid-duel

### Tutorial
- Added hint when registration does not auto-advance after account confirmation
- Added mana cost explanation and creature-specific cast hints to tutorial battles
- Fixed tutorial hints firing too early — NPE events are now announced at execution time instead of enqueue time, matching on-screen presentation
- Fixed deck reward screen at end of tutorial being completely stuck — closed deck boxes were filtered out so the navigator never activated; now detects and labels them correctly
- Fixed unique new-account reward popup showing only a stale "Back to Arena" button — a timeout bug prevented the reward popup navigator from ever activating when content wasn't immediately available

### Steam Overlay
- Added Steam overlay detection and spoken warning on startup — when running under Steam with the overlay still enabled, the mod announces instructions to disable it (right-click MTGA in Steam library → Properties → uncheck "Enable Steam Overlay while in-game")
- Warning uses new Critical announcement priority that cannot be interrupted by loading screen or menu announcements
- "Change payment method" button now announces that payment methods are managed through Steam (the game's own handler is a no-op on Steam)
- Real-money purchase buttons (gems, bundles) now announce a Critical-priority warning that the Steam overlay is required for payment and not accessible to screen readers — user needs OCR or sighted assistance

### Input Fields
- Fixed Escape discarding text edits in login/registration input fields — pressing Escape now preserves your changes like Tab does, instead of reverting to the original text (fixes #59)
- Fixed login not working — Tab to the Login button was intercepted by the game's Panel.OnNext() which redirected focus back to the email field

### Color Challenge
- Fixed progress info not showing on color buttons when TutorialMessages is enabled (the default) — the role suffix (e.g. ", Schalter") appended to labels prevented matching against track summary keys

### Settings Menu
- Fixed popup navigation broken in Settings menu (e.g. Logout confirmation) — a delayed rescan was wiping popup elements, so arrow keys moved through the settings items behind the popup instead of the popup buttons
- Added the same popup-mode rescan guard to DraftNavigator to prevent the same issue during drafts

### Extended Card Info (I Menu)
- Fixed missing keyword descriptions for parameterized keywords like Cycling (Umwandlung), Plot (Aushecken), and similar cost-based keywords — these are now read with full explanations in the I menu
- Stripped card-specific mana costs from keyword headers so only the generic keyword name is announced
- Position counts in the I menu now respect the "Position counts" setting instead of always being shown

### Quest Progress (reported by patricus3, PR #75 by blindndangerous)
- Fixed dailies/weeklies not reflecting updated progress after returning from a duel — the mod was caching objective labels before the game finished its async server update, so quest counts stayed at pre-duel values until a manual rescan

### Booster Pack Types (reported by patricus3, PR #77 by blindndangerous)
- Pack type (Mythic Pack, Alchemy Pack, Bonus Pack) is now announced in the booster carousel — previously all packs just read as the set name with no way to distinguish them

### Mana Cost Display
- Added two new settings to configure mana cost announcements: "Mana cost colorless label" (says "3 colorless" vs just "3") and "Group mana colors" (says "2 White" vs "White, White") — both default to on, turning both off restores the pre-0.9.1 format

### Prize Wall (Mastery)
- Fixed purchasing Prize Wall items freezing the mod — the reward popup navigator entered an infinite detection loop when the confirmation modal opened; now excluded during active confirmation modals
- Added full confirmation modal navigation with card details, purchase buttons, and cancel option — previously only Escape worked, Enter on cancel did nothing, and no item details were shown
- Fixed currency names not announced in purchase confirmation modals — purchase buttons now read "2 spheres" or "500 Gold" instead of just the number (also fixed in Store confirmation modals)

### Store
- Fixed mastery pass purchase popup not navigable — the BattlePassPurchaseConfirmation popup activates its content panes via a delayed coroutine, so immediate element discovery found no buttons; popup mode now waits for content to load before discovering elements

### Reward Popup
- Added Pet and Token reward type handling — pets now announce their name (e.g. "Pet: Leonardo") instead of internal codenames, and draft tokens read their localized title instead of "TokenDisplayContainer"

### Booster Open
- Fixed pack-specific music stopping when opening a pack — the game's opening animation clears the hover audio state, so the mod now restores the Wwise RTPC values via AudioManager to keep the set-specific music playing while viewing cards

### Browsers
- Fixed Backspace not cancelling SelectCards ability-choice browsers (e.g. All-Cheese Pizza) — the scaffold's SingleButton ("Decline") was not matched by cancel patterns, so Backspace clicked an unrelated combat prompt instead

### Web Browser / Payment Methods
- Fixed payment method selection buttons (PayPal, card, paysafecard) not appearing — Xsolla now loads these dynamically via JavaScript after the initial page skeleton renders; added MutationObserver-based detection that re-extracts page elements when the DOM changes instead of relying on fixed-delay rescans
- Fixed potential double-activation of payment buttons — added click cooldown (1.5s for buttons/submit, 0.5s for checkboxes) that blocks Enter/Space while still allowing navigation
- Localized all screen reader announcements — role names (text field, password field, dropdown, etc.), status messages (page loaded, submitted, etc.), edit mode instructions, and the CAPTCHA warning are now fully localized instead of hardcoded English
- "Back to Arena" button now reads the actual localized game label instead of hardcoded English text
- Character-by-character reading in web form fields now uses the central character name system (announces "dot", "at", "space" etc. in the active language)

### Match End Screen
- Changed rank progress display from "wins" to "steps" to match official terminology — previously "4 of 6 wins" was confusing because a single win can advance multiple steps

### Code Cleanup
- Consolidated duplicate GameObject/GrpId code paths in ExtendedCardInfoProvider — GameObject overloads now extract GrpId and delegate to the unified GrpId-based methods, removing ~200 lines of redundant reflection and fallback logic
- Fixed redundant card data lookup in GetCardDataFromGrpIdDuelScene that re-tried the menu-scene path already attempted by every caller
- Reduced verbose diagnostic logging to DebugConfig-gated output

## v0.9.1

### Riot Ability Dialog Fix (PR #65 by blindndangerous)
- Fixed Riot ability dialog (e.g. Gruul Spellbreaker) not responding to keyboard: Space and Enter now correctly select Counter or Haste, and Tab cycles between the card preview and the two choices

### Browsers
- Direct-choice browsers (SelectGroup, ChoiceList, OptionalAction) now treat Space and Enter identically — both activate the focused option. Previously Space could fall through to unrelated duel buttons, accidentally passing the turn or accepting/declining without intent.
- MultiZone browsers (e.g. Rebound triggers) now require a double Space press to confirm — prevents accidentally declining when the browser has a single option that must be selected with Enter first

### Battlefield Selection
- Fixed Tab navigation during battlefield card selection mixing own and opponent cards — own cards are now always grouped first, and the Tab order stays stable when cards change state during selection (e.g. untapping lands with Hastige Suche / Frantic Search)

### Mailbox
- Fixed unread mail items announcing only "Neu" instead of "Neu, mail title" — the unread badge text was intercepted before the mailbox-specific title extraction could run

### London Mulligan (put cards on bottom)
- Fixed getting stuck in an infinite loop when pressing Space to submit without enough cards on the bottom pile — the mod now validates the count and announces how many more cards need to be selected
- Fixed the "Select N cards to put on bottom" instruction disappearing after a failed submit, leaving the user with no context about what to do
- The required bottom count is now read from the game's internal data instead of the mod's own mulligan counter, fixing incorrect counts when the first mulligan was free (e.g., in best-of-three or Color Challenge)

### Booster Opening
- Fixed face-down cards leaking their details when pressing Arrow Down — now shows "Hidden card, Enter to reveal" instead of the actual card info

### Combat
- Attacking creatures now announce their target when attacking a planeswalker or battle (e.g., "attacking Jace, the Mind Sculptor") — previously only showed "attacking" without indicating the target
- Fixed attacker count being wrong during attack animations (e.g., 10 token attackers reported as 4) — now uses model-based IsAttacking check instead of relying on the UI animation state

### Extended Card Info Menu (I key)
- Planeswalker loyalty costs are now screen-reader-friendly: "+1:" is read as "Plus 1:", "-3:" as "Minus 3:" (localized for all languages)
- Multi-ability cards (planeswalkers, sagas, classes) now show each ability as a separate navigable entry in the I menu, making it easy to review individual abilities with Up/Down arrows
- Class enchantment level-up costs are merged with their effect text (e.g., "2 White: Level 2. Effect text") instead of appearing as separate entries
- Cards that create tokens now show full token details (name, type, rules text, power/toughness) — useful for complex tokens like Roles that aren't self-descriptive from rules text alone
- Item order changed to: ability lines, linked card face, token info, keyword descriptions

### Position Counts
- All "X of Y" position announcements are now localized instead of hardcoded English — they use the correct format for each language (e.g., "3 von 7" in German, "3 sur 7" in French)
- Added a "Position counts" toggle in the F2 settings menu to show or hide position announcements globally
- Position counts in duels and browsers are now always spoken regardless of the setting — zone card counts, browser options, battlefield positions, and targeting info are too critical for navigation to hide
- Fixed ProfileNavigator using "/" format ("2/5") instead of "of" — now uses the same localized format as all other navigators

### Settings Menu
- Settings now show a short description explaining what they control (e.g., "Adds button roles and keyboard hints to announcements") — descriptions are read when navigating to each setting
- Added "Brief opponent spell announcements" setting — independently shorten opponent spell announcements to name and type only, mirroring the existing setting for own spells
- All setting descriptions are translated into all 12 supported languages

### Overlay / Web Browser
- Claiming mailbox rewards that open an embedded web page (e.g. TMNT promo) no longer misdetects as "What's New" with broken navigation — the overlay now delegates to the web browser accessibility system for full keyboard navigation of the page content (untested, may not work fully)

### Popups
- Home and End keys now work in popups to jump to the first or last element

### Draft
- Improved draft navigator — smoother navigation with fewer unnecessary rescans, and cards now announce how many copies you have already picked

### Deck Builder
- Fixed "Deck creation failed" popup when pressing Done or Backspace to exit the deck builder — the Done button was being activated twice (pointer click + direct method call), causing a duplicate server submission

## v0.9

### Chat
- Incoming chat messages are now announced via screen reader regardless of which screen you're on
- Fixed Tab key accidentally opening the game's chat window via the action system, which could preempt navigation and leave the user stuck in orphaned UI elements

### Navigation
- Leaving a popup now correctly restores the previous group and element position, including when inside a subgroup (e.g., returning to the exact objective after dismissing a quest exchange confirmation)

### Objectives
- Removed redundant "Fortschritt" (progress) role suffix from objective announcements — objectives already contain descriptive progress info and are inside the Progress group

### Reward Popups
- Fixed reward popup activating too early (showing only buttons with no reward info) by gating on the controller's internal reveal state instead of checking for buttons
- Pack rewards now correctly show the set name (e.g., "Lorwyns Finsternis Pack") — previously the name was lost due to the game's ToAdd queue being consumed before discovery
- Gold and Gem rewards now show the amount (e.g., "500 Gold") — previously the quantity text was skipped because the game sets it on an inactive GameObject
- Removed stale "Continue" button from navigable elements (invisible click-blocker overlay — Backspace dismisses instead)
- Fixed navigator getting stuck on a phantom reward entry after claiming, requiring Escape to exit
- Pack set names now survive scene changes that occur while the popup is still visible

### Monthly Season Rewards Popup (untested — testable in May)
- Season end rank displays (old rank, new rank) now announce title, subtitle, and per-format rank details (Constructed/Limited tier) instead of a generic "Rewards" announcement
- Navigator no longer activates until actual content is loaded, eliminating repeated "Rewards." announcements during loading delays
- Pack quantity is now included in the fallback label when set name data is unavailable (e.g., "Booster Pack x3")
- Card rewards are numbered independently (Card 1, Card 2, ...) instead of using the global reward index

### Challenge Friend Screen
- Fixed match state element not updating when opponent readies up (stayed on "Waiting for players" instead of showing "Start the Match")
- Fixed Enter and Space on virtual elements (match state, opponent status) now correctly activating the challenge button (ready/unready/start match)
- Fixed Space activating random screen elements instead of the intended action

### Duel Announcements
- Fixed counter announcements missing the counterspell name for the non-caster (e.g. opponent only heard "creature countered" instead of "creature countered by Essence Scatter") — the Instigator field on the zone transfer is null for the non-caster, now falls back to the resolving spell name from ResolutionStarted

### Phase-Skip Guard Fix (Browser Space Lockup in 2nd+ Duels)
- Fixed a bug where pressing Space inside a browser (scry, surveil, SelectCards, etc.) during main phase with untapped lands would trigger the phase-skip warning instead of confirming the browser selection — this affected all duels after the first, making friend matches appear completely broken
- Root cause: `PhaseSkipGuard.Reset()` was clearing the modal-navigator callback that tells the guard to bypass browsers. That callback is wired once at startup and must persist across duel resets.

### SelectGroup Browser Fix (untested)
- Fixed Fact or Fiction / Curator of Destinies pile selection browser: Enter and Space now correctly activate the focused pile button instead of clicking a random card or falling through to "Opponent's Turn"

### Spell and Ability Resolution Announcements
- Spells and abilities now announce their name when resolving (e.g., "Lightning Bolt resolved", "Ability Sheoldred resolved") instead of the generic "Spell resolved"
- Counter announcements now name the source counterspell (e.g., "Creature X was countered by Counterspell") (reported by patricus3, #54)
- Abilities being countered are distinguished from spells (e.g., "Ability X was countered by Y")
- Auto-resolving triggered abilities (begin-of-combat, attack triggers) now announce correctly — previously missed or announced generically
- Resolve detection is now driven by the game's ResolutionEventEndedUXEvent instead of stack timing heuristics, making it reliable for all resolution types

### Browser Card Selection
- When selecting cards from your library, graveyard, or other zones, the card name is now read first for faster scanning. Only modal choices (Warp, Adventure, MDFC faces) read rules text first, since those are options on the same card where the ability text matters most.
- Tab now jumps only to highlighted (valid target) cards when searching through a large number of cards, e.g. picking a card from your library. Arrow keys still navigate all cards, matching the rest of the duel navigation. This could be changed to fully skip non-highlighted cards based on user feedback.

### Localization Fix
- Fixed hardcoded German strings "Kommandeurmodus aktiviert" and "Deaktiviert" — now properly localized in all 12 languages (reported by patricus3, #50)

### Advanced Filters
- Added missing Colors row (White, Blue, Black, Red, Green, Colorless, MultiColor) and Mana Cost row (0-7+) — previously these filters were not navigable
- Fixed Format dropdown not being found (game uses cTMP_Dropdown, not TMP_Dropdown)
- Row changes now always start at the first item instead of preserving horizontal position, which was confusing with rows of very different lengths
- Row name is announced separately before the first item when switching rows
- Opening announcement now includes current row and item position
- Improved tutorial hint: explains grid navigation, row switching, letter jump, and Backspace to close

### Duel Tutorial Hint
- Added Ctrl+Tab hint (cycles opponent's highlighted cards only) to the duel start tutorial text across all 12 languages

### Battlefield Navigation During Browsers
- Battlefield shortcuts (B, Shift+B, A, R, etc.) now correctly show combat participants during AssignDamage and other browsers — creatures temporarily reparented to browser holders are included if their game model zone is still "Battlefield"
- Previously, combat creatures appeared missing ("empty") because they were moved out of the battlefield holder into the browser holder

### Spinner Navigator (Counter Distribution)
- Added SpinnerNavigator for spells that distribute counters across multiple creatures (e.g. Crashing Wave distributing stun counters)
- Left/Right navigates between target creatures, Up/Down adjusts counter values, Enter submits, Backspace cancels
- Zone shortcuts (B, A, C, G, etc.) release spinner focus for battlefield browsing; Tab reclaims spinner focus
- Announces card name, current value, remaining counters, and position
- ChooseXNavigator also updated with the same zone-navigation focus pattern

### Profile Screen
- Full keyboard navigation of the Profile screen: player name, avatar with biography, season, constructed/limited rank, mastery progress, set collection, and cosmetic category buttons
- Mastery block shows level, XP progress (e.g., "200/1000 XP"), and next reward description
- Set collection block shows localized set name and completion percentage
- Cosmetic sub-panels (Avatar, Title, Emote, Pet, Sleeve) navigable with Up/Down, selectable with Enter, closable with Backspace
- Avatar sub-panel includes planeswalker biography text and "available in store" hint for locked purchasable avatars
- Pet and sleeve names resolved via localization keys, tooltip data, and humanized internal IDs
- Avatar selection persists via DoneButton_OnClick (skips locked avatars)
- All profile strings localized across 12 languages

## v0.8.8

### NPE Tutorial Accessibility
- The game's built-in tutorial (Color Challenge) is now fully playable by blind users
- All mouse/drag instructions are replaced with keyboard equivalents (e.g. "drag to attack" becomes "Enter to select attacker, Space to confirm")
- Contextual hints appear at key moments: first combat, first blocking, targeting, enchanting, discarding, and combat tricks
- Suggested cards (Sparky highlights) are announced by name so players know which card the tutorial expects
- Error messages (invalid target, can't afford spell) are always read aloud
- Tutorial reward screens navigate with Left/Right for cards, Enter to claim
- All hints localized across 12 languages

### Booster Chamber
- Pack carousel navigation now triggers a menu rescan so contextual buttons (e.g. "Open All" when you have multiple of the same pack) appear in arrow navigation (suggested by blindndangerous and patricus3, #47)

### Popup Accessibility
- Fixed banned card popup (and similar popups with subtitle elements) missing ban heading, explanation, and playability info — "Subtitle" containers were incorrectly matched as title containers
- Popup title and header texts are now navigable as text blocks instead of only appearing in the opening announcement

### Combat
- Fixed attacker declaration announcing 0/0 power/toughness instead of correct values (e.g. 1/1) — model properties are StringBackedInt, not plain int
- Suppressed summoning sickness announcement during declare blockers phase to reduce spam — it doesn't affect blocking
- Fixed combat button text ("All Attack") being announced unprompted when entering declare attackers/blockers — now only announced after the player presses Space

## v0.8.7

### Popup Detection
- Fixed transient popup with placeholder content ("000000", "$X.XX") being announced when opening the Store — scene initialization popups are now suppressed until the content panel finishes loading

### Reward Popup
- Mastery Orbs and other previously unrecognized reward types now display their name and quantity instead of a generic "Reward 1" label

### Manual Trigger and Card Ordering
- New OrderCards/TriggerOrderCards browser support for reordering cards and triggers
- Pick up a card with Enter, navigate with Left/Right, place with Enter or Space, cancel with Backspace
- Works for library card ordering (e.g. after Brainstorm) and simultaneous trigger ordering
- Per-browser tutorial hint explains the pick-up-and-place workflow

### Performance Improvements
- Removed redundant diagnostic logging, reducing log volume by ~36%
- Skipped unnecessary DeckCardProvider lookups in duel scene
- Removed library diagnostic logging for cleaner logs

### Zone Navigation
- Graveyard zones (yours and opponent's) now show newest card first (left), matching hand and battlefield ordering

### Browser Fixes
- SelectCards browsers with 2-button scaffold layout (e.g. choosing among multiple counterspells) now confirm via workflow reflection instead of falling through to the wrong button
- OrderCards/TriggerOrderCards browsers no longer have scaffold buttons steal focus when navigating with arrow keys
- Fixed opponent command zone sometimes showing wrong commander or stale data
- Fixed opponent command zone (Shift+W) always empty — commander GrpIds are now read from MatchManager at match start

### Brawl Commander Cards in Deck Builder
- Commander and companion cards are now correctly displayed in the deck list with a "Commander:" or "Companion:" prefix
- Full card info navigation (Arrow Up/Down) works on commander cards: type line, mana cost, power/toughness, rules text, etc.
- Commander cards no longer appear as unlabeled duplicate entries
- Activating the commander empty slot correctly toggles the Commanders filter without accidentally toggling it off
- Removing a commander card from the slot re-activates the empty slot for selecting a new commander
- Collection view now refreshes immediately after toggling commander mode (no longer requires a page change)

### Game Log (O key)
- New modal game log accessible via the O key during duels
- Records all duel-relevant announcements (turns, phases, life changes, damage, spells, zone transfers, combat)
- Navigate with Up/Down arrows (newest first), Home/End to jump, O/Backspace/Escape to close
- History clears automatically when a new duel starts
- Added to help menu (F1) under Card Details section

### Battlefield Announcement Polish (initial PR by blindndangerous, PR #40)
- Phase announcements now prefix with "Your" or "Opponent's" based on whose turn it is (e.g. "Your First main phase", "Opponent's Declare Attackers")
- Non-creature rows now include the primary card type in announcements (Artifact, Enchantment, Planeswalker, Battle), localized via Strings keys
- "Blocked by" text now includes blocker power/toughness (e.g. "blocked by Spider 2/1")
- Multi-blocker grammar fixed: "A" (1 blocker), "A and B" (2), "A, B, and C" (3+) with localized conjunctions
- Mixed land summary now says "X untapped, Y tapped" instead of only showing untapped count
- Row switching (Shift+Up/Down) announces the row name directly, gated behind VerboseAnnouncements setting
- `AnnounceCurrentCard` now announces "[row] is empty" as a fallback instead of silently returning
- All 12 locale files updated with new keys for card types, blocker grammar, phase ownership, and land summary

### Ctrl+F1: Tutorial Hint Hotkey (contributed by blindndangerous)
- New global shortcut Ctrl+F1 announces the tutorial hint for the current screen at any time
- Works regardless of the TutorialMessages setting (always available as an on-demand reminder)
- Each navigator provides its own context-specific hint (e.g. duel keybindings, draft controls, sideboard shortcuts)
- Refactored all navigators to use the consistent WithHint pattern for hint display on activation
- Deck builder screen includes its own hint: "Tab to switch between filters, cards and deck info"
- Ctrl+F1 during a browser (Scry, Surveil, etc.) now announces the browser-specific hint instead of the general duel hint
- Added to help menu (F1)

### Feat: Ranked match end screen shows win progress and rank changes
- Match end screen now announces win progress: "Constructed-Rang: Platin Stufe 2, 4 von 6 Siegen" (4 of 6 wins)
- Rank promotions announced: "Aufgestiegen! Gold Stufe 1" (Rank up!)
- Rank demotions announced: "Abgestiegen. Silber Stufe 3" (Rank down.)
- Mythic rank shows percentile or leaderboard placement from the game's display
- Reads RankDisplay component data (RankProgress, pip counts, RankUp flag) via reflection
- All 12 locale files updated with rank progress strings

### Fix: Backspace now cancels workflow browsers (ability activation prompts)
- Pressing Backspace in a workflow browser (e.g. "Activate ability" prompt on Evolving Wilds) now properly cancels the action
- Previously, Backspace clicked the wrong button (duel-level PromptButton_Secondary) which left the ConfirmWidget UI stuck
- New reflection-based cancel finds the ConfirmWidget and calls Cancel() directly, with fallback to workflow variant cancellation and request undo

### Fix: Rate Game survey popup is now fully accessible
- The post-match survey popup (GameEndSurveyPopup) now presents interactive Good/Bad/Skip buttons
- Polls for UI activation after animator intro, then announces the survey question and navigable buttons
- Up/Down to navigate, Enter to rate or skip, Backspace to dismiss
- Button labels are localized (Good/Bad buttons have no game text — they're emoji faces)

### Fix: Modal ability options now announce rules text instead of just the card name
- Triggered abilities with multiple choices (e.g. Warden of the Cycle's morbid "gain 2 life" / "lose 1 life, draw a card") now read the option text
- Previously, the SelectCards browser only announced the parent card name for each option
- Fixed RulesTextOverride extraction to try all source GrpIds as card context for ability text resolution

### Fix: Deck screens fully localized
- Deck manager buttons (Import, Export, Clone, Delete, Edit, Favorite) now use the game's own localization keys instead of hardcoded English labels
- Deck action cycle (Rename, Edit, Details, Clone, Export, Delete, Favorite) fully localized — game keys where available, mod lang files for Rename and Details
- "New Deck" button uses game localization key with mod lang file fallback
- Sideboard toggle in deck builder now reads from the game's Localize component
- Added `AttachedAction.Id` field to separate stable matching IDs from localized display labels
- `ResolveLocKey()` made public for use across mod components

### Fix: Navigation arrows (Next/Previous) no longer appear in navigable element list
- Standalone navigation arrows are now classified as non-navigable, removing them from Tab navigation across all screens
- Page buttons in the deck builder remain accessible via PageUp/PageDown as before

### Fix: Recently Played tab lists most recent first again
- Restored reverse sort order for Recently Played decks that was accidentally removed during deck submenu polish

### Feat: Per-browser-type tutorial hints
- Each browser type now has its own specific Ctrl+F1 hint instead of one generic hint for all browsers
- 16 browser-specific hints: Scry, Surveil, ReadAhead, London Mulligan, Mulligan, SelectCards, SelectCardsMultiZone, SelectGroup, SplitCards, AssignDamage, KeywordSelection, RepeatSelection, Workflow, SelectMana, Informational, SelectNCounters
- Browser entry announcements now append the correct browser-specific hint (e.g. mulligan says "Space to keep hand, Backspace to mulligan" instead of "Tab to navigate, Enter to select")
- Removed embedded hints from format strings (KeywordSelection, RepeatSelection, SelectForBottom) — hints are now appended externally via WithHint pattern
- All 16 hints translated in all 12 languages

### Feat: Browser entry hints respect TutorialMessages setting (PR #35)
- When TutorialMessages is off, browser entry says only the zone/card count without "Tab to navigate, Enter to select" appended
- Applies to Scry, Surveil, Mulligan, and all generic browser types
- Default (TutorialMessages on) behavior unchanged

### Objective readability improvements (reported by blindndangerous, PRs #45, #46)
- Daily and Weekly objectives now include the task description alongside progress and reward
- Empty quest slot (timer) now reads the game's localized "waiting for quest" text and explanatory tooltip instead of a hardcoded English "Bonus Timer"
- All objective type labels (Achievement, Daily, Weekly, Battle Pass Level) now use localized strings instead of hardcoded English
- "wins" and "gold" suffixes in Daily/Weekly/Quest objectives now use localized strings
- Quest rewards now use the game's localized reward text (handles gold, gems, packs, etc.) via ObjectiveBubble popup data
- Added localized objective keys to all 12 locale files

### Fix: Chat panel not closable (contributed by blindndangerous, PR #46)
- Chat window is now found anywhere in the social panel hierarchy, fixing cases where Backspace failed to close it

### Clean up group announcements
- Groups now announce just their name (e.g. "Play") instead of name with item count ("Play, 3 items")
- Screen activation no longer announces group count ("6 groups") or total item count
- Detailed group/item counts are still logged for debugging

## v0.8.6

### Timer Announcements
- E key: Announce your match timer and timeout count
- Shift+E: Announce opponent's match timer and timeout count
- Automatic "Low time" / "Opponent low time" when the rope appears (event-driven via LowTimeWarning)
- Automatic "Timeout used. X remaining" when a timeout fires (event-driven via Harmony patch)
- Timer reads from MtgTimer game model instead of UI text (accurate, no false 0:00 readings)
- Falls back to turn (rope) timer in formats without a match clock (Brawl, casual)

### Best of 3 (Bo3) Support
- New sideboard navigator for editing your deck between games (C = card pool, D = deck, Enter = move card, Space = submit)
- Match info zone (Tab to Info) reads intro text, match score, timer, and card counts
- Card info blocks (Up/Down) now work on deck list cards in the sideboard

### Duel Start and Mulligan
- Player matchup announced at duel start (e.g. "blindndangerous vs Opponent123")
- Opening hand listed during mulligan (e.g. "Hand: Plains, Plains, Optimistic Scavenger, ...")
- Duplicate cards grouped in hand summary (e.g. "3x Plains")
- Duel start announcement shortened to just "Duel started" — hand overview comes from the mulligan screen, full keybindings reference remains on F1

### Phase-Skip Warning
- Pressing Space in a main phase with untapped lands now warns before passing priority
- Press Space again to confirm, or cast a spell to dismiss
- Suppressed during full control mode and inside browsers/chooseX

### Settings
- New toggle: "Warn before passing with mana available" (F2 settings, default: on)
- Quick menu when opening settings via Escape (Concede, Leave Game, Options)
- Logout moved from quick menu into the Options submenu
- Toggles now announce On/Off instead of checked/unchecked
- Dropdown value announced after closing
- Account screen added to settings navigator
- Link buttons (Privacy, Report a Bug, etc.) now activate correctly
- Static text blocks (explanatory paragraphs) now readable in settings panels

### Navigation
- Hold-to-repeat for arrow keys across all navigators (0.5s delay, then 10Hz)
- Recently Played deck selection now correctly starts the game
- Deck sub-actions (Rename/Edit/Delete) no longer appear on Recently Played tab
- Most recent deck on Recently Played tab now shows event/mode name like the other entries
- Recently Played decks now listed most recent first instead of oldest first

### Deck Submenu Improvements (contributed by blindndangerous)
- Rename: enters edit mode with instructions, Enter confirms and announces new name
- Favorite: announces "Added to favorites" or "Removed from favorites"
- Clone: announces "Deck cloned. Re-enter decks to see it."
- Action index resets after use so focus returns to the deck
- Entering My Decks / Starter Decks folder now announces the first deck
- Folder restore after rescan lands on the correct folder instead of the first match
- Backspace no longer loops in DeckManager folder groups
- Input field arrow navigation fixed across all input fields (login, search, deck rename)

### Duel Fixes
- Pressing L multiple times now always re-announces life totals
- Duplicate graveyard announcement removed (only the specific card name is read)
- Space in browsers no longer accidentally opens the settings menu
- Non-creature cards no longer show 0/0 power/toughness in card info
- Zone/row shortcuts (C, B, G, X, S, W and Shift variants) now always re-announce when pressed again

### Loading Screen
- Loading screen no longer repeats the same status message
- Intermediate loading steps suppressed — only "Loading" announced once
- Matchmaking screen ("Suche nach Gegner") announced once instead of 4 times during scene transitions

## v0.8.5

### Fix: Stale browser announcement after confirming modal spell mode
- After selecting a mode in a multi-option browser (e.g. Phantom Interference), the selection prompt was re-announced before the next game step (auto-pay)
- The browser scaffold lingered for a few frames after confirm, causing a spurious rescan

### Improved: Battlefield card selection in multi-select situations
- Enter now toggles selection on battlefield cards navigated via Tab (e.g. untap lands from Frantic Search)
- Selection count announcement distinguishes multi-select from single-target: multi-select shows "1 of 3 selected", single-target just says "selected"
- Fixed wrong "0 of 1 selected" announcement for single-target abilities like Eluge's flood counter

### Improved: Color Challenge labels show match type breakdown
- Color button labels now include AI/PvP match counts (e.g. "White, 0 of 5 nodes unlocked, 3 AI, 2 PvP")

### Fix: Hopefully fixed auto-advancing dropdowns in registration
- Extended post-dropdown Submit block from 3 frames (~50ms) to 500ms to cover the game's delayed form-advance

### Fix: Deck selection in challenge friend screen
- Pressing Enter on the deck name now correctly opens the deck selector instead of announcing "Deck Selected"
- Entering folders in the deck selector works reliably (no longer snaps back to the folder list)
- Simplified internal auto-entry logic: a single flag now prevents position restore from overriding any pending navigation

### New: Accessible achievements screen (thanks to blindndangerous)
- Achievements now use multi-level drill-down navigation: set tabs, achievement groups, individual achievements
- Group descriptions and completion status are read aloud
- Track, untrack, and claim achievements with Enter/Space sub-actions
- All achievement strings translated in all supported languages
- Note: any bugs are mine (frostbane) — I adapted the original design to match the mod's navigation patterns

### Fix: Play blade navigation when opened from a home screen objective
- When pressing Enter on a tracked Sparked-Rank achievement (Progress > Objectives), the Play blade now navigates correctly, matching the behavior of Play > Play
- Backspace now correctly closes the blade and returns to the objectives screen

### New: Spell cancel detection and cast type prefixes
- Cancelling a spell (e.g. during mana payment) now announces "Spell cancelled" instead of false "Spell resolved"
- Cast announcements now include type prefixes (Adventure, MDFC, Split, Disturb, Prototype, Room, Omen, Land)
- Backspace now clicks Undo/Cancel buttons during mana payment
- Mana sprite tags in prompts and buttons are parsed into readable names

### Fix: Backspace undo during mana payment
- Backspace now properly undoes mana tapping and cancels when you try to cast a spell without enough mana

### Improved: Backspace as universal cancel in duels
- Backspace now cancels more situations and acts as a safe cancel button
- Only moments where you can truly act require skip confirmation with Space
- Behavior may be adjusted depending on user feedback

### New: Skip turn shortcuts (Shift+Backspace / Ctrl+Backspace)
- Shift+Backspace: Pass until next opponent action you can react to (soft skip)
- Ctrl+Backspace: Skip the entire turn regardless of what the opponent does (force skip)
- Both are toggles — press again to cancel and regain priority
- Escalating Backspace behavior: Backspace (cancel) → Shift+Backspace (pass) → Ctrl+Backspace (skip turn)

### Fix: Focus guard for Steam overlay
- Mod input processing is now paused when the game loses focus (Steam overlay, Alt+Tab, etc.) to prevent state corruption

### Fix: German locale wildcards translation
- "Joker" corrected to "Wildcards" in German locale

## v0.8.4

### New: Letter navigation in menus
- Press A-Z to jump to the first menu item starting with that letter
- Repeat the same letter to cycle through matches (e.g., S, S to go from "Store" to "Settings")
- Type multiple letters quickly to build a prefix (e.g., "ST" finds "Store")
- Works in grouped navigation (searches group names or items within group) and Advanced Filters (searches within current row)
- Disabled in duels where letters are zone shortcuts
- WASD keys no longer act as arrow-key alternatives in menus (freed up for letter navigation)

### Improved: Duel performance
- Various performance improvements for battlefield navigation, combat scanning, and card state lookups during duels

### Fix: Card info navigation at zone boundaries
- Arrow Down now correctly reads card detail blocks after hitting end or beginning of a row, instead of re-reading the card name

### Improved: Advanced Filters set selection
- Advanced Filters now has a separate Sets row for navigating and toggling individual set filters
- Changing the format dropdown (e.g. Standard to Historic) automatically rescans the set list

### Fix: Play Blade backspace navigation
- Leaving a deck folder with Backspace no longer re-announces the entire screen and jumps to the first element
- Position is now correctly restored to the folder you exited from

## v0.8.3

### Fix: Friends panel and invite popup closing
- F4 now correctly closes the friends panel (was silently failing due to wrong method name)
- Backspace now closes the friends panel via SocialUI.Minimize()
- F4 works during popups (e.g., can close friends panel while invite popup is open)
- InviteFriendPopup now closes on Backspace via FriendInvitePanel.Close()
- Removed non-functional send button from invite popup; press Enter in the input field to send requests

### Improved: Challenging friends now fully functional
- Diverse issues fixed and challenge screen cleaned up
- Backspace now reliably closes the invite popup via dismiss overlay detection (game's own close mechanism)
- Cancelling the "leave challenge?" confirmation no longer breaks challenge navigation state
- After cancelling leave, user is automatically re-entered into the challenge group
- Dismiss overlay detection now finds CustomButton-based overlays (not just standard Unity Buttons)

### Experimental: Chat support
- Allows sending chat messages to friends
- Tab to switch between conversations
- This is an early implementation and will need improvements — may break in some situations

### Fix: Spell cast and resolved announcements now in correct order
- Previously, "Spell resolved" could be announced before "Cast [card name]" when the opponent auto-passes
- Both announcements now use the same frame delay, ensuring cast is always announced first

### Fix: Vehicles now show power and toughness
- Vehicle cards (e.g., Gleiter der Reisenden, Ortungsrad-Kundschafter) now display power/toughness in card info blocks
- Previously, P/T extraction was limited to creatures only — vehicles were skipped even though they have P/T on the card model

### Fix: Decorative 3D reward popups no longer lock mod
- 3D reward animations (spinning coin/XP previews) on objective screens were being tracked as real popups, blocking popup detection and causing navigation lockout
- Decorative panels are now excluded at every level: panel tracking, popup mode, and overlay filtering

### New: Challenge Tiles in Friends Panel
- Incoming challenge requests now appear in a "Challenges" group when browsing the friends panel
- Active challenges (ones you created) also appear in the same group
- Navigate challenge entries with Up/Down, cycle actions with Left/Right
- Incoming challenge actions: Accept, Decline, Block, Add Friend
- Active challenge action: Open (reopens the challenge screen)
- Challenge section force-opens and tiles are created via UpdateChallengeList on panel scan
- Localized group name and action labels for all 12 languages

## v0.8.2

### New: Brawl Commander Deck Building
- Commander empty slot button now activates correctly — filters collection to show only valid commanders
- Select a legendary creature or planeswalker from the filtered collection to set it as commander

### New: Color Challenge node info blocks
- When on the Color Challenge screen, challenge node info is now accessible via Up/Down navigation
- Each objective node (I through V) shows its status (Completed, Current, Available, Locked)
- Shows match type for each node (PvP Match or AI Match)
- Shows reward text from the game's data model when available (e.g., gold, wildcards, card styles)
- Indicates when a node includes a deck upgrade (new cards added)
- Reward popup text (title and description) is included when the bubble popup is visible
- Falls back to track-level summary (e.g., "3 of 5 nodes unlocked") when node display is not active
- Info blocks refresh automatically when switching between colors
- Filters out developer placeholder text in reward descriptions
- Reads directly from the game's CampaignGraphTrackModule, objective bubbles, and strategy node data

### New: Extended Tutorial Tips in Help Menu
- Added "Tips for new users" category to F1 Help Menu with 7 entries
- Covers Space/Backspace usage, combat blocking workflow, extended card info (I key), mana color picker, command zone shortcuts, full control and phase stops
- Added to all 12 locale files

### New: Fact or Fiction (Split/SelectGroup) Browser
- Added accessible browser for Fact or Fiction and similar card divider effects
- Zone-based navigation with card ownership tracking

### New: Home Screen NavToken and Objective Labels
- NavToken elements (Jump In/Draft tokens) now read token count and description
- Achievement objectives read name and progress (e.g. "Achievement: A Party of None, 0/1")
- Timer objectives read as "Bonus Timer" instead of raw element name
- Unknown objective types fall back to scanning all text children

### New: Color Challenge Button Labels
- Color buttons now show track progress on their labels

### Fixed: Auto-Craft on Deck List
- Fixed auto-craft triggering incorrectly on deck list card activation with Craft filter enabled

### Fixed: Help Menu F4 Friends Panel
- F4 now shows Friends panel, command zone moved to zones section

### Fixed: Color Challenge Backspace Navigation
- Backspace now re-expands the color list when a color is selected (blade collapsed)
- Backspace from the color list (blade expanded) still navigates Home
- Previously Backspace always went Home regardless of blade state

### Fixed: Jump In Packet Order
- Packet tiles in Jump In now navigate in consistent top-to-bottom, left-to-right grid order
- Root cause: child elements inside each packet tile had offset positions causing chaotic sort
- Fix: sort uses the parent `JumpStartPacket` tile's position instead of the child element's position

### Fixed: New Deck Button Always Visible
- Removed automatic folder collapsing on Backspace exit — deck folders now stay open
- New Deck button is no longer hidden when the "My Decks" folder was collapsed

### Fixed: Input Field Behavior in Web Browser
- Tab between text fields now auto-enters edit mode, matching standard form navigation
- Backspace in a text field no longer exits the browser

### Fixed: Dismiss Button and Redundant Announcements
- Hidden Dismiss button from navigation, suppressed redundant announcements

### Fixed: Multi-Zone Browser Confirm
- SelectCardsMultiZone browser now recognizes SingleButton for confirm action

### Fixed: Pack Openings
- Fixed card names, navigation order, and card details during booster pack opening

### Translations: Added Missing Translations
- Translated all remaining English fallback keys across all 11 languages (349 translations)
- Covers help tips, Color Challenge strings, SelectGroup (Fact or Fiction pile choice) strings, screen names, and UI labels

## v0.8.1

### New: Local Release Script
- Added `installer/release.ps1` for one-command releases (builds, tags, publishes to GitHub)
- GitHub Actions workflow no longer works since game DLLs are not in the repository
- Release script reads version from `Directory.Build.props`, extracts changelog notes, and creates GitHub release via `gh` CLI

### Improved: Full Localization Sync
- All 11 non-English locale files synced with English (missing keys added, untranslated strings translated)
- Fixed encoding corruption in zh-CN, ja, ko locale files
- Localized hardcoded deck status strings (missing cards, invalid deck, unavailable, etc.)
- Updated DuelKeybindingsHint across all languages to match current keybindings

## v0.8

### Massive Internal Refactoring
- Major codebase cleanup and restructuring for long-term maintainability

### New: Store Pack Selection by Set
- Navigate between sets in the Store Packs tab with arrow keys (48 sets)
- Set name announced on selection change with item count

### New: Localized Set Names
- Set names in store pack selection now use the game's localization system instead of 3-letter codes
- Dynamically resolves via `Languages.ActiveLocProvider.GetLocalizedText("General/Sets/" + setCode)`
- Works in all languages the game supports, automatically covers new sets

### New: Localized Pack Names in Reward Popups
- Reward popups now announce pack set names (e.g., "Lorwyns Finsternis Pack") instead of generic "Booster Pack"
- Reads pack data from ContentControllerRewards before the game consumes it
- Converts CollationId to set code via CollationMapping enum, then resolves localized name

### Improved: Pack Opening Experience
- Pack openings now closely match the sighted experience of revealing cards one by one
- Animation auto-skipped for accessibility, all cards spawn face-down for manual reveal
- Cards ordered commons-first, rare/mythic last for natural dramaturgy
- I key works during pack openings for extended card info

### New: X-Spell Support (ChooseXNavigator)
- X-cost spells, "choose any amount", and die roll prompts are now fully accessible
- Detects the `View_ChooseXInterface` popup automatically during gameplay
- Up/Down adjusts value by 1, PageUp/PageDown by 5, Enter/Space confirms, Backspace cancels
- Announces current value, min/max limits, and confirmation

### New: Creature Type Selection Browser
- KeywordSelection browser (creature type picker) is now navigable
- Reads all available keywords from the game's data layer, bypassing InfiniteScroll virtualization
- Tab/Left/Right navigate keywords, Enter toggles selection, Space confirms
- Home/End jump to first/last keyword
- Show All button expands to full creature type list

### Bug Fixes
- Fixed pack openings showing 0 cards after detection rewrite
- Fixed reward popups not closing
- Fixed card count not announced when adding or removing cards in deck builder
- Fixed various dropdown navigation issues

## v0.7.4-dev

### Fix: Wrong Card Played After Tab Then Arrow Navigation
- Pressing Enter after Tab → Left/Right played the card from the Tab highlight, not the one the user arrow-navigated to
- Root cause: Arrow navigation in ZoneNavigator didn't reclaim zone ownership from HotHighlightNavigator, so Enter activated its stale index
- Fix: ZoneNavigator reclaims ownership on Left/Right/Home/End, letting it handle Enter with the correct card
- Files: ZoneNavigator.cs

### Fix: Friend Select Dropdown in Invite Opponent Popup
- Friend-picker dropdown in the invite opponent popup now works correctly
- Was misidentified because it is a sibling of the input field (not a child) with `value=-1` and empty caption
- `GetDropdownDisplayValue` fallback reads `options[0].text` when caption is empty and value is -1
- Single-item dropdown (one friend online) handles arrow keys gracefully: consumed and re-announced instead of going silent
- Focus re-set on dropdown before Enter selection to ensure correct click target
- Files: BaseNavigator.cs, DropdownStateManager.cs

### Fix: Deck Count Not Announced on No-Op Card Activation
- Pressing Enter on an unowned collection card in deck builder no longer announces "60/60 Karten" when nothing changed
- Root cause: `_announceDeckCountOnRescan` flag always triggered card count announcement after rescan, even when the count didn't change
- Fix: Capture card count text before rescan, compare after, only announce if it actually changed
- Files: GeneralMenuNavigator.cs

### Fix: Craft Popup Owned Count
- Craft popup now shows the correct owned count instead of always showing 4
- Root cause: Owned count was derived from the number of `_CraftPips` GameObjects (always 4 slots), not the actual ownership
- Fix: Read `_collectedQuantity` field from `CardViewerController` via reflection, which holds the real value from `Inv.Cards`
- Files: BaseNavigator.cs

### Refactor: Collection Card Activation Simplified
- Collection card activation now simulates a left click instead of calling `OpenCardViewer` directly via reflection
- Left click lets the game handle the action naturally: add to deck if owned, open craft popup if unowned/in crafting mode
- `InputManager.BlockNextEnterKeyUp` still prevents the Enter KeyUp from triggering auto-craft via `PopupManager.HandleKeyUp` → `OnEnter()` → `OnCraftClicked()`
- Removed `CraftConfirmationPopup.cs` — native game crafting with stepper support replaces custom popup
- Files: UIActivator.cs, InputManager.cs, KeyboardManagerPatch.cs

### Fix: Advanced Filters Navigator Stability
- Fixed OK button closing the entire deck builder instead of just the filters popup
- Root cause: UIActivator had blanket special handling for any button named "MainButton", which also matched the filters popup's OK button, triggering `WrapperDeckBuilder.OnDeckbuilderDoneButtonClicked()`
- Fix: UIActivator now skips the deck builder MainButton shortcut when the button is inside a popup (`IsInsidePopup` check)
- Fixed false activation on deck builder scene load — the popup GameObject is briefly `activeInHierarchy` during initialization
- Replaced expensive `FindObjectsOfType<Transform>` per-frame scan with `PanelStateManager.IsPanelActive()` check via AlphaDetector (event-driven, no false positives)
- Files: AdvancedFiltersNavigator.cs, UIActivator.cs

### Refactor: PopupHandler Unified into BaseNavigator
- Popup handling is now built into `BaseNavigator` — the separate `PopupHandler` class has been removed
- All navigators inherit popup support automatically; just call `EnablePopupDetection()` in `OnActivated()`
- Overridable hooks: `OnPopupDetected()`, `OnPopupClosed()`, `IsPopupExcluded()` for custom behavior
- Popup mode saves/restores navigator elements and index, creates dedicated InputFieldEditHelper and DropdownEditHelper instances for popup content
- On popup close, restored element labels are refreshed to pick up changes made while popup was open
- Navigators simplified: SettingsMenuNavigator, DraftNavigator, MasteryNavigator, StoreNavigator, GeneralMenuNavigator all reduced by removing per-navigator popup boilerplate
- Files: BaseNavigator.cs (popup mode region added), PopupHandler.cs (deleted), GeneralMenuNavigator.cs, SettingsMenuNavigator.cs, MasteryNavigator.cs, StoreNavigator.cs, DraftNavigator.cs

### Fix: Craft Popup Rework
- Replaced custom `CraftConfirmationPopup` with native game `CardViewerPopup` — craft pips replaced with single owned count + stepper for craft quantity
- Cancel button found via reflection (`_cancelButton` on `CardViewerController`) for reliable popup dismissal
- Files: BaseNavigator.cs, GeneralMenuNavigator.cs

### Fix: Popup Mode Stability (Multiple Fixes)
- Fixed popup close detection: exit popup mode on any non-popup panel change, not just when panel becomes null
- Fixed GeneralMenuNavigator popup mode not restoring correctly after navigator reactivation
- Fixed stale labels in grouped navigator after popup close: labels now refresh from live UI text
- Fixed Enter key blocked on popup buttons when previous element was a toggle (toggle submit blocking cleared on popup entry)
- Files: BaseNavigator.cs, GeneralMenuNavigator.cs, GroupedNavigator.cs

### Fix: Planeswalker Ability Text in Activation Browser
- Activating a planeswalker opens a SelectCards browser with one card per ability — all three now show their specific ability text instead of just the card name
- Root cause: ability CDCs use the ability ID as their GrpId with empty AbilityIds/Abilities arrays
- Fix: parent card context is cached during normal ability extraction and used to look up ability text via the provider
- Also filters garbage provider responses (`#NoTranslationNeeded`, `Ability #NNNNN`)
- Files: CardModelProvider.cs

### Fix: Loyalty Counter Duplication on Battlefield
- Planeswalkers on the battlefield no longer announce loyalty twice in the P/T info block
- Root cause: explicit Loyalty property AND Instance.Counters[Loyalty] both added to the block
- Fix: skip Loyalty counter type in the Counters loop (explicit property handles it)
- Files: CardModelProvider.cs

### Fix: False Ability Text on Stack Cards
- Vanilla creatures (and other cards without abilities) on the stack no longer show spurious ability IDs in their rules block
- Root cause: ability CDC fallback was too broad, firing for any card with empty AbilityIds
- Fix: fallback now only triggers when the parent ability cache confirms the GrpId is a known ability ID
- Files: CardModelProvider.cs

### New: Deck Type/Subtype Details in Deck Info
- Cards row in deck info now includes type/subtype breakdown: creature subtypes, other type distribution, and land subtypes
- Example: "Creatures: 16, 3 Dinosaur, 5 Goblin 27%. Others: 4 Sorcery, 8 Instant 25%. Lands: 25, 12 Mountain"
- Uses game's DeckTypesDetails widget via reflection (SetDeck, ItemParent, DeckDetailsLineItem)
- Populates types lazily, skips re-population if ItemParent already has children (avoids Unity deferred Destroy duplication)
- Files: DeckInfoProvider.cs

### Fix: Popup Text Filtering for Deck Details
- DeckTypesDetails, DeckColorsDetails, and CosmeticSelectorController raw text filtered from DeckDetailsPopup
- Uses `CollectWidgetContentTransforms()` to find widget content Transforms and `IsChildOfAny()` with `Transform.IsChildOf()` — necessary because DeckTypesDetails items live under a separate ItemParent, not under the widget's own GameObject
- Text blocks matching button labels (e.g., "Avatare") deduplicated via `DeduplicateTextBlocksAgainstButtons()`
- Files: BaseNavigator.cs

### Fix: Popup Cancel Button False Positive
- Cancel button pattern matching now uses word-boundary `ContainsWord()` instead of `Contains()` — prevents "no" matching inside "butto-no-utline"
- Added "back" to cancel patterns so "BackButton" is correctly found
- Files: BaseNavigator.cs

### Fix: Dropdown Value Persistence in Popups
- Dropdown value changes in DeckDetailsPopup (and similar destroyed/recreated UI) now persist across close/reopen
- Root cause: `onValueChanged` was suppressed during selection and value was set with `SetValueWithoutNotify`, so the game's data model was never updated
- Fix: `OnDropdownItemSelected(value)` stores pending value; `OnDropdownClosed()` restores `onValueChanged` then fires it via `FireOnValueChanged()` to notify the game
- Cancel (Escape/Backspace) restores without firing — no spurious changes
- Files: DropdownStateManager.cs, BaseNavigator.cs

### Changed: Proprietary DLLs Removed from Repository
- Game DLLs removed from git tracking (libs/ folder)
- Project references updated to use game install path via MtgaPath/MtgaManagedPath/MelonLoaderPath properties
- Files: .gitignore, AccessibleArena.csproj

### Improved: Prompt Button Announcements & Counter Cleanup
- Meaningful prompt button choices (e.g., "Automatisch bezahlen", sacrifice/pay-life prompts) are now automatically announced when they appear, so you know a custom action is available
- Combat prompt buttons (attack/block) are suppressed via a short phase-change cooldown to avoid redundant announcements
- +1/+1 counters no longer announced in P/T block (already reflected in power/toughness values); all counters still available via K key
- Files: HotHighlightNavigator.cs, DuelNavigator.cs, DuelAnnouncer.cs, CardModelProvider.cs

### New: Planeswalker Loyalty & Counter Accessibility
- Planeswalker abilities now prefixed with loyalty cost in rules text (e.g., "+2: Search your library...", "-3: Koth deals...")
- Power/Toughness info block expanded: planeswalkers show "Loyalty 4", creatures with counters show "2/3, 3 +1/+1"
- New K hotkey announces all counters on currently focused card (works from any zone/navigator)
- Counter type names formatted: P1P1→"+1/+1", M1M1→"-1/-1", others use enum name
- Files: CardModelProvider.cs, DuelNavigator.cs, InputManager.cs, HelpNavigator.cs, Strings.cs, en.json, de.json

### New: Set Information in Card Details
- Card info now shows expansion set name in the last info block (e.g., "Foundations, Artist: John Avon")
- Reads ExpansionCode property from card model, maps to friendly name via existing set code table
- Artist block renamed to "Set and Artist" to reflect combined content
- Files: CardModelProvider.cs, CardDetector.cs, Strings.cs, en.json, de.json

### Fix: SelectNCounters Color Selection Browser
- Lands with "choose a color" ETB triggers (e.g. Thriving Heath / Gedeihende Heide) use a `SelectColorWorkflow` that reuses the `BrowserScaffold_SelectNCounters` scaffold with a scrollable list of color options
- Previously blocked all input because the scaffold had no cards and the color text options were not discovered
- Extended `DiscoverLargeScrollListChoices` to also run for `SelectNCounters` browsers when no cards are found, discovering clickable color options (e.g. "Blau", "Schwarz", "Rot", "Grün")
- Added post-confirm browser re-entry: when the same scaffold is reused for a new interaction (counter placement -> color selection), the browser now forces a full re-discovery instead of staying in stale state
- Also detects scaffold instance changes (different GameObject, same type) for re-entry
- Files: `BrowserNavigator.cs`

### New: Codex of the Multiverse Accessibility
- Full keyboard navigation for the Codex of the Multiverse (Learn to Play) screen
- Hierarchical table of contents with drill-down navigation: Enter to open categories, Backspace to go back
- Article content mode with paragraph-by-paragraph reading (Up/Down arrows)
- Credits mode with sequential navigation
- Categories announced as "section" to distinguish from articles
- Embedded card displays filtered from content paragraphs
- Standalone buttons (Replay Tutorial, Credits) included in TOC
- Navigation stack preserves position when drilling in and out of categories
- Files: CodexNavigator.cs

### New: Localized UI Roles
- Element roles (button, toggle, dropdown, slider, input field) now announced in the game's language
- Button role suppressed outside tutorial mode to reduce announcement verbosity
- All role label construction centralized through `BuildLabel` method
- Files: UIElementClassifier.cs, BaseNavigator.cs, Strings.cs, lang/*.json

### New: Navbar Currency and Wildcard Labels
- Gold, Gems, and Wildcards buttons in the navigation bar now have accessible labels with current counts
- Nav_WildCard element shown in deck builder and booster pack screens for quick wildcard count access
- Files: UIElementClassifier.cs, GeneralMenuNavigator.cs

### New: FallbackLabels for Unlabeled Buttons
- Centralized fallback label mapping gives consistent names to buttons that have no text or tooltip
- Covers installer, challenge screen, and other unlabeled UI elements
- Files: UIElementClassifier.cs

### Fix: Dropdown Display and Caption Reading
- Dropdown caption text now read directly from `m_CaptionText` field instead of `options[value]` (fixes stale/wrong display)
- Stale dropdown value correction attempts to match displayed value to actual game state on navigation
- Transient focus during dropdown label refresh no longer triggers false announcements
- Files: DropdownStateManager.cs, BaseNavigator.cs, UIElementClassifier.cs

### Fix: Slider and Stepper Value Refresh
- Slider and stepper values now update correctly when navigating between them
- Unity handles slider step changes directly instead of mod intercepting
- Files: BaseNavigator.cs

### Fix: Backspace Not Exiting Collection/Deck Builder
- Backspace now properly exits collection and deck builder screens when no in-screen back button is found
- Files: GeneralMenuNavigator.cs

### Fix: Duel Settings Menu Interactions
- Fixed duel state not resetting correctly after closing the settings menu mid-game
- Fixed Enter key inadvertently opening the settings menu during duels
- Files: DuelNavigator.cs, SettingsMenuNavigator.cs

### Improved: Installer Button Labels
- Installer buttons now have clearer, more descriptive labels
- Files: Installer

## v0.7.3-dev

### New: Invalid Deck Status in Deck Picker
- Deck announcements now include validity status: "invalid deck", "N invalid cards", "missing cards", "missing cards, craftable", "invalid companion", or "unavailable"
- Press Right arrow on an invalid deck to hear the detailed reason (localized tooltip with banned card counts, wildcard costs, companion issues, etc.)
- Reads DeckView's pre-computed validation state and tooltip text directly — no scene scanning or i18n keyword matching
- Files: UIActivator.cs, GeneralMenuNavigator.cs, BaseNavigator.cs

### New: Multi-Zone Browser Support (First Iteration)
- Cards that select from multiple zones (e.g., Kronleuchter targeting both graveyards) now have navigable zone selection
- Up/Down arrows cycle between zones, Tab moves to cards, Shift+Tab returns to zone selector
- Zone buttons with real localized names (e.g., "Dein Friedhof", "Friedhof des Gegners") are included; generic unnamed zones are filtered out
- False positive multi-zone scaffolds (e.g., Tiefste Epoche selecting from a single zone) are correctly detected and treated as single-zone browsers
- Invisible scaffold layout buttons (SingleButton, 2Button_Left/Right) filtered via shared IsVisibleViaCanvasGroup check
- CardInfoNavigator deactivated while on zone selector to prevent arrow key conflicts
- Files: BrowserNavigator.cs, HotHighlightNavigator.cs

### Fixed: Input Fields in Popups
- Input fields in popups (e.g., invite friend, challenge invite) now use the same full implementation as menu navigators
- Arrow Up/Down reads field content, Left/Right reads character at cursor, Backspace announces deleted character
- Tab navigates to next/previous popup item (consumed properly, no longer leaks to game)
- Legacy Unity InputField support added alongside TMP_InputField
- Shared `InputFieldEditHelper` class eliminates code duplication between BaseNavigator and PopupHandler
- Files: InputFieldEditHelper.cs (new), PopupHandler.cs, BaseNavigator.cs

### Fixed: Localize Mana Colors and Action Strings
- Mana color names (White, Blue, Black, Red, Green, Colorless, Snow, etc.) now use locale keys instead of hardcoded English
- Hybrid mana (e.g., "White or Blue") and Phyrexian mana use localized format strings
- "Activated" and "selected" announcements now use locale keys
- Color filter toggle labels in deck builder are now localized
- Added new locale keys: ManaGeneric, ManaPhyrexian (bare), Activated (bare)
- Updated: CardDetector.cs, CardModelProvider.cs, StoreNavigator.cs, UIActivator.cs, DraftNavigator.cs, GeneralMenuNavigator.cs, UIElementClassifier.cs

### Changed: Announcement Order
- Item count and position are now read last instead of first in all menu and screen announcements
- Content (label, hints, instructions) is announced before "X of Y" position info
- Updated across all navigators and all 12 locale files

### New: Extended Card Info (I Key) in All Screens
- The I key now works outside of duels — in deck builder, collection, store, draft, and other card screens
- Shows individual ability texts as separate navigable items (Up/Down to cycle)
- Extracts abilities from card model directly when duel-only AbilityHangerProvider is unavailable
- Files: BaseNavigator.cs, CardModelProvider.cs

### Improved: Challenge Screen Accessibility
- Main button now includes challenge status text (e.g., waiting for opponent)
- Polls for opponent join/leave and status text changes at 1-second intervals
- Detects match countdown start/cancel from status text
- Icon-only enemy buttons labeled: Kick, Block, Add Friend
- Spinners prefixed with "Locked" when settings are controlled by host
- Tournament parameters announced after mode spinner change
- Files: ChallengeNavigationHelper.cs, GeneralMenuNavigator.cs

### Fixed: Popup Leaving State
- Fixed getting stuck on empty screen after pressing buttons in popups that trigger server actions (e.g., sending invite with invalid name)
- Popup validation now checks if popup GameObject still exists before consuming input
- Uses `HandleEarlyInput()` hook to route popup input before BaseNavigator's auto-focus logic can intercept it
- Files: BaseNavigator.cs, GeneralMenuNavigator.cs, SettingsMenuNavigator.cs

### Fixed: Friends Panel Add Friend/Challenge Labels
- FriendsWidget action buttons now prefer localized tooltip/locale text instead of cleaned GameObject names
- `Button_AddFriend` and `Button_AddChallenge` now resolve to locale keys when no direct label text is present
- Tooltip fallback now checks parent containers so hitbox children can use their parent `TooltipTrigger` localization
- Files: UITextExtractor.cs

## v0.7.2 - 2026-02-26

### New: Land Summary Shortcut (M / Shift+M)
- Press **M** to hear a summary of your lands: total count and untapped lands grouped by name
- Press **Shift+M** for the opponent's land summary
- Example announcements: "7 lands, 2 Island, 1 Mountain, 1 Azorius Gate untapped" or "5 lands, all tapped"
- Uses existing battlefield land rows and tap state detection
- Files: BattlefieldNavigator.cs, DuelNavigator.cs, InputManager.cs, Strings.cs, HelpNavigator.cs, en.json

### Fixed: Card Type Lines Now Correctly Localized
- Card type lines (e.g. "Legendary Creature - Elf Warrior") now display in the game's selected language instead of always showing English
- Uses `TypeTextId`/`SubtypeTextId` localization IDs via `GreLocProvider`, same system used for flavor text
- Applies to all card contexts: duel, deck builder, collection, store, booster opening, rewards, drafts, other card faces
- Files: CardModelProvider.cs, HotHighlightNavigator.cs, UIActivator.cs

### Improved: Card Name Localization
- Card names now use `TitleId` via `GreLocProvider` as primary lookup to avoid cases where names could appear in English while other card text was correctly localized
- Falls back to previous `CardTitleProvider` lookup when `TitleId` is not available
- Files: CardModelProvider.cs

### New: Deck Builder Sideboard Group
- Pool holder cards (available cards to add) are now classified as **Sideboard** instead of **Collection** when editing a deck. Applies to draft, sealed, and normal deck builder.
- New `DeckBuilderSideboard` group with "Sideboard" label (Tab-cyclable between Collection, Sideboard, Deck List, Deck Info, Filters)
- Sideboard cards use quantity-prefixed labels ("1x Card Name") matching deck list format
- Card detail navigation (Up/Down) works for sideboard cards
- Files: ElementGroup.cs, ElementGroupAssigner.cs, GroupedNavigator.cs, GeneralMenuNavigator.cs, CardModelProvider.cs, CardDetector.cs, Strings.cs, en.json, de.json

### Fixed: Single-Card Groups Shown as Standalone Items
- Deck builder card groups (Collection, Sideboard, Deck List) now always appear as proper groups even when they contain only 1 card
- Previously a single card would appear as a standalone item in the list without the group name, losing context about which section it belongs to
- Files: ElementGroup.cs, GroupedNavigator.cs

### Improved: PopupHandler Rework
- **Input field support**: Popups with input fields (e.g., InviteFriendPopup, ChallengeInviteWindow) are now fully navigable. Enter activates edit mode, Escape exits, Tab navigates to next item, Up/Down reads content, Left/Right reads character at cursor, Backspace announces deleted character.
- **Button filtering**: Dismiss overlays (background, overlay, backdrop, dismiss) automatically filtered. Duplicate button labels deduplicated. Buttons nested inside input fields or other buttons skipped.
- **Text block filtering**: Text inside input fields (placeholder, typed text) no longer appears as separate text blocks.
- **Rescan suppression**: GeneralMenuNavigator's delayed rescan (0.5s) now skips while popup is active, preventing PopupHandler's items from being overwritten.
- Files: PopupHandler.cs, GeneralMenuNavigator.cs

### New: Full Control Toggle (P / Shift+P)
- P key toggles temporary full control (resets on phase change)
- Shift+P toggles locked full control (permanent until toggled off)
- Announces "Full control on/off" and "Full control locked/unlocked"
- Uses GameManager.AutoRespManager reflection for toggle and state read

### New: Phase Stop Hotkeys (1-0)
- Number keys 1-0 toggle phase stops during duels
- 1=Upkeep, 2=Draw, 3=First Main, 4=Begin Combat, 5=Declare Attackers, 6=Declare Blockers, 7=Combat Damage, 8=End Combat, 9=Second Main, 0=End Step
- Announces "[Phase] stop set" / "[Phase] stop cleared" with localized phase names
- Note: Phase stops are "also stop here" markers. The game still stops at any phase where you have playable actions (this is standard MTGA behavior, not a mod limitation). Phase stops ensure the game also stops at the marked phase even when you have nothing to play.
- Ctrl key blocked from reaching the game in duels (prevents accidental full control toggle when silencing NVDA with Ctrl)
- Files: PriorityController.cs, DuelNavigator.cs, KeyboardManagerPatch.cs

### Fixed: End Step Phase Not Announced
- End step was never announced during duels
- Game sends `Ending/None` for the end step, but code checked for `Ending/End` which never occurs
- Without the match, the debounce timer from Second Main Phase would fire instead, incorrectly announcing "Second main phase" even when the game stopped at the end step
- Fix: Match `Ending/None` as the end step event

### New: Event System Accessibility
- Event tiles on Play Blade enriched with title, ranked/Bo3 indicators, progress pips, and in-progress status
- Event page shows "Event: {title}" with win progress summary
- Improved reading of event informational text (description, rules, rewards)
- Jump In packet selection fully navigable: Up/Down for packets, Left/Right for info blocks (name, colors, description)
- Packet activation via reflection (ClickPacket) since UIActivator can't reach PacketInput on parent GO
- Confirm button and rescan after packet selection/confirmation for async GO rebuilds
- Tested with Jump Start, Starter Duel, and Draft events
- EventAccessor static class for all reflection-based event/packet data access

### New: Draft Navigator
- Full keyboard navigation for the draft card picking screen
- Navigate available cards, select picks with Enter
- Draft popup handling for pack transitions
- Files: DraftNavigator.cs

### New: OptionalAction Browser Navigation
- Shockland-style choice prompts (e.g. "Pay 2 life?") now navigable as a browser
- Tab to navigate options, Enter to select
- Files: BrowserNavigator.cs

### Fixed: Player Target Selection (Enter Key)
- Enter on player targets (e.g. "Choose a player to draw two cards") was activating a hand card instead of selecting the player
- Root cause: HotHighlightNavigator didn't claim zone ownership when navigating to player/button targets
- Now properly claims ownership so Enter activates the correct target

## v0.7.1 - 2026-02-23

### New: Damage Assignment Browser
- Full keyboard navigation for the damage assignment browser (when your attacker is blocked by multiple creatures)
- Up/Down arrows adjust damage spinner on current blocker
- Left/Right arrows navigate between blockers
- Each blocker announced with name, P/T, current damage assigned, and lethal status
- Entry announcement: "Assign damage. [AttackerName], [Power] damage. [N] blockers"
- Lethal damage indicated when spinner value text turns gold
- Space submits damage assignment (via DoneAction reflection)
- Backspace undoes last assignment (via UndoAction reflection)
- Multiple damage assigners in one combat announced as "X of Y"
- Total damage cached from workflow's MtgDamageAssigner struct

### New: Library Zone Navigation
- D key navigates your library, Shift+D for opponent's library
- Only shows cards visible to sighted players (anti-cheat protection):
  - Cards with HotHighlight (playable from library via Future Sight, Vizier of the Menagerie, etc.)
  - Cards displayed face-up (revealed by Courser of Kruphix, Experimental Frenzy, etc.)
  - Hidden face-down cards are never exposed
- If no revealed/playable cards exist, announces library count without entering navigation
- Left/Right navigates revealed cards, Enter plays playable cards via two-click
- Full card info via Up/Down arrows on revealed library cards
- Uses `IsDisplayedFaceDown` model property for reliable reveal detection

### New: Read-Only Deck Builder Accessibility
- Starter and precon decks now navigable when opened in read-only mode
- Cards listed with quantity and name (e.g. "2x Lightning Bolt")
- Up/Down card details work on read-only deck cards
- Enter on a card announces "This deck is read only. To edit, open it from My Decks."
- Screen announces "Deck Builder, Read Only" to distinguish from editable mode
- Back button (Backspace) works as expected to return to deck list

### Fixed: Stale Combat Button During Blockers Phase
- Combat prompt button was showing stale text after blocker assignment

### Fixed: Duplicate Entries in Incoming Friend Requests
- Sub-buttons (accept/reject) inside InviteIncomingTile were registered as separate navigable entries
- One friend request appeared as 3 identical entries instead of 1

### Fixed: Home Screen Carousel Navigation Broken by Group System
- Left/Right arrow keys on the promotional carousel stopped working after grouped navigation was introduced
- Standalone Content groups (like the carousel) are navigated at GroupList level where `CurrentElement` returns null
- `HandleCarouselArrow` now checks `IsCurrentGroupStandalone` to find the element directly from the group

### Fixed: Carousel and Navbar Buttons Showing Raw GO Names Instead of Content
- Promotional carousel banner showed "Banner Left" instead of actual content text (e.g., "Du kannst es kaum erwarten...")
- Root cause: `MaxLabelLength` was 80, banner text was 83 chars - just over the limit. Increased to 120.
- Image-only navbar buttons (Nav_Settings, Nav_Learn) showed cleaned GO names ("nav settings", "nav learn")
- Added `TryGetTooltipText()` fallback in `UITextExtractor` that reads `LocString` from `TooltipTrigger` via reflection
- Now shows localized labels: "Optionen anpassen", "Kodex des Multiversums"

## v0.7.0 - 2026-02-23

### New: Friends Panel Navigation
- Full keyboard navigation for the friends/social panel
- Hierarchical groups: Friends, Incoming Requests, Sent Requests, Blocked
- Per-friend actions: Challenge, Chat, Unfriend, Block, Accept, Decline, Revoke, Unblock
- Your Profile section with full username display
- Blocked users section forced open for accessibility

### New: Challenge Screen
- Dedicated ChallengeMain navigator for direct challenge setup
- Popout stepper navigation for format/scene/timer options (Left/Right to cycle)
- Deck selection via PlayBlade-style grouped navigation with folder support
- Player status announcements (invited, waiting, deck selected)
- Invite and Leave buttons with proper state tracking across spinner changes

### New: Command Zone Shortcuts
- W key to navigate your command zone (commander/companion)
- Shift+W for opponent's command zone
- Full card details for opponent's commander
- Commander filtered from mulligan hand display

### New: Origin Zone Display
- Cards playable from non-hand zones now show their origin (e.g. "Lightning Bolt, from graveyard")
- Works for flashback, escape, commander, and similar mechanics

### Improved: Card State Change Announcements
- Pressing Enter on a battlefield card announces the resulting state change (e.g. "attacking", "selected")
- Per-frame watcher detects combat and selection state changes reliably
- Blocker assignment on an attacker now announces just "blocked by Angel" instead of redundant "attacking, blocked by Angel"
- Works for attack/block selection, and non-combat selection (sacrifice, exile)

### Improved: Selection Mode Announcements (Discard, Exile, etc.)
- Toggle announcement now shows progress: "CardName, 1 of 2 selected"
- Deselecting a card says: "CardName deselected, 0 of 2 selected"
- Required count read from game's prompt text (e.g. "Discard 2 cards")
- Number word parsing for languages that spell out numbers (e.g. "zwei" in German)
- NumberWords mappings in language files - contributors can fix their language without code changes

### Improved: Combat Announcements
- Attacker selection detected via SelectedHighlightBattlefield during declare attackers phase
- Delayed attack eligibility now uses model-based fallback for newly created tokens
- Blocker deselection and unassignment announced with card name and "can block" state
- Blocker P/T announcement no longer includes redundant "blocking" word

### Improved: Duel Performance
- Cached reflection lookups for card model access (fields, properties, methods)
- Shared DuelHolderCache for zone and battlefield holder lookups, replacing per-frame FindObjectsOfType scans
- Compiled regex patterns for highlight discovery
- Precise battlefield click positions using card screen coordinates to avoid hitting wrong overlapping tokens

### Fixed: Store and Mastery Backspace Not Returning Home
- Store tab-level Backspace now navigates home instead of silently deactivating
- Mastery screen Backspace falls back to home navigation when no in-screen back button is found
- Moved `NavigateToHome()` to BaseNavigator as shared utility for all navigators
- Bug originally reported and fix approach contributed by **@blindndangerous** (PR #1)

### Fixed
- German "milled" translation corrected from "wird gemahlen" to "wird gemillt"
- Deck builder popups now auto-enter Dialog group when opened
- Challenge invite popup navigation with per-navigator popup tracking
- Input field tutorial hint added and text field labels localized
- General duel commands section added to help menu (F1)

### Installer
- MelonLoader console window hidden by default during installation
- Unified version management via Directory.Build.props

## v0.6.9 - 2026-02-19

### New: Mana Color Picker Navigator
- Detects `ManaColorSelector` popup when activating any-color mana sources (e.g. Ilysian Caryatid, Chromatic Lantern)
- Announces available colors on open: "Choose mana color: 1 White, 2 Blue, 3 Black, 4 Red, 5 Green"
- Tab/Right and Shift+Tab/Left to navigate colors, Enter to select
- Number keys 1-6 for direct selection
- Backspace to cancel
- Multi-pick support for sources that produce multiple mana (sequential picks with re-announcement)
- Highest priority in DuelNavigator (before browser detection)
- Localized in all 12 languages

### Fixed: Duel Navigator Not Reactivating After Settings Menu
- Opening the game settings during a duel and closing it left the user with no active navigator
- Cause: `HasPreGameCancelButton()` matched the in-duel Cancel button, blocking duel re-detection
- Removed the redundant check; `HasDuelElements()` alone correctly distinguishes pre-game from duel

### Improved: Selection Mode (Discard, Exile Choices)
- Zone navigation (C + Left/Right + Enter) now toggles card selection instead of trying to play
- Selected state shown when navigating hand via zone shortcuts, not just Tab
- Game's prompt instruction announced on selection mode entry (e.g. "Discard a card")
- Tab index preserved after toggling so next Tab advances to next card
- Space submits selection even when hand cards are highlighted

### Fixed: Zone Contents Not Updating During Duels
- Zone card lists (hand, battlefield, graveyard, etc.) now refresh automatically when cards enter or leave
- Uses event-driven dirty flag: DuelAnnouncer marks navigators dirty on zone count changes
- Refresh is lazy (only on next user input), so no polling overhead
- Card index clamped after refresh to keep user at a valid position

### Installer: Open Getting Started Guide After Install
- New checkbox on the installer completion screen: "Open getting started guide in browser" (checked by default)
- Opens the README on GitHub in the user's language automatically
- English users get README.md, other languages get docs/README.{lang}.md

### Translated README Files
- Added translated README for all 11 non-English languages in docs/
- German, French, Spanish, Italian, Portuguese (BR), Japanese, Korean, Russian, Polish, Chinese Simplified, Chinese Traditional
- Full translation of installation guide, keyboard shortcuts, troubleshooting, and build instructions

### Improved: Unified Zone Announcements
- Zone/row entry now uses single announcement: "Hand, Lightning Bolt, 1 of 3" instead of separate "Hand, 3 cards" + "Lightning Bolt, 1 of 3"
- Tab navigation syncs with zone and battlefield navigators so Left/Right works correctly after Tab
- Tab to a card in a different zone triggers a proper zone change announcement
- Tab within the same zone announces just the card and position

### Improved: Dropdown Select and Close
- Enter on a dropdown item now selects it and closes the dropdown in one action
- Previously required Enter to select, then Escape/Backspace to close
- Closed dropdown displays current selected value (e.g. "Monat der Geburt: Januar, dropdown")
- Dynamic value re-read via GetDropdownDisplayValue handles TMP_Dropdown, Dropdown, and cTMP_Dropdown

### Fixed: ViewDismiss Browser Trapping Focus
- Pressing Enter on graveyard/exile cards opened a ViewDismiss card preview popup
- The popup trapped keyboard focus, leaving the user stuck with no way to dismiss
- Backspace/Space would accidentally click combat buttons (e.g. "No Attacks", "Cancel Blocks") instead of dismissing
- Root cause: "Dismiss" was missing from BrowserDetector's CancelPatterns, and PromptButton fallback hit combat buttons
- Fix: BrowserNavigator now auto-dismisses ViewDismiss popups immediately on detection via UIActivator.Activate()

### Other
- Added Wizards account creation link to README quick start section
- Added first letter navigation and rapid key-hold navigation to planned features

## v0.6.8 - 2026-02-19

### Fixed: Dropdown Navigation Overhaul
- Enter now selects dropdown items without closing the dropdown, keeping user in control
- Tab navigates between form elements in mod list order (matching arrow keys)
- Tabbing to a closed dropdown auto-opens it (screen reader standard)
- Tabbing from inside an open dropdown closes it silently and moves to next element
- Fixed registration page auto-advancing when opening the last required dropdown (Experience)
  - Game's cTMP_Dropdown fires onValueChanged on item focus, triggering premature form validation
  - DropdownStateManager now suppresses onValueChanged while dropdown is open
- Fixed dropdown-to-dropdown chain auto-advance on registration page
  - Submit events blocked for a few frames after dropdown selection
  - Auto-opened dropdowns detected and closed
- Enter/Submit blocked from reaching the game while in dropdown mode
- Selection sets value silently via reflection (bypasses onValueChanged)
- German translations: changed "Aufklappmenü" to "Dropdown" for consistency

### Fixed: UIActivator Double-Activation
- SimulatePointerClick was firing 3-4 overlapping activation methods per button press
- Now only the core pointer sequence fires
- Removed redundant TryInvokeCustomButtonOnClick after SimulatePointerClick
- Fixes NPE tutorial match failing to start on first press

### Fixed: Input Field Arrow Key Navigation
- Up/Down arrows no longer exit input field edit mode on single-line fields (registration, login)
- Unity's TMP_InputField treats Up/Down as "finish editing" in single-line mode via OnUpdateSelected, which runs before our code
- IsEditingInputField() now uses explicit edit mode flag instead of checking isFocused
- ReactivateInputField() restores field focus after Up/Down deactivation
- EventSystemPatch blocks SendMoveEventToSelectedObject during edit mode as defense-in-depth

### Other
- Added untested items to known issues: events, friends/direct challenge

## v0.6.7 - 2026-02-18

### New: Bot Match via PlayBlade
- Bot Match now accessible: Open Play → Bot-Match → select deck → Play starts a bot match
- Harmony prefix patch on `JoinMatchMaking` replaces event name with "AIBotMatch" when Bot-Match mode selected
- Bot-Match mode detected by checking element text for "Bot" on PlayBladeContent activation
- Flag auto-clears after match start and when PlayBlade closes

### New: PlayBlade Queue Type Tabs
- Replaced "Find Match" tab with three queue type tabs: Ranked, Open Play, Brawl
- Queue types appear at the same level as Events and Recent for flatter navigation
- Virtual entries injected when FindMatch is not active, real tabs used when active
- Two-step activation for virtual entries (clicks FindMatch tab, then queue type tab)
- Backspace from content returns to tabs, landing on the queue type entry
- BO3 toggle now labeled "Best of 3" (was showing "POSITION" placeholder)
- FindMatch nav tab, Play button, and New Deck button excluded from blade navigation

### New: Card Rarity Info Block
- Cards now display rarity as a navigable info block (Arrow Up/Down)
- Shown between Flavor Text and Artist in card details
- Values: Common, Uncommon, Rare, Mythic Rare, Land
- Works in all contexts: collection, deck builder, duel, store
- Localized label for all 12 supported languages

### New: Brief Cast Announcements Setting (untested)
- New setting to shorten cast announcements for your own spells

### New: NPE Deck Reward Screen Support (untested)
- NPERewardNavigator now handles deck box rewards after completing all 5 NPE tutorial stages
- Detects deck prefabs (children with `Hitbox_LidOpen`) when no card prefabs are found
- Left/Right navigates between deck boxes, Enter opens them
- Deck names extracted via UITextExtractor with fallback to "Deck 1", "Deck 2", etc.
- Localized "Decks Unlocked" screen name for all 12 languages

### Bug Fix: PlayBlade Auto-Play After Deck Selection
- Fixed auto-press Play button failing silently after deck selection
- Root cause: MainButton was classified as Unknown and excluded from navigator elements
- Fix: Search scene directly via FindObjectsOfType instead of iterating navigator elements

### Bug Fix: Selected Cards Disappearing in Selection Mode (untested)
- Fixed selected cards disappearing from Tab navigation in selection mode

### Bug Fix: German Translation Issues
- Fixed incorrect German translation strings

### Other
- README, license, and project cleanup for public beta

## v0.6.6 - 2026-02-17

### Bug Fix: Single-Item List Navigation
- Fixed: Up/Down navigation on menus/screens with only one entry would say "Beginning/End of list" without reading the entry, or say nothing at all
- Now re-announces the single entry before the boundary announcement
- Affects all navigator types: grouped menus, extended card info (I), help (F1), settings (F2)

### New: Navigable Extended Card Info (I Key)
- I key now opens a navigable modal menu instead of a one-shot announcement
- Each keyword description is a separate navigable entry (e.g., "Flying: This creature can't be blocked...")
- Linked face info split into individual entries (name, mana cost, type, P/T, rules text)
- Navigate with Up/Down arrows, Home/End to jump, close with I/Backspace/Escape
- Blocks all other input while open (same as F1 Help and F2 Settings)
- "No additional information" announced without opening menu when card has no extended info
- "No card selected to inspect" when no card is focused

### Mod Improvements
- Launch announcement now shows "Accessible Arena v0.6.6 launched" instead of generic "MTGA Accessibility Mod loaded"
- MelonInfo version updated from placeholder to actual release version

### Installer: Full Localization (12 Languages)
- All user-facing installer strings are now localized
- InstallerLocale static class loads embedded JSON resources with fallback chain (active -> English -> key name)
- Language auto-detected from OS, changeable live in welcome wizard
- Supported: English, German, French, Spanish, Italian, Portuguese (BR), Russian, Polish, Japanese, Korean, Chinese Simplified, Chinese Traditional

### Installer: Two-Page Welcome Wizard
- Page 1: Welcome message, mod version to install, language selector, Next button
- Page 2: MTGA download links (Direct Download + Download Page), Back and Install buttons

### Installer: Version Detection Fixes
- Installed version now read from registry first (stores GitHub release tag), falling back to DLL assembly version
- Prevents perpetual "update available" when DLL has stale assembly version
- New "Mod Up to Date" dialog when mod is current (shows version, offers Close or Full Reinstall)
- Removed redundant version check in MainForm after user already confirmed action
- Update mode now correctly fetches latest version from GitHub for registry storage

### CI/CD
- GitHub Actions workflow now patches MelonInfo version from git tag via `sed` before building
- Ensures runtime `Info.Version` always matches the release tag alongside the assembly version

---

## v0.6.5 - 2026-02-17

### New: Full Localization System
- Added JSON-based localization with 12 languages: English, German, French, Spanish, Italian, Portuguese (BR), Japanese, Korean, Russian, Polish, Chinese Simplified, Chinese Traditional
- All ~630 user-facing strings are now localizable, including all duel announcements, zone names, combat states, card relationships, phase names, browser types, and UI messages
- `Strings.cs` centralized accessor with properties and helper methods (`GetPhaseDescription`, `GetFriendlyBrowserName`, `GetZoneName`, `GetRowName`)
- Locale JSON files embedded in DLL for self-contained deployment - extracted to `UserData/AccessibleArena/lang/` on startup
- Fallback chain: active language -> English -> key name (never shows blank text)
- Pluralization support: OneOther (Western), Slavic 3-form (Russian/Polish), NoPluralForm (CJK)

### New: Mod Settings Menu (F2)
- Persistent settings menu accessible in all scenes including duels
- Language picker with dropdown-style cycling through all 12 languages
- Tutorial Messages toggle (On/Off) - controls keyboard hints appended to activation announcements
- Verbose Announcements toggle (On/Off) - controls extra detail like counts and positions
- Settings persist to `UserData/AccessibleArena/settings.json`
- Arrow Up/Down to navigate, Enter to change, Backspace or F2 to close

### Bug Fixes
- Escape now closes Help (F1) and Settings (F2) menus and is blocked from reaching the game while mod menus are open
- Fix false "Rewards" screen name announced during scene transitions
- Reduce NPEReward detection log spam to only log on state changes

### Documentation
- Added translation contribution guide with full string reference for all ~630 keys
- Updated LOCALIZATION.md, MOD_STRUCTURE.md, and GAME_ARCHITECTURE.md with localization system details

## v0.6 - 2026-02-14

### New Navigator: StoreNavigator
- Dedicated navigator for the Store screen (priority 55)
- Two-level navigation: tabs (Up/Down) and items within tabs (Up/Down after Enter)
- Left/Right cycles purchase options on store items (gems, gold, real money)
- Details view for deck/bundle items with navigable card list (Left/Right for cards, Up/Down for info blocks)
- Store item descriptions extracted from active tag text (discount badges, timers, limits, callouts)
- Confirmation modal handled as popup with Cancel option and proper button discovery via reflection
- Utility elements at tab level: payment method, redeem code, drop rates
- Pack progress info (goal count, description) shown as utility element
- GeneralMenuNavigator suppressed when store is active

### New: WebBrowserAccessibility
- Keyboard navigation for embedded ZFBrowser popups (Xsolla payment dialogs)
- Extracts page elements via JavaScript (EvalJSCSP to bypass CSP restrictions), recursively scans iframes
- Up/Down navigates elements, Enter activates buttons/links, Tab/Shift+Tab for form fields
- Text input support with 3-tier fallback: execCommand, keyboard events per char, direct value set
- Left/Right reads character-by-character in edit mode, Enter/Escape to start/stop editing
- PayPal CAPTCHA detection after 3 empty rescans with warning announcement
- Escape blocked from game while web browser is active
- Loading state detection via IsReady, delayed rescan after button clicks for slow page transitions
- Label detection: wrapping labels, preceding siblings, parent sibling labels, name attribute fallback
- Deduplicated repeated text elements

### New Navigator: MasteryNavigator
- Dedicated navigator for the Mastery/Rewards screen (priority 60)
- Replaces GeneralMenuNavigator's unusable 55-group flat list with structured level navigation
- Up/Down navigates mastery levels with reward name and completion status announced
- Left/Right cycles between reward tiers within a level (Free, Premium, Renewal)
- Virtual status item at position 0 with XP progress info and action buttons as tiers
- PageUp/PageDown jumps ~10 levels, Home/End jumps to status item/last level
- Enter on a level announces detailed info (all tiers, quantities, status)
- Backspace returns to Home screen
- Automatic page sync when navigating past page boundaries
- PrizeWall mode: "Mastery Tree" opens sphere-spending navigator with item navigation and purchase confirmation
- Level completion derived from game's `SetMasteryDataProvider.GetCurrentLevelIndex()` via reflection
- Reward names resolved via `MTGALocalizedString` localization system

### DeckManager Improvements
- Deck-specific toolbar buttons (Edit, Delete, Export, Favorite, Clone, Deck Details) hidden from top-level navigation
- These actions now only accessible via Right Arrow actions menu on each deck entry (expanded from 4 to 7 actions)
- Standalone buttons (Import, Collection) remain visible at top level

### Bug Fixes
- Fix tapped state not displayed for some battlefield cards
  - Was using unreliable UI scan for TappedIcon child element which the game doesn't render consistently
  - Now reads IsTapped field directly from game model via reflection (authoritative source)
- Exclude PackProgressMeter from panel detection (inherits PopupBase but isn't a real popup, was blocking payment popup detection)

---

## v0.5.1 - 2026-02-11

### Bug Fixes
- Fix card navigator staying active when opening settings menu during duel
  - Previously, pressing Escape with a card focused left CardInfoNavigator active
  - Up/Down arrows in settings would announce card details instead of navigating menu items
  - Now detects navigator transitions and deactivates CardInfoNavigator on switch
- Fix matchmaking cancel button not wired to Backspace shortcut
  - `_cancelButton` was never set in `DiscoverMatchmakingElements`, so Backspace did nothing

### Loading Screen Cleanup
- Removed Cancel and Settings buttons from loading screen navigation lists
  - Cancel accessible via Backspace, Settings via Escape — no need to navigate to them
  - Applies to MatchEnd, PreGame, and Matchmaking screens
  - Button references kept internally for shortcut functionality

---

## v0.5 - 2026-02-11

### Ctrl+Tab: Cycle Opponent Targets
- Ctrl+Tab cycles through only opponent targets during targeting (skips your own cards)
- Ctrl+Shift+Tab cycles opponent targets in reverse
- Does nothing silently when no opponent targets are highlighted
- Files: `HotHighlightNavigator.cs`

### Combat Cleanup
- Removed F key shortcut from combat phases (was redundant alias for Space)
- Space is now the only key for confirming attackers/blockers
- Removed experimental cancel-skip code from HotHighlightNavigator (mana payment handled by workflow browser)
- Removed commented-out Backspace handler from HotHighlightNavigator
- Files: `CombatNavigator.cs`, `HotHighlightNavigator.cs`, `Strings.cs`, `HelpNavigator.cs`

### Phase Announcement Debounce
- Added 100ms debounce to phase announcements to prevent spam during auto-skip
- When the game rapidly skips through phases (combat/ending/beginning), only the final phase is announced
- Previously auto-skip produced up to 6 rapid announcements ("Combat phase, Declare attackers, End of combat, Second main phase, First main phase")
- Now only the phase where the game actually stops is spoken (e.g., "First main phase")
- Attacker summary announcements bypass debounce (real combat stops, not auto-skip)
- Added Upkeep and Draw as announced phases (debounced away during auto-skip, announced when game gives priority)
- Files: `DuelAnnouncer.cs`, `DuelNavigator.cs`

### Player Info Zone: Emotes and Rank Fix
- Emote wheel now opens correctly via PortraitButton click on DuelScene_AvatarView (was clicking MatchTimer HoverArea which doesn't trigger emotes)
- Emote buttons discovered from EmoteView children (custom click handlers, not standard UI.Button)
- Player rank now reads from GameManager.MatchManager player info via reflection instead of searching for nonexistent text in RankAnchorPoint sprite
- Rank displayed as "Bronze Tier 2", "Mythic #1234", "Mythic 95%", or "Unranked"
- Player zone focus element uses PortraitButton.gameObject instead of timer HoverArea
- Removed dead code: FindCurrentPlayerAvatar, HasPlayerTargetingHighlight, IsChildOfEmoteView
- Files: `PlayerPortraitNavigator.cs`

### Player Targeting Fix
- Spells that can target players (e.g., Cracked Blitz, Lightning Bolt) now correctly discover player avatars as valid targets
- Previous approach searched for HotHighlight children on MatchTimer objects, which the game never adds
- New approach reads `DuelScene_AvatarView.HighlightSystem._currentHighlightType` via reflection
- Accepts Hot (3), Tepid (2), and Cold (1) highlight values as valid targets
- Click activates `PortraitButton` (private SerializeField) which triggers the same click path as a mouse click
- Files: `HotHighlightNavigator.cs`

### Targeting/Targeted-By Announcements
- Stack spells now announce their targets: "Lightning Bolt, targeting Grizzly Bears, 1 of 2"
- Battlefield cards announce what's targeting them: "Grizzly Bears, targeted by Lightning Bolt, 1 of 3"
- Multiple targets supported: "targeting Angel and Dragon"
- Resolves names from both battlefield and stack zones
- Uses `Model.Instance.TargetIds` / `TargetedByIds` fields via reflection
- Files: `CardModelProvider.cs`, `BattlefieldNavigator.cs`, `ZoneNavigator.cs`

### LargeScrollList Browser Choice Discovery
- Keyword choice browsers (e.g. Entstellender Künstler with 3+ choices) now discover actual choice buttons
- Previously only scaffold controls (2Button_Left, MainButton, etc.) were found because choice buttons don't match standard ButtonPatterns
- New `DiscoverLargeScrollListChoices` scans for all clickable elements that aren't standard scaffold buttons
- Also used by `SelectNCounters` scaffold for color selection (SelectColorWorkflow) - see v0.7.4 fix
- Choices ordered first in Tab navigation, scaffold controls last
- Files: `BrowserNavigator.cs`

### Blocker-Attacker Relationship Announcements
- Assigned blockers now announce what they're blocking: "Cat blocking Angel" instead of "Cat assigned"
- Navigating a blocker shows attacker name: "Cat, blocking Angel, 2 of 5"
- Navigating a blocked attacker shows blockers: "Angel, attacking, blocked by Cat, 3 of 5"
- Unblocked attackers unchanged: "Angel, attacking, 3 of 5"
- Uses `Model.Instance.BlockingIds` / `BlockedByIds` fields to resolve combat relationships
- Combat detection now model-first (`CardModelProvider.GetIsAttackingFromCard/GetIsBlockingFromCard`) with UI fallback
- New helpers in `CardModelProvider`: `GetBlockingIds`, `GetBlockedByIds`, `ResolveInstanceIdToName`
- Refactored `GetModelInstance` as shared cached helper (also used by `GetAttachedToId`)
- Files: `CardModelProvider.cs`, `CombatNavigator.cs`

### Attachment/Enchantment Announcements
- Battlefield cards now announce attachments: "Grizzly Bears, enchanted by Pacifism"
- Auras/equipment announce their target: "Pacifism, attached to Grizzly Bears"
- DuelAnnouncer announces enchantment resolution: "Pacifism enchanted Grizzly Bears"
- Uses `Model.Instance.AttachedToId` field on `MtgCardInstance` (discovered via decompiling `UniversalBattlefieldStack`)
- Files: `CardModelProvider.cs`, `DuelAnnouncer.cs`

### Recent Tab (Kürzlich gespielt) Improvements
- Deck labels enriched with event/mode name (e.g., "Friedhofsgeschenke, deck — Standard mit Rangliste")
- Event titles read from rendered UI text (localized) instead of raw localization keys
- Enter on a deck auto-presses the tile's play/continue button (starts match directly)
- Standalone play buttons hidden from navigation (redundant with auto-press on Enter)
- PlayBlade HandleEnter bypass for Recent tab decks (no folders to enter)
- New `RecentPlayAccessor.cs` — reflection wrapper for `LastPlayedBladeContentView` tile data

### Color Challenge (CampaignGraph) Fix
- CampaignGraph no longer misidentified as a PlayBlade overlay — treated as regular content page
- Blade state buttons (Btn_BladeIsClosed, Btn_BladeHoverClosed, Btn_BladeIsOpen) filtered from navigation
- PlayBladeHelper no longer intercepts Enter/Backspace on CampaignGraph
- Backspace exits CampaignGraph via NavigateToHome (game has no native back-to-PlayBlade path)
- Files: `PanelStateManager.cs`, `ElementGroupAssigner.cs`, `GeneralMenuNavigator.cs`

### PlayBlade Fixes
- Fixed stale PlayBladeState when blade GameObject is destroyed during page transition (entering events via Events tab showed empty screen)
- Fixed Backspace not working when game gets stuck in "Waiting for server" loading state
- Fixed PlayBlade auto-entry into content group being overridden by group restore during tab switch (debounce timing issue)
- Fixed Backspace from Events play options going to group level instead of back to tabs (HandleBackspace now checks group type directly instead of unreliable IsPlayBladeContext flag)

### Context System Removed
- Removed legacy context system (ContextManager, GameContext, INavigableContext, Contexts/) — fully superseded by the navigator system
- Removed stale "Main Menu menu. 7 options" announcements on scene change
- Removed unused P/D/S shortcut scoping and dead navigation forwarding code
- F2 "Announce current screen" moved to F3, reimplemented using navigator's ScreenName
- GeneralMenuNavigator now announces "Waiting for server" when the game's loading panel overlay is active

### Loading Screen Navigator
- New `LoadingScreenNavigator` for transitional screens (priority 65)
- **Game Loading**: Announces status messages during startup (e.g., "Starting...", "Waiting for server...")
- **Match End**: Announces victory/defeat result, rank info, navigable buttons (Continue, View Battlefield, Settings)
- **PreGame/Matchmaking**: Announces "Searching for match" with live timer, cycling hints, Cancel and Settings buttons
- Scene-scoped element discovery prevents cross-scene contamination from duel leftovers
- Polling-based element discovery handles late-loading UI (animations, network responses)
- Backspace shortcut: Continue (match end) or Cancel (matchmaking)
- Replaced broken PreBattleNavigator and fixed MatchEndScene handling in GeneralMenuNavigator
- CardInfoNavigator now deactivated on scene change (prevents stale card reading after duel)

### Browser Fixes (Scry, Surveil, London Mulligan)
- Fixed card activation in Scry/Surveil/London browsers using correct game APIs
- Browser card movement now uses drag simulation (HandleDrag/OnDragRelease) instead of RemoveCard/AddCard
- Scry uses card reordering around placeholder, matching how the game processes submissions

### Duel Navigation
- Tab/Enter navigation for prompt button choices (sacrifice, pay cost, etc.)
- Fixed first Tab in duel navigating to emote panel instead of game elements
- Fixed damage assignment browser by prioritizing discovered buttons over PromptButton
- Scoped browser button discovery to scaffold to fix villainous choice browser
- Replaced keyword-based WorkflowBrowser detection with structural check (language-independent)

### Deck Builder
- Card info refreshes after adding/removing cards (Owned/InDeck values update immediately)
- Fixed Tab from search field landing on wrong element instead of Collection
- Collection position resets to first card on page change
- Deck Info group with 2D sub-navigation for deck statistics (card counts, mana curve)

### Installer
- Fixed update check never detecting newer versions (assembly version was always 1.0.0.0)
- Fixed version comparison treating "0.4" and "0.4.0.0" as different versions

---

## v0.4.6 - 2026-02-06

### Card Info Improvements in Deck Builder
- Collection cards now show "Collection: Owned X, In Deck Y" info block (via `PagesMetaCardView._lastDisplayInfo` reflection)
- Deck list cards with unowned copies now announce "Quantity: X, missing" (via `MetaCardView.ShowUnCollectedTreatment` field)

## v0.4.5 - 2026-02-06

### CardPoolAccessor - Direct Collection Page API
- New `CardPoolAccessor` class wraps game's `CardPoolHolder` via reflection
- Collection cards now read from `_pages[1].CardViews` (only current visible page)
- Page navigation uses `ScrollNext()` / `ScrollPrevious()` directly instead of searching for UI buttons
- Page announcements: "Page X of Y" on navigation, "First page" / "Last page" at edges
- Eliminated label-based page filtering system (SaveCollectionCardsForPageFilter, ApplyCollectionPageFilter)
- Fallback to hierarchy scan if CardPoolHolder not found

### Performance Improvements
- Reduced search rescan delay from 30 frames to 12 frames (~645ms at ~18fps game rate)
- Reduced page rescan delay from 20 frames to 8 frames with IsScrolling() short-circuit
- Removed `LogAvailableUIElements()` call from PerformRescan (was 500-750ms debug dump on every rescan)
- UI dump now only runs once per screen in DetectScreen, not on every rescan

### Bug Fixes
- Collection search now shows correct cards (only current page, no offscreen contamination)
- Page navigation no longer requires finding page buttons by name/label matching

### Technical
- `CardPoolAccessor.cs` - Static class caching reflection members for CardPoolHolder
- `GeneralMenuNavigator.cs` - Rewritten `FindPoolHolderCards()`, `ActivateCollectionPageButton()`, page rescan mechanism
- `GroupedNavigator.cs` - Removed label-based filter fields and methods
- `CardDetector.cs` - Added `CardPoolAccessor.ClearCache()` in cache clearing
- `BaseNavigator.cs` - Reduced `_pendingSearchRescanFrames` from 30 to 12

---

## v0.4.4 - 2026-02-05

### Deck Builder Search Field Support
- Search input field in deck builder Filters group now triggers collection rescan after exiting
- Type search term, press Tab to navigate to Collection with filtered results
- Announces "Search results: X cards" after filter applies
- Uses delayed rescan (~500ms) to allow game's filter animation to complete

### Technical
- `ExitInputFieldEditMode()` detects search fields by name and schedules delayed rescan
- `_suppressNavigationAnnouncement` flag prevents announcing stale cards before rescan
- `ForceRescanAfterSearch()` override in GeneralMenuNavigator counts only Collection group items
- `onEndEdit` event invoked when deactivating input fields to trigger game callbacks

---

## v0.4.3 - 2026-02-05

### Booster Chamber (Packs Screen) Overhaul
- Pack carousel now treated as single navigable element with Left/Right arrow navigation
- Packs announced as "PackName (count), X of Y, use left and right arrows"
- Each pack plays its own ambient music when centered (proper music switching via PointerExit)
- Wildcard vault progress bars now visible as standalone elements
- Disabled grouped navigation for BoosterChamber (flat list is more appropriate)

### Pack Set Names
- Added set code extraction from `SealedBoosterView.SetCode` property
- Pack names now show actual set names (e.g., "Aetherdrift (3)") instead of generic labels
- Set code to name mapping for known sets (Foundations, Aetherdrift, Duskmourn, etc.)

### Technical
- Added `SimulatePointerExit()` to UIActivator for proper element deselection
- Booster carousel state tracking (`_boosterPackHitboxes`, `_boosterCarouselIndex`)
- `HandleBoosterCarouselNavigation()` handles Left/Right with music switching
- `HandleCarouselArrow()` override routes to booster carousel when appropriate

---

## v0.4.2 - 2026-02-04

### New Navigator: RewardPopupNavigator
- Created dedicated `RewardPopupNavigator` for rewards popup handling (mail claims, store purchases)
- Priority 86 - preempts GeneralMenuNavigator when rewards popup appears
- Automatic rescan mechanism handles delayed reward content loading
- Full navigation support for cards, packs, currency, card sleeves

### NavigatorManager Preemption
- Added preemption support in `NavigatorManager.Update()`
- Higher-priority navigators can now take over from active lower-priority ones
- Enables overlays/popups to properly intercept navigation

### Code Cleanup
- Removed duplicate rewards code from `GeneralMenuNavigator`
- Removed `GetRewardsContainer()` from `OverlayDetector` (now in RewardPopupNavigator)
- Updated documentation with lessons learned about extracting navigators

### Documentation
- Updated MOD_STRUCTURE.md with RewardPopupNavigator
- Updated SCREENS.md Rewards Popup section
- Added "Extracting Navigators from Existing Code" section to BEST_PRACTICES.md

---

## v0.4.1 - 2026-02-03

### Mailbox Accessibility
- Full keyboard navigation for Mailbox/Inbox screen
- Two-level navigation: mail list and mail content views
- When viewing mail list: navigate between mails with Up/Down
- When viewing mail content: see title, body text, and action buttons (Claim, More Info)
- Backspace in mail content returns to mail list
- Backspace in mail list closes Mailbox and returns to Home
- Mailbox items announce with proper title extraction via `TryGetMailboxItemTitle()`
- Fixed Nav_Mail button activation (onClick had no listeners, now invokes `NavBarController.MailboxButton_OnClick()`)

### Rewards/Mastery Screen
- Added `ProgressionTracksContentController` to content controller detection
- Backspace navigation now closes Rewards screen and returns to Home
- Screen displays as "Rewards" in announcements

### Technical
- Split `ElementGroup.Mailbox` into `MailboxList` and `MailboxContent` for proper filtering
- Added `IsMailContentVisible()` to detect when a specific mail is opened
- Added `IsInsideMailboxList()` and `IsInsideMailboxContent()` filters
- Added `CloseMailDetailView()` to close mail and return to list
- Harmony patch for `ContentControllerPlayerInbox.OnLetterSelected()` to detect mail opening
- Fixed PlayBlade bypass to only apply to actual PlayBlade elements (not Mailbox)
- Added `IsInsidePlayBladeContainer()` check to prevent bypass affecting other panels
- PanelStatePatch patches `NavBarController.MailboxButton_OnClick()` and `HideInboxIfActive()`
- Added screen name mapping for ProgressionTracksContentController in MenuScreenDetector

---

## v0.4 - 2026-02-02

### New Features

#### NPE Tutorial Accessibility
- NPE objective stages (Stage I, II, III, etc.) now readable with completion status
- Automatic detection of "Completed" status when stage checkmark is shown
- Dynamic button detection on NPE screen (e.g., "Play" button appearing after dialogue)
- GeneralMenuNavigator yields to NPERewardNavigator when reward popup opens

#### Mana Pool Tracking
- Press A key during duels to announce current floating mana
- Mana announced as "2 Green, 1 Blue" format
- Tracks mana production events in real-time

#### Deck Builder Improvements
- Card add/remove functionality with Enter key
- Deck list navigation with cards properly detected
- Fixed deck list cards not appearing when MainDeck_MetaCardHolder is inactive
- Fixed deck folder navigation: Enter expands folders, Backspace collapses
- Icon button labels extracted from element names (Edit, Delete, Export)

#### Collection Navigation
- Page Up/Page Down for collection page navigation
- Filter to show only newly added cards after page switch
- Group state preserved across page changes
- Fixed flavor text lookup for collection cards

#### PlayBlade Navigation
- Fixed Blade_ListItem buttons (Bot-Match, Standard) not visible in FindMatch
- Event page Play button now included in navigation
- Fixed navigation hierarchy after tab activation

### Bug Fixes

#### PlayBlade Folder Navigation
- Fixed Enter key on folder toggles activating wrong element (e.g., Bot-Match instead of folder)
- Root cause: `GetEnterAndConsume()` didn't check `EnterPressedWhileBlocked` flag, bypassing grouped navigation

#### Toggle/Checkbox Activation
- Fixed double-toggle on Enter key with frame-aware flag
- Fixed Enter key on toggles closing UpdatePolicies panel
- Fixed toggle activation and input field navigation sync issues
- Documented hybrid navigation approach for checkboxes

#### Input Fields
- Fixed input field auto-focus: Tab enters edit mode, arrows don't
- Improved edit mode detection for login forms

#### Popups
- Fixed popup Cancel button closing via SystemMessageManager
- Simplified popup dismissal logic

#### Other Fixes
- Fixed Settings menu showing 0 elements on Login scene
- Extract play mode names from element names instead of generic translations
- Improved objectives text extraction with full progress and reward info

### Technical
- Added TryGetNPEObjectiveText in UITextExtractor for NPE stage extraction
- Added periodic CustomButton count monitoring for NPE scene
- Added ValidateElements check for NPE rewards screen detection

---

## v0.3 - 2026-01-29

### New Features

#### Objectives & Progress Groups (Home Screen)
- New Objectives subgroup within Progress group for quests and daily/weekly wins
- Progress indicators (objectives, battle pass, daily wins) now navigable
- Subgroup navigation: Enter to drill into Objectives, Backspace to return to Progress
- Quest text displayed with progress (e.g., "Cast 20 black or red spells, 5/15")

#### Subgroup Navigation System
- Groups can now contain nested subgroups for better organization
- Subgroup entries appear as "GroupName, X items" within parent group
- Enter on subgroup entry navigates into it
- Backspace from subgroup returns to parent group (not group list)
- Technical: SubgroupType field, _subgroupElements storage, enter/exit handling

#### NPE (New Player Experience) Reward Screen
- New dedicated NPERewardNavigator for card unlock screens
- Left/Right arrows navigate between unlocked cards and Take Reward button
- Up/Down arrows read card details (name, type, mana cost, rules text)
- Backspace activates Take Reward button for quick dismissal

#### PlayBlade & Match Finding
- Complete PlayBlade navigation with tabs, game modes, and deck folders
- Auto-play after deck selection in ranked/standard queues
- Deck selection properly preserved during match workflow
- Centralized PlayBlade logic with clear state management

#### Deck Builder & Collection
- Collection cards now navigable with Left/Right arrows
- Card info reading with Up/Down arrows in collection view
- Page Up/Page Down for collection page navigation
- Complete card info: name, mana cost, type, P/T, rules text, flavor text, rarity, artist
- Placeholder cards (GrpId = 0) filtered out from navigation
- Group state preserved across page changes
- Deck action navigation (Delete, Edit, Export) with arrow keys
- Fixed back navigation with Backspace in deck builder
- Tab/Shift+Tab cycles between Collection, Filters, and Deck groups (auto-enters)
- Number keys 1-0 activate filter options 1-10 directly
- Page navigation shows only newly added cards (not entire page)
- Color filters, advanced filters, and search controls grouped into Filters

#### Element Grouping System
- Hierarchical menu navigation with element groups
- Play and Progress groups on home screen
- Color filters as standalone groups
- Single-element groups display cleanly

#### Settings Menu Everywhere
- Settings menu accessible via Escape in all scenes
- Works in menus, duels, drafts, and sealed
- Dedicated SettingsMenuNavigator with popup support
- Logout confirmation and other popups fully navigable

### Bug Fixes

#### Input Fields & Dropdowns
- Fixed input field edit mode detection (selected vs focused states)
- Fixed Tab navigation skipping or announcing wrong fields
- Fixed dropdown auto-open when navigating with arrow keys
- Escape and Backspace properly close dropdowns
- Fixed double announcements when navigating to dropdowns
- Backspace in input fields announces deleted characters

#### Popup & Button Activation
- Fixed popup button activation and EventSystem selection sync
- Fixed Settings menu popup navigation (logout confirmation)
- Improved SystemMessageButtonView method detection

#### Duel Improvements
- Improved announcements for triggered/activated abilities
- Enhanced attacker announcements with names and P/T
- Fixed "countered" vs "resolved" detection for spells
- Fixed combat state display during Declare Attackers/Blockers

#### PlayBlade Navigation
- Fixed group restore overwriting PlayBlade auto-entries after tab activation
- Tab→Content→Folders hierarchy now works correctly during blade close/open cycles
- Group restore skipped in PlayBlade context to prevent interference with navigation flow

### Technical
- Exclude Options_Button from navigation (accessible via Escape)
- Add TooltipTrigger debug logging for future tooltip support
- Document TooltipTrigger component structure in GAME_ARCHITECTURE.md
- NullClaimButton activation via NPEContentControllerRewards.OnClaimClicked_Unity

---

## v0.2.7 - 2026-01-28

### Bug Fixes
- **Dropdown auto-open on navigation**: Fixed dropdowns auto-opening when navigating to them with arrow keys
  - MTGA auto-opens dropdowns when they receive EventSystem selection
  - Now uses actual `IsExpanded` property from dropdown components instead of focus-based assumptions
  - Auto-opened dropdowns are immediately closed, user must press Enter to open
  - Dropdown suppression handled by DropdownStateManager
  - See Technical Debt section in KNOWN_ISSUES.md for details

- **Dropdown closing**: Escape and Backspace now properly close dropdowns on login screens
  - Previously Escape triggered back navigation instead of closing the dropdown
  - Backspace now works as universal dismiss key for dropdowns
  - Announces "Dropdown closed" when dismissed

- **Input field edit mode detection**: Fixed inconsistent edit mode behavior
  - Game auto-focuses input fields on navigation; mod now properly detects this
  - Separated "selected" state (field navigated to) from "focused" state (caret visible)
  - Escape now properly exits edit mode without triggering back navigation
  - Arrow key reading only activates when field is actually focused
  - KeyboardManagerPatch blocks Escape when on any input field (selected or focused)

- **Input field content reading**: Fixed input fields not announcing their content when navigating
  - Added fallback to `textComponent.text` when `.text` property is empty
  - Added support for legacy Unity `InputField` (not just TMP_InputField)
  - Content now reads correctly when Tab/Escape exits input field

- **Tab navigation on Login screens**: Tab and arrow keys now navigate the same list consistently
  - Tab key is now consumed to prevent game's Tab handling from interfering
  - Disabled grouped navigation on Login scene (not needed for simple forms)
  - Fixed double-navigation issue where game and mod both moved on Tab press

### Technical
- `UIFocusTracker.IsAnyDropdownExpanded()` queries actual `IsExpanded` property via reflection
- `UIFocusTracker.GetExpandedDropdown()` returns currently expanded dropdown for closing
- `BaseNavigator.CloseDropdownOnElement()` closes auto-opened dropdowns and sets suppression flags
- `UIFocusTracker.NavigatorHandlesAnnouncements` prevents duplicate announcements (set from NavigatorManager.HasActiveNavigator)
- `DropdownStateManager.SuppressReentry()` prevents dropdown mode re-entry after auto-close
- `BaseNavigator.HandleDropdownNavigation()` intercepts Enter (silent select) and Escape/Backspace (close)
- `BaseNavigator.SelectDropdownItem()` sets value via reflection without triggering `onValueChanged`
- `CloseActiveDropdown()` finds parent TMP_Dropdown/Dropdown/cTMP_Dropdown and calls `Hide()`
- Enter/Submit blocked from game in dropdown mode via `EventSystemPatch` and `KeyboardManagerPatch`
- `GetElementAnnouncement()` now handles legacy InputField and tries textComponent fallback
- Tab handling uses `InputManager.GetKeyDownAndConsume(KeyCode.Tab)` to block game processing
- `GeneralMenuNavigator.DiscoverElements()` disables grouped navigation when `_currentScene == "Login"`

**Files:** `BaseNavigator.cs`, `UIFocusTracker.cs`, `DropdownStateManager.cs`, `EventSystemPatch.cs`, `KeyboardManagerPatch.cs`, `GeneralMenuNavigator.cs`, `UITextExtractor.cs`, `SCREENS.md`

## v0.2.6 - 2026-01-27

### Bug Fixes
- Fix confirmation popups not navigable in Settings menu
  - Popups like logout confirmation now properly detected and announced
  - Popup message is read aloud (e.g., "Confirmation. Are you sure you want to log out?")
  - Popup buttons (OK/Cancel) navigable with arrow keys
  - Enter activates selected button
  - Backspace dismisses popup (finds cancel/close button)
  - After popup closes, navigation returns to Settings menu

### Technical
- SettingsMenuNavigator now subscribes to PanelStateManager.OnPanelChanged
- Added popup tracking state (_activePopup, _isPopupActive)
- DiscoverPopupElements() finds SystemMessageButtonView, CustomButton, and Button components
- ExtractPopupMessage() reads popup title/message for announcement
- DismissPopup() and FindPopupCancelButton() handle backspace dismissal

**Files:** `SettingsMenuNavigator.cs`

## v0.2.5 - 2026-01-27

### Bug Fixes (Popup Button - Still Not Working)

Three fixes attempted for popup button activation issue. Popup buttons (e.g., "Continue editing" / "Discard deck") still require two Enter presses despite these changes:

1. **Popup destruction detection during scene change**
   - `AlphaPanelDetector.CleanupDestroyedPanels()` now reports popups as closed when their GameObject is destroyed
   - Previously, destroyed popups were silently removed from tracking without notifying PanelStateManager
   - Uses `ReportPanelClosedByName()` since GameObject reference is null

2. **Enter key consumption in menu navigation**
   - `GeneralMenuNavigator` now uses `InputManager.GetEnterAndConsume()` instead of `Input.GetKeyDown()`
   - Prevents game from processing Enter on EventSystem's selected object (e.g., Nav_Decks) simultaneously
   - Enter key is marked as consumed so Harmony patch blocks it from game's KeyboardManager

3. **SystemMessageButtonView method name fix**
   - Changed from `OnClick()` to `Click()` - the actual method name on SystemMessageButtonView
   - Debug logging revealed available methods: `Init(SystemMessageButtonData, Action)` and `Click()`
   - `TryInvokeMethod` now tries `Click()` first, then `OnClick()`, then `OnButtonClicked()`

**Files:** `AlphaPanelDetector.cs`, `GeneralMenuNavigator.cs`, `UIActivator.cs`

## v0.2.4 - 2026-01-27

### New Features
- Add deck builder collection card accessibility
  - Collection cards now appear in navigable "Collection" group
  - Left/Right arrows navigate between cards
  - Up/Down arrows read card details (name, type, mana cost, rules text, etc.)
  - CardInfoNavigator automatically activated when focusing on cards

### Bug Fixes
- Fix DeckBuilderCollection group not appearing in group list
  - Added DeckBuilderCollection to groupOrder in GroupedNavigator
- Fix CardInfoNavigator not prepared for collection cards
  - Added UpdateCardNavigationForGroupedElement() helper method
  - Called after grouped navigation moves to prepare card reading

### Technical
- Changed UpdateCardNavigation() from private to protected in BaseNavigator
- Added card navigation integration to grouped navigation methods (MoveNext, MovePrevious, MoveFirst, MoveLast, HandleGroupedEnter)

## v0.2.3 - 2026-01-25

### New Features
- Add Settings menu accessibility during duels
  - Press Escape to open Settings menu in any scene (menus, duels, drafts, sealed)
  - New dedicated SettingsMenuNavigator handles all Settings navigation
  - Settings code removed from GeneralMenuNavigator for cleaner separation

### Architecture
- New overlay navigator integration pattern
  - Higher-priority navigators take control when overlays appear
  - Lower-priority navigators (DuelNavigator, GeneralMenuNavigator) yield via ValidateElements()
  - Uses Harmony-based PanelStateManager.IsSettingsMenuOpen for precise timing
  - Pattern documented in BEST_PRACTICES.md for future similar integrations

## v0.2.2 - 2026-01-25

### Bug Fixes
- Fix false "countered" announcements for resolving spells
  - Instants/sorceries going to graveyard after normal resolution no longer announced as "countered"
  - Only actual counterspells trigger "was countered" announcement
  - Added "countered and exiled" for exile-on-counter effects (Dissipate, etc.)

### Improvements
- Distinguish triggered/activated abilities from cast spells on stack
  - Abilities now announced as "[Name] triggered, [rules]" instead of "Cast [Name]"
  - Spells still announced as "Cast [Name], [P/T], [rules]"
- Enhanced attacker announcements when leaving Declare Attackers phase
  - Now announces each attacker with name and P/T
  - Example: "2 attackers. Sheoldred 4/5. Graveyard Trespasser 3/4. Declare blockers"

## v0.2.1 - 2026-01-25

### Bug Fixes
- Fix combat state display during Declare Attackers/Blockers phases
  - Creatures no longer incorrectly show as "attacking" or "blocking" before being assigned
  - Game pre-creates IsBlocking on all potential blockers (inactive) - now correctly checks active state
  - Display checks active state while internal counting checks existence (for token compatibility)

### Improvements
- Add "can attack" state during Declare Attackers phase (matches "can block" pattern)
- Combat states now correctly show:
  - Attackers: "can attack" → "attacking"
  - Blockers: "can block" → "selected to block" → "blocking"
- Remove unused debug field

## v0.2 - 2026-01-24

### Bug Fixes
- Fix attacker and blocker counting for tokens
  - Tokens with inactive visual indicators are now correctly counted
  - Previously "5 attackers" could be announced as "2 attackers"
- Fix life announcement ownership ("you gained" vs "opponent gained")
- Remove redundant ownership from token creation announcements
- Fix backspace navigation in content panels (BoosterChamber, Profile, Store, etc.)
- Fix rescan not triggering when popups close
- Fix popup detection and double announcements

### New Features
- Add T key to announce current turn and phase
- Add vault progress display in pack openings
  - Shows "Vault Progress +99" instead of "Unknown card" for duplicate protection
- Add debug tools: F11 (card details), F12 (UI hierarchy) - documented in help menu

### Improvements
- Major panel detection overhaul with unified alpha-based system
- New PanelStateManager for centralized panel state tracking
- Simplified GeneralMenuNavigator: removed plugin architecture, extracted debug helpers
- Improved PlayBlade detection and Color Challenge navigation
- Improved button activation reliability

### Documentation
- Updated debug keys in help menu
- Documented architecture improvements
- Updated known issues

## v0.1.4.1 - 2026-01-21

- Fix NPE rewards "Take Reward" button not appearing in navigation

## v0.1.3 - 2026-01-21

- Add BoosterOpenNavigator for pack opening accessibility
- Fix blocker tracking reset during multiple blocker assignments
- Fix arrow keys navigating menu buttons in empty zones
