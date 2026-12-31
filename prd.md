# Kittu the Hamster — Product Requirements Document (PRD)

| Field | Value |
| --- | --- |
| Status | Active v3.2 — Wave 5 High-Poly, Realistic PBR, Audio, Physics & Android/itch.io Polish |
| Last updated | 2026-12-31 |
| Game | Kittu the Hamster (3D Third-Person Horror, Android-First) |
| Engine | Unity 6000.7.1f1, Universal Render Pipeline (3D), C# |
| Main Scene | `Assets/_Project/Scenes/Level_Main.unity` |
| Related docs | [agent.md](agent.md) · [LEVEL_DESIGN.md](LEVEL_DESIGN.md) · [design_system.md](design_system.md) · [Architecture.md](Architecture.md) · [tasks.md](tasks.md) |

> **Current Phase Mandate:** Story, dialogue, act music, and cutscenes have been intentionally **removed**. Right now we build and polish **reusable prefabs** (player, 12 shader-backed death animations, 7 animated hazards, 10 playable puzzles, 83 kept prop prefabs, upgraded PBR/VFX textures, and Android-first minimal HUD) and validate how the game *feels* at **60 FPS** inside the single showcase map **`Assets/_Project/Scenes/Level_Main.unity`**. A new, better story and cutscenes will be written *only after* the core mechanics, animations, puzzles, and props feel great.

---

## 1. High Concept

**Kittu the Hamster** is a **3D third-person horror / puzzle-stealth escape game** about a tiny hamster navigating towering household hazards from a low over-the-shoulder perspective (`SqueakCameraRig`). Core pillars remain:
- **Scale horror:** tiny Kittu vs. towering cardboard walls, household traps, and a stalking giant human hand.
- **Chewing + hiding + pushing:** every puzzle reinforces tactile interaction with 3-stage destructible cardboard, cover zones, pushable props, timing cycles, and environmental hazards.
- **Stylized dark-comedy deaths:** 12 distinct death types powered by dedicated URP DeathFX shaders (`Assets/Shaders/DeathFX/`), selective bone/skull/blast bursts (`#3/#8/#9/#10`), and 4-phase procedural animations (`Anticipation → Impact → Hero Gag → Settle`), with instant zero-reload checkpoint respawns.
- **Readable Android-first clarity:** transparent mesh-shaped Fresnel highlighting (`Kittu_MeshHighlightURP` / `MeshHighlightFX`, no opaque cubes), dark-backed world-space sign cards, glossy amber/water/vent shader cues, and Landscape-only 60 FPS mobile touch controls.

---

## 2. Current Phase Goals & Non-Goals

### 2.1 Active Goals (Prefab-First Phase)
1. One clean, self-contained **prefab library** under `Assets/Prefabs/`:
   - `Player/PF_Kittu_Player.prefab`
   - `Deaths/PF_Death_01_Flattened.prefab` .. `PF_Death_12_WindBlasted.prefab` (12 death animation prefabs)
   - `Hazards/PF_Hazard_*.prefab` (7 live animated hazard prefabs)
   - `Puzzles/PF_Puzzle_*.prefab` (10 playable, self-contained puzzle prefabs)
   - `Props/SM_*.prefab` / `PP_*.prefab` (83 kept 3D model prefabs)
   - `UI/PF_ShowcaseHUD.prefab` (minimal Android-first HUD — zero story/title/credits/letterbox)
2. One clean **4-wing Showcase Map** in **`Assets/_Project/Scenes/Level_Main.unity`** demonstrating every player animation, every puzzle (with dark-backed Goal + "How to Solve" signage and transparent mesh-shaped Fresnel highlighting), all 12 death animations (live looping previews + interactive trigger pads), all 7 animated hazards, all kept textures/normal maps/VFX swatches, and all 83 kept prop prefabs.
3. **Android-first performance & input:** Landscape-only orientation, 60 FPS target (`MobilePerformanceBootstrap`), dedicated mobile URP asset (`Assets/Settings/Android_URP.asset`), ASTC texture compression overrides (`ASTC_6x6` albedo/VFX, `ASTC_4x4` normal maps & Pip), safe-area HUD, and multi-touch controls.
4. Clean asset hygiene: zero story/cutscene scripts, zero dead legacy trap scripts, zero act music loops, zero duplicate hex-named materials, zero rejected Antigravity Pack v3 files.

### 2.2 Explicit Non-Goals Right Now
- Story beats, cutscenes, intro title cards, ending reveals, birthday twist assets, or dialogue subtitles (removed until the new story phase).
- New separate game scenes, alternate prototypes, or external replacement packs.
- Combat, weapons, crafting, multiplayer, or extra Unity packages.

---

## 3. Core Gameplay Controls & Android Requirements

