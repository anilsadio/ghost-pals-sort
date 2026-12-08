# Ghost Pal Sort — Game Design Document
**Version:** 1.22
**Date:** 2026-12-08
**Status:** Complete — Ready for Architecture Phase
**Source:** Product GDD "Ghost Pal Sort – GDD" (Nov 27, 2026), plus developer decisions made on Nov 28 for the game jam build. Where this document differs from the product GDD, the change is marked **[Jam decision]**.

> **v1.1 (2026-12-03):** Final tube and ghost art arrive (glass tube sprite drawn in front of the Pals, rigged ghost with Idle/Lift/Land clips), and level designers can place decorative **shelves** under tubes (5.4.1, 5.9, 7.4, 8).

>
> **v1.2 (2026-12-04):** Selected Pals rise a little inside their tube (no hover above the rim). A moving Pal leaves through the top of its tube and drops into the target through its top. The top Pal of a group lands first, in the lowest free slot. A revealed Mystery also reveals the hidden Pals directly below it while they share its color. Boosters unlock at level 5; levels 1–4 are onboarding with no boosters. Ghosts are tilted 15° so they read as seen slightly from above, matching the tube art.

>
> **v1.3 (2026-12-07):** Second art drop. The **Pal Giver** is no longer a tube: a stone arch placed anywhere that holds one ghost at a time (5.7.3). Color tubes wear a color **label** around the gold base (5.7.2). The covered tube is a white cloth with a label in the required color (5.7.4). A locked tube gets a **cap** (5.5). Mystery Pals use a scrolling question-mark material and reveal with a bottom-up wipe (5.7.1). New high-res tube and shelf art and a game **background** (8).
>
> **v1.4 (2026-12-07):** Idle is no longer continuous: a Pal plays its idle motion once, holds still for a random 3–5 s, then plays it again (5.8).
>
> **v1.5 (2026-12-07):** "Play this level" in the level editor also plays levels that are not in the roster (test levels), like the bus-lane-sort desk (7.4).
>
> **v1.6 (2026-12-07):** Code-quality pass with no design change. Bug fixes that players or designers can notice: Restart during the win presentation replays the level just won (it used to load the next one); a fail grace of 0 s fails at once instead of crashing; the landing haptic follows `HapticsConfig`; the debug level buttons are hidden in release builds instead of showing and doing nothing; changing a giver's tube type in the level editor keeps its queue. The "Rebuild Sample Levels" and "Migrate Givers To Arch" editor menus are removed (their one-time jobs are done; the first could overwrite authored levels without asking).

>
> **v1.7 (2026-12-08):** UI art drop. The HUD, boosters, settings, end screens, loading screen and app icon follow the new UI references (7.1, 7.6, 8.1). Levels get a **difficulty tier** (Normal / Hard / Super Hard) shown on the level badge (5.10). A **Settings** popup turns sound and haptics on or off, saved on the device (7.6). Booster buttons show a count: Extra tube shows the uses left (1 or 0), Undo shows how many moves can be undone right now (5.6). Game rules do not change.
>
> **v1.8 (2026-12-08):** The board fills more of tall phones: the space kept free for the HUD now follows the HUD's real size, and Levels 17 and 18 use two rows instead of three so their tubes read larger (5.9).
>
> **v1.9 (2026-12-08):** Popups load when first needed instead of living in the game screen. Level Complete and No Moves Left are separate popups; Settings never stays open under an end screen (7.1). No change for the player.
> **v1.10 (2026-12-08):** The level badge and settings sit nearer the top edge and the booster row nearer the bottom, so the board gets more room and reads larger, especially on small levels.
> **v1.11 (2026-12-08):** Moving Pals fly a softer, slower arc that passes in front of the other tubes. They swell a little in the air and shrink back as they drop into the target tube. A soft dust trail follows each flying Pal, and the selection sparkle uses the same soft dust instead of square pixels.
> **v1.12 (2026-12-08):** Flying Pals move at a steady speed, so near moves are quick and far moves take a little longer. Their trail is a light sparkle, like the one on a lifted Pal, instead of large dust clouds.
>
> **v1.13 (2026-12-08):** The question marks on Mystery Pals are 40% smaller (denser pattern over the body).
>
> **v1.14 (2026-12-08):** A revealed Mystery Pal no longer plays a reveal pose: it stays in place and gives a light scale punch (12%, 0.3 s) while the question marks wipe away.
>
> **v1.15 (2026-12-08):** No more question-mark wipe: a revealed Mystery Pal switches straight to its color as the light punch starts (supersedes the v1.3 wipe in 5.7.1).
>
> **v1.16 (2026-12-08):** The reveal wipe is back, top to bottom: the hidden look wipes away from the head down along a wavy bright line, uncovering the Pal in exactly its final color and shading (eyes stay visible throughout), while the dark outline fades out; the light punch plays as it starts.
>
> **v1.17 (2026-12-08):** The lock cap is smaller and sits right on the glass mouth (it used to float above the rim). It now falls stretched, squashes as it lands and springs back; on impact the whole tube, with the Pals inside it, squashes slightly toward its base and wobbles back. Debug shortcuts (editor and development builds): **C** wins the level, **F** fails it.
>
> **v1.18 (2026-12-08):** The cap no longer waits in the air: it appears just above the rim and drops in at once.
>
> **v1.19 (2026-12-08):** Every color has its own Pal face from the artist (same body and animations, a different expression per color) and the artist's body colors: Red, Orange, Yellow, Green (light green), Teal (dark green), Blue, Purple, Pink, White, Black, plus a new 11th color **Brown** (available in the level editor; no shipped level uses it yet). Black, Purple and Brown have light eyes. A Mystery Pal shows a neutral face, so its expression never gives its color away; the real face appears when it is revealed.
>
> **v1.20 (2026-12-08):** Tall Pal Giver (5.7.3). A giver shows 1–4 ghosts stacked in its arch, a number the level designer picks. The arch grows one slot per visible ghost, like a tube, and is a little wider. When the last visible ghost leaves, up to that many step out at once. Existing levels keep one.
>
> **v1.21 (2026-12-08):** Per-tube capacity (5.2, 5.3, 5.6.2, 8). Each target tube has its own capacity, 4–11. A color needs exactly as many Pals as the capacity of the target it will fill: the colors' totals are paired one to one with target capacities, and a Color tube's color must fill its own tube. The level's "target capacity" becomes the **Extra tube capacity** (4–11), the size of the booster's reserve tube; a new target tube in the editor starts at that size. Existing levels play the same.
>
> **v1.47 (2026-12-08):** The on-screen debug previous/next level buttons are gone (they showed over popups); the SRDebugger tab keeps level navigation. The Level Complete reward row sits 136 px lower.

