# Ghost Pal Sort — Technical Design Document
**Version:** 1.33
**Date:** 2026-12-08
**Based on:** GDD v1.7
**Status:** Complete — Ready for Workflow Planning

> **v1.1 (2026-11-29):** Tube behavior moved from `TubeKind` branches into composed rule strategies (`IAccessRule`, `ILockRule`, `ISupplyRule`; see §8.2). Pals stay plain color data (`Pal` struct + `PalCatalog`).
>
> **v1.2 (2026-12-01):** The capsule placeholder is replaced by the ghost model `Assets/Art/Pals/Ghost/Ghost.fbx` (static mesh, one material slot; see §8.11).
>
> **v1.3 (2026-12-01):** Level editor reworked into a roster desk: roster / not-in-roster list, brush row with an eraser, Mystery as a tick box in the ghost's states, phone frame from the runtime board fit (`BoardLayout.FitBoard`, shared with `BoardFitter`), separate ghost and tube states, ghost-shaped Pals on the board (§8.17).
>
> **v1.4 (2026-12-03):** Final art: `Tube.png` as one 9-sliced sprite drawn in front of the Pals (§8.12, §13), rigged `Ghost.fbx` with Idle/Hover/Land clips and a shared eyes material (§8.11). Decorative **shelves**: `LevelDefinition.m_Shelves` → `LevelData.Shelves` → `IBoardReader` → pooled `ShelfView`, in the board fit and the level editor (§8.1, §8.10, §8.14, §8.17).
>
> **v1.5 (2026-12-04):**
> - `MoveExecutor.RevealSameColorBelow` reveals the hidden same-color run under a revealed top (moves, cover-open top reveal and `LevelBuilder.RevealTops`), one `PalRevealedMessage` per Pal.
> - `GameSession.Start(level, index, boostersUnlocked)` + `BoosterState.Reset(unlocked)` lock Undo/Extra; `BoosterStateChangedMessage.Unlocked` hides the HUD buttons. `LevelFlowController` asks `LevelSequence.AreBoostersUnlocked(index)` (`m_BoosterUnlockLevel` = 5, 1-based).
> - Motion: `Lift` goes to `TubeView.GetLiftLocalPosition(slot, MotionConfig.SelectLift)` and stays grounded (behind the glass). `Travel(pal, source, target, slot, order)` uses `PalMotion.SetRoute(cruise, exitRim, enterRim)`: rise to `max(rims) + TravelClearance`, cross, drop, by arc length; airborne z only above the rims. `BoardMirror.ReverseTopKeepingIds` makes the group's top Pal land first in the lowest free slot. `TravelDuration` 0.42.
> - View angle: `PalView/Visual` is rotated −15° on X (the ghost is seen slightly from above). The camera stays orthographic at identity: a tilted ortho camera would shift Pals on screen whenever their z changes (glass front/back) and break the plane-based fit and hit tests.
>
> **v1.6 (2026-12-07):** Second art drop + giver arch (GDD v1.3).
> - **Giver:** still `TubeKind.Giver` + `GiverQueue` in Logic (no rule change): it is now always 1 visible slot, capacity 1. `LevelValidator` requires exactly 1 slot; `LevelGiverMigration` (Editor, since removed) converted old multi-slot givers. `TubeView` draws a giver as the `PalGiver` arch (§8.12); `BoardLayout.GiverBounds` is used for fit and hit rects (§8.14). The door and checkmark are gone. *(v1.31: 1–4 visible slots again, see the v1.31 note.)*
> - **Labels / cover / cap:** `ColorLabelVisual` (tinted `Label_White` sprite in front of the gold base) replaces the color symbol on Color tubes; `CoverVisual` uses a sliced `CoveredTube` sprite + a label; `TubeCapVisual` drops a `TubeCap` sprite on lock (§8.12).
> - **Mystery look:** `ToonCube` shader copied from bus-lane-sort (question-mark pattern + wipe); `Pal_Hidden` material; `RevealMaterialPool` animates `_QuestionIntensity` on pooled clones for the wipe (§8.11, §13).
> - **Art:** high-res `Tube.png` / `Shelf.png` re-imported (new borders/PPU, `BoardLayoutConfig` re-measured); `BackgroundView` with `Background-2.png` (§13).

