# Ghost Pal Sort

<p align="center"><img src="docs/media/logo.png" width="180" alt="Ghost Pal Sort logo"></p>

<p align="center">
  <img src="docs/media/tutorial.png" width="200" alt="Tutorial">
  <img src="docs/media/level05.png" width="200" alt="Level 5">
  <img src="docs/media/obstacles.png" width="200" alt="Mystery Pals">
  <img src="docs/media/unlock.png" width="200" alt="New item unlocked">
</p>

A portrait 3D sort puzzle for iOS and Android, built in **Unity 6000.3.16f1 (URP)**. Tap a tube to lift its top group of
same-colored Ghost Pals, tap another to send them flying over, and lock every color in its own tube. Mystery Pals,
covered tubes, Pal Givers and color-bound tubes arrive one by one, each introduced with an unlock popup.

Every game rule is plain, engine-free C# covered by **1,616 EditMode tests** (plus PlayMode smoke tests); Unity only
mirrors the board, animates toward it and forwards taps.

---

## Contents

- [At a glance](#at-a-glance)
- [Built with AI assistance: Saidoo](#built-with-ai-assistance-saidoo)
- [Gameplay](#gameplay)
- [Architecture](#architecture)
- [SOLID in practice](#solid-in-practice)
- [Design patterns](#design-patterns)
- [Shaders](#shaders)
- [Performance and rendering](#performance-and-rendering)
- [Testing](#testing)
- [Tools](#tools)
- [Running, building, testing](#running-building-testing)
- [Further reading](#further-reading)

---

## At a glance

| | |
|---|---|
| Timeline | 28 November – 8 December 2026 |
| History | 200+ small Conventional Commits on `development` |
| Content | A 100-level roster that loops from level 21, difficulty tiers (Normal / Hard / Super Hard), 4 obstacles, 2 boosters, tutorial for levels 1–2, a 4-level onboarding chain, level rewards |
| Tests | 1,616 EditMode tests in six assemblies, all green; PlayMode smoke tests for the core loop, rapid taps, settings and tube parts |
| Level quality | All 100 levels pass a static validator and are proven solvable by a solver; see the generated [level report](docs/LEVELS.md) with its difficulty curve |
| CI | GitHub Actions runs the EditMode suite on every push and pull request to `development` and `main` |
| Way of working | AI-assisted with Saidoo (below): I made the decisions and approved every commit |

---

## Built with AI assistance: Saidoo

This is an **AI-assisted project**. It was designed and built by me together with **Saidoo**, my own AI-assisted
game-development pipeline for Unity, running on Claude Code. I made the product and architecture decisions, reviewed
the work and approved every commit; Saidoo turned those decisions into documents, code, tests and reviews under
strict, automated rules.

**How Saidoo is organised, at a high level:**

| Part | What it is | Count |
|---|---|---|
| Pipeline stages | Game design document → technical design → phased execution plan → project setup → orchestrated implementation | 5 |
| Agent roles | Specialised agents the orchestrator dispatches: implementation, tests, review (quality gate), Unity scene / asset setup, commit planning | 5 |
| Hooks | Automatic checks around every edit: engine-free logic assembly, naming rules, no LINQ on hot paths, no runtime instantiation, New Input System only, serialization safety, compile sanity, a test per logic class, docs kept in sync, and more | 18 |
| Skills | Reusable knowledge packs in 8 categories: core Unity, systems, gameplay, genres, third-party libraries, platform, F2P, production | 65 |
| Commands | Entry points such as writing a design doc, planning, orchestrating, adding a feature, reviewing, validating | 21 |
| Rule sets | Architecture, C# style, performance, serialization and Unity-specific rules every agent follows | 5 |

**How a feature went through it in this project:** the design doc and technical design were updated first (each
change is a versioned note in [`docs/GDD.md`](docs/GDD.md) and [`docs/TDD.md`](docs/TDD.md)), an implementation agent
wrote code and tests, a separate review agent gave a PASS / FAIL verdict (failed reviews went back for fixes), and
the result was play-checked in the editor with screenshots, often against reference videos. Only then was a commit
plan shown to me, and nothing was committed or pushed without my approval. Small tweaks (tuning, art hookup, fixes)
were done directly, still with a doc note in the same change.

---

## Gameplay

| Piece / tube | Rule |
|---|---|
| Ghost Pal | Moves as a group: the top run of one color. It goes onto the same color or into an empty tube, if it fits. |
| Tube | Capacity 4–11. A full one-color tube **locks** when the rest of that color still fits other tubes exactly; a color is done when its last Pal locks. |
| Mystery Pal | Shows as a grey ghost until it reaches the top of its tube, then reveals its color (and any same-colored hidden Pals right below it). |
| Covered tube | Hidden under a cloth tagged with a color; completing that color lifts the cloth. |
| Pal Giver | A stone arch that hands out Pals from a queue as its slots empty. |
| Color tube | Accepts only its own color. |
| Undo | One step back per move (stock-counted); moves that lock, uncover or refill are irreversible. |
| Extra tube | Once per level: a reserve tube appears on its own shelf and the board refits. |

No valid move anywhere starts a 2 s grace (Undo or Extra tube cancels it), then the No Moves popup. Levels 1–2 teach
the controls with a tapping hand and green check / red cross hints.

**Onboarding and rewards.** Levels 1–4 play back to back as onboarding: levels 1–3 go straight to the next level, level 4
shows Level Complete. Won levels pay booster stock from a level reward config (every 4th level: 1 Undo + 1 Extra tube),
listed on the Level Complete screen as icon + amount. After level 100 the roster loops from level 21 (onboarding config)
while the level number keeps counting; a looped level plays and pays like the roster level it repeats.

---

## Architecture

```mermaid
flowchart TB
    Editor["Editor<br/>Level Editor, Inventory Editor, build"]
    App["App<br/>lifetime scopes, flow, save, audio, haptics, inventory"]
    Presentation["Presentation<br/>board mirror, Pal motion, tubes, HUD, popups, tutorial"]
    Config["Config<br/>ScriptableObjects → LevelData"]
    Logic["Logic (pure C#, noEngineReferences)<br/>model, tube rules, moves, undo, session, solver"]
    Editor --> App --> Presentation --> Config --> Logic
```

- **Logic is instant, the view catches up.** A tap mutates the model synchronously and emits events in causal order
  through `IGameEventSink`; the App adapter publishes them as MessagePipe `readonly struct` messages. `BoardView` keeps
  a mirror and animates toward it, so input is never blocked by animation.
- **Tubes are composed behavior.** Each tube gets three stateless rules (access, lock, supply) from
  `TubeRuleComposer`; move code never switches on the tube kind. A new obstacle is a rule class and a composer row.
- **Hidden information stays in Logic.** The read view masks Mystery Pals and covered contents; reveal events carry
  the color.
- **Boot → Game scenes** with `RootLifetimeScope` (config, save, audio, haptics, inventory) and `GameLifetimeScope`;
  levels rebuild from pools without a scene reload.

The full picture, with the tap sequence, the level state machine and "how to add an obstacle", is in
[`ARCHITECTURE.md`](ARCHITECTURE.md).

---

## SOLID in practice

| Principle | Where it shows |
|---|---|
| **Single responsibility** | `SelectionMachine` (two-tap state), `MoveRules` (what is legal), `MoveExecutor` (apply / revert), `UndoHistory`, `FailTimer`, `LevelFlowStateMachine`, `Solver`, `LevelValidator` each own one job; on the view side `BoardSettleTracker` only sequences, `PalMotionDirector` only moves, `BoardFitter` only fits. |
| **Open / closed** | Obstacles are new `IAccessRule` / `ILockRule` / `ISupplyRule` classes plus a composer row; tube silhouettes are `ITubeShape` strategies; tutorial steps and unlock milestones are config rows. |
| **Liskov substitution** | Any rule, shape, look state or service implementation (`NullHapticsService`, `IosHapticsService`, fakes in tests) is used through its interface without the caller knowing which one it is. |
| **Interface segregation** | `IBoardLayout` + `IBoardState` (= `IBoardReader`), `IGameSession`, `IMoveHints`, `ITapFilter`, `IInputGate`, `IFlightCeiling`: each consumer sees only what it needs. |
| **Dependency inversion** | Systems depend on interfaces composed in VContainer scopes; Presentation never references App, and Logic references nothing. |

---

## Design patterns

| Pattern | Used for |
|---|---|
| **Strategy** | Tube rules (access / lock / supply), tube shapes (`StandardTubeShape`, `GiverArchShape`) |
| **State** | Pal look (Hidden / Revealing / Revealed), level flow state machine, two-tap selection |
| **Command + memento** | Move records for undo, cleared on irreversible moves |
| **Facade** | `GameSession`: Start, Tap, Undo, UseExtraTube; the only board mutator |
| **Observer / event bus** | `IGameEventSink` → MessagePipe messages to views, SFX, haptics, popups, tutorial |
| **Decorator** | `ConfiguredHapticsService` wraps the platform haptics with config and the player's switch |
| **Composition root + DI** | VContainer root and game scopes |
| **Object pool** | `ComponentPool<T>` for Pals, tubes, tube parts, shelves, trails, sparkles, popups, tutorial marks |
| **Data-driven config** | Levels, motion, layout, flow, input, audio, haptics, tutorial, onboarding, level rewards, milestones and inventory as ScriptableObjects |

---

## Shaders

The Mystery Pal look is a hand-written URP shader, **`GhostPalsSort/ToonGhost`**, made on the game-developer side
(not generated). It lives in `Assets/Art/Shaders/ToonGhost/`.

<p align="center"><img src="docs/media/shader-mystery.png" width="560" alt="Mystery Pals drawn with the ToonGhost shader"></p>

- **Toon ramp with derived colors:** one base color; the shadow and light bands are derived from it in HSV (shadow
  darker, more saturated and pulled toward red or blue; light brighter and pulled toward yellow or cyan), lit by a fixed
  camera-relative light so every Pal reads the same anywhere on the board.
- **Question-mark pattern:** a scrolling pattern projected on the camera plane covers the body.
- **Reveal wipe:** `_QuestionIntensity` 1 → 0 wipes the hidden look away top to bottom along a wavy bright line,
  uncovering the Pal's real color; the game drives it with a tween on a pooled clone, so the shared material is never
  touched.
- **Silhouette outline:** an inverted hull with constant on-screen width; the lit pass writes the stencil so only the
  outer silhouette is outlined (one extra draw per object).
- **Lean and batch-friendly:** trimmed to two passes (lit + outline), no shadow or depth passes, all properties in the
  `UnityPerMaterial` CBUFFER for the SRP Batcher.

---

## Performance and rendering

- **Zero allocations on hot paths, proven by tests:** `Is.Not.AllocatingGCMemory()` tests cover a tap, a lift + move, the target check, the any-move search and the lock check. Pre-sized buffers, indexed loops, `readonly struct` messages, a `ulong` subset-sum
  for the lock check; no LINQ in gameplay code.
- **No runtime instantiation:** every visual is pooled and pre-warmed.
- **SRP Batcher friendly:** one shared material per Pal color (normal + dimmed), no `MaterialPropertyBlock`; the
  selection outline is a layer swap plus a URP Render Objects pass. Board and UI sprites come from sprite atlases (each color's tube label is its own small sprite in the board atlas, drawn untinted); canvases are
  split (HUD, tutorial, popups).
- **No per-object `Update`:** motion is DOTween sequences, timing is UniTask; a re-commanded Pal fast-forwards instead
  of waiting.

---

## Testing

- **1,616 EditMode tests**: rules and session scenarios built with a shared `LevelDataFactory`, presenters and
  directors against fakes, level catalog checks (every roster level validates), solver and validator suites, editor
  tool helpers.
- **Readable boards in tests:** `LevelDataFactory.FromRows(4, "RRB", "GG", "")` builds a level, one string per tube from the bottom up (`?` makes the next Pal a Mystery).
- **Zero-allocation tests** for the hot logic paths.
- **PlayMode smoke tests** run the real scenes: the core loop, rapid tapping, the settings popup and tube parts.
- Persisted enums are append-only and covered by tests, so saved data and level assets never shift meaning.

---

## Tools

- **Level Editor** (*GhostPalsSort → Level Editor*): drag tubes and shelves on a canvas, paint Pals and obstacles,
  undo per edit, live validation, run the solver (solvable / moves / explored states), pick the difficulty tier and
  **Play Level** straight from the window.

  <p align="center"><img src="docs/media/level-editor.png" width="720" alt="Level Editor with level 50 loaded and solved"></p>

- **Level Report** (*GhostPalsSort → Levels → Write Level Report*): validates and solves every roster level and writes [`docs/LEVELS.md`](docs/LEVELS.md): a difficulty curve (solver explored states and shortest solution per level) and a per-level table.
- **Inventory Editor** (*GhostPalsSort → Inventory Editor*): view and set booster stock.
- **SRDebugger tabs** (editor and development builds, bottom-left triple tap): go to any level, complete or fail it,
  change the inventory. In the editor, **C** wins and **F** fails the level.
- **Build** (*GhostPalsSort → Build*): one-click iOS / Android release builds with fixed size and compression settings (see [Running, building, testing](#running-building-testing)).

---

## Running, building, testing

1. Open with **Unity 6000.3.16f1**. Press Play in any scene: play always boots through `Boot` and loads `Game`.
2. **Build:** *GhostPalsSort → Build → iOS Xcode Project* or *Android APK* (output in `Builds/`), or from the command
   line:

   ```
   <Unity> -batchmode -quit -projectPath . -executeMethod GhostPalsSort.Editor.Build.PlayerBuilder.BuildIosXcodeProject
   <Unity> -batchmode -quit -projectPath . -executeMethod GhostPalsSort.Editor.Build.PlayerBuilder.BuildAndroidApk
   ```

   **What a build does** (`Editor/Build/PlayerBuilder.cs`, the same settings for every build):

   | Step | Setting |
   |---|---|
   | Scenes | The enabled scenes from Build Settings, `Boot` first |
   | Scripting | IL2CPP, code generation *Optimize Size*, C++ compiler *Release* |
   | Size | Managed stripping *Low* (VContainer builds objects through reflection), engine code stripping on |
   | Compression | Player data LZ4HC; textures ASTC (iOS default in Player Settings, Android set by the builder); sprites packed in ASTC atlases |
   | iOS | `IosRefreshRatePostprocessor` adds `CADisableMinimumFrameDurationOnPhone`, so ProMotion iPhones run at 120 Hz; automatic signing; version from Player Settings (1.0.0) |
   | Android | ARM64 APK, named with the version |
   | Runtime | `DisplayFrameRate` targets the display's refresh rate at boot; DOTween capacity pre-sized |

   The result is logged with the build time and errors; the Xcode project in `Builds/iOS` is then archived and signed in Xcode.

3. **Tests:** *Window → General → Test Runner → EditMode → Run All*, or
   `<Unity> -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml`.

Stack: VContainer, MessagePipe, UniTask, DOTween, TextMeshPro, New Input System, SRDebugger.

---

## Further reading

- [`ARCHITECTURE.md`](ARCHITECTURE.md): layers, tap flow, level state machine, composed tubes, how to add an obstacle.
- [`README.pdf`](README.pdf): this page as a printable PDF.
- [`docs/LEVELS.md`](docs/LEVELS.md): generated level report and difficulty curve.
- [`docs/GDD.md`](docs/GDD.md): game design document with its version history.
- [`docs/TDD.md`](docs/TDD.md): technical design document with its version history.
