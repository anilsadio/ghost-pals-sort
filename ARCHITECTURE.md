# Ghost Pal Sort — Architecture

Every game rule lives in **plain, engine-free C#** (`GhostPalsSort.Logic`, `noEngineReferences: true`). A tap mutates
the model synchronously and emits events; Unity only mirrors the board, animates toward it and forwards taps.
VContainer lifetime scopes are the only place concrete types meet; systems talk through interfaces and MessagePipe
`readonly struct` messages.

Full design rationale: [`docs/TDD.md`](docs/TDD.md). Game rules: [`docs/GDD.md`](docs/GDD.md).

## Layers and assemblies

```mermaid
flowchart TB
    Editor["GhostPalsSort.Editor<br/>Level Editor, Inventory Editor, build, mesh tools"]
    App["GhostPalsSort.App<br/>lifetime scopes, level flow, save, audio, haptics, inventory, debug options"]
    Presentation["GhostPalsSort.Presentation<br/>board view + mirror, Pal motion, tubes, HUD, popups, tutorial, layout"]
    Config["GhostPalsSort.Config<br/>ScriptableObject configs, level assets → LevelData"]
    Logic["GhostPalsSort.Logic (pure C#)<br/>board model, tube rules, moves, undo, session, flow, solver, validator"]
    Editor --> App --> Presentation --> Config --> Logic
    Presentation --> Logic
    App --> Logic
```

| Assembly | References | Rule |
|---|---|---|
| `Logic` | nothing | no UnityEngine, MessagePipe or VContainer; enforced by the compiler |
| `Config` | Logic | SOs and the `LevelData` converter |
| `Presentation` | Logic, Config, VContainer, MessagePipe, UniTask, DOTween, Input System, TMP, uGUI | never references App; the interfaces views call (`IGameSession`, `ILevelFlow`, `IInputGate`) live in Logic |
| `App` | Logic, Config, Presentation, VContainer, MessagePipe, UniTask, SRDebugger | composition roots and services; no DOTween |
| `Editor` | all of the above | editor only |

Six EditMode test assemblies mirror the layers (Logic, Config, Presentation, App, Editor) plus a PlayMode assembly;
shared fakes live in `Tests.Support`, test MonoBehaviours in `Tests.Fixtures`.

## A tap, end to end

```mermaid
sequenceDiagram
    participant Input as InputView
    participant Filter as ITapFilter (tutorial)
    participant Session as GameSession
    participant Sel as SelectionMachine
    participant Exec as MoveExecutor + tube rules
    participant Sink as IGameEventSink → MessagePipe
    participant View as BoardView / HUD / SFX
    Input->>Filter: Allows(tube)?
    Input->>Session: Tap(tube)
    Session->>Sel: Tap(board, tube)
    Sel-->>Session: Lifted / Dropped / Switched / MoveRequested
    Session->>Exec: Apply(source, target)
    Exec->>Sink: PalsMoved, PalRevealed, TubeLocked, CoverOpened, GiverRefilled…
    Sink-->>View: messages (causal order)
    Note over View: the model is already final;<br/>the view animates toward its mirror
```

## Level lifecycle

```mermaid
stateDiagram-v2
    [*] --> Loading
    Loading --> Playing
    Playing --> FailGrace: no valid move anywhere
    FailGrace --> Playing: Undo / Extra tube
    FailGrace --> FailPopup: 2 s
    Playing --> WinPresenting: last color locked
    WinPresenting --> WinPopup: last completion animation
    FailPopup --> Loading: retry
    WinPopup --> Loading: next level
```

`LevelFlowStateMachine` (pure) guards the transitions; `LevelFlowController` (App) drives it from messages. The level index is raw (never wraps): `LevelLoop` maps it to a roster slot, `OnboardingChain` skips the Level Complete popup for the first levels, and `LevelRewardLedger` pays the slot's booster rows; the controller then publishes `LevelCompleteReadyMessage`, which opens the popup (with a reward row from `IRewardSummary`) and blocks input.

## Tubes are composed behavior

A tube is data plus three stateless rule objects picked once per tube by `TubeRuleComposer`:

| Rule | Implementations |
|---|---|
| `IAccessRule` (can Pals be taken / dropped?) | `OpenAccess`, `CoveredAccess` |
| `ILockRule` (when does a full tube lock?) | `AnyColorLock`, `BoundColorLock` (Color tube), `NeverLock` (reserve) |
| `ISupplyRule` (where do Pals come from?) | `StaticStack`, `GiverQueue` (Pal Giver) |

`MoveRules` and `MoveExecutor` never switch on `TubeKind`. Hidden information stays in Logic: the read view
(`IBoardReader`) masks Mystery Pals and covered contents as `PalColor.Hidden`, and reveal events carry the color.

## Adding an obstacle

1. Append a `TubeKind` value (persisted enums are append-only).
2. Write the rule class(es) it needs (`IAccessRule` / `ILockRule` / `ISupplyRule`) with EditMode tests.
3. Add its row to `TubeRuleComposer`; teach `LevelValidator` its static checks and the `Solver` nothing (it only uses
   `MoveRules`).
4. Presentation: a pooled part prefab in `TubePartPools`, attached on demand by `TubeView`; geometry via `ITubeShape`
   if the silhouette differs.
5. Level Editor: a brush for it; an `UnlockMilestoneConfig` row for its "New item unlocked" popup.

## Presentation: logic is instant, the view catches up

- `BoardView` keeps a mirror of the board and reacts to messages; `BoardSettleTracker` sequences locks after the last
  landing and reveals after departures.
- `PalMotionDirector` runs one DOTween sequence per Pal over a `TravelRoute`: straight up out of the source, a round
  arc in front of the tubes (capped under the top HUD by `IFlightCeiling`), straight down into the target.
  A new command fast-forwards running tweens instead of blocking input.
- Look changes (hidden → revealing → revealed) are a State pattern (`IPalLookState`); per-color shared materials, no
  `MaterialPropertyBlock`, so the SRP Batcher keeps batching.
- Everything that appears and disappears is pooled: Pals, tubes, tube parts, shelves, trails, sparkles, tutorial marks.

## Tools

- **Level Editor** (*GhostPalsSort → Level Editor*): drag-position authoring, live validation, solver (solvable /
  move count / explored states), difficulty tier, play the edited level directly.
- **Inventory Editor** (*GhostPalsSort → Inventory Editor*) and SRDebugger tabs (level navigation, inventory) in
  editor and development builds.
- **Build** (*GhostPalsSort → Build*): one-click iOS / Android release builds, also callable with `-executeMethod`.
