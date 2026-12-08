# Ghost Pal Sort

Mobile (iOS, portrait) 3D sort puzzle: tap to move same-colored Ghost Pals between tubes until every color is locked in its own tube. Unity 6000.3.16f1, URP, namespace root `GhostPalsSort`. Design: `docs/GDD.md`. Architecture: `docs/TDD.md`.

## Systems

| System | Responsibility | Key interfaces | Assembly |
|---|---|---|---|
| BoardModel / TubeModel / GiverFeed | Tubes, Pal stacks, obstacle state; only a giver carries a `GiverFeed` (queue, head, closed) | `IBoardReader` (positions and shelves read from `LevelData`) | Logic |
| Tube rules | Per-tube behavior: Access (Open/Covered), Lock (AnyColor/BoundColor/Never), Supply (StaticStack/GiverQueue) | `IAccessRule`, `ILockRule`, `ISupplyRule` | Logic |
| LevelBuilder + TubeRuleComposer | `LevelData` → `BoardModel` with PalIds + composed rules | — | Logic |
| MoveRules / MoveFinder | Top group, valid target, move count, lock check, any-move check | static | Logic |
| MoveExecutor / MysteryReveal | Apply / revert a move + reveal / lock / cover open / giver refill | `IGameEventSink` (`NullGameEventSink` when unobserved) | Logic |
| SelectionMachine | Two-tap Waiting/Selected state | — | Logic |
| UndoHistory | Move records; cleared on irreversible moves | — | Logic |
| GameSession | Facade: Start, Tap, Undo, UseExtraTube; the only board mutator | `IGameSession` | Logic |
| BoardReader | Stable masked read view of the current board (`GameSession.Board`) | `IBoardReader` (`IBoardLayout` + `IBoardState`) | Logic |
| FailTimer / LevelProgression / InputGate | 2 s no-move grace; raw level index (no wrap); input block reasons | `IInputGate` | Logic |
| LevelLoop / OnboardingChain | Raw index → roster slot (continues at the loop start level after the roster); wins of levels 1..N-1 skip the Level Complete popup | — | Logic |
| LevelRewardLedger / IRewardSummary | Pays booster lines of a won roster slot into the inventory and sums what is pending for the popup; `ILevelRewardTable` is the table contract | `ILevelRewardTable`, `IRewardSummary` | Logic |
| LevelFlowStateMachine | Level lifecycle (Loading/Playing/FailGrace/FailPopup/WinPresenting/WinPopup), guarded transitions | — (flow contracts: `ILevelFlow`, `ILevelDebugNavigation`, `ILevelCatalog`) | Logic |
| Solver / MoveOrdering / LevelValidator | Solvability search and move ranking; static level checks (editor + tests) | — | Logic |
| Config SOs + LevelDataConverter | `MotionConfig` / `FlowConfig` / `InputConfig` / `BoardLayoutConfig` tuning, `OnboardingConfig` (chain length, loop start level), `LevelRewardConfig` (roster level number → booster lines), catalog, audio, haptics, levels → pure `LevelData`; editor `OnValidate` warnings | — | Config |
| LevelFlowController | Orchestrates start/next/restart with `LevelFlowStateMachine`; on a won roster level saves progress, grants the reward, then auto-advances (onboarding chain) or publishes `LevelCompleteReadyMessage` | `ILevelFlow`, `ILevelDebugNavigation` | App |
| LevelSequenceCatalog / LevelProgressService / ILevelStartOverride | Levels as data (slot-indexed); raw index + roster slot + save (pending advance); editor play-level request | `ILevelCatalog`, `ILevelStartOverride` | App |
| PopupInputBlocker | Blocks/unblocks `IInputGate` per flow message | — | App |
| FailTimerSystem | Ticks FailTimer, publishes `LevelFailedMessage` | ITickable | App |
| MessagePipeGameEventSink | `IGameEventSink` → MessagePipe publishers | — | App |
| Save / Audio / Haptics / Settings | PlayerPrefs level index; pooled SFX; iOS haptics behind `ConfiguredHapticsService` (decorator, config and player switch); sound and haptics switches in `PlayerPrefsGameSettings` | `ISaveService`, `IAudioService`, `IHapticsService`, `IGameSettings` | App |
| BoardView + BoardMirror | Mirrors stacks; reacts to messages; drives PalMotionDirector; tube hit target | `ITubeHitTarget`, `IPalMotionListener` | Presentation |
| BoardSettleTracker | Pure view sequencing: lock after last landing, reveal after departures, cover/win gates | — | Presentation |
| BoardSpawner / PalLandFeedback | Pools, material sets, reveal pool, tube/Pal/shelf spawn; land SFX/haptic throttle | — | Presentation |
| ShelfView | Decorative shelf sprite (Sliced, left/right 9-slice), pooled; placed and stretched (width factor 1–4) by level data, no gameplay | — | Presentation |
| PalView / PalMotionDirector | Pal facade (animator, selection, airborne); DOTween sequences via `TravelRoute` (straight, or the arc a moved Pal flies in front of the tubes at `TravelSpeed`, swelling mid-flight, capped under the top HUD by `IFlightCeiling` from `BoardFitter`) + `MotionSpec`, fast-forward | — | Presentation |
| PalTrailFx / PalTrailPool | Pooled dust trail (`Prefabs/Board/PalTrail`, `Dust` material) that rides a flying Pal, then lingers and returns; pool owned by `BoardSpawner` | `IPoolable` | Presentation |
| PalLook | Look State pattern: Hidden / Revealing (top-down wipe on a pooled `Pal_Hidden` clone, eyes kept) / Revealed (normal or dimmed); swaps the face mesh with the look (Hidden → the catalog's neutral face, Revealing/Revealed → the color's face from `PalMaterialSets`, `Clear` → neutral; assigned only on change) | `IPalLookState` | Presentation |
| TubeView / TubeHitTester / BoardFitter | Tube visuals (glass body; cover, giver arch, color label and cap are pooled part prefabs from `TubePartPools`, attached on demand; the landing cap squishes the tube root with its Pals) + hit rects; safe-area fit + animated refit (subscribes to level start / extra tube itself) | — | Presentation |
| ITubeShape | Tube geometry Strategy: `StandardTubeShape` / `GiverArchShape`, picked by `TubeShapes.For` (the only `TubeKind` → shape switch in Presentation) | `ITubeShape` | Presentation |
| LevelDebugOptions | SRDebugger Options tab (editor/dev builds; bottom-left triple tap): Target Level, Go To Target Level, Complete Level, Fail Level | `ILevelDebugNavigation` | App |
| InputView | Owns `GameControls`; tap → tube id → `IGameSession.Tap`; editor/dev `Debug` map: C → `ForceWin`, F → `ForceFail` | `ILevelDebugNavigation` | Presentation |
| Tutorial | Levels 1 and 2 (roster numbers, shown every play; a pinned test level gets none): `TutorialConfig` steps per level (TapTube / ValidityMarks + message); `TutorialProgress` (pure) steps and tap restriction; `TutorialDirector` (pure, `ITapFilter`) drives `ITutorialView`; `TutorialMessageBridge` forwards messages; `TutorialOverlayView` (own `Canvas_Tutorial`, no raycast targets): press-loop hand, message under the board, pooled check/cross marks from `IMoveHints` | `ITapFilter`, `IMoveHints`, `ITutorialView` | Presentation |
| HUD | `HudView` (Extra/Undo/Reset with count badges, Settings button) + `LevelBadgeView` (tier badge sprite, "Level N" on its plate) | — | Presentation |
| Popups | Prefabs in `PopupCatalog` (`PopupInfo` SOs), created on first `Show<T>` via `IObjectResolver.Instantiate` under `PopupRoot` (`Canvas_Popups`) and reused; `PopupService` stacks them (canvas off when none on screen); `PopupPresenter` opens them from flow messages. `Popup` base (Open/Close/CloseImmediate, `OnOpening`/`OnClosed`, show/hide tweens + `UiIdleMotion` loops); `LevelCompletePopup` (reward row of 3 pre-placed `RewardItemView` slots, icons from `InventoryItemCatalog`, filled from `IRewardSummary` on open) and `NoMovesPopup` (separate); `SettingsPopup` (sound/haptics via `IGameSettings`, blocks input); `NewItemUnlockedPopup` (obstacle intro, tap anywhere closes, blocks input) | `IPopupService`, `IGameSettings`, `IInputGate` | Presentation |
| Booster inventory | Saved Undo / Extra tube stock (`InventoryItemType`, append-only); `PlayerPrefsInventoryService` grants each catalog item's start amount once and publishes `InventoryChangedMessage`; `GameSession` spends one per applied use; `BoosterStockRefresher` re-emits booster state on stock change; `InventoryDebugOptions` SRDebugger tab; editor *GhostPalsSort/Inventory Editor* | `IInventoryService` | Logic / Config / App / Editor |
| Unlock milestones | `UnlockMilestoneConfig` SO (obstacle id, level number, image, tint, name, description); `UnlockPopupGate` picks the row for a started level once per player (`IUnlockSeenStore`, PlayerPrefs in App) | `IUnlockSeenStore` | Config / Presentation |
| Loading | `LoadingScreenView` (Boot overlay), hidden by `BootLoader` once Game is up | — | Presentation |
| LevelEditorWindow | Drag-position level authoring, validation, solver, play level; split into `LevelEditCommands` (named Undo groups), `LevelCanvasDrawer` + `BoardPainter`/`BoardHitTester`/`DragStateMachine`/`CanvasTransform`, and `*Inspector` panels | `IRosterQuery` | Editor |

