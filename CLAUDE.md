# Accessible Arena

## Purpose
Accessibility mod for Magic: The Gathering Arena enabling blind players to play using NVDA screen reader.

## Accessibility Goals
- Well-structured text output (no tables, no graphics)
- Linear, readable format for screen readers
- Prism library for screen reader communication (NVDA, JAWS, Narrator, ZDSR, PC-Talker, ... and SAPI)
- Full keyboard navigation support

## Communication
- Output plain text optimized for screen readers
- Announce context changes, focused elements, and game state
- Provide card information in navigable blocks (arrow up/down)

## Claude Response Formatting
- Never use markdown tables (| symbols are read aloud by screen readers)
- Use headings and bullet lists for comparisons
- Present information linearly, one item per line
- Group related info under clear labels

Example - instead of tables, format like this:
**Item Name**
- Property: Value
- Property: Value

## Permissions
- NEVER add broad PowerShell wildcard permissions like `Bash(powershell -Command:*)` or `Bash(powershell:*)` to settings.local.json - always use specific, scoped commands only

## Code Standards
- Modular, maintainable, efficient code
- Avoid redundancy
- Consistent naming
- Verify changes fit existing codebase before implementing
- Use existing utilities (UIActivator, CardDetector, UITextExtractor)
- When fixing UI interaction bugs (e.g., keyboard event handling, dropdowns), always test edge cases where the fix might interfere with normal component behavior

## Game & Framework

- **Game:** Magic: The Gathering Arena (Unity, .NET 4.7.2)
- **Mod loader:** MelonLoader (entry point: `AccessibleArenaMod : MelonMod`)
- **Patching:** Harmony 2.x for IL interception (5 patch classes in `src/Patches/`: EventSystemPatch, KeyboardManagerPatch, PanelStatePatch, TimerPatch, UXEventQueuePatch)
- **Screen reader:** Prism library (P/Invoke to native `prism.dll`; NVDA, JAWS, Narrator/OneCore, UIA, ZDSR, PC-Talker, BoyPC Reader, Sense Reader, ZoomText, SAPI). Vendored under `third_party/prism/` — see its README before rebuilding: the shipped DLL carries local crash-safety patches that must not be dropped.
- **Game assemblies:** Located at `<game>/MTGA_Data/Managed/`
  - Core.dll — most game types
  - Assembly-CSharp.dll — some UI types
  - Wizards.MDN.GreProtobuf.dll — GRE protocol enums (StopType, Phase, Step, ...)
  - SharedClientCore.dll — card database types (CardDatabase, CardPrintingData, ...)

## Documentation