> **v1.46 (2026-12-08):** Onboarding chain, level rewards and the roster loop (6.6, 6.11, 7.1, 10).
> - **Onboarding chain:** levels 1–4 play back to back. Winning level 1, 2 or 3 goes straight to the next level after the win presentation, with no Level Complete screen. Winning level 4 shows Level Complete as usual.
> - **Level rewards:** a level can pay booster stock (Undo, Extra tube) when it is won. The Level Complete screen lists each reward as its icon with the amount next to it; a level with no reward shows nothing there. Level 4's screen shows what levels 1–4 paid together.
> - **Roster loop:** after level 100 the game continues at **level 21** (set in the onboarding config), so the onboarding levels are not replayed. The level number keeps counting (Level 101, 102, ...); a looped level plays and pays exactly like the roster level it repeats. A roster level without a row in the reward config pays nothing.

> **v1.45 (2026-12-08):** Each color has its own tube label art (the eyes differ per color: black eyes on light labels, white on dark ones) instead of one tinted white label; Green uses the light-green label, Teal the dark-green one. The Color Tube unlock popup shows the red label.

> **v1.44 (2026-12-08):** New game logo (witch-hat ghost holding the "GhostPal Sort" sign) as the app icon; the Level Completed popup shows the cheering witch-hat ghost with stars.

> **v1.43 (2026-12-08):** The game runs at the display's refresh rate (120 Hz on ProMotion iPhones).

> **v1.42 (2026-12-08):** A moving Pal never flies up into the top HUD (level badge, buttons): its arc peaks inside the play area, flattening near the top row when needed, but still clears the tube rims.

> **v1.41 (2026-12-08):** A moving Pal leaves at full pace and only slows a little as it drops into the target (no slow start).

> **v1.40 (2026-12-08):** Pal animations blend into each other over a short moment instead of snapping.

> **v1.39 (2026-12-08):** The tutorial's check and cross are the brighter ones from the studio's other games (a matching glossy green check and red cross).

> **v1.38 (2026-12-08):** The flight trail's dust is a puffy cloud instead of a soft round blur.

> **v1.37 (2026-12-08):** A moving Pal flies a higher, rounder arc and more slowly, easing in and out more softly (it used to look fast and nearly flat).

> **v1.36 (2026-12-08):** Tutorial for the first two levels (the onboarding hand, red cross and green check are delivered).
> - **Level 1:** a hand points at the left tube and taps in place, with "Tap the left tube to pick up the Pals" under the board. Only that tube answers taps. Once the group is lifted, the hand moves to the right tube: "Tap the right tube to drop them in". Only that tube answers. After the move the hand and text go away.
> - **Level 2:** no hand. "Only move Pals onto the same color" stays under the board. Whenever a group is lifted, every other tube shows a green check above it if the group may go there, a red cross if not; the marks clear when the group drops or moves. All taps work as normal.
> - It shows every time levels 1 and 2 are played (restart included). Texts and steps live in a tutorial config.

> **v1.35 (2026-12-08):** Reserve tubes have no badge any more (the orange placeholder is gone). The Extra tube's new tube stands on a shelf of natural width, unless a level shelf already runs under its spot. Once the Extra tube is used in a level, its button stays passive with no count badge; the stock count comes back on the next level.

> **v1.34 (2026-12-08):** A moving Pal never passes through a tube wall: it rises straight out of its tube until its whole body is above the rim, flies its arc, and drops straight down into the target from right above its mouth (before, it slid in at an angle, crossing the rim).

