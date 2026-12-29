# MTGA Screen Reference

Quick reference for special screens requiring custom navigation.

## Global Overlays

### Settings Menu
**Navigator:** `SettingsMenuNavigator`
**Priority:** 90 (highest - works in all scenes including duels)

Settings panel accessible from any screen via NavBar settings button or in-duel menu.

**Submenus:**
- Content - MainMenu
- Content - Gameplay
- Content - Graphics
- Content - Audio

**Navigation:**
- Up/Down arrows: Navigate settings items
- Left/Right arrows: Adjust sliders/steppers
- Enter: Activate buttons, toggle checkboxes
- Backspace: Close settings / go back to previous submenu

**Technical Notes:**
- Detects via `PanelStateManager.IsSettingsMenuOpen`
- Works in both Login scene (no content panels) and main game
- Higher priority than DuelNavigator ensures settings work during gameplay

### Help Menu
**Navigator:** `HelpNavigator`
**Trigger:** F1 key (toggle)

Modal overlay that blocks all other input while active. Displays navigable list of all keyboard shortcuts organized by category.

**Navigation:**
- Up/Down arrows (or W/S): Navigate through help items
- Home/End: Jump to first/last item
- Backspace or F1: Close menu

**Categories:**
- Global shortcuts
- Menu navigation
- Zones in duel (combined yours/opponent entries)
- Duel information
- Card navigation in zone
- Card details
- Combat
- Browser (Scry, Surveil, Mulligan)

All strings are localization-ready in `Core/Models/Strings.cs`.

### Modal Overlays (What's New, Announcements)
**Navigator:** `OverlayNavigator`
**Priority:** 85

Handles modal popups that appear over other content, blocking interaction until dismissed.

**Detected Overlay Types:**
- What's New carousel (game updates)
- Announcements

Note: Reward popups are handled by `RewardPopupNavigator` (see below).

**Detection:** Looks for `Background_ClickBlocker` GameObject