| Action | Keyboard / Mouse | Android Touch (Landscape-Only) | Notes |
| --- | --- | --- | --- |
| Move | `W / A / S / D` or Arrow keys | Left Virtual Joystick | Camera-relative on X/Z (`SqueakPlayer`). |
| Orbit Camera | Mouse | Multi-touch right-side drag look | `EnhancedTouch` independent finger IDs; `SqueakCameraRig` anti-clip sphere-cast; `Esc` toggles pause/cursor lock. |
| Sprint | `Shift` (hold) | `Sprint` button (hold) | Faster waddle/hop animation. |
| Sneak | `Ctrl` or `C` (hold) | `Sneak` button (hold/toggle) | Crouch-squash visual; quiet over noisy foil strips. |
| Jump | `Space` | `Jump` button | Climb jump steps and small obstacles. |
| Chew / Interact | `J`, `E`, or Left Mouse Button (hold) | `Chew` button (hold) | Forward sphere-cast targeting `CardboardChewSystem` or `ChewableProp` with transparent mesh-shaped Fresnel highlight. |
| Launch / Release | `Space` / `E` / click release | `Launch` button (contextual) | Wheel launcher release timing on `#3 PF_Puzzle_WheelLauncher`. |
| Push | Walk into pushable prop | Left Virtual Joystick into prop | Drives `PushableProp` (for sockets) and `SqueakPushable` (for glue bridges). |

### 3.1 Android-First Requirements
- **Orientation & Frame Rate:** Landscape-only (`ProjectSettings.asset`); locked **60 FPS** target via `MobilePerformanceBootstrap`.
- **Multi-Touch Ergonomics:** Independent left joystick + right-side drag look (`EnhancedTouch`) + right-cluster `Sneak`, `Sprint`, `Chew`, `Jump`, and contextual `Launch` buttons, all anchored inside device cutouts via `SafeAreaFitter`.
- **Rendering & Memory Budget:** Dedicated mobile URP asset (`Assets/Settings/Android_URP.asset` assigned to `Android` Quality level `2`), single-pass transparent VFX/highlight shaders (`Assets/Shaders/Effects/`), and ASTC texture compression (`ASTC_6x6` albedo/VFX, `ASTC_4x4` normal maps & Pip).

---

## 4. Active Content Catalog

### 4.1 10 Playable Puzzle Prefabs (`Assets/Prefabs/Puzzles/`)
1. `PF_Puzzle_ChewWall` — 3-stage chewable cardboard (`100% → 50% → Hole`) with transparent mesh-shaped highlight.
2. `PF_Puzzle_BottleDiversion` — real `SM_Bottle_Stand`, `1.50m` porcelain basin with `WaterRippleURP`, visible twine to chew / yellow bypass, no ghost wall.
3. `PF_Puzzle_WheelLauncher` — spin wheel, release (`Launch`) in green gauge zone; grounded forward arc dots and target pad.
4. `PF_Puzzle_PlugInCord` — grab chunky 2-prong plug in mouth (`E / J / Chew`), drag live sagging cord to front-faceplate wall outlet (rotated `180° Y`) to open gate.
5. `PF_Puzzle_VacuumAndCover` — timed vacuum suction cycle with transparent `VacuumVortexURP` cone + dust ribbons + safe ceramic mug cover.
6. `PF_Puzzle_GlueBridge` — push foam sponge over high-smoothness glossy amber glue board (`SM_Glue_Trap_Board` + `TEX_Glue_Amber`) to neutralize & cross safely.
7. `PF_Puzzle_HeatVentUpdraft` — chew aligned switch pin/cable to cool red louver vent coil to amber, ride `AirVentStreamURP` updraft stream.
8. `PF_Puzzle_StealthFoilTV` — sneak over centered noisy foil strip; hide behind un-sunk spice box from TV static flashes with accurate horizontal LOS.
9. `PF_Puzzle_BookBridge` — chew `SM_Book_Rope_Retainer` bracing `PP_Book` to hinge heavy book down into a bridge.
10. `PF_Puzzle_SafeHideArch` — overhead `SafeCoverZone` arch shielding from hand/vacuum.