## Folder Structure

```
Assets/
  Art/ (Pals, Tubes, FX, UI/{Hud,Boosters,Settings,Popups,Loading}, Fonts, Icon, Materials, Shaders, Atlases/)   Audio/Sfx/
  Data/Config/ (Motion, Flow, Input, BoardLayout, PalCatalog, Audio, Haptics, Popups/)  Data/Levels/ (Level_###.asset, LevelSequence.asset)
  Input/GameControls.inputactions   Plugins/Demigiant/DOTween   Plugins/StompyRobot/ (SRDebugger)   Plugins/iOS/
  Prefabs/Board/  Prefabs/UI/   Scenes/Boot.unity  Scenes/Game.unity
  Scripts/
    Logic/        Model/ Rules/ Rules/Tube/ Session/ Undo/ Flow/ Solving/ Validation/ Events/ Services/
    Config/       Config/Levels/
    App/          Scopes/ Flow/ Services/ Messages/
    Presentation/ Board/ Pal/ Tube/ Input/ Ui/ Ui/Popups/ Fx/ Layout/ Pooling/
    Editor/       LevelEditor/{Canvas,Edits,Panels}/ Tools/ Build/
  Tests/EditMode/{Logic,Config,Presentation,App,Editor}/   Tests/PlayMode/   Tests/Support/   Tests/Fixtures/   Tests/Tooling/Editor/
```