> **v1.33 (2026-12-08):** The level roster is now 100 levels (the level design branch's levels 1–100). The New Item Unlocked popups follow where each obstacle first appears in it: Mystery Pal level 9, Covered Tube 19, Pal Giver 31, Color Tube 53.

> **v1.32 (2026-12-08):** The selection sparkle rises from under each lifted Pal's feet instead of its middle.

> **v1.31 (2026-12-08):** Booster inventory (5.6). Undo and Extra tube are now counted items the player owns, saved on the device. A new player starts with 5 Undo and 3 Extra tube (config). Each Undo spends one Undo; each Extra tube spends one Extra tube. Stock does not refill in play (no coins, no rewards); it is only added through the designer's inventory window in the editor and the debug menu. The badges show the stock (Undo badge: Undos owned, up to 99 / "99+"; Extra badge: Extra tubes owned). At 0 the badge shows 0 and the tap does nothing; nothing else changes. The rest stays: the buttons still go passive when there is nothing to undo or the level's one Extra tube is used (the badge stays, showing the stock; the passive Undo and Extra art now carry the badge circle in muted tones), Extra tube is still once per level, boosters still unlock at level 5.

> **v1.30 (2026-12-08):** The New Item Unlocked popup shows a short description under the obstacle's name, written per obstacle in the milestone config. Mystery Pal: "Some Pals are hiding in disguise; clear the ones above them to see their true colors!" Color Tube: "This tube only takes Pals of its color, so save it for the right crew!" Covered Tube: "This tube is under wraps; complete the color on its tag to lift the cloth and see what's inside!" Pal Giver: "Pals pop out of this stone arch one at a time; move them out to make room for the next!"

> **v1.29 (2026-12-08):** New Item Unlocked popup. When a level that introduces an obstacle starts for the first time, a popup shows before play: the "New Item Unlocked" title art at the top, the obstacle's picture in the middle with its name under it, and "Tap to continue" at the bottom instead of a button (tap anywhere closes it). It reuses the Level Completed popup's layout. The board does not take input while it is open. Each obstacle's popup shows once per player (saved). A milestone config lists the obstacle, its level, its picture and its name: Mystery Pal (level 5, the hidden Pal picture), Color Tube (level 8, the label art tinted red), Covered Tube (level 11, the covered tube art), Pal Giver (level 14, the giver arch art).

> **v1.28 (2026-12-08):** A completed tube's Pals stay where they are and fall asleep (dim) in place; they no longer sink, so the tube looks full right up to its cap.

> **v1.27 (2026-12-08):** The Pal Giver arch is larger (about 22% wider and taller), so the Pal inside has room.

> **v1.26 (2026-12-08):** The Pal Giver's remaining count sits inside the arch's top plate, sized to fit it, in Fredoka.

> **v1.25 (2026-12-08):** Selection feedback. Every lifted Pal of the group gets its own sparkles (was one burst at the group's middle). The stray yellow arc across a selected Pal's chest is gone. A selected Pal gets a dark outer outline like the Mystery Pal's (was a thin yellow one).

> **v1.24 (2026-12-08):** Color labels sit like a collar. On a Color tube the label's ribbon wraps the middle of the gold base and the tag hangs in front of the base, below it. On a covered tube the ribbon is as wide as the cloth and centered, so it wraps the tube with no glass showing at its sides. Labels stay still: the old glow that pulsed behind a Color tube's label while its color was inside, and the dimmed label otherwise, are gone. The loading screen uses the new GhostPal Sort art (moon, witch-hat ghost logo, "Loading...").

> **v1.23 (2026-12-08):** Shelves stretch. The level designer sets each shelf's width, from its natural width (the narrowest) up to 4 times that; the shelf's rounded ends keep their shape and only the middle stretches. In the level editor a new shelf appears at the top right of the board, in the empty HUD band, so it is easy to grab and drag.

> **v1.22 (2026-12-08):** A color may fill several tubes (5.2, 5.5). A tube full of one color locks at once if the rest of that color can still be placed: the Pals of that color not yet locked, minus this tube, add up exactly to the capacities of other open target tubes where the color may lock (or nothing is left). With 6 yellows and targets 4 and 6, a full 4-tube does not lock (the other 2 fit no tube) and stays usable. With 10 yellows, the 4-tube locks when it fills (the other 6 fit the 6-tube), and the 6-tube locks when it fills. A color counts as done when its last Pal locks. Each color's total must be the sum of some target tubes' capacities, each tube used by one color only (10 = 4 + 6). A Pal Giver can show 1–6 ghosts (was 1–4).
---

## 1. Executive Summary

Ghost Pal Sort is a mobile sort puzzle. The player taps to move same-colored Ghost Pals between tubes until every color is gathered and locked in its own tube. It plays like classic ball sort, but each color is a separate ghost character with its own pose, gaze and out-of-sync idle animation, so the board feels alive.

This build is made for a game jam (product + art + dev). It ships the full core mechanic, four obstacles (Mystery Pal, Color tube, Pal Giver, Covered tube), two boosters (Undo, Extra tube), a Unity level editor and 15–20 sample levels. There is no monetization, no SDK, no analytics and no backend. It is just the game.

## 2. Core Concept

- **Genre:** Casual puzzle / sort puzzle (ball-sort family).
- **Core fantasy:** Bringing lonely ghost friends back together. Each completed tube is a group of the same Pal falling asleep together.
- **Unique selling points:**
  - Characters instead of balls. Each color has its own personality (pose, gaze, accessory).
  - No two Pals on screen ever move in sync. The board reads as a living crowd.
  - Responsive two-tap control that keeps pace with fast players. Taps are processed during animations.
  - Obstacles that add hidden information (Mystery Pal, Pal Giver, Covered tube) and constraints (Color tube).
- **References:** Kitty Sort (character-based sort, shared idle motion set), Ball Sort Puzzle, Bird Sort (group moves). Figma: "Ball Sort Game Jam – References".
- **Differentiation:** Groups always move together with partial placement, separate target and reserve tube types, and a ghost theme with out-of-sync animation.

## 3. Target Audience & Platform

- **Audience:** Casual mobile players, all ages (4+ rating). No violence or text-heavy content.
- **Platform:** iOS (iPhone), portrait only. The game must also be fully playable in the Unity Editor Game view (portrait 9:19.5 reference).
- **Minimum device:** iPhone XR / iOS 15 or newer class. Target 60 FPS.
- **Session:** One level takes 1–4 minutes. Sessions are short and repeatable.

## 4. Core Gameplay Loop

```
App start → load saved level index → Level Play
Level Play:
  Waiting ──1st tap on selectable tube──▶ Selected (group lifted)
  Selected ──2nd tap valid target──▶ Travel & settle ──▶ Waiting
  Selected ──2nd tap non-valid tube with Pals──▶ Selected (selection switches)
  Selected ──2nd tap off-tube / same tube / locked tube──▶ Waiting (group drops back)
  After each move resolves:
    - a target tube full of one color (allowed to lock, and the rest of the color still placeable; v1.22) → lock + completion animation
    - all colors locked → Level Complete (after last completion animation)
    - no valid move exists → 2 s grace → Fail ("No moves left")
Level Complete → Next → next level (wraps to level 1 after the last)
Fail → Restart → same level from its initial state
```

## 5. Game Mechanics

### 5.1 Terms

| Term | Meaning |
|------|---------|
| Pal | The sorted character; one character per color |
| Group | Same-color, revealed Pals stacked at the top of a tube; always moved together |
| Selection | The group lifted by the first tap |
| Capacity | How many Pals a tube holds |
| Target tube | Collects one color; locks when full of one (allowed) color and the rest of that color still fits other open tubes exactly (v1.22) |
| Reserve tube | Short tube (1–3 slots, or the level's Extra tube capacity when created by the Extra tube booster) for room to move; never locks; has an indicator |
| Locked tube | A target tube completed with one color; its Pals can't move and it can't be a target |
| Move | Moving a group from one tube to another, including partial placement |

### 5.2 Controls (two-tap)

| Tap | Where | Result |
|-----|-------|--------|
| 1st | An unlocked, uncovered tube with Pals (anywhere on the tube) | The top group lifts one by one; outline + sparkle + hover animation |
| 1st | Empty tube, locked tube, covered tube, or outside the tubes | Nothing. No selection, no feedback |
| 2nd | Valid target | The group moves; Pals that don't fit return to the source tube |
| 2nd | Non-valid tube with a selectable group | The selected group drops back; the tapped tube's group lifts (same as its 1st tap). Drop and lift play **at the same time** |
| 2nd | Outside the tubes | Group drops back into its own tube |
| 2nd | Same tube, locked tube, covered tube, or an empty-but-invalid tube | Group drops back into its own tube |

- **Touch area:** The whole tube body plus a small margin (tunable). Tapping the bottom Pal of a tube selects that tube's top group.
- **Taps during animation (critical):** Input is never blocked by animations. Every tap is applied to the game state immediately. Running animations are fast-forwarded (sped up by a tunable multiplier) so the view catches up with the state. The player can chain moves as fast as they tap.
- **Input blocking:** Input is blocked only while the Level Complete or Fail screen is shown, and during the Extra tube board-refit transition (≤ 0.4 s).

### 5.3 Move rules

- **Selection:** Always the whole group at the top of a tube (all contiguous same-color, revealed Pals from the top). There is no single-Pal selection.
- **Valid target** (excluding the source tube itself):
  1. An empty tube (target or reserve; a Pal Giver can never be empty-and-open, see 5.7.3), **or**
  2. A tube whose top Pal has the selected color and that has at least 1 free slot.
- Locked tubes and covered (not yet opened) tubes are never valid targets.
- **Partial placement:** If the target has fewer free slots than the group size, as many as fit go to the target and the rest return to the source. This counts as one move. The **top** Pals of the group go; the lower ones stay.
- **Reserve tubes** follow the same rules: valid target when empty or top-matching with room, and their top group is selectable.

### 5.4 Tubes

| Property | Target tube | Reserve tube |
|---|---|---|
| Purpose | Collect all Pals of one color | Room to move |
| Capacity | 4–11, set per tube *(v1.21; before: 4–10, shared by all targets)* | 1–3 (level data); Extra tube booster creates one at the level's Extra tube capacity |
| Filled with one color | Locks and plays completion if the rest of its color can still be placed (v1.22; if the color is allowed to lock here, see Color tube) | Nothing happens; stays usable |
| Look | Standard tube | Standard tube + reserve indicator (distinct base/badge, final look by Art) |

- **Position:** Each tube's position is set freely in the level editor (dragged with the mouse). There is no fixed grid. **[Jam decision]**
- **Capacity scaling:** The tube grows with capacity (height = capacity × slot height). *(v1.1: the tube is the `Tube.png` art, 9-sliced: gold base and rim keep their size, the glass column stretches.)* Large boards (tall tubes, many tubes) are scaled down as a whole by the board fit (5.9), so they never overflow the safe area.
- **Pal count rule (v1.22):** Each color's total (counting tube contents, Mystery Pals and Pal Giver queues) is the sum of the capacities of one or more target tubes, and no tube is counted for two colors: with targets of 4, 6 and 6, the colors can be 4, 6 and 6, or 10 and 6. A Color tube's color fills only its own tube, so that color's total equals the tube's capacity. More target tubes than needed is fine.
- **Target count rule:** Usually one or two more target tubes than the Pal count rule needs (rarely three). Any color can fill any normal target. Which targets stay empty depends on play. *(v1.22: "targets ≥ colors" is gone, because a color may take several tubes.)*
- **Lock trap (v1.22, intended):** the lock check looks only at the tube's own color. With 10 yellows, 6 blues and targets 4, 6 and 10, filling the 4-tube with yellow locks it (the other 6 yellows fit the 6-tube), but now yellow and blue both need the 6-tube and the level can no longer be won. The lock clears undo, so the player restarts. Level design avoids such boards or uses them on purpose; the level editor shows a yellow warning on a tube that sets such a trap (it never blocks saving).
- **Colors:** The game ships with 10 Pal colors/characters. A level uses up to 10.
- **Glass in front (v1.1):** The tube's glass is drawn in front of the Pals inside it, so they read as sitting in the tube. The gold base covers the bottom of the lowest Pal. Lifted, hovering and traveling Pals are drawn in front of every tube, so a flight never goes behind another tube's glass.

#### 5.4.1 Shelves (v1.1)
- A shelf is **decoration**: a grey shelf (`Shelf.png`) the level designer places under tubes in the level editor. It is never added automatically.
- **Fixed size:** about 1.5 tube widths wide (the art's own proportions, 366×154); it does not stretch. A level can have any number of shelves (usually 0–4).
- **Position:** free, dragged like tubes. The shelf's position is the middle of its top edge, so a tube placed at the same height stands on it.
- **No gameplay:** shelves can't be tapped, don't block taps, and don't matter to moves, validation or the solver. They are drawn behind tubes and Pals.

### 5.5 Completion, locking, level end

A target tube locks the moment it holds `capacity` Pals, all of one color, that color is allowed to lock there (5.7.2), **and** the rest of that color can still be placed (v1.22): the Pals of that color not yet locked, minus this tube's, add up exactly to the capacities of some other open target tubes where it may lock, or none are left. A color is done when its last Pal locks. Order of events:

1. The last Pal lands. The completion animation starts directly, without returning to idle.
2. Completion animation plays. Default: falling asleep, Pals fall asleep one by one at short staggered intervals.
3. Pals dim and sink slightly into the tube. This is the permanent locked look (sleep idle at random phases).
   - *(v1.3)* A **cap** (`TubeCap.png`, gold lid with a purple gem) drops onto the tube's rim with a small bounce while the Pals fall asleep. A locked tube keeps its cap. *(v1.17: the cap falls stretched, squashes on landing and springs back; the tube and its Pals squash slightly with the impact.)*
4. The tube can no longer be selected or be a target. Logically this is true from the moment of the move, not after the animation.

A tube does **not** lock if it is a reserve tube, if it holds one color below capacity, if it is a normal target filled with a color that owns a Color tube, or if the rest of its color could not be placed any more (v1.22: with 6 yellows and targets 4 and 6, a full 4-tube of yellow stays open and usable, because the other 2 fit no tube; with 10 yellows it locks, because the other 6 fit the 6-tube).

**Level complete:** When every color in the level is locked. Unused tubes don't need to be filled; reserves are empty automatically. The Level Complete screen opens after the last completion animation finishes.

**Fail ("No moves left") [Jam decision]:** After every resolved move (and after level start), the game checks whether *any* selectable group has *any* valid target. If none exists:
- A 2.0 s grace timer starts (tunable). Taps on tubes do nothing during it, because there are no valid moves.
- If the player uses Undo or Extra tube during the grace period, the timer is cancelled and play continues.
- When the timer ends, the "No moves left" screen opens. The only option is Restart.
- Loop detection (moves exist but nothing can progress) is **not** implemented in this build. The product GDD asked for it; it is deferred. Because Undo is unlimited, the player can always back out of a loop or press Restart in the HUD.
- The check uses the true state, including hidden Mystery colors. A move is valid regardless of what the player can see.

### 5.6 Boosters

**Unlock (v1.2):** Levels 1–4 are onboarding: the Undo and Extra tube buttons are hidden and the boosters do nothing. They unlock at level 5 (`LevelSequence.BoosterUnlockLevel`). The onboarding flow (hand pointer, red cross, green checkmark) is being prepared; those three assets are pending with Art.

**Inventory (v1.31):** Undo and Extra tube are counted items the player owns, saved on the device. A new player starts with 5 Undo and 3 Extra tube (config). Stock never refills in play (no coins, no rewards); it is only added through the designer's inventory window and the debug menu.

**Counter badges (v1.31):** each button's badge shows the stock: Undo the Undos owned (up to 99, "99+" above), Extra tube the Extra tubes owned. At 0 the badge reads 0 and a tap does nothing. A button still switches to its *passive* (greyed) art when there is nothing to undo (empty history; an irreversible move clears the history, so the player sees why Undo went grey) or the level's one Extra tube is used, and the badge stays, showing the stock.

Both boosters are available in the HUD from level 5. **(v1.31)** Each use spends one from the stock; Extra tube is still once per level. Boosters are **not** offered on the fail screen.

#### 5.6.1 Undo
- Takes back the last move, including a partial placement, in one step.
- Each Undo spends one Undo from the stock (v1.31); it needs history and stock.
- **Irreversible moves:** A move during which a tube locked, a covered tube opened, a Pal Giver released new Pals, or a Pal Giver emptied for good (its door closed) cannot be undone. After such a move, the history is cleared, so earlier moves can't be undone either.
- A revealed Mystery Pal stays revealed after undo, even when Pals are put back on top of it.
- Undo while a group is selected: the selection drops back first, then the undo applies.
- Undo button is disabled (dimmed, no action) when the history is empty; with stock 0 a tap does nothing (v1.31).
- Undo plays the reverse travel animation (same stagger/phase rules) and accepts fast repeated taps like normal moves.

#### 5.6.2 Extra tube
- Adds one empty **reserve** tube with capacity = the level's **Extra tube capacity** (4–11, set in the level editor; v1.21). It never locks.
- Once per level, and each use spends one Extra tube from the stock (v1.31); with stock 0 a tap does nothing. After use, the button is disabled for the rest of the level. Restart resets the once-per-level use, not the stock.
- Placement: each level defines an **Extra tube spot** (a position set in the level editor). The new tube appears there with a spawn animation.
- The board then refits (5.9). If the board's bounds change, all tubes smoothly slide/scale to their new screen positions (≤ 0.4 s). Pals move with their tube. A selected (lifted) group moves with its tube.
- Using Extra tube cannot be undone, and it does not clear the undo history.

### 5.7 Obstacles

#### 5.7.1 Mystery Pal
- A Pal whose color is hidden: colorless silhouette + question mark. *(v1.3: grey ghost with a dark outline and a slowly scrolling question-mark pattern over the whole body, like `HiddenPal.png`.)*
- **Reveal:** When it becomes the top Pal of its tube, i.e. when the last Pal above it lands in another tube. A glow effect plays as it changes to its color. *(v1.3: the question pattern wipes away from the bottom up with a wavy white edge, uncovering the Pal's color.)*
- **Reveal chain (v1.2):** Hidden Pals directly below it that share its color reveal at the same moment (and at level start). The chain stops at the first Pal of another color or a revealed Pal; the revealed run is one group.
- At level start, Mystery Pals that are already on top are shown revealed. Level data should avoid this.
- **Selectability:** A hidden Mystery Pal is never part of a group and can never be selected. A group stops at the first hidden Pal.
- **Partial placement:** If part of the group returns to the source, the Mystery Pal below stays hidden.
- **Undo:** It stays revealed (5.6.1).
- A Mystery Pal's true color counts toward the color totals and fail check.
- Locking uses true colors. A tube can lock while a Mystery Pal of the right color is still hidden at its bottom. When it locks, every hidden Pal inside is revealed (with the reveal glow) before the completion animation.

#### 5.7.2 Color tube
- A target tube bound to one color: tinted in that color and/or showing that color's symbol. The symbol glows while at least one Pal of its color is inside.
- *(v1.3)* The color is shown by a **label** (`Label_White.png`, a ghost-shaped tag on a ribbon) tinted in the bound color. The ribbon wraps around the gold base, in front of the tube and of the Pals in it. The label glows while at least one Pal of its color is inside.
- Pals of any color may be placed in it for room to move. It only locks when filled with its own color.
- A color that owns a Color tube can lock **only** in that tube. A normal target filled with that color does not lock and stays usable.
- At most one Color tube per color per level.

#### 5.7.3 Pal Giver
*(v1.3: reworked. The giver is not a tube any more.)*
- A **stone arch** (`PalGiver.png`) that the level designer places anywhere on the board, like a tube. It holds a fixed queue of Pals (order fixed in level data). Upcoming colors are unknown to the player.
- **Visible ghosts (v1.20):** the level designer sets how many ghosts the arch shows, 1–6 (default 1; v1.22: was 1–4). They stand stacked inside the arch, shown in their colors (a giver never shows Mystery Pals). The arch is as tall as that many slots: the stone base and top block keep their size and the pillars stretch, like a tube. Only the top ghost can be taken.
- **Use:** tap the arch to select that ghost, then tap a valid target, as with a tube top. Its group is always that one ghost.
- **Next ghosts:** when the last visible ghost leaves, up to that many Pals of the queue step out into the arch at once (counts as "giver released Pals", see Undo). Taking only some of them refills nothing.
- **Nothing goes in:** the arch is never a target. Pals can't be put back into it.
- **Counter:** the top block of the arch shows how many Pals are still waiting inside (the ones in the arch not included). It shows 0 while the last ghost stands in the arch.
- **When empty:** the arch stays empty, the counter disappears, and it can't be used or targeted again.
- A giver never locks with a color and doesn't count toward the target count.
- *(Before v1.3 a giver was a tube with 1–4 visible slots. Levels that used more slots are converted to the one-ghost arch: the visible Pals go back to the front of the queue in the order they would have been taken.)*

#### 5.7.4 Covered tube
- Any tube (target, reserve or color tube) whose top is covered by a cloth carrying the symbol of a **required color**. Its contents (any Pals, including Mystery) are hidden.
- *(v1.3)* The cloth is `CoveredTube.png`: a white sheet with a gold ring under its round top, covering the whole tube and stretching with its height. The required color is shown by a **label** (`Label_White.png` tinted in that color) hanging on the cloth. On opening, the cloth and its label lift and fade.
- **Before opening:** It can't be selected and can't be a target. It doesn't count as "empty".
- **Opening:** When the required color locks in any target tube, the cloth lifts with an animation and the contents become visible and playable. The move that caused this is irreversible (Undo).
- The required color must be lockable without this tube's contents (validated by the editor solver).

### 5.8 Pal characters and animation rules

**Global rule:** No two Pals on screen make the same motion on the same frame. This includes same-colored Pals, Pals in one selected group and Pals landing in the same tube.

| State | What happens | Asynchrony rule |
|---|---|---|
| Idle | Shared idle motion set (final set by Art; ideas: hem ripple, blink/eye roll, gentle float). *(v1.4: plays once, then the Pal holds still for a random `IdleRestMin`–`IdleRestMax` (3–5 s), then plays again.)* | Random start phase per Pal + small random speed variation; each Pal gets its own rest length and may start mid-rest |
| Lift | Group rises a little inside its tube (`SelectLift`; v1.2, was above the rim) | Top Pal first, the rest follow one by one after `StaggerDelay` |
| Hover | Outline + sparkle + "selected" animation | Random phase per Pal |
| Travel | Up out of the source, across above both rims, straight down into the target (v1.2) | The top Pal leaves first and lands in the lowest free slot; the rest follow one by one |
| Land / settle | Drop in, small squash, back to idle | Each landed Pal gets a new random phase |
| Return | Drop back into the source (deselect or overflow) | Same as land |
| Completion | Falling asleep | Pals fall asleep one by one at short intervals |
| Locked | Dimmed, sunk slightly, sleep idle | Random phase |
| Reveal (Mystery) | Glow + silhouette → color | — |

- **Implementation rule:** On every spawn and every landing, start the animation clip at a random normalized time in [0,1) and apply a small random speed multiplier (tunable range).
- `StaggerDelay` (lift/land delay between Pals in a group) is one tunable value in config.
- **Fast-forward:** When a new tap arrives while animations run, in-flight animations play at `FastForwardMultiplier` until they finish.

### 5.9 Board fit and camera

- Orthographic camera, portrait. Level positions are in board units.
- **Board fit:** Board bounds = union of all tube bounds (including tall tubes), giver arch bounds (v1.3) and all shelf bounds (v1.1). The board root is uniformly scaled and centered to fit the device safe area minus HUD margins (top bar, bottom booster bar). It runs on level load and after Extra tube (animated). The HUD margins follow the HUD's real height, which scales with screen width, so tall phones give the board more room (v1.8). Levels with tall tubes keep to two rows so the board is not shrunk to fit three stacked rows (v1.8).

### 5.10 Level difficulty tiers (v1.7)
- Each level has a tier: **Normal**, **Hard** or **Super Hard**. It is set per level in the level editor (level header) and saved in the level asset.
- The tier is a **signpost only**: it changes the level badge at the top of the screen (plain badge, "HARD" badge with one skull, "SUPER HARD" red badge with three skulls), and a Hard or Super Hard badge gives a short punch when the level starts. Rules, boosters and fail conditions are the same for every tier.
- **Initial tiers** were seeded from the solver: levels 1–4 (onboarding) stay Normal; of the remaining levels, the ones the solver had to search hardest (most explored states) are Hard (about the top quarter) and the hardest two are Super Hard. Designers can change any tier in the editor afterwards.

## 6. Game Systems

### 6.1 Board / Level State
- **Purpose:** Pure model of all tubes, Pals, obstacle state, booster usage.
- **Data:** Tubes (type, capacity, color binding, cover state, giver queue), Pals (true color, hidden flag), locked flags.
- **Outputs:** State-change messages (move applied, tube locked, Pal revealed, cover opened, giver refilled, level won, no-moves).

### 6.2 Move / Rules System
- **Inputs:** `Tap(tubeId | none)`.
- **Logic:** Two-tap selection state machine (Waiting / Selected), move validation, partial placement, reveal, lock, cover opening, giver refill, win check, no-move check.
- **State machine:** Waiting ⇄ Selected. Travel is a view concern; logic is instant.

### 6.3 Undo System
- Move history stack with partial-placement records. Cleared on irreversible moves.

### 6.4 Booster System
- Undo availability, Extra tube once-per-level flag, adds a reserve tube, triggers board refit.

### 6.5 Fail Timer
- Starts a 2 s grace when no move exists. Cancelled by Undo/Extra tube. Raises Fail when it runs out.

### 6.6 Level Progression & Save
- Ordered level list (SO). Current level index saved locally (PlayerPrefs). *(v1.46)* The saved index keeps counting past the roster: after the last roster level play continues at the **loop start level** (21) and cycles 21–100, while the HUD keeps counting (Level 101, ...). A looped level is the roster level it repeats, reward included.
- Restart re-creates the level from its definition. Level progress inside a level is not persisted; quitting mid-level restarts it.

### 6.11 Onboarding chain and level rewards (v1.46)
- **Onboarding config:** the chain length (4: levels 1–4) and the loop start level (21).
- **Chain:** a won level 1–3 moves on to the next level as soon as the win presentation ends; no Level Complete screen, input stays blocked until the next level starts. Level 4 ends the chain and shows Level Complete. A pinned editor test level is never part of the chain.
- **Level reward config:** one row per roster level number, each row a list of (item, amount) lines; items are the inventory items (Undo, Extra tube). Exact match only: a level without a row pays nothing. A looped level uses the row of the roster level it repeats.
- **Paying:** the reward goes into the inventory when the win presentation ends (once per won level, saved at once). The Level Complete screen shows everything paid since the last Level Complete screen, summed per item, so level 4 shows the whole chain's reward. Nothing paid → no reward row.
- **Starter table:** every 4th level (4, 8, ..., 100) pays 1 Undo and 1 Extra tube; other levels pay nothing.

### 6.7 Pal Animation / Presentation
- Per-Pal visual state machine (Idle, Lift, Hover, Travel, Land, Return, Completion, Locked, Reveal). Command queue with fast-forward. Random phases.

### 6.8 Audio & Haptics
- SFX service with clips defined in a config SO: lift, land, return, lock, reveal, cover open, giver refill, win, fail, button. Missing clips are silent.
- iOS light haptic on land and lock, stronger on win. Toggleable in config.

### 6.9 Level Editor (Editor-only)
- See 7.4.

## 7. UI/UX Flow

### 7.1 Screen inventory
0. **Loading screen (v1.7):** the GhostPal Sort logo, moon and "Loading..." art cover the screen while the game scene loads, then fade out when the first level is on screen.
1. **Gameplay** (only scene screen): board + HUD. *(v1.7 layout, from the UI reference.)*
   - Top centre: the **level badge** ("Level N"), in the art of the level's difficulty tier (5.10).
   - Top right: **Settings** (gear) button, opens the Settings popup (7.6).
   - Bottom row, left to right: **Extra tube** (+tube icon, uses-left badge), **Undo** (uses badge), **Reset** (yellow, restarts the level at once). Undo and Extra tube are hidden in onboarding levels 1–4 as before; Reset is always there, centred when it is alone.
   - *(v1.47)* No on-screen debug buttons; level navigation is in the SRDebugger Options tab (editor and development builds).
2. **Level Complete screen:** full-screen purple backdrop, "Level Completed!" title, the happy witch-hat ghost in front of a slowly turning golden flare, green **Continue** button (goes to the next level). *(v1.46)* Between the ghost and Continue, a centred row of rewards: each item's icon with its amount beside it (like "🪙 20  🧵 5" in the reference); hidden when nothing was paid. Not shown after onboarding levels 1–3 (6.11).
3. **No Available Moves screen:** full-screen purple backdrop, "No Available Moves!" title, the crying ghost, red **Retry** button (restarts the level).
4. **Settings popup (v1.7):** see 7.6.

There is no main menu or level select. The app boots straight into the saved level. **[Jam decision]**

### 7.2 Navigation
`Boot → Gameplay(level N)`; `Level Complete → Next → Gameplay(N+1)`; `Fail → Restart → Gameplay(N)`; HUD Restart → Gameplay(N) at any time (no confirmation).

### 7.3 Transitions
- Level load: fade/scale-in of tubes (short, ≤ 0.5 s). Popups: scale + fade in.
- HUD Restart: instant reload with the same intro.

### 7.4 Level Editor (Unity EditorWindow)
Product will keep using it after the jam, so it must be easy to use.
- Left column: the **Roster** (levels in play order; reorder with Up/Down, add, duplicate, remove) and **Not in roster** (test levels; add to roster or delete). *(2026-12-01)*
- Scene-style canvas with a phone frame (iPhone 9:19.5) placed exactly as the game fits the board to the screen, HUD areas shaded. *(2026-12-01: frame follows the runtime fit)* Tubes are **dragged with the mouse** to any position. Snapping is optional (toggle).
- Brush row: select, one brush per color (shown as a ghost with how many the level holds; v1.21: the validator reports colors that match no tube) and an eraser. One click paints: an empty slot adds a ghost on top, a ghost is repainted; right-click removes a ghost. *(2026-12-01)*
- Selecting a ghost shows only its states (color, a **Mystery** tick box, remove); selecting a tube shows only the tube's states: type (Target / Reserve / Pal Giver), position, capacity, Color tube color (optional), Covered required color (optional), giver queue. *(2026-12-01)* *(v1.3: a Pal Giver is drawn as the arch and has no capacity or visible-slot setting, only its position and queue.)*
- Draggable **Extra tube spot** marker.
- **Shelves (v1.1):** an "Add shelf" button in the level header places a shelf under the selected tube (or at the view center). On the board, shelves are drawn with the shelf art and dragged like tubes (snap applies). Selecting a shelf shows its states (position, remove); Delete removes it.
- Level settings: Extra tube capacity (v1.21; was the shared target capacity), color count (derived), id/name. Each target tube's capacity is set on the tube (4–11); a new target starts at the Extra tube capacity.
- **Validation** (live, blocks save only with explicit override): each color total is a sum of distinct target capacities (v1.22), a Color tube's color total = its capacity; Color tube colors unique; covered required colors exist; reserve capacity 1–3; giver slots 1–6 *(v1.3: a giver had exactly 1 visible slot; v1.20: 1–4, set in the tube inspector; v1.22: 1–6)*.
- **Solver check:** "Check solvable" button runs a solver on the true state (respecting giver order and cover opening) and reports solvable/unsolvable + move count of a found solution.
- "Play this level" button: enters Play Mode on that level. *(v1.5: works for levels outside the roster too. Such a test level shows "Test" as its level label, has boosters unlocked, and never changes saved progress; Restart replays it, Next goes on to the first roster level.)*

### 7.6 Settings popup (v1.7)
- Opened by the gear button. A lilac panel with a round **X** button at its top-right corner and two toggle buttons: **Sound** (speaker / crossed speaker) and **Haptics** (vibrating phone / still phone).
- Each tap flips the setting at once and plays the tap feedback (a haptic only when turning haptics on). Both settings are saved on the device and default to on.
- Sound off silences every sound effect; haptics off stops every vibration (on top of the project-wide `HapticsConfig` switch).
- While the popup is open, taps on the board are ignored. Closing it (X or tapping outside the panel) returns to the game. The popup closes by itself if the level ends or restarts.
- **Not used (v1.7):** the Pause art (the game has no timer to pause) and the "New Item Unlocked" art (there are no unlockable items yet). Both stay in the source folder for later.

### 7.5 Input handling
- New Input System, single pointer tap (touch on device, mouse in editor). Tap = press + release within a small movement threshold; resolved on press for responsiveness.
- Tube hit test: tube body bounds + margin, in world space via the ortho camera.

## 8. Art Direction

- **Style:** Stylized, cute 3D ghosts. Soft shapes, readable silhouettes at small size, strong color identity. Final style by the Art candidate.
- **Pals:** 10 characters (concept has 6, 4 new needed). One color each, plus a distinct accessory/pose/gaze for colorblind support. Shared rig and shared animation clips: idle (motion set), hover/selected, land, sleep (completion), sleep-idle. Mystery silhouette variant.
- **Tubes:** *(v1.1: delivered as `Tube.png`, a glass cylinder on a gold base.)* Tube art that scales cleanly from capacity 1 to 10. Reserve indicator base/badge. Color tube tint/symbol with glow. Covered tube cloth with symbol + lift animation. Pal Giver body with door, counter and checkmark. *(v1.3: delivered: `Tube.png` and `Shelf.png` at high resolution, `CoveredTube.png` cloth, `Label_White.png` color label, `TubeCap.png` lock cap, `PalGiver.png` arch. The giver has no door or checkmark.)*
- **FX:** Selection outline + sparkle, Mystery reveal glow, landing puff, completion/sleep FX, win celebration.
- **Placeholders:** Until art arrives, cylinder tubes, using the same prefab structure so final art drops in. *(2026-12-01: Pals now use the ghost model, one mesh tinted per color through its material.)* *(v1.1, 2026-12-03: the ghost is rigged: Idle, Lift (used for Hover) and Land clips are final; Sleep, Sleep-idle and Reveal stay placeholders until Art delivers them. Eyes are a second, shared dark material.)*
- **Shelves (v1.1):** `Shelf.png`, a grey bevelled shelf, decoration under tubes (5.4.1).
- **Background (v1.3):** `Background-2.png`, full screen behind the board, scaled to cover the screen (cropped, never stretched).
- **Mystery look (v1.3):** the question-mark material from the team's bus-lane-sort game (`M_Car_Question_001`, ToonCube shader), adapted to the ghost; `HiddenPal.png` is the reference and the level editor's Mystery icon.
- **Ghost model (v1.3):** `WhiteGhost.fbx` is the plain white ghost, tinted per color. The game keeps the rigged `Ghost.fbx` for animation; `WhiteGhost.fbx` is used only if it is the same ghost with fixes (checked at import).
- **Pending with Art:** Items 1–12 of the product GDD's "Decisions pending: art and animation" (character set, idle motion set, poses/gazes, hover look, travel arc/squash, stagger value, completion animation, locked look, reserve indicator, tube design, end screens).

### 8.1 UI art (v1.7)
- All UI art comes from the UI reference drop: chunky rounded purple buttons with dark outlines, each with a normal, pressed and (for boosters) passive look; a pressed button swaps to its pressed art.
- UI text uses **Fredoka SemiBold** (rounded, matches the reference; SIL Open Font License). Titles on the end screens are pre-drawn art, not text.
- End screens use a full-screen purple gradient (the reference's colours) over the board instead of a small panel.
- **App icon:** the GhostPal Sort logo (ghost with witch hat holding the name sign), cropped square.

## 9. Audio Design

- No music required for the jam (optional loop if Art/Product supply one).
- SFX list in 6.8. Short, soft, ghostly/cute tones. Landing pitch varies slightly per Pal.
- Implementation: pooled audio sources, clips and volumes in a config SO, silent if missing.

## 10. Economy & Progression

- No currency. *(v1.46)* Won levels can pay booster stock from the level reward config (6.11).
- Progression = linear level index, saved locally; after the last roster level it loops from level 21 (6.6).
- Boosters: unlimited Undo, Extra tube once per level.

## 11. Technical Requirements

- **Engine:** Unity 6, URP, C# 9. New Input System. iOS build target, portrait.
- **Architecture:** Pure C# game logic (board model, rules, undo, fail check, solver) separated from MonoBehaviour views. VContainer for DI, MessagePipe for messages, UniTask for async. Logic fully covered by NUnit edit-mode tests (moves, partial placement, locking, color tube, mystery, giver, covered, undo, fail check, solver).
- **Data:** Levels, Pal color/character definitions, game-feel tuning (stagger delay, fast-forward multiplier, fail grace, travel speed/arc, random speed range, touch margin), audio config: all ScriptableObjects.
- **Performance:** 60 FPS on target device; zero allocations during gameplay frames; pooled Pals/tubes/FX; shared materials + MaterialPropertyBlock for tint/dim; GPU instancing / SRP Batcher.
- **Third-party:** None (no ads, IAP, analytics, attribution, crash reporting, backend). A minimal native iOS haptics bridge is allowed.

## 12. Content Scope (MVP)

**Must-have**
- Full core mechanic, controls (incl. taps during animation), all tube types, locking, win, fail (no-move + 2 s grace).
- All 4 obstacles: Mystery Pal, Color tube, Pal Giver, Covered tube.
- Boosters: Undo, Extra tube.
- Pal animation system with random phases, stagger, fast-forward.
- Minimal HUD, Level Complete and Fail popups, saved level index.
- Unity level editor with drag positioning, validation and solver check.
- 15–20 sample levels with a difficulty curve, roughly:
  - L1–4: core only, 3–5 colors, capacity 4, +2 targets.
  - L5–7: Mystery Pal introduced, then mixed.
  - L8–10: Color tube, reserves.
  - L11–13: Covered tube.
  - L14–16: Pal Giver.
  - L17–20: mixed obstacles, capacities up to 6–8, up to 8–10 colors.
- iOS build + editor play.

**Should-have**
- SFX + iOS haptics.
- Debug level skip.

**Nice-to-have**
- First-level hint (hand pointer).
- Background music.

**Done when:** All must-haves are implemented, logic tests pass, all sample levels pass the editor solver, the game runs at 60 FPS on a test iPhone, and every tap case in 5.2 behaves as specified, including rapid tapping during animations.

## 13. Monetization

None.

## 14. Accessibility

- Each Pal has a unique character, accessory and pose, not only a color (colorblind support).
- Color tube and Covered tube use symbols, not just tint.
- Large touch areas (whole tube + margin).

## 15. Analytics & KPIs

None in this build.

## 16. Glossary

| Term | Definition |
|---|---|
| Pal | Ghost character; the sorted unit (ball in ball sort) |
| Group | Contiguous same-color revealed Pals at the top of a tube |
| Selection | The lifted group after the first tap |
| Target tube | Tube that locks when full of one allowed color |
| Reserve tube | Never-locking helper tube with indicator |
| Locked tube | Completed target tube; inert |
| Color tube | Target bound to one color; that color can only lock there |
| Mystery Pal | Pal with hidden color until it reaches the top |
| Pal Giver | Queue source with a visible area and a counter |
| Covered tube | Tube hidden under a cloth until a required color locks |
| Partial placement | Only part of a group fits; the rest returns; one move |
| Irreversible move | A move that locked a tube, opened a cover or refilled a giver; clears undo history |
| Board fit | Uniform scale/center of the board into the safe area |
| Stagger delay | Delay between Pals of one group during lift/travel/land |
| Fast-forward | Speeding up running animations when a new tap arrives |
| Grace timer | 2 s wait before the fail screen when no move exists |