>
> **v1.7 (2026-12-07):** Idle rest (GDD v1.4) is done in the Animator, with no per-Pal `Update`: `Idle` → (exit time 1) → `IdleRest` (static 1 s clip of the idle's first frame, speed multiplier parameter `RestSpeed`) → (exit time 1) → `Idle`. `PalView.PlayState(Idle)` sets `RestSpeed` = 1 / random(`IdleRestMin`, `IdleRestMax`) and starts either in `Idle` at a random phase or in `IdleRest` at a random time (§8.11).
>
> **v1.8 (2026-12-07):** Play a level that is not in the roster (pattern from bus-lane-sort's `PlayLevelPin`): the editor pins the level **asset path** in EditorPrefs; `LevelOverride.TryGetAsset` (App, `#if UNITY_EDITOR`, loads the `LevelDefinition` with `AssetDatabase`) lets `LevelFlowController.Start` play it (§8.9, §8.17). (v1.9: `EditorPrefsLevelStartOverride` replaces `LevelOverride`; the pinned level is a `PinnedLevel`, §8.18.4.)
>
> **v1.9 (2026-12-07):** Code-quality refactor (GDD v1.6), behavior-preserving except the listed bug fixes. SOLID splits of the large classes, a view-side tube shape **Strategy**, a Pal reveal **State** pattern, a level-flow state machine in the style of the Wave template's `GameState` + `GameStateCoordinator`, Null Object event sink, event-driven screen changes (no per-frame polling), legacy art code removed, App and editor logic under test. Full design in §8.18; §7.5, §8.9 and §15 updated.
>
> **v1.10 (2026-12-08):** UI art drop, level difficulty tiers and a Settings popup (sound / haptics), from GDD v1.7 (§8.19).
>
> **v1.11 (2026-12-08):** Board fit HUD bands are fractions of the safe-area **width** (`HudTopBandToWidth` 0.37, `HudBottomBandToWidth` 0.39, migrated with `[FormerlySerializedAs]`), because the HUD canvas matches width: the bands stay a fixed share of the HUD on every aspect ratio, so tall phones get a bigger board. `ScreenWatcher` also publishes when the HUD canvas size changes (Device Simulator settles the render target after `Screen`). Levels 17 and 18 re-laid out from three rows to two (§8.19.3a).
>
> **v1.12 (2026-12-08):** Popup system after the Wave template: popups are prefabs in a `PopupCatalog`, created on first show through VContainer and stacked by `PopupService`; `PopupPresenter` opens them from flow messages. No popup is placed in the Game scene (§8.20).
> **v1.13 (2026-12-08):** Safe-area fractions are normalized by the size the camera (`BoardFitter`) or the root canvas (`SafeAreaFitter`) renders to, not `Screen.width/height` (`SafeAreaMath.Normalize`, clamped to 0..1). In the Device Simulator `Screen` can report another view's size while `Screen.safeArea` and the render target follow the device, which pushed the HUD outside its canvas and shifted the board.
> **v1.14 (2026-12-08):** `TubeView.prefab` keeps only the glass body and `PalAnchor`. Cover, giver arch, color label, cap and reserve badge are separate prefabs, taken from `TubePartPools` only for the tubes that need them and returned on despawn (§8.21).
> **v1.15 (2026-12-08):** Editor: a "Scenes" dropdown on the main toolbar next to Play opens any scene enabled in Build Settings (`Editor/Tools/SceneSwitcherToolbar`).
> **v1.16 (2026-12-08):** HUD sits closer to the screen edges (badge centre 140 below the safe top, `BoosterRow` 175 above the safe bottom) and the board-fit bands shrink to `HudTopBandToWidth` 0.22 / `HudBottomBandToWidth` 0.275 (visible HUD art + ~25 canvas units). Height-bound boards grow about 22% (Level 2 on 9:19.5: scale 0.97 → 1.18); width-bound boards are unchanged.
> **v1.17 (2026-12-08):** Pal travel is a slower, smooth arc that passes in front of other tubes, with a grow-then-shrink scale, and a pooled soft dust trail follows each travelling Pal; the selection sparkle uses the same soft dust texture instead of untextured squares (§8.22).
> **v1.18 (2026-12-08):** Travel is speed-based: duration = arc length / `TravelSpeed` (9 board units/s), clamped to `TravelMinDuration` 0.4 – `TravelMaxDuration` 0.85 s. `TravelDuration` is renamed `StepOutDuration` (`[FormerlySerializedAs]`, back to 0.42 s; only the giver step-out uses it). The trail now copies the selection sparkle (small warm dots, the sparkle's colour fade, shrinking over life) instead of large dust puffs, and its transform is reset to unit scale on attach and on detach: detaching with world position kept had baked the Pal's scale (up to ~250×) into a pooled trail, which made later trails huge (§8.22.2).
>
> **v1.19 (2026-12-08):** `PopupView` is merged into the `Popup` base class. It was a separate component on the same GameObject only because it predates `Popup` (v1.12 wrapped it to keep the prefab references). `Popup` now owns the show / hide tweens, the `CanvasGroup` + `Content` references, the durations and the `UiIdleMotion` list (`[RequireComponent(typeof(CanvasGroup))]`); the three popup prefabs were migrated (values copied, the old component removed). Base `OnDisable` is `protected virtual` (kills the tween, applies the hidden state); popups that override it call `base.OnDisable()`.
>
> **v1.20 (2026-12-08):** `Pal_Hidden` `_QuestionContinuousSize` 2.4 -> 1.44 (question marks 40% smaller); the pooled reveal clones copy it.
>
> **v1.21 (2026-12-08):** The Mystery shader is trimmed to what `Pal_Hidden` uses and renamed `GhostPalsSort/ToonGhost` (`Art/Shaders/ToonGhost/`, shader GUID kept): base color + HSV-derived shadow / light, ramp, received shadow, bottom gradient, fixed custom light, flat outline, camera-plane question pattern with the bottom-up wipe. Removed: LUT colors (and `T_ColorLut_001`), color texture, ice crack, glass, glass shell, normal map, AO, length gradient, side shade, ambient, edge highlight, outline options (inside, radial, depth bias, colour from LUT, smoothed normals), the per-UV question tiling, the unused `T_QuestionMarkMap_001` and the custom inspector. No shader keywords remain (one variant); `_QuestionIntensity` moved into the material cbuffer; `_QuestionContinuousSize` is now `_QuestionSize` (1.44). `Pal_Hidden` was cleaned of the stale properties. Same look.
>
> **v1.22 (2026-12-08):** Reveal drops the Animator `Reveal` state (the placeholder clip, started at a random normalized time, then an Idle restart, made the Pal jump). `PalMotionDirector.Reveal` now inserts `DOPunchScale(BaseScale * RevealPunch, RevealDuration, vibrato 4, elasticity 0)` on the Pal transform beside the wipe; the Animator is not touched and `OnRevealDone` only restores `BaseScale`. New `MotionConfig.RevealPunch` (0.12). `PalVisualState.Reveal` and its hash are removed; the controller's unused `Reveal` state stays.
>
> **v1.23 (2026-12-08):** The reveal wipe is removed. The tinted `Pal_Hidden` clone was shaded by `ToonGhost`, not like the Pal's own material, so mid-wipe the Pal looked washed out and then popped. `PalMotionDirector.Reveal` now calls `PalView.Apply(color, false)` (instant material swap) and runs the punch; deleted `PalRevealingState`, `RevealMaterialPool` (+ tests), `PalView.PlayRevealWipe` / `FastForwardWipe`, `IPalLookState.FastForward`, `MotionConfig.RevealWipeDuration`, `BoardLayoutConfig.RevealPoolSize`, `PalViewSettings.Catalog`; `PalLook.Configure` takes only the material sets. `ToonGhost` drops `_QuestionIntensity`, the wipe parameters and the wipe box (the pattern is always full).
>
> **v1.24 (2026-12-08):** v1.23 is reverted and the wipe fixed instead. Its two faults: `ShowWipeClone` put the clone on the eye slot too (the face vanished), and the uncovered part was toon-shaded in `DisplayTint` while the final material is Simple Lit (washed out, then a pop). Now the clone takes only the body slot (eyes keep the color set's eye material); `ToonGhost` gains `_RevealColor` (set from the color material's own `_BaseColor`) and lights the uncovered part with URP `UniversalFragmentBlinnPhong` (diffuse, main light + shadows + SH, like Simple Lit without specular), so the swap at the end is invisible; the outline width scales with `_QuestionIntensity`. `Pal_Hidden` `_QuestionWipeAngle` 180 (top to bottom). `PalLook.Configure` takes only the material sets; `PalViewSettings.Catalog` removed.
>
> **v1.25 (2026-12-08):** Lock cap seat, size and motion. The `Tube` sprite's top border is a ~0.13-unit clear band, so a cap based on `RimTopLocalY` floated above the glass: `TubeCapVisual.Place` now gets `RimTopLocalY - CapSeatDepth` (new `BoardLayoutConfig.CapSeatDepth` 0.17) and `CapWidthRatio` is 0.85 (was 1.05). `Play(delay)` is a sequence on the cap root (pivot = cap base): fall from `CapDropHeight` (40% of `CapDropDuration`, `InQuad`) stretched by half of `CapLandSquash`, squash to `1 ± CapLandSquash` (12%), `OutElastic` back to 1; `LandTime` exposes the impact time. `TubeView.PlayCap` then runs `PlaySquish(delay + LandTime)` on the tube root (pivot = base): X `1 + 0.6·TubeSquish`, Y `1 − TubeSquish`, then `OutElastic` back over `TubeSquishDuration`; glass, cap and the Pals under `PalAnchor` deform together. Killed (scale reset) on despawn. New `MotionConfig.CapLandSquash` 0.25, `TubeSquish` 0.06, `TubeSquishDuration` 0.45. Debug shortcuts: a `Debug` action map in `GameControls` (`Win` = `<Keyboard>/c`, `Fail` = `<Keyboard>/f`), enabled by `InputView` only under `UNITY_EDITOR || DEVELOPMENT_BUILD`, where it takes `ILevelDebugNavigation` through a second `[Inject]` method. `ILevelDebugNavigation` gains `ForceWin` (publishes `MovesRestoredMessage` first in fail grace, then `LevelWonMessage` while playing, so the usual win presentation, popup and save follow) and `ForceFail` (enters `FailGrace` and publishes `LevelFailedMessage`); both do nothing once the level is over. `FailTimerSystem` also cancels its timer on `LevelFailedMessage`.
>
> **v1.26 (2026-12-08):** The cap no longer hangs above the tube during its delay: a Sequence's `OnStart` fires before `SetDelay`, so the cap showed for the whole completion stagger. `Play` now builds `AppendInterval(delay)` → `AppendCallback(show)` → fall, and the fall is shorter: `CapDropHeight` 0.35 (was 1) and 25% of `CapDropDuration` (was 40%), so the cap pops in just above the rim and lands at once.
>
> **v1.27 (2026-12-08):** Per-color Pal faces (§8.23). The 11 artist FBXs share `Ghost.fbx`'s body, rig, weights and clips; only the 192 face vertices differ. They live in `Art/Pals/Source/` as import-only sources (no animation, materials or avatar); the editor tool `PalFaceMeshBuilder` (menu `GhostPalsSort/Art/Build Pal Face Meshes`) writes `Art/Pals/Faces/PalFace_<Color>.asset`: submeshes ordered body 0 / eyes 1 (three files had them swapped), body wound outward, vertices aligned to `Ghost.fbx`'s body and bindposes so the shared prefab rig drives every face. `PalCatalog.ColorVisual` gains `Mesh` and an optional `EyesMaterial` (new `Pal_EyesLight` on Black, Purple, Brown); the catalog gains `NeutralMesh` (`Ghost.fbx`). `PalMaterialSets` exposes `GetMesh(color)` / `NeutralMesh`; `PalLook` assigns `SkinnedMeshRenderer.sharedMesh` only when it changes (Hidden → neutral, Revealing/Revealed → the color's face, `Clear` → neutral). Body colors move to the artist's (sRGB of the FBX diffuse; dimmed = `0.55 × lerp(c, max(c), 0.4)`, the rule of every existing dimmed material). `PalColor.Brown = 11` appended and added to `PalColors.Playable`. One prefab, Animator and clip set; draw calls unchanged (2 per Pal); 11 meshes ≈ 25 KB each.
>
> **v1.28 (2026-12-08):** Per-color face fix. The artist's bodies are `Ghost.fbx`'s body turned half a turn about the vertical axis (x and z negated), not mirrored in depth: each vertex's skin weights already name the bone on the side the turn brings it to. A depth mirror tied the left arm and tail vertices to the right bones and spiked the clips. `PalFaceMeshBuilder` now turns a back-facing source with `PalFaceMeshMath.RotateHalfTurn` (winding and tangent handedness kept). After every body vertex sits on Ghost's vertex, its dominant bone matches Ghost's (197 of 197 on all 11 faces). The tool unloads each mesh it rewrites, because an in-place rewrite left stale skinning data in the editor and the body stopped rendering until a restart.
>
> **v1.29 (2026-12-08):** SRDebugger (StompyRobot, `Assets/Plugins/StompyRobot`, its own asmdefs dropped by `DISABLE_SRDEBUGGER`) is the in-game debug panel. Its trigger is a triple tap in the bottom-left corner, shown in the editor and development builds only (`TriggerEnableModes.DevelopmentBuildsOnly`), and it opens on the Options tab. `App/Flow/LevelDebugOptions` (an entry point under `UNITY_EDITOR || DEVELOPMENT_BUILD`, App references `StompyRobot.SRDebugger`) is listed as an option container while the game scope lives. Its Level group holds a Target Level field (1-based, clamped to the sequence, follows `LevelStartedMessage`), a read-only Current Level, and Go To Target Level / Complete Level / Fail Level buttons. All three go through `ILevelDebugNavigation` (`Load`, `ForceWin`, `ForceFail`), the same path as the C / F keys.
>
> **v1.30 (2026-12-08):** Asset trim. I deleted the 26 materials no asset, scene or script references: `Cover_<Color>` ×10, `Tube_Color_<Color>` ×10, `Tube_Glass`, `Tube_Base`, `Giver`, `Giver_Check`, `Pal_Mystery`, `Sparkle`. Tubes, covers, the giver and FX draw with sprites and their own materials, so §8's older shared-material lists naming them are history. `GhostPalsSort/ToonGhost` loses what did nothing at `Pal_Hidden`'s values: Bottom Gradient (strength 0), Received Shadow Strength and the main-light shadow variants (URP main light shadows are off), Light Band (1, a no-op multiplier), and the ShadowCaster, DepthOnly and DepthNormals passes (no shadows, no depth texture, no depth priming). It keeps the lit and outline passes and 30 properties. A before/after capture of the same frame is pixel-identical on every Pal.
>
> **v1.31 (2026-12-08):** Tall Pal Giver (GDD v1.20, 5.7.3). The logic is unchanged: `GiverQueue` already refills up to `Capacity` once the giver empties, and `GiverArchShape.SlotLocalPosition` stacks slots at `GiverSlotY + slot × SlotHeight`. What changes:
> - `LevelValidator`: giver visible slots 1–4 (`k_MaxGiverSlots` 4, public like the other limits), capacity = visible slots as before.
> - `TubeCapacityRules`: giver max = `LevelValidator.k_MaxGiverSlots`. `TubeInspector`'s capacity slider shows for givers as "Visible ghosts" (1–4); `ApplyCapacity` keeps capacity = visible slots, and a tube switched to a giver starts at 1.
> - `BoardLayout`: `k_GiverAspect` = 1530 / 1052, the current `PalGiver.png`. `GiverHeight(slots, metrics) = GiverWidth × k_GiverAspect + (slots − 1) × SlotHeight`; `GiverBounds(position, slots, metrics)` uses it, and `GiverArchShape.RimTopLocalY` / `BoundsRect` pass the capacity. Board fit, the hit rect and the editor's canvas geometry follow.
> - `GiverVisual.PlaceArch(width, height, backZ)`: the arch `SpriteRenderer` draws `Sliced`. The importer border is bottom 484 px and top 1003 px, so only the pillars stretch, and the pivot stays bottom-centre. Uniform scale = width / sprite width, `size` = (sprite width, height / scale). The counter hangs from the top (`height − oneSlotHeight × (1 − CounterHeightFraction)`), so it stays on the top block however tall the arch is.
> - The level editor's `BoardPainter.DrawArch` draws the arch three-sliced to the same height (base, stretched pillars, top block) with every slot.
> - `BoardLayoutConfig.GiverWidthRatio` goes from 1.15 to 1.35 (the arch read narrow).
> - No data migration: every level keeps 1 visible slot.
>
> **v1.32 (2026-12-08):** Per-tube capacity (GDD v1.21). `AnyColorLock` / `BoundColorLock` already lock a tube that is full of one color at its own `Capacity`, and the solver never reads a level-wide capacity, so move rules, the solver and the hasher are unchanged.
> - **Data:** `LevelDefinition.m_TargetCapacity` keeps its serialized name; nothing is migrated and old assets keep their value. Its C# meaning becomes the Extra tube capacity: property `ExtraTubeCapacity`, tooltip and editor label "Extra tube capacity". `LevelData.TargetCapacity` → `ExtraTubeCapacity`, `BoardModel.TargetCapacity` → `ExtraTubeCapacity`; `LevelBuilder`'s extra reserve uses it.
> - **`LevelValidator`:**
>   - `k_MaxTargetCapacity` 11 (min stays 4). The `TargetCapacityMismatch` check is dropped; the enum member stays and is no longer emitted.
>   - `ExtraTubeCapacity` must be 4–11 (new appended `ValidationIssueKind.ExtraTubeCapacityOutOfRange`).
>   - The color check pairs totals with targets. A bound color's total must equal its Color tube's capacity. Every other color's total must take one unbound target of exactly that capacity, matched by counting colors and unbound targets per capacity value with `stackalloc`/arrays and no LINQ. Each color that finds no tube is reported as `ColorTotalMismatch`, naming the capacities it could take.
>   - Target count ≥ color count is unchanged.
> - **Editor:**
>   - `TubeInspector` shows the capacity slider for targets too (4–11, `SetCapacity`, one Undo group).
>   - `LevelHeaderPanel`'s slider becomes "Extra tube capacity". `LevelEditCommands.SetTargetCapacity` → `SetExtraTubeCapacity` sets only the field; it no longer resizes every target.
>   - `TubeCapacityRules`: a new target, or a tube switched to a target, starts at the Extra tube capacity.
>   - The Extra-spot marker and `RuntimeFrame` use the Extra tube capacity.
>   - `BrushPanel` shows each color's count. `ColorTally.Needed` goes; the validator reports colors that pair with no tube.
> - **Tests:** validator pairing (4/6/6 targets with 4/6/6 colors pass, 4/6/6 with 6/6/6 fail, a bound color's total vs its own tube, more targets than colors pass, 11 accepted, 12 rejected, extra capacity range); `LevelBuilder` extra reserve capacity; editor capacity rules. Every shipped level still validates and solves.
>
> **v1.60 (2026-12-08):** `Canvas_Debug` and `DebugLevelNav` removed from `Game.unity` and the Game scope; `LevelDebugOptions` (SRDebugger) and the editor C / F keys remain the debug level navigation; `StripDebugCanvas` goes too. `PlayerBuilder` sets Android textures to ASTC (iOS default ASTC in Player Settings) next to the LZ4HC build compression.

> **v1.59 (2026-12-08):** Onboarding chain, level rewards, roster loop (§8.23).

> **v1.58 (2026-12-08):** `PalCatalog.ColorVisual.LabelSprite` (one 256 px sprite per color in `Art/Tubes/Labels/`, packed in `BoardAtlas`, one page) replaces tinting `Label_White` with `DisplayTint`; `ColorLabelVisual.Show(Sprite)` swaps the sprite and draws it white (alpha only for fades). Same shared atlas material, so no extra draw calls. `DisplayTint` stays for the level editor swatches. README: Shaders section (ToonGhost) and a Level Editor screenshot.

> **v1.57 (2026-12-08):** `Art/Icon/AppIcon.png` (1024², from the logo) and `Art/UI/Popups/Ghost_Happy.png` replaced in place (same GUIDs); `docs/media/logo.png` heads the README.

> **v1.56 (2026-12-08):** Release `v1.0.0`: bundle version 1.0.0, iOS automatic signing with the personal team, release build settings written by `PlayerBuilder` (IL2CPP, managed stripping Low). The CI job is skipped until the repository variable `UNITY_CI_ENABLED` is `true` and the Unity secrets are set.

> **v1.55 (2026-12-08):** Showcase tooling: `LevelReportWriter` (*GhostPalsSort → Levels → Write Level Report*, Editor) + pure `LevelReportFormatter` write `docs/LEVELS.md` (validator + solver per roster level, `Solver.DefaultMaxStates`, mermaid difficulty curves; no timings in the file). `ZeroAllocationTests` (Logic.Tests) assert `Is.Not.AllocatingGCMemory()` on Tap, lift + move, `IsValidTarget`, `GetTopGroup`, `HasAnyMove`, `CanLock`. `LevelDataFactory.FromRows` (Tests.Support). `.github/workflows/tests.yml` runs EditMode tests with game-ci (secrets `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`). `README.pdf` is a printable copy of the README.

> **v1.54 (2026-12-08):** Release tooling and frame pacing: `GhostPalsSort.Editor.Build.PlayerBuilder` (*GhostPalsSort → Build → iOS Xcode Project / Android APK*, also via `-executeMethod`, output in `Builds/`); `DisplayFrameRate` (App, at boot) sets the target frame rate to the display's highest refresh rate, and an iOS post-build step enables above-60 fps on ProMotion iPhones; `TweenBootstrap` pre-sizes DOTween's tween capacity. Root `README.md` and `ARCHITECTURE.md` describe the project for readers.

> **v1.53 (2026-12-08):** `IFlightCeiling` (Presentation/Layout, implemented by `BoardFitter`: safe-area top minus `HudTopBandToWidth` × safe width, in world units) is passed to `PalMotionDirector` via `BoardView`. `Travel` caps the arc apex at the ceiling (in the target anchor's space) minus `MotionConfig.ArcCeilingMargin` (0.4), floored at the higher rim + `ArcMouthClearance` (`TravelRoute.ClampApex`).

> **v1.52 (2026-12-08):** The travel tween ease is `OutSine` (was `InOutCubic`): no ease-in, a gentle ease-out.

> **v1.51 (2026-12-08):** `PalView.PlayState` cross-fades (`Animator.CrossFade`, `MotionConfig.StateBlendSeconds` 0.15 s converted to the current state's normalized length, random normalized start kept; 0 falls back to `Play`). `PalPlaceholder.controller` Idle ⇄ IdleRest transitions blend 0.15 s (fixed) instead of 0.

> **v1.50 (2026-12-08):** `Art/UI/Tutorial/Checkmark.png` and `Cross.png` replaced in place (same GUIDs) with brighter art from other studio projects (voxel-blast purchase success and fail icons, a matching glossy pair).

> **v1.49 (2026-12-08):** `Dust.mat` `_BaseMap` is `Art/FX/DustPuff.png` (256 px cloud puff, cropped from another project's dust atlas; importer copied from `Dust.png`, which stays for revert).

> **v1.48 (2026-12-08):** Travel tuning: `MotionConfig` TravelSpeed 4.5 (was 6), TravelMin/MaxDuration 0.55 / 1.1 (were 0.4 / 0.85), ArcRimClearance 0.9 (was 0.35), ArcHeightPerUnit 0.2 (was 0.1); the travel tween ease is `InOutCubic` (was `InOutSine`).

> **v1.47 (2026-12-08):** Tutorial (levels 1–2), modeled on bus-lane-sort's `Play/Tutorial` (director + overlay), kept lean.
> - **Config:** `TutorialConfig` SO (`Data/Config/TutorialConfig.asset`; also `MessageDropBelowBoard`, 200 canvas units under the lowest tube): per level number, a list of steps `{ Kind (TapTube / ValidityMarks), TubeIndex, Message }`. Level 1: TapTube 0 "Tap the left tube to pick up the Pals", TapTube 1 "Tap the right tube to drop them in". Level 2: ValidityMarks "Only move Pals onto the same color".
> - **Logic:** `TutorialProgress` (pure): current step, advance on the right event (TapTube step 0 done on GroupLifted from that tube, step 1 on PalsMoved into that tube; a GroupDropped while holding goes back to the lift step), `AllowsTap(tubeId)` for restricted steps. `ITapFilter` (Logic/Session): `bool Allows(int tubeId)`; `InputView` asks it before `IGameSession.Tap` (default allow-all).
> - **Presentation:** `TutorialDirector` (pure; `TutorialMessageBridge` forwards LevelStarted, GroupLifted, GroupDropped, PalsMoved, LevelWon) drives `TutorialOverlayView` (own canvas or HUD canvas child; RectTransform; TMP Fredoka message under the board; hand `Image` with a DOTween press loop — scale + small dip, like bus-lane-sort `TutorialOverlayView`; ✓/✗ `Image`s pooled, placed above tube rims via world→screen). Validity from `MoveRules` through `IBoardReader`/session (no logic in the view). The overlay canvas sorts under the popups (they cover it) and clears on win. Marks sit `m_MarkLift` 80 above the rims.
> - **Art:** `Art/UI/Tutorial/Hand.png` (from bus-lane-sort `T_Booster_Finger_Small_GUI.png`), `Checkmark.png`, `Cross.png` (UI atlas).
> - **Tests:** progress steps and tap filter; validity marks per tube for a lifted group; no tutorial on other levels.

> **v1.46 (2026-12-08):** `ReserveBadgeVisual`, its part prefab and pool are removed. `ExtraTubeShelf.TryPlan` (Presentation/Layout, pure) places a width-1 shelf with its top 0.25 above the extra tube's base, skipped when a level shelf at that height (±0.1) covers the tube's x; `BoardSpawner` rents it with the reserve tube and `BoardFitter` includes it in the refit bounds (`BoardLayout.k_MaxShelfSlots` = `k_MaxShelves` + 1). `HudView`: when `Unlocked && !CanExtraTube` the Extra count label hides and the disabled sprite swaps to `Add_Used.png` (passive art without the badge circle).

> **v1.45 (2026-12-08):** `TravelRoute.Arc` is a three-part path, evaluated by arc length: a straight climb from the start to `exitRim + mouthClearance`, the Bezier arc between the two mouth points (apex fit unchanged), and a straight drop from `enterRim + mouthClearance` to the slot. `MotionConfig.ArcMouthClearance` (0.35, about the Pal's body below its pivot, 0.32) feeds it; `PalMotionDirector` lifts the apex to at least the mouth height. In-air flags use the exit rim on the climb and first half of the curve, the enter rim after.

> **v1.44 (2026-12-08):** `LevelSequence` holds 100 levels (`Data/Levels/Level_*.asset` and `Data/Levels/Flow/Level_011`–`100`); `ItemMilestoneConfig` rows move to MysteryPal 9, CoveredTube 19, PalGiver 31, ColorTube 53. `LevelSequenceTests` checks at least 15 levels (no upper bound).

> **v1.43 (2026-12-08):** `SelectionFxView.m_DropBelowPal` (0.3, tube-local units) lowers each sparkle emitter from the Pal's lift position to its feet (the Pal mesh reaches about -0.32 below its pivot). The sparkle pool prewarms 5 clones (was 11); a larger group rents the rest once on first need and keeps them.

> **v1.42 (2026-12-08):** Booster inventory, modeled on the wave-template inventory, kept lean (no silent inventory, no time-based items, no coins, no sync hooks).
> - **Logic:** `InventoryItemType` (Logic/Services, persisted, append-only: `Undo = 0`, `ExtraTube = 1`); `IInventoryService` (`int GetAmount(type)`, `void Add(type, amount)`, `bool TrySpend(type, amount)`, `void Set(type, amount)`). `GameSession` takes `IInventoryService` (ctor): `Undo()` requires history and `TrySpend(Undo,1)`; `UseExtraTube()` requires unlocked, unused this level and `TrySpend(ExtraTube,1)`; spend only when the action really applies. `BoosterStateChangedMessage` carries stock (`undoCount` = Undo stock, `extraTubesLeft` = Extra stock) plus `canUndo`/`canExtraTube` (history non-empty / not used this level — not stock). New `IGameSession.RefreshBoosters()` re-emits booster state (used when stock changes outside a move).
> - **Config:** `InventoryItemInfo` SO (type, display name, icon, start amount) + `InventoryItemCatalog` SO (`Data/Config/Inventory/`), start amounts Undo 5, Extra 3.
> - **App:** `PlayerPrefsInventoryService` (JSON via `JsonUtility`, one key; each catalog item without a saved entry is granted its start amount, so items added later reach existing players; a corrupt save counts as empty), registered in `RootLifetimeScope` together with `RegisterMessagePipe` and the `InventoryChangedMessage` broker. It publishes `InventoryChangedMessage` (type, amount; `Logic/Events`) through `IPublisher` (a null publisher is allowed for tools and tests). A Game-scope `BoosterStockRefresher` subscribes via `ISubscriber<InventoryChangedMessage>` (disposed on dispose) and calls `IGameSession.RefreshBoosters()`. SRDebugger `InventoryDebugOptions` (category Inventory: Undo/Extra amount fields, +5 buttons, Reset to start amounts), same pattern as `LevelDebugOptions`, also subscribes.
> - **Presentation:** `HudView` badges show stock (0 shown as "0"), passive art keyed off `canUndo`/`canExtraTube` only, badge stays visible after unlock.
> - **Editor:** `InventoryEditorWindow` ("Inventory Editor", menu *GhostPalsSort/Inventory Editor*): lists catalog items with saved amount, edit/set/add, reset to start, clear save. Outside play mode it edits the PlayerPrefs save; in play mode it goes through the live `IInventoryService` (resolved from the root `LifetimeScope`) so the HUD updates.
> - **Tests:** service spend/add/save round trip and first-launch grant; GameSession: undo/extra spend one, no spend at 0 stock or when the action is not possible; booster message carries stock.

> **v1.41 (2026-12-08):** `UnlockMilestone` gains `m_Description` (TextArea); `NewItemUnlockedPopup.m_DescriptionLabel` (TMP, Fredoka, auto-size 28–46, wraps) sits between the name (anchor y 0.315) and "Tap to continue", same size (54) and color as "Tap to continue", no auto-size. The milestone asset is now `Data/Config/ItemMilestoneConfig.asset` (renamed, same GUID).

> **v1.40 (2026-12-08):** New Item Unlocked popup.
> - **Config:** `UnlockMilestoneConfig` SO (Config, `Data/Config/UnlockMilestones.asset`): rows of `{ string Id, int LevelNumber (1-based, as shown in the HUD), Sprite Image, Color ImageTint, string DisplayName }`. Rows: MysteryPal 5, ColorTube 8 (Label_White tinted Red), CoveredTube 11, PalGiver 14. Editor `OnValidate` warns on duplicate ids or levels.
> - **Seen state:** `IUnlockSeenStore` (Logic/Services) with `bool IsSeen(string id)` / `MarkSeen(string id)`; App `PlayerPrefsUnlockSeenStore` (one key per id), registered in `RootLifetimeScope` next to the save service.
> - **Trigger:** `PopupPresenter.OnLevelStarted` closes all popups as before, then looks up the row for the started level (level index → level number), and if it is not seen, marks it seen and shows `NewItemUnlockedPopup` with that row (`Show<T>` then `Setup(row)` or a small payload setter). Restart and replays do not show it again.
> - **Popup:** `NewItemUnlockedPopup : Popup` (Presentation/Ui/Popups), prefab `Prefabs/UI/NewItemUnlockedPopup.prefab` built from `LevelCompletePopup.prefab`'s layout (backdrop, flare, title image = `Art/UI/Popups/NewItemUnlocked.png`), middle `Image` (preserve aspect) + TMP name (Fredoka), bottom TMP "Tap to continue" (Fredoka) instead of the button; a full-screen transparent `Button` closes it. While open it blocks board input (`InputBlockReason.Unlock`, appended), unblocked on close. `PopupInfo` asset `NewItemUnlockedPopupInfo` added to `PopupCatalog`.
> - **Art:** `Art/UI/Popups/NewItemUnlocked.png`, `Art/UI/Popups/HiddenPalIcon.png` (from the designer); Color Tube uses `Art/Tubes/Label_White.png`, Covered `Art/Tubes/CoveredTube.png`, Giver `Art/Tubes/PalGiver.png`, as UI sprites (atlas if they are in one).
> - **Tests:** config lookup by level, seen store gating (shown once, restart does not reshow), presenter shows nothing for levels without a row.

> **v1.39 (2026-12-08):** `MotionConfig.asset`: `m_LockedSinkDepth` 0.15 → 0. `PalMotionDirector.Complete` keeps its staggered sleep sequence (sleep lead-in, darken), now with no downward travel.

> **v1.38 (2026-12-08):** `BoardLayoutConfig.asset`: `m_GiverWidthRatio` 1.35 → 1.65 and `m_GiverSlotY` 0.5 → 0.585, so the Pal still stands the same distance above the arch's bottom plate, which grows with the arch.

> **v1.37 (2026-12-08):** `ComponentPool<T>` is a plain stack instead of a `UnityEngine.Pool.ObjectPool<T>` wrapper: `new ComponentPool<T>(prefab, parent, prewarmCount)`, an explicit `Prewarm()`, `Rent()` / `Return()` (was `Get` / `Release`). A dry pool instantiates one more with an editor warning and keeps it afterwards (no max size, so nothing is destroyed on return); a null return is ignored, and a double return throws in the editor. `IPoolable` hooks, `CountActive`/`CountInactive` and `Dispose` stay. `GiverVisual` sizes its counter to the arch's top plate (`PalGiver.png` x 255–800, y 165–580 of 1052×1530: center 0.243 of one slot's height below the top, box 80% of the plate) and the `GiverPart.prefab` counter uses `Fredoka-SemiBold SDF` with auto-size.

> **v1.36 (2026-12-08):** `SelectionFxView` uses `m_Sparkle` as a template: a `ComponentPool<ParticleSystem>` prewarms 11 clones once (the largest group), `ShowAt` plays one at each lifted slot's lift position, `Hide` stops emitting so they fade out. `Outline.shader` (the `SelectedOutline` Render Objects override) now draws a dark outer outline like `Pal_Hidden`'s: color `(0.13, 0.07, 0.2)`, width 0.6 in screen units, pushed out on screen radially from the Pal's object origin (the colored face meshes have split normals, so a normal push broke the hull into strokes), `Cull Off`, and pushed `_OutlineDepthPush` (0.15) away from the camera so the hull hides behind the body and shows only outside the silhouette.

> **v1.35 (2026-12-08):** Label placement. `BoardLayoutConfig` gets `LabelWidthRatio` (0.9 × tube width) and `LabelRibbonBaseFraction` (ribbon top at 0.55 × base height), carried by `TubeViewSettings`; `TubeView` places the Color tube label with them instead of tube width at the base top. `CoverPart.prefab`'s `CoverVisual.m_LabelWidthRatio` is 1.02 (was 0.8), so the ribbon spans the cloth. `ColorLabelVisual` centers on the ribbon (`m_RibbonCenterXFraction` 0.52; the art's ribbon sits 15 px right of the sprite center) and drops the glow: no halo (the `Glow` child is always hidden), no dimming, no tween. `SetGlow`/`SetPulse`, `TubeView.SetColorGlow`, `BoardView.RefreshGlow` and `MotionConfig.LabelGlowScale`/`LabelGlowPulseDuration` are removed; `Show(tint)` only tints. `LoadingScreen.png` is replaced in place (same GUID and aspect, imported at max 2048).

> **v1.34 (2026-12-08):** Shelf width. `Shelf.png` gets a left/right 9-slice border and `ShelfView` draws it Sliced: uniform scale for the natural height, `size.x` stretched by the shelf's width factor (1–4, 1 = `TubeWidth × ShelfWidthRatio`). `LevelDefinition` keeps `m_Shelves` and adds a parallel `m_ShelfWidths` (missing or short = 1); `ShelfData.Width`, `IBoardLayout.GetShelfWidth`, `BoardLayout.ShelfBounds` and the fitter follow it. Editor: `ShelfInspector` width slider → `LevelEditCommands.SetShelfWidth` (named Undo; add/remove keep both lists in step); `BoardPainter` draws the shelf three-sliced; a new shelf is placed at the top right of `RuntimeFrame.HudTop`.

> **v1.33 (2026-12-08):** Placeable-rest lock (GDD v1.22). This supersedes v1.32's one-to-one pairing.
> - **Rule:** a full one-color tube whose lock rule accepts the color locks at once (one tube, one `TubeLockedMessage`, as before) if `remaining = ColorTotal(color) − Pals of that color in locked tubes − this tube's count` is 0, or equals the sum of the capacities of some subset of other unlocked target tubes whose lock rule accepts the color (new `ILockRule.Accepts`; their contents are ignored; covered tubes count, since a cover is temporary; Pals in reserves and giver queues count as remaining). Otherwise the tube stays usable. `LockedColorCount` goes up when a color's remaining reaches 0, so `IsSolved` is unchanged. Covers open on any lock of their color, as before.
> - **Model:** `BoardModel` gets per-color totals from `LevelBuilder` (contents, Mystery Pals and giver queues), shared by `Clone`/`CopyStateFrom`. Locked Pals per color are counted from the locked tubes on each query, so nothing can drift.
> - **Placement test:** zero-alloc subset sum over a `ulong` bitset of reachable sums (`reach |= reach << capacity` per candidate tube). The validator keeps color totals ≤ 63.
> - **Call sites:** `MoveRules.CanLock` / `MoveExecutor.TryLock` and `MoveOrdering`'s lock heuristic use it, with the hypothetical count for `WouldLockWith`. One move still locks at most its destination.
> - **`LevelValidator`:** (also: a color total over 63 is `ColorTotalTooLarge = 14`, appended; the exact cover lives in `Logic/Validation/ColorPlacement.cs`)
>   - A bound color's total must equal its Color tube's capacity.
>   - Every other color's total must be the sum of the capacities of a set of unbound targets, with no target shared between colors. This is a small backtracking exact-cover over the targets: largest totals first, targets sorted, at most 11 colors and a few dozen tubes. It runs in the editor and tests only.
>   - A color that cannot be placed is reported as `ColorTotalMismatch`. Target count ≥ color count is dropped, because a color can now take several tubes; the cover check is unchanged.
> - **Giver:** `LevelValidator.k_MaxGiverSlots` is 6 (was 4).
> - **Lock trap (intended, GDD 5.5):** the check ignores other colors' needs, so one lock can strand another color; a test pins it. `LockTrapCheck` (validator) finds first-lock traps: a target that could lock for a color while the full `ColorPlacement` then fails. It reports them in `ValidationReport.Warnings` (`LockTrap = 15`, appended); `IsValid` reads only `Issues`, so warnings never block saving or fail shipped-level tests. `ValidationPanel` lists them in yellow.
> - **Tests:** with 6 yellows and targets 4 and 6, a full 4-tube does not lock. With 10 yellows, the 4-tube locks first (the color is not done yet) and the 6-tube later (the color is done once). A yellow in a reserve does not change the check. A bound color still locks only in its Color tube. A clone keeps the totals. Validator: 10 = 4 + 6 accepted, 4/6/6 with 10/6 accepted, 4/6/6 with 6/6/6 rejected, a bound color, giver slots 6 accepted and 7 rejected. The solver solves a level whose color fills two tubes. Every shipped level still validates and solves.

---

## 1. Architecture Overview

```
┌──────────────────────── Boot scene: RootLifetimeScope ────────────────────────┐
│ Config SOs · SaveService · AudioService · HapticsService · BootLoader         │
└───────────────────────────────────────┬───────────────────────────────────────┘
                                        │ parent scope
┌──────────────────────── Game scene: GameLifetimeScope ────────────────────────┐
│                                                                               │
│  Presentation (MonoBehaviours)          App (composition, flow)               │
│  InputView ─Tap(tubeId)──┐              LevelFlowController                   │
│  HudView ─Undo/Extra/Restart┐           FailTimerSystem (ITickable)           │
│  PopupViews ─Next/Restart─┐ │           MessagePipeGameEventSink              │
│                           ▼ ▼                    ▲                            │
│                ┌─────────── Logic (pure C#, noEngineReferences) ─────────┐    │
│                │ GameSession ─ SelectionMachine ─ MoveExecutor            │   │
│                │      │          UndoHistory ─ BoosterState ─ MoveFinder   │   │
│                │      └──► IGameEventSink (one call per domain event)     │   │
│                │ BoardModel/TubeModel/Pal · LevelData · Solver · Validator│   │
│                └──────────────────────────────────────────────────────────┘   │
│                         │ events → MessagePipe messages                       │
│                         ▼                                                     │
│  BoardView (mirror of tubes/Pal views) → PalMotionDirector (DOTween)          │
│  TubeView pool · PalView pool · FX pool · BoardFitter                         │
└───────────────────────────────────────────────────────────────────────────────┘
Editor: LevelEditorWindow → LevelDefinition SO; LevelValidator + Solver (Logic)
```

**Key decisions**

| Decision | Rationale |
|---|---|
| **Logic is instant; the view catches up.** A tap mutates the model synchronously and emits events. The view keeps its own mirror and animates toward it. | This is how the GDD's "taps during travel" requirement is met: input never waits for animation, and state can't desync because the view only replays events. Logic is 100% testable. |
| **Logic emits through `IGameEventSink`**, not MessagePipe directly. | Keeps the Logic asmdef engine-free and package-free. Tests use a recording sink. The App layer adapts the sink to MessagePipe publishers. |
| **Pal identity.** Every Pal has a stable `PalId` assigned at level build. | The view tracks which `PalView` is which across moves, undo and reveal, without guessing. |
| **Fast-forward** = every running Pal tween gets `timeScale = FastForwardMultiplier` when a new command arrives. A Pal that gets a new command mid-flight kills its tween and starts from its current pose. | Matches the GDD ("running animation completes quickly") and needs no queueing logic. |
| **One-shot domain events, not polling.** | Board state changes only on taps. Nothing in Logic runs per frame except the fail grace timer. |
| **Free tube positions + board fit.** Positions live in level data in board units; `BoardFitter` scales and centers the board root into the safe area. | Covers tall tubes, many tubes and the Extra tube refit with one code path. |
| **Per-color shared materials (not MaterialPropertyBlock).** | MPB breaks the URP SRP Batcher. 10 colors × {normal, dimmed} materials on one shader batch perfectly. |
| **Pals are color data; tubes are composed behavior.** A Pal is a struct (id, color, hidden). Each tube combines three stateless rule strategies: access, lock, supply. | All Pals obey identical rules, and only color differs, so a Pal class hierarchy would be empty. Tubes are where behavior differs, and obstacles combine (a covered color tube, a covered reserve). Composition avoids a subclass explosion and keeps `MoveRules` free of type switches. A new obstacle is a new rule class (Open/Closed). |

## 2. Technical Constraints & Standards

Binding: everything in `.claude/rules/*` (MVS, VContainer-only DI, MessagePipe-only messaging, UniTask-only async, zero-alloc hot paths, pools only, SO config, New Input System, TMP, `m_/s_/k_` naming, sealed by default, FormerlySerializedAs).

Project-specific additions:
- Unity **6000.3.16f1**, URP 17.3, iOS (portrait), namespace root `GhostPalsSort`.
- **DOTween** for all Pal/tube/UI motion. Tweens are created with recycling on, killed in `OnDisable`/on return to pool, and never left orphaned (see 7.6).
- `GhostPalsSort.Logic` has `noEngineReferences: true`. No `UnityEngine`, no MessagePipe, no VContainer attributes (VContainer resolves the public constructor by convention).
- Persisted enums (`PalColor`, `TubeKind`, `SfxId`) are **append-only** with explicit values.
- Hidden information (Mystery colors, giver queue, covered contents) exists in Logic only. The view receives it at reveal time, so no screen can leak it.

## 3. System Inventory

| System | Layer | One-liner |
|---|---|---|
| BoardModel / TubeModel / GiverFeed | Logic | Tubes, Pal stacks, obstacle state; a giver's queue lives in its `GiverFeed` |
| LevelBuilder + TubeRuleComposer | Logic | `LevelData` → fresh `BoardModel` with PalIds and composed tube rules |
| Tube rules (Access / Lock / Supply) | Logic | Stateless strategies that define per-tube behavior |
| MoveRules | Logic | Top group, valid target, partial-placement math; asks tube rules, never checks the kind |
| MoveExecutor | Logic | Applies a move and its consequences (reveal, lock, cover open, giver refill); `Revert` for undo |
| MysteryReveal | Logic | *(v1.9)* Reveal rules shared by the executor and the builder |
| SelectionMachine | Logic | Two-tap Waiting/Selected state machine |
| UndoHistory | Logic | Move records, irreversible-move cut |
| BoosterState | Logic | Extra-tube-used flag; undo availability |
| MoveAvailabilityTracker | Logic | *(v1.9)* Reports NoMoves / MovesRestored only on change |
| MoveFinder | Logic | "Any valid move?" check |
| GameSession | Logic | Facade: Tap / Undo / UseExtraTube / Start; emits events |
| BoardReader | Logic | *(v1.9)* Stable masked read view (`IBoardReader` = `IBoardLayout` + `IBoardState`) over the current board |
| LevelFlowStateMachine | Logic | *(v1.9)* Level lifecycle states with a guarded transition table; drives `LevelFlowController` |
| FailTimer | Logic | 2 s grace countdown, cancellable |
| LevelProgression | Logic | Current index, advance with wrap |
| Solver | Logic | Solvability search for the editor and tests (*v1.9:* move ranking in `MoveOrdering`) |
| LevelValidator | Logic | Static level rules (counts, uniqueness, ranges) |
| Config SOs + LevelDataConverter | Config | Tuning (`MotionConfig`, `FlowConfig`, `InputConfig`, `BoardLayoutConfig`, `PalCatalog`, `AudioConfig`, `HapticsConfig`) and levels → pure `LevelData`; `OnValidate` warnings in the editor |
| LevelFlowController | App | Boot level, win/fail popups, next/restart |
| FailTimerSystem | App | Ticks FailTimer, publishes `LevelFailedMessage` |
| MessagePipeGameEventSink | App | `IGameEventSink` → MessagePipe publishers |
| SaveService | App | PlayerPrefs level index |
| AudioService / HapticsService | App | Pooled SFX; iOS haptics bridge; both honor `IGameSettings` (sound / haptics switches) |
| IGameSettings / PlayerPrefsGameSettings | Logic / App | Player sound and haptics switches, persisted in PlayerPrefs |
| InputView / InputGate | Presentation / Logic | Pointer tap → tube hit → session; block flags |
| BoardView | Presentation | Builds the board from pools; mirrors stacks; reacts to messages |
| PalView / PalMotionDirector | Presentation | Per-Pal animation states, DOTween sequences, fast-forward |
| TubeView | Presentation | Tube visuals per kind and obstacle; hit rect |
| BoardFitter / BoardLayout | Presentation | Bounds + safe-area fit, animated refit |
| HudView / PopupViews | Presentation | uGUI HUD, Level Complete, No Moves Left; (v1.12) `PopupService` + `PopupPresenter` create and open popups from a `PopupCatalog` (§8.20) |
| SelectionFxView | Presentation | Sparkle particle + outline layer swap |
| LevelEditorWindow | Editor | Drag-position level authoring, validation, solver, play |

## 4. Bootstrapping & Lifecycle

**Entry:** Build scene 0 = `Boot`. An editor-only `PlayModeStartSceneSetter` sets `EditorSceneManager.playModeStartScene = Boot`, so pressing Play in `Game` still boots properly.

**Init order**
1. `RootLifetimeScope` (Boot) registers Config SOs (instances; v1.9: throws `InvalidOperationException` naming the field when one is unassigned), `ISaveService`, `IAudioService` (pre-warms the AudioSource pool), `IHapticsService` (v1.9: `ConfiguredHapticsService` decorating the platform adapter). *(v1.9)* `TweenBootstrap` (Presentation entry point) initializes DOTween in `Initialize()`, which runs before any `Start`, so before the Game scene exists.
2. `BootLoader` (entry point) loads `Game` additively (`LoadSceneAsync(...).ToUniTask()`), sets it active, then unloads nothing (Boot persists). *(v1.10)* One frame later (the Game scope has started the first level) it calls `LoadingScreenView.Hide()`; the Boot overlay fades out (§8.19.3).
3. `GameLifetimeScope` (parent = Root) registers Logic, App systems, MessagePipe brokers and scene views.
4. Pools pre-warm in `BoardView.Awake` (Pals 110, Tubes 20, FX 4).
5. `LevelFlowController.Start()` reads the start request (v1.9: `ILevelStartOverride`, else the saved index via `LevelProgressService`) → `LevelDataConverter` → `GameSession.Start(levelData)` → `LevelStartedMessage` → `BoardView` builds the board → fit → intro tween.

**Update order:** No logic per frame. `FailTimerSystem.Tick` (VContainer `ITickable`) and DOTween's own update are the only per-frame work. `InputView.Update` reads nothing; taps come in through `performed` callbacks.

**Level change:** No scene reload. `BoardView` returns every Pal/Tube view to its pool (tweens killed), then rebuilds.

**Shutdown:** Scopes dispose Systems (MessagePipe subscriptions, CancellationTokenSources). Views kill tweens in `OnDisable`. `DOTween.KillAll()` runs in `TweenBootstrap.Dispose` on app quit (v1.9; was `BootLoader.Dispose`).

## 5. Assembly Definitions

| Assembly | References | Notes |
|---|---|---|
| `GhostPalsSort.Logic` | — | `noEngineReferences: true` |
| `GhostPalsSort.Config` | Logic | SOs, converter |
| `GhostPalsSort.Presentation` | Logic, Config, VContainer, MessagePipe, UniTask, DOTween.Modules*, Unity.InputSystem, Unity.TextMeshPro, UnityEngine.UI | Views only |
| `GhostPalsSort.App` | Logic, Config, Presentation, VContainer, MessagePipe, MessagePipe.VContainer, UniTask | Composition root, flow, services (v1.9: no DOTween reference) |
| `GhostPalsSort.Editor` | Logic, Config, Presentation (shared `BoardLayout` fit), App (play-level override) | Editor platform only |
| `GhostPalsSort.Logic.Tests` | Logic, Tests.Support, nunit | EditMode (internals via `InternalsVisibleTo`) |
| `GhostPalsSort.Config.Tests` | Config, Logic | EditMode (converter, validator and solver over real level assets) |
| `GhostPalsSort.Presentation.Tests` | Presentation, Config, Logic, Tests.Support | EditMode (layout/fit math, shapes, settle tracker, travel route, Pal look) |
| `GhostPalsSort.Tests.Support` | Logic, nunit | (v1.9) Editor platform; shared fakes: save, audio, haptics, recording sink, `LevelDataFactory` |
| `GhostPalsSort.App.Tests` | App, Config, Logic, Tests.Support, MessagePipe, VContainer | (v1.9) EditMode: flow, progress, catalog, fail timer, reactor, sink, haptics decorator, input blocker |
| `GhostPalsSort.Editor.Tests` | Editor, Presentation, App, Config, Logic | (v1.9) EditMode: editor tools, `EditorPrefsLevelStartOverride` |
| `GhostPalsSort.Tests.Tooling` | TestRunner (editor) | (v1.9) PlayMode run menu + `Temp/test-results.txt` writer |
| `GhostPalsSort.PlayMode.Tests` | Logic, Config, Presentation, App, VContainer, TMP, Unity.InputSystem | PlayMode smoke: board-idle waits, a tap through `InputView`, save assertion (v1.9: unused MessagePipe/UniTask/`UnityEditor.TestRunner` references dropped) |

\* DOTween ships without an asmdef. Create one via *Tools → Demigiant → DOTween Utility Panel → Create ASMDEF* (Setup step 13.1-1).

Direction: Presentation never references App. Interfaces the views call (`IGameSession`, `ILevelFlow`, `IInputGate`) live in Logic.

## 6. Folder Structure

```
Assets/
  Art/                    Pals/ (FBX, anims), Tubes/, FX/, Materials/, Shaders/, Fonts/ (Fredoka-SemiBold + SDF), Icon/ (AppIcon)
  Art/UI/                 Hud/, Boosters/, Settings/, Popups/ (packed in UIAtlas), Loading/ (not packed)
  Art/Atlases/            BoardAtlas.spriteatlasv2, UIAtlas.spriteatlasv2
  Audio/Sfx/
  Data/
    Config/               MotionConfig, FlowConfig, InputConfig, BoardLayoutConfig, PalCatalog, AudioConfig, HapticsConfig
    Levels/               Level_001.asset … ; LevelSequence.asset
  Input/                  GameControls.inputactions (+ generated GameControls.cs)
  Plugins/iOS/            GhostPalsHaptics.mm
  Prefabs/                Board/ (PalView, TubeView, TubeParts/, SelectionFx, LandPuff, RevealGlow, SleepFx), UI/ (LevelCompletePopup, NoMovesPopup, SettingsPopup)
  Scenes/                 Boot.unity, Game.unity
  Scripts/
    Logic/                Model/, Rules/ (Rules/Tube/ = access/lock/supply strategies), Session/, Undo/, Flow/, Solving/ *(v1.9: folder renamed to match the namespace)*, Validation/, Events/
    Config/               Levels/ (LevelDefinition, TubeDefinition, LevelSequence, LevelDataConverter)
    App/                  Scopes/, Flow/, Services/, Messages/
    Presentation/         Board/, Pal/, Tube/, Input/, Ui/, Fx/, Layout/
    Editor/               LevelEditor/, Tools/, Build/
  Tests/
    EditMode/Logic/  EditMode/Config/  EditMode/Presentation/  EditMode/App/  EditMode/Editor/
    PlayMode/  Support/ (shared fakes)  Tooling/Editor/ (PlayMode run menu)
```
Message structs live in `Scripts/Logic/Events/`, so both Presentation and App can use them without Presentation → App.

## 7. Core Infrastructure Systems

### 7.1 Event System (MessagePipe)
- **Producer:** `GameSession` → `IGameEventSink` → `MessagePipeGameEventSink` publishes `readonly struct` messages synchronously.
- **Messages** (Logic/Events):

| Message | Payload | Fired when |
|---|---|---|
| `LevelStartedMessage` | levelIndex, difficulty | Session started or restarted |
| `GroupLiftedMessage` | tubeId, count | 1st tap or switch |
| `GroupDroppedMessage` | tubeId, count | Deselect or before a switch |
| `PalsMovedMessage` | fromTube, toTube, movedCount, returnedCount, isUndo | A move or undo is applied |
| `PalRevealedMessage` | tubeId, palId, color | A Mystery reaches the top |
| `TubeLockedMessage` | tubeId, color | Lock |
| `CoverOpenedMessage` | tubeId | Cover lifted (contents now readable via `IBoardReader`) |
| `GiverRefilledMessage` | tubeId, count, remaining | Refill |
| `GiverClosedMessage` | tubeId | Giver empty |
| `ExtraTubeAddedMessage` | tubeId | Booster |
| `BoosterStateChangedMessage` | canUndo, canExtraTube, unlocked, undoCount, extraTubesLeft | After any change |
| `NoMovesMessage` / `MovesRestoredMessage` | — | Move check result changes |
| `LevelWonMessage` | levelIndex | Last color locked |
| `WinPresentationDoneMessage` | — | Last completion animation finished (from view) |
| `LevelFailedMessage` | levelIndex | Grace timer elapsed |
| `ScreenChangedMessage` | (none) | `ScreenWatcher` on a resolution, orientation or safe-area change → `SafeAreaFitter`, `BoardFitter`, `BackgroundView` (v1.9; replaces `InputBlockChangedMessage`, which had no subscriber) |

- Within one tap, events go out in causal order: lift/drop → moved → revealed → locked → cover opened → giver refilled → booster state → won / no-moves.
- Subscriptions: Systems dispose them in `Dispose`; views use `DisposableBag` disposed in `OnDestroy`.

### 7.2 Object Pool System
- `ComponentPool<T>` (Presentation, *v1.37: a plain stack*): built from a prefab, parent and prewarm count, filled by `Prewarm()`; `Rent()`/`Return()` do `SetActive` + reset hooks (`IPoolable.OnSpawn/OnDespawn`); a dry pool instantiates one more (editor warning) and keeps it.
- Pools: `PalView` 110 (10 colors × capacity 10 + slack), `TubeView` 20, tube parts (v1.14: cover 4, giver 4, label 6, cap 20, badge 4), `SelectionFx` 2, `LandPuff` 8, `RevealGlow` 4, `SleepFx` 4, `AudioSource` 8 (in AudioService).
- Despawn always kills DOTween tweens on the object first.

### 7.3 Configuration System (ScriptableObjects)
| SO | Holds |
|---|---|
| `MotionConfig` | Lift (`SelectLift`), travel arc (v1.17: `ArcRimClearance`, `ArcHeightPerUnit`, `ArcFrontZ`, `TravelPeakScale`, `TrailLinger`; `TravelClearance` removed), durations (lift, travel, return, land squash, sink, sleep lead-in, reveal, reveal wipe, cover lift, cap drop, label glow), stagger and completion stagger, `FastForwardMultiplier`, `LockedSinkDepth`, `StepOutStartScale`, `FloatRange` `IdleSpeed` and `IdleRest`, `IdleCycleSeconds`, label glow scale. Selection switch is always simultaneous (no setting) |
| `FlowConfig` | `FailGraceSeconds` (2.0), `PopupDelay`, `RefitDuration` (≤0.4) |
| `InputConfig` | `TouchMargin` |
| `BoardLayoutConfig` | SlotHeight, TubeWidth, TubeBaseHeight, TubeRimHeight, PalScale, HUD margin fractions (of safe-area height), MinBoardScale, SidePadding, depth (ShelfZ, TubeFrontZ, AirborneZ), giver/cap/cover art, Pal layers, `RevealPoolSize` (pooling) |
| `PalCatalog` | Per `PalColor` a `ColorVisual`: material, dimmed material, display tint; plus the eyes and Mystery (hidden) materials. `OnValidate` warns on duplicate colors and missing materials |
| `AudioConfig` | Source pool size; `SfxId` → clip(s), volume (default 1), pitch jitter. `OnValidate` warns on a duplicate `SfxId` |
| `HapticsConfig` | HapticsEnabled, per-event level (Land, Lock, Win, Fail) |
| `LevelDefinition` | Id, extra tube capacity (*v1.32: serialized `m_TargetCapacity`, read as `ExtraTubeCapacity`*), tubes (`TubeDefinition`: kind, capacity, position, bound color, cover color, contents with mystery flags, giver slots + queue), extra tube spot, shelves. `OnValidate` (editor, saved assets only) logs `LevelValidator` issues as a warning and never changes data |
| `LevelSequence` | Ordered `LevelDefinition` list; `Get` bounds-checked; booster unlock level |

`LevelDataConverter` maps `LevelDefinition` to an immutable `LevelData` record (positions as floats). Logic never sees SOs. `FloatRange` (`[Serializable]` struct, `Clamped(floor)` called from `OnValidate`) keeps min ≤ max for idle speed and rest.

### 7.4 DI (VContainer)
- **Root:** Config SO instances (`MotionConfig`, `FlowConfig`, `InputConfig`, `BoardLayoutConfig`, `PalCatalog`, `AudioConfig`, `HapticsConfig`, `LevelSequence`; each consumer injects only the config it needs: `FailTimerSystem` / `BoardFitter` / `PopupPresenter` (v1.12; was `LevelCompletePopup`) → `FlowConfig`, `InputView` → `InputConfig`, `BoardView` / `BoardSpawner` / `PalMotionDirector` / the view settings → `MotionConfig`), `ISaveService`, `IAudioService`, `IHapticsService` *(v1.9: `ConfiguredHapticsService` wrapping `IosHapticsService` / `NullHapticsService`)*, `TweenBootstrap` and `BootLoader` (entry points), *(v1.10)* `IGameSettings` and the Boot scene's `LoadingScreenView` (component in hierarchy).
- **Game:** *(v1.9)* `GameSession` (as `IGameSession`; its `Board` reader is registered as `IBoardReader` / `IBoardLayout` / `IBoardState`), `InputGate` (`IInputGate`), `MessagePipeGameEventSink` (`IGameEventSink`), `LevelSequenceCatalog` (`ILevelCatalog`), `LevelProgressService`, `ILevelStartOverride` (`EditorPrefsLevelStartOverride` under `UNITY_EDITOR`, else `NoLevelStartOverride`), `LevelFlowController` (entry point, `ILevelFlow`; also `ILevelDebugNavigation` in the editor and development builds), `PopupInputBlocker`, `FailTimerSystem` and `SfxHapticsReactor` (entry points; all subscribe in `Initialize()`), MessagePipe brokers, and scene components (`BoardView`, `BoardFitter`, `ScreenWatcher`, `InputView`, `HudView`). *(v1.12)* The three popups are no longer scene components: the serialized `PopupCatalog` (instance), `PopupRoot` (component in hierarchy), `PopupService` (`IPopupService`) and `PopupPresenter` (entry point) replace them (§8.20).
- Constructor injection for plain C#; `[Inject] Construct(...)` for MonoBehaviours.

### 7.5 State Machines
*(v1.9)* Two styles, picked by size:
- **Enum + guarded transition table** (Wave template style: one owner, illegal transitions are ignored and reported as `false`, the state is queryable):
  - `LevelFlowStateMachine` (Logic/Flow, pure, tested): Loading / Playing / FailGrace / FailPopup / WinPresenting / WinPopup (§8.18.4).
  - `SelectionMachine`: Waiting / Selected(tubeId); the selected tube id is the state (`IsSelecting => SelectedTube != k_NoTube`).
- **State objects (GoF State)** where each state owns behavior on enter/exit:
  - Pal reveal look: `PalHiddenState` → `PalRevealingState` → `PalRevealedState` (§8.18.2).
- Animator-driven, not code FSMs: `PalVisualState` (Idle / Lift / Travel / Land / Complete / Locked) is an Animator state choice in `PalView.PlayState`; the giver arch is Open / Closed via `GiverVisual.SetClosed`.

### 7.6 Motion (DOTween)
- `DOTween.Init(recycleAllByDefault: true, useSafeMode: false)` + `SetTweensCapacity(400, 100)` at Boot, from `TweenBootstrap` (Presentation, v1.9).
- `PalMotionDirector` (Presentation) owns the active Pal sequences in a pre-sized list. On every incoming board command, it applies `timeScale = FastForwardMultiplier` to all active Pal sequences; each sequence resets its own timeScale to 1 when it is created.
- Tween callbacks use cached delegates or the target overloads (no per-move lambda captures on hot paths where avoidable). The motion count per move is small (≤10 Pals), so a few allocations per tap are accepted. The **per-frame** path is allocation-free.

## 8. Gameplay Systems

### 8.1 Board Model & Level Build
- **Model:** `BoardModel` (internal) holds `TubeModel[]` (grows by one for the Extra tube; capacity pre-sized to `tubes + 1`), `ColorCount`, `LockedColorCount`, `IsSolved`, `HasBoundTubeFor(color)`. *(v1.9: `ExtraTubeUsed` moved to `BoosterState`; state changes go through `AddLockedColor()`, and on `TubeModel` through `Uncover()`, `Close()`, `MarkLocked()`, `RevealAt(slot)`.)*
- `TubeModel` is **data + three rule references**:
  - Data: Id, Kind (Target/Reserve/Giver; used for visuals and level validation only), Capacity, BoundColor (or None), CoverColor (or None), IsCovered, IsLocked, IsClosed, `Pal[]` stack + count. A giver also carries a `GiverFeed` (queue, head index, closed flag; null for other tubes); its capacity is its slot count. Positions and shelves are not on the model: `BoardReader` reads them from the `LevelData` it is attached to (the extra tube sits at the level's extra spot).
  - Behavior: `Access` (`IAccessRule`), `Lock` (`ILockRule`), `Supply` (`ISupplyRule`). See §8.2.
- `Pal` (struct): PalId, Color, IsHidden. **There is no Pal class hierarchy.** Every Pal follows the same rules, and color is the only difference. Mystery is the `IsHidden` flag. Per-color visuals come from `PalCatalog` (color → mesh, materials, symbol), so a new character is a catalog entry, not code. A future Pal-level obstacle (e.g. frozen) would be a `PalModifier` flag read by the rules, not a subclass.
- **LevelBuilder:** assigns PalIds, copies stacks, composes each tube's rules through `TubeRuleComposer`, fills giver visible slots from the queue head, and reveals top Mystery Pals (GDD 5.7.1).
- **Shelves (v1.4):** `LevelData.Shelves` (`IReadOnlyList<ShelfData>`, `ShelfData` = readonly struct X, Y in board units: middle of the shelf's top edge) is an `init` property defaulting to empty, so existing `LevelData` constructor calls are unchanged. `LevelBuilder` hands the list to `BoardModel` (kept as a reference; `BoardModel.Clone` shares it, the solver never reads it). Shelves are decoration: no rule, validator or solver reads them.
- `IBoardReader` gives the view read-only access: tube count, kind, capacity, `GetPal(tube, slot)`, IsLocked, IsCovered, BoundColor, CoverColor, giver remaining, `ShelfCount`, `GetShelfX(i)`, `GetShelfY(i)` (v1.4). Hidden Pals and covered contents read as `PalColor.Hidden`. *(v1.9: implemented by `BoardReader`; split into `IBoardLayout` + `IBoardState`; `TargetCapacity` and `GetVisibleSlots` removed.)*

### 8.2 Tube Rules (composition) & MoveRules

Tube behavior varies along three independent axes, and obstacles combine across them. Each axis is one small strategy interface. Implementations are **stateless singletons**: parameters such as the bound or cover color live in `TubeModel` data. This means solver clones copy only data, and rules never allocate.

| Axis | Interface (intent) | Implementations |
|---|---|---|
| Access | `IAccessRule`: can this tube be selected? can it receive Pals? does a lock of color X open it? | `OpenAccess`; `CoveredAccess` (closed until `CoverColor` locks; opening flips `IsCovered`) |
| Lock | `ILockRule`: can this tube lock now? | `AnyColorLock` (full, one color, and that color has no Color tube); `BoundColorLock` (full of `BoundColor`); `NeverLock` (reserve, giver, extra tube) |
| Supply | `ISupplyRule`: free slots for placing; can it be an empty target? what happens when its top is taken? | `StaticStack` (normal stack; empty → valid empty target); `GiverQueue` (free = visible free slots; never an empty target; visible empty → refill or close) |

**Composition (`TubeRuleComposer`, from `TubeData`):**

| Tube | Access | Lock | Supply |
|---|---|---|---|
| Target | Open | AnyColor | StaticStack |
| Color tube | Open | BoundColor | StaticStack |
| Reserve / Extra tube | Open | Never | StaticStack |
| Pal Giver | Open | Never | GiverQueue |
| Covered + any of the above | **Covered** | (same as base) | (same as base) |

**MoveRules** (pure static) asks the rules and never checks `Kind`:
```
TopGroup(tube): if locked or !tube.Access.CanSelect(tube) or empty → none
  color = top.Color (top is never hidden)
  n = contiguous from top with same color and !hidden
IsValidTarget(src, dst, color):
  dst != src && !dst.locked && dst.Access.CanReceive(dst)
  dst.empty → dst.Supply.CanBeEmptyTarget(dst)
  else dst.top.color == color && dst.Supply.FreeSlots(dst) > 0
MoveCount(groupSize, dst) = min(groupSize, dst.Supply.FreeSlots(dst))
CanLock(tube, board) = !tube.locked && tube.Lock.CanLock(tube, board)
```
**Adding an obstacle:** a new rule class plus one composer row. `MoveRules`, `MoveExecutor` and `GameSession` stay unchanged (Open/Closed). The one accepted exception so far: `MoveExecutor` reveals the hidden top of a tube right after its cover opens, because the "top is never hidden" invariant is enforced there. Each rule is unit-tested in isolation, and the composer table gets one test per row.

### 8.3 MoveExecutor
```
Apply(src, dst):
  group = TopGroup(src); k = MoveCount(group.n, dst)
  pop k from src top, push onto dst        (top Pals of the group go)
  record = {src, dst, k}
  irreversible = false
  if src.top exists && src.top.hidden → reveal (record.revealedPalId; reveal stays even after undo)
  if CanLock(dst, board) → reveal every hidden Pal in dst (emit PalRevealed each), lock, LockedColorCount++, irreversible = true
      for each tube t: if t.Access.TryOpen(t, lockedColor) → emit CoverOpened, irreversible = true
                       then if t.top is hidden → reveal it, emit PalRevealed(t)
  supply = src.Supply.OnTopTaken(src)        (StaticStack: None; GiverQueue: Refilled(n) | Closed | None)
      Refilled → emit GiverRefilled, irreversible = true (Pals arrive revealed)
      Closed   → emit GiverClosed, irreversible = true (undo can't reopen a closed door)
  emit events in causal order; return record + irreversible
```
Edge: a revealed Pal is never hidden again. Giver refill Pals arrive revealed (unknown only before arrival).
*(v1.9)* Reveals go through `MysteryReveal.RevealTop` / `RevealAll` (also used by `LevelBuilder`); the lock and the cover opening are `TryLock` and `OpenCovers(board, color, sink)`; undo is `MoveExecutor.Revert(board, record, sink)`. The sink is never null (`NullGameEventSink.Instance` for the solver and builder).

### 8.4 SelectionMachine
```
Tap(tubeId or None):
  Waiting:
    tube has TopGroup → Selected(tube); emit Lifted
    else → nothing
  Selected(s):
    None / s / locked / covered → Waiting; emit Dropped(s)
    ValidTarget(s, t) → Executor.Apply(s,t); Waiting
    t has TopGroup → emit Dropped(s), Lifted(t); Selected(t)
    else (closed giver, or any other tube that is neither a valid target nor selectable) → Waiting; Dropped(s)
```

### 8.5 UndoHistory
- Stack of `MoveRecord {from, to, count}` (struct, pre-sized 256).
- `Undo`: pop the record, move `count` Pals from `to` top back to `from` (no lock/reveal side effects; target can't have locked because locking clears history). Emit `PalsMovedMessage(isUndo: true)`.
- `Clear()` on irreversible moves and on Start.
- If a group is selected, `GameSession.Undo` drops it first.

### 8.6 BoosterState & Extra Tube
- `UseExtraTube`: if !used (*v1.9: flag on `BoosterState`*) → append a Reserve `TubeModel(capacity = level.ExtraTubeCapacity)` (*v1.32*) at `level.ExtraTubeSpot`, set used, emit `ExtraTubeAdded`. History is not cleared. Selection is kept.
- View: spawn the TubeView at the spot, then `BoardFitter.Refit(animated)`. The input gate blocks for `RefitDuration`. A lifted group is parented under its tube's hover anchor, so it rides along.

### 8.7 MoveFinder & Fail
```
HasAnyMove(board): for each src with TopGroup g: for each dst: if ValidTarget(src,dst,g.color) return true
```
- `GameSession` runs it after Start, every move, undo and Extra tube. It emits `NoMoves` / `MovesRestored` only when the result changes.
- `FailTimer` (pure): `Begin(seconds)`, `Cancel()`, `Tick(dt) → elapsed?`. `FailTimerSystem` (App, ITickable) starts it on `NoMoves`, cancels it on `MovesRestored`, and publishes `LevelFailedMessage` when it elapses. Undo or Extra tube restores moves, which cancels it.
- Win takes priority. It is checked before the no-move check, so the last lock never triggers a fail.

### 8.8 GameSession (facade)
- API: `Start(LevelData, int levelIndex, bool boostersUnlocked)`, `Tap(int tubeId)` (−1 = outside), `Undo()`, `UseExtraTube()`, `Board`, `IsFinished`. *(v1.9)* `Board` returns one `BoardReader` that the session re-points at each new `BoardModel`, so views hold one stable reader across restarts. Every mutation ends in `AfterBoardChanged()` (booster refresh, then `MoveAvailabilityTracker`); `CanAct` guards Tap/Undo/Extra. Extra tubes are built by `LevelBuilder.CreateExtraTube`.
- `Start` resets move availability to "has moves" without an event, so `FailTimerSystem` also cancels on `LevelStartedMessage`.
- Composes the parts above, emits via `IGameEventSink`, and is the only mutator of `BoardModel`.
- Win: after a lock, `BoardModel.IsSolved` (`LockedColorCount == ColorCount`) → emit `LevelWon`. Later taps are ignored, and the session is marked finished.

### 8.9 LevelFlowController (App)
*(v1.9: split; see §8.18.4. The flow below is unchanged except that the current level only advances on Next, so Restart before Next replays the won level; the save timing is unchanged.)*
*(v1.9) Classes: `LevelFlowController` (orchestration + `LevelFlowStateMachine`; Playing is entered before `IGameSession.Start` because Start can publish NoMoves synchronously), `LevelSequenceCatalog`, `ILevelStartOverride` with `LevelStartRequest`, `ICurrentLevel` (`RosterLevel` / `PinnedLevel`), `LevelProgressService`, `PopupInputBlocker` (LevelWon -> WinPresenting; WinPresentationDone and LevelFailed -> Popup; LevelStarted unblocks both).*
```
Start: index = EditorOverride ?? Save.LevelIndex; Load(index)
Load(i): data = Converter(Sequence[i]); Session.Start(data)
On LevelWon → state WinPresenting (input gate blocks)
On WinPresentationDone → Save(next index), show Level Complete
Next() → Progression.Advance (wraps) → Load
On LevelFailed → show No Moves Left (gate blocks)
Restart() → Load(current)
```
Debug prev/next (in `UNITY_EDITOR || DEVELOPMENT_BUILD`) call `Load(i±1)`.

### 8.10 Board Presentation
- **BoardView** keeps a mirror `List<PalView>[]` per tube. On every message it updates the mirror immediately (same rules as logic: top `count` views move), then asks `PalMotionDirector` to animate.
- **Slot positions:** `TubeView.GetSlotLocalPosition(i)` and a lift anchor above the rim (`SelectLift`, staggered per index).
- **Sequencing per move:**
  - Lifted: Pals from the top down, each delayed by `index × StaggerDelay` → hover state (random phase).
  - Moved: the moved Pals travel in lift order (arc via `DOPath`/two-segment jump, `TravelDuration`, stagger). On land: squash, then idle (random phase) or completion if this move locked the tube. Returned Pals drop back to their source slots.
  - Reveal: scheduled on the landing callback of the last moved Pal (GDD: "when the last Pal above it lands").
  - Locked: completion animation on each Pal with `CompletionStagger`, then sink by `LockedSinkDepth`, swap to the dimmed material, sleep-idle at a random phase. Cover opening and win presentation wait for this.
  - Win: after the last tube's completion → publish `WinPresentationDone`.
- **Fast-forward:** the first board message of a frame (i.e. a new tap) → `PalMotionDirector.FastForwardAll()` before scheduling the new motions. Later messages from the same tap (moved → revealed → locked) don't fast-forward what that tap just started.
- **Reveal timing:** reveals wait until the tube has no departing or arriving Pals. If the revealed Pal is already moving (the player lifted it quickly), only its color/material is swapped and its current motion continues.
- **Hover order:** the top Pal of a lifted group hovers highest (lift order kept, no crossing paths).
- **Cover opening:** on `CoverOpened` the true colors of every Pal in the tube are applied at once (they are hidden behind the cloth), and only the cloth lift waits for running lock completions. Pals moved out of a just-opened tube therefore never keep the mystery look.
- **Shelves (v1.4):** on level build `BoardView` despawns old `ShelfView`s and spawns one per `IBoardReader` shelf from a `ComponentPool<ShelfView>` under `ShelvesRoot` (child of the board root, so shelves scale and move with the board fit). They never move after build.
- **Depth order (v1.4):** board-local z: shelves `+ShelfZ` (back) → Pals at rest `0` → tube sprite `−TubeFrontZ` (glass in front) → Pals that are lifted, hovering or traveling `−AirborneZ` (in front of every tube). `PalMotionDirector` sets the airborne z when a Pal leaves its slot and returns it to 0 on landing. Values live in `BoardLayoutConfig`.
- **Giver refill:** refilled Pals are spawned from the pool, take their ids/colors from the reader, and drop in from above; the counter shows the message's `Remaining`, then a checkmark when closed.
- **Giver (v1.6):** the next Pal steps out of the arch's opening instead of dropping from above (`GiverVisual.GetSpawnLocalPosition`: behind the arch, then a short move forward to slot 0 with Land). *(v1.9: the spawn point is `GiverArchShape.SpawnLocalPosition` = slot 0 at z `LayoutMetrics.GiverSpawnZ` (`GiverBackZ + GiverStepOutDepth`); the step-out starts at `StepOutStartScale`.)* On `GiverClosed` the counter hides; nothing else changes (empty arch).
- **Lock cap (v1.6):** on `TubeLocked` `BoardView` asks `TubeView.PlayCap(delay)`; the cap drop starts with the completion stagger and is not waited on by the win presentation.
- *(v1.9)* The sequencing state (pending departures/arrivals, locks, reveals, covers, win gate) lives in `BoardSettleTracker`; pools, material sets and spawning in `BoardSpawner`; the giver counter is updated only from `GiverRefilled` / `GiverClosed` (no refresh on `PalsMoved`). See §8.18.2.

### 8.11 PalView
- Components: `Animator` (shared controller; states Idle, Hover, Land, Sleep, SleepIdle, Reveal), `SkinnedMeshRenderer` (mesh/material swapped from `PalCatalog` on spawn), `MysteryVisual` child.
- `PlayState(hash)` → `animator.Play(hash, 0, Random.value)`; `animator.speed = MotionConfig.IdleSpeed.Random()`. Called on spawn, land, return and lock (GDD asynchrony rule).
- *(v1.9)* `PalView` is a thin facade: the material look (hidden / revealing / revealed, dimmed) is delegated to `PalLook` (State pattern, §8.18.2); tuning arrives once per level as `PalViewSettings` (catalog, material sets, idle ranges, `IdleCycleSeconds`, base scale, airborne z, `PalLayer` / `SelectedPalLayer` from `BoardLayoutConfig`). `PalId` has an internal setter; the color property is `PalColor`.
- Selection: sets the layer to `SelectedPal` (outline drawn by a URP Render Objects feature) and hover state; reverts on drop or land.
- Animator: `cullingMode = CullUpdateTransforms`; Optimize Game Objects on the FBX.
- Model (v1.4): `Assets/Art/Pals/Ghost/Ghost.fbx` (same GUID as v1.2), **rigged**: `Armature` + `SkinnedMeshRenderer` on mesh `Circle.006` with two material slots, body (slot 0) and eyes (slot 1). Generic rig, one Avatar from this FBX, Optimize Game Objects on, Read/Write off, imported materials off. The model child is placed (rotation/scale/offset) so the ghost fills the ~0.5-unit slot and faces the ortho camera.
- Materials: slot 0 = `Pal_<Color>` / `Pal_<Color>_Dimmed` / `Pal_Mystery`; slot 1 = shared `Pal_Eyes` (dark, from the FBX's `EyesDark`). `PalView` caches one `Material[2]` per (color, normal/dimmed) and Mystery at warm-up and assigns it with `sharedMaterials` (no per-call allocation, no MaterialPropertyBlock, no `.material`). The static `MeshFilter` path is removed from the prefab; `m_MeshFilter` stays serialized but unused.
- Clips: only `Armature|Idle..` → **Idle**, `Armature|Lift..` → **Hover**, `Armature|Land..` → **Land** are imported (clip list in the FBX importer, renamed, loop on Idle/Hover, Land non-looping). The other 13 takes are not imported. **Sleep, SleepIdle, Reveal** stay on the placeholder clips in `Assets/Art/Pals/Placeholder`, re-bound so their curves target the transform the Animator now sits on (they must not move bones). `PalAnimatorHashes` and the state names are unchanged.
- Prefab (v1.4, as built): `PalView` root (no Animator) → `Visual` (fit: scale 0.168, offset −model center × scale, so the ghost is ~0.5 units tall and centered on the pivot) → `Ghost` (FBX instance with the `Animator`, Avatar from the FBX, `CullUpdateTransforms`) → `Armature` + skinned `Circle.004`. `PalView.m_Animator` points at `Ghost`'s Animator. The placeholder clips animate the Animator root (path `""`), relative to `Visual`'s fit.
- **Mystery material (v1.6):** `Pal_Hidden` (shader `GhostPalsSort/ToonCube`, copied from bus-lane-sort with its `.hlsl` includes and editor GUI) replaces `Pal_Mystery` in `PalCatalog` (new field `m_HiddenMaterial`; `m_MysteryMaterial` stays serialized as fallback). Car textures off (`_UseColorTex`, `_UseNormalMap`, `_UseGlass` 0, no AO/glass mask), `_UseBaseColor` 1 with a light grey, question pattern on (`_QUESTION_ON`, `_QUESTION_CONTINUOUS`, `_QUESTION_WIPE`) with `T_QuestionMarkMap_001` and `T_ColorLut_001` copied in, outline pass on with a dark purple outline (as in `HiddenPal.png`), `_BoxCenter/_BoxExtents` set to the ghost mesh bounds so the wipe spans the body. Both slots (body and eyes) use it while hidden.
- **Reveal wipe (v1.6):** `RevealMaterialPool` (Presentation, plain class owned by `BoardView`, warmed at build: `BoardLayoutConfig.RevealPoolSize` = 8 clones of `Pal_Hidden` made once) hands out a clone; `PalView.PlayRevealWipe(color, duration)` sets the clone's `_BaseColor` to the catalog's tint for that color and tweens `_QuestionIntensity` 1→0 with `DOFloat`, then swaps to the normal `Pal_<Color>` set and returns the clone. Pool empty → instant swap (current behavior). Clones are reused, never created during play; no MaterialPropertyBlock. A Pal killed mid-wipe (fast-forward, despawn) completes the swap and returns its clone.
- **Idle rest (v1.7):** controller states `Idle` (FBX Idle clip) → `IdleRest` → `Idle`, both transitions exit time 1, duration 0, no conditions. `IdleRest` plays `Assets/Art/Pals/Placeholder/IdleRest.anim`, a 1 s clip holding every bone at the Idle clip's first frame (generated by an editor tool from the Idle clip, so a new Idle export only needs a regenerate), with Speed Multiplier = float parameter `RestSpeed`. `PalView.PlayState(Idle)`: `animator.SetFloat(RestSpeedHash, IdleRestTiming.RestSpeed(min, max, Random.value))`; with probability `IdleRestTiming.RestShare(min, max, IdleCycleSeconds)` it plays `IdleRest` at a random normalized time, otherwise `Idle` at a random phase (asynchrony rule). `IdleRestTiming` is a pure static helper in Presentation (EditMode-tested). `MotionConfig.IdleRest` 3..5 (0 = old continuous loop: `RestSpeed` large). No `Update`, no allocation.
- `Editor/Tools/SceneSwitcherToolbar` (v1.15): `MainToolbarDropdown` "Scenes" docked next to Play; lists the enabled Build Settings scenes, offers to save changes and opens the picked one (disabled in play mode).
- `Editor/Tools/GhostMeshPostprocessor` flips the body submesh (index 0) of `Ghost.fbx` on import: the FBX body is wound inward, so back-face culling hid it. Remove it when Art re-exports with outward normals.
- Tube sprite import: PPU 251/0.9 (tube = 0.9 units wide), borders bottom 137 px / top 45 px, so `TubeBaseHeight` = 0.491 and `TubeRimHeight` = 0.161 in `BoardLayoutConfig`. *(v1.6: the 796×2257 `Tube.png` is re-imported with PPU 796/0.9 and borders re-measured; `BaseHeight`/`RimHeight` are recomputed from them. Trim transparent margins first.)* Sprite packer mode = Sprite Atlas V2 (`BoardAtlas.spriteatlasv2`).

### 8.12 TubeView
- Body (v1.4): one `SpriteRenderer` (`m_BodySprite`), sprite `Tube` from `Tube.png`, `drawMode = Sliced` (bottom border = gold base, top border = rim, the glass column stretches). `Setup` sets `size = (TubeWidth, TubeHeight(capacity))`, pivot bottom-center, z = `−TubeFrontZ`. `LayoutMetrics.BaseHeight` / `RimHeight` / `TubeWidth` are set in `BoardLayoutConfig` to match the sprite's borders at its world scale, so slot positions sit inside the glass. The old placeholder `m_BodyBase/m_BodyMiddle/m_Rim` fields stay serialized (null-safe) but the prefab no longer uses them.
- Parts: body (height = capacity × SlotHeight + base + rim), reserve badge, color symbol (glows while `count(boundColor) > 0`), cover cloth (lift anim), giver door + TMP counter (world-space TMP, shared font material) + checkmark.
- Hit rect: body bounds + `TouchMargin` in board space. It is used by `TubeHitTester`; no physics colliders. *(v1.9: `GetBoardRect(margin)` = the tube's `ITubeShape.BoundsRect` ± margin.)*
- *(v1.9)* `Setup(tubeId, kind, capacity, boardPosition, in TubeViewSettings)` picks `TubeShapes.For(kind)` once; glass, cap and label are shown for `ITubeShape.Body == TubeBody.Glass`, the arch and counter for `TubeBody.Arch` (no `m_IsGiver`; the reserve badge is not geometry and still reads `kind == Reserve`). `TubeViewSettings` carries the metrics, z offsets, cloth overhang, cap width/drop, cover lift distance/duration and label glow pulse, so `TubeCapVisual.Place`, `CoverVisual.Place` and `ColorLabelVisual.SetPulse` get their tuning from config instead of prefab fields. `ConfigureObstacles(bound, coverColor, covered, catalog)`; `ColorLabelVisual.Show(tint, dimmable)` (the cover's label is not dimmable).
- **Giver arch (v1.6):** for `TubeKind.Giver`, `Setup` hides `m_BodySprite`, cap and label, and shows `GiverVisual`: one `SpriteRenderer` with `PalGiver` (Simple draw mode, fixed size `GiverWidth` = `TubeWidth × GiverWidthRatio`, aspect 949/1147, pivot bottom-center) at z = `+GiverBackZ` (behind the Pal, so the ghost stands in the opening), and the TMP counter on the top block. Slot 0 sits on the arch's bottom plate (`GiverSlotY` in `BoardLayoutConfig`). The door transform/tween and checkmark fields stay serialized (null-safe) but the prefab no longer uses them. Hit rect and fit use `BoardLayout.GiverBounds`. *(v1.31: Sliced draw mode, height `GiverHeight(capacity)` with aspect 1530/1052; see the v1.31 note.)*
- **Color label (v1.6):** `ColorLabelVisual` (new, replaces `ColorSymbolVisual` on the prefab; the old component was removed in v1.9): one `SpriteRenderer` with `Label_White`, `color` = `PalCatalog` tint of the bound color (vertex color, batches with the atlas), placed so the ribbon wraps the gold base, z = `−(TubeFrontZ + LabelFrontZ)` (in front of glass and Pals). Glow: a second sprite (soft additive halo) shown while `count(boundColor) > 0`, same rule as the old symbol.
- **Cover (v1.6):** `CoverVisual` gets a `SpriteRenderer m_ClothSprite` with `CoveredTube` (Sliced: top border = round top + gold ring, bottom border = wavy hem, the middle stretches), sized to the whole tube (`TubeHeight + ClothTopOverhang`), z in front of the glass; plus a `ColorLabelVisual` tinted to `CoverColor` hung on the cloth. Lift = move up + fade both sprites (`SpriteRenderer.color` alpha), then hide. The old mesh cloth fields stay null-safe.
- **Cap (v1.6):** `TubeCapVisual` (new): `SpriteRenderer` with `TubeCap`, width `TubeWidth × CapWidthRatio`; `Show(instant)` places it on `RimTopLocalY`, `Play(delay)` drops it from `CapDropHeight` with `Ease.OutBounce`; hidden on despawn/restart. *(v1.25: seated `CapSeatDepth` below the rim; stretch-fall, squash and elastic settle; the tube root squishes on impact.)*

### 8.13 Input
- `Assets/Input/GameControls.inputactions`: map `Gameplay` with `Tap` (Button: `<Pointer>/press`) and `Point` (Value Vector2: `<Pointer>/position`). The generated wrapper `GameControls` is written into `Assets/Scripts/Presentation/Input/` so it compiles inside the Presentation assembly. The tap position is read from `Pointer.current.position` (more reliable than `Point` on touch).
- `InputView` owns `GameControls`; enables in OnEnable, disables in OnDisable. On `Tap.performed`: if `IInputGate.IsBlocked` or the pointer is over UI (cached `PointerEventData` + `EventSystem.RaycastAll` into a pre-allocated list) → ignore. Else screen → world (cached camera) → `TubeHitTester.Hit(point)` → `IGameSession.Tap(id or −1)`. *(v1.9: board-local point → `ITubeHitTarget.HitTest(point, TouchMargin)` (implemented by `BoardView`, registered `.AsSelf().As<ITubeHitTarget>()`).)*
- Resolved on press (GDD 7.5) for responsiveness.
- UI uses `InputSystemUIInputModule`.

### 8.14 Board Fit
```
bounds = union over tubes of (position ± (width/2, 0..height+rim+hover))
safe = Screen.safeArea in world units minus HudTop/HudBottom margins
scale = min(safe.w / bounds.w, safe.h / bounds.h, 1 / MinBoardScale cap)
root.localScale = scale; root.position = safe.center − bounds.center × scale
Refit(animated): DOScale + DOMove on the root over RefitDuration
```
v1.4: `bounds` also includes every shelf rect (`BoardLayout.ShelfBounds(position, metrics, shelfWidthRatio)`: width `TubeWidth × ShelfWidthRatio` (366/251), height `width × 154/366`, hanging down from the position). `BoardLayout.BoardBounds` gets an overload taking shelf positions; `BoardFitter` and the editor's `RuntimeFrame` both use it.
v1.6: givers use `BoardLayout.GiverBounds(position, metrics)` (arch rect) instead of the tube rect in `BoardBounds`, `TubeHitTester` and `RuntimeFrame`.
*(v1.9)* One overload: `BoardBounds(positions, capacities, shapes, metrics, shelfPositions, shelfWidthRatio)` (spans; count = shortest of positions/capacities/shapes; no tubes → `Rect.zero`); each tube contributes `ITubeShape.BoundsRect` + `HoverHeadroom`. `TubeBounds` and the old overloads are gone. `BoardFitter` subscribes to `LevelStarted` (fit now), `ExtraTubeAdded` (animated refit, input blocked with `Refit`) and `ScreenChanged` itself, and `ComputeFit()` returns a `FitResult`.
Pure math in a static `BoardLayout` class (Presentation, EditMode-tested). Recomputed on load, on Extra tube and on safe-area or resolution change (checked on `OnRectTransformDimensionsChange` of a HUD helper; not polled).

### 8.15 Audio & Haptics
- `SfxHapticsReactor` (App entry point) subscribes to logic messages and plays lift/lock/reveal/cover/refill/win/fail through `IAudioService.Play(SfxId)` and `IHapticsService.Impact(level)`.
- Land SFX/haptic is timed by the animation, not by logic. `BoardView` calls `IAudioService.Play(Land)` and `IHapticsService.Impact(Light)` from the Pal landing callback, at most once per tube per 50 ms so a group landing doesn't stack sounds. *(v1.9: `PalLandFeedback` (Game scope singleton) owns the throttle and plays `HapticsConfig.Land`.)*
- `AudioService` (Root scope) builds its 8 pooled AudioSources once, on construction, under an "Audio" GameObject in the Boot scene. This is an accepted deviation from "no runtime GameObject creation": it happens once at boot, never during play, and Boot is never unloaded.
- *(v1.9)* `HapticsConfig.HapticsEnabled` is applied once by `ConfiguredHapticsService` (Decorator); the platform adapters stay dumb. `AudioService` pool size comes from `AudioConfig.SourcePoolSize` (default 8).
- *(v1.10)* `IGameSettings` (`SoundOn`, `HapticsOn`; `PlayerPrefsGameSettings`, default on, Root scope). `AudioService.Play` returns early while sound is off; `ConfiguredHapticsService` forwards only when `HapticsConfig.HapticsEnabled` and `HapticsOn` are both true.
- Haptics: `IosHapticsService` (`DllImport("__Internal")` into `GhostPalsHaptics.mm` → `UIImpactFeedbackGenerator`), compiled only under `UNITY_IOS && !UNITY_EDITOR`; `NullHapticsService` otherwise.

### 8.16 Solver & Validator (Logic, used by the editor and tests)
- **Validator (v1.33):** per-color totals (contents + mystery + giver queues) ≤ 63; a bound color's total == its Color tube's capacity; every other color's total is an exact cover by distinct unbound target capacities (`ColorPlacement`); unique bound colors; cover colors exist in level; reserve capacity 1–3; giver slots 1–6; target capacities 4–11 (each tube its own); extra tube capacity 4–11; extra tube spot set.
- **Solver:** greedy DFS (explicit stack, board copy per depth) over true state with a visited `HashSet<ulong>` (64-bit hash of a canonical encoding; interchangeable plain tubes are sorted to fold symmetric states). Move pruning: skip moving a whole single-color tube into an empty equivalent tube unless it would fill (and lock) the destination; skip the exact inverse of the previous move only when that move had no side effects (no reveal, lock, cover open or refill). Move counts are DFS path lengths (a rough difficulty signal, not the shortest solution). A level whose tubes start already sorted is reported Unsolvable, matching the game (tubes lock only through moves). Heuristic order: moves that lock > moves that reveal/open/refill > moves onto same color > moves into empty tubes. *(v1.9: `MoveOrdering` asks `ILockRule.WouldLockWith` and `ISupplyRule.ReactsToEmptying`; tube equivalence for relabel pruning and hash folding compares rule objects, never `TubeKind`; the search is `Solve` → `Search` → `TryExpand` + `IsPlainMove`; visited states are 64-bit hashes, the collision risk is documented in `Solver`.)* Budget: `maxStates` (default 2,000,000). Result: Solvable(moves list) / Unsolvable / Unknown(budget).
- The editor runs it on a background `Task` with a cancel token; Logic is thread-safe because the solver works on its own copy.

### 8.17 Level Editor (Editor assembly)
- `LevelEditorWindow` (IMGUI + `Handles`), laid out like a roster desk:
  - Left (`RosterPanel`): **Roster** = `LevelSequence` in play order (Up/Down reorder, add new, duplicate, remove from roster) and **Not in roster** = other `LevelDefinition` assets in `Assets/Data/Levels` (add to roster, delete asset).
  - Right, top to bottom: level header (id, extra tube capacity, add Tube/Reserve/Giver); `BrushPanel` (👆 select, ten color brushes drawn as ghosts with their counts (*v1.32*), 🧽 eraser); `SelectionPanel` ("States": **either** the selected ghost's states (color, ❓ Mystery tick box, remove) **or** the selected tube's states (kind, position, capacity, Color tube, Covered, giver queue), never both); the board; validation + solver.
  - Board (`LevelCanvasDrawer`): the phone frame is the **runtime fit** (`RuntimeFrame`): `BoardLayout.FitBoard` (the same function `BoardFitter` uses) on the level's tubes, with the Game camera (ortho size 7, 9:19.5) and iPhone safe-area insets, mapped back into level space; HUD bands are shaded, the board scale is shown, and a dotted outline shows the refit after the Extra tube. Tubes to scale, Pals drawn as ghost silhouettes (`GhostGlyph`), hover preview of what a click does. One click on a ghost (or an empty slot's disc) applies the brush (empty slot = add on top, ghost = repaint / erase); a click anywhere else inside a tube selects the tube; right-click removes a ghost; drag moves a tube or the extra-tube spot (optional snap); the view fits the content when a level opens.
  - **Shelves (v1.4):** "+ Shelf" in the level header adds a shelf under the selected tube (tube position) or at the view center. `LevelCanvasDrawer` draws shelves first (behind tubes) with the `Shelf.png` texture at `BoardLayout.ShelfBounds`; click selects, drag moves (snap applies), Delete / "Remove" deletes. `SelectionPanel` shows a third mutually exclusive state set: shelf position + remove. Shelf hit testing comes after tubes and Pals (a tube on a shelf wins the click).
  - All edits go through `LevelEditCommands` on the level's `SerializedObject` (v1.9: one named Undo group per edit; a canvas drag is collapsed into one step). *v1.32: each target tube has its own capacity (4–11, slider in `TubeInspector`); a new target, or a tube switched to a target, starts at the extra tube capacity.* A giver's visible slots always equal its capacity. *(v1.6: a giver is always capacity 1 / 1 slot; the slot and capacity fields are hidden for givers, the canvas draws givers with the `PalGiver` texture at `GiverBounds` and the queue's next ghost in the opening; Mystery ghosts in the editor use `HiddenPal.png` as their icon.)* *(v1.31: a giver's capacity is its visible ghosts, 1–4, set with the "Visible ghosts" slider in `TubeInspector`; a tube that becomes a giver starts at 1.)*
  - **Giver migration (v1.6, removed in v1.9):** `LevelGiverMigration` converted old multi-slot givers once; all levels are migrated, the tool and its tests are gone.
- Live validation panel; "Check solvable" (solver); "Play this level" writes an `EditorPrefs` override index, which `LevelFlowController` reads under `UNITY_EDITOR`, then enters Play Mode. *(v1.8: a level outside the roster is pinned by asset path instead (`GhostPalsSort.PlayLevelOverrideAsset`); index and asset keys clear each other. `LevelOverride.TryGetAsset(out LevelDefinition)` reads and deletes the key. `LevelFlowController` then plays that definition with level index −1 (`m_PinnedLevel`): Restart replays it, boosters unlocked, `OnWinPresentationDone` does not write `ISaveService`, and Next clears the pin and loads roster index 0. `HudView` shows "Test" for index < 0. `LevelProgression` is not involved while pinned. (v1.9: `EditorPrefsLevelStartOverride` / `PinnedLevel`, §8.18.4.)*
- Edits go through `SerializedObject` so Unity undo works; the window saves the level asset after each edit (not mid-drag).

### 8.18 Code-Quality Refactor (v1.9)
Behavior-preserving except the bug fixes in §8.18.1. Every step keeps all existing tests green; new classes get EditMode tests.

#### 8.18.1 Bug fixes
- `FlowConfig.FailGraceSeconds`: `[Min(0f)]` stays; `FailTimer` accepts 0 (elapses on the first tick) instead of throwing.
- Restart after a win replays the won level: the save still gets the next index when the win presentation ends (as before), but the in-memory current level only advances on Next (§8.18.4).
- *(v1.60: `DebugLevelNav` removed.)*
- Land haptic reads `HapticsConfig.Land` (`PalLandFeedback`, §8.18.2).
- Level editor: changing a tube's kind keeps the giver queue (no truncation); `SelectionPanel` edits go through `LevelEditCommands` only.
- Solver move ordering asks the lock rule (`ILockRule.WouldLockWith(tube, color, count, board)`) instead of re-implementing it (fixes bound-color and hidden-Pal mismatches in `WouldFillUniform`).

#### 8.18.2 Presentation
- **No per-frame polling:** `ScreenWatcher` (MonoBehaviour on the HUD canvas root RectTransform) publishes `ScreenChangedMessage` from `OnRectTransformDimensionsChange` (fires on resolution, orientation and safe-area changes that resize the canvas; it also checks `Screen.safeArea` there). `SafeAreaFitter`, `BoardFitter` and `BackgroundView` subscribe; their `Update`/`LateUpdate` are removed. `BoardView`'s mirror assert moves to the settle point (`BoardSettleTracker` "all settled") behind `[Conditional("UNITY_EDITOR")]`; `BoardView.LateUpdate` is removed.
- **BoardView split** (message handlers, mirror, director calls; 652 → 368 lines):
  - `BoardSettleTracker` (pure C#, Presentation, EditMode-tested): pending departures/arrivals per tube, pending locks, queued reveals and covers, running completions, the win gate. API: `AllSettled`, `BeginTravel(from, to)`, `Settle(from, to) → bool lockReady`, `RequestLock(tube) → bool startNow`, `CompletionStarted()` / `CompletionFinished()` (a running-completion count, no tube), `IsRevealBlocked(tube)`, `QueueReveal(tube, pal, color)`, `DrainReveals(tube, Action<PalView, PalColor>)` (handler cached by `BoardView`), `QueueCover(tube)`, `TryDequeueCover(out tube)`, `MarkWon()`, `TryConsumeWinDone()`, `Reset()`.
  - `BoardSpawner` (plain class owned by `BoardView`): the three `ComponentPool`s, `PalMaterialSets`, `RevealMaterialPool`; build/release of tubes, Pals, shelves; one `LayoutMetrics` per level from `BoardLayoutConfig.ToMetrics()` (removes `BoardView.BuildMetrics` and the duplicated headroom constant). Exposes `Tubes`, `Mirror`, `RevealPool`; `BeginLevel()`, `SpawnTube(id)`, `SpawnSuppliedPal(tube, slot)`. Scene references arrive as a `BoardSpawnerSetup` struct. Pals are positioned once on spawn and configured with one `PalViewSettings`.
  - `PalLandFeedback`: the land SFX/haptic throttle (`IAudioService`, `IHapticsService`, `HapticsConfig.Land`), registered as a Game-scope singleton and injected into `BoardView`.
  - `IPalMotionListener` is implemented explicitly (not public methods on the MonoBehaviour). Subscriptions use `DisposableBag` like `HudView`.
- `BoardFitter` subscribes to `LevelStartedMessage` / `ExtraTubeAddedMessage` / `ScreenChangedMessage` itself; `BoardView` no longer references it. `FitResultTarget(out, out)` → `FitResult ComputeFit()`; the refit callback is cached.
- `InputView` depends on `ITubeHitTarget { int HitTest(Vector2 boardLocal, float margin) }` (implemented by `BoardView` via the spawner) instead of `BoardView`.
- **Tube shape Strategy:** `ITubeShape` with `StandardTubeShape` and `GiverArchShape` (stateless singletons): `SlotLocalPosition(slot, metrics)`, `SpawnLocalPosition(slot, metrics)` (giver: behind the arch at `GiverSpawnZ`), `RimTopLocalY(capacity, metrics)`, `BoundsRect(position, capacity, metrics)`, `Body` (`TubeBody.Glass`: body, cap, color label; `TubeBody.Arch`: arch + counter). The lift anchor stays in `TubeView` (rim + `SelectLift`, same for both shapes). `TubeShapes.For(TubeKind)` picks one (the only kind-to-shape switch in Presentation). The tube cap is `BoardLayout.k_MaxTubes` (20), shared by `BoardSpawner`, `BoardFitter` and `PalLandFeedback`. `TubeView`, `BoardLayout.BoardBounds` (one overload taking shapes), `BoardFitter`, `TubeHitTester` and the editor's frame use it; `ConfigureObstacles` drops its `isGiver` flag.
- **Pal reveal State pattern:** `IPalLookState { void Enter(PalLook look); void Exit(PalLook look); void FastForward(PalLook look, float multiplier); }` with flyweight singletons `PalHiddenState` (hidden material set), `PalRevealingState` (borrows a `RevealMaterialPool` clone, tweens `_QuestionIntensity` 1→0, on complete → Revealed; on Exit finishes the swap and returns the clone), `PalRevealedState` (normal or dimmed color set). `PalLook` (plain class owned by `PalView`) holds the per-Pal context (renderer, catalog, material sets, color, dimmed flag, wipe tween, clone) and `TransitionTo(state)`. `PalView` keeps a thin facade: `Apply(color, hidden)` → Hidden/Revealed, `PlayRevealWipe(...)` → Revealing (pool empty → Revealed), returning whether the wipe started so `PalMotionDirector.Reveal` picks its duration (a running wipe is finished inside `PalLook` before a new clone is borrowed), `SetDimmed` → Revealed with dimmed (a running wipe completes first). `IsHidden` reads the state. The animator part stays in `PalView.PlayState` (layer names and idle cycle length from config, `PalViewSettings` struct applied once per level instead of the 7-argument `Configure`).
- `PalMotion`: route math in a pure `TravelRoute` struct (tested); `PalMotionDirector.Play(motion, route, in MotionSpec)` (delay, duration, ease, lead-in + callback); listener passed to `PalMotion` directly (no `Notify*` pass-throughs); each command interrupts a Pal's running motion once (`Interrupt`). Board z encoding is named on `TravelRoute`: `StartsAirborne` (z < 0), `StartsBehind` (z > 0, giver), `ControlsDepth`.
- Legacy art removed (prefab children/components removed through Unity first): `ColorSymbolVisual`, TubeView `m_BodyBase/m_BodyMiddle/m_Rim` + `SetLocalY`, hover/lift-height path, CoverVisual mesh-cloth/symbol fit path, GiverVisual door/checkmark/`Place`, PalView `m_MeshFilter`/`m_Renderer`/`m_MysteryVisual` and single-material fallback; `PalCatalog` `Mesh`, `MysteryMesh`, `MysteryMaterial`, `ColorTubeMaterial`, `Symbol`, `CoverMaterial` fields. Small dead members (`ActiveCount`, `IsShown`, `HasArch`/`ArchHeight`, `ShelfView : IPoolable`, unused parameters, version tags in comments) go too.
- Tuning: motion constants and prefab-serialized durations (cover lift, cap drop, label glow) move into config (§8.18.6); magic numbers become named constants. As built: `MotionConfig` gained `LandSquashDuration` 0.07, `SleepLeadIn` 0.3, `SinkDuration` 0.25, `StepOutStartScale` 0.6, `IdleCycleSeconds` 0.96, `CoverLiftDuration` 0.4, `CapDropDuration` 0.45, `LabelGlowScale` 1.1, `LabelGlowPulseDuration` 0.5; `BoardLayoutConfig` gains `CoverLiftDistance` 1.2, `GiverStepOutDepth` 0.1, `PalLayer` "Pal", `SelectedPalLayer` "SelectedPal" (asset values = the old hard-coded/prefab values, so the look is unchanged). The old prefab keys stay orphaned in `TubeView.prefab` until it is next saved.

#### 8.18.3 Logic
- `BoardReader : IBoardReader` (Session): stable instance holding the current `BoardModel`, masks hidden Pals / covered contents. `GameSession.Board` returns it; `BoardModel` no longer implements `IBoardReader` (removes the forwarding code and the Model→Session namespace cycle).
- ISP: `IBoardReader : IBoardLayout, IBoardState`. `IBoardLayout` = tube count, kind, capacity, X/Y, shelves (the extra-tube spot has no reader consumer and stays off the interface); `IBoardState` = Pals, counts, locked/covered/bound/cover color, giver remaining. `BoardFitter` takes `IBoardLayout`. Dead `TargetCapacity` and `GetVisibleSlots` removed.
- `NullGameEventSink.Instance` (Null Object); no `sink?.` anywhere; Solver and `LevelBuilder` pass it.
- `MysteryReveal` (static): `RevealTop(tube, sink)` (top + same-color run below), `RevealAll(tube, sink)`; used by `MoveExecutor` and `LevelBuilder` (removes four copies and `RevealOpenedTop`).
- `MoveExecutor.TryLock` and `OpenCovers(board, color, sink) → bool` are separate; `ApplyUndo` → `Revert`; redundant `srcId` parameters dropped; `k_NoPal` constant.
- `GameSession` is coordination only: `CanAct` guard, `AfterBoardChanged()` (booster refresh + move availability), `BoardModel.IsSolved`, `MoveAvailabilityTracker` (emit only on change), `ExtraTubeUsed` moves into `BoosterState`. `IGameSession.Start(level, index, boostersUnlocked)` and `BoosterState.Reset(unlocked)` have no default parameters.
- Encapsulation: `BoardModel`, `TubeModel`, `MoveRules`, `MoveExecutor`, `MoveFinder`, `LevelBuilder` become `internal` (tests via the existing `InternalsVisibleTo`); `internal set` state becomes intention-revealing mutators (`Uncover()`, `Close()`, `MarkLocked()`).
- Solver and `StateHasher` ask the rules instead of `TubeKind` (`ILockRule.WouldLockWith`, rule-object identity for interchangeable tubes); `Solve` split into `TryExpand` + `IsPlainMove`; move ordering in `MoveOrdering`; 64-bit visited-hash collision risk documented (design-time tool).
- Shared helpers: `PalColors` (`k_TableSize`, `IsPlayable(color)`, playable-color loop), one `k_NoTube`, capacity limits as public constants on `LevelValidator` (editor uses them).
- `SelectionMachine` dead branch removed; `IsSelecting` derived.
- `ILevelFlow { Next(); Restart(); }` and `ILevelDebugNavigation { Load(int index); }` (registered only in `UNITY_EDITOR || DEVELOPMENT_BUILD`). `ILevelCatalog { int Count; LevelData Get(int); bool AreBoostersUnlocked(int); }`. `InputGate.BlockedChanged` removed.
- (Wave 5, done) `TubeModel(id, TubeData, TubeRules)` (no 10-argument constructor); giver data in a `GiverFeed` that only giver tubes carry (`Feed` is null otherwise; `TubeModel.IsClosed` / `GiverRemaining` delegate); `VisibleSlots` dropped (validator guarantees a giver's capacity equals its slot count, so `GiverQueue` and the builder use `Capacity`); tube X/Y, shelves and the extra spot are not on `TubeModel` / `BoardModel`: `BoardReader.Attach(board, level)` reads them from `LevelData`. `TubeData(Kind, Capacity, X, Y)` with init properties; `Contents` / `GiverQueue` default to empty lists (no null checks); `SolverResult` is a `sealed record`.

#### 8.18.4 App: level flow
- `LevelFlowStateMachine` (Logic/Flow, pure, Wave-template `GameState` style): states Loading, Playing, FailGrace, FailPopup, WinPresenting, WinPopup; `bool TryEnter(LevelFlowState next)` checks a transition table (e.g. WinPresenting → WinPopup only; Playing ↔ FailGrace; any → Loading); `State`, `IsLevelOver`.
- `LevelFlowController` (about 130 lines: 9 injected collaborators, the transition wiring and `Begin`/`LoadCurrent`) orchestrates: `ILevelCatalog` (`LevelSequenceCatalog` wraps `LevelSequence` + `LevelDataConverter`, clear error on an empty sequence), `ILevelStartOverride` (`EditorPrefsLevelStartOverride` under `UNITY_EDITOR`, otherwise `NoLevelStartOverride`; returns `LevelStartRequest` = roster index or pinned `LevelData`; the getter clears only its own key), the current level as `RosterLevel` / `PinnedLevel` strategy (`Data`, `Index`, `BoostersUnlocked`, `NextRequest(progress)` (pure query), `SavesProgress`), `LevelProgressService` (`LevelProgression` + `ISaveService`; `RecordWin()` saves the next index once (on `WinPresentationDone`, as before) and keeps it pending; `Current` stays the won level; `NextIndex` is the pending index (else the level after `Current`) and `Begin(index)`, the only mutator, moves on and clears the pending index when Next starts), `PopupInputBlocker` (entry point: gate block/unblock per flow message). `LevelOverrideKeys` const class is the single source of the EditorPrefs keys.
- `FailTimerSystem` ticks from `ITickable` with an injectable delta (`Tick(float)` for tests); drops the unused level index. `LevelFailedMessage.LevelIndex` removed.
- Entry points subscribe in `Initialize()`; constructors only assign. `GameSession` / `InputGate` registered by interface only. `RootLifetimeScope.Configure` throws with the field name when a config reference is missing.
- `ConfiguredHapticsService` (Decorator) applies `HapticsConfig.HapticsEnabled`; `IosHapticsService` / `NullHapticsService` stay dumb.
- `InputGateNotifier`, `InputBlockChangedMessage`, `NullAudioService` removed. `AudioService` pool size from `AudioConfig`; `using UnityEngine`.
- DOTween init moves to a Presentation `TweenBootstrap` entry point registered from Root; App drops the DOTween reference.

#### 8.18.5 Editor
- Removed: `SampleLevels`, `SampleLevelsMenu`, `LevelAssetWriter`, `LevelLayout`, `LevelSpecParser`, `LevelWriteResult`, `LevelGiverMigration` and their tests. Kept: `IdleRestClipBuilder`.
- (v1.9, done) `LevelEdits` → `LevelSchema` (serialized field names; Editor, since Config's fields are private), `SerializedTube` / `SerializedEntry` structs, `LevelEditCommands` (every edit one named Undo group), `BrushApplier`, `TubeCapacityRules` and `LevelTally` (pure, tested). `LevelEditorPrefs` holds the editor's own EditorPrefs keys.
- (v1.9, done) `LevelCanvasDrawer` is a thin event router over `CanvasTransform` (board ↔ GUI, pure), `CanvasBoardGeometry` (`IBoardGeometry`, rects via `ITubeShape.BoundsRect`), `BoardHitTester` (tube > extra spot > shelf, later first; tested against a fake geometry), `DragStateMachine` (`DragKind`: None / Pan / Tube / ExtraSpot / Shelf; a tube press released before the threshold is the paint/select click) and `BoardPainter` (drawing only; arch vs glass by `ITubeShape.Body`). `Fit()` reuses `RuntimeFrame.Bounds` (`BoardLayout.BoardBounds`).
- (v1.9, done) `SelectionPanel` only chooses among `TubeInspector`, `PalInspector`, `GiverInspector`, `ShelfInspector`, `ExtraSpotInspector`; `LevelHeaderPanel` holds the level row. `LevelEditorState` exposes properties, not public fields. `ValidationPanel` and `PlayLevelOverride` depend on `IRosterQuery`, not `RosterPanel`. `LevelEditorStyles` + `EditorDraw` hold colors and sizes; `GhostGlyph.Draw(..., mystery)`; playable colors from `PalColors`. Shelf width ratio read from the `BoardLayoutConfig` asset.

#### 8.18.6 Config (wave 5)
- (Done) `GameFeelConfig` split into `MotionConfig` (lift, travel, stagger, fast-forward, landing, completion, reveal, idle speed/rest, cover lift, cap drop, label glow), `FlowConfig` (fail grace, popup delay, refit duration) and `InputConfig` (touch margin). `RevealPoolSize` went to `BoardLayoutConfig` (pooling section: it sizes a pool the spawner builds from the layout config, and the motion director never reads it). The unread `LiftHeight` was dropped. The assets were created through Unity with every value read from the old asset (the old `TravelDuration` 0.42 included) and compared field by field before `GameFeelConfig` and its asset were removed. `RootLifetimeScope` holds the three new references (the missing-field check names them) and each consumer takes only the config it needs.
- (Done) `FloatRange` (min ≤ max enforced in the owning SO's `OnValidate`) for idle speed/rest. `OnValidate` on `PalCatalog` (duplicate colors, missing materials), `AudioConfig` (duplicate `SfxId`), `LevelDefinition` (runs `LevelValidator`, warns once per asset; editor only, saved assets only, never modifies data). `TubeDefinition` is a `[Serializable] sealed class` (same field names; no level asset changed, and the Config tests still convert, validate and solve every level). Tooltips on every tuning field; headers grouped by purpose. Dead fields `ArcHeight` removed.

#### 8.18.7 Tests
- New asmdefs: `GhostPalsSort.Tests.Support` (shared fakes: save, audio, haptics, recording sink, level factory) and `GhostPalsSort.App.Tests` (EditMode).
- New tests: `LevelFlowStateMachine` transitions; `LevelFlowController` with fakes (start from save / override / pin, win commits once, Restart after win replays, pinned win doesn't save, Next from pin → index 0, empty catalog error); `LevelProgressService`; `FailTimerSystem` via `Tick(dt)`; `SfxHapticsReactor` mapping; `MessagePipeGameEventSink`; `ConfiguredHapticsService`; `BoardSettleTracker`; `TravelRoute`; `ITubeShape` geometry; Pal look state transitions (pure part); `BoardReader` masking; `NullGameEventSink`/`MysteryReveal`; `StateHasher`; `BoardModel` clone isolation; seeded random move→undo round trip; solver ordering agrees with lock rules; editor `TubeCapacityRules`, `LevelTally`, `CanvasTransform`, SetKind keeps queue.
- PlayMode (done): tests wait on `BoardView.IsIdle` (no running Pal motion, nothing between tubes; times out with a failure) instead of fixed seconds; one test taps through `InputView` with a virtual mouse; Next-after-win asserts the saved level index. `UnityEditor.TestRunner` / unused references removed from the PlayMode asmdef.

### 8.19 UI Art, Difficulty Tiers and Settings (v1.10)
Implements GDD v1.7. Game rules do not change.

#### 8.19.1 Logic and data
- `LevelDifficulty` (Logic/Model, persisted, append-only): `Normal = 0, Hard = 1, SuperHard = 2`.
- `LevelDefinition` gains `[SerializeField] private LevelDifficulty m_Difficulty;` (new field, so existing assets load Normal; no rename). `LevelData.Difficulty` (init property, default Normal); `LevelDataConverter` maps it.
- `LevelStartedMessage` gains `Difficulty` (from the level being started; a pinned test level uses its own asset's tier).
- `BoosterStateChangedMessage` gains `UndoCount` (current `UndoHistory.Count`) and `ExtraTubesLeft` (1 before use, 0 after). `CanUndo` / `CanExtraTube` are computed from the counts (one source of truth). `GameSession` publishes it whenever a count changes, including when an irreversible move clears the history (tested).
- `IGameSettings` (Logic/Services, the view-facing interface): `bool SoundOn`, `bool HapticsOn`, `void SetSoundOn(bool)`, `void SetHapticsOn(bool)`. App: `PlayerPrefsGameSettings` (keys `gps.sound_on`, `gps.haptics_on`, default on; keys live with the other PlayerPrefs keys). Registered in `RootLifetimeScope`.
- `AudioService.Play` returns early when `!SoundOn`. `ConfiguredHapticsService` forwards only when `HapticsConfig.HapticsEnabled && settings.HapticsOn` (still the single Decorator; no second decorator).
- `InputBlockReason.Settings` (value 8) blocks input while the settings popup is open. `BoosterState.Refresh` now also reports a change when the history count changes, so `BoosterStateChangedMessage` is published after every move and undo.
- **Tests:** converter maps difficulty; session publishes `UndoCount`/`ExtraTubesLeft` (move → 1, undo → 0, irreversible move → 0, extra used → 0 left); `PlayerPrefsGameSettings` round trip and defaults; haptics decorator respects both switches; audio service mute.

#### 8.19.2 Difficulty seeding and editor
- Level editor header: a `Difficulty` popup (through `LevelEditCommands`, one named Undo group). The roster list shows a short tier tag (H / SH) next to non-Normal levels.
- One-time seeding (run once through Unity MCP `execute_code`, not shipped as a menu): roster levels 1–4 stay Normal; for the rest, run the solver and rank by search effort (explored states; use the solver's existing counters, or move count if no effort counter exists). Top ~25% → Hard, the top 2 → SuperHard. Write through `SerializedObject` so only `m_Difficulty` lines change in the level assets.
- **Seeded (effort = `SolverResult.ExploredStates`, default budget; 18 roster levels, levels 5-18 ranked, top 4 of 14 = Hard, top 2 = SuperHard):**

| Level | Asset | Explored states | Tier |
|---|---|---|---|
| 1 | Level_001 | 11 | Normal (fixed) |
| 2 | Level_002 | 14 | Normal (fixed) |
| 3 | Level_003 | 16 | Normal (fixed) |
| 4 | Level_004 | 22 | Normal (fixed) |
| 5 | Level_005 | 15 | Normal |
| 6 | Level_006 | 20 | Normal |
| 7 | Level_007 | 22 | Normal |
| 8 | Level_008 | 17 | Normal |
| 9 | Level_009 | 21 | Normal |
| 10 | Level_010 | 23 | Normal |
| 11 | Level_011 | 15 | Normal |
| 12 | Level_012 | 23 | Normal |
| 13 | Level_013 | 32 | Hard |
| 14 | Level_014 | 32 | Hard |
| 15 | Level_015 | 26 | Normal |
| 16 | Level_016 | 20 | Normal |
| 17 | Level_017 | 65 | SuperHard |
| 18 | Level_018 | 10478 | SuperHard |

#### 8.19.3 Presentation
- **Art:** `Assets/Art/UI/{Hud,Boosters,Settings,Popups,Loading}` (sprites, imported as Sprite (2D and UI), no mipmaps, max size 1024 except Loading 2048), `Assets/Art/Fonts/Fredoka-SemiBold.ttf` → `Fredoka-SemiBold SDF` TMP font asset (LiberationSans as fallback), `Assets/Art/Icon/AppIcon.png` (1024, set as the iOS/default app icon). One `UIAtlas.spriteatlasv2` in `Assets/Art/Atlases/` packs Hud, Boosters, Settings and Popups (tight packing off for UI 9-slice safety, allow rotation off, max 2048). The loading screen is not in the atlas (Boot only, unloaded with it).
- **Buttons:** uGUI `Button` with `Transition = SpriteSwap` (pressed sprite; booster passive sprite as `disabledSprite`); the HUD punch stays.
- **HudView:** level badge `Image` + Fredoka label; a `LevelBadgeView` (or a serialized sprite table on HudView, indexed by `LevelDifficulty`) swaps the badge sprite and punches it for Hard/SuperHard on level start. Booster count labels (Fredoka, dark purple) sit on the baked badge circles; hidden when the button is not interactable. Undo text: `0..99`, `99+` above (no allocations: `SetText("{0}", n)`). Settings button opens `SettingsPopup`. Restart button uses the Reset sprites.
- **SettingsPopup** (Presentation/Ui, on `Canvas_Popups` above the end screens): `PopupView` show/hide, dim backdrop button (tap outside closes), `Cancel` close button, Sound and Haptics buttons whose sprite follows `IGameSettings`; blocks input through `IInputGate` while open; closes on `LevelStartedMessage`, `LevelWonMessage`, `LevelFailedMessage`.
- **End screens:** `LevelCompletePopup` / `NoMovesPopup` prefabs rebuilt to the reference: full-screen gradient backdrop (`Popups/Backdrop.png`, generated purple gradient), title art, ghost art, Continue/Retry buttons. Win: the flare `Image` rotates slowly (DOTween, `SetLoops(-1)`, killed on hide) and the ghost bobs; fail: the ghost sways. All tweens start on show and are killed on hide/destroy. Show keeps `FlowConfig.PopupDelay`.
- **LoadingScreenView** (Presentation/Ui, Boot scene, own overlay canvas, sort order above everything): full-screen `Image` with `AspectRatioFitter` (EnvelopeParent) showing `LoadingScreen.png`; fades out (0.3 s) on the first `LevelStartedMessage` after the Game scene is up (Boot's `BootLoader` can also hide it after the additive load completes; pick the path that needs no cross-scope message and document it), then disables its canvas.
- *(v1.60: no DebugLevelNav.)*
- **Board fit:** update `BoardLayoutConfig` top/bottom reserved HUD heights so tubes never sit under the badge or the booster row; editor phone frame follows automatically.

#### 8.19.3a As built (v1.10)
- **Import:** every PNG under `Art/UI` is Sprite (2D and UI), single, Full Rect mesh, no mipmaps, alpha is transparency, clamp, Max Size 1024 (Loading 2048; `Popups/Flare` 512: a soft gradient, and at 1024 the atlas spilled onto a third page), Compressed normal quality (ASTC 6x6 on iOS). `AppIcon.png` is a Default texture, uncompressed, 1024.
- **UIAtlas:** `Assets/Art/Atlases/UIAtlas.spriteatlasv2` packs the four folders (Hud, Boosters, Settings, Popups): 2 pages of 2048 (HUD + settings art share a page; the big popup art fills the second), padding 4, tight packing and rotation off. Loading is not packed.
- **Font:** `Assets/Art/Fonts/Fredoka-SemiBold SDF.asset` (SDFAA, 90 pt sampling, padding 9, 1024² atlas) pre-filled with printable ASCII and then switched to **Static**, so play mode never rewrites the asset; `LiberationSans SDF` is the fallback for anything else. Every new UI label uses it.
- **Canvases:** `Canvas_Hud` and `Canvas_Popups` scale with width (`CanvasScaler` 1080×1920, match = 0), so the HUD keeps the reference proportions (percent of screen width) on every phone; vertical offsets are canvas units inside the `SafeArea` root.
- **Shared art scale:** each group of sprites is drawn at one canvas-units-per-pixel factor so the art keeps its authored relative sizes: level badges 0.595 (the SuperHard red frame is 38% of the width), boosters 0.705 (button body 17.5%), settings gear 0.515 (13%), settings panel 1.083 (~80%), end-screen art 0.47 of the **source** PNG size (the importer caps some at 1024, so sizes come from the source, not `sprite.rect`), Continue/Retry 0.705 (40%).
- **HUD layout (SafeArea, canvas units):** badge plate centre 140 below the top (v1.16; was 232); gear centre (-130, -91) from the top-right. Boosters sit in `BoosterRow` (bottom-centre, anchor x 50.5%, 175 above the bottom (v1.16; was 280), `HorizontalLayoutGroup` MiddleCenter, size control and force expand off, spacing 0): Extra, Undo, Reset are equal 253.8-wide slots, so with all three active their body centres land at 27% / 50.5% / 74% as in the reference. Each button's `Art` child (`Image`, the button's target graphic) pivots on the button body, not the sprite centre, so the count circle and the "Reset" tag hang outside the slot centre like the reference. Count labels (Fredoka 50, `#2B1645`) are children of `Art`, anchored on the baked circle (sprite point 250, 221 of 309×282). On locked levels (1–4) `HudView` deactivates Extra and Undo, the layout drops them and Reset centres by itself.
- **Win flow:** `HudView` makes the gear non-interactable from `LevelWonMessage` until the next `LevelStartedMessage`, and `SettingsPopup` closes on `LevelWonMessage`, so Settings never covers the win presentation or the Level Complete popup.
- **LevelBadgeView** (new, child of the HUD): one `Image` whose pivot is the tier's dark plate centre (`LevelBadgeStyle { Sprite, PlateCenter }`, a 3-entry table indexed by `LevelDifficulty`), size = sprite pixels × shared scale, label anchored at the same point. The sprites differ in size and padding (Normal 700×453 plain plate; Hard 700×453 with skull tab and banner; SuperHard 899×472 red frame), so pivoting on the plate keeps "Level N" in one place for all tiers; Hard and SuperHard punch the badge (`DOPunchScale`, killed on destroy). `HudView` keeps no label of its own; it forwards `LevelStartedMessage` to the badge.
- **Buttons:** `SpriteSwap` with the `_Pressed` art; Add/Undo use `_Passive` as `disabledSprite`; navigation off. Settings toggles and the close X have no pressed art and use a light `ColorTint` press plus a punch.
- **SettingsPopup** (prefab `Prefabs/UI/SettingsPopup.prefab`, last child of `Canvas_Popups`, so above both end screens): root `CanvasGroup` + `PopupView` + `SettingsPopup`; `Backdrop` (full-screen dim `Button`, alpha 0.72, closes), `Content` (PopUp panel, "Settings" Fredoka 84 title, Sound left / Haptics right, Cancel X on the panel's top-right corner overlapping its edge). `IsOpen` is public for tests. Open blocks `IInputGate` with `Settings`; Close unblocks and plays `PopupView.Hide()` (new: 0.15 s fade + scale out; if the popup is disabled mid-fade, `OnDisable` applies the hidden state so it never stays half visible). Each toggle gives the GDD §7.6 tap feedback: after `SetSoundOn` it plays `SfxId.Button` through `IAudioService` (silent when sound just went off), and after `SetHapticsOn(true)` it plays `IHapticsService.Impact(HapticLevel.Light)`. A `LevelStartedMessage` hides it immediately; `LevelWonMessage` / `LevelFailedMessage` close it.
- **Haptics art naming:** `Haptics_Off.png` is the vibrating phone and `Haptics_On.png` the still one (the file names are swapped relative to `Voice_On/Off`). The popup shows the vibrating phone while haptics are on (`m_HapticsOnSprite = Haptics_Off.png`); the files keep their delivered names.
- **End screens:** both prefabs rebuilt: `Backdrop` (stretched `Popups/Backdrop.png`, blocks raycasts) and `Content` (the `PopupView` content: title at 78% height, ghost at 45%, button at 21%, all `preserveAspect`). Win adds `Flare` (1000², alpha 0.5) behind the happy ghost. Idle motion is a reusable `UiIdleMotion` component (`IdleMotionKind` Spin / Bob / Sway; amount + period; restores its rest pose on stop): flare spins (16 s per turn), the happy ghost bobs (22 units, 2.4 s), the sad ghost sways (±4°, 3.2 s). `PopupView` owns the list (`m_IdleMotions`): it starts them on `Show` and stops them on `Hide`/`HideImmediate`; tweens are `SetUpdate(true)` and killed on destroy. `PopupView` structure (root `CanvasGroup`) is unchanged, so the PlayMode helpers still find it.
- **Loading screen hook:** `LoadingScreenView` lives in Boot on its own overlay canvas (`LoadingScreen`, sort order 100, `CanvasScaler` match width, `CanvasGroup`, no `GraphicRaycaster` so it never swallows taps; child `Art` = `Image` + `AspectRatioFitter` EnvelopeParent 1535/2048). It is registered in `RootLifetimeScope` (`RegisterComponentInHierarchy`) and injected into `BootLoader`, which calls `Hide()` one frame after the Game scene is loaded and active. This needs no cross-scope message (the Game scope's `LevelStartedMessage` broker is not visible from Root). `Hide()` keeps the screen up for at least 0.6 s from boot (no flash on fast loads), fades 0.3 s (unscaled), disables the canvas and sets the `Art` image's sprite to null, so nothing at runtime references the 2048 texture any more and the next unused-asset unload can free it (the Boot scene file still lists it as a dependency).
- **Debug nav:** `PrevButton`/`NextButton` show `Settings/Backward`/`Forward` (SpriteSwap pressed), 0.4 art scale, top-left; the old text labels are gone. Code unchanged.
- **Removed:** the old `TopBar`/`BottomBar` HUD (text buttons, text level label), the old popup `Dim`/`Content` panel/title text/button label children, and their serialized references.
- **Board fit:** `BoardLayoutConfig` `HudTopMarginFraction` 0.12 → 0.20, `HudBottomMarginFraction` 0.12 → 0.22 (fractions of the safe height). Checked on 9:19.5 (iPhone 12 Pro Max) and 9:16 (iPhone 8 Plus) with Level 17/18: no tube under the badge (incl. the SuperHard banner) or the booster row. The editor phone frame reads the same values.
- **Board fit (v1.11):** the bands are now `HudTopBandToWidth` 0.37 / `HudBottomBandToWidth` 0.39 of the safe-area width (`BoardLayout.FitBoard`, `RuntimeFrame`). On 9:16 this equals the old 0.20 / 0.22 of the height; on 9:19.5 it frees about 8% of the height for the board. Levels 17 and 18 moved from three rows to two (6+5 and 7+6 tubes, column step 1.25), since three rows of tall tubes were height-bound: Level 18 board scale 0.52 → 0.69, Level 17 0.64 → 0.81 on 9:19.5. Contents, rules and the extra-tube capacity are unchanged; both pass `LevelValidator`.
- **App icon:** `AppIcon.png` is the default icon (`NamedBuildTarget.Unknown`) and fills every iOS Application and Store slot.
- **Passive art (v1.10):** `Add_Passive` / `Undo_Passive` were re-exported on the active sprite's canvas (body shifted 15 px left, same size and GUID), so a booster no longer moves when it turns passive.

#### 8.19.4 Tests
- *(as built)* `SettingsPopupTests.SettingsPopup_TogglesSoundAndBlocksBoardTapsWhileOpen`: presses the HUD gear and the Sound button through their `Button.onClick`, taps two tubes with a virtual mouse while open (counts unchanged, gate blocked), presses Cancel (gate free) and restores the sound setting in `TearDown`. `Restart_ClosesOpenSettingsAndFreesInput`: opens Settings, calls `ILevelFlow.Restart()`, asserts the popup closed and the gate is free. PlayMode total 14.
- EditMode tests per 8.19.1. PlayMode: existing 12 stay green (their popup helpers look up `PopupView` CanvasGroups; keep that structure); add one PlayMode test that opens Settings, toggles sound off, checks `IGameSettings.SoundOn == false` and that a board tap is ignored while open, then closes it and restores the setting.

### 8.20 Popup System (v1.12)

Popups are no longer placed in the Game scene. Modeled on the Wave template's PopupSystem (`Panel`, `PanelInfo`, `PanelInitializer`, `UIManager`), adapted to this project's rules (VContainer injection instead of static hooks, MessagePipe, no runtime state in ScriptableObjects). Level Complete and No Moves Left stay **two separate popups** (two prefabs, two classes).

#### 8.20.1 Classes (Presentation/Ui/Popups)
- `Popup` (abstract MonoBehaviour, base of every popup; the template's `Panel`): `[SerializeField] protected PopupView m_Popup` (same field name the three popups already serialize, so the prefabs keep their reference), `bool IsOpen`, `event Action<Popup> Closed`, `virtual bool HidesPreviousOnShow => false`, `void Open(float delay)` (show tween), `void Close()` (hide tween), `void CloseImmediate()`, `void Reveal()` (shown again when the popup above it closes; only used when the one above hides it), protected hooks `OnOpening()` / `OnClosed()` (both close paths call `OnClosed`, so anything acquired in `OnOpening` is released exactly once). `Closed` fires on both close paths.
- `LevelCompletePopup`, `NoMovesPopup`, `SettingsPopup` derive from `Popup` and keep only their buttons: Next → `ILevelFlow.Next()`, Restart → `ILevelFlow.Restart()`, Settings toggles + close (backdrop / X → `IPopupService.Close(this)`). They no longer subscribe to flow messages. `SettingsPopup` blocks `IInputGate` (`Settings`) in `OnOpening` and unblocks in `OnClosed`.
- `PopupInfo` (ScriptableObject, the template's `PanelInfo`): one asset per popup, `[SerializeField] Popup m_Prefab`; `Type PopupType`. Holds no instance (the template caches the instance on the SO; here the service owns instances, so nothing leaks between editor play sessions).
- `PopupCatalog` (ScriptableObject, the template's `PanelInitializer`): `PopupInfo[]`; `bool TryGetPrefab(Type, out Popup)`; logs an error for an unregistered type; `OnValidate` warns on a null entry or a duplicate type.
- `IPopupService` / `PopupService` (plain C#, Game scope; the template's `IUIManager` / `UIManager`): `T Show<T>(float delay = 0f) where T : Popup`, `void Close(Popup popup)`, `void CloseTop()`, `void CloseAll()` (immediate), `Popup Top`, `bool HasOpenPopup`, `bool IsOpen<T>()`. First `Show<T>` creates the popup from its catalog prefab with `IObjectResolver.Instantiate(prefab, root)` (so it is injected), keeps it inactive-hidden and reuses that one instance for the rest of the session. A stack (at most one entry per popup, deduped like the template) orders them: the shown popup is the last sibling; when `HidesPreviousOnShow` is true the previous top is hidden and `Reveal`ed when it is back on top. A popup closing itself (its own button) leaves the stack through `Closed`. The popup canvas is enabled only while a popup is on screen (disabled after the last hide tween finishes).
- `PopupRoot` (MonoBehaviour on `Canvas_Popups`): exposes the `Canvas` and the `RectTransform` popups are created under. Registered with `RegisterComponentInHierarchy`.
- `PopupPresenter` (entry point, `IInitializable` + `IDisposable`, so it subscribes before the first level starts; the only place that decides which popup opens when): `WinPresentationDoneMessage` → `Show<LevelCompletePopup>(FlowConfig.PopupDelay)`; `LevelFailedMessage` → `Show<NoMovesPopup>()`; `LevelWonMessage` / `LevelFailedMessage` → close `SettingsPopup` if open (before the end screen opens); `LevelStartedMessage` → `CloseAll()`.
- `HudView`: the gear calls `IPopupService.Show<SettingsPopup>()` (the `m_SettingsPopup` scene reference goes away).

#### 8.20.2 Assets and scene
- `Assets/Data/Config/Popups/`: `LevelCompletePopupInfo`, `NoMovesPopupInfo`, `SettingsPopupInfo` (`PopupInfo`), `PopupCatalog` (all three). `GameLifetimeScope` serializes the catalog and registers it as an instance.
- `Canvas_Popups`: the three prefab instances are removed; `PopupRoot` added; the canvas starts disabled. Draw order inside it follows the stack (last shown on top), so Settings opened over nothing stays on top, and an end screen never opens over Settings because Settings is closed first.
- Prefabs keep their structure (root `CanvasGroup` + `PopupView`); only the script base class changes.

#### 8.20.3 Tests
- EditMode (Presentation): `PopupService` with real GameObjects and a test catalog: lazy create once and reuse; `Show` pushes and puts the popup last; `Close` of the top reveals the one below only when hidden; a self-close removes it from the stack; `CloseAll` empties it and disables the canvas; unregistered type logs an error and returns null; `PopupCatalog` duplicate detection.
- PlayMode: helpers wait until the popup exists, then for its `CanvasGroup` alpha (popups are created on first show). Existing 14 stay green.

#### 8.20.4 As built
- Namespace `GhostPalsSort.Presentation.Ui.Popups`; the three popup scripts moved into `Presentation/Ui/Popups/` with their `.meta` files (GUIDs unchanged, so the prefabs keep their script references; the base-class `m_Popup` field keeps the prefabs' `PopupView` reference).
- `PopupView` gained `event Action Hidden` (raised when the hide tween completes). `Popup` deactivates its GameObject when hidden (closed popups are inactive, not just alpha 0) and raises `Hidden`; `PopupService` then disables the popup canvas when no created popup is still active. `Popup.Conceal()` (the counterpart of `Reveal()`) hides the previous top when the new popup's `HidesPreviousOnShow` is true; no current popup sets it.
- `IPopupService` also has `Close<T>()` (closes T if it was created and is open); `PopupPresenter` uses it for Settings. `PopupPresenter` is `IInitializable` (not `IStartable`), like the other flow entry points, so it is subscribed before `LevelFlowController` publishes the first `LevelStartedMessage`. `LevelWon` and `LevelFailed` close Settings; `LevelFailed` then shows No Moves.
- `PopupCatalog.CollectProblems(List<string>)` reports empty entries and repeated types (`OnValidate` logs them as warnings); `TryGetPrefab` logs an error for an unregistered type and `Show<T>` returns null.
- `PopupRoot` serializes the `Canvas` and the content `RectTransform` (both the `Canvas_Popups` root; popups stretch over it). `Canvas_Popups` starts with its `Canvas` disabled and no children.
- Tests: `PopupServiceTests` (10) and `PopupCatalogTests` (5) in `GhostPalsSort.Presentation.Tests` (`Popups/`), using a real VContainer container and scene-object templates built by `PopupTestRig`. Fake popup MonoBehaviours cannot live in an editor-only assembly, so they sit in a new `GhostPalsSort.Tests.Fixtures` assembly (`Assets/Tests/Fixtures`, any platform, `UNITY_INCLUDE_TESTS` constraint, references Presentation). EditMode 1118, PlayMode 14 (helpers `WaitForPopupShown<T>` / `GetPopupCanvasGroup<T>`; the Settings tests look the popup up after pressing the gear).

### 8.21 Tube Parts On Demand (v1.14)

Before v1.14 every `TubeView` instance carried all optional parts as children (Cover, Giver, ColorLabel, Cap, ReserveBadge) and hid the unused ones. Now each part is its own prefab and pool; a tube holds only the parts its kind and obstacles need. Look and behaviour are unchanged.

- **Prefabs** (`Assets/Prefabs/Board/TubeParts/`): `CoverPart` (`CoverVisual`, keeps its own nested label), `GiverPart` (`GiverVisual`: arch + counter), `ColorLabelPart` (`ColorLabelVisual`), `CapPart` (`TubeCapVisual`), `ReserveBadgePart` (`ReserveBadgeVisual`, a marker on the old badge quad). Each root keeps the local transform it had as a TubeView child; the visuals already place themselves in tube-local space.
- **`TubePartPools`** (Presentation/Tube, plain C#, `IDisposable`): one `ComponentPool<T>` per part, parented under the tube pool root, prewarmed (cover 4, giver 4, label 6, cap `k_MaxTubes`, badge 4; max `k_MaxTubes` each). `Get*()` / `Release(part)`. Built and disposed by `BoardSpawner`; prefabs come through `BoardSpawnerSetup` from new `BoardView` serialized fields.
- **`TubeView`**: drops the five child references. `Setup(..., TubePartPools parts)` stores the pools. A part is taken and parented under the tube (`SetParent(transform, false)`) the first time it is needed:
  - giver arch in `Setup` when `Body == Arch`; reserve badge in `Setup` when `kind == Reserve`;
  - color label in `ConfigureObstacles` when the bound color is set; cover there when covered (a lifted cover stays, inactive, with its tube until despawn);
  - cap in `SetLocked(true)` / `PlayCap` for glass bodies only (unlock never happens, so a cap stays until despawn).
  - Calls that need an absent part (`SetColorGlow`, `SetGiverRemaining`, `CloseGiver`, `OpenCover`) do nothing.
  - `OnDespawn` hides and releases every held part and clears the references.
- **Parts as `IPoolable`** (all but the stateless `ReserveBadgeVisual`): `OnDespawn` kills tweens and restores the home pose (`CoverVisual` resets its cached home on each `Place`, since a pooled cover can serve another tube).
- **Tests:** EditMode `TubePartPoolsTests` (get/release counts, parent on release); PlayMode: existing covered/giver/bound/lock tests keep passing, plus one check that a plain tube has no part children and a covered giver level spawns exactly the parts it needs, and that parts return to the pool on level restart.

#### 8.21.1 As built
- Prefabs were cut from the old `TubeView` children unchanged (local transforms, sprites, sorting, materials, TMP counter, serialized values); the roots are saved inactive. `ReserveBadgePart` is the old quad (`MeshRenderer`, `Tube_Reserve` material) with an empty `ReserveBadgeVisual` marker component, not a sprite. `TubeView.prefab` now has only `Body` and `PalAnchor`.
- Reserve badge prewarm is 4, not 1: a level can author up to 3 reserve tubes plus the extra tube.
- A cover stays with its tube after it lifts (it is inactive) and goes back to the pool on despawn, so the lift callback never races a release. A color label or cover a tube no longer needs in `ConfigureObstacles` is released at once.
- The cap is taken, placed and hidden on the first `SetLocked(true)` / `PlayCap` of a glass tube; `TubeCapVisual.Unplace` is gone (`OnDespawn` clears the placement, so an unplaced cap ignores `Show` / `Play`). The visuals' `Hide()` methods that only served the old always-present children are replaced by `IPoolable.OnDespawn`; `ColorLabelVisual.SetPulse` is applied when a tube takes its label.
- `BoardView` serialized fields: `m_CoverPartPrefab`, `m_GiverPartPrefab`, `m_ColorLabelPartPrefab`, `m_CapPartPrefab`, `m_ReserveBadgePartPrefab` (wired in `Game.unity`). `TubePartPools` exposes `Active*` counts per part (tests).
- Tests: `TubePartPoolsTests` (6) and PlayMode `TubePartsTests.Parts_FollowTubeNeeds_AndReturnToPoolOnRestart` (an in-code level with plain, covered, giver and bound tubes, then the extra tube, a lock and a restart). EditMode 1127, PlayMode 15.

### 8.22 Arc Travel + Dust Trail (v1.17)

**Arc route.** `TravelRoute.Arc(start, end, apex, exitRim, enterRim)` replaces `OverRims` for `PalMotionDirector.Travel` (`OverRims` and `TravelClearance` stay only if something else still uses them; otherwise remove them).
- Path: cubic Bezier P0 = start, P1 = (start.x, apex), P2 = (end.x, apex), P3 = end, so the Pal leaves its tube straight up and drops straight into the target. It is evaluated by arc length (a small precomputed length table inside the route, no allocation per frame) so speed along the curve follows the ease, not the parametrisation.
- `apex = max(exitRim, enterRim) + ArcRimClearance + ArcHeightPerUnit * |end.x - start.x|` (in target-anchor space), so far moves arc higher. It no longer has to clear the other tubes: the Pal is airborne (front depth) from the moment it rises above its source rim until it drops below the target rim, so it simply passes in front of the tubes between. `inAir` = first half: y > exitRim; second half: y > enterRim.
- Airborne depth also pulls slightly toward the camera (`ArcFrontZ`, board-local, added to the airborne z) so the travelling Pal sorts in front of resting Pals, glass and parts of every tube.
- Ease `TravelEase` (default `InOutSine`) on progress; `TravelDuration` 0.42 → 0.62 s; stagger unchanged. Fast-forward still multiplies `timeScale` on new commands.

**Scale.** Joined to the travel tween: base scale → `TravelPeakScale` (1.18×) by the middle of the flight (ease OutSine), then back to base scale as it drops into the target (ease InSine), finishing at the landing. Interrupts restore base scale as today (`View.ResetScale`).

**Dust trail** (planned values; the As-built list below supersedes them). `PalTrailFx` (Presentation/Fx, MonoBehaviour on a pooled prefab `Prefabs/Board/PalTrail.prefab`, `IPoolable`): a `ParticleSystem` in world simulation space, emission by distance (`rateOverDistance`), shape a small circle, start size random 0.12–0.24, lifetime 0.35–0.5 s, size over lifetime grows ~1.6×, colour over lifetime cream-white alpha 0.55 → 0, slight upward drift and random rotation; material URP Particles/Unlit, alpha blended, texture `Art/FX/Dust.png` (a soft, slightly irregular puff, mip-mapped, bilinear). Rendered behind the travelling Pal (sorting order one below airborne Pals) but in front of tubes.
- `PalTrailPool` (plain C#, owns a `ComponentPool<PalTrailFx>`, prewarm 12, max 24) is created by `BoardSpawner`/`BoardView` like the other pools. `PalMotionDirector.Travel` attaches a trail to the Pal when its flight starts (follows the Pal transform: parented under it at local zero, or positioned each tween update — parented is fine since simulation is world space) and detaches it at landing: stop emitting, unparent to the pool root, and release back to the pool after the longest particle lifetime (DOTween delayed call or a cached callback; no coroutines, no per-object Update). Interrupts (cancel / re-command mid-flight) keep or re-use the attached trail; level teardown releases all trails.
- The selection sparkle (`SelectionFxView`) gets the same `Dust` texture material so it no longer renders squares.
- New config (`MotionConfig`): `TravelPeakScale`, `ArcRimClearance`, `ArcHeightPerUnit`, `ArcFrontZ` (or in `BoardLayoutConfig` if it is depth), `TrailLinger` (release delay). No renamed fields.

**Tests:** EditMode `TravelRouteTests` for `Arc`: starts/ends at the endpoints, x stays at start.x near progress 0 and at end.x near 1 (vertical exit/entry), peak height >= rims + clearance, inAir false at the slot ends and true mid-flight, monotonic arc-length progress. `PalTrailPool` get/release. Existing PlayMode tests keep passing (travel timing changes: check helpers that wait on durations).

**As built (v1.17):**
- `TravelRoute.Arc(start, end, apex, exitRim, enterRim, lengths)`: `apex` is the curve's **highest point**, not the control height. Both inner control points share one height `c`, so y(t) = y0·u³ + 3c·u·t + y3·t³ is a weighted mean of y0, c and y3; `c` is bisected (14 steps, sampled maximum) until the curve's maximum equals the apex. A control height taken from the midpoint alone overshoots on downward moves (top row → bottom row) and flew the Pal under the HUD badge. The arc-length table is 17 floats (`k_ArcSamples` 16) in a buffer each `PalMotion` owns (`ArcLengths`), so a travel allocates nothing; `Arc` allocates its own buffer only when none is passed (tests). `OverRims` and `MotionConfig.TravelClearance` are removed (no other user).
- The ease stays `Ease.InOutSine` in `PalMotionDirector.Travel`: `GhostPalsSort.Config` does not reference DOTween, so there is no `TravelEase` field.
- Depth: `PalView.SetAirborne(airborne, frontZ)`; an arc in the air sits at z = −(`AirborneZ` + `ArcFrontZ`), in front of hovering Pals too. `ArcFrontZ` lives in `MotionConfig`.
- Swell: two `DOScale` tweens inserted into the travel sequence at the travel start (`OutSine` to `TravelPeakScale`) and at its half (`InSine` back to base), so they end with the progress tween, before the landing squash.
- Trail lifecycle lives in `PalMotion`: a trail is attached when an arc becomes airborne (above the source rim), detached (stop emitting, reparent to the pool root, release after `TrailLinger` with a cached `DOVirtual.DelayedCall` callback) when it drops below the target rim or lands; a re-command whose new route is an arc that starts airborne keeps the trail; any other route detaches it; `KillSilently` (teardown, despawn) releases it at once. `BoardSpawner` owns the `PalTrailPool` (`Trails`, released in `BeginLevel`, disposed with the spawner); it is built from `BoardView.m_PalTrailPrefab` + `m_TrailPoolRoot` (`Board/TrailPool`); without a prefab the pool is a no-op.
- Sorting: board sprites are all sorting order 0 and the Pals are opaque; the trail renderer uses order **1** (drawn after every tube sprite, so it shows in front of the glass and rims) and is depth-tested against the flying Pal, so the Pal's body hides the puffs at its own position. Trail z = the Pal's pivot.
- Prefab `PalTrail`: Circle radius 0.08, world space, scaling Local, emission 0/s and **20 per unit of distance**, max 48, start size **0.16–0.30**, lifetime **0.40–0.55 s**, speed 0–0.06, start rotation 0–360°, velocity over lifetime world y 0.12–0.25, size over lifetime 1 → 1.6 (ease in-out), colour over lifetime cream (1, 0.97, 0.9) alpha 0.6 → 0.42 (40%) → 0, rotation over lifetime ±0.8 rad/s, sort mode Youngest In Front, no shadows.
- Art: `Art/FX/Dust.png` 128×128, white RGB, a soft puff of overlapping gaussian lobes with low-frequency mottling (alpha only), Default texture type, alpha is transparency, mipmaps, bilinear, clamp, max 128 (iOS ASTC 6x6). `Art/Materials/Dust.mat`: URP Particles/Unlit, transparent, alpha blend, base map `Dust`, white. The selection `Sparkle` renderer uses `Dust.mat` too (it was the untextured additive `Sparkle.mat`, which stays in the project unused).
- Final `MotionConfig` values (superseded for duration and trail by §8.22.2): `TravelDuration` 0.62, `ArcRimClearance` 0.35, `ArcHeightPerUnit` 0.1, `ArcFrontZ` 0.3, `TravelPeakScale` 1.18, `TrailLinger` 0.55. The giver step-out also uses `TravelDuration`, so it is slower too (0.42 → 0.62 s).
- Tests: `TravelRouteTests` (Arc: endpoints, vertical exit/entry, apex in the middle, uneven ends peak at the apex, higher end when the apex is below it, inAir per rim, equal arc-length steps, clamping, zero length, buffer reuse), `PalTrailPoolTests` (prewarm, attach, detach without linger, release all, double release, no prefab). EditMode 1138, PlayMode 15.

#### 8.22.2 Speed-based travel + sparkle trail (v1.18)
- `PalMotionDirector.Travel` builds the arc first, then `duration = Clamp(route.Length / TravelSpeed, TravelMinDuration, TravelMaxDuration)`; `TravelRoute.Length` is the arc-length table's total (straight routes: distance). Lengths are in target-anchor units (board units), so speed is the same on every level; the board scale scales it on screen.
- `MotionConfig`: `TravelSpeed` 9, `TravelMinDuration` 0.4, `TravelMaxDuration` 0.85; `StepOutDuration` 0.42 (was `TravelDuration`, migrated with `[FormerlySerializedAs("m_TravelDuration")]`).
- `PalTrail.prefab`: sphere radius 0.15, emission 12 per unit of distance, max 40, size 0.06–0.13 shrinking to 20% over life, lifetime 0.3–0.55 s, start speed 0.05–0.2, start colour and colour-over-lifetime copied from the selection sparkle, material `Dust`.
- `PalTrailFx.Follow` and `Linger` reset local rotation and scale to identity after reparenting.

### 8.23 Onboarding Chain, Level Rewards, Roster Loop (v1.59)
**Level index is raw.** The saved and played index (`LevelStartedMessage.LevelIndex`, HUD "Level N", tutorial, unlock gate) keeps counting past the roster; the roster slot is derived. Old saves (0–99) mean the same.
- **Logic/Flow `LevelLoop`** (pure): `LevelLoop(int rosterCount, int loopStartIndex)`; `SlotOf(int rawIndex)` = raw when `raw < rosterCount`, else `loopStart + (raw - rosterCount) % (rosterCount - loopStart)`. Throws on a loop start outside `[0, rosterCount)`.
- **Logic/Flow `LevelProgression`**: no wrap and no upper clamp: `Next = Current + 1`, `Set` clamps only below 0. `Count` goes.
- **Logic/Flow `OnboardingChain`** (pure): `OnboardingChain(int length)`; `SkipsWinPopup(int rawIndex)` = `0 <= raw < length - 1`.
- **Config `OnboardingConfig`** SO (`Data/Config/OnboardingConfig.asset`): `m_ChainLength` 4 (min 1), `m_LoopStartLevel` 21 (1-based; `LoopStartIndex` = level − 1). `OnValidate` warns when the loop start is past the roster.
- **Logic/Services rewards:** `readonly struct LevelRewardLine(InventoryItemType Item, int Count)`; `ILevelRewardTable { bool TryGet(int rosterSlot, out IReadOnlyList<LevelRewardLine> lines); }` (exact match, no fallback); `LevelRewardLedger(ILevelRewardTable, IInventoryService)` with `Grant(int rosterSlot)` (adds each line with `Count > 0` to the inventory and sums it into `Pending` per item, in first-seen order), `IReadOnlyList<LevelRewardLine> Pending`, `ClearPending()`; it implements `IRewardSummary` (`Pending`, `ClearPending`), the interface Presentation reads.
- **Config `LevelRewardConfig`** SO (`Data/Config/LevelRewardConfig.asset`) implements `ILevelRewardTable`: `[Serializable] Row { int m_LevelNumber (1-based roster number); Line[] m_Lines }`, `Line { InventoryItemType m_Item; int m_Count }`. Row lists are converted once (lazy) to `LevelRewardLine[]`. `OnValidate` warns on duplicate level numbers. Starter table: every 4th level (4, 8, ..., 100) pays Undo 1 + Extra tube 1; the other levels have no row.
- **App:** `LevelProgressService` uses `LevelLoop` (`CurrentSlot`); `RosterLevel` keeps the raw `Index` and reads data and boosters-unlocked from `SlotOf(Index)`; `LevelSequenceCatalog` unchanged (slot-indexed). `LevelFlowController.OnWinPresentationDone`: on entering WinPopup for a progress-saving level → `RecordWin()`, `ledger.Grant(slot)`; then, if `OnboardingChain.SkipsWinPopup(raw)`, `Next()` at once; otherwise publish **`LevelCompleteReadyMessage`** (also for a pinned level, which pays nothing). Debug `Load(i)` takes a raw index.
- **Messages:** new `LevelCompleteReadyMessage` (Logic/Events). `PopupPresenter` opens Level Complete on it (not on `WinPresentationDoneMessage`); `PopupInputBlocker` blocks `Popup` on it. A chain level keeps `WinPresenting` blocked until `LevelStartedMessage` unblocks.
- **Presentation:** `LevelCompletePopup` gets `IRewardSummary` and an `InventoryItemCatalog` (icons); `OnOpening` fills up to 3 pre-placed `RewardItemView` slots (Image icon + TMP amount) in a centred `HorizontalLayoutGroup` row between the ghost and Continue, hides unused slots and the whole row when `Pending` is empty, then calls `ClearPending()`. No runtime instantiation.
- **DI:** Game scope registers `OnboardingConfig`, `LevelRewardConfig` (as `ILevelRewardTable`), `LevelLoop`, `OnboardingChain`, `LevelRewardLedger` (as self and `IRewardSummary`) and the `LevelCompleteReadyMessage` broker.
- **Tests:** `LevelLoopTests` (inside roster, first loop step 100 → 20, cycle, bad loop start), `LevelProgressionTests` (no wrap), `OnboardingChainTests`, `LevelRewardLedgerTests` (pays lines, skips zero counts, no row pays nothing, sums pending across grants, clear), `LevelRewardConfigTests` (exact match), `LevelFlowControllerTests` (chain win auto-advances without `LevelCompleteReadyMessage`, level 4 publishes it, reward granted once, looped level uses its slot), `PopupInputBlockerTests` (ready message blocks).

## 9. UI Architecture
- **uGUI + TextMeshPro.** It's a small screen count and integrates easily with world-space 3D. UI Toolkit offers no gain here.
- **Canvases:** `Canvas_Hud` (level badge, Settings, Extra / Undo / Reset; changes on events only), `Canvas_Popups` (*v1.12:* `PopupRoot`; popups are created here on first show and drawn in stack order; a closed popup is inactive and the `Canvas` is disabled while nothing is on screen). *(v1.10)* Boot adds `LoadingScreen` (own overlay canvas, sort 100, no raycaster). All game canvases scale with width (1080 reference, match 0).
- **Views (v1.10):** `HudView` (booster buttons, count labels, settings button; forwards the level to `LevelBadgeView`), `LevelBadgeView` (tier sprite + plate-pivoted label + punch), `SettingsPopup` (sound / haptics through `IGameSettings`, input gate `Settings`), `LevelCompletePopup` / `NoMovesPopup` (prefabs rebuilt; v1.12: `Popup` subclasses with buttons only, created by `PopupService`), `Popup` base (show / hide tweens + `UiIdleMotion` list; v1.19 merged the former `PopupView` into it), `LoadingScreenView` (Boot), `SafeAreaFitter`. All injected views are registered with `RegisterComponentInHierarchy` (Game scope; `LoadingScreenView` in Root).
- **Binding:** Views subscribe to messages (`BoosterStateChanged` → button interactable + count labels via `SetText("{0}", n)`, `"99+"` above 99, labels hidden when not interactable; `LevelStarted` → badge sprite + `SetText("Level {0}", n)`; no allocations).
- **Transitions:** DOTween scale + fade on the popup root (show and, v1.10, hide); buttons punch-scale on press; end-screen idle motions loop while shown.
- Safe area: `SafeAreaFitter` on HUD roots; `Screen.safeArea` divided by the root canvas `pixelRect` size (v1.13).

## 10. Data Architecture
- **Save:** PlayerPrefs `gps.level_index` (int). *(v1.10)* Settings: `gps.sound_on`, `gps.haptics_on` (int 0/1, default 1; constants on `PlayerPrefsGameSettings`). Level data: `LevelDefinition.m_Difficulty` (`LevelDifficulty`, append-only; assets without the field load as Normal).
- **Runtime flow:** `LevelDefinition (SO)` → `LevelDataConverter` → `LevelData (record)` → `LevelBuilder` → `BoardModel` → events → views.
- **Shelves (v1.4):** `LevelDefinition` gains `[SerializeField] private List<Vector2> m_Shelves = new();` (new field: existing level assets load it empty; no rename, no migration). `LevelDataConverter` maps it to `ShelfData`; (v1.9: the sample-level writer is gone; level assets are authored in the level editor.)
- **Giver (v1.6):** no new fields. `m_GiverVisibleSlots` and `m_Capacity` stay in the assets; for givers both are 1 after migration. The validator keeps them equal; the runtime model uses `Capacity` only.
- **Serialization:** SO fields `[SerializeField] private`; nested `[Serializable]` types for tubes (`TubeDefinition`, a sealed class since v1.9) and Pal entries (struct; depth < 7). Config assets: `MotionConfig`, `FlowConfig`, `InputConfig`, `BoardLayoutConfig`, `PalCatalog`, `AudioConfig`, `HapticsConfig` in `Assets/Data/Config/`. Enums with explicit values, append-only.
- **Migration:** None needed for v1. If the save key format changes, add a new key and fall back to 0.

## 11. Scene Architecture

**Boot.unity:** `RootLifetimeScope`, `BootLoader` (entry), EventSystem (InputSystemUIInputModule, DontDestroy with Boot scene loaded), AudioRoot (pooled sources), *(v1.10)* `LoadingScreen` (overlay canvas, `LoadingScreenView`).

**Game.unity**
```
GameLifetimeScope
Main Camera (orthographic, URP, no post) · Directional Light
Board (BoardView, BoardFitter)
  ├─ ShelvesRoot (v1.4) · TubesRoot · PalsRoot(pool parent) · FxRoot · TrailPool (v1.17, dust trail pool parent)
InputView
Canvas_Hud (HudView, ScreenWatcher)
  └─ SafeArea (SafeAreaFitter): LevelBadge (LevelBadgeView), SettingsButton, BoosterRow (HorizontalLayoutGroup: ExtraButton, UndoButton, RestartButton)
Canvas_Popups (PopupRoot; v1.12: popups are created here on first show, see §8.20)
```
**Prefabs:** PalView, TubeView, TubeParts/ (CoverPart, GiverPart, ColorLabelPart, CapPart, ReserveBadgePart; v1.14), ShelfView (v1.4), PalTrail (v1.17), SelectionFx, LandPuff, RevealGlow, SleepFx, LevelCompletePopup, NoMovesPopup, SettingsPopup (v1.10).
**Setup checklist:** both scenes in Build Settings (Boot = 0); Layers `Pal`, `SelectedPal`; the URP renderer has a Render Objects (outline) feature on `SelectedPal`; camera culling includes both.

## 12. Performance Budget
- **60 FPS** on an iPhone XR-class device; frame time < 10 ms CPU.
- **Max on screen:** 100 Pals (skinned) + 17 tubes + ≤ 10 active FX.
- **Memory:** Pals and animations < 30 MB, UI < 10 MB, audio < 5 MB.
- **Hot paths:** DOTween update (recycled), Animator updates (100 skinned, cull transforms), `FailTimer.Tick` (no alloc), input callback (pre-allocated raycast list). Logic runs per tap only; `HasAnyMove` is O(T²) with T ≤ 17.
- **Profiling checkpoints:** after Pal art integration (100-Pal stress level), after FX, before the iOS build. GC Alloc must be 0 per frame at idle and during travel.
- **Measured (2026-11-29, placeholder art, Level 18 — 12 tubes, cap 6, editor Play Mode):** ≤107 batches, ≤10 SetPass calls; game code adds no per-frame GC allocation at idle or during travel (the editor's own ~13 KB/frame baseline is identical with all game objects disabled).

## 13. Rendering & GPU Strategy

- **Pipeline:** URP Forward, **SRP Batcher on**, HDR off, MSAA 4x, no shadows (a blob shadow quad under each Pal is optional, on the Pal material), no post-processing.
- **Shaders:** One toon/unlit-lit Shader Graph (`PalToon`) for Pals and tubes (the color tube tint and symbol glow are material properties). One outline shader (inverted hull) used only by the Render Objects override. Additive/alpha particle shader for FX. Keyword-free to avoid variants.
- **Board sprites (v1.4):** `Tube.png` and `Shelf.png` packed into `Assets/Art/Atlases/BoardAtlas.spriteatlas` (2048 max, no rotation and no tight packing: sliced sprites need rect packing); both renderers share one material, `Board_Sprite` (URP `Sprite-Unlit-Default`), so all tubes and shelves batch. Tube sprites are transparent and drawn after the opaque Pals, in front of them by z.
- **v1.6 sprites:** `BoardAtlas` gains `CoveredTube`, `Label_White`, `TubeCap`, `PalGiver` (+ label glow). All board sprites share `Board_Sprite`; tints are `SpriteRenderer.color` (vertex color), so labels of different colors still batch. Hi-res sources are imported with Max Size 1024 (tube/cloth) / 512 (label, cap, giver), ASTC 6x6.
- **Background (v1.6):** `Background-2.png` is its own texture (not in the atlas; 2278×4893 → Max Size 2048, ASTC 6x6, no mipmaps), drawn by `BackgroundView` (one `SpriteRenderer`, `Board_Sprite` material, far z behind shelves) scaled to cover the camera's view (aspect-preserving, cropped) on start and on resolution change. Camera clear stays Solid Color as a fallback. One extra draw call.
- **Mystery shader (v1.6; v1.21 `GhostPalsSort/ToonGhost`):** SRP-Batcher compatible CBUFFER, no keywords, so one variant for `Pal_Hidden` and its clones. Its Outline pass is `UniversalForwardOnly` and draws only for hidden Pals. Hidden Pals add one SetPass (+1 for their outline).
- **Materials (shared):** `Pal_<Color>` ×10, `Pal_<Color>_Dimmed` ×10, `Pal_Mystery`, `Pal_Eyes` (v1.4), `Tube_Glass`, `Tube_Base` (v1.4: no longer used by the tube body), `Tube_Reserve`, `Tube_Color_<Color>` ×10 (only as used), `Cover_<Color>`, `Giver`, `Fx_*`. State changes swap `sharedMaterial`; no `renderer.material` and no MaterialPropertyBlock (it breaks SRP Batcher compatibility).
- **Batching:** SRP Batcher handles skinned and static meshes sharing `PalToon`. GPU instancing is not used for skinned meshes. Tube bodies share meshes and materials.
- **Draw calls:** Target ≤ 150 batches and ≤ 15 SetPass calls on the largest level (100 Pals + 17 tubes). Outline draws only the selected group (≤ 10).
- **Atlases:** `UIAtlas` (v1.10: Hud, Boosters, Settings, Popups art; 2 pages of 2048, so the HUD and the settings popup draw from one page and the end screens from the other) 2048 max. The Boot loading image is its own texture (one draw, gone after the fade). Color symbols as one `SymbolAtlas` if they're sprites (or meshes in the Pal shader).
- **UI canvas split:** Hud / Popups / Debug (see 9). `Raycast Target` off on all non-interactive graphics.
- **Overdraw risk:** transparent glass tubes over Pals. v1.4: the glass is one sliced sprite over the opaque Pals; the column is ~5% alpha, so overdraw is one transparent layer per tube (at most 17 full-height quads). Sliced sprites need Mesh Type = Full Rect, so the sprite is trimmed to its art bounds before import to keep the empty margin small; keep FX particles few and small. Check with the Overdraw view on the largest level.
- **Text:** World TMP counters share one font material; UI TMP shares one: *(v1.10)* `Fredoka-SemiBold SDF` (static atlas, one material, LiberationSans fallback), so HUD labels batch with each other.

### 13.1 Setup Steps (in order)
Done through Unity MCP. Items marked ✅ were done on 2026-11-28.

1. ✅ **DOTween 1.2.825:** copied with metas from another local project into `Assets/Plugins/Demigiant/DOTween` (includes `Modules/DOTween.Modules.asmdef`), plus `Assets/Resources/DOTweenSettings.asset`. `BootLoader` still calls `DOTween.Init` with the TDD's recycling/capacity values. `UNITASK_DOTWEEN_SUPPORT` is not defined; add it only if UniTask awaiting of tweens is needed.
2. ✅ **TMP Essentials** imported (`Assets/TextMesh Pro`).
3. ✅ **Player settings:** Default Orientation was already Portrait; Active Input Handling = Input System Package. iOS bundle id / signing is out of scope until a device build is needed.
4. ✅ **URP asset (`Assets/Settings/URP_Asset`):** SRP Batcher on, HDR off, MSAA 4x, Main Light shadows off, Additional Lights disabled, Depth/Opaque texture off.
5. ✅ **Layers:** `Pal` (8), `SelectedPal` (9).
   ⏳ **URP_Renderer:** Render Objects feature "SelectedOutline" (Event: AfterRenderingOpaques, Layer: SelectedPal, Override Material: `Outline`). Done in the phase that creates the outline material.
6. ⏳ **Scenes:** Build Settings → `Boot` (0), `Game` (1). Done when the scenes are created.
7. **Pal art import (v1.4, done in the art phase):** FBX Rig = Generic, one shared Avatar, Optimize Game Objects on, Animation Compression = Optimal, Read/Write off, Mesh Compression Medium. Clips named `Idle`, `Hover`, `Land`, `Sleep`, `SleepIdle`, `Reveal`, all loop-correct.
8. **Textures:** ASTC 6x6 (iOS), Max 1024 for Pal textures, mipmaps off for UI.
9. ✅ **UIAtlas** (2026-12-08): `Assets/Art/Atlases/UIAtlas.spriteatlasv2` packs `Art/UI/{Hud,Boosters,Settings,Popups}`, Max 2048, Tight Packing off (9-slice safe), Allow Rotation off (§8.19.3a).

## 14. Testing Strategy
- **Suites (EditMode 1081 tests at v1.9):** Logic.Tests 721, Presentation.Tests 133, Config.Tests 73, App.Tests 77, Editor.Tests 77; PlayMode.Tests 12. *(v1.10: EditMode 1103, PlayMode 14. v1.12: EditMode 1118, PlayMode 14. v1.17: EditMode 1138, PlayMode 15.)* Shared fakes and `LevelDataFactory` live in `GhostPalsSort.Tests.Support`.
- **EditMode Logic (bulk):** `LevelDataFactory` builds levels from compact strings (e.g. `"T4:RRGB|T4:GGBR|T4:|R2:"`, `?` prefix = mystery, `G<slots>:queue=<pals>` giver, `C(r)` covered, `@r` bound color). One behavior per test, Arrange-Act-Assert.
  - Tube rules: each Access/Lock/Supply implementation in isolation; one composer test per table row in §8.2.
  - Rules: top group, valid target matrix, partial placement counts, the top Pals move.
  - Selection: all six tap cases.
  - Lock: normal, color-tube-bound, normal target with a bound color (no lock), reserve never locks.
  - Mystery: reveal on full departure, not on partial, stays revealed after undo, top-at-start revealed.
  - Giver: refill only when visible is empty, counter semantics, place-on-top, close, never an empty target.
  - Covered: not selectable/target, opens on lock of the required color.
  - Undo: single step for a partial move, cleared after irreversible moves, drops the selection first.
  - Extra tube: once, reserve, capacity = target, history kept.
  - Fail: `HasAnyMove`, NoMoves/MovesRestored transitions, timer cancel/elapse, win beats fail.
  - Progression wrap; Validator rules; Solver on known solvable/unsolvable fixtures and budget behavior.
  - Events: `RecordingEventSink` asserts causal order.
- **EditMode Config:** every `LevelDefinition` in `LevelSequence` converts, validates and is solvable (solver budget per level), which makes level QA a test.
- **EditMode Presentation:** `BoardLayout` fit math; mirror bookkeeping helper. v1.4: `ShelfBounds` size/anchor, `BoardBounds` with shelves (a shelf outside the tubes widens the bounds; no shelves = old result). *(v1.9: `BoardBounds` tests go through the shapes overload; new `TubeShapeTests` (slot/spawn/rim/bounds per shape, `TubeShapes.For`), `BoardSettleTrackerTests`, `TravelRouteTests` (straight and over-rims table), `PalLookTests` (Hidden/Revealing/Revealed transitions, pool empty, dimmed, clear mid-wipe, with a recording fake state), `PalLandFeedbackTests` (throttle per tube, configured haptic).)*
- **EditMode Logic/Config (v1.4):** `LevelData` default `Shelves` is empty; `LevelBuilder` → `IBoardReader` exposes shelves in order; `BoardReader` reads them from the attached `LevelData`; `LevelDataConverter` maps `m_Shelves`; a level asset without the field converts with zero shelves; validator and solver results don't change when shelves are added.
- **v1.6:** `LevelValidator` rejects giver slots ≠ 1 and capacity ≠ 1; a 1-slot giver gives "take one, next steps out, close when empty" (existing `GiverQueue` tests with slots 1); `LevelGiverMigration` order (visible top first, then queue) as a pure helper test; `BoardLayout.GiverBounds` size/anchor and `BoardBounds` with a giver; every level in `LevelSequence` still validates and solves after migration; `RevealMaterialPool` hands out up to `RevealPoolSize`, then reports empty, and takes clones back.
- **PlayMode smoke (14 tests; v1.10 adds two settings popup tests, §8.19.4):** load Boot → Game, take level 1's solver solution, feed taps through `IGameSession`, assert the Level Complete popup; Next after a win asserts the saved level index (1); a stuck level shows the No Moves popup and Restart hides it; rapid-tap and undo-spam tests wait on `BoardView.IsIdle` (a condition with a timeout, not fixed seconds), then assert the view mirror matches the model; one test taps two tubes through `InputView` with a virtual mouse (`InputSystem` background behavior set to ignore focus for the test) and asserts the model moved a group.
- **Mocking:** hand-written fakes for `IGameEventSink`, `ISaveService`, `IAudioService`, `IHapticsService`. No mocking framework. *(v1.9)* Shared fakes live in `GhostPalsSort.Tests.Support`; App tests drive systems through a hand-written synchronous `MessageChannel<T>` (publisher + subscriber) instead of a MessagePipe container, and test the fail timer through `Tick(float)`.
- **Running PlayMode tests:** the editor's play-mode start scene is Boot (`PlayModeStartSceneSetter`), which would replace the test runner's init scene. Run PlayMode tests via *GhostPalsSort → Run PlayMode Tests* (`Assets/Tests/Tooling/Editor/TestResultsFileWriter.cs`): it clears the start scene for the run, restores it afterwards and writes a summary to `Temp/test-results.txt`.
- **Selection outline:** URP Render Objects feature "SelectedOutline" on `URP_Renderer` draws the `SelectedPal` layer with `Outline.mat` (`GhostPalsSort/Outline`, inverted hull). Selection sparkle: `SelectionFxView` + one scene ParticleSystem.
- **Release builds:** `Editor/Build/PlayerBuilder` (IL2CPP, size-optimised, managed stripping Low, engine code stripping, LZ4HC player data, ASTC textures). *(v1.60: `StripDebugCanvas` removed with the debug canvas.)*

## 15. Design Patterns Summary
| System | Pattern | Why |
|---|---|---|
| GameSession | Facade | One mutation entry point for views; hides sub-parts |
| Tube rules (Access/Lock/Supply) | Strategy + composition (polymorphism) | Behavior differs per tube and obstacles combine, so composed strategies replace a subclass explosion and `Kind` switches; stateless singletons → zero alloc, cheap solver clones |
| Pal | Plain data (no hierarchy) | Identical behavior for all colors; variation is data in `PalCatalog` |
| Tube rules as shared instances | Flyweight | *(v1.9)* One instance per rule class shared by every tube and solver clone; per-tube data lives on `TubeModel`. Rules are stateless but may mutate the tube passed in (`TryOpen`, `OnTopTaken`) |
| Tube visuals (`ITubeShape`) | Strategy | *(v1.9)* Standard tube vs giver arch geometry chosen once in `TubeView.Setup`; replaces the `m_IsGiver` branches in view, fit and hit test |
| MoveExecutor + UndoHistory | Memento / inverse record | *(v1.9: was called Command)* `MoveRecord` is plain data; `MoveExecutor.Revert` interprets it. One undoable action, so no `ICommand` hierarchy |
| `NullGameEventSink` | Null Object | *(v1.9)* Solver and builder run the executor without events, no `sink?.` checks |
| `BoardReader` | Proxy | *(v1.9)* Stable read view over the current `BoardModel`, masks hidden info; the model no longer implements `IBoardReader` |
| Pal reveal look | State (objects) | *(v1.9)* Hidden / Revealing / Revealed own their material and wipe tween on enter/exit |
| `LevelFlowStateMachine` | State machine (enum + transition table) | *(v1.9)* Wave-template `GameState` style; guarded, tested |
| `IGameSettings` / `PlayerPrefsGameSettings` | Interface + DI-swapped implementation (persistence behind an interface) | *(v1.10)* Views and services read the player switches without knowing about PlayerPrefs; tests use a fake |
| `ConfiguredHapticsService` | Decorator | *(v1.9)* The on/off setting wraps any platform haptics adapter |
| `ILevelStartOverride` (Editor prefs / none) | Strategy via DI | *(v1.9)* Editor-only start override without static state or `#if` in the flow |
| IGameEventSink → MessagePipe | Observer / Adapter | Engine-free logic, decoupled views |
| SelectionMachine | State machine (enum + switch) | Small, explicit, testable |
| LevelBuilder, LevelDataConverter | Factory / Mapper | SO → pure data → model |
| Pools | Object Pool | No runtime instantiate |
| Solver | Strategy-ordered DFS | Fast enough for design-time checks |
| BoardView mirror | Event replay / eventual consistency | Instant logic + animated view under rapid taps |
| `BoardSettleTracker` | Plain state holder (pure C#) | *(v1.9)* The view's sequencing rules (lock after last landing, reveal after departure, win after last completion) extracted from `BoardView` and EditMode-tested |
| Services (Save/Audio/Haptics) | Interface + DI | Swappable, null impls in editor/tests |

## 16. Class Index
| Name | Assembly | Purpose |
|---|---|---|
| `PalColor`, `TubeKind` | Logic | Append-only enums |
| `Pal` | Logic | PalId, color, hidden flag (struct) |
| `TubeModel`, `GiverFeed` | Logic | Tube state and stack; a giver's queue, head and closed flag |
| `BoardModel` | Logic | All tubes + counters |
| `LevelData`, `TubeData`, `PalData`, `ShelfData` | Logic | Immutable level records (`ShelfData` v1.4) |
| `LevelBuilder` | Logic | LevelData → BoardModel |
| `IAccessRule`, `OpenAccess`, `CoveredAccess` | Logic | Selection/receive/open behavior |
| `ILockRule`, `AnyColorLock`, `BoundColorLock`, `NeverLock` | Logic | Lock behavior |
| `ISupplyRule`, `StaticStack`, `GiverQueue`, `SupplyResult` | Logic | Free slots, empty-target, refill/close |
| `TubeRuleComposer` | Logic | TubeData → rule triple |
| `MoveRules` | Logic | Pure rule queries (delegate to tube rules) |
| `MoveExecutor` | Logic | Apply move + consequences |
| `MoveRecord` | Logic | Undo entry (struct) |
| `UndoHistory` | Logic | Record stack + cut |
| `SelectionMachine` | Logic | Two-tap state |
| `MoveFinder` | Logic | Any-move check |
| `GameSession` / `IGameSession` | Logic | Facade |
| `IBoardReader` (`IBoardLayout` + `IBoardState`), `BoardReader` | Logic | *(v1.9)* Read API and its masking proxy |
| `MoveAvailabilityTracker`, `BoosterState` | Logic | *(v1.9)* NoMoves/MovesRestored on change; booster availability + extra-tube flag |
| `MysteryReveal`, `NullGameEventSink` | Logic | *(v1.9)* Reveal rules; Null Object sink |
| `MoveOrdering`, `SolverFrame`, `StateHasher` | Logic | *(v1.9)* Solver move ranking, search frame, visited-state hash |
| `PalColors`, `TubeIds` | Logic | *(v1.9)* Color table size / playable colors; `k_NoTube` |
| `LevelFlowState`, `LevelFlowStateMachine` | Logic | *(v1.9)* Level lifecycle state machine |
| `ILevelDebugNavigation`, `ILevelCatalog` | Logic | *(v1.9)* Debug level jump; level source for the flow |
| `IGameEventSink` | Logic | Domain event output |
| `FailTimer` | Logic | Grace countdown |
| `LevelProgression` | Logic | Index + wrap |
| `IInputGate` / `InputGate` | Logic | Block flags (popup, refit, win) |
| `ILevelFlow` | Logic | Next/Restart for popups *(v1.9: `Load` moved to `ILevelDebugNavigation`)* |
| `ISaveService`, `IAudioService`, `IHapticsService`, `SfxId` | Logic | Service contracts |
| `Solver`, `SolverResult` (record) | Logic | Solvability search |
| `LevelValidator`, `ValidationReport` | Logic | Static checks |
| `*Message` structs | Logic | MessagePipe payloads |
| `LevelDefinition`, `TubeDefinition`, `PalEntry`, `LevelSequence` | Config | Level SOs; `TubeDefinition` is a serializable class |
| `MotionConfig`, `FlowConfig`, `InputConfig`, `BoardLayoutConfig`, `PalCatalog`, `AudioConfig`, `HapticsConfig` | Config | Tuning SOs (`OnValidate` warnings on catalog, audio, levels) |
| `FloatRange` | Config | Serializable min..max pair |
| `LevelDataConverter` | Config | SO → LevelData |
| `RootLifetimeScope`, `GameLifetimeScope` | App | DI roots |
| `BootLoader` | App | Loads Game scene (v1.9: DOTween init moved out); v1.10: hides the loading screen |
| `TweenBootstrap` | Presentation | (v1.9) DOTween init / KillAll entry point |
| `LevelSequenceCatalog` | App | (v1.9) `ILevelCatalog` over `LevelSequence` + converter |
| `ILevelStartOverride`, `LevelStartRequest`, `EditorPrefsLevelStartOverride`, `NoLevelStartOverride` | App | (v1.9) One-shot start request (editor play-level) |
| `ICurrentLevel`, `RosterLevel`, `PinnedLevel` | App | (v1.9) Current level strategy |
| `LevelProgressService` | App | (v1.9) Roster position + save, pending advance |
| `PopupInputBlocker` | App | (v1.9) Input gate per flow message |
| `ConfiguredHapticsService` | App | (v1.9) Haptics on/off decorator |
| `LevelFlowController` | App | Level start and lifecycle orchestration (v1.9: slim) |
| `FailTimerSystem` | App | Ticks FailTimer |
| `MessagePipeGameEventSink` | App | Sink → publishers |
| `PlayerPrefsSaveService` | App | Save |
| `AudioService` | App | Pooled SFX |
| `IosHapticsService`, `NullHapticsService` | App | Haptics |
| `SfxHapticsReactor` | App | Events → SFX/haptics |
| `BoardView` | Presentation | Mirror, message handling, director calls; `ITubeHitTarget` *(v1.9: build moved to `BoardSpawner`)* |
| `BoardSettleTracker` | Presentation | (v1.9) Pure sequencing state: travel/settle, locks, reveals, covers, win gate |
| `BoardSpawner`, `BoardSpawnerSetup` | Presentation | (v1.9) Pools, material sets, reveal pool, tube/Pal/shelf spawn, per-level metrics |
| `PalLandFeedback` | Presentation | (v1.9) Land SFX/haptic throttle |
| `ITubeHitTarget` | Presentation | (v1.9) Board-local point → tube id, used by `InputView` |
| `PalView` | Presentation | Pal facade: animator states, selection, airborne layer *(v1.9: look delegated to `PalLook`)* |
| `PalLook`, `IPalLookState`, `PalHiddenState`, `PalRevealingState`, `PalRevealedState` | Presentation | (v1.9) Reveal State pattern: materials, wipe clone, dimming (states and `IPalLookState` internal; tests via `InternalsVisibleTo`) |
| `PalViewSettings`, `TubeViewSettings` | Presentation | (v1.9) Per-level view tuning structs |
| `TravelRoute`, `MotionSpec` | Presentation | (v1.9) Pure travel path math; motion timing struct |
| `PalMotionDirector` | Presentation | DOTween sequences, fast-forward |
| `TubeView`, `GiverVisual`, `CoverVisual` | Presentation | Tube visuals |
| `TubePartPools`, `ReserveBadgeVisual` | Presentation | (v1.14) Pooled optional tube parts, taken per tube on demand (§8.21) |
| `ITubeShape`, `TubeBody`, `StandardTubeShape`, `GiverArchShape`, `TubeShapes` | Presentation | (v1.9) Tube geometry Strategy; `TubeShapes.For(kind)` |
| `ShelfView` | Presentation | Pooled decorative shelf sprite (v1.4) |
| `ColorLabelVisual`, `TubeCapVisual`, `BackgroundView`, `RevealMaterialPool` | Presentation | v1.6: color label, lock cap, background, reveal wipe material clones |
| `LevelGiverMigration` | Editor | v1.6: multi-slot giver → arch (removed v1.9) |
| `TubeHitTester` | Presentation | Point → tube id |
| `BoardLayout`, `BoardFitter` | Presentation | Fit math + animated refit |
| `InputView` | Presentation | Owns GameControls, forwards taps |
| `HudView`, `SafeAreaFitter` | Presentation | UI |
| `Popup`, `PopupInfo`, `PopupCatalog`, `IPopupService`, `PopupService`, `PopupRoot`, `PopupPresenter`, `LevelCompletePopup`, `NoMovesPopup` | Presentation | (v1.12) Popup system: catalog prefabs created on first show, stacked; presenter opens them from flow messages |
| `LevelBadgeView`, `LevelBadgeStyle` | Presentation | (v1.10) Tier badge sprite, plate-pivoted label, punch |
| `SettingsPopup` | Presentation | (v1.10) Sound / haptics switches, blocks input while open (v1.12: a `Popup`, opened through `IPopupService`) |
| `UiIdleMotion`, `IdleMotionKind` | Presentation | (v1.19: popup show/hide tweens live in `Popup`, no separate `PopupView`) (v1.10) looping idle tween (spin / bob / sway) run while a popup is shown |
| `LoadingScreenView` | Presentation | (v1.10) Boot overlay, hidden by `BootLoader` after the Game scene is up |
| `SelectionFxView` | Presentation | Sparkle + outline layer |
| `ComponentPool<T>`, `IPoolable` | Presentation | Pooling |
| `LevelEditorWindow`, `RosterPanel` (`IRosterQuery`), `BrushPanel`, `LevelHeaderPanel`, `SelectionPanel` + `Tube`/`Pal`/`Giver`/`Shelf`/`ExtraSpot` inspectors, `LevelCanvasDrawer`, `CanvasTransform`, `CanvasBoardGeometry`, `BoardHitTester`, `DragStateMachine`, `BoardPainter`, `LevelEditCommands`, `BrushApplier`, `SerializedTube`, `LevelSchema`, `TubeCapacityRules`, `LevelTally`, `LevelEditorStyles`, `EditorDraw`, `LevelEditorPrefs`, `GhostGlyph`, `PlayLevelOverride`, `PlayModeStartSceneSetter` (v1.9) | Editor | Level tooling |

## 17. Open Questions / Risks
| Risk | Mitigation |
|---|---|
| ToonGhost (trimmed from a box shader) on a skinned ghost: wipe box, toon light and outline may look off; its lit look differs from `Pal_<Color>` so the end of the wipe can pop | Tune `_BoxCenter/_BoxExtents`, light and outline on `Pal_Hidden`; end the wipe with the existing Reveal glow to hide the swap; fallback: instant swap |
| Giver migration changes level difficulty or solvability (L14–18) | Migration re-runs the solver and logs failures; designer re-tunes those levels |
| `WhiteGhost.fbx` has no rig | Kept out of the game unless it is the same mesh with fixes; the rigged `Ghost.fbx` stays |
| Art may not share one rig across 10 characters | `PalCatalog` can hold a per-color prefab; then pools become per color (10 × 10). Decide on art delivery |
| 100 skinned Animators on an older iPhone | Cull Update Transforms, simple clips; fallback: bake idle as vertex animation, or reduce bone count |
| DOTween callback allocations during rapid taps | Accepted per tap (not per frame); verify in the profiler at the checkpoint |
| Solver budget for 10 colors × capacity 8+ | Symmetry folding + heuristics; "Unknown" result shown honestly in the editor; designers keep big levels moderately open |
| Loop detection deferred (GDD jam decision) | Unlimited Undo + HUD Restart; can be added later with the Solver ("no progress reachable") |
| Glass transparency overdraw | v1.4: ~5% alpha glass sprite in front of Pals; measure batches/overdraw on the largest level |
| Placeholder clips (Sleep/SleepIdle/Reveal) on a Generic rig controller (v1.4) | Re-bind their curves to the Animator's transform; replace when Art delivers the clips |
| Two material slots per Pal double the Pal draws (v1.4) | SRP Batcher keeps SetPass low; re-measure against ≤150 batches on Level 18 |
| Render Objects feature setup via MCP | Manual step 13.1-5 if needed |
