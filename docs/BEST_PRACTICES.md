# Accessible Arena - Best Practices

Coding patterns and utilities for the accessibility mod. For game architecture and internals, see [GAME_ARCHITECTURE.md](GAME_ARCHITECTURE.md).

## Input System

### One Input System (since the Unity 6 game update, August 2026)

The game runs with the legacy input backend **disabled** — every call to
`UnityEngine.Input` throws `InvalidOperationException`. The mod compiles without
a reference to `UnityEngine.InputLegacyModule.dll`, so a stray legacy call is a
build error, not a runtime freeze.

**Reading keys in mod code — always via `KeyInput`:**
- `KeyInput.GetKey(KeyCode.X)` / `KeyInput.GetKeyDown(KeyCode.X)` — same shape as the old API
- `KeyInput.AnyKeyDown` — any keyboard key went down this frame (keyboard only)
- `KeyInput.InputString` — characters typed this frame (via `Keyboard.onTextInput`, includes on-screen keyboards)

`KeyInput` (Core/Utils/KeyInput.cs) is a static facade over `IKeyboardBackend`.
The game build uses `InputSystemKeyboardBackend` (Input System package); tests
swap in `FakeKeyboardBackend` with `KeyInput.Backend = fake`.

**Layout awareness — the KeyCode ↔ Key boundary:**
The Input System's `Key` enum is *physical* (US positions); `KeyCode` in mod code
means *the key that types this character* (legacy Windows semantics — on QWERTZ,
KeyCode.Z is the key that types 'z'). Two utilities own the translation:
- `InputSystemKeyboardBackend` maps KeyCode → key control, resolving letters via
  `FindKeyOnCurrentKeyboardLayout` and re-resolving on OS layout changes.
- `KeyMap.ToKeyCode(Key)` maps the game's physical Key values back to KeyCode
  (used by KeyboardManagerPatch, whose target now publishes `Key`).
Never map letters between the two enums by name — that swaps Y and Z on German layouts.

**Blocking keys from the game — three interception layers:**

1. `KeyboardManagerPatch` prefixes `MTGA.KeyboardManager.KeyboardManager.PublishKeyDown/Up`
   (rewritten by WotC on the Input System; publishes physical `Key`, translated via `KeyMap`).
   In DuelScene: Enter/Ctrl/Tab blocked entirely; other scenes per-key consumption
   via `InputManager.ConsumeKey()`. The game type also gained
   `IgnoreKeyUntilReleased(Key)` — unused by the mod so far, available if
   prefix-blocking is ever insufficient.
2. `EventSystemPatch` prefixes `InputSystemUIInputModule.ProcessNavigation` (Submit
   dispatch: toggles, dropdowns, browsers, phase-skip warning) and `IsMoveAllowed`
   (move events: input-field editing, Tab held, BlockSubmitForToggle). The game's
   EventSystem module is `CustomUIInputModule : InputSystemUIInputModule`, wired to
   the project-wide "UI" action map.
3. `EventSystemPatch.ApplyRuntimePatches` prefixes the game's
   `Core.Code.Input.NewInputHandler` callbacks (OnAccept/OnNext/OnPrevious/OnEscape)
   for the Login scene — the ActionSystem path that fires independently of both above.

### Game's Built-in Keybinds (DO NOT OVERRIDE)
- Enter / Space: Accept / Submit
- Escape: Cancel / Back
- Alt (hold): Alt view (card details)

### Mod Navigation Keys

**Menu Navigation:**
- Arrow Up/Down (or W/S): Navigate menu items
- Tab/Shift+Tab: Navigate menu items (same as Arrow Up/Down)
- Arrow Left/Right (or A/D): Carousel/stepper controls
- Home: Jump to first item
- End: Jump to last item
- Page Up/Down: Previous/next collection page (deck builder)
- Ctrl+Page Up/Down: Previous/next section start in deck builder card groups
  (collection: game color-sort buckets; deck list/sideboard: mana values, lands last)

**Input Field Navigation:**
- Tab: Exit input field and move to next element
- Shift+Tab: Exit input field and move to previous element
- Escape: Exit input field (stay on current element)
- F4: Exit input field and toggle Friends panel (works even while editing)
- Arrow Up/Down: Read full input field content
- Arrow Left/Right: Read character at cursor

**Input Field Exit Behavior (January 2026):**
When exiting an input field (via Escape, Tab, or F4), the mod:
1. Deactivates the input field (stops text input)
2. Clears EventSystem selection (`SetSelectedGameObject(null)`)

This ensures `IsAnyInputFieldFocused()` returns false after exit, allowing subsequent
key presses (like Escape to close a popup) to work correctly. MTGA auto-selects input
fields, so clearing selection is required even when the field wasn't actively focused.

**Input Field Up/Down Re-activation (February 2026):**
Unity's `TMP_InputField` treats Up/Down arrows as "finish editing" in single-line fields.
This happens inside `OnUpdateSelected()` (called by `SendUpdateEventToSelectedObject()`),
which runs BEFORE our `MonoBehaviour.Update()`. By the time our code runs, the field is
already deactivated and EventSystem focus has moved to another selectable.

Fix (3 parts):
1. `IsEditingInputField()` checks only the explicit `_inputFieldEditMode` flag, NOT
   `isFocused` (which is already false). The flag is set on Enter and cleared on Escape/Tab.
2. `HandleInputFieldNavigation()` calls `ReactivateInputField()` after Up/Down, which
   restores EventSystem selection and calls `ActivateInputField()`.
3. `GetFocusedInputFieldInfo()` accepts the field even when not `isFocused` if we're in
   explicit edit mode, so content can still be read for announcements.
4. `EventSystemPatch` blocks `SendMoveEventToSelectedObject()` during edit mode as
   defense-in-depth (prevents arrow navigation on key repeat after re-activation).

**Duel Navigation:**
- Tab/Shift+Tab: Cycle highlights (playable cards, targets)
- Arrow keys: Zone/card/battlefield navigation

### Safe Custom Shortcuts
Your Zones (Battle): C (Hand/Cards), B (Battlefield), G (Graveyard), X (Exile), S (Stack)
Opponent Zones: Shift+G (Graveyard), Shift+X (Exile)
Information: T (Turn/phase), L (Life totals), V (Player Info Zone)
Library Counts: D (Your Library), Shift+D (Opponent Library), Shift+C (Opponent Hand)
Card Details: Arrow Up/Down when focused on a card
Zone Navigation: Left/Right (Navigate cards), Home/End (Jump to first/last)
Deck Selection: Shift+Enter to edit deck name (Enter to select deck)
Global: F1 (Help), F3 (Current screen), Ctrl+R (Repeat last)

### Keyboard Manager Architecture
- `MTGA.KeyboardManager.KeyboardManager`: Central keyboard handling
- Priority levels: See "Input Priority" under Main Menu Architecture above

## UI Interaction Patterns

### Critical: Toggle Behavior
**Problem:** `EventSystem.SetSelectedGameObject(toggleElement)` triggers the toggle, changing its state.

**Solution:** Never call SetSelectedGameObject for Toggle components:
```csharp
var toggle = element.GetComponent<Toggle>();
if (toggle == null)
{
    EventSystem.current?.SetSelectedGameObject(element);
}
```

### Dropdown Handling (DropdownStateManager)

MTGA uses `TMP_Dropdown` and `cTMP_Dropdown` for dropdown menus. The mod tracks dropdown state centrally via `DropdownStateManager` (`src/Core/Services/DropdownStateManager.cs`).

**Key Concepts:**
- **Dropdown Edit Mode**: When a dropdown is expanded, the mod defers arrow key navigation to Unity
- **Enter Blocking**: Enter/Submit is fully blocked from the game while in dropdown mode (via Harmony patches on KeyboardManager and EventSystem)
- **Silent Selection + Deferred Notification**: Items are selected via `SetValueWithoutNotify` (bypasses `onValueChanged`), then `onValueChanged` is fired after restoring the callback on close. This prevents chain auto-advance while browsing but still notifies the game when the user confirms.
- **Exit Handling**: Tracks transitions out of dropdown mode for navigator index sync

**DropdownStateManager API:**
```csharp
// Check if currently in dropdown
if (DropdownStateManager.IsInDropdownMode)
    return; // Let Unity handle arrow navigation, mod handles Enter/Escape

// Update state and check for exit transition (call in Update loop)
if (DropdownStateManager.UpdateAndCheckExitTransition())
{
    SyncIndexToFocusedElement(); // Re-sync after dropdown closes
}

// Notify when opening/closing dropdown
DropdownStateManager.OnDropdownOpened(dropdownObject); // Sets _blockEnterFromGame
DropdownStateManager.OnDropdownClosed();               // Clears blocking, starts Submit block window

// Prevent re-entry for brief period (e.g., after auto-close)
DropdownStateManager.SuppressReentry();

// Check if Enter should be blocked from game
if (DropdownStateManager.ShouldBlockEnterFromGame) // Used by Harmony patches
```

**User Flow:**
1. Navigate to dropdown with arrow keys
2. Press Enter to open dropdown (onValueChanged suppressed)
3. Use Up/Down to navigate items (Unity handles this)
4. Press Enter to select item (value set silently, pending notification stored)
5. Dropdown closes, onValueChanged restored and fired with selected value
6. Or press Escape/Backspace to cancel (onValueChanged restored, no notification)

**Integration Points:**
- `BaseNavigator.HandleInput()` - Checks dropdown mode before custom navigation
- `BaseNavigator.SelectDropdownItem()` - Silent value set via reflection
- `EventSystemPatch` - Blocks SendSubmitEventToSelectedObject when `ShouldBlockEnterFromGame`
- `KeyboardManagerPatch` - Blocks Enter from game's KeyboardManager when `ShouldBlockEnterFromGame`
- `UIFocusTracker` - Delegates dropdown state to DropdownStateManager
- `GeneralMenuNavigator` - Uses DropdownStateManager for overlay filtering

**Single-Item Dropdown Edge Case:**
When a dropdown has only one option (e.g., friend picker with one friend online), Unity's Up/Down keys do nothing because there is nowhere to move. The mod detects this case (`options.Count == 1`) and consumes the arrow keys, re-announcing the current value to provide feedback. Before Enter selection, the mod re-sets EventSystem focus on the dropdown GameObject to ensure the pointer click targets the correct element (focus can drift to the input field sibling).

**Friend-Picker Dropdowns (cTMP_Dropdown):**
Some popups (e.g., invite opponent) use `cTMP_Dropdown` as a friend picker with `value = -1` and empty caption text. These dropdowns are siblings of the input field under a common parent (e.g., `Invitee_InputField`), not children of it. `GetDropdownDisplayValue` handles this by falling back to `options[0].text` when the caption is empty and `value == -1`.

**See Also:** [DROPDOWN_HANDLING.md](DROPDOWN_HANDLING.md) for detailed architecture and state machine documentation.