**Navigation:**
- Left/Right arrows: Navigate carousel pages (What's New)
- Enter: Activate buttons
- Backspace: Dismiss overlay

### Navbar Currency Labels
Nav_Coins and Nav_Gems buttons announce "Gold: amount" / "Gems: amount". Nav_WildCard reads per-rarity wildcard counts and vault progress from tooltip text. These buttons appear in appropriate screens (home, deck builder, booster chamber).

### Extended Card Info (I Key)
The I key opens a navigable modal menu showing individual ability texts and linked face info for the currently focused card. Works in all screens (deck builder, collection, store, draft, duel) - not limited to duels. When outside duels, extracts abilities directly from card model. Each keyword or ability is a separate navigable entry. Navigate with Up/Down, close with I/Backspace/Escape.

## Login Flow

All Login scene panels are handled by `GeneralMenuNavigator` with automatic panel detection.

### WelcomeGate Screen
**Panel:** `Panel - WelcomeGate_Desktop_16x9(Clone)`
**Navigator:** `GeneralMenuNavigator` (WelcomeGateNavigator deprecated January 2026)

Elements discovered automatically:
- Settings button
- Register button (CustomButton)
- Login button (CustomButton)
- Help button

### Login Panel
**Panel:** `Panel - Log In_Desktop_16x9(Clone)`
**Navigator:** `GeneralMenuNavigator` (was LoginPanelNavigator, deprecated January 2026)

Elements discovered automatically:
- Settings button (icon, labeled from parent name)
- Email input field (TMP_InputField)
- Password input field (TMP_InputField with password masking)
- Remember me toggle (labeled from parent "Toggle - Remember Me")
- Log In button (CustomButton)
- Privacy links

### Registration Panel
**Panel:** `Panel - Register_Desktop_16x9(Clone)` (and related panels)
**Navigator:** `GeneralMenuNavigator`

Elements discovered automatically:
- Birth month dropdown (cTMP_Dropdown)
- Birth day dropdown (cTMP_Dropdown)
- Birth year dropdown (cTMP_Dropdown)
- Country dropdown (cTMP_Dropdown)
- Experience dropdown (cTMP_Dropdown)
- Language dropdown (TMP_Dropdown)
- Various buttons

**Note:** Registration has auto-advance behavior where selecting a dropdown value automatically opens the next dropdown. See KNOWN_ISSUES.md.

### Login Panel Detection
Login scene panels are detected by `MenuPanelTracker.DetectLoginPanels()` which looks for active GameObjects matching patterns like "Panel - WelcomeGate", "Panel - Log In", "Panel - Register", etc. under the PanelParent container.

### Input Field Navigation
- **Tab** navigates to input fields and auto-enters edit mode (traditional behavior)
- **Arrow keys** navigate to input fields but do NOT auto-enter edit mode (press Enter to edit)
- While editing: type normally, Arrow Up/Down reads content, Arrow Left/Right reads character at cursor
- Press **Escape** to stop editing and return to navigation (announces "Exited edit mode")
- Press **Tab** to stop editing and move to next element

Note: MTGA auto-focuses input fields when navigated to. Tab navigation allows this auto-focus, while arrow navigation deactivates it for dropdown-like behavior.

### Dropdown Navigation
Dropdowns (TMP_Dropdown and cTMP_Dropdown) are detected and classified automatically.

**Dropdown edit mode** is tracked by observing focus state:
- When focus is on a dropdown item ("Item X: ..."), the mod blocks its own navigation and lets Unity handle arrow keys
- When focus leaves dropdown items, normal navigation resumes
- This handles both manual dropdowns (Enter to open, Enter to select) and auto-advancing dropdowns

**Closing dropdowns:**
- Press **Escape** or **Backspace** to close a dropdown without navigating back
- Press **Enter** on an item to select it and close the dropdown

**Password Masking:**
Password fields announce "has X characters" instead of actual content for privacy.

**Tab Navigation Fallback:**
If Unity's Tab navigation gets stuck (broken selectOnDown links), UIFocusTracker provides fallback navigation to next Selectable.

**Known Issue:**
Back button (Button_Back) does not respond to keyboard activation. See KNOWN_ISSUES.md.

### Code of Conduct
**Navigator:** Default navigation (CodeOfConductNavigator deprecated January 2026)

Terms/consent checkboxes screen. Unity's native Tab navigation works correctly here.

## Booster Chamber (Packs Screen)

### Pack Selection Screen
**Controller:** `ContentController - BoosterChamber_v2_Desktop_16x9(Clone)`
**Navigator:** `GeneralMenuNavigator`

The Booster Chamber screen displays available booster packs in a horizontal carousel with wildcard vault progress indicators.

**Elements (flat navigation, no groups):**
- Wildcard progress bars (`ObjectiveGraphics` in `WildcardProgressUncommon`/`Wildcard Progress Rare`) - Shows vault fill percentage
- Open All button (`Button_OpenMultiple`) - Opens all packs at once
- Nav_WildCard button - Shows per-rarity wildcard counts and vault progress
- Pack carousel (single element) - All packs combined into one navigable carousel element

**Pack Carousel:**
The pack carousel is a special element that combines all pack hitboxes into a single navigable unit:
- Announced as "PackName (count), X of Y, use left and right arrows"
- Left/Right arrows navigate between packs (centers the selected pack)
- Each pack has its own ambient music that plays when centered
- Enter opens the currently centered pack

**Navigation:**
- Up/Down arrows: Navigate between wildcard progress, Open All button, and pack carousel
- Left/Right arrows (on carousel): Navigate between packs
- Enter: Activate current element (open pack when on carousel)

**Technical Notes:**
- Grouped navigation is disabled for BoosterChamber (flat list navigation)
- Pack hitboxes (`Hitbox_BoosterMesh`) are collected into `_boosterPackHitboxes` list
- Single carousel element created with `CarouselInfo.HasArrowNavigation = true`
- `SimulatePointerExit()` sent to old pack before clicking new pack (stops music overlap)
- Pack names extracted via `UITextExtractor.TryGetBoosterPackName()` using `SealedBoosterView.SetCode`
- Set codes mapped to friendly names (e.g., "ACR" → "Aetherdrift")

### Pack Contents Screen
**Navigator:** `BoosterOpenNavigator`
**Priority:** 80

After clicking a pack, all cards appear face-down for the user to reveal one by one, matching the sighted card-by-card reveal experience.

**Detection:**
- BoosterChamber controller active with `_cardsToOpen` populated
- Uses `BoosterOpenToScrollListController` as authoritative source (not UI element names)

**Elements Detected:**
- All cards from opened pack (face-down initially, revealable with Enter)
- Vault progress markers (duplicate protection, e.g., "+99")
- Continue/Done button (appears after all cards revealed)
- Close button (ModalFade background)

**Navigation:**
- Left/Right arrows: Navigate between cards (commons first, rare last)
- Up/Down arrows: Read card details (via CardNavigator)
- I key: Extended card info (keyword descriptions, other faces)
- Enter: Flip hidden card to reveal, or activate button
- Home/End: Jump to first/last card
- Backspace: Close pack contents

**Card Reveal Flow:**
1. Pack animation is auto-skipped (blind users don't benefit from visual reveals)
2. AutoReveal is cleared so ALL cards spawn face-down
3. Cards ordered right-to-left: commons first, rare/mythic last (natural dramaturgy)
4. User flips each card with Enter, card name announced on reveal
5. After all cards revealed, "Continue" button appears

**Technical Notes:**
- Reads `_onScreenboosterCardHoldersWithIndex` dictionary from controller via reflection
- Uses `CardViews[0]` (BoosterMetaCardView) as navigable element for card info extraction
- Auto-skips animation by calling `StopBoosterOpenAnimationSequence()` when `_animationSequenceActiveField` becomes true
- Periodic rescan every 0.5s until cards appear (~2.5s after pack opening due to 3D animation event)
- ForceRescan preserves cursor position (matches by GameObject reference) and suppresses redundant announcements
- Vault progress text only extracted from active elements to avoid phantom text from prefab structure

## Deck Management

### Deck Management Screen
**Controller:** `DeckManagerController`
**Navigator:** `GeneralMenuNavigator`

The Deck Management screen shows all decks organized into folders (My Decks, Starter Decks, Brawl Sample Decks).

**Groups:**
- `New Deck` - Create a new deck (standalone)
- `Alle Decks` - Format filter dropdown (standalone)
- `Import Deck` - Import deck from clipboard (standalone)
- `Sammlung` - Open collection (standalone)
- `Filters` - Color checkboxes, search, sort order
- Folder groups (My Decks, Starter Decks, Brawl Sample Decks) - Expandable deck lists

**Navigation:**
- Arrow Up/Down: Navigate between groups
- Enter on folder: Open folder to browse decks inside
- Enter on deck: Select the deck (clicks it)
- Right Arrow on deck: Open actions menu (Rename, Edit, Details, Favorite, Clone, Export, Delete)
- Backspace: Exit folder or go back

**Deck Validity Status:**
Deck announcements include validity status when a deck has issues:
- "invalid deck", "N invalid cards", "missing cards", "missing cards, craftable", "invalid companion", "unavailable"
- Right arrow on an invalid deck reads the detailed reason (localized tooltip with banned card counts, wildcard costs, companion issues)

**Deck Actions (Right Arrow menu):**
Deck-specific toolbar buttons (Edit, Delete, Export, Favorite, Clone, Details) are hidden from top-level navigation since they require a deck to be selected. They are accessible via the Right Arrow actions menu on each deck entry.

**Technical Notes:**
- Deck-specific buttons live in `DeckManager_Desktop_16x9(Clone)/SafeArea/MainButtons/`
- Standalone buttons (Import, Sammlung/Collection) are whitelisted and kept in top-level navigation
- All other MainButtons children are filtered from navigation and attached as actions on deck entries
- Deck entries are paired with their TextBox rename buttons for the Rename action

## Deck Builder

### Deck Builder Screen
**Controller:** `WrapperDeckBuilder`
**Navigator:** `GeneralMenuNavigator`

The Deck Builder screen allows editing deck contents with access to the card collection.

**Elements Detected:**
- Collection cards in `PoolHolder` - Cards available to add to deck (grid view)
- Deck list cards in `MainDeck_MetaCardHolder` - Cards currently in deck (compact list view)
- Filter controls (color checkboxes, type filters, search)
- "Fertig" (Done) button

**Groups:**
- `DeckBuilderCollection` - Collection card grid (when browsing collection without a deck)
- `DeckBuilderSideboard` - Sideboard cards. In constructed this is the list that replaces the deck list while the Sideboard toggle is on; in draft/sealed it is the non-MainDeck holder inside `MetaCardHolders_Container`
- `DeckBuilderDeckList` - Deck list cards (compact list with quantities)
- `DeckBuilderInfo` - Deck statistics (card count, types, mana curve) with 2D sub-navigation
- `Filters` - Color checkboxes, type filters, advanced filters
- `Content` - Header controls (Sideboard toggle, deck name, etc.)
- `Progress` - Nav_WildCard button (wildcard counts and vault progress)

**Navigation:**
- Arrow Up/Down: Navigate between groups and elements
- Tab/Shift+Tab: Cycle between groups (Collection/Sideboard, Deck List, Deck Info, Filters) and auto-enter
- Enter on group: Enter the group to navigate individual items
- Backspace: Exit current group, return to group list

**Collection Card Navigation (DeckBuilderCollection):**
- Left/Right arrows: Navigate between cards in collection grid
- Up/Down arrows: Read card details (name, mana cost, type, rules text, etc.)
- Enter: Add one copy of the card to deck (invokes OnAddClicked action)
- Home/End: Jump to first/last card
- Page Up/Down: Navigate collection pages via CardPoolAccessor (announces "Page X of Y")
- Ctrl+Page Up/Down: Jump between color sections in the game's own pool sort order
  (basic lands, White, Blue, Black, Red, Green, multicolor, colorless — artifacts and
  nonbasic lands sit in their color-identity section, colorless at the end). Boundaries
  are computed from `CardPoolHolder._cardDisplayInfos` (the full sorted pool), the jump
  scrolls via the game's `ScrollToPage`, and the landing announces "Section: card".
  See `DeckSectionProvider` + `SectionJump`.

**Deck List Navigation (DeckBuilderDeckList):**
- Left/Right arrows: Navigate between cards in deck list
- Up/Down arrows: Read card details (shows Quantity after Name)
- Enter: Remove one copy of the card from deck (fires the tile's TILE button → `OnRemoveClicked`)
- Ctrl+Enter: Add one more copy (fires the tile's TAG button → `OnAddClicked`), without going back to the collection
- Home/End: Jump to first/last card
- Ctrl+Page Up/Down: Jump between mana-value sections (the blade's own sort: mana values
  ascending, X spells after them, lands as the last section)

**Sideboard Navigation (DeckBuilderSideboard):**
The Sideboard toggle in the header does not open a second list — it swaps the whole deck blade
over to the sideboard (`DeckListView.ShowMainDeckOrSideboard`), deactivating
`MainDeck_MetaCardHolder` and activating `SideboardListCardHolder`. So while the toggle is on:

- The Deck List group disappears and the Sideboard group takes its place in the Tab cycle
- The Sideboard title panel announces the count ("Sideboard, 4 cards"), so an empty sideboard is still audible
- Left/Right arrows: Navigate between cards in the sideboard
- Up/Down arrows: Read card details (shows Quantity after Name)
- Enter: Remove one copy from the sideboard
- Ctrl+Enter: Add one more copy to the sideboard
- Shift+Enter: Open the card viewer popup, same as on any other deck builder card
- Home/End: Jump to first/last card
- Ctrl+Page Up/Down: Jump between mana-value sections, same as in the deck list
- Adding from the Collection group while the toggle is on adds to the sideboard, not the main deck

**Deck Info Navigation (DeckBuilderInfo):**
Tab-cyclable group providing live deck statistics with 2D sub-navigation.
Two rows navigable with Up/Down, individual entries within each row navigable with Left/Right.

- Row 1 (Cards): Card count (e.g., "35 von 60"), then type entries (e.g., "20 Creatures (56%)", "12 Others (33%)", "24 Lands (11%)"). Zero-count types are omitted.
- Row 2 (Mana Curve): CMC buckets ("1 or less: 4", "2: 8", ..., "6 or more: 2") and "Average: 3.5"

Navigation within Deck Info:
- Up/Down arrows: Switch between rows (announces row name + first entry)
- Left/Right arrows: Navigate individual entries within the current row
- Home/End: Jump to first/last entry in current row
- Enter: Refresh all data from game UI and re-announce current entry
- Tab/Shift+Tab: Cycle to other deck builder groups (Collection/Sideboard, Deck List, Filters)
- Backspace: Exit Deck Info back to group level

Card count is also announced automatically whenever a card is added to or removed from the deck.

**Card Add/Remove Behavior:**
- Adding a card from collection increases its quantity in deck (or adds new entry)
- Removing a card from deck decreases its quantity (or removes entry when qty reaches 0)
- After add/remove, UI rescans to update both collection and deck list
- Card count (e.g., "35 von 60") is announced after each add/remove
- Position is preserved within the current group (stays on same card index or nearest valid)

**Card Info Reading:**
When focused on a card, Up/Down arrows cycle through card information blocks:
- Name
- Quantity (deck list cards only - shows "X, missing" for unowned copies)
- Collection (collection cards only - "Owned X" or "Owned X, In Deck Y")
- Mana Cost
- Type
- Power/Toughness (creatures: "2/3"; planeswalkers: "Loyalty 4"; with counters: "2/3, 3 +1/+1")
- Rules Text (planeswalker abilities prefixed with loyalty cost: "+2: ability text")
- Flavor Text
- Artist

**Technical Notes:**
- Collection cards use `PagesMetaCardView` with Model-based detection + `_lastDisplayInfo` for owned/used quantities
- Deck list cards use `ListMetaCardView_Expanding` with GrpId-based lookup via `CardDataProvider`
- Every deck-blade tile splits into two buttons: `TileButton` (card name) → `OnRemoveClicked`, `TagButton` (the "4x" chip) → `OnAddClicked`. `DeckListView` routes both to `IsListViewSideboarding ? Sideboard : MainDeck`, so one pair of buttons serves both piles. `TagButton.enabled` is the authoritative gate (`ListCardUtility.SetButtonEnabled`); check it before firing
- Sideboard cards use the same `ListMetaCardView_Expanding` prefab, but `SideboardListCardHolder` has no public `CardViews` property — its tiles live in the private `_allModesListCardViews` field. `DeckCardProvider.GetHolderCardViews` handles both shapes
- `DeckCardProvider.GetSideboardHolder()` resolves the holder through `DeckListView.SideboardCardHolder` (public field) rather than by gameObject name; `IsListViewSideboarding()` reads its active state
- Deck list unowned detection via `MetaCardView.ShowUnCollectedTreatment` field (set by `SetDisplayInformation`)
- Quantity buttons (`CustomButton - Tag` showing "4x", "2x") are filtered to Unknown group
- Deck header controls (Sideboard toggle, deck name field) are in Content group
- Tab cycling skips standalone elements, only cycles between actual groups (deck builder card groups always remain proper groups even with 1 card)
- `DeckInfoProvider` reads deck statistics via reflection on `DeckCostsDetails` and `DeckMainTitlePanel`
- Deck data populated via `Pantry.Get<DeckBuilderModelProvider>().Model.GetFilteredMainDeck()` reflection chain
- `DeckBuilderInfo` group uses virtual elements (GameObject=null) with 2D sub-navigation (see element-grouping-feature.md)
- `CardPoolAccessor` accesses game's `CardPoolHolder` via reflection for direct page control
- `_pages[1].CardViews` returns only current visible page's cards (no offscreen contamination)
- `ScrollNext()` / `ScrollPrevious()` navigate pages directly instead of searching for UI buttons
- Page boundary: announces "First page" / "Last page" at edges, "Page X of Y" on navigation
- Fallback to hierarchy-based card scan if CardPoolHolder component not found

**Card Activation Implementation:**
- Collection cards (`PagesMetaCardView`): Bypasses CardInfoNavigator on Enter, invokes `OnAddClicked` action via reflection
- Deck list cards (`CustomButton - Tile`): Uses pointer simulation only (not both pointer + onClick to avoid double removal)
- After activation, triggers UI rescan via `OnDeckBuilderCardActivated()` callback
- `GroupedNavigator.SaveCurrentGroupForRestore()` preserves group AND element index within group
- Position restoration clamps to valid range if group shrunk (e.g., last card removed)

**MainDeck_MetaCardHolder Activation:**
The `MainDeck_MetaCardHolder` GameObject (which contains deck list cards) may be inactive when entering the deck builder without a popup dialog appearing first. `GameObject.Find()` only finds active objects, so the holder would not be found.

The fix in `DeckCardProvider.GetDeckListCards()`:
1. First tries `GameObject.Find("MainDeck_MetaCardHolder")` (fast, but only finds active objects)
2. If not found, searches ALL transforms including inactive ones via `FindObjectsOfType<Transform>(true)`
3. If found but inactive, activates it with `SetActive(true)`
4. Then proceeds to extract deck card data from the holder's components

This ensures deck list cards are always accessible regardless of the holder's initial active state.

**Known Limitations:**
- Quantity buttons may still appear in navigation (filter not fully working)

## NPE Screens

### Reward Chest Screen
**Container:** `NPE-Rewards_Container`
**Navigator:** `GeneralMenuNavigator`

Elements:
- `NPE_RewardChest` - Chest (needs controller reflection)
- `Deckbox_A` through `Deckbox_E` - Deck boxes (need controller reflection)
- `Hitbox_LidOpen` - Continue button (standard activation)

Special handling: Chest and deck boxes require `NPEContentControllerRewards` methods:
- Chest: `Coroutine_UnlockAnimation()` + `AwardAllKeys()`
- Deck box: `set_AutoFlipping(true)` + `OnClaimClicked_Unity()`

Note: `NPEMetaDeckView.Model` is null - no deck data available. These are placeholder boxes.

### Card Reveal Screen
Handled by `GeneralMenuNavigator`.

Cards detected via CardDetector. Enter on card activates CardInfoNavigator for detail browsing.

## Screen Detection

Navigators check for their screens in `TryActivate()`:
```csharp
var panel = GameObject.Find("Panel - Name(Clone)");
if (panel == null || !panel.activeInHierarchy)
    return false;
```

Only one navigator can be active. UIFocusTracker runs as fallback when no navigator is active.

## Transitional Screens

### Game Loading Screen (Startup)
**Navigator:** `LoadingScreenNavigator` (ScreenMode.GameLoading)
**Priority:** 65
**Scene:** `AssetPrep` (active scene during game startup/login)

The loading screen shown during game startup while connecting to servers. Displays status messages like "Starting..." or "Waiting for server...".

**Elements Detected:**
- InfoText status message from `AssetPrepScreen` component (dynamic, changes during loading)

**Navigation:**
- No interactive elements - status is read-only
- Status text changes are announced automatically as they occur

**Technical Notes:**
- Detects via `SceneManager.GetActiveScene().name == "AssetPrep"`
- Finds InfoText via reflection on `AssetPrepScreen.InfoText` field (TMP_Text)
- Caches TMP_Text reference across poll cycles (avoids repeated FindObjectsOfType)
- Polls every 0.5s with no timeout (keeps polling until scene changes)
- Announces text changes via AnnounceInterrupt when status text updates
- Rich text tags cleaned via regex before announcement
- Higher priority (65) than AssetPrepNavigator (5), handles normal loading
- AssetPrepNavigator only relevant for fresh-install download screens with active buttons
- Deactivates on scene change (e.g., MainNavigation after login)

### Server Loading Overlay (Main Menu)
**Navigator:** `GeneralMenuNavigator` (not a separate navigator)

When the game's loading panel overlay is active after scene transition (e.g., logging in, reconnecting), GeneralMenuNavigator announces "Waiting for server" once and defers activation until the overlay clears. Uses reflection on `MTGA.LoadingPanelShowing.IsShowing` static property.

### Match End Screen (Victory/Defeat)
**Navigator:** `LoadingScreenNavigator` (ScreenMode.MatchEnd)
**Priority:** 65
**Scene:** `MatchEndScene` (loaded additively after duel)

The victory/defeat screen shown after a duel ends. UI loads late (after animations).

**Elements Detected:**
- Match result text (Victory/Defeat/Draw keywords in TMP_Text)
- Rank info (Text_RankFormat + Text_Rank combined, e.g. "Constructed-Rang: Silber Stufe 4")
- View Battlefield button (`ViewBattlefieldButton`)
- ExitMatchOverlayButton (Continue - starts INACTIVE, appears after animation)
- Nav_Settings (global, from NavBar scene)

**Navigation:**
- Up/Down arrows: Navigate elements
- Enter: Activate buttons
- Backspace: Continue (clicks ExitMatchOverlayButton or simulates screen center click)
- F3: Announce current screen

**Technical Notes:**
- Scene-scoped search via `scene.GetRootGameObjects()` to avoid duel leftover elements
- CanvasGroup filtering (`alpha <= 0 || !interactable`) for invisible duel buttons
- Uses EventTrigger-based buttons (not Button/Selectable) - activated via `SimulatePointerClick`
- 0-element activation pattern with polling (UI loads after scene, not with it)
- Polls every 0.5s for up to 10s for late-loading elements
- MatchEndScene added to GeneralMenuNavigator's ExcludedScenes
- CardInfoNavigator deactivated on scene change to prevent stale card reading

### PreGame Screen (Matchmaking Queue)
**Navigator:** `LoadingScreenNavigator` (ScreenMode.PreGame)
**Priority:** 65
**Scene:** `PreGameScene` (loaded between clicking Play and DuelScene)

The VS/matchmaking screen shown while waiting for an opponent. Contains timer, gameplay hints, and cancel button.

**Elements Detected:**
- TipsLabel (cycling flavor text/gameplay hints via CyclingTipsView)
- Timer (text_queue_detail + text_timer combined, e.g. "Aktuelle Wartezeit: 0:05")
- text_MatchFound ("Ready!" when opponent found)
- Button_Cancel (CustomButton, becomes active after initial animation)
- Nav_Settings (global)

**Navigation:**
- Up/Down arrows: Navigate elements
- Enter: Activate buttons (Cancel, Settings)
- Backspace: Cancel matchmaking

**Technical Notes:**
- Scene-scoped search within PreGameScene root objects
- Targeted element discovery by name (not generic TMP_Text sweep)
- Timer label updates on each poll cycle (0.5s) without re-announcing
- Filters placeholder text ("Description description...") from initial load
- Filters player name text (text_playerName, text_playerDetails) as not useful
- TipsLabelSpecial filtered (duplicate of TipsLabel)
- Polling continues for entire PreGame duration (no timeout) for timer updates
- Navigation position preserved across poll cycles
- PreGameScene added to GeneralMenuNavigator's ExcludedScenes
- ~14-18 seconds typical wait time before DuelScene loads

## DuelScene

After the PreGame screen, the game transitions to active gameplay.

### Duel Gameplay
**Navigator:** `DuelNavigator` + `ZoneNavigator`

Active gameplay with zones and cards.

**Zone Navigation (via ZoneNavigator):**
- C - Your hand (Cards)
- G - Your graveyard
- X - Your exile
- S - Stack
- Shift+G - Opponent graveyard
- Shift+X - Opponent exile

**Battlefield Navigation (via BattlefieldNavigator):**
- B - Your creatures
- A - Your lands
- R - Your non-creatures (artifacts, enchantments, planeswalkers)
- Shift+B - Opponent creatures
- Shift+A - Opponent lands
- Shift+R - Opponent non-creatures
- Shift+Up/Down - Switch between battlefield rows

**Info Shortcuts:**
- T - Announce turn number and active player
- L - Announce life totals
- K - Counter info on focused card (loyalty, +1/+1 counters, etc.)
- M - Your land summary (total count + untapped lands grouped by name)
- Shift+M - Opponent land summary
- V - Enter player info zone (portrait navigation)
- D - Your library count
- Shift+D - Opponent library count
- Shift+C - Opponent hand count

**Card Navigation:**
- Left/Right arrows - Move between cards in current zone/row
- Up/Down arrows - Read card details (via CardInfoNavigator)
- Home/End - Jump to first/last card in zone

**Zone Holders (GameObjects):**
- `LocalHand_Desktop_16x9` - Your hand
- `BattlefieldCardHolder` - Battlefield (both players)
- `LocalGraveyard` / `OpponentGraveyard` - Graveyards
- `ExileCardHolder` - Exile zone
- `StackCardHolder_Desktop_16x9` - Stack
- `LocalLibrary` / `OpponentLibrary` - Libraries

**Card Detection:**
Cards are children of zone holders with names like `CDC #39` (Card Display Controller).
Components: `CDCMetaCardView`, `CardView`, `DuelCardView`

**UI Elements:**
- `PromptButton_Primary` - Main action (End Turn, Main, Attack, etc.)
- `PromptButton_Secondary` - Secondary action
- `Button` - Unlabeled button (timer-related)
- Stop EventTriggers - Timer controls (filtered out)

**EventSystem Conflict:**
Arrow keys trigger Unity's built-in navigation, cycling focus between UI buttons.
Fix: Clear `EventSystem.currentSelectedGameObject` before handling arrows.

Detection: Activates when `PromptButton_Primary` shows duel-related text
(End, Main, Pass, Resolve, Combat, Attack, Block, Done) or Stop EventTriggers exist.

### Duel Sub-Navigators

DuelNavigator delegates to specialized sub-navigators for different game phases:

**HotHighlightNavigator** (Unified Tab Navigation)
- Handles Tab cycling through ALL highlighted cards (playable cards AND targets)
- Trusts game's HotHighlight system - no separate mode tracking needed
- Tab syncs with zone/battlefield navigators so Left/Right works correctly after Tab
- Zone change on Tab announces: "Hand, Lightning Bolt, 1 of 3" (same format as zone shortcuts)
- Zone-based activation: hand cards use double-click to play, others use single-click
- Tab/Shift+Tab cycles all targets, Ctrl+Tab/Ctrl+Shift+Tab cycles opponent targets only
- Enter activates, Backspace cancels

**Selection Mode (in HotHighlightNavigator)**
- Detects Submit button with count
- Hand cards use single-click to toggle selection instead of the double-click that plays them
- Works with both Tab navigation and zone shortcuts (C + Left/Right + Enter)
- Announces game's prompt instruction on entry (e.g. "Discard a card") via PromptText element
- Shows selected state when navigating hand via zone shortcuts
- Announces X cards selected after toggling
- Space submits selection (clicks primary button) even with items highlighted
- Tab index preserved after toggle so next Tab advances instead of resetting

**CombatNavigator**
- Handles declare attackers/blockers phases
- Space triggers attack/block actions, Backspace for no attacks/blocks
- Announces combat state for creatures (attacking, blocking, can block)

**BrowserNavigator**
- Handles library manipulation (scry, surveil, mulligan)
- Tab cycles through cards, Space confirms
- Detects via `BrowserScaffold_*` GameObjects
- **KeywordSelection browser** (creature type picker, e.g. "Choose a creature type"):
  - Scaffold: `BrowserScaffold_KeywordSelection_Desktop_16x9(Clone)`
  - Keywords are in a virtualized `InfiniteScroll` with `Toggle` items, not regular cards
  - Reads keyword data from `KeywordFilter._filteredKeywords` via reflection (data layer, not UI)
  - Tab/Left/Right navigate keywords, then scaffold buttons (Show All, confirm)
  - Enter toggles keyword selection (uses filter-then-submit approach for InfiniteScroll compatibility)
  - Home/End jump to first/last keyword
  - Deactivates `TMP_InputField` to prevent keyboard focus stealing
  - `KeywordFilter` type: `Wotc.Mtga.DuelScene.Interactions.KeywordFilter` (Core.dll)

**PlayerPortraitNavigator**
- V key enters player info zone
- Left/Right switches players, Up/Down cycles properties (Life, Timer, Timeouts, Wins, Rank)
- Rank read from GameManager.MatchManager player info via reflection (e.g., "Gold Tier 2", "Mythic #1234")
- Enter opens emote wheel (your portrait only) via PortraitButton click on DuelScene_AvatarView
- Emotes discovered from EmoteView children in EmoteOptionsPanel, navigated with Up/Down, sent with Enter

**ManaColorPickerNavigator**
- Detects ManaColorSelector popup (any-color mana sources like Ilysian Caryatid)
- Tab/Right = next color, Shift+Tab/Left = previous, Home/End = jump
- Enter selects focused color, number keys 1-6 for direct selection
- Backspace cancels
- Multi-pick: re-announces after each selection
- Detects via `ManaColorSelector.IsOpen` property (reflection, 100ms poll)

**ChooseXNavigator**
- Detects `View_ChooseXInterface` popup for X-cost spells, "choose any amount", and die roll prompts
- Polls for active `View_ChooseXInterface` with active `_root` every 100ms
- Up/Down adjusts value by 1, PageUp/PageDown by 5
- Enter/Space submits, Backspace cancels, Tab re-announces current value
- Announces min/max limits from the game workflow (`_current`, `_min`, `_max`); the game's arrows stay enabled at the limits
- X spells have a huge placeholder maximum, never the affordable X. `ManaPaymentProbe` announces the payment step without automatic payment instead
- Deactivates CardInfoNavigator on entry to prevent Up/Down arrow conflicts
- Reflection-cached fields: `_root`, `_upArrowButton`, `_downArrowButton`, `_upFiveArrowButton`, `_downFiveArrowButton`, `_buttonLabel`, `_confirmationButton`

**Priority Order:**
ManaColorPickerNavigator > BrowserNavigator > CombatNavigator > HotHighlightNavigator > PortraitNavigator > BattlefieldNavigator > ZoneNavigator

## Mailbox Screen

**Navigator:** `MailboxNavigator` (priority 62, above every screen with a nav bar, below RewardPopupNavigator)
**Trigger:** Nav_Mail in the nav bar (`NavBarController.MailboxButton_OnClick()`, opened from GeneralMenuNavigator)

Three levels, each its own list, and nothing is announced in the background.

**Levels:**
- **Tabs** (entry point, MTGA 2026.63.10): "MTG: Arena Inbox" and "Store Messages" (Wizards Play
  Network), announced "name, selected, new, tab 1 of 2"; opening focuses the selected tab. Enter
  switches to the tab (the game's own click), waits for its list ("Loading" only if that takes over
  half a second) and enters its letters with "MTG: Arena Inbox, 2 letters" plus the first one.
  Backspace closes the mailbox. The game hides the strip unless the `WPNFavoriteStoreStatus` feature
  toggle is on; the mailbox then opens directly on the letters.
- **Letters**: the current tab's letters, newest first ("Neu, title"). An empty tab reads the game's
  notice ("No Messages.", or why there are no store messages) followed by its Store Locator /
  Enable Store Messages button. Enter opens a letter. Backspace goes to the tabs, or closes the
  mailbox when there is no tab strip.
- **Letter**: Title, Date, Body as text, then the letter's buttons (Claim, More Info). Backspace
  closes the letter (`ContentControllerPlayerInbox.CloseOpenLetter()`) and returns to the letters.

**Technical Notes:**
- Detection: `ContentController - Mailbox_Base(Clone)` active (searched at most 4 times a second).
- A tab is a real Button holding EventSystem focus, so the game's own submit can switch it on the
  same Enter press; the switched-away list is destroyed only at the end of that frame. The list is
  therefore never read in the frame Enter was pressed, only by the 0.1 s load poll.
- Tabs come from `PlayerInboxTabPopulator` (a `TabController`): `Tabs` → `TabEntry.Header`; selected
  state and notification dot via `UIElementClassifier.TryGetTabHeaderState` (`_selected`, `_notificationPip`).
- Letter lists are the active `PlayerInboxLetterList` components (one per tab section). They fill
  asynchronously and fire no event: the Letters level polls a signature of the list children every
  0.5 s and rebuilds silently, keeping focus; it only speaks if the focused element disappeared.
- A letter opening is reported by the Harmony postfix on `PlayerInboxContentView.OnLetterSelected`
  (`PanelStatePatch.OnMailLetterSelected`); the Letter level is built on the next frame. Whether a
  letter is open is read from `PlayerInboxContentView._letterInstance`, so returning from the reward
  popup (claim) lands back in the open letter.
- Letter texts come from `UITextExtractor.GetMailContentParts()`; letter buttons are the CustomButtons
  of the letter instance with real text (the close button has none and is covered by Backspace).
- Letter titles in the list come from `UITextExtractor.TryGetMailboxItemTitle()`.
- Closing: `NavBarController.HideInboxIfActive()`, fallback `Blade_DismissButton`.
- GeneralMenuNavigator keeps the `MailboxList` / `MailboxContent` overlays only as a filter, so the
  home screen never leaks into the moment between the inbox opening and MailboxNavigator taking over.

## Social V2 Blade, Discord Chat, Gatherings (Gatherings not yet live)

Replaces the Friends Panel below when the server's `SocialBladeV2Status` switch is on. Written from
decompiled code, not yet run in game. Full reference: [SOCIAL_V2.md](SOCIAL_V2.md).

**Navigators (src/Core/Services/SocialV2/):**
- `SocialBladeNavigator` (61) - the blade. Main level: tabs (Friends, Gatherings), "Your status", the tab's
  content (friend folders, or Gathering actions and Gatherings). Folder level: players with Left/Right actions
  (Chat, Accept, Decline, Revoke, then the info panel's buttons). Status level: Online/Idle/Do Not Disturb/Invisible.
- `GatheringNavigator` (63) - a Gathering's page (overview, About/Chat/other tabs, Members with admin actions,
  Invite, Close), the create wizard (Step x/y, fields, Previous/Next) and the join-by-code panel.
- `SocialChatV2Navigator` (64) - a direct conversation (Arena and Discord friends).

**Trigger:** F4 (toggles the blade from any menu) or the nav bar social icon
**Close:** Backspace (one level up; on the blade's main level it closes the blade)

---

## Friends Panel (Social System)

**Navigator:** `GeneralMenuNavigator` (overlay mode via element grouping)
**Trigger:** F4 key (toggle) or NavBar social button
**Close:** Backspace

The Friends Panel is an overlay that shows friends, sent/incoming requests, and blocked users. Uses hierarchical group navigation with per-friend action sub-navigation.

**Groups (overlay, suppresses all other elements):**
- Challenge - Standalone button
- Add Friend - Standalone button
- Friends - Accepted friends section (navigable)
- Sent Requests - Outgoing invite section (navigable)
- Incoming Requests - Incoming invite section (navigable)
- Blocked - Blocked users section (navigable)

**Navigation - Group Level:**
- Up/Down arrows: Navigate between groups
- Enter: Enter a friend section or activate standalone button
- Backspace: Close friends panel

**Navigation - Inside Friend Section:**
- Up/Down arrows: Navigate between friend entries
- Left/Right arrows: Cycle available actions (Chat, Challenge, Unfriend, Block, etc.)
- Enter: Activate the currently selected action
- Backspace: Exit section, return to group level

**Announcements:**
- Entering section: "1 of 3. wuternst, Online"
- Action cycling: "Chat, 1 of 4"
- Friend label: "name, status" (e.g., "wuternst, Online") or "name, date" for sent requests

**Available Actions by Tile Type:**
- FriendTile: Chat (if online/has history), Challenge (if enabled), Unfriend, Block
- InviteOutgoingTile: Revoke
- InviteIncomingTile: Accept, Decline, Block
- BlockTile: Unblock

**Technical Notes:**
- Social tile types live in Core.dll (no namespace), NOT Assembly-CSharp.dll
- `FriendInfoProvider` handles all tile data reading and action invocation via reflection
- Overlay detection via `MenuScreenDetector.IsSocialPanelOpen()` checking `SocialUI_V2_Desktop_16x9(Clone)`
- Element assignment via parentPath bucket detection (`Bucket_Friends_CONTAINER`, `Bucket_SentRequests_CONTAINER`, etc.)
- `SocialEntittiesListItem` has double-t typo in game code (matched with both spellings)
- See `docs/SOCIAL_SYSTEM.md` for full implementation details

## Challenge Screen (Direct Challenge / Friend Challenge)

**Navigator:** `GeneralMenuNavigator` (overlay mode via element grouping + `ChallengeNavigationHelper`)
**Trigger:** Challenge action on a friend tile, or "Challenge" button in social panel
**Close:** Backspace from main level, or Leave button

The Challenge Screen provides two-level navigation: a flat main settings list and folder-based deck selection.

**Level 1 - ChallengeMain (flat list):**
- Mode spinner (always present)
- Additional spinners (mode-dependent: Deck Type, Format, Coin Flip)
- Select Deck button
- Leave button (`MainButton_Leave`)
- Invite button (when no opponent invited)
- Status button (`UnifiedChallenge_MainButton`) - prefixed with local player name

**Level 2 - Deck Selection (folder-based):**
- Reuses PlayBladeFolders infrastructure (folder toggles, deck entries)

**Navigation - ChallengeMain:**
- Up/Down arrows: Navigate between spinners and buttons
- Left/Right arrows: Change spinner value (OnNextValue/OnPreviousValue)
- Enter: Activate button (Select Deck opens deck selection, Invite opens popup)
- Backspace: Close challenge blade (leave challenge)

**Navigation - Deck Selection:**
- Same as PlayBlade folder navigation
- Enter on deck: select deck, auto-return to ChallengeMain
- Backspace: return to ChallengeMain

**Announcements:**
- On entry: "Challenge Settings. You: PlayerName, Status. Opponent: Not invited/OpponentName"
- Status button: "PlayerName: Invalid Deck" / "PlayerName: Ready"

**Technical Notes:**
- `ChallengeNavigationHelper` handles Enter/Backspace, challenge open/close, player status, deck blade closure
- `CloseDeckSelectBlade()` calls `PlayBladeController.HideDeckSelector()` (not `DeckSelectBlade.Hide()` directly) to properly reactivate Leave/Invite buttons
- Overlay detection via `PlayBladeVisualState >= 2` (Challenge state)
- Element assignment via `IsChallengeContainer()` in `ElementGroupAssigner`
- Invite popup handled by existing Popup overlay detection (PopupBase)
- See `docs/SOCIAL_SYSTEM.md` for full implementation details and game class decompilation

## Rewards Popup

**Controller:** `ContentControllerRewards`
**Navigator:** `RewardPopupNavigator` (NEW - February 2026)
**Priority:** 86 (preempts GeneralMenuNavigator)
**Path:** `Canvas - Screenspace Popups/ContentController - Rewards_Desktop_16x9(Clone)`

The Rewards Popup appears after claiming rewards from mail, store purchases, or other reward sources. It displays the actual rewards being granted (cards, card sleeves, gold, packs, etc.).

**Navigation:**
- Left/Right arrows: Navigate through reward items (flat navigation, no groups)
- Up/Down arrows: Read card details via CardInfoNavigator (when on a card reward)
- Enter: Activate reward item buttons (e.g., "Standard festlegen" / "Set as default")
- Backspace: Click through / dismiss the popup (progress to next screen)

**Elements:**
- `RewardPrefab_Pack` - Booster pack rewards with quantity
- `RewardPrefab_IndividualCard_Base` - Individual card rewards (navigable with card info)
- `RewardPrefab_CardSleeve_Base` - Card sleeve rewards with "Standard festlegen" button
- `ClaimButton` - "Mehr" (More) / "Nehmen" (Take) button to reveal additional rewards or claim them
- `Background_ClickBlocker` - Click-to-progress background (Continue button)

**Multi-Page Rewards:**
Some reward screens have multiple pages of rewards. The "Mehr" (More) button:
1. First presses reveal additional rewards or claim them
2. Final press closes the popup via Background_ClickBlocker
3. Each press triggers a rescan to discover newly visible rewards

**Technical Notes:**
- **Dedicated navigator** - `RewardPopupNavigator` handles all rewards popup functionality
- **Preemption** - Higher priority (86) preempts GeneralMenuNavigator (15) when rewards popup appears
- **Timing resilience** - Automatic rescan mechanism handles delayed reward loading (up to 10 retries)
- Detected via `CheckRewardsPopupOpenInternal()` - checks for active ContentController with "Rewards" in name
- Searches entire popup for `RewardPrefab_*` elements (not just RewardsCONTAINER)
- `FindCardObjectInReward()` locates card components (BoosterMetaCardView, PagesMetaCardView, etc.)
- Card rewards are recognized by `CardDetector.IsCard()` enabling CardInfoNavigator integration
- `DismissRewardsPopup()` clicks the `Background_ClickBlocker` as fallback dismiss method
- `OverlayDetector.IsRewardsPopupOpen()` still used for overlay filtering (IsInsideActiveOverlay)

## Rewards/Mastery Screen

**Controller:** `ProgressionTracksContentController`
**Navigator:** `MasteryNavigator` (standalone, not GeneralMenuNavigator)
**Priority:** 60 (preempts GeneralMenuNavigator)

The Mastery screen shows battle pass progression, level rewards, and XP progress.

**Navigation Model:**
The list begins with a virtual **Status item** (position 0) containing XP info and action buttons, followed by all mastery levels.

**Status Item (position 0):**
- Default announcement: current level and XP progress (e.g., "Level 15 of 80, 250/1000 XP")
- Left/Right arrows: Cycle through XP status and action buttons (Spend Orbs, Previous Season, Purchase, Back)
- Enter on button tier: Activates the button
- Enter on XP tier: Reads detailed status info

**Level Navigation:**
- Up/Down arrows (or W/S, Tab/Shift+Tab): Navigate levels
- Left/Right arrows (or A/D): Cycle reward tiers within level (Free, Premium, Renewal)
- Home/End: Jump to first (status item) / last level
- PageUp/PageDown: Jump ~10 levels
- Enter: Announce detailed level info (all tiers, XP, status)
- Backspace: Return to Home

**Announcements:**
- Activation: Track title, current level, XP progress
- Level navigation: "X of Y: Level N: reward. status" (completed / current level)
- Tier cycling: "Free: reward" / "Premium: reward, tier X of Y"
- Detail (Enter): All tiers with quantities, XP if current level

**Page Sync:**
Visual page automatically syncs when navigating past page boundaries. Announces "Page X of Y" on page change.

**Popup Handling:**
Uses BaseNavigator's built-in popup detection via `EnablePopupDetection()`. Filters benign overlays via `IsPopupExcluded()` override: ObjectivePopup, RewardPopup3DIcon.

**Technical Notes:**
- Detected via `ProgressionTracksContentController` MonoBehaviour with `IsOpen` property
- Data provider accessed via `RewardTrackView._masteryPassProvider` (computed property: `Pantry.Get<SetMasteryDataProvider>()`)
- Current level determined by `SetMasteryDataProvider.GetCurrentLevelIndex(trackName)` - returns the Index of the in-progress level
- Level completion: levels with Index < curLevelIndex are completed
- Reward names resolved via `MTGALocalizedString.ToString()` (auto-resolves loc key + parameters)
- Page sync via `RewardTrackView.CurrentPage` property setter (triggers game page animation)
- `PageLevels` nested class on `RewardTrackView` maps level Index values to pages
- Action buttons discovered via reflection: `_masteryTreeButton`, `_previousTreeButton`, `_purchaseButton`, `_backButton`
- Button labels extracted from child `TMP_Text` components with rich text tag cleaning
- GeneralMenuNavigator suppressed when `ProgressionTracksContentController` is active

### PrizeWall Mode (Mastery Tree / Spend Spheres)

**Controller:** `ContentController_PrizeWall`
**Mode:** `MasteryMode.PrizeWall` (same MasteryNavigator, different mode)

When the user activates the "Mastery Tree" button from the mastery levels screen, the game closes `ProgressionTracksContentController` and opens `ContentController_PrizeWall` (the sphere-spending screen). MasteryNavigator detects this and reactivates in PrizeWall mode.

**Navigation Model:**
- Virtual **Sphere Status item** at position 0: announces available sphere count
- Remaining items: purchasable cosmetics from the PrizeWall layout group

**Controls:**
- Up/Down (or W/S, Tab/Shift+Tab): Navigate items
- Home/End: Jump to first/last item
- Enter: Activate selected item (opens purchase confirmation popup)
- Backspace: Return to mastery levels screen
- F3/Ctrl+R: Re-announce current position with sphere count

**Announcements:**
- Activation: "Prize Wall. N items. X spheres available. Arrow keys to navigate."
- Item navigation: "X of Y: ItemName, N spheres"
- Sphere status (position 0): "X spheres available"

**Confirmation Popup:**
- Triggered by Enter on a purchasable item
- Announces popup body text + available options
- Up/Down to navigate options, Enter to confirm
- Synthetic Cancel option appended (modal has no built-in cancel button)
- Dismiss via `StoreConfirmationModal.Close()` reflection call

**Technical Notes:**
- Detected via `ContentController_PrizeWall` MonoBehaviour with inherited `IsOpen` property
- Mode transitions happen naturally: controller closes -> MasteryNavigator deactivates -> next frame detects new controller -> reactivates in appropriate mode
- `ConfirmationModal` is reused (not re-instantiated), so polling `activeInHierarchy` is used instead of `PanelStateManager` events
- Item labels extracted from `TMP_Text` children of `StoreItemBase`, combining item name with cost
- Popup element discovery filters out `CustomButton`s that are children of `StoreItemBase` widgets (which get moved into the modal)
- Sphere count read from `PrizeWallCurrency._currencyQuantity` (TextMeshProUGUI)
- Back button accessed via `ContentController_PrizeWall._prizeWallBackButton`

## Store Screen

**Controller:** `ContentController_StoreCarousel`
**Navigator:** `StoreNavigator` (standalone, not GeneralMenuNavigator)
**Priority:** 55 (preempts GeneralMenuNavigator)

The Store screen provides two-level keyboard navigation for browsing and purchasing items.

**Two-Level Navigation:**
- **Tab Level**: Browse store tabs (Featured, Gems, Packs, Daily Deals, Bundles, Cosmetics, Decks, Prize Wall)
- **Item Level**: Browse items within a tab with purchase option cycling

**Navigation - Tab Level:**
- Up/Down arrows (or W/S): Navigate between tabs
- Tab/Shift+Tab: Navigate between tabs
- Enter/Space: Activate tab and enter items
- Home/End: Jump to first/last tab
- Backspace: Leave store (returns to GeneralMenuNavigator)

**Navigation - Item Level:**
- Up/Down arrows (or W/S): Navigate between store items
- Left/Right arrows (or A/D): Cycle purchase options within item (Gems/Gold/Real Money/Token)
- Tab/Shift+Tab: Navigate between items
- Enter/Space: Activate selected purchase option (opens confirmation modal)
- Home/End: Jump to first/last item
- Backspace: Return to tab level

**Announcements:**
- On activation: "Store, {TabName}. {N} items. Navigate with arrows, Enter to buy, Backspace for tabs."
- Tab navigation: "{Index} of {Total}: {TabName}, active" (if currently active tab)
- Item navigation: "{Index} of {Total}: {ItemLabel}, {Price} {Currency}, option {X} of {Y}"
- Purchase option cycling: "{Price} {Currency}, option {X} of {Y}"

**Technical Notes:**
- Standalone navigator because store items (`StoreItemBase`) are not standard CustomButtons
- Accesses `ContentController_StoreCarousel` via reflection for all game state
- Tab discovery via 8 named fields: `_featuredTab` through `_prizeWallTab`
- Item discovery via `GetComponentsInChildren<StoreItemBase>()` on controller
- Purchase options from `PurchaseCostUtils.PurchaseButton` structs: Blue=Gems, Orange=Gold, Clear=Real Money, Green=Token
- Async loading detection: polls `_itemDisplayQueue.Count` after tab switch (0.1s interval)
- Confirmation modal detection: yields (deactivates) when `_confirmationModal.gameObject.activeSelf`
- GeneralMenuNavigator suppressed when `ContentController_StoreCarousel` is active
- Tab activation via `Tab.OnClicked()` reflection call
- Item labels extracted from TMPro text on `_label` OptionalObject, with fallback to child TMP_Text

## Set Collection Screen

**Controller:** `ProfileContentController` in `ProfileScreenModeEnum.SetCollection` (mode 6)
**View:** `SetCollectionScreenView`
**Data:** `SetCollectionController` (via `SetCollectionDataProvider`)
**Navigator:** `SetCollectionNavigator`
**Priority:** 58 (preempts ProfileNavigator at 56)

Reached with Enter on the profile's collection info line, which invokes
`ProfileDetailsPanel.SetCollectionClicked()`. Three drill-down levels, matching StoreNavigator's shape.

**Navigation - Filters Level (entry point):**
- Up/Down: Walk the filter controls (Sort, Format, Standard only, Historic only, Alchemy only)
- Left/Right: Change the focused control's value; announces the resulting set count
- Space: Activate a quick-filter toggle
- Home/End: First/last control
- Enter: Drill into the set list
- Backspace: Leave the screen via `BackButtonClicked()`

**Navigation - Sets Level:**
- Left/Right: Move between sets (announces name, owned/available, percent, position)
- Up/Down: Cycle the selected set's info — Total, four rarities, six colors, release date, set types
- Home/End: First/last set
- A-Z: Jump to the next set whose localized name starts with that letter
- Enter: Open the per-set action list
- Backspace: Back up to the filters

**Navigation - Actions Level:**
- Up/Down: Choose action; Enter/Space activates; Backspace returns to sets
- "Open in deck builder" → `CollectionButtonClicked()` (deck builder pre-filtered to the set)
- "Buy packs in store" → `MoveToStore()` (private; store, that set's packs)

**Technical Notes:**
- Every number is read from `SetCollectionController.GetMetricTotals(setCode, metric)`, never from the
  UI. The meters are fill bars plus an icon; only `MetricMeter._completionNumbers` carries text, and the
  metric it belongs to is identified solely by the serialized `_metric` enum. Metric labels are the mod's own.
- **1-of vs playset:** once a metric is complete at one-of, the game reuses the same fields for 4-of
  counting (`UpdateMetricTotalsPerSet` switches to `UsePlayerInvFourOf` and multiplies `numAvailable` by 4).
  `SetCollectionDataProvider` returns that as an `isPlayset` flag so announcements can say which scale applies.
- The visible set list is rebuilt from the live badges: filters hide badges with `SetActive(false)` and
  sorting rewrites sibling indices, so reading active badges ordered by sibling index mirrors the visual list.
- Filter values are applied by `SetValueWithoutNotify` plus a direct `SortBadges`/`FilterBadges` reflection
  call, never by opening the real dropdown — the sort dropdown has no code-registered listener, and MTGA
  auto-opens dropdowns on EventSystem selection (see `BaseNavigator.Dropdowns.cs`).
- The three quick toggles are a radio group: `OnStandardToggle(false)` immediately re-sets the value, so
  only turning one on is meaningful.
- `_selectedBadge` is synced (via `SelectBadgeByExpansionCode`) only when an action runs, not on every
  arrow press — selecting triggers a meter rebuild and a telemetry event each time.
- `RefreshTotals` (`UpdateOwnedCards` + `UpdateMetricTotalsPerSet`) runs on discovery, since the counts are
  cached in a dictionary that is only rebuilt on demand.

## Favorite Stores Screen

**Controller:** `ProfileContentController` in `ProfileScreenMode.FavoriteStore` (mode 9)
**View:** `FavoriteStorePanel` (`_favoriteStoreScreenView`, an empty marker component)
**Data:** `FavoriteStoreManager` (read through `FavoriteStoreListDataSource._favoriteStoreManager`)
**Navigator:** `FavoriteStoresNavigator`
**Priority:** 58 (preempts ProfileNavigator at 56; never shown together with Set Collection)

Wizards Play Network integration, added in MTGA 2026.63.10. Reached with Enter on the profile's
"Favorite Stores" entry, which clicks the tab header (`_favoriteStoreTabHeader`, a
`ProfileNavTabHeader`). The entry only exists while the game shows that tab
(`WPNFavoriteStoreStatus` feature toggle). Backspace calls `GoToProfileDetails()`, which selects the
Overview tab.

**Navigation:**
- Up/Down, Tab/Shift+Tab, Home/End: Move through the stores, then the rest of the panel
- Store row: "name, address, [Wizards Play Network premium store], store messages on/off"
- Left/Right on a store: Its actions — turn this store's messages on/off (the bell), store website,
  show address on map (only if the game shows the link; it ships disabled)
- Enter: On a store action runs it; on a setting toggles it; on a button presses it
- Rest of the panel, in layout order: the three info tiles (Find A Store, Play Events, Get Rewards)
  as one text block each, the "Allow WPN Event Carousels" and "Allow WPN Store Messages" toggles
  (label plus the game's tooltip), Store Locator (opens a web browser), the call-to-action text, and
  Refresh store list
- With no stores favorited: the info tiles, "No stores favorited...", and Store Locator
- Backspace: Back to the profile overview

**Technical Notes:**
- The store list is a `RecyclableScrollRect`: cells (`FavoriteStoreListItem`) exist only for rows on
  screen and are matched to stores by `StoreData.ID`. A store without a live cell is read-only.
- The bell is `FavoriteStoreListItem._notificationButton`; its write is async, so the navigator polls
  `FavoriteStoreManager.GetNotificationEnabled(id)` (5 s timeout) and announces the new state.
- The store list is polled every 0.5 s for added or removed stores (the panel refreshes itself when
  the game regains focus, e.g. after favoriting a store in the browser).
- The two toggles are `FavoriteStoreToggleFields` subclasses (`AllowEventCarouselVisualizations`,
  `AllowInboxMessagesVisualizations`) on a plain Unity Toggle; they write to the server and revert
  the toggle if the write fails.

## Codex of the Multiverse (Learn to Play)

**Controller:** `LearnToPlayControllerV2`
**Navigator:** `CodexNavigator`
**Priority:** 50

The Codex of the Multiverse screen provides a hierarchical table of contents for learning Magic: The Gathering rules, with article content views and credits.

**Three Modes:**
- **Table of Contents (TOC)** - Hierarchical drill-down navigation through categories and topics
- **Content** - Article paragraphs navigable sequentially
- **Credits** - Credits text navigable sequentially

**Navigation - Table of Contents:**
- Up/Down arrows (or Tab/Shift+Tab): Navigate between TOC items
- Home/End: Jump to first/last item
- Enter: Drill into a category (shows children) or open an article
- Backspace: Go back one level in drill-down hierarchy
- Backspace at top level: Navigate Home

**Navigation - Content / Credits:**
- Up/Down arrows: Navigate between blocks
- Home/End: Jump to first/last block
- Enter (content): Press the link button of a "Link:" block (opens the web browser); says "No alternate action available" on any other block
- Enter (credits): Jump to the Universes Beyond section, mirroring the game's own button in the credits roll
- Backspace: Close content and return to TOC

**Announcements:**
- Activation: "Codex of the Multiverse. N topics."
- Category items: "CategoryName, section, X of Y"
- Article items: "ArticleName, X of Y"
- Either gets ", unread" appended while the game shows its unread badge on it (a category counts as unread until every child has been read; opening an article clears it)
- Drill-down: "CategoryName. FirstChild, 1 of N"
- Content: "Block text, paragraph X of Y"; an embedded example card is its own block in reading order, "Example card: Name, cost, type line, P/T. Rules text"; a web-link button is "Link: label, opens a web browser"
- Credits: "Credits. Enter jumps to <button label>. Paragraph 1 of N: text"

**Article anatomy (from the `[CodexDump]` of all ten articles, September 2026):**
- `LearnToPlay_Contents_Base(Clone)` → `Container` → `BackArrow` (with the breadcrumb `IndexText`, e.g. "How to Play / Quick Start / Game Actions") and a `Scroll View` whose `Content` holds one `Codex Content - <Article>_Base(Clone)` prefab
- Inside: `Codex/<Path>/<Key>` `TextMeshProUGUI` paragraphs and headers (rich text: color, bold, `<indent>`, `<br>` between bullet items, `<sprite>` mana icons), plus `CodexComponent_*` pieces: `Spacer`, `Image`, `Header_N`, `Paragraphs`, `Splay_Cards_05` (a fan of five real `CDC` cards at the end of most articles), `Card_Display` / `ManaCostExplained` (single cards via `DisplayCardHolder`), `Tapping` (animated 3D mock Plains with world-space `TextMeshPro` title), `RotationStandard` / `RotationAlchemy` (booster meshes), and `Button` (two `CustomButton`+`OpenUrlBehaviour` web links, only in Game Actions)
- Previously opened articles stay instantiated but inactive under the content view; the walk skips inactive nodes

**What the game offers (verified September 2026):**
- The whole Codex is ten articles under six subcategories; see KNOWN_ISSUES "Codex of the Multiverse Has Only Ten Articles" for the tree and how to re-verify from `Player.log`
- Locked articles (New Player Experience milestones not yet reached) are hidden by the game entirely; there is no locked marker for sighted players either, so the mod has nothing to announce for them
- The unread badge is the only per-entry state the game exposes

**Technical Notes:**
- Detected via `LearnToPlayControllerV2` MonoBehaviour with `IsOpen` property
- TOC items discovered from `TableOfContentsSection` (`Assets.Core.Meta.LearnMore`) components in `tableOfContents` (depth 0), a bubble's `childAnchor` (depth 1) and `tableOfContentsTopics` (depth 2)
- Drill-down uses a navigation stack to preserve position at each level; it runs on the frame after the click, because the game builds and activates the children synchronously inside the button's click handler
- Category detection via `childAnchor` field or `_childSections` list on `LearnMoreSection` (`Wotc.Mtga.LearnMore`)
- Unread state read live from the public `ShowNewFlag` property of `TableOfContentsSection`
- Article blocks come from a hierarchy-order walk of `contentView`: every `TMP_Text` is split by `CodexTextSplitter` (blank line ends a block, a long line stands alone, runs of short lines are grouped with speech pauses); a card display root (name or component containing CardAnchor/MetaCardView/CardView/CDC) becomes one "Example card" block via `CardDetector.ExtractCardInfo` and is not walked further
- The credits roll is a single `TextMeshProUGUI` on `CreditsDisplay`; the same splitter turns it into navigable blocks. `_universesBeyondButton` and `_ubSearchText` give the jump target: Enter clicks the button (so the visual scroll follows) and moves the cursor to the first block containing the search text
- Standalone buttons (Replay Tutorial, Credits) appear at the end of the TOC; Replay Tutorial only while the game shows it
- Credits mode detected when `learnToPlayRoot` is inactive but `CreditsDisplay` is active
- Diagnostic: `DumpArticlesOnActivate` (const, off in release) opens every visible article once via the game's own `OpenContent`, logs the article hierarchy and the blocks the mod would announce under the `[CodexDump]` tag, then closes it. Flip it on after a game update to re-check the article prefabs without touching the keyboard

**Files:**
- `src/Core/Services/CodexNavigator.cs` - Main navigator implementation
- `src/Core/Utils/CodexTextSplitter.cs` - Line-based block splitting (pure logic, tested in `CodexTextSplitterTests`)

---

## Draft Pick Screen

**Controller:** `Wotc.Mtga.Wrapper.Draft.DraftContentController`
**Navigator:** `DraftNavigator`
**Priority:** 78 (below BoosterOpen at 80, above General at 15)

One screen for every draft the game runs — Quick Draft, Premier/Traditional, Cube and Pick Two
alike. `DraftModes` has exactly two values (`BotDraft`, `HumanDraft`); everything else that
looks like a different draft type is content, not code.

**Navigation:**
- Left/Right or Tab/Shift+Tab: move between cards; Home/End for first/last
- Up/Down: card details via `CardInfoNavigator`
- Enter on a card: select or deselect; Enter on the confirm button: confirm
- Space: confirm the pick from anywhere
- E: remaining pick time (human drafts only — bot drafts report no timer)
- Backspace: leave

**Screen name:** `"Draft Pick, {n} cards, pack {p}, pick {q}"`, plus `", take {m} cards"`
when the pick quota is above 1.

**Technical Notes:**
- Enter routes through `DraftContentController.ToggleCardReservation` by reflection, never a
  simulated click — the controller's own 0.5 s double-click detector turns a second click into
  a lock-in that can submit the pick outright. See "Card selection" in `EVENTS.md`.
- The confirm button is resolved as `_activeDeckView` → `DraftDeckView._confirmPickButton`.
  Caption matching fails in multi-pick drafts, where the button reads "Select (1/2)".
- Pack/pick position comes from `BotDraftPod._currentPack`/`_currentPick` (0-based, +1 for
  display) or `HumanDraftPod._currentPickInfo.SelfPack`/`.SelfPick` (already 1-based).
- Counts are announced only when the quota is above 1; a one-card draft never hears "1 of 1".

**Files:**
- `src/Core/Services/DraftNavigator.cs`
- `docs/EVENTS.md` — full detail, including the Pick Two and Cube findings

## Event Page

**Controller:** `EventPage.EventPageContentController` (V1) / `FactionalizedEventTemplate` (V2)
**Navigator:** `GeneralMenuNavigator`

Every event — Midweek Magic, drafts, sealed, Arena Direct, Arena Open, Qualifiers — uses this
one page. The widget set is data-driven from `EventComponentData`; there is no per-event screen.

**Technical Notes:**
- The page is cached per event (`_instantiatedEventPages`) and its components are built only on
  the first visit. It also reconfigures itself in place via
  `EventComponentManager.SetProgressBarState` / `UpdateComponents`, neither of which opens or
  closes a panel. `PanelStatePatch` postfixes both and raises `OnEventPageRefreshed` so the mod
  rescans; without it the screen keeps describing its state from the previous visit.
- The main button is five alternative buttons; several pay buttons can be live at once when the
  event lists several entry fees.
- Gold and token entries are charged on click with no dialog from the game, so
  `GeneralMenuNavigator.ConfirmEventEntryFee` withholds the first Enter and announces the price.
- Two virtual groups, both injected by `GeneralMenuNavigator.InjectEventInfoGroup`: "Event Info"
  (description paragraphs from `EventAccessor.GetEventPageInfoBlocks`, spoken without the
  generic "Info:" prefix) and "Rewards" (the win-reward ladder). Tab/Shift+Tab cycle main button →
  Info → Rewards (`EventPageCycleGroups` plus the `EventAccessor.IsEventMainButton` standalone
  stop, through the same `CycleGroup` path as `DeckBuilderCycleGroups`); `IsAlwaysTabCyclable`
  lets a one-paragraph Info group stay a Tab stop. Hint key `EventPageHint`.
- A page with a lone pay button is organized as a single group, which the navigator auto-enters;
  `AddVirtualGroup` steps back to the group list when it then adds Info/Rewards, otherwise Up/Down
  stay stuck on the button and the new groups are unreachable until Tab.
- The ladder (`ObjectiveTrackComponent`, one `ObjectiveBubble` per tier) is read from the
  component's `_rewardData` (`RewardDisplayData[]`: `WinsNeeded`, `MainText`, `SecondaryText`)
  by `EventAccessor.GetEventRewardLadderBlocks`. The bubbles' own `ObjectiveGraphics` buttons are
  not clickable and land in the Objectives subgroup, which only the home page's Progress group
  exposes — do not try to navigate them. `_cumulativeTrack` picks the state marker: cumulative =
  "earned" at `CurrentWins >= WinsNeeded`, by-course = "current" at `CurrentWins == WinsNeeded`
  (what the game highlights).

**Files:**
- `src/Core/Services/EventAccessor.cs`, `src/Patches/PanelStatePatch.cs`
- `docs/EVENTS.md` — full detail

---

## Adding New Screens

For implementing accessibility for a new screen, see the "Adding Support for New Screens" section in BEST_PRACTICES.md which covers:
- Content screens (full-page screens like Rewards, Store, Decks)
- Overlay panels (slide-in panels like Mailbox, Friends, Settings)

**Quick steps:**
1. Identify panel name and key elements
2. Test if EventSystem works (log `currentSelectedGameObject` on Tab)
3. If needed, create navigator following existing patterns
4. Register in `AccessibleArenaMod.InitializeServices()` and `OnUpdate()`
5. Document here if screen has special requirements
