# Framework Reference

## Mod Loader

**MelonLoader** — Runtime mod injection for Unity games
- Mod DLL goes in `<game>/Mods/`
- Logs at `<game>/MelonLoader/Latest.log`
- Base class: `MelonMod` with lifecycle hooks (`OnInitializeMelon`, `OnSceneWasLoaded`, `OnUpdate`)

## Target Framework

- .NET Framework 4.7.2 (`net472`)
- Mod version: defined in `Directory.Build.props`

## Dependencies

### Modding Framework
- `MelonLoader.dll` — Mod loader runtime
- `0Harmony.dll` — Harmony 2.x for IL patching

### Unity Engine Modules
- UnityEngine (core)
- UnityEngine.CoreModule
- UnityEngine.UI
- UnityEngine.UIModule
- UnityEngine.InputLegacyModule (legacy `Input.GetKeyDown` API)
- Unity.TextMeshPro
- Unity.InputSystem (game uses internally)

### MTGA Game Assemblies

Located at `<game>/MTGA_Data/Managed/`:

- **Core.dll** (~11.8 MB, 10,600+ types) — Most game logic: zones, cards, UI controllers, browsers, events
- **Assembly-CSharp.dll** (~314 KB) — HasbroGo namespace, some UI types
- **Wizards.Arena.Models.dll** (~141 KB, 550 types) — DTOs for cards, decks, events, draft
- **Wizards.Arena.Enums.dll** — Game enumerations
- **Wizards.Mtga.Metadata.dll** — Card and game metadata
- **Wizards.Mtga.Interfaces.dll** — Game interfaces
- **Wizards.MDN.GreProtobuf.dll** — GRE protocol enums (StopType, Phase, Step, etc.) — runtime reflection only, not referenced by the csproj
- **SharedClientCore.dll** — Card database types (CardDatabase, CardPrintingData, AbilityPrintingData, ...) — decompiled on demand
- **ZFBrowser.dll** — removed from the game in 2026.66 (store payments now open in the system browser); no longer referenced

### Screen Reader
- **Prism** — P/Invoke to native `prism.dll` (C ABI, `__cdecl`, UTF-8) for NVDA, JAWS, Narrator/OneCore, UIA, ZDSR, PC-Talker, BoyPC Reader, Sense Reader, ZoomText and SAPI. Vendored at `third_party/prism/`; the shipped build carries local crash-safety patches (see that README)

## Harmony Patch Details

### UXEventQueuePatch
- **Target:** `Wotc.Mtga.DuelScene.UXEvents.UXEventQueue`
- **Methods:** `EnqueuePending(UXEvent)`, `EnqueuePending(IEnumerable<UXEvent>)`
- **Type:** Postfix (read-only)
- **Purpose:** Forwards game events to DuelAnnouncer for speech output

### PanelStatePatch
- **Targets:** NavContentController, SettingsMenu, DeckSelectBlade, PlayBladeController, HomePageContentController, BladeContentView, SocialUI, NavBarController, ContentControllerPlayerInbox
- **Type:** Postfix + Prefix
- **Purpose:** Panel state change detection; blocks Tab in SocialUI, Enter during dropdown mode
- **Events:** `OnPanelStateChanged(controller, isOpen, typeName)`, `OnMailLetterSelected(...)`

### KeyboardManagerPatch
- **Target:** `MTGA.KeyboardManager.KeyboardManager`
- **Methods:** `PublishKeyDown`, `PublishKeyUp`
- **Type:** Prefix (can block)
- **Blocking rules:**
  - DuelScene: Block Enter entirely, block Ctrl (prevents accidental full control)
  - Menu scenes: Block Tab (mod handles navigation)
  - Dropdown mode: Block Enter
  - Input field focused: Block Escape and Tab
  - Mod menus open: Block Escape

### EventSystemPatch
- **Target:** `StandaloneInputModule`, `Input.GetKeyDown`
- **Type:** Prefix (can block)
- **Purpose:** Prevents Unity's EventSystem from moving focus or submitting when mod is handling input
- **Blocks:** Arrow keys during input field editing, Tab from EventSystem, Submit on toggles/dropdowns

### TimerPatch
- **Targets:** `TimeoutNotificationHandler.Handle`, `EdictalUpdateHandler.Handle`
- **Type:** Postfix (read-only)
- **Purpose:** Announces used timeouts, and server actions taken in the player's place once the turn time is up

## Decompilation

For investigating game internals:
```
ilspycmd "<game>/MTGA_Data/Managed/Core.dll" -t "Namespace.TypeName"
```
- Pipe through PowerShell for proper encoding
- Easier: use the workflow helpers in `tools/` — `decompile.ps1 "TypeName" [-Dll Core|Asm|Gre|Shared|Auto]` for one type, `decompile-all.ps1` to refresh every entry in `type-index.md` after a game update. Output lands in `llm-docs/decompiled/`.
- ilspycmd installed version: **v9.1.0.7988** (requires .NET 8.0 runtime; `decompile.ps1` sets DOTNET_ROOT automatically)
- `-l` flag does not work in this version — don't use it