## Assembly Definitions

- `GhostPalsSort.Logic` — no references, `noEngineReferences: true` (no UnityEngine, MessagePipe, VContainer)
- `GhostPalsSort.Config` → Logic
- `GhostPalsSort.Presentation` → Logic, Config, VContainer, MessagePipe, UniTask, DOTween (+ DOTween.Modules), InputSystem, TextMeshPro, UnityEngine.UI (`TweenBootstrap` initializes DOTween)
- `GhostPalsSort.App` → Logic, Config, Presentation, VContainer, MessagePipe(.VContainer), UniTask, StompyRobot.SRDebugger (no DOTween)
- `GhostPalsSort.Editor` (Editor only) → Logic, Config, Presentation (shared `BoardLayout` fit), App
- Tests (EditMode): `GhostPalsSort.Logic.Tests` → Logic, Tests.Support; `.Config.Tests` → Logic, Config; `.Presentation.Tests` → Logic, Config, Presentation, Tests.Support, Tests.Fixtures, VContainer; `.App.Tests` → Logic, Config, App, Tests.Support, MessagePipe, VContainer; `.Editor.Tests` → Editor, Logic, Config, Presentation, App (sees Editor internals). PlayMode: `.PlayMode.Tests` → Logic, Config, Presentation, App, VContainer, TextMeshPro, InputSystem; `GhostPalsSort.Tests.Support` (shared fakes and `LevelDataFactory`); `GhostPalsSort.Tests.Fixtures` (→ Presentation, `UNITY_INCLUDE_TESTS`; test MonoBehaviours such as fake popups, which an editor-only assembly cannot host); `GhostPalsSort.Tests.Tooling` (PlayMode run menu)
- Presentation never references App. Interfaces views call (`IGameSession`, `ILevelFlow`, `IInputGate`) live in Logic.

## Key Decisions