### CustomButton Pattern
- Game uses `CustomButton` component (not Unity's standard `Button`)
- CustomButton has TWO activation mechanisms:
  1. `_onClick` UnityEvent field - Secondary effects (sounds, animations)
  2. `IPointerClickHandler` - Primary game logic (state changes, navigation)
- Use `UIActivator.Activate()` which handles both automatically

**Critical Discovery (January 2026):**
CustomButton's `_onClick` UnityEvent is NOT where the main game logic lives. The actual
functionality (tab switching, deck selection, button actions) is implemented in
`IPointerClickHandler.OnPointerClick()`. Invoking only `_onClick` via reflection produces
sounds but doesn't trigger state changes.

**Current UIActivator Strategy for CustomButtons:**
1. Detect CustomButton component via `HasCustomButtonComponent()`
2. Set element as selected in EventSystem (`SetSelectedGameObject`)
3. Send pointer events (enter, down, up, click)
4. Send Submit event (keyboard Enter activation)
5. Also invoke `_onClick` via reflection for secondary effects

**Activation Sequence in `SimulatePointerClick()`:**
```csharp
// 1. Select in EventSystem
eventSystem.SetSelectedGameObject(element);

// 2. Pointer event sequence
ExecuteEvents.Execute(element, pointer, ExecuteEvents.pointerEnterHandler);
ExecuteEvents.Execute(element, pointer, ExecuteEvents.pointerDownHandler);
ExecuteEvents.Execute(element, pointer, ExecuteEvents.pointerUpHandler);
ExecuteEvents.Execute(element, pointer, ExecuteEvents.pointerClickHandler);

// 3. Submit event (keyboard activation)
ExecuteEvents.Execute(element, baseEventData, ExecuteEvents.submitHandler);

// 4. Direct IPointerClickHandler invocation
foreach (var handler in element.GetComponents<IPointerClickHandler>())
    handler.OnPointerClick(pointer);
```

**Why onClick Reflection Alone Doesn't Work:**
- Tabs (Play/Ranked/Brawl): onClick plays sound, but IPointerClickHandler changes mode
- Deck buttons: onClick may be empty, IPointerClickHandler handles selection
- The Harmony patches for `PlayBladeVisualState` and `IsDeckSelected` only fire when
  the actual pointer handlers execute, not when onClick is invoked

### StyledButton Pattern
- Used for prompt buttons (Continue, Cancel) in pre-battle and duel screens
- Inherits from `Selectable` (found via `FindObjectsOfType<Selectable>()`)
- Implements `IPointerClickHandler` - use `UIActivator.SimulatePointerClick()` directly
- Does NOT respond to `onClick.Invoke()` or reflection-based method calls

### Primary/Secondary Button Pattern (Language-Agnostic)

**Key Insight:** MTGA uses two consistent prompt buttons throughout all game phases:
- **`PromptButton_Primary`** - Always the "proceed/confirm" action
- **`PromptButton_Secondary`** - Always the "cancel/skip" action

The button **GameObject names** never change regardless of language. Only the **text labels** change.

**Declare Attackers Phase:**
- Primary: "All Attack" / "X Attackers" (German: "Alle angreifen" / "X Angreifer")
- Secondary: "No Attacks" (German: "Keine Angriffe")

**Declare Blockers Phase:**
- Primary: "No Blocks" → "X Blocker" / "Next" / "Confirm"
- Secondary: "No Blocks" / "Cancel Blocks"

**Main Phase:**
- Primary: "Pass" / "Resolve" / "Next" / "End Turn"
- Secondary: (varies by context)

**Language-Agnostic Detection:**
```csharp
// CORRECT - Find by GameObject name (works in any language)
foreach (var selectable in FindObjectsOfType<Selectable>())
{
    if (selectable.gameObject.name.Contains("PromptButton_Primary"))
    {
        string buttonText = UITextExtractor.GetButtonText(selectable.gameObject);
        UIActivator.SimulatePointerClick(selectable.gameObject);
        _announcer.Announce(buttonText, AnnouncementPriority.Normal);
    }
}

// WRONG - Text matching breaks with localization
if (buttonText.Contains("Attack")) // Fails in German!
```

**Implementation Pattern:**
1. Find button by name (`PromptButton_Primary` or `PromptButton_Secondary`)
2. Extract localized text for announcement
3. Click the button
4. Announce the localized text to user

This pattern is used in:
- `CombatNavigator` - Space clicks Primary, Backspace clicks Secondary
- `BrowserNavigator` - Space clicks Primary (confirm), Backspace clicks Secondary (cancel)
- `HotHighlightNavigator` - Finds Primary button and extracts count from text (selection mode)

### Input Field Text
- Empty fields contain zero-width space (U+200B), not empty string
- Always check for TMP_InputField BEFORE checking TMP_Text children
- Password fields: announce character count, not content

**Input Field Navigation (BaseNavigator):**
BaseNavigator caches the editing input field in `_editingInputField` to avoid expensive `FindObjectsOfType` calls during navigation. The `GetFocusedInputFieldInfo()` helper consolidates TMP_InputField and legacy InputField handling:
```csharp
private struct InputFieldInfo
{
    public bool IsValid;
    public string Text;
    public int CaretPosition;
    public bool IsPassword;
    public GameObject GameObject;
}
```
This helper is used by `AnnounceCharacterAtCursor()` and `AnnounceCurrentInputFieldContent()`.
When in explicit edit mode (`_editingInputField != null`), `GetFocusedInputFieldInfo()` accepts
the field even if `isFocused` is false (handles Up/Down deactivation in single-line fields).
`ReactivateInputField()` restores the field after Up/Down by calling `SetSelectedGameObject()`
and `ActivateInputField()`.

### EventSystem Limitations
- `EventSystem.currentSelectedGameObject` is often null in MTGA
- Most screens use CustomButton/EventTrigger which don't register with EventSystem
- UIFocusTracker's OnFocusChanged event rarely fires due to this
- Navigation is handled by custom Navigator classes (GeneralMenuNavigator, DuelNavigator, etc.)
- Card navigation preparation must happen in navigators, not via focus events

## Centralized Strings (Localization-Ready)

All user-facing announcement strings are centralized in `Core/Models/Strings.cs`. This enables future localization and ensures consistency.

### Using Strings

**Always use the Strings class for announcements:**
```csharp
// Static strings (constants)
_announcer.Announce(Strings.NoCardSelected, AnnouncementPriority.High);
_announcer.Announce(Strings.EndOfZone, AnnouncementPriority.Normal);

// Dynamic strings (methods)
_announcer.Announce(Strings.CannotActivate(cardName), AnnouncementPriority.High);
_announcer.Announce(Strings.ZoneWithCount(zoneName, count), AnnouncementPriority.High);
```

**Never hardcode announcement strings:**
```csharp
// BAD - hardcoded string
_announcer.Announce("No card selected", AnnouncementPriority.High);

// GOOD - centralized string
_announcer.Announce(Strings.NoCardSelected, AnnouncementPriority.High);
```

### String Categories in Strings.cs

- **General/System** - ModLoaded, Back, NoSelection, NoAlternateAction, etc.
- **Activation** - CannotActivate(), CouldNotPlay(), NoCardSelected
- **Menu Navigation** - OpeningPlayModes, ReturningHome, etc.
- **Login/Account** - Field prompts, action confirmations
- **Battlefield Navigation** - Row announcements, boundaries
- **Zone Navigation** - Zone announcements, boundaries
- **Targeting** - Target selection messages
- **Combat** - Attack/block button errors
- **Card Actions** - NoPlayableCards, SpellCast
- **Discard** - Selection counts, submission messages
- **Card Info** - Navigation boundaries

### Adding New Strings

1. Add the string to the appropriate category in `Strings.cs`
2. Use a constant for static strings, a method for dynamic strings with parameters
3. Use the new string in your code via `Strings.YourNewString`

**Example - Adding a static string:**
```csharp
// In Strings.cs
public const string NewFeatureMessage = "New feature activated";

// In your code
_announcer.Announce(Strings.NewFeatureMessage, AnnouncementPriority.Normal);
```

**Example - Adding a dynamic string:**
```csharp
// In Strings.cs
public static string DamageDealt(string source, int amount, string target) =>
    $"{source} deals {amount} to {target}";

// In your code
_announcer.Announce(Strings.DamageDealt("Lightning Bolt", 3, "opponent"), AnnouncementPriority.High);
```

### Activation Announcements

**Do NOT announce successful activations** - they are informational clutter. Only announce failures:

```csharp
var result = UIActivator.SimulatePointerClick(card);
if (!result.Success)
{
    _announcer.Announce(Strings.CannotActivate(cardName), AnnouncementPriority.High);
}
// No announcement on success - the game's response is the feedback
```

## General Utilities

These utilities are used throughout the mod for UI interaction, text extraction, and card detection.

### ReflectionUtils (Always Use for Reflection)

Centralized reflection constants and type lookup. Import via `using static`:
```csharp
using static AccessibleArena.Core.Utils.ReflectionUtils;
```

**BindingFlags constants** (use instead of inline `BindingFlags.NonPublic | BindingFlags.Instance`):
```csharp
// Private fields, methods, properties
var field = type.GetField("_myField", PrivateInstance);
var method = type.GetMethod("MyMethod", PrivateInstance);

// Public members
var prop = type.GetProperty("MyProp", PublicInstance);

// Both public and private (when you don't know the visibility)
var member = type.GetField("_field", AllInstanceFlags);
```

**Extra flags** — append when needed (these are NOT covered by the constants):
```csharp
// Protected members on base classes
type.GetField("_protectedField", PrivateInstance | BindingFlags.FlattenHierarchy);

// Static members
type.GetField("s_instance", BindingFlags.NonPublic | BindingFlags.Static);

// Only declared on this type (not inherited)
type.GetMethod("Method", PrivateInstance | BindingFlags.DeclaredOnly);
```

**FindType()** — finds a type by full name across all loaded assemblies with name-only fallback:
```csharp
Type cardDataType = FindType("GreClient.CardData.CardData");
Type holderType = FindType("Wotc.Mtga.CardParts.CardHolderType");
```

### Choosing a Reflection Cache

Two caching styles exist. Picking the wrong one causes silent failures, so match the cache to the shape of the input.

**`ReflectionCache<THandles>` (`Core/Utils/ReflectionCache.cs`) — one stable type per cache.**
`EnsureInitialized(type)` resolves handles on the first successful call and then **ignores the type argument forever**. That is exactly right for a service that inspects a single game type (`CardDatabase`, a specific controller, one holder class).

It is the wrong tool when the same code path receives objects of several types:
- Once initialized on type A, a later object of type B still returns `true`, and `FieldInfo.GetValue(bObject)` throws `ArgumentException` — usually swallowed by a `catch`, so the feature just goes quiet.
- Failures are never cached, so an unresolvable type re-runs the builder and re-logs `Could not resolve required handles for ...` on *every* event.

**`DuelAnnouncer.GetFieldValue<T>` / `LookupMember` — many types, keyed per (Type, name).**
`DuelAnnouncer` (`DuelAnnouncer.cs`, Helper Methods region) keys a `ConcurrentDictionary<(Type, string), MemberInfo>`, resolves fields *and* properties transparently, and negative-caches "member does not exist" so a missing member costs one lookup and returns `default`.

Use this inside the announcer and anywhere else that handles a polymorphic stream of game objects — most notably UX events, where several distinct event classes map to the same `DuelEventType`:
```csharp
// Safe across event shapes: the wrong event type simply yields null.
if (!(GetFieldValue<IEnumerable>(uxEvent, "_revealEvents") is IEnumerable records))
    return null;

uint ownerId = GetFieldValue<uint>(record, "OwnerId");   // public field
uint grpId   = GetFieldValue<uint>(instance, "GrpId");   // property — same call
```

Rule of thumb: one type per cache → `ReflectionCache<THandles>`; one call site, many types → keyed member lookup.

### GameServices: Pantry and MessageBus

Many game controllers are not on any GameObject; they live in the game's service locator
`Wizards.Mtga.Pantry`, and newer UI talks through `Wizards.MessagingBus.MessageBus` instead of
direct calls. Both are generic statics. `Core/Utils/GameServices.cs` wraps them with per-type caching
and one-time failure logging:

```csharp
// Pantry.Get<SocialV2_SocialBladeController>()
var controller = GameServices.Get("SocialV2_SocialBladeController");

// MessageBus.Raise(new Message_SocialBladeGatheringSelection(gathering))
var messageType = GameServices.ResolveType("Wizards.Arena.Gathering.Message_SocialBladeGatheringSelection");
GameServices.Raise(Activator.CreateInstance(messageType, gathering));
```

Raising the message a button raises is often the cleanest way to act on a recycled or virtualized
list: the row for the item may not exist, but the message does the same thing. Older code builds
`Pantry.Get` by hand (AchievementsNavigator, CardTileActivator, DeckCosmeticsReader); new code
should use GameServices. `ResolveType` caches full-name lookups; `ReflectionUtils.FindType` scans
every assembly on each call.

### GameTypeNames & SceneNames (Always Use for Game Strings)

Centralized string constants for game type names and scene names. Prevents typos and enables rename-refactoring.

**GameTypeNames** — import with alias (NOT `using static`, to avoid collisions with game types):
```csharp
using T = AccessibleArena.Core.Constants.GameTypeNames;

// Use with T. prefix
if (typeName == T.CustomButton || typeName == T.CustomButtonWithTooltip) { ... }
if (typeName == T.DuelSceneCDC) { ... }
if (typeName == T.CardPoolHolder) { ... }

// Fully-qualified names for FindType() calls
Type navType = FindType(T.NavContentControllerFQ);
```

**SceneNames** — import with alias:
```csharp
using SceneNames = AccessibleArena.Core.Constants.SceneNames;

if (sceneName == SceneNames.DuelScene) { ... }
if (sceneName == SceneNames.Bootstrap) { ... }
```

**Why aliases, not `using static`:** Constants like `CustomButton`, `GameManager`, `Bootstrap` collide with actual C# types from Core.dll and Assembly-CSharp.dll. The `T.` / `SceneNames.` prefix avoids ambiguity.

**Adding new constants:** When you encounter a new hardcoded game type or scene name, add it to the appropriate constants file instead of using the string inline.

### UIActivator (Always Use for Activation)
Handles all element types automatically:
```csharp
var result = UIActivator.Activate(element);
// result.Success, result.Message, result.Type
```

**Activation Order (in `Activate()`):**
1. TMP_InputField → ActivateInputField()
2. InputField → Select()
3. Toggle → toggle.isOn (with CustomButton handling if present)
4. **CustomButton → SimulatePointerClick + TryInvokeCustomButtonOnClick** (checked BEFORE Button)
5. Button → onClick.Invoke() (only if no CustomButton)
6. Child Button → onClick.Invoke()
7. Clickable in hierarchy → SimulatePointerClick on child
8. Fallback → SimulatePointerClick

**Why CustomButton before Button:** MTGA elements like Link_LogOut have BOTH Button and CustomButton components. The game logic responds to CustomButton pointer events, not Button.onClick. Checking CustomButton first ensures proper activation.

**SimulatePointerClick() sequence (updated January 2026):**
1. SetSelectedGameObject in EventSystem
2. Pointer events: enter → down → up → click
3. Submit event (keyboard Enter)
4. Click on immediate children
5. Direct IPointerClickHandler invocation

Handles: Button, Toggle, TMP_InputField, InputField, CustomButton (via pointer simulation + onClick)

**Card Playing from Hand:**
```csharp
UIActivator.PlayCard(card, (success, message) =>
{
    if (success)
        announcer.Announce($"Played {cardName}", AnnouncementPriority.Normal);
    else
        announcer.Announce($"Could not play {cardName}", AnnouncementPriority.High);
});
```

Sends the click the game accepts for that zone, then verifies the outcome:

- **Hand and Library** need a double click (`clickCount = 2` →
  `SimpleInteractionType.DoublePrimary`). `ActionsAvailableWorkflow.CanClickOnCDC`
  rejects a single Primary click on a card lying in hand — that click only picks the
  card up as a drag, which the game completes as a cast solely when the physical mouse
  pointer is above 30% of screen height. Never rely on that (issue #110).
- **Command zone and elsewhere** take the `default:` branch and are clickable as
  Primary, so a commander casts on `SimulatePointerClick`.
- `success` is not "the click was delivered" but "the game acted on it": the card left
  its holder, or a prompt opened (targeting, mana color picker, confirmation, modal
  chooser). See `CardPlayVerifier`.
- Selection mode (discard, "choose a card") is different again — `SelectCardsWorkflow`
  accepts only Primary — so route those to `SimulatePointerClick`, not `PlayCard`.

### UITextExtractor
Extracts text:
```csharp
string text = UITextExtractor.GetText(element);
```

**Button Text Extraction (use for buttons):**
```csharp
// Searches ALL TMP_Text children (including inactive), skips icons
string label = UITextExtractor.GetButtonText(buttonObj, "Fallback");
```
Use `GetButtonText()` instead of `GetText()` for buttons because:
- Searches all text children, not just the first
- Includes inactive children (important for MTGA's button structure)
- Skips single-character content (often icons)
- Handles zero-width spaces automatically

**Text Cleaning (public utility):**
```csharp
string clean = UITextExtractor.CleanText(rawText);
```
Removes: zero-width spaces (`\u200B`), rich text tags, normalizes whitespace.

**Tooltip Text Fallback (for image-only buttons):**
When no text is found via TMP_Text, siblings, or other extractors, `GetText()` tries `TryGetTooltipText()` as a last resort. This reads the `LocString` field from `TooltipTrigger` via reflection. Only used when the tooltip text is under 60 chars to avoid verbose descriptions. Examples:
- `Nav_Settings` (image-only) -> "Optionen anpassen" (from tooltip)
- `Nav_Learn` (image-only) -> "Kodex des Multiversums" (from tooltip)
- `Nav_Coins` (has text "28,025") -> tooltip never reached (text already found)

### CardDetector
Card detection utilities (cached for performance). Delegates to CardModelProvider for model access and CardStateProvider/DeckCardProvider for categorization and deck cards:
```csharp
// Detection (CardDetector's core responsibility)
bool isCard = CardDetector.IsCard(element);
GameObject root = CardDetector.GetCardRoot(element);
bool hasTargets = CardDetector.HasValidTargetsOnBattlefield();
CardDetector.ClearCache(); // Call on scene change (clears both caches)

// Card info extraction (delegates to CardModelProvider/DeckCardProvider, falls back to UI)
CardInfo info = CardDetector.ExtractCardInfo(element);
List<CardInfoBlock> blocks = CardDetector.GetInfoBlocks(element);

// Build info blocks from CardInfo struct (no GameObject needed)
// Useful when you have card data but no on-screen card (e.g., store details)
List<CardInfoBlock> blocks = CardDetector.BuildInfoBlocks(cardInfo);

// Card categorization (delegates to CardStateProvider)
var (isCreature, isLand, isOpponent) = CardDetector.GetCardCategory(card);
bool creature = CardDetector.IsCreatureCard(card);
bool land = CardDetector.IsLandCard(card);
bool opponent = CardDetector.IsOpponentCard(card);
```

### CardModelProvider (split into 5 files)

The original CardModelProvider was split into 5 focused files:
- **CardModelProvider.cs** (2,185 lines) - Core: component access, name lookup, mana parsing, card info extraction
- **CardTextProvider.cs** (606 lines) - Ability text, flavor text, artist names, localized text lookups (internal, called by CardModelProvider)
- **CardStateProvider.cs** (1,170 lines) - Attachments, combat state, targeting, counters, card categorization
- **DeckCardProvider.cs** (795 lines) - Deck list cards, sideboard cards, read-only deck cards
- **ExtendedCardInfoProvider.cs** (609 lines) - Keyword descriptions, linked face info

Direct access to card Model data. Use when you already have a card and need its properties:
```csharp
// Component access (CardModelProvider)
Component cdc = CardModelProvider.GetDuelSceneCDC(card);
object model = CardModelProvider.GetCardModel(cdc);

// Card info from GameObject (CardModelProvider - finds Model via CDC or MetaCardView)
CardInfo? info = CardModelProvider.ExtractCardInfoFromModel(cardGameObject);

// Card info from any data object (CardModelProvider)
CardInfo info = CardModelProvider.ExtractCardInfoFromObject(dataObject);

// Name lookup from database (CardModelProvider)
string name = CardModelProvider.GetNameFromGrpId(grpId);

// Card categorization (CardStateProvider)
var (isCreature, isLand, isOpponent) = CardStateProvider.GetCardCategory(card);

// Combat/targeting state (CardStateProvider)
string combatState = CardStateProvider.GetCombatStateText(card);
string targetingText = CardStateProvider.GetTargetingText(card);
string counters = CardStateProvider.GetCountersFromCard(card);

// Deck list cards (DeckCardProvider)
List<DeckCardInfo> deckCards = DeckCardProvider.GetDeckListCards();
List<DeckCardInfo> sideboardCards = DeckCardProvider.GetSideboardCards();

// Extended info (ExtendedCardInfoProvider)
List<string> keywords = ExtendedCardInfoProvider.GetKeywordDescriptions(card);
List<CardInfoBlock> linkedFace = ExtendedCardInfoProvider.GetLinkedFaceInfo(card);

// Build navigable info blocks from CardInfo (no GameObject needed)
List<CardInfoBlock> blocks = CardDetector.BuildInfoBlocks(info);
```

**Card info extraction hierarchy:**
- `CardDetector.ExtractCardInfo(gameObject)` - Entry point. Tries deck list, then Model, then UI fallback
- `CardModelProvider.ExtractCardInfoFromModel(gameObject)` - Finds Model via CDC/MetaCardView, delegates to `ExtractCardInfoFromObject`
- `CardModelProvider.ExtractCardInfoFromObject(dataObj)` - Shared extraction from any card data object. Name uses TitleId via GreLocProvider, type line uses TypeTextId/SubtypeTextId. Falls back to CardTitleProvider (name) or structured enums (types) if loc IDs unavailable. Only shows P/T for creatures. Resolves artist from Printing sub-object.
- `CardModelProvider.ExtractCardInfoFromCardData(cardData, grpId)` - Extraction from CardPrintingData. Also uses TitleId and TypeTextId/SubtypeTextId for localized names and type lines.

**Type detection vs display:**
- For **display** (type line shown to user): Always use `info.TypeLine` from CardInfo - already localized by extraction methods
- For **internal type checks** (isCreature, isLand): Use `CardStateProvider.GetCardCategory(go)`, `IsCreatureCard(go)`, or `IsLandCard(go)` - these check enum values directly and are language-agnostic
- **Never** match English strings against `info.TypeLine` for type detection - it is localized

**When to use which:**
- **CardDetector.ExtractCardInfo**: Default choice - handles all card types with automatic fallback
- **CardModelProvider.ExtractCardInfoFromModel**: When you have a card GameObject and want Model-based extraction only
- **CardModelProvider.ExtractCardInfoFromObject**: When you have a raw data object (not a GameObject) like store CardData, and want full card info extraction
- **CardStateProvider**: When you need combat state, targeting, counters, or card categorization
- **DeckCardProvider**: When you need deck list, sideboard, or read-only deck cards
- **ExtendedCardInfoProvider**: When you need keyword descriptions or linked face info
- **CardDetector.BuildInfoBlocks(CardInfo)**: When you have a CardInfo struct and need navigable info blocks without a GameObject (e.g., store details view)

**Mana Cost Parsing:**
The Model's `PrintedCastingCost` is a `ManaQuantity[]` array. Each ManaQuantity has:
- `Count` field (UInt32): How many mana of this type (e.g., 2 for {2})
- `Colors` field (ManaColor[]): Color(s) of the mana
- `IsGeneric` property: True for colorless/generic mana
- `IsHybrid` property: True for hybrid mana (e.g., {W/U})
- `IsPhyrexian` property: True for Phyrexian mana

Example for {2}{U}{U}:
- Entry 1: Count=2, IsGeneric=true → "2"
- Entry 2: Count=2, Color=Blue → "Blue, Blue"
- Result: "2, Blue, Blue"

**Detection Priority** (fast to slow):
1. Object name patterns: CardAnchor, NPERewardPrefab_IndividualCard, MetaCardView, CDC #
2. Parent name patterns (one level up)
3. Component names: BoosterMetaCardView, RewardDisplayCard, Meta_CDC, CardView

**Target Detection:**
`HasValidTargetsOnBattlefield()` scans battlefield and stack for cards with active `HotHighlight` children.
Used by DuelNavigator and DiscardNavigator to detect targeting mode vs other game states.

### CardInfoNavigator
Handles Arrow Up/Down navigation through card info blocks.

**Automatic Activation:** Card navigation activates automatically when Tab focuses a card.
No Enter required - just press Arrow Down to hear card details.

**Lazy Loading:** For performance, card info is NOT extracted when focus changes.
Info blocks are only loaded on first Arrow press. This allows fast Tab navigation
through many cards without performance impact.

**Manual Activation (legacy):**
```csharp
AccessibleArenaMod.Instance.ActivateCardDetails(element);
```

**Preparing for a card (used by navigators):**
```csharp
// Default (Hand zone)
AccessibleArenaMod.Instance.CardNavigator.PrepareForCard(element);
// With explicit zone
AccessibleArenaMod.Instance.CardNavigator.PrepareForCard(element, ZoneType.Battlefield);
```

**Info block order varies by zone:**
- Hand/Stack/Other: Name, Mana Cost, Power/Toughness, Type, Rules, Flavor, Rarity, Artist
- Battlefield: Name, Power/Toughness, Type, Rules, Mana Cost, Flavor, Rarity, Artist
- Selection browsers (SelectCards/SelectCardsMultiZone): Name, Rules, Mana Cost, Power/Toughness, Type, Flavor, Rarity, Artist

On battlefield, mana cost is less important (card already in play), so it's shown after rules text.
In selection browsers, cards represent options with different effects, so rules text comes first. Left/Right navigation also announces rules text instead of card name.

### ExtendedInfoNavigator
Modal navigable menu for extended card info (I key). Follows the same pattern as HelpNavigator.

**Opening:** Called from any navigator (DuelNavigator, BaseNavigator) when I key is pressed while a card is focused.
Items are built dynamically from the focused card's keyword descriptions and linked face info. Works in all screens - outside duels, extracts individual ability texts from card model directly when AbilityHangerProvider is unavailable.

```csharp
var extInfoNav = AccessibleArenaMod.Instance?.ExtendedInfoNavigator;
var cardNav = AccessibleArenaMod.Instance?.CardNavigator;
if (extInfoNav != null && cardNav != null && cardNav.IsActive && cardNav.CurrentCard != null)
{
    extInfoNav.Open(cardNav.CurrentCard);
}
```

**Item structure:**
- Each keyword = 1 entry (e.g., "Flying: This creature can't be blocked except by creatures with flying or reach.")
- Linked face = multiple entries: "Other face: Card Name", "Mana cost: {2}{U}", "Type: Creature", "P/T: 2/3", "Rules text: ..."

**Input handling:** Blocks all other input while open (ModMenuActive flag).
- Up/Down/W/S: Navigate entries
- Home/End: Jump to first/last
- I/Backspace/Escape: Close menu

**Priority:** Third in the modal menu chain (Help > Settings > ExtendedInfo).

## Duel Services

These services are specific to the DuelScene and handle in-game events and navigation.

### DuelAnnouncer
Announces game events via Harmony patch on `UXEventQueue.EnqueuePending()`.

**Working Announcements:**
- Turn changes: "Turn X. Your turn" / "Turn X. Opponent's turn"
- Card draws: "Drew X card(s)" / "Opponent drew X card(s)"
- Spell resolution: "Spell resolved" (when stack empties)
- Stack announcements: "Cast [card name]" when spell goes on stack
- Phase announcements: Upkeep, draw, main phases, combat steps (declare attackers/blockers, damage, end of combat)
- Phase debounce: 100ms debounce prevents announcement spam during auto-skip (only the final phase is spoken)
- Combat announcements: "Combat begins", "[Name] [P/T] attacking", "Attacker removed"
- Attacker count: "X attackers" when leaving declare attackers phase (summary)
- Opponent plays: "Opponent played a card" (hand count decrease detection)
- Combat damage: "[Card] deals [N] to [target]" (see Combat Damage Announcements below)
- Opponent reveals: "Opponent Revealed [card name], [rules text]" (see Reveal Announcements below)

**Reveal Announcements:**

Reveals never arrive as zone transfers — the card does not move, the game only adds a view to the
`Revealed` zone holder (see GAME_ARCHITECTURE.md, UXEvent System). `BuildRevealAnnouncement` therefore
reads the event directly.

*Implementation notes:*
- `RevealCardsUXEvent._revealEvents` is a `List<CardRevealedEvent>`; `UpdateRevealedCardUXEvent` maps to
  the same `DuelEventType.CardRevealed` but has no such list, so the builder must degrade to `null`
  instead of throwing. Use `GetFieldValue` (keyed per type, negative-cached), not `ReflectionCache`.
- `CardRevealedEvent.EventType` / `OwnerId` / `RevealedInstance` are public **fields**;
  `MtgCardInstance.GrpId` is a **property**. `GetFieldValue` handles both.
- Only `EventType == "Reveal"` is announced. `Create`/`Delete` maintain the face-up cards in the
  opponent's hand and would produce duplicate speech.
- Records with `OwnerId == _localPlayerId` are skipped: your own reveals (explore, scry-likes) are
  already covered by the browser navigators and the card would be announced twice.
- Ownership is a numeric `OwnerId` only — reveal events carry no zone string, so
  `TryUpdateLocalPlayerIdFromZoneString` (the usual self-correction for `_localPlayerId`) has
  nothing to parse. When the seat is still unknown, `TryResolveLocalPlayerIdFromGameState`
  (`DuelAnnouncer.Commander.cs`) reads `MtgGameState.LocalPlayer.InstanceId` from the live game
  state; the announcement is suppressed only if that fails too.
- Rules text is appended unless the `BriefOpponentAnnouncements` setting is on, matching
  `BuildStackAnnouncement`. Rules text is dropped entirely for batches larger than
  `REVEAL_RULES_TEXT_MAX_CARDS` cards so a mass reveal stays listenable.

**Individual Attacker Announcements (January 2026):**

Each creature declared as an attacker is announced individually with name and power/toughness.
This matches the visual feedback sighted players see when creatures are tapped to attack.

*Implementation:*
- Triggered by `AttackLobUXEvent` for each attacking creature
- Uses `_attackerId` field to get the creature's InstanceId
- Looks up card name via `FindCardNameByInstanceId()` and P/T via `GetCardPowerToughnessByInstanceId()`

*Example Announcements:*
- "Goblin Bruiser 3/3 attacking"
- "Serra Angel 4/4 attacking"

**Attacker Count Summary (January 2026):**

When the declare attackers phase ends, a summary count is announced before the next phase.
This gives an overview when multiple attackers were declared.

*Implementation:*
- Detected in `BuildPhaseChangeAnnouncement()` when `_currentStep` was "DeclareAttack" and new step differs
- Uses `CountAttackingCreatures()` which scans for cards with active "IsAttacking" child indicator

*Example Announcements:*
- "2 attackers. Declare blockers" (transitioning to blockers phase)
- "1 attacker. Declare blockers"

**Blocker Phase Announcements (January 2026, enriched February 2026):**

The `CombatNavigator` tracks blocker selection and assignment during the declare blockers phase.
Uses **model-based detection** via `CardStateProvider` for attacking/blocking state, with UI fallback.
Resolves blocker-attacker relationships via `Instance.BlockingIds` / `Instance.BlockedByIds` fields.

*Two States Tracked:*
1. **Selected blockers** - Creatures clicked as potential blockers (have `SelectedHighlightBattlefield` + `CombatIcon_BlockerFrame`) - UI-only, no model equivalent
2. **Assigned blockers** - Creatures confirmed to block an attacker (model: `Instance.IsBlocking` property, UI fallback: active `IsBlocking` child)

*Announcements:*
- When selecting potential blockers: "3/4 blocking" (combined power/toughness)
- When assigning blockers to attackers: "Cat blocking Angel" (resolves `BlockingIds` to attacker name)
- Fallback if `BlockingIds` not yet populated: "Cat assigned"
- Navigating assigned blocker: "Cat, blocking Angel, 2 of 5"
- Navigating blocked attacker: "Angel, attacking, blocked by Cat, 3 of 5"
- Navigating unblocked attacker: "Angel, attacking, 3 of 5" (unchanged)

*Blocking Workflow:*
1. Click a potential blocker → "X/Y blocking" (combined P/T of selected blockers)
2. Click an attacker to assign the blocker(s) → "[Name] blocking [Attacker]"
3. Repeat for other blockers/attackers
4. Press Space to confirm all blocks

*Tracking Reset:*
- Selected blocker tracking clears when blockers are assigned (IsBlocking activates)
- Both trackers reset when entering/exiting the declare blockers phase
- This prevents the P/T announcement from persisting after assignment

*Model Fields on `MtgCardInstance` (accessed via reflection):*
- `IsAttacking` (property, bool) - true when declared as attacker
- `IsBlocking` (property, bool) - true when assigned as blocker
- `BlockingIds` (field, `List<uint>`) - InstanceIds of attackers this blocker is blocking
- `BlockedByIds` (field, `List<uint>`) - InstanceIds of blockers blocking this attacker
- Access chain: `GetDuelSceneCDC(card)` → `GetCardModel(cdc)` → `GetModelInstance(model)` → read prop/field

*Key Methods in CombatNavigator:*
```csharp
UpdateBlockerSelection()      // Called each frame, tracks both states
FindSelectedBlockers()        // Finds creatures with selection highlight + blocker frame
FindAssignedBlockers()        // Finds creatures with IsBlocking active
IsCreatureSelectedAsBlocker() // Checks selection highlight + blocker frame (UI-only)
IsCreatureAttacking()         // Model-first via CardStateProvider, UI fallback
IsCreatureBlocking()          // Model-first via CardStateProvider, UI fallback
GetBlockingText()             // Resolves BlockingIds → "blocking Angel"
GetBlockedByText()            // Resolves BlockedByIds → "blocked by Cat"
```

*UI Indicators (still used for "can block"/"can attack"/"selected to block"):*
- `CombatIcon_AttackerFrame` - creature can attack (during declare attackers)
- `CombatIcon_BlockerFrame` - creature can block (during declare blockers)
- `SelectedHighlightBattlefield` - creature is selected/highlighted
- `IsAttacking` child (active) - UI fallback for transitional states (Lobbed animations)
- `IsBlocking` child (active) - UI fallback for blocker detection
- `TappedIcon` - tapped state (non-attackers only)

**Combat Damage Announcements (January 2026):**

Combat damage is announced via `CombatFrame` events which contain `DamageBranch` objects.

*Announcement Queue Fix:*
Changed `AnnouncementService` to only interrupt for `Immediate` priority. Previously, `High` priority announcements would interrupt each other, causing rapid damage events to overwrite. Now the screen reader's own queue handles sequencing for all non-Immediate announcements (via Prism; Tolk before v1.4.6).

*Event Structure:*
```
CombatFrame
├── OpponentDamageDealt (int) - Total unblocked damage to opponent (YOUR damage to them)
├── DamageType (enum) - Combat, Spell, etc.
├── _branches (List<DamageBranch>) - Individual damage events
│   └── DamageBranch
│       ├── _damageEvent (UXEventDamageDealt)
│       │   ├── Source (MtgEntity) - Creature dealing damage
│       │   ├── Target (MtgEntity) - Creature or Player
│       │   └── Amount (int) - Damage amount
│       ├── _nextBranch (DamageBranch or null) - Chained damage (e.g., blocker's return damage)
│       └── BranchDepth (int) - Number of damage events in chain
└── _runningBranches (List<DamageBranch>) - Always empty in testing
```

*Damage Chain (_nextBranch):*
When creatures trade damage in combat, the structure can be:
- `_damageEvent`: Attacker's damage to blocker
- `_nextBranch._damageEvent`: Blocker's damage back to attacker

The code follows `_nextBranch` chain to extract all damage and groups them together for announcement:
- Single damage: "Cat deals 3 to opponent"
- Trade damage: "Cat deals 3 to Bear, Bear deals 2 to Cat"

**KNOWN LIMITATION:** Blocker's return damage is NOT reliably included in `_nextBranch`.
The game client inconsistently populates this field. Sometimes `_nextBranch=null` even when
the blocker dealt damage. This appears to be a game client behavior we cannot control.

*Potential Future Solutions:*
1. Track damage via `UpdateCardModelUXEvent` when creatures get damage markers
2. Infer blocker damage from combat state (attacker P/T vs blocker P/T)
3. Accept limitation - attacker damage is always announced, blocker damage sometimes missing

*Key Fields in UXEventDamageDealt:*
- `Source`: MtgEntity with `InstanceId` and `GrpId` properties
- `Target`: Either `"Player: 1 (LocalPlayer)"`, `"Player: 2 (Opponent)"`, or MtgEntity with GrpId
- `Amount`: Integer damage amount

*Target Detection Logic:*
```csharp
var targetStr = target.ToString();
if (targetStr.Contains("LocalPlayer"))
    targetName = "you";
else if (targetStr.Contains("Opponent"))
    targetName = "opponent";
else
    targetName = CardModelProvider.GetNameFromGrpId(target.GrpId); // Still in CardModelProvider
```

*Announcement Examples:*
- Creature to player: "Shrine Keeper deals 2 to you"
- Creature to opponent: "Shrine Keeper deals 4 to opponent"
- Creature to creature: "Shrine Keeper deals 3 to Nimble Pilferer"
- Combat trade (when _nextBranch exists): "Shrine Keeper deals 3 to Pilferer, Pilferer deals 2 to Shrine Keeper"

*OpponentDamageDealt Field:*
This tracks YOUR total unblocked damage to the opponent. It is NOT damage dealt BY the opponent.
When opponent attacks you, `OpponentDamageDealt=0`. Damage to you must be extracted from branches.

*InvolvedIds Pattern:*
The `InvolvedIds` list in DamageBranch contains: `[SourceInstanceId, TargetId]`
- Player IDs: 1 = LocalPlayer, 2 = Opponent
- Card IDs: InstanceId of the card

**Life Change Events (LifeTotalUpdateUXEvent):**

*Status:* Working (January 2026) - needs broader testing with various life gain/loss sources.

*Correct Field Names:*
- `AffectedId` (uint) - NOT "PlayerId"
- `Change` (property, int) - Life change amount (positive=gain, negative=loss)
- `_avatar` - Avatar object, can check `.ToString()` for "Player #1" to determine local player

*Example Announcements:*
- "You lost 3 life"
- "Opponent gained 4 life"

*Note:* There is no `NewLifeTotal` field.

**Privacy Protection:**
- NEVER reveals opponent's hidden info (hand contents, library)
- Only announces publicly visible information
- Opponent draws: "Opponent drew a card" (not card name)

**Integration:**
```csharp
// Created by DuelNavigator
_duelAnnouncer = new DuelAnnouncer(announcer);

// Activated when duel starts
_duelAnnouncer.Activate(localPlayerId);

// Receives events via Harmony patch automatically
// UXEventQueuePatch.EnqueuePendingPostfix() calls:
DuelAnnouncer.Instance?.OnGameEvent(uxEvent);
```

### HotHighlightNavigator (Unified - January 2026)

**REPLACED:** Separate `TargetNavigator` + `HighlightNavigator` unified into single `HotHighlightNavigator`.
Old files moved to `src/Core/Services/old/` for reference/revert.

**Key Discovery - Game Manages Highlights Correctly:**
Through diagnostic logging, we verified the game's HotHighlight system correctly updates:
- When targeting: Only valid targets have HotHighlight (hand cards LOSE highlight)
- When not targeting: Only playable cards have HotHighlight (battlefield cards LOSE highlight)
- No overlap - the game switches highlights when game state changes

This means we can trust the game and scan ALL zones, letting the zone determine behavior.

**User Flow (Unified):**
1. Press Tab at any time
2. Navigator discovers ALL items with HotHighlight across all zones
3. Announcement based on zone:
   - Hand: "Shock, in hand, 1 of 2"
   - Battlefield: "Goblin, 2/2, opponent's Creature, 1 of 3"
   - Stack: "Lightning Bolt, on stack, 1 of 2"
   - Player: "Opponent, player, 3 of 3"
4. Tab/Shift+Tab cycles through all highlighted items
5. Enter activates (based on zone):
   - Hand cards: Double-click to play
   - Everything else: Single-click to select
6. Backspace cancels (if targets highlighted)
7. When no highlights: Announces primary button text ("Pass", "Resolve", "Next")

**Key Discovery - HotHighlight Detection:**
The game uses `HotHighlight` child objects to visually indicate valid targets/playable cards:
- `HotHighlightBattlefield(Clone)` - Targeting mode targets
- `HotHighlightDefault(Clone)` - Playable cards in hand
- The highlight TYPE tells us the context

**No Mode Tracking Needed:**
```csharp
// Old approach: Separate mode tracking
if (_targetNavigator.IsTargeting) { ... }
else if (_highlightNavigator.IsActive) { ... }

// New approach: Zone determines behavior
if (item.Zone == "Hand")
    UIActivator.PlayCard(...);            // Double-click to play
else
    UIActivator.SimulatePointerClick(...); // Single-click to select
```

**Input Priority (in DuelNavigator):**
```
HotHighlightNavigator → Tab/Enter/Backspace for highlights
BattlefieldNavigator  → A/R/B shortcuts, row navigation
ZoneNavigator         → C/G/X/S shortcuts, Left/Right in zones
```

**Battlefield Row Navigation:**
Still works during targeting - battlefield navigation is independent of highlight navigation.

**Known Bug - Activatable Creatures Priority:**
The game sometimes highlights only activatable creatures (like mana creatures) even when playable
lands are in hand. This appears to be game behavior - it wants you to tap mana first. After
activating the creature's ability, hand cards become highlighted.

**Old Navigators (Deprecated - in `src/Core/Services/old/`):**
- `TargetNavigator.cs` - Had separate _isTargeting mode, auto-enter/exit logic
- `HighlightNavigator.cs` - Had separate playable card cycling, rescan delay logic

### Mode Interactions (January 2026 - Updated)

The duel scene has multiple "modes" that affect input handling. With unified HotHighlightNavigator,
mode tracking is simpler - we trust the game's highlight system.

**Modes (Simplified):**
1. **Highlight/Selection Mode** (HotHighlightNavigator) - Tab cycles whatever game highlights (targets, playable cards, or selection mode for discard/exile choices)
2. **Combat Phase** (CombatNavigator) - Space during declare attackers/blockers
3. **Normal Mode** - Zone navigation

**Input Priority in DuelNavigator.HandleCustomInput():**
```
1. ManaColorPickerNavigator → Mana color selection popup
2. BrowserNavigator         → Scry/Surveil/Mulligan/AssignDamage/MultiZone browsers
3. CombatNavigator          → Space during declare attackers/blockers
4. HotHighlightNavigator    → Tab/Enter/Backspace for highlights + selection mode (UNIFIED)
5. PlayerPortraitNavigator  → V key player info zone
6. BattlefieldNavigator     → A/R/B shortcuts, row navigation
7. ZoneNavigator            → C/G/X/S/W shortcuts, Left/Right in zones
8. Enter guard              → Consumes unhandled Enter to prevent base class activation
```

**Enter Guard (CRITICAL):**
After all sub-navigators, DuelNavigator consumes any unhandled Enter/KeypadEnter before
it can fall through to `BaseNavigator.HandleNavigation()`. Without this, the base class
activates whatever Selectable is at `_currentIndex` (e.g. the settings button). All
legitimate Enter actions in duels are handled by sub-navigators above.

**Key Simplification:**
Old approach required complex auto-detect/auto-exit logic to track targeting mode.
New approach trusts game highlights - whatever is highlighted is what Tab cycles through.

**HotHighlight - Shared Visual Indicator:**
The game uses `HotHighlight` child objects for MULTIPLE purposes:
- Valid spell targets (targeting mode)
- Playable cards (highlight mode)

**Key Discovery (January 2026):** Through diagnostic logging we verified the game CORRECTLY
manages highlights - when targeting mode starts, hand cards LOSE their highlight. When targeting
ends, battlefield cards LOSE their highlight. There is NO overlap.

**What about attackers/blockers?** Testing showed attackers/blockers do NOT use HotHighlight.
They use different indicators (`CombatIcon_AttackerFrame`, `SelectedHighlightBattlefield`, etc.).

**No Auto-Detection Needed (Unified Navigator):**
With HotHighlightNavigator, we removed all auto-detect/auto-exit logic:
```csharp
// OLD (removed):
if (!_targetNavigator.IsTargeting && HasValidTargetsOnBattlefield())
    _targetNavigator.EnterTargetMode();

// NEW:
// Just scan for highlights - game manages what's highlighted
DiscoverAllHighlights(); // Finds whatever game highlights
```

**Selection Mode Detection (in HotHighlightNavigator):**
```csharp
public bool IsSelectionModeActive()
{
    // Checks for Submit button with count AND no valid targets on battlefield
}
```
- Detects discard, exile, and other card selection prompts
- Language-agnostic: matches any number in button text ("Submit 2", "2 abwerfen", "0 bestätigen")
- Hand cards use single-click to toggle instead of the double-click that plays them
- Announces "X cards selected" and "CardName, 1 of 2 selected" after toggle

**Combat Phase Detection:**
```csharp
// In DuelAnnouncer
public bool IsInDeclareAttackersPhase { get; private set; }
public bool IsInDeclareBlockersPhase { get; private set; }
```
- Set via `ToggleCombatUXEvent` and phase tracking
- Used by CombatNavigator for Space shortcut

**Phase Announcement Debounce (100ms):**
Phase announcements are debounced to prevent spam during auto-skip. When phases change rapidly
(~30-60ms apart), only the final phase in the sequence is announced. During real gameplay where
the game stops and gives priority, phases arrive seconds apart so the debounce has no effect.

Announced phases: Upkeep, Draw, First main phase, Second main phase, Combat phase,
Declare attackers, Declare blockers, Combat damage, End of combat, End step.

Phase/Step event values used in `BuildPhaseChangeAnnouncement()`:
- `Main1/None` → First main phase, `Main2/None` → Second main phase
- `Beginning/Upkeep` → Upkeep, `Beginning/Draw` → Draw
- `Combat/None` → Combat, `Combat/DeclareAttack` → Declare attackers
- `Combat/DeclareBlock` → Declare blockers, `Combat/CombatDamage` → Combat damage
- `Combat/EndCombat` → End of combat
- `Ending/None` → End step (note: NOT `Ending/End` or `Ending/EndStep`)

Attacker summary announcements (leaving declare attackers) bypass debounce entirely since they
only occur during real combat stops.

**Combat Button Handling (Language-Agnostic):**
CombatNavigator uses the Primary/Secondary Button Pattern (see above):
- **Space** → Clicks `PromptButton_Primary` (confirm attackers/blockers)
- **Backspace** → Clicks `PromptButton_Secondary` (no attacks/cancel blocks)

The button text changes dynamically based on game state, but the function stays the same:
- Attackers: Primary cycles "All Attack" → "X Attackers" as you select
- Blockers: Primary shows "No Blocks" → "X Blocker" → "Next" as you assign

**BattlefieldNavigator Zone Coordination:**
```csharp
// Only handle Left/Right if in battlefield zone
bool inBattlefield = _zoneNavigator.CurrentZone == ZoneType.Battlefield;
if (inBattlefield && KeyInput.GetKeyDown(KeyCode.LeftArrow)) { ... }
```
- Prevents stealing Left/Right from other zones (hand, graveyard)
- Zone state shared via `ZoneNavigator.SetCurrentZone()`

**Common Bug Patterns (Simplified):**

1. **Activatable creatures take priority (KNOWN BUG):**
   - Game highlights mana creatures before showing playable lands
   - This appears to be game behavior, not a mod bug
   - User must activate the creature, then hand cards become highlighted

2. **Can't play cards (stuck in mode):**
   - Check which navigator is consuming Enter key
   - Check discard mode flags
   - Look for leftover Submit/Cancel buttons

3. **Left/Right stolen by battlefield:**
   - Check `ZoneNavigator.CurrentZone`
   - Verify zone shortcuts update zone state

**Debug Logging:**
```csharp
// Use CardDetector.LogAllHotHighlights() to see all highlighted items
// Called automatically on Tab in diagnostic mode
MelonLogger.Msg($"[Mode] discard={_discardNavigator.IsDiscardModeActive()}, " +
    $"combat={inCombatPhase}, highlights={_hotHighlightNavigator.ItemCount}");
```

### PlayerPortraitNavigator
Handles V key player info zone navigation. Provides access to player life, timer, timeouts, and emote wheel.

**State Machine:**
- `Inactive` - Not in player info zone
- `PlayerNavigation` - Navigating between players and properties
- `EmoteNavigation` - Navigating emote wheel (your portrait only)

**User Flow:**
1. Press V to enter player info zone (starts on your info)
2. Up/Down cycles through properties (Life, Timer, Timeouts, Games Won)
3. Left/Right switches between you and opponent (preserves property index)
4. Enter opens emote wheel (your portrait only)
5. Escape or Tab exits zone

**Key Properties:**
- `IsInPlayerInfoZone` - True when in any non-Inactive state
- Used by DuelNavigator to give portrait navigator priority for Enter key

**Input Priority:**
PortraitNavigator runs BEFORE BattlefieldNavigator in the input chain. Arrow keys work correctly
when in player info zone. HotHighlightNavigator handles Tab/Enter separately.

**Current Workaround Attempts:**
1. `InputManager.GetEnterAndConsume()` marks Enter as consumed
2. `KeyboardManagerPatch` blocks consumed keys from game's KeyboardManager
3. Input chain ordering in DuelNavigator

**Integration:**
```csharp
// DuelNavigator creates PlayerPortraitNavigator
_portraitNavigator = new PlayerPortraitNavigator(_announcer, _targetNavigator);

// In HandleCustomInput, portrait navigator handles V and when active
if (_portraitNavigator.HandleInput())
    return true;
```

### ZoneNavigator
Handles zone navigation in DuelScene. Separate service following same pattern as CardInfoNavigator.

**Zone Shortcuts:** See "Safe Custom Shortcuts" in Input System section above.

**Card Navigation within Zones:**
- Left Arrow - Previous card in current zone
- Right Arrow - Next card in current zone
- Enter - Play/activate current card (uses PlayCard for hand cards)

**Usage (via DuelNavigator):**
```csharp
// DuelNavigator creates and owns ZoneNavigator
_zoneNavigator = new ZoneNavigator(announcer);

// In HandleCustomInput, delegate to ZoneNavigator
if (_zoneNavigator.HandleInput())
    return true;
```

**Key Methods:**
```csharp
zoneNavigator.Activate();           // Discover zones on duel start
zoneNavigator.NavigateToZone(zone); // Jump to zone with shortcut
zoneNavigator.NextCard();           // Navigate within zone
zoneNavigator.GetCurrentCard();     // Get current card for CardInfoNavigator
zoneNavigator.ActivateCurrentCard(); // Play card (hand) or activate (battlefield)
```

**EventSystem Conflict Resolution:**
Arrow keys also trigger Unity's EventSystem navigation, causing focus cycling between UI buttons.
ZoneNavigator clears EventSystem selection before handling arrow keys:
```csharp
private void ClearEventSystemSelection()
{
    var eventSystem = EventSystem.current;
    if (eventSystem != null && eventSystem.currentSelectedGameObject != null)
    {
        eventSystem.SetSelectedGameObject(null);
    }
}
```

## Navigator Patterns

### When to Create a Navigator
- EventSystem doesn't work on the screen
- Screen has special activation requirements (like NPE chest)
- Screen needs custom Tab order

### Creating a New Navigator (BaseNavigator Pattern)
New navigators should extend `BaseNavigator` for consistency and reduced duplication.

1. Create a class extending `BaseNavigator`:
```csharp
public class MyScreenNavigator : BaseNavigator
{
    public override string NavigatorId => "MyScreen";
    public override string ScreenName => "My Screen";
    public override int Priority => 50; // Higher = checked first

    public MyScreenNavigator(IAnnouncementService announcer) : base(announcer) { }

    protected override bool DetectScreen()
    {
        // Return true if this screen is currently displayed
        var panel = GameObject.Find("MyPanel(Clone)");
        return panel != null && panel.activeInHierarchy;
    }

    protected override void DiscoverElements()
    {
        // Use helper methods to populate _elements list
        AddButton(FindChildByName(panel, "Button1"), "Button 1");
        AddToggle(toggle, "Checkbox label");
        AddInputField(inputField, "Email");
    }
}
```

2. Register in `AccessibleArenaMod.InitializeServices()`:
```csharp
_navigatorManager.RegisterAll(
    new MyScreenNavigator(_announcer),
    // ... other navigators
);
```

### BaseNavigator Data Structure
Elements are stored in a single list using the `NavigableElement` struct:
```csharp
protected struct NavigableElement
{
    public GameObject GameObject;       // The UI element
    public string Label;                // Announcement text
    public CarouselInfo Carousel;       // Arrow key navigation info (optional)
    public GameObject AlternateActionObject; // Secondary action (e.g., edit button for decks)
    public ElementRole Role;            // Element role enum (Button, Checkbox, Slider, Stepper, Carousel, etc.)
}
```
Access via `_elements[index].GameObject`, `_elements[index].Label`, etc.

**Index Validation:**
Use the `IsValidIndex` property instead of manual bounds checking:
```csharp
// Use this:
if (!IsValidIndex) return;

// Instead of:
if (_currentIndex < 0 || _currentIndex >= _elements.Count) return;
```

**Alternate Actions (Shift+Enter):**
Some elements have a secondary action accessible via Shift+Enter. For example:
- Deck entries: Enter selects deck, Shift+Enter edits deck name
- The alternate action object is stored in `AlternateActionObject` field
- `ActivateAlternateAction()` is called when Shift+Enter is pressed

### BaseNavigator Features
- **Common input handling**: Tab/Shift+Tab/Enter/Space built-in
- **Card navigation integration**: Automatic PrepareForCard() calls
- **Helper methods**: AddButton(), AddToggle(), AddInputField(), FindChildByName(), GetButtonText()
- **Override points**:
  - `HandleCustomInput()` - Add custom keys (return true if handled)
  - `OnElementActivated()` - Special activation logic (return true if handled)
  - `OnActivated()` / `OnDeactivating()` - Lifecycle hooks
  - `GetActivationAnnouncement()` - Custom screen announcement
  - `ValidateElements()` - Custom element validity check
  - `AcceptSpaceKey` - Whether Space triggers activation (default: true)
  - `SupportsCardNavigation` - Whether to integrate with CardInfoNavigator

### Utility Classes for Navigators (February 2026)

When creating new navigators, **always use existing utility classes** instead of reimplementing functionality:

**UIActivator** - Element activation:
```csharp
// ALWAYS use UIActivator for clicking/activating UI elements
UIActivator.Activate(buttonObject);  // Proper game event triggering

// DON'T directly manipulate toggle state - game events won't fire
toggle.isOn = !toggle.isOn;  // BAD - filter logic won't trigger
```

**DropdownStateManager** - Dropdown mode tracking:
```csharp
// Call each frame to update dropdown state
bool justExited = DropdownStateManager.UpdateAndCheckExitTransition();

// Check if dropdown is open (blocks navigation)
if (DropdownStateManager.IsInDropdownMode)
{
    // Enter: select item silently (dropdown stays open)
    // Escape/Backspace: close dropdown
    HandleDropdownNavigation();
    return; // Block all other navigation
}

if (justExited)
{
    SyncIndexToFocusedElement(); // Re-sync after dropdown closes
}

// Notify when opening a dropdown
UIActivator.Activate(dropdownObject);
DropdownStateManager.OnDropdownOpened(dropdownObject);
```

**InputManager** - Key consumption:
```csharp
// Consume keys to prevent other navigators/game from processing them
InputManager.ConsumeKey(KeyCode.Backspace);
InputManager.ConsumeKey(KeyCode.Return);

// Check if key was consumed by another navigator
if (InputManager.IsKeyConsumed(KeyCode.Backspace))
{
    return true; // Already handled
}
```

**UITextExtractor** - Text extraction:
```csharp
string text = UITextExtractor.GetText(element);
string buttonText = UITextExtractor.GetButtonText(button, null);
```

**CardDetector + CardModelProvider/CardStateProvider/DeckCardProvider** - Card detection and data extraction:
```csharp
// When you have a card GameObject (duel, deck builder, collection)
if (CardDetector.IsCard(element))
{
    var cardInfo = CardDetector.ExtractCardInfo(element);
    var blocks = CardDetector.GetInfoBlocks(element);
}

// When you have a raw data object without a GameObject (store items, external data)
CardInfo info = CardModelProvider.ExtractCardInfoFromObject(cardDataObject);
if (info.IsValid)
{
    var blocks = CardDetector.BuildInfoBlocks(info);
    // Navigate blocks with Up/Down arrows
}
```

**Example: AdvancedFiltersNavigator pattern**
```csharp
protected override void HandleInput()
{
    // 1. Update dropdown state each frame
    bool justExitedDropdown = DropdownStateManager.UpdateAndCheckExitTransition();

    // 2. Block navigation while dropdown is open
    //    Enter selects silently, Escape/Backspace closes (handled by HandleDropdownNavigation)
    if (DropdownStateManager.IsInDropdownMode)
    {
        HandleDropdownNavigation();
        return;
    }

    // 3. Consume keys when activating items that close the navigator
    if (KeyInput.GetKeyDown(KeyCode.Return))
    {
        InputManager.ConsumeKey(KeyCode.Return);
        ActivateCurrentItem();
        return;
    }

    // 4. Use UIActivator for all activations
    UIActivator.Activate(item.GameObject);
}
```

### Overlay Navigator Pattern (January 2026)

Overlay navigators handle UI that can appear on top of ANY scene (e.g., Settings menu during duels).
They require special integration with lower-priority navigators to ensure proper handoff.

**Key Concept:** Higher-priority navigators take control when overlays appear. Lower-priority navigators
must explicitly yield by checking overlay state in both `DetectScreen()` and `ValidateElements()`.

**Implementation Pattern:**

1. **Create the overlay navigator** with high priority:
```csharp
public class SettingsMenuNavigator : BaseNavigator
{
    public override int Priority => 90;  // Higher than DuelNavigator (70), GeneralMenuNavigator (15)

    protected override bool DetectScreen()
    {
        // Use Harmony-tracked state from PanelStateManager for precise timing
        if (PanelStateManager.Instance?.IsSettingsMenuOpen != true)
            return false;
        // ... find content panel for element discovery
        return true;
    }
}
```

2. **Update lower-priority navigators** to yield when overlay is open:
```csharp
// In GeneralMenuNavigator and DuelNavigator:
protected override bool DetectScreen()
{
    // Don't activate when overlay is open
    if (PanelStateManager.Instance?.IsSettingsMenuOpen == true)
        return false;
    // ... normal detection logic
}

protected override bool ValidateElements()
{
    // Deactivate if overlay opens while we're active
    if (PanelStateManager.Instance?.IsSettingsMenuOpen == true)
    {
        LogDebug($"[{NavigatorId}] Settings menu detected - deactivating");
        return false;
    }
    return base.ValidateElements();
}
```

3. **Handle 0-element activation** - Overlays may need to activate before elements are discovered:
```csharp
public override void Update()
{
    if (!_isActive)
    {
        if (DetectScreen())
        {
            _elements.Clear();
            _currentIndex = -1;
            DiscoverElements();
            _isActive = true;  // Allow activation with 0 elements
            _currentIndex = _elements.Count > 0 ? 0 : -1;
            if (_elements.Count == 0)
                TriggerRescan();  // Schedule rescan to find elements
        }
        return;
    }
    base.Update();
}
```

**Why Both DetectScreen() AND ValidateElements():**
- `DetectScreen()` prevents activation when overlay is open
- `ValidateElements()` causes deactivation if overlay opens while navigator is active
- Without both, flip-flopping between navigators can occur during frame timing edge cases

**Using PanelStateManager for Detection:**
Always prefer `PanelStateManager.IsSettingsMenuOpen` over polling `GameObject.Find()`:
- PanelStateManager uses Harmony patches for precise event-driven detection
- No timing issues from polling during animations
- Single source of truth for panel state

**Files to modify when adding a new overlay navigator:**
1. Create `NewOverlayNavigator.cs` extending BaseNavigator
2. Add property to PanelStateManager (e.g., `IsNewOverlayOpen`)
3. Update lower-priority navigators to check the new property in both methods
4. Register navigator in AccessibleArenaMod.cs with appropriate priority

### Extracting Navigators from Existing Code (February 2026)

When extracting functionality from an existing navigator into a new dedicated navigator
(e.g., extracting rewards popup handling from GeneralMenuNavigator into RewardPopupNavigator),
follow these guidelines to avoid common pitfalls:

**Key Lessons Learned:**

1. **Copy code exactly first, then modify**
   - Copy working methods verbatim from the source navigator
   - Only after confirming the copied code works, make incremental changes
   - Resist the urge to "improve" or "simplify" the detection/discovery logic

2. **Timing issues with popup content**
   - Popup UI containers may exist before their content is populated
   - Detection may succeed but discovery finds 0 elements
   - Solution: Add automatic rescan mechanism with frame delay:
   ```csharp
   // Rescan mechanism for timing issues
   private int _rescanFrameCounter;
   private const int RescanDelayFrames = 30; // ~0.5 seconds at 60fps
   private const int MaxRescanAttempts = 10;
   private int _rescanAttempts;

   public override void Update()
   {
       // Check if we need to rescan (found 0 elements but popup still active)
       if (_isActive && _elementCount == 0 && _rescanAttempts < MaxRescanAttempts)
       {
           _rescanFrameCounter++;
           if (_rescanFrameCounter >= RescanDelayFrames)
           {
               _rescanFrameCounter = 0;
               _rescanAttempts++;
               ForceRescan();
           }
       }
       base.Update();
   }
   ```

3. **Navigator preemption**
   - New navigator needs higher priority to take over from existing one
   - NavigatorManager must support preemption (check higher-priority navigators even when one is active)
   - Example: RewardPopupNavigator (86) preempts GeneralMenuNavigator (15)
   ```csharp
   // In NavigatorManager.Update():
   if (_activeNavigator != null)
   {
       // Check if higher-priority navigator should take over
       foreach (var navigator in _navigators)
       {
           if (navigator.Priority <= _activeNavigator.Priority)
               break; // Sorted by priority, can stop early
           navigator.Update();
           if (navigator.IsActive)
           {
               _activeNavigator.Deactivate();
               _activeNavigator = navigator;
               return;
           }
       }
       // Continue with active navigator...
   }
   ```

4. **Search scope matters**
   - Original code may rely on being called in a specific context
   - When moving to standalone navigator, search scope may need adjustment
   - Example: Search entire popup instead of just RewardsCONTAINER

5. **Clean up the source**
   - After new navigator is working, remove duplicate code from source
   - Update overlay detection to note that navigation is handled elsewhere
   - Keep detection for overlay filtering (IsInsideActiveOverlay)

**Common Mistakes to Avoid:**
- Inventing new detection logic instead of copying working code
- Removing "unnecessary" fallbacks that handle edge cases
- Not handling the timing gap between popup appearance and content loading
- Forgetting to add preemption support in NavigatorManager

**Files typically modified:**
1. New `*Navigator.cs` file with copied methods
2. `NavigatorManager.cs` for preemption support
3. `AccessibleArenaMod.cs` to register new navigator
4. Source navigator to remove duplicate code
5. `OverlayDetector.cs` to update comments (detection kept for filtering)

### Popup Handling Pattern (March 2026 - Unified in BaseNavigator)

Popup handling is built into `BaseNavigator`. Any navigator that extends BaseNavigator automatically gets popup support via `PanelStateManager.OnPanelChanged` detection. Navigators just need to call `EnablePopupDetection()` in `OnActivated()` and optionally override hooks.

**Key Concepts:**
- Popup handling is integrated into `BaseNavigator` — no separate class needed
- Popups are detected via `PanelStateManager.OnPanelChanged` events
- When a popup is active, BaseNavigator saves current elements, discovers popup elements, and routes all input through popup navigation
- Navigation model: Up/Down through a flat list of text blocks (first) + buttons (after), no wraparound
- Backspace dismisses the popup via a 4-level fallback chain
- On popup close, saved elements and index are restored, labels refreshed

**BaseNavigator Popup API:**
```csharp
// Enable/disable detection (call in OnActivated/OnDeactivating)
EnablePopupDetection()                     // Subscribes to PanelStateManager.OnPanelChanged
DisablePopupDetection()                    // Unsubscribes (called automatically in OnDeactivating)

// Properties
IsInPopupMode                              // Whether popup mode is active
PopupGameObject                            // The popup GameObject (null if none)

// Static detection
BaseNavigator.IsPopupPanel(PanelInfo)      // PanelType.Popup OR name contains "SystemMessage"/"Popup"/"Dialog"/"Modal"

// Manual popup mode control (for screen-specific modals)
EnterPopupMode(GameObject popup)           // Save elements, discover popup items, announce
ExitPopupMode()                            // Restore saved elements and index
DismissPopup()                             // 4-level dismissal chain

// Overridable hooks
OnPopupDetected(PanelInfo panel)           // Default: calls EnterPopupMode(panel.GameObject)
OnPopupClosed()                            // Default: empty. Override for custom cleanup
IsPopupExcluded(PanelInfo panel)           // Default: false. Override to filter benign overlays
```

**Setup - Enable popup detection:**
```csharp
protected override void OnActivated()
{
    base.OnActivated();
    EnablePopupDetection();
}

// DisablePopupDetection() is called automatically in OnDeactivating
```

**Screen-specific exclusions (override IsPopupExcluded):**
```csharp
protected override bool IsPopupExcluded(PanelInfo panel)
{
    var name = panel.Name ?? "";
    return name.Contains("ObjectivePopup") ||
           name.Contains("RewardPopup3DIcon");
}
```

**Polling for screen-specific modals (manual popup mode):**
```csharp
// In HandleCustomInput() or Update(), track modal state transitions
bool modalOpen = IsMyModalOpen();
if (modalOpen && !_wasModalOpen)
{
    _wasModalOpen = true;
    EnterPopupMode(modalGameObject);
}
else if (!modalOpen && _wasModalOpen)
{
    _wasModalOpen = false;
    ExitPopupMode();
    OnPopupClosed();
}
```

**Input Routing (automatic):**

BaseNavigator's `HandleInput()` automatically routes input to popup navigation when in popup mode. The popup input handler runs before any BaseNavigator logic, so popups with input fields or dropdowns work correctly. No `HandleEarlyInput()` override needed.

**Popup Validation:** BaseNavigator automatically validates the popup GameObject each frame. When the game destroys a popup externally (e.g., after clicking a button that triggers a server action), popup mode exits cleanly and `OnPopupClosed()` fires.

**Popup Dismissal (4-level fallback chain):**
1. Find and click a cancel/close button by word-boundary pattern matching ("cancel", "close", "no", "back", "abbrechen", "nein", "zuruck") — uses `ContainsWord()` to avoid false positives (e.g., "no" inside "butto-no-utline")
2. Click a dismiss overlay button (e.g., `Blade_DismissButton`, `BackgroundImage`) — these are the game's click-outside-to-close areas. Prefers buttons with "dismiss" in the name. Uses the game's own close mechanism so detectors pick up the close naturally.
3. Invoke `SystemMessageView.OnBack(null)` via reflection
4. `SetActive(false)` as last resort

**Element Discovery (handled internally by BaseNavigator):**
- Title: Extracted from title/header containers, announced in "Popup: {title}" header
- Text blocks: All active `TMP_Text` not inside buttons, input fields, title containers, or widget content transforms; cleaned, split on newlines, deduplicated, then deduplicated against button labels
- Input fields: Active, interactable `TMP_InputField` components, labeled via `UITextExtractor.GetInputFieldLabel()`
- Dropdowns: TMP_Dropdown, Dropdown, and cTMP_Dropdown components, labeled via `GetDropdownDisplayValue()`
- Buttons: 3-pass search (SystemMessageButtonView → CustomButton/CustomButtonWithTooltip → Unity Button), position-sorted
- Flat list order: text blocks → input fields → dropdowns → buttons

**Widget Content Filtering (DeckDetailsPopup and similar):**
When a popup contains game widgets that render their own text (DeckTypesDetails, DeckColorsDetails, CosmeticSelectorController), their raw text is filtered out via `CollectWidgetContentTransforms()`. This collects the content Transform of each widget, and `IsChildOfAny()` skips any TMP_Text that is a descendant. This is necessary because some widgets (e.g., DeckTypesDetails) instantiate items under a separate `ItemParent` Transform that is NOT a descendant of the widget's own GameObject — walk-up ancestry checks fail, so `Transform.IsChildOf()` is used instead.

Additionally, `DeduplicateTextBlocksAgainstButtons()` removes text blocks whose content matches a button label (e.g., "Avatare" appearing as both text and button).

**Button Filtering:**
- Buttons inside input fields are skipped (internal submit/clear buttons)
- Buttons inside other buttons are skipped (nested structural wrappers)
- Dismiss overlays are skipped: GameObjects with "background", "overlay", "backdrop", or "dismiss" in name (click-outside-to-close areas, redundant with Backspace)
- Duplicate labels are deduplicated (keep first by position, skip subsequent)

**Input Field Edit Mode (via InputFieldEditHelper):**

Input field editing is handled by the shared `InputFieldEditHelper` class (`src/Core/Services/InputFieldEditHelper.cs`), used by `BaseNavigator` for both menu input fields and popup input fields. This eliminates code duplication and ensures consistent behavior:

- Enter on an input field activates edit mode (typing passes through to field)
- Escape exits edit mode, Tab exits and navigates to next/prev item
- Up/Down reads field content, Left/Right reads character at cursor
- Backspace announces deleted character (passes through for deletion)
- Supports both `TMP_InputField` and legacy Unity `InputField`
- Edit state cleaned up on popup close

BaseNavigator creates separate InputFieldEditHelper and DropdownEditHelper instances for popup mode, independent of the main menu helpers. These are created on popup entry and cleared on popup exit.

**Rescan Suppression:**
Navigators must skip their own element rescan while popup mode is active. Otherwise the delayed rescan (e.g., GeneralMenuNavigator's 0.5s `PerformRescan()`) overwrites popup items with the navigator's full element list. Add a guard at the top of the rescan method:
```csharp
if (IsInPopupMode) return;
```

**Rescan Position Restore & Silent Rescans:**
When `GroupedNavigator.OrganizeIntoGroups()` runs during a rescan, it attempts to restore the user's previous position (same group + element index). If restoration succeeds, `PositionWasRestored` is set to `true`. Navigators can check this flag to skip the full screen announcement in `PerformRescan()`, since the user's position didn't meaningfully change:
```csharp
if (_groupedNavigationEnabled && _groupedNavigator.PositionWasRestored)
    return; // Skip announcement - position preserved
```
This is important for context-triggered rescans (e.g., challenge screen button swap after toggling ready state) where re-announcing the entire screen is disruptive. The flag is reset to `false` at the start of each `OrganizeIntoGroups()` call.

**Label Refresh on Popup Close:**
When exiting popup mode, BaseNavigator refreshes labels of restored elements via `RefreshElementLabels()`. This picks up changes made while the popup was open (e.g., deck name edited in DeckDetailsPopup).

**Special cases:**
- StoreNavigator keeps separate confirmation modal handling (card-containing modals with their own Close() method) alongside BaseNavigator popup mode for generic popups
- GeneralMenuNavigator skips `PerformRescan()` while popup is active
- RewardPopupNavigator is a dedicated navigator (not generic popup handling)

**Current integrations:** All navigators that call `EnablePopupDetection()`: SettingsMenuNavigator, DraftNavigator, MasteryNavigator, StoreNavigator, GeneralMenuNavigator

### Adding Support for New Screens

MTGA has two main types of screens that need different implementation approaches:

#### 1. Content Screens (Full-Page Navigation)

Content screens are full-page views that replace the main content area (e.g., Home, Store, Decks, Rewards/Mastery, Profile).

**Characteristics:**
- Controlled by a `*ContentController` class (e.g., `HomePageContentController`, `ProgressionTracksContentController`)
- NavBar remains visible
- Backspace should return to Home
- Elements are filtered to only show content panel elements (not NavBar)

**Implementation Steps:**

1. **Add controller to ContentControllerTypes** in `MenuScreenDetector.cs`:
```csharp
private static readonly string[] ContentControllerTypes = new[]
{
    "HomePageContentController",
    // ... existing controllers ...
    "YourNewContentController"  // Add here
};
```

2. **Add display name mapping** in `MenuScreenDetector.GetContentControllerDisplayName()`:
```csharp
"YourNewContentController" => "Your Screen Name",
```

3. **Test backspace navigation** - should automatically work via `HandleContentPanelBack()` → `NavigateToHome()`

**Example:** Rewards/Mastery screen (ProgressionTracksContentController)
- Added to ContentControllerTypes array
- Added display name "Rewards"
- Backspace automatically closes screen via NavigateToHome()

#### 2. Overlay Panels (Slide-In/Popup Navigation)

Overlay panels appear on top of existing content without replacing it (e.g., Mailbox, Friends panel, Settings, PlayBlade).

**Characteristics:**
- Panel slides in from side or fades in as popup
- Background content remains visible but should be non-navigable
- Backspace should close the overlay (not navigate to Home)
- Elements should be filtered to only show overlay content

**Implementation Steps:**

1. **Add overlay detection** in `OverlayDetector.cs`:
```csharp
public bool IsInsideYourOverlay(GameObject element)
{
    return IsChildOf(element, "YourOverlay");
}
```

2. **Add to DetermineOverlayGroup** in `ElementGroupAssigner.cs`:
```csharp
if (_overlayDetector.IsInsideYourOverlay(element))
    return (ElementGroup.YourOverlay, true);
```

3. **Add ElementGroup enum** in `ElementGroup.cs`:
```csharp
YourOverlay,
```

4. **Add backspace handler** in `GeneralMenuNavigator.HandleBackNavigation()`:
```csharp
ElementGroup.YourOverlay => CloseYourOverlay(),
```

5. **Add close method** in `GeneralMenuNavigator`:
```csharp
private bool CloseYourOverlay()
{
    // Find and click close button, or invoke controller method
    return true;
}
```

6. **If button activation doesn't work**, add special handling in `UIActivator`:
```csharp
if (elementName == "Nav_YourButton")
{
    // Use reflection to invoke controller method directly
    var controller = FindController("YourController");
    controller.OpenMethod();
    return new ActivationResult(true, "YourButton", ActivationType.Button);
}
```

7. **Add Harmony patches** in `PanelStatePatch.cs` if needed for open/close detection

**Example:** Mailbox overlay
- Added `IsInsideMailbox()` in OverlayDetector
- Added `ElementGroup.Mailbox`
- Added `CloseMailbox()` handler for backspace
- Added special UIActivator handling for Nav_Mail (onClick had no listeners)
- Added Harmony patches for `NavBarController.MailboxButton_OnClick()` and `HideInboxIfActive()`

#### Decision Tree: Content Screen vs Overlay Panel vs Transitional Screen

```
Is the new screen...
├── Replacing the main content area entirely?
│   └── YES → Content Screen
│       - Add to ContentControllerTypes
│       - Add display name mapping
│       - Backspace → NavigateToHome()
│
├── Appearing on top of existing content?
│   └── YES → Overlay Panel
│       - Add overlay detection
│       - Add ElementGroup
│       - Add custom backspace handler
│       - May need UIActivator special handling
│       - May need Harmony patches
│
└── Short-lived scene between game states? (loading, matchmaking, results)
    └── YES → Transitional Screen (LoadingScreenNavigator)
        - Add new ScreenMode enum value
        - Add scene detection + element discovery methods
        - Wire into 5 switch statements
        - Add to GeneralMenuNavigator ExcludedScenes
        - See "Transitional/Loading Screens" section above
```

#### Common Pitfalls

1. **Button onClick has no listeners**: Some NavBar buttons (like Nav_Mail) have empty onClick events. The actual logic is in a separate controller method that must be invoked via reflection.

2. **Content controller not in list**: If backspace doesn't work on a content screen, check if the controller is in `ContentControllerTypes` array.

3. **Overlay elements appearing when closed**: Check overlay detection logic - the panel GameObject may exist but be inactive.

4. **Double announcements**: Ensure only ONE detection method (Harmony OR reflection OR alpha) is used per panel type.

#### 3. Transitional/Loading Screens (LoadingScreenNavigator)

Transitional screens are short-lived scenes that appear between major game states (e.g., match end, matchmaking queue, loading). They differ from content screens and overlays because they use additive scene loading and have late-loading UI.

**Characteristics:**
- Loaded as additive scenes (not replacing MainNavigation content)
- UI elements appear after the scene loads (animations, network responses)
- Short-lived (seconds to tens of seconds)
- Few interactive elements (1-3 buttons) plus info text
- No NavBar content panels - standalone scenes

**When to use LoadingScreenNavigator:**
Add a new `ScreenMode` to `LoadingScreenNavigator` instead of creating a separate navigator. This keeps all transitional screen logic in one place with shared polling infrastructure.

**Implementation Steps for a New Loading Screen Mode:**

1. **Identify the scene**: Check MelonLoader logs for scene names during the transition. Look for `Scene loaded: SceneName` entries.

2. **Add ScreenMode enum value** in LoadingScreenNavigator:
```csharp
private enum ScreenMode { None, MatchEnd, PreGame, Matchmaking, YourNewMode }
```

3. **Add detection method**:
```csharp
private bool DetectYourNewMode()
{
    // Iterate additive scenes to find yours
    for (int i = 0; i < SceneManager.sceneCount; i++)
    {
        if (SceneManager.GetSceneAt(i).name == "YourSceneName")
            return true;
    }
    return false;
}
```

4. **Add element discovery method** (scene-scoped search):
```csharp
private void DiscoverYourNewModeElements()
{
    var scene = SceneManager.GetSceneByName("YourSceneName");
    if (!scene.IsValid() || !scene.isLoaded) return;

    var rootObjects = scene.GetRootGameObjects();

    // Dump hierarchy on first poll for debugging
    if (!_dumpedHierarchy)
    {
        _dumpedHierarchy = true;
        foreach (var root in rootObjects)
            DumpHierarchy(root.transform, 0, 4);
    }

    // Search by specific element names (not generic TMP_Text sweep)
    foreach (var root in rootObjects)
    {
        foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            switch (text.gameObject.name)
            {
                case "your_text_element":
                    if (text.gameObject.activeInHierarchy)
                        AddElement(text.gameObject, text.text?.Trim());
                    break;
            }
        }
    }

    // Always add Nav_Settings if visible (global element in NavBar scene)
    var settings = GameObject.Find("Nav_Settings");
    if (settings != null && settings.activeInHierarchy)
        AddElement(settings, "Settings, button");
}
```

5. **Wire into existing switch statements** (5 places):
   - `DetectScreen()` - call your detection method, set `_currentMode`
   - `DiscoverElements()` - call your discovery method
   - `GetScreenName()` - return screen name string
   - `GetActivationAnnouncement()` - return activation message
   - `ValidateElements()` - call your detection method to verify still active

6. **Add to GeneralMenuNavigator ExcludedScenes**:
```csharp
private static readonly HashSet<string> ExcludedScenes = new HashSet<string>
{
    "Bootstrap", "AssetPrep", "DuelScene", ..., "YourSceneName"
};
```

7. **Add Backspace handler** if the mode has a primary action (cancel, continue):
```csharp
case ScreenMode.YourNewMode:
    if (_yourButton != null && _yourButton.activeInHierarchy)
    {
        UIActivator.SimulatePointerClick(_yourButton);
        return true;
    }
    break;
```

8. **Add OnElementActivated handler** if buttons need special activation:
```csharp
if (_currentMode == ScreenMode.YourNewMode)
{
    UIActivator.SimulatePointerClick(element);
    return true;
}
```

**Key Patterns for Loading Screens:**
- **Always use scene-scoped search**: `scene.GetRootGameObjects()` then `GetComponentsInChildren` within each root. Never use `FindObjectsOfType` which crosses scene boundaries.
- **Search by name, not generic sweep**: Target specific element names to avoid picking up decorative/internal text.
- **CanvasGroup filtering**: Check `alpha > 0 && interactable` to filter invisible elements from other scenes.
- **Preserve navigation index on poll**: Save and restore `_currentIndex` during element rebuild.
- **Combine related text**: Merge label + value elements (e.g. "Wait time:" + "0:05") into single navigable items.
- **Filter useless text**: Player names, placeholder text, duplicate elements.

**Debugging a New Loading Screen:**
1. Enable `DumpHierarchy` (set `_dumpedHierarchy = false` before activation)
2. Check MelonLoader log for the full hierarchy dump
3. Identify element names, which are INACTIVE, which have useful text
4. Note which elements appear late (INACTIVE on first dump, active on later polls)

### Special Activation Cases
Some elements (NPE chest/deck boxes) need controller reflection:
- Find controller via `GameObject.FindObjectOfType<NPEContentControllerRewards>()`
- Call methods like `Coroutine_UnlockAnimation()`, `OnClaimClicked_Unity()`
- See `GeneralMenuNavigator.FindNPERewardCards()` for NPE reward handling

## Card Handling in Navigators

### Automatic Card Navigation on Tab
BaseNavigator provides `UpdateCardNavigation()` which handles card navigation automatically:
```csharp
// Called internally by Move(), MoveFirst(), MoveLast(), and TryActivate()
// Checks SupportsCardNavigation internally - no need to wrap the call
private void UpdateCardNavigation()
{
    if (!SupportsCardNavigation) return;

    var cardNavigator = AccessibleArenaMod.Instance?.CardNavigator;
    if (cardNavigator == null) return;

    if (!IsValidIndex)
    {
        cardNavigator.Deactivate();
        return;
    }

    var element = _elements[_currentIndex].GameObject;
    if (element != null && CardDetector.IsCard(element))
    {
        cardNavigator.PrepareForCard(element);
    }
    else if (cardNavigator.IsActive)
    {
        cardNavigator.Deactivate();
    }
}
```

This is called automatically by BaseNavigator's navigation methods. Subclasses don't need to call it manually.

### Manual Card Activation on Enter (legacy)
When activating an element with Enter:
```csharp
private void ActivateElement(int index)
{
    var element = _elements[index].GameObject;

    // Check if card - delegate to central CardInfoNavigator
    if (CardDetector.IsCard(element))
    {
        if (AccessibleArenaMod.Instance.ActivateCardDetails(element))
            return;
    }

    // Not a card - normal activation
    UIActivator.Activate(element);
}
```

## Harmony Patches

### Panel State Detection (PanelStatePatch.cs)

We use Harmony patches to get event-driven notifications when panels open/close.
This provides reliable overlay detection for Settings, DeckSelect, and other menus.

**Successfully Patched Methods:**

NavContentController (base class for menu screens):
- `FinishOpen()` - Fires when panel finishes opening animation
- `FinishClose()` - Fires when panel finishes closing animation
- `BeginOpen()` / `BeginClose()` - Fires at start of open/close (logged only)
- `IsOpen` setter - Backup detection

SettingsMenu:
- `Open()` - Fires when settings opens (has 7 boolean parameters)
- `Close()` - Fires when settings closes
- `IsOpen` setter - Backup detection

DeckSelectBlade:
- `Show(EventContext, DeckFormat, Action)` - Fires when deck selection opens
- `Hide()` - Fires when deck selection closes
- `IsShowing` setter - Backup detection

PlayBladeController:
- `PlayBladeVisualState` setter - Fires when play blade state changes (Hidden/Events/DirectChallenge/FriendChallenge)
- `IsDeckSelected` setter - Fires when deck selection state changes

HomePageContentController:
- `IsEventBladeActive` setter - Fires when event blade opens/closes
- `IsDirectChallengeBladeActive` setter - Fires when direct challenge blade opens/closes

BladeContentView (base class):
- `Show()` - Fires when any blade view shows (EventBlade, FindMatchBlade, etc.)
- `Hide()` - Fires when any blade view hides

EventBladeContentView:
- `Show()` / `Hide()` - Specific patches for event blade

**Key Architecture - Harmony Flag Approach:**

The critical insight: Harmony events are 100% reliable (method was definitely called),
but our reflection-based panel detection during rescan was unreliable. Solution:

1. When Harmony fires (e.g., `SettingsMenu.Open()` postfix), PanelStateManager tracks the state.

2. During element discovery, `ShouldShowElement()` uses a unified foreground layer system:
   ```csharp
   private bool ShouldShowElement(GameObject obj)
   {
       var layer = GetCurrentForeground();  // Single source of truth
       return layer switch
       {
           ForegroundLayer.Settings => IsChildOfSettings(obj),
           ForegroundLayer.Popup => IsChildOfPopup(obj),
           ForegroundLayer.Social => IsChildOfSocialPanel(obj),
           ForegroundLayer.PlayBlade => IsInsideBlade(obj),
           ForegroundLayer.NPE => IsInsideNPEOverlay(obj),
           ForegroundLayer.ContentPanel => IsChildOfContentPanel(obj),
           _ => true  // Home, None - show all
       };
   }
   ```

3. Backspace navigation uses the same `GetCurrentForeground()` to determine what to close.

**Unified Foreground/Backspace System (January 2026):**

The `ForegroundLayer` enum defines all overlay states in priority order:
- Settings (highest) > Popup > Social > PlayBlade > NPE > ContentPanel > Home

Both element filtering AND backspace navigation derive from `GetCurrentForeground()`:
- Adding a new screen type: add to enum + GetCurrentForeground() + both switch statements
- Filtering and navigation can never get out of sync

**Discovered Controller Types (via DiscoverPanelTypes()):**
- `NavContentController` - Base class, lifecycle methods patched
- `HomePageContentController` - Inherits from NavContentController, blade state setters patched
- `SettingsMenu` - Open/Close methods + IsOpen setter patched
- `DeckSelectBlade` - Show/Hide methods + IsShowing setter patched
- `PlayBladeController` - PlayBladeVisualState + IsDeckSelected setters patched
- `BladeContentView` - Base class for blade views, Show/Hide patched
- `EventBladeContentView` - Show/Hide patched
- `ConstructedDeckSelectController` - IsOpen getter only (no setter to patch)
- `DeckManagerController` - IsOpen getter only

## Panel Detection Strategy (Updated February 2026)

MTGA's UI is inconsistent - different panels were built by different developers with different
patterns. There is no single detection method that works for everything. This section documents
the architecture and decision tree for choosing the right detection approach.

### Architecture Overview

**Central Coordinator: `PanelStateManager`** (`src/Core/Services/PanelDetection/PanelStateManager.cs`)

All panel detection flows through PanelStateManager, which:
- Owns and coordinates three specialized detectors
- Maintains a priority-sorted stack of active panels
- Fires events that navigators subscribe to (`OnPanelChanged`, `OnAnyPanelOpened`)
- Tracks PlayBlade state separately for blade-specific handling
- Provides `GetFilterPanel()` for element filtering

**Three Specialized Detectors:**

```
┌─────────────────────────────────────────────────────────────────────┐
│                        PanelStateManager                            │
│                     (Single Source of Truth)                        │
├─────────────────────────────────────────────────────────────────────┤
│  ┌─────────────────┐  ┌─────────────────┐  ┌─────────────────┐     │
│  │ HarmonyDetector │  │ReflectionDetect │  │  AlphaDetector  │     │
│  │  (Event-driven) │  │   (Polling)     │  │   (Polling)     │     │
│  └────────┬────────┘  └────────┬────────┘  └────────┬────────┘     │
│           │                    │                    │               │
│           └────────────────────┼────────────────────┘               │
│                                │                                    │
│                    ReportPanelOpened/Closed()                       │
└─────────────────────────────────────────────────────────────────────┘
```

### Available Detection Methods

**HarmonyPanelDetector** (`HarmonyPanelDetector.cs`)
- Trigger: Event-driven via Harmony patches on property setters
- Best for: Panels with patchable Show/Hide methods or property setters
- Handles: PlayBlade, Settings, Blades, SocialUI, NavContentController

**ReflectionPanelDetector** (`ReflectionPanelDetector.cs`)
- Trigger: Polling IsOpen properties every 10 frames
- Best for: Controller-based panels, Login scene panels
- Handles: PopupBase descendants, Login panels (Panel - WelcomeGate, etc.)

**AlphaPanelDetector** (`AlphaPanelDetector.cs`)
- Trigger: Polling CanvasGroup alpha every 10 frames
- Best for: Fade-in popups without IsOpen property
- Handles: SystemMessageView, Dialog, Modal, InviteFriend, Popup (not PopupBase)

### Panel Properties Reference

**Panel Type** | **Detection** | **Handled By**
--- | --- | ---
PlayBladeController | PlayBladeVisualState setter | HarmonyDetector
BladeContentView | Show/Hide methods | HarmonyDetector
EventBladeContentView | Show/Hide methods | HarmonyDetector
SocialUI/FriendsWidget | Various methods | HarmonyDetector
SettingsMenu | Harmony patches | HarmonyDetector
NavContentController | FinishOpen/FinishClose | HarmonyDetector
PopupBase | IsOpen polling | ReflectionDetector
Login panels | Name pattern + active | ReflectionDetector
SystemMessageView | Alpha polling | AlphaDetector
Dialog/Modal | Alpha polling | AlphaDetector
InviteFriend | Alpha polling | AlphaDetector

### Decision Tree for New Panels

When adding support for a new panel/screen, follow this decision tree:

```
1. Does it have Show/Hide methods or property setters we can patch?
   └── YES → Use HarmonyDetector
   │         - Add patch in src/Patches/PanelStatePatch.cs
   │         - Add pattern to HarmonyPatterns in HarmonyPanelDetector.cs
   └── NO → Continue to step 2

2. Does it have IsOpen property (or similar boolean state)?
   └── YES → Use ReflectionDetector
   │         - Add type to ControllerTypes in ReflectionPanelDetector.cs
   │         - Or add pattern to LoginPanelPatterns if login-related
   └── NO → Continue to step 3

3. Does it use alpha fade for visibility (CanvasGroup)?
   └── YES → Use AlphaDetector
   │         - Add pattern to AlphaPatterns in AlphaPanelDetector.cs
   └── NO → Continue to step 4

4. Create a custom navigator with Direct detection
   └── Use GameObject.Find() with specific name patterns
   └── Check for unique child elements to confirm state
```

### Detector Ownership (Panel → Detector Mapping)

**HarmonyDetector owns** (event-driven, patterns in `HarmonyPatterns`):
- `playblade` - PlayBladeController and PlayBlade variants
- `settings` - SettingsMenu, SettingsMenuHost
- `socialui` - Social panel
- `friendswidget` - Friends widget
- `eventblade` - Event blade content
- `findmatchblade` - Find match blade
- `deckselectblade` - Deck select blade
- `bladecontentview` - All blade content views

**ReflectionDetector owns** (polling, patterns in `ControllerTypes` + `LoginPanelPatterns`):
- `PopupBase` descendants - Popups with IsOpen property
- Login panels: `Panel - WelcomeGate`, `Panel - Log In`, `Panel - Register`,
  `Panel - ForgotCredentials`, `Panel - AgeGate`, `Panel - Language`,
  `Panel - Consent`, `Panel - EULA`, `Panel - Marketing`, `Panel - Terms`,
  `Panel - Privacy`, `Panel - UpdatePolicies`

**AlphaDetector owns** (polling, patterns in `AlphaPatterns`):
- `systemmessageview` - Confirmation dialogs
- `dialog` - Dialog popups
- `modal` - Modal popups
- `invitefriend` - Friend invite popup
- `popup` (but NOT `popupbase`) - Generic popup overlays

### Critical Rules

1. **ONE detector per panel** - Each `HandlesPanel()` method excludes panels owned by other detectors. Never detect the same panel with multiple methods (causes double announcements).

2. **Harmony for PlayBlade is mandatory** - PlayBlade uses slide animation (alpha stays 1.0), so alpha detection cannot work.

3. **Alpha thresholds at extremes** - AlphaDetector uses 0.99 for "visible" and 0.01 for "hidden" to detect only when animations are complete, not mid-animation.

4. **Detectors self-exclude** - ReflectionDetector's `HandlesPanel()` explicitly excludes Harmony patterns and Alpha patterns. AlphaDetector's `HandlesPanel()` explicitly includes only its patterns.

5. **Single announcement source** - Let the navigation system's `GetActivationAnnouncement()` be the single source of screen announcements. Don't announce from detection callbacks.

### Adding a New Panel

1. **Analyze the panel** - Check what properties it has:
   ```csharp
   // Use PanelAnimationDiagnostic (F11) or manual inspection
   var type = panel.GetType();
   bool hasIsOpen = type.GetProperty("IsOpen") != null;
   bool hasShowHide = type.GetMethod("Show") != null && type.GetMethod("Hide") != null;
   var canvasGroup = panel.GetComponent<CanvasGroup>();
   ```

2. **Choose detection method** using decision tree above

3. **Register with ONE detector only:**
   - Harmony: Add patch in `src/Patches/PanelStatePatch.cs`, add pattern to `HarmonyPatterns` in `HarmonyPanelDetector.cs`
   - Reflection: Add type to `ControllerTypes` in `ReflectionPanelDetector.cs`, or pattern to `LoginPanelPatterns`
   - Alpha: Add pattern to `AlphaPatterns` in `AlphaPanelDetector.cs`
   - Direct: Create custom navigator extending `BaseNavigator`

4. **Update exclusion lists** if needed - Ensure other detectors' `HandlesPanel()` methods exclude the new panel

5. **Document in Detector Ownership section** - Add entry above

6. **Test for double announcements** - Ensure only ONE detector reports the panel

### Legacy Files (Reference Only)

These older files are still present but less actively used:
- `MenuPanelTracker.cs` - Provides `IsChildOf()` utility method used by OverlayDetector
- `UnifiedPanelDetector.cs` - Older alpha-based detector (functionality now in AlphaPanelDetector)

## Debugging Tips

1. **Scan for panel by name:** `GameObject.Find("Panel - Name(Clone)")`
2. **Check EventSystem:** Log `currentSelectedGameObject` on Tab
3. **Identify element types:** Button vs CustomButton vs Image
4. **Test Toggle behavior:** Does selecting trigger state change?
5. **Find elements by path:** More reliable than name search
6. **Log all components:** On problematic elements to understand structure

### DebugConfig - Centralized Debug Logging

`DebugConfig` (`src/Core/Services/DebugConfig.cs`) provides centralized control over debug logging. All debug output should use this system instead of direct MelonLogger calls.

**Usage:**
```csharp
// Check if debug logging is enabled for a category
if (DebugConfig.LogFocusTracking)
    MelonLogger.Msg($"[Focus] {message}");

// Or use the helper method
DebugConfig.LogIf(DebugConfig.LogFocusTracking, "Focus", message);
```

**Available Flags:**
- `LogFocusTracking` - UIFocusTracker focus changes
- `LogPanelDetection` - Panel open/close events
- `LogElementDiscovery` - Element scanning and filtering
- `LogNavigation` - Navigation state changes
- `LogActivation` - UI element activation
- `LogCardDetection` - Card detection and info extraction
- `LogDropdownState` - Dropdown mode tracking

**Enable/Disable:**
Edit `DebugConfig.cs` to enable flags during development:
```csharp
public static bool LogFocusTracking = true; // Enable for focus debugging
```

**Benefits:**
- Single place to enable/disable categories
- Consistent log tag format (`[Category] message`)
- No scattered boolean flags across navigators
- Easy to disable all debug logging for release

### MenuDebugHelper - UI Investigation Utilities

`MenuDebugHelper` (`src/Core/Services/MenuDebugHelper.cs`) provides reusable methods for investigating unknown UI elements. Use these instead of writing ad-hoc debug logging.

**LogTooltipTriggerDetails(tag, tooltipTrigger)** - Tooltip content extraction
```csharp
// Log tooltip content from a TooltipTrigger component
var tooltip = element.GetComponent<MonoBehaviour>();
if (tooltip?.GetType().Name == "TooltipTrigger")
{
    MenuDebugHelper.LogTooltipTriggerDetails("MyTag", tooltip);
}
```

**DumpFocusedCard(tag, card)** - Card-specific debugging (F11 key)
- Triggered by F11 during gameplay
- Logs card name, CDC component, Model properties
- Useful for debugging cards that fail text extraction

**GetFullPath(transform)** - Get full hierarchy path
```csharp
string path = MenuDebugHelper.GetFullPath(element.transform);
// Returns: "Home/SafeArea/ObjectivesLayout/Objective_Base(Clone)/ObjectiveGraphics"
```

## UI Element Filtering (UIElementClassifier)

The `UIElementClassifier` filters out non-navigable elements to keep the navigation clean.

### Filtering Methods

**1. Game Properties (`IsHiddenByGameProperties`)**
- CustomButton.Interactable = false
- CustomButton.IsHidden() = true
- CanvasGroup.alpha < 0.1
- CanvasGroup.interactable = false
- Decorative graphical elements (see below)

**CanvasGroup Visibility - Structural Container Exception (January 2026):**
Parent CanvasGroups named "CanvasGroup..." (e.g., "CanvasGroup - Overlay") are skipped during
visibility checks. MTGA uses these as structural containers with alpha=0, but their children
are still visible. Without this exception, buttons like "Return to Arena" would be incorrectly
filtered.
- NOTE: This is a broad exception - may show elements that shouldn't be visible. May need
  tightening if unwanted elements appear.

**FriendsWidget Exception (January 2026):**
Elements inside `FriendsWidget` (detected via `IsInsideFriendsWidget()`) bypass several filters:
- Parent CanvasGroup interactable check - FriendsWidget uses non-standard interactable patterns
- Small image-only button filter - `Backer_Hitbox` elements have 0x0 size but are clickable
- Hitbox/backer name filters - These ARE the clickable friend items in FriendsWidget

The exception requires elements to have meaningful text via `GetText()` (not just be inside
FriendsWidget). Text is derived from parent object names (e.g., `Button_AddFriend` → "add friend").

**NavBar RightSideContainer Exception (January 2026):**
Elements inside `RightSideContainer` (detected via `IsInsideNavBarRightSide()`) bypass the small
image-only button filter. These are functional NavBar icon buttons:
- `Nav_Learn` - Tutorial/help system
- `Nav_Mail` - Inbox/messages
- `Nav_Settings` - Settings menu
- `Nav_DirectChallenge` - Challenge a friend

**2. Name Patterns (`IsFilteredByNamePattern`)**
- `blocker` - Modal click blockers
- `navpip`, `pip_` - Carousel dots
- `dismiss` - Dismiss buttons
- `button_base`, `buttonbase` - Internal button bases
- `fade` (except nav) - Fade overlays
- `hitbox`, `backer` (without text) - Hitboxes
- `socialcorner` - Social corner icon
- `new`, `indicator` - Badge indicators
- `viewport`, `content` - Scroll containers
- `gradient` (except nav) - Decorative gradients
- Nav controls inside carousels - Handled by parent
- `BUTTONS` (exact match) - Container EventTriggers wrapping actual buttons (Color Challenge)
- `Button_NPE` (exact match) - NPE overlay buttons that duplicate blade list items

**3. Text Content (`IsFilteredByTextContent`)**
- `new`, `tooltip information`, `text text text` - Placeholder text
- Numeric-only text in mail/notification elements - Badge counts (but NOT if element has CustomButton, e.g., Nav_Mail showing unread count "21")

**4. Decorative Graphical Elements (`IsDecorativeGraphicalElement`)**
Filters elements that are purely graphical with no meaningful content:

```csharp
// Element is filtered if ALL conditions are true:
- HasActualText: false      // No text content
- HasImage: false           // No Image/RawImage component
- HasTextChild: false       // No TMP_Text children
- Size < 10x10 pixels       // Zero or very small size
```

**Examples filtered:**
- Avatar bust select buttons (deck list portraits)
- Objective graphics placeholders
- Decorative icons without function

**Examples NOT filtered (have meaningful size):**
- `nav wild card` button (80x75)
- `social corner icon` button (100x100)

This approach distinguishes between:
- **Decorative elements**: No content, zero size → Filter
- **Functional icon buttons**: No text but have size → Keep

### Adding New Filters

To filter a new type of element, choose the appropriate method:
1. **Name-based**: Add to `IsFilteredByNamePattern()` for consistent naming patterns
2. **Component-based**: Add to `IsHiddenByGameProperties()` for specific component checks
3. **Content-based**: Add to `IsFilteredByTextContent()` for text patterns

## Sibling Label Detection (UITextExtractor)

**Added January 2026:**

When an element has no text of its own, `UITextExtractor.GetText()` checks sibling elements for
labels via `TryGetSiblingLabel()`. This handles UI patterns where a button's label comes from
a sibling element.

**Example - Color Challenge buttons:**
- Button element has no text
- Sibling element "INFO" contains the color name ("White", "Blue", etc.)
- `TryGetSiblingLabel()` returns the sibling's text

**Skipped siblings:**
- MASK, SHADOW, DIVIDER, BACKGROUND, INDICATION - decorative elements

**NOTE:** This is a general feature that applies to all elements, not just Color Challenge.
May extract unintended sibling text in some cases.

## Color Challenge Panel (Working - January 2026)

**Current State:**
- `CampaignGraphContentController` recognized as content panel (filters NavBar)
- Auto-expand blade when Color Challenge opens (0.8s delay in `AutoExpandBlade()`)
- Color buttons (White, Blue, Black, Red, Green) show correct labels via sibling label detection
- Play button detected and functional (uses `CustomButtonWithTooltip` component)
- "Return to Arena" button visible (general back button)

**Key Implementation Details:**

1. **Content Controller Filtering** (`ShouldShowElement` + `IsChildOfContentPanel`):
   - Special case for `CampaignGraphContentController` to include:
     - Elements inside the controller
     - Elements inside the PlayBlade
     - The MainButton/MainButtonOutline (Play button)

2. **Play Button Detection** (`IsMainButton`):
   - Detects both `MainButton` (normal play) and `MainButtonOutline` (back button)
   - The Color Challenge Play button is at path:
     `.../CampaignGraphMainButtonModule(Clone)/MainButton_Play`
   - Uses `CustomButtonWithTooltip` component (not regular CustomButton)

3. **Button Type Support**:
   - Added `IsCustomButtonType()` helper to detect both CustomButton and CustomButtonWithTooltip
   - This enables detection of the Play button which uses CustomButtonWithTooltip

**User Flow:**
1. Navigate to Color Challenge (via Play button on home screen)
2. Tab through color options (White, Blue, Black, Red, Green)
3. Press Enter to select a color - blade collapses
4. Tab to find "Play" button and deck selection
5. Press Enter on Play to start the match

## Browser Card Interactions (CardGroupProvider Pattern)

**Added January 2026:**

Some browser UIs (like London mulligan) don't respond to standard click simulation. Their cards require
drag-based interaction. The solution is to access the browser's internal API via `CardGroupProvider`.

### Pattern Overview

1. Find the browser holder (e.g., `BrowserCardHolder_Default`)
2. Get `CardBrowserCardHolder` component
3. Access `CardGroupProvider` property (returns browser instance like `LondonBrowser`)
4. Use browser's internal methods for card manipulation

### Getting the Browser Instance

```csharp
// Find holder and get browser instance
var holder = FindActiveGameObject("BrowserCardHolder_Default");
Component cardBrowserHolder = holder.GetComponents<Component>()
    .FirstOrDefault(c => c.GetType().Name == "CardBrowserCardHolder");

var providerProp = cardBrowserHolder.GetType().GetProperty("CardGroupProvider",
    BindingFlags.Public | BindingFlags.Instance);
var browser = providerProp?.GetValue(cardBrowserHolder);
// browser is now LondonBrowser, ScryBrowser, etc.
```

### Common Browser Methods (via reflection)

**Card Lists:**
- `GetHandCards()` - Returns cards in "keep" pile (hand group)
- `GetLibraryCards()` - Returns cards in "bottom" pile (library group)

**Card Position Check:**
- `IsInHand(DuelScene_CDC card)` - True if card is in keep pile
- `IsInLibrary(DuelScene_CDC card)` - True if card is in bottom pile
- `CanChangeZones(DuelScene_CDC card)` - True if card can be moved

**Zone Positions:**
- `HandScreenSpace` (Vector2) - Screen position of keep pile
- `LibraryScreenSpace` (Vector2) - Screen position of bottom pile

**Card Movement (Drag Simulation):**
```csharp
// 1. Get target position (opposite of current zone)
var targetProp = browser.GetType().GetProperty(isInHand ? "LibraryScreenSpace" : "HandScreenSpace");
var targetPos = (Vector2)targetProp.GetValue(browser);

// 2. Move card transform to target position
Vector3 worldPos = Camera.main.ScreenToWorldPoint(new Vector3(targetPos.x, targetPos.y, 10f));
card.transform.position = worldPos;

// 3. Invoke drag methods
var handleDrag = browser.GetType().GetMethod("HandleDrag");
var onDragRelease = browser.GetType().GetMethod("OnDragRelease");
handleDrag.Invoke(browser, new object[] { cardCDC });
onDragRelease.Invoke(browser, new object[] { cardCDC });
```

### Filtering Invalid Cards

Browser card lists may include placeholder cards (CDC #0). Filter these out:

```csharp
foreach (var cardCDC in handCards)
{
    if (cardCDC is Component comp && comp.gameObject != null)
    {
        var cardName = CardDetector.GetCardName(comp.gameObject);
        // Skip placeholders
        if (!string.IsNullOrEmpty(cardName) &&
            cardName != "Unknown card" &&
            !comp.gameObject.name.Contains("CDC #0"))
        {
            validCards.Add(comp.gameObject);
        }
    }
}
```

### When to Use This Pattern

Use the CardGroupProvider pattern when:
- Standard click simulation (`UIActivator.SimulatePointerClick`) doesn't work
- Cards are in a browser context (scry, surveil, London mulligan, etc.)
- Cards need to be moved between visual zones/piles

**Known Working:**
- London Mulligan (`LondonBrowser`) - keep/bottom pile selection

**Potentially Applicable (untested):**
- Scry/Surveil reordering
- Other card browsers with drag-based interaction

## Animation Detection Patterns

**Added January 2026:**

When waiting for UI animations to complete before scanning/interacting, there are two approaches:

### 1. CanvasGroup Alpha Check (RECOMMENDED for popups/fade animations)

```csharp
/// <summary>
/// Get the minimum alpha value from all CanvasGroups on an element.
/// </summary>
private float GetMinCanvasGroupAlpha(GameObject element)
{
    if (element == null) return -1f;

    float minAlpha = 1f;
    var canvasGroups = element.GetComponentsInChildren<CanvasGroup>();
    foreach (var cg in canvasGroups)
    {
        if (cg == null) continue;
        if (cg.alpha < minAlpha)
            minAlpha = cg.alpha;
    }

    return canvasGroups.Length > 0 ? minAlpha : -1f;
}

// Usage:
float alpha = GetMinCanvasGroupAlpha(popup);
if (alpha >= 0.5f)
{
    // Popup is visible - safe to scan/interact
}
else if (alpha < 0.1f)
{
    // Popup is closing/closed
}
```

**Characteristics:**
- Alpha changes quickly during fade animations (~0.2-0.3 seconds to reach 1.0)
- Reliable indicator of visual visibility
- Works for both fade-in (alpha rising) and fade-out (alpha dropping)
- Simple to implement, no reflection needed
- **Use for:** Popup open/close detection, fade animations, visibility checks

### 2. Animator IsInTransition Check (USE WITH CAUTION)

```csharp
/// <summary>
/// Check if any Animator on the element is currently transitioning.
/// Uses reflection to avoid requiring AnimationModule reference.
/// </summary>
private bool IsAnimatorTransitioning(GameObject element)
{
    if (element == null) return false;

    var components = element.GetComponentsInChildren<Component>();
    foreach (var component in components)
    {
        if (component == null) continue;
        var type = component.GetType();
        if (type.Name != "Animator") continue;

        // Check if animator is enabled
        var enabledProp = type.GetProperty("isActiveAndEnabled");
        if (enabledProp != null)
        {
            bool enabled = (bool)enabledProp.GetValue(component);
            if (!enabled) continue;
        }

        // Check if animator is in transition
        var isInTransitionMethod = type.GetMethod("IsInTransition");
        if (isInTransitionMethod != null)
        {
            try
            {
                bool inTransition = (bool)isInTransitionMethod.Invoke(component, new object[] { 0 });
                if (inTransition) return true;
            }
            catch { }
        }

        // Check normalizedTime for animation progress
        var getStateInfo = type.GetMethod("GetCurrentAnimatorStateInfo");
        if (getStateInfo != null)
        {
            try
            {
                var stateInfo = getStateInfo.Invoke(component, new object[] { 0 });
                var normalizedTimeProp = stateInfo.GetType().GetProperty("normalizedTime");
                if (normalizedTimeProp != null)
                {
                    float normalizedTime = (float)normalizedTimeProp.GetValue(stateInfo);
                    if (normalizedTime < 1.0f) return true;
                }
            }
            catch { }
        }
    }

    return false;
}
```

**Characteristics:**
- **UNRELIABLE for popup fade animations** - tested to return true for ~1.2 seconds even after popup is fully visible
- Popup animators have looping idle animations that keep "transitioning" state active
- Requires reflection to access Animator methods (AnimationModule not referenced in project)
- **May be useful for:** Button press animations, panel slide animations, discrete state transitions
- **Do NOT use for:** Popup open/close timing, fade-in detection

### Recommendation Summary

| Animation Type | Recommended Method | Why |
|----------------|-------------------|-----|
| Popup fade-in/fade-out | Alpha check | Fast, reliable, simple |
| Modal dialog visibility | Alpha check | Direct visibility indicator |
| Button press feedback | Animator check | Discrete state, no looping |
| Panel slide animations | Animator check | Position-based, not alpha |
| Element hover effects | Animator check | Short, discrete animations |

### Popup Detection with Alpha

When detecting if a popup is ready for interaction:

```csharp
// In popup detection (CheckForNewPopups)
if (HasActiveButtonChild(popup, "SystemMessageButton") && GetMinCanvasGroupAlpha(popup) >= 0.5f)
{
    // Popup is visible AND has interactive buttons
    isModalPopup = true;
}

// In animation wait completion check
float minAlpha = GetMinCanvasGroupAlpha(popup);
if (minAlpha >= 0.5f)
{
    // Popup visible - trigger rescan to find buttons
    CompleteAnimationWait();
}
else if (minAlpha < 0.1f && waitTimer > 0.5f)
{
    // Popup closing - cancel wait without rescan
    CancelAnimationWait();
}
```

## Common Gotchas

- MelonGame attribute is case sensitive: `"Wizards Of The Coast"`
- NPE reward chest/deck boxes need controller reflection, not pointer events
- Mana costs use sprite tags (`<sprite name="xW">`) - parse with regex for symbol names
- ManaCost text elements need special handling: CleanText() strips all tags leaving empty content,
  so skip the empty-content check for ManaCost to allow ParseManaCost() to process raw sprite tags
- CardDetector cache must be cleared on scene changes (stale references)
- CustomButton.OnClick may have 0 listeners - direct invocation does nothing
- EventSystem.currentSelectedGameObject is often null - game uses custom navigation
- Card navigation must be prepared by navigators (GeneralMenuNavigator, DuelNavigator), not UIFocusTracker
- CardInfoNavigator uses lazy loading - PrepareForCard() is fast, LoadBlocks() extracts info