### 4.2 12 Death Animation Prefabs (`Assets/Prefabs/Deaths/`)
Aligned to showcase hazards with selective bone/skull/blast bursts on **`#3/#8/#9/#10`**:
1. `#1 Flattened` (`Kittu/ComicSquashFlat`) — flat splat pancake + crimson splash
2. `#2 Soggy Soup` (`Kittu/WetFurDarken`) — water pool + surface ripple rings
3. `#3 Orbital Splat` (`Kittu/SmearStretchTrail`) — launch spin → flat splat + **bones/skull/blast burst**
4. `#4 Into the Void` (`Kittu/FadeToDepthFog`) — Vacuum/Void suction swirl + surface ring fade
5. `#5 Crispy Kittu` (`Kittu/XRaySkeletonBlink`) — electric jitter + cyan `TEX_XRay_Ribs` blink + sparks
6. `#6 Forbidden Snack` (`Kittu/CheekPuffThermal`) — Sticky Glue Board trapped puff/thermal flop
7. `#7 Popcorn Mode` (`Kittu/CaramelToastRamp`) — triple popcorn hops + caramel toast + soot
8. `#8 Smoothie` (`Kittu/SwirlSilhouetteMask`) — blender crimson vortex + **bones/skull/blast burst**
9. `#9 Heart Attack` (`Kittu/FreezeOutlineHighContrast`) — startled freeze shock → **BOOM blood & bones/skull burst**
10. `#10 Bookmarked` (`Kittu/RibbonBookmarkProp`) — Snap Mouse Trap / flat snap + **bones/skull/blast burst**
11. `#11 Toxic Spill` (`Kittu/ToxicGreenRim`) — green pulsing rim + dizzy sway + faint
12. `#12 Wind Blasted` (`Kittu/WindStretchSoot`) — wind gust blowback + pinwheel tumble + ear flap

### 4.3 7 Animated Hazard Prefabs (`Assets/Prefabs/Hazards/`)
`PF_Hazard_GiantHand`, `PF_Hazard_Blender`, `PF_Hazard_CeilingFan`, `PF_Hazard_RoombaBot`, `PF_Hazard_SparkWire`, `PF_Hazard_MouseTrap`, `PF_Hazard_HairDryerVent`.

---

## 5. Success Criteria (Prefab-First Showcase + Android 60 FPS)
1. Unity compiles with **0 errors** after running **`Hamster Escape → Build All Prefabs & Showcase Map (Level_Main)`** (and `AndroidUrpSetup` applies `Assets/Settings/Android_URP.asset` to Android Quality level `2`).
2. All 4 wings in `Level_Main.unity` are cleanly lit, walkable, labeled with **dark-backed readable world sign cards**, and free of story/cutscene locks.
3. Every puzzle prefab (`#1..#10`) solves cleanly as indicated on its bay's **"HOW TO SOLVE"** board, using transparent mesh-shaped Fresnel highlighting (no opaque cubes) and aligned retainers/outlets/vortex/ripples/airflow.
4. All 12 death animation prefabs loop live on pedestals and play full-size with shader/VFX/SFX (selective bones/skull/blast bursts on `#3/#8/#9/#10`) + instant `RETRY` when stepping on their trigger pads.
5. All 7 hazard prefabs animate continuously without AI/NavMesh dependencies.
6. All kept textures, normal maps, VFX sprites, and 83 kept prop prefabs display cleanly in Wing 4.
7. *(Pending live device verification)* Android build locks Landscape-only, maintains **60 FPS** target, respects safe areas, and supports simultaneous left joystick + right-side drag look + `Sneak`/`Sprint`/`Chew`/`Jump`/`Launch` touch actions.

---

## 6. Next Phase (Deferred Until User Approves)
- Write the **new story & cutscenes** on top of these verified prefabs inside `Level_Main.unity`.
- Tune lighting/horror mood pass once mechanics & prefabs feel great.

---

## 7. Change Log

| Date | Version | Change | By |
| --- | --- | --- | --- |
| 2026-12-24–28 | 1.0–2.1 | Earlier 2.5D and `Level_3D_Horror_Box` PRDs. | Agent |
| 2026-12-31 | 3.0 | Pivoted to Prefab-First Showcase Phase in `Level_Main.unity`: removed story/cutscenes/act music/ending props; documented 10 puzzle prefabs, 12 DeathFX animation prefabs, 7 animated hazards, kept props/textures, and minimal HUD. | Agent |
| 2026-12-31 | 3.1 | Aligned 12 DeathFX hazard cards (`#4` Vacuum/Void, `#6` Sticky Glue Board, `#9` Heart Attack shock→BOOM blood & bones, `#10` Snap Mouse Trap, selective bones/skull/blasts on `#3/#8/#9/#10`), transparent mesh-shaped Fresnel highlighting, upgraded `#2/#3/#4/#5/#6/#7/#8/#9` puzzles, dark-backed world signs, 83 kept prop prefabs, and Android-first requirements (Landscape-only, 60 FPS, multi-touch right-side look, `Sneak`/`Sprint`/`Chew`/`Jump`/`Launch`, safe area, ASTC, `Android_URP.asset`). | Agent |
| 2026-12-31 | 3.2 | Wave 5 polish: rounded glassmorphic HUD (10 UI sprites + `UI_WheelZones` yellow/green/red track), tactile controller/push/knockback/bounce physics + haptics, 35 upgraded smooth FBXs, 25 PBR/VFX textures, 25 layered SFX (`1.09 MB`), Trilight lighting + contact shadows + particles, and itch.io WebGL (`1280×720`, Brotli + Decompression Fallback) + Android `Android_URP` budgets. | Agent |