- **Logic is instant, the view catches up.** A tap mutates the model synchronously and emits events. `BoardView` keeps a mirror and animates toward it. Input is never blocked by animations (only by popups and the ≤0.4 s Extra-tube refit).
- **Fast-forward:** each new command sets `timeScale = FastForwardMultiplier` on all running Pal tweens. A Pal re-commanded mid-flight kills its tween and restarts from its current pose.
- **Logic emits via `IGameEventSink`** (one method per event, causal order). The App adapter publishes MessagePipe messages. Message structs live in `Logic/Events`.
- **Pals are color data, not a hierarchy:** `Pal` struct (PalId, PalColor, IsHidden). Visuals per color come from `PalCatalog`. Mystery = `IsHidden`.
- **Tubes are composed behavior:** stateless singleton rules + data on `TubeModel`. `MoveRules`/`MoveExecutor` never switch on `TubeKind`. A new obstacle = new rule class + `TubeRuleComposer` row.
- **Hidden info stays in Logic:** the reader masks hidden Pals/covered contents as `PalColor.Hidden`. Reveal events carry the color.
- **Fail = no valid move anywhere → 2 s grace → popup.** Undo/Extra during grace cancels it. No loop detection.
- **Progression loops, index is raw:** the saved and played level index keeps counting; `LevelLoop` maps it to a roster slot (after the last roster level play continues at level 21, cycling 21–100). Onboarding chain: wins of levels 1–3 go straight to the next level, level 4 shows Level Complete. Won roster slots pay `LevelRewardConfig` booster rows (exact match), summed in the popup.
- **Boosters are stock:** Undo and Extra tube are saved counted items (start 5 / 3, no refill in play); each applied use spends one. Extra tube stays once per level.
- **Undo:** one step per move (partial included). Moves that lock, open a cover or refill a giver are irreversible and clear history. A revealed Mystery stays revealed.
- **Capacity and lock:** each target tube has its own capacity (4–11). A full one-color tube locks only if the rest of that color still fits other unlocked accepting targets exactly (ulong subset sum, zero alloc); other colors are not considered. A color counts as locked when its last Pal locks. The validator requires each color total to be an exact cover of distinct target capacities.
- **Extra tube:** once per level, reserve, capacity = the level's extra tube capacity, appears at the level's extra-tube spot. The board refits.
- **Rendering:** ortho camera, per-color shared materials (normal + dimmed), **no MaterialPropertyBlock** (keeps SRP Batcher). Outline = layer swap to `SelectedPal` + URP Render Objects feature.
- **Animation:** shared Animator controller; every spawn/land/return/lock plays at a random normalized time and speed (no two Pals in sync).
- **Scenes:** Boot (RootLifetimeScope: config, save, audio, haptics) loads Game additively (GameLifetimeScope). Levels rebuild from pools, with no scene reload. Play from Game boots via Boot (editor setter).
- **Depth:** shelves behind, then resting Pals, then the tube glass sprite (in front of its Pals), then airborne Pals in front of everything.
- Hit testing uses tube rects, not physics. Persisted enums (`PalColor`, `TubeKind`, `SfxId`) are append-only.

## Active Skills

`puzzle`, `input-system`, `dotween`, `vcontainer`, `unitask`, `object-pooling`, `scriptable-objects`, `assembly-definitions`, `serialization-safety`, `event-systems`, `state-machine`, `urp-pipeline`, `animation`, `textmeshpro`, `mobile`, `audio`, `unity-mcp-patterns`, `level-pipeline`, `repo-hygiene`

## Message Types

All publishers are `MessagePipeGameEventSink` (from `GameSession`) unless noted.
- `LevelStartedMessage` (level index, difficulty tier) — session start/restart → BoardView, BoardFitter, HUD, FailTimerSystem, PopupPresenter (closes all popups, then New Item Unlocked on a milestone level's first start)
- `GroupLiftedMessage` / `GroupDroppedMessage` — selection change → BoardView, SFX, TutorialMessageBridge
- `PalsMovedMessage` — move or undo applied (moved/returned/isUndo) → BoardView, TutorialMessageBridge
- `PalRevealedMessage` — Mystery reaches top → BoardView (reveal on last landing), SFX
- `TubeLockedMessage` — lock → BoardView (completion), SFX/haptics
- `CoverOpenedMessage` — cover lifted → BoardView, SFX
- `GiverRefilledMessage` / `GiverClosedMessage` — giver supply → BoardView
- `ExtraTubeAddedMessage` — booster → BoardView, BoardFitter (refit)
- `InventoryChangedMessage` (item type, new amount) — `PlayerPrefsInventoryService` (Root-scope broker) → BoosterStockRefresher, InventoryDebugOptions
- `BoosterStateChangedMessage` — unlocked/undoStock/extraStock/canUndo/canExtraTube (move, undo, booster, stock change) → HUD
- `NoMovesMessage` / `MovesRestoredMessage` — move availability changes → FailTimerSystem
- `LevelWonMessage` — last color locked → LevelFlowController, PopupInputBlocker, PopupPresenter (closes Settings), BoardView, SFX, TutorialMessageBridge
- `WinPresentationDoneMessage` — BoardView after last completion anim → LevelFlowController
- `LevelCompleteReadyMessage` — LevelFlowController after the win is saved and rewarded (not after onboarding levels 1..N-1, which advance at once) → PopupPresenter (Level Complete popup), PopupInputBlocker
- `LevelFailedMessage` — FailTimerSystem after grace → LevelFlowController, PopupPresenter (closes Settings, No Moves popup), PopupInputBlocker, SFX
- `ScreenChangedMessage` — `ScreenWatcher` (HUD canvas root) on resolution/orientation/safe-area change → SafeAreaFitter, BoardFitter, BackgroundView