Detailed documentation in `docs/` — primary entry points (the directory contains more; browse it for the full set):
- **GAME_ARCHITECTURE.md** - Game internals, assemblies, zones, interfaces, modding tools
- **MOD_STRUCTURE.md** - Project layout, implementation status
- **BEST_PRACTICES.md** - Coding patterns, utilities, input handling
- **SCREENS.md** - Navigator quick reference
- **CHANGELOG.md** - Recent changes
- **KNOWN_ISSUES.md** - Bugs, limitations, planned features
- **GAME_UPDATE_CHECKLIST.md** - What to run after an MTGA update to catch reflection regressions
- **old/** - Archived planning documents

LLM reference documentation in `llm-docs/`:
- **architecture-overview.md** - High-level mod architecture, entry point flow, system interactions
- **source-inventory.md** - Complete source file inventory with line counts
- **framework-reference.md** - MelonLoader/Harmony/Unity dependency details and patch inventory
- **type-index.md** - Game type → full namespace + DLL mapping (check this FIRST when investigating game types)
- **decompiled/** - Pre-decompiled game type sources (gitignored). Read these before running ilspycmd.

**Investigating game types:** Always check `llm-docs/decompiled/` and `llm-docs/type-index.md` first. To decompile a single new type: `powershell -NoProfile -File tools\decompile.ps1 "TypeName" [-Dll Core|Asm|Gre|Shared|Auto]` (default `Auto` tries each). After a game update, refresh everything via `powershell -NoProfile -File tools\decompile-all.ps1`.

## Quick Reference

### Game Location
- WotC (default): `C:\Program Files\Wizards of the Coast\MTGA`
- Steam: `C:\Program Files (x86)\Steam\steamapps\common\MTGA`

If you use the Steam version, create `src/local.props` (gitignored) to override the default:
```xml
<Project>
  <PropertyGroup>
    <MtgaPath>C:\Program Files (x86)\Steam\steamapps\common\MTGA</MtgaPath>
  </PropertyGroup>
</Project>
```

### Build & Deploy
```bash
# Build and auto-deploy to Mods folder (game must be closed)
dotnet build src/AccessibleArena.csproj

# Build only, skip the copy (e.g. while the game is running)
dotnet build src/AccessibleArena.csproj -p:DeployToMtga=false
```
The build auto-copies the DLL to `$(MtgaPath)\Mods\`. Default is the WotC path; override with `src/local.props` (see above).

### Tests
```bash
dotnet test tests/AccessibleArena.Tests
```
Runs NUnit tests against pure-logic classes (no game installation needed). Uses stub assemblies for MelonLoader and UnityEngine.

### Release
```bash
# Create a release (builds, tags, publishes to GitHub)
powershell -NoProfile -File installer/release.ps1
```
Before running: update `ModVersion` in `src/Directory.Build.props` and add a `## vX.Y` section to `docs/CHANGELOG.md`, then commit.

### Changelog Format
Every `## vX.Y` section in `docs/CHANGELOG.md` has two parts, each introduced by an HTML heading tag (not a markdown `###`), so screen reader users can jump between them with heading navigation on GitHub and in the release notes:

```markdown
## v1.7

<h3>Overview</h3>

- New hotkey Ctrl+X does Y in the deck builder.
- Deck tiles now announce Z.
- Fixed W no longer happening after V.

<h3>Details</h3>

**Area:**

- The full entry, as before: background, cause, what changed, edge cases, credits.
```

- **Overview:** one entry per change in the Details part, one line, one sentence. State only the user-facing improvement or change: a new hotkey, something the mod now announces, something that no longer goes wrong. No examples, no reasons, no implementation notes, no sub-bullets. Same order as Details. Several Details bullets that describe one feature collapse into one Overview line; a Details bullet that is only a verification note gets none.
- **Details:** the existing style, unchanged: bold area labels, full prose bullets.
- No lead paragraph between the version heading and the Overview; the Overview is the summary.
- Only `## vX.Y` and `---` lines end a version section in `installer/release.ps1`, so the `<h3>` lines pass through into the GitHub release body unchanged.

### MelonLoader Logs
- Latest: `<MtgaPath>\MelonLoader\Latest.log`
- All logs: `<MtgaPath>\MelonLoader\Logs\`
- Use the Read tool to read files in the MTGA folder (permission pre-configured in settings.local.json)

### Deployment Paths
- Mod DLL: `<MtgaPath>\Mods\AccessibleArena.dll`
- `prism.dll` in game root (the only native speech file; a dev build copies it there automatically)

### Key Utilities (always use these)
- `UIActivator.Activate(element)` - Element activation
- `CardTileActivator` - Deck/collection card-tile identification + activation (extracted from UIActivator)
- `CardDetector.IsCard(element)` - Card detection
- `UITextExtractor.GetText(element)` - Text extraction
- `CardModelProvider` - Card data extraction, component access, name lookup
- `ManaTextFormatter` - MTGA mana notation parsing (extracted from CardModelProvider)
- `CardTextProvider` - Ability text, flavor text, localized text lookups
- `CardStateProvider` - Attachments, combat state, targeting, counters, categorization
- `GameServices` (`Core/Utils/GameServices.cs`) - cached `Pantry.Get<T>()` / `MessageBus.Raise<T>()` by type name, and a cached `ResolveType`. Use instead of hand-built Pantry reflection.
- `ReflectionCache<THandles>` (`Core/Utils/ReflectionCache.cs`) + `ReflectionWalk` - strongly-typed reflection-handle caches with uniform init logging and base-type walking. Use for new reflection-heavy services instead of scattered `FieldInfo`/`PropertyInfo`/`MethodInfo` fields. **One stable type per cache** - it binds to the first type it resolves and ignores the type argument afterwards. For call sites that see several types (UX event handlers, anything polymorphic) use `DuelAnnouncer.GetFieldValue`-style per-`(Type, name)` lookup instead; see "Choosing a Reflection Cache" in `docs/BEST_PRACTICES.md`.

### Browser Debug Tools
Enable detailed debug logging for investigating browser activation issues:
```csharp
// Enable debug for a specific browser type
BrowserDetector.EnableDebugForBrowser(BrowserDetector.BrowserTypeWorkflow);
BrowserDetector.EnableDebugForBrowser("Scry");

// Disable when done
BrowserDetector.DisableDebugForBrowser(BrowserDetector.BrowserTypeWorkflow);
BrowserDetector.DisableAllDebug();
```
When enabled, dumps comprehensive info: UI structure, clickable components, workflow state, siblings.

### Safe Custom Shortcuts

The letter/function-key shortcuts below show the DEFAULT keys. Since v1.6 they are user-rebindable via F2 → Mod keybinds (`KeybindAction` enum, `Keybinds`/`KeybindMap` services; overrides in `UserData/AccessibleArenaKeybinds.json`). Never read a rebindable shortcut with a hardcoded `KeyInput.GetKeyDown(KeyCode.X)` — use `Keybinds.Down(action)` (exact chord) or `Keybinds.DownAny(action)` (Shift-paired actions; call site branches on Shift). Navigation primitives (arrows, Enter, Space, Backspace, Escape, Tab, Home/End, Page keys, digits), F2, F11/F12 and the game's Y/Q stay fixed and cannot be assigned.

**Menu Navigation:**
Arrow Up/Down: Navigate menu items
Tab/Shift+Tab: Navigate menu items (same as Arrow Up/Down)
Arrow Left/Right: Carousel/stepper controls
Home: Jump to first item
End: Jump to last item
Page Up/Page Down: Previous/next page in collection
A-Z: Jump to item starting with letter (buffered: type "ST" for "Store", repeat same letter to cycle)
Enter/Space: Activate
Backspace: Back one level

**Deck Builder - Cosmetics:**
Shift+Enter on a focused card: Open card viewer (style picker / craft preview), same flow as a sighted right-click.
Ctrl+Enter on a focused pool card: Toggle the game's preferred-printing expansion — fans the title out into one adjacent tile per available art style/printing (or collapses back). After expansion, arrow Left/Right walks the variants; the per-tile "Style:" info block tells them apart; Shift+Enter on the wanted variant opens the craft popup for that exact printing.
Ctrl+Enter on a focused deck-list or sideboard card: Add one more copy, without going back to the collection. Fires the tile's "4x" quantity button, the same control a sighted user clicks. Enter on the same card still removes a copy. The copy goes to whichever pile the blade is showing — the main deck, or the sideboard while the Sideboard toggle is on. Announces the new card count; says "Cannot add another copy" when the game has the add button disabled.

**Deck Builder - Sideboard:**
The Sideboard toggle does not open a second list — it swaps the deck blade over, so the Deck List group is replaced by a Sideboard group in the Tab cycle. Within it: Left/Right navigate, Up/Down read card details, Enter removes a copy, Ctrl+Enter adds one, Shift+Enter opens the card viewer. Enter on a Collection card adds to the sideboard while the toggle is on. The Sideboard header announces the count, so an empty sideboard still speaks.

**Deck Builder - Section Jumps:**
Ctrl+Page Down / Ctrl+Page Up: Jump to the next / current-then-previous section start in the focused card group (fixed chords, like the plain page keys). Collection: the game's own sort buckets — basic lands, White, Blue, Black, Red, Green, multicolor, colorless last; artifacts and nonbasic lands sit in their color-identity section. Deck List/Sideboard: one section per mana value, X spells after them, lands last. Announces "Section: card"; cross-page jumps use the game's ScrollToPage and announce after the rescan restores focus (`DeckSectionProvider`, `SectionJump`, `HandleSectionJump` in GeneralMenuNavigator.Collection.cs).
**Profile - Set Collection:**
Enter on the profile's collection line: Open the full Set Collection screen.
Filters level (entry): Up/Down walk the controls (Sort, Format, Standard/Historic/Alchemy quick filters), Left/Right change the focused control (announces how many sets remain), Space activates a toggle, Enter goes to the set list, Backspace leaves the screen.
Sets level: Left/Right move between sets, Up/Down cycle that set's meters (Total, four rarities, six colours) plus release date and set types, Home/End first/last, A-Z jump by set name, Enter opens the per-set actions, Backspace goes back to the filters.
Actions level: Up/Down choose, Enter activates ("Open in deck builder" / "Buy packs in store"), Backspace returns.

**Profile - Favorite Stores (Wizards Play Network):**
Enter on the profile's "Favorite Stores" line (only present while the game shows that tab): Open the tab.
Up/Down: Stores first ("name, address, premium store, store messages on/off"), then the info tiles, the two store settings (event carousels, store messages), Store Locator, Refresh store list.
Left/Right on a store: Its actions — turn its messages on/off, store website, show address on map. Enter runs the action.
Backspace: Back to the profile overview.

**Mailbox (MailboxNavigator, store pattern):**
Opening lands on the tabs ("MTG: Arena Inbox", "Store Messages"; announced selected / new), focused on the selected one. Enter on a tab: switch to it and open its letters ("MTG: Arena Inbox, 2 letters"). Backspace on the tabs: close the mailbox.
In the letters: Up/Down move, Enter opens a letter, Backspace closes it; Backspace in the letter list returns to the tabs. Without the tab strip (feature toggle off) the mailbox opens on the letters and Backspace there closes it.
An empty tab reads its notice (no messages, or store messages switched off) before its Store Locator / Enable Store Messages button. List updates in the background are silent.

**Social V2 Blade, Discord, Gatherings (`src/Core/Services/SocialV2/`, live since 2026.66, Gatherings still off - see docs/SOCIAL_V2.md):**
Only active when the server's SocialBladeV2Status switch is on; otherwise the old Friends Panel runs. F4 toggles the blade.
Main level: tabs (Friends, Gatherings), "Your status", then the tab's content: friend folders ("Online - 3", requests, challenges, blocked), or Create a Gathering / Incoming Invites / Enter Gathering Code and your Gatherings. Enter opens a folder, the status picker or a Gathering.
In a folder: Up/Down players, Left/Right cycle actions (Chat, Accept, Decline, Revoke, then the info panel's buttons: Challenge, Add Friend, Unfriend, Block, Report, Gathering admin actions), Enter runs it; Enter on a request says to choose with Left/Right.
Direct chat: Up/Down messages, field, Send; Enter on the field types, Enter again sends. Gathering page: overview (name, tabs, Members, Invite, Close), About/Chat tabs, Members with Left/Right actions. Backspace goes one level up everywhere.

Deck cosmetics (avatar, sleeve, pet, emotes) are reachable through the deck-title button — pressing Enter on it opens the deck-details popup, which the mod then makes keyboard-navigable.
Style on focused card is read out as part of the card info blocks (Arrow Down).

**Draft - Card Picking (all drafts, including Cube and Pick Two):**
Left/Right or Tab/Shift+Tab: Navigate cards. Home/End: first/last. Up/Down: card details.
Enter on a card: Select or deselect it. Says "selected" or "deselected".
Space: Confirm the pick. Also reachable as the last element in the Tab cycle.
E: Remaining pick time (human/premier drafts; bot drafts are untimed).
Backspace: Leave the draft.
The screen name carries the position: "Draft Pick, 15 cards, pack 2, pick 5".
Pick Two and other multi-pick drafts additionally announce "take 2 cards" in the screen name,
"selected, 1 of 2" after each Enter, and the name of any earlier choice the game drops to make
room. Ordinary one-card drafts stay quiet about counts — "1 of 1" every pick is dead information.
Pressing Space before enough cards are selected says how many more to pick, rather than nothing.

**Events - Event Page:**
Description paragraphs sit in an "Event Info" group and the win-reward ladder (one entry per
tier, "3 wins: 1,000 Gold, 2 Booster Packs", with "earned"/"current" markers) in a "Rewards"
group, both behind the page's buttons. Enter opens a group, Up/Down walk it, Backspace returns.
Tab/Shift+Tab cycle entry button → Info → Rewards from anywhere on the page (same mechanism as
the deck builder, where the lone buttons are deliberately not Tab stops).

**Events - Paid Entry:**
The game only asks for confirmation on gem entries. Gold and event/draft/sealed tokens are
charged the instant the button is pressed, so the mod requires two presses: the first Enter
reads the fee back ("Entry fee 750 gold. Press Enter again to pay, or move away to cancel."),
the second one pays. Moving to another element cancels it.

**Events - Physical Prize Popup (Arena Direct):**
Backspace deliberately does nothing here. The popup's first button is "Contact Customer
Support", which the game treats as the cancel button, so a reflex Backspace would open a web
browser. Read the body (it contains the registered email and country the prize ships to) and
choose a button with Enter. The support button announces that it opens a web browser.

**Input Fields (Login, Search, etc.):**
Enter: Start editing text field
Escape: Stop editing, return to navigation
Tab: Stop editing and move to next element
Shift+Tab: Stop editing and move to previous element
Arrow Left/Right (while editing): Read character at cursor
Arrow Up/Down (while editing): Read full content

**Duel - Zone Navigation:**
Your Zones: C (Hand/Cards), G (Graveyard), X (Exile), S (Stack), W (Command Zone)
Opponent Zones: Shift+G (Graveyard), Shift+X (Exile), Shift+W (Command Zone)
Within Zone: Left/Right (Navigate cards), Home/End (Jump to first/last)
Card Details: Arrow Up/Down when focused on a card

**Duel - Battlefield:**
Your side: B (Creatures), A (Lands), R (Non-creatures)
Enemy side: Shift+B (Creatures), Shift+A (Lands), Shift+R (Non-creatures)
Row Switching: Shift+Up (Previous row), Shift+Down (Next row)
Within Row: Left/Right (Navigate cards), Home/End (Jump to first/last)
Ctrl+Enter on a stacked entry: Act on every copy in the stack at once. In declare
attackers/blockers this fires the game's own stack-count badge; everywhere else
(targeting, tapping, sacrifice picks) it clicks the copies one at a time and stops
early if the workflow closes mid-way, announcing "N of M clicked". Requires the
"Battlefield stacking" setting (F2); on a non-stacked card it acts as a plain Enter.
Focus is anchored by card identity, so a stack splitting or the board re-laying out
after a click no longer shifts your position in the row.

**Duel - Info:**
T (Turn, phase, and the active player's running timer), L (Life), V (Player Info Zone), I (Extended Card Info: keyword descriptions + other faces)
K (Counter info on focused card)
J (Jump to attachment / target of focused card; repeated J cycles through multiple relations)
M (Your Land Summary), Shift+M (Opponent Land Summary)
D (Your Library), Shift+D (Opponent Library), Shift+C (Opponent Hand Count)
O (Game Log - review recent duel announcements)
N (Currently resolving - announces the top stack item with rules text; "Nothing on the stack" when empty)
E (Your timer), Shift+E (Opponent timer)
Player Info Zone: Left/Right (Switch player), Up/Down (Cycle properties), Enter (Emotes), Backspace (Exit)

**Duel - Full Control & Phase Stops:**
P: Toggle full control (temporary, resets on phase change)
Shift+P: Toggle locked full control (permanent)
Shift+Backspace: Toggle pass until opponent action (soft skip)
Ctrl+Backspace: Toggle skip turn (force skip entire turn)
1-0: Toggle phase stops (1=Upkeep, 2=Draw, 3=First Main, 4=Begin Combat, 5=Declare Attackers, 6=Declare Blockers, 7=Combat Damage, 8=End Combat, 9=Second Main, 0=End Step)
Note: Ctrl is blocked from reaching the game in duels (prevents accidental full control toggle when silencing NVDA)

**Duel - Combat:**
Declare Attackers: Space (All Attack / X Attack), Backspace (No Attacks)
Declare Blockers: Space (Confirm Blocks / Next), Backspace (No Blocks / Cancel Blocks)
Main Phase: Space (Next / To Combat / Pass - clicks primary button)

**Duel - Targeting:**
Tab (Cycle targets), Ctrl+Tab (Cycle opponent targets only), Enter (Select), Backspace (Cancel)

**Duel - Browser (Scry/Surveil/etc.):**
Tab (Navigate all cards), C/D (Jump to top/bottom zone)
Within Zone: Left/Right (Navigate), Home/End (Jump to first/last)
Enter (Toggle card), Space (Confirm), Backspace (Cancel)

**Duel - London Mulligan:**
C (Keep pile), D (Bottom pile)
Left/Right (Navigate), Home/End (Jump to first/last)
Enter (Toggle card), Space (Submit)

**Duel - Mana Color Picker (any-color mana sources):**
Tab/Right (Next color), Shift+Tab/Left (Previous color)
Home/End (Jump to first/last)
Enter (Select color), 1-6 (Direct select by number)
Backspace (Cancel)

**Global:**
F1 (Help Menu - navigable with Up/Down, close with Escape, Backspace, or F1)
F2 (Mod Settings - navigable with Up/Down, Enter to change, close with Escape, Backspace, or F2)
F3 (Current screen), Ctrl+R (Repeat)
Ctrl+Right (Copy current item — the last announcement — to the clipboard; works everywhere: own name+ID in friends list, card names, any focused element)
F4 (Friends panel from menus; Duel Chat from duels)
F5 (Check for / start update)
Ctrl+F1 (Repeat tutorial hint)
Backspace (Back/Dismiss/Cancel - universal)

Do NOT override: Enter, Escape
Note: Tab works for both menu navigation and duel highlights
Note: Arrow keys used differently in menus (navigation) vs duels (zone/card navigation)
Note: Space used contextually during duels (main phase pass, combat confirmations)
Note: Backspace is the universal back/dismiss/cancel key
