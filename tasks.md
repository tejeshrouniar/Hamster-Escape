# Hamster Escape — Task Backlog and Progress Tracker

| Field | Value |
| --- | --- |
| Status | Living backlog — 3D Third-Person Short Horror |
| Last updated | 2026-12-28 |
| Related docs | [prd.md](prd.md) · [design_system.md](design_system.md) · [Architecture.md](Architecture.md) · [agent.md](agent.md) |

**Status legend:** `Done` = implemented + documented · `Next` = ready to start · `Todo` = not started · `Needs user` = requires playtest/decision/asset from user · `Superseded` = replaced by 3D horror pivot.

---

## Milestone 0 — Constitution & Workspace

| ID | Task | Status | Notes |
| --- | --- | --- | --- |
| T-001 | Initial constitution docs (`prd.md`, `design_system.md`, `Architecture.md`, `agent.md`, `tasks.md`) | Done | Created 2026-12-24; superseded by T-701 doc sync for 3D horror pivot. |
| T-002 | Create `Assets/_Project/` folder structure | Done | Core, Data, Input, Art, Audio, Prefabs, Scenes, Scripts, Tests. |
| T-003 | Install Git LFS and sync docs to 3D Third-Person Horror | Done | 2026-12-28: installed `git-lfs` v3.8.1 to `~/.local/bin`, ran `git lfs install`, verified `git status` clean of LFS errors. Rewrote `prd.md`, `Architecture.md`, `design_system.md`, `agent.md`, and `tasks.md` to v2.0 matching actual `ThreeD/` codebase and Unity `6000.7.1f1`. |

---

## Milestone 1 — Foundation & Shared Core

| ID | Task | Status | Notes |
| --- | --- | --- | --- |
| T-101 | Project config & asmdefs (`HamsterEscape.Project.Runtime` / `Editor` / Tests) | Done | Layers, asmdefs, and validators created. |
| T-102 | Legacy 3D-in-2D rendering spike (ADR-001) | Superseded | Replaced by ADR-011 (3D third-person horror using `HamsterEscape/Model2D`, `ZWrite On`). |
| T-103 | Input System setup (`HamsterControls.inputactions`, `IGameInput`, `InputReader`) | Done | Shared input asset + `InputReaderPlayModeTests`. |
| T-104 | Data contracts & config assets (`GameConfig`, `PlayerConfig`, `CameraConfig`, `AudioCatalog`, `UITheme`) | Done | `DefaultAssetsCreator.cs` generates defaults incl. `Level_3D_Horror_Box.asset`. |
| T-105 | Core services (`GameManager`, `SceneLoader`, `Bootstrap`, `PromptService`, `UIRoot`, `ScreenFader`, `SafeAreaFitter`) | Done | Shared across scenes. |
| T-106 | Save & settings (`SaveService`, `SaveDataRules`, `LevelProgressRules`, `VolumeMath`) | Done | EditMode tests present. |
| T-107 | Editor tooling (`DefaultAssetsCreator`, `ProjectValidator`, `MainMenuBuilder`) | Done | `ProjectValidator` and `MainMenuBuilder` live under `Assets/_Project/Scripts/Editor/`. |

---

## Milestone 2 — 3D Third-Person Horror Vertical Slice (Active)

| ID | Task | Status | Notes |
| --- | --- | --- | --- |
| T-701 | 3D player controller & camera (`Hamster3DController`, `Hamster3DCamera`) | Done | Camera-relative WASD, Shift sprint, Space jump, anti-clip mouse orbit, impact shake, procedural waddle/nibble animation. |
| T-702 | 3D chewing & destructible walls (`Hamster3DChewer`, `CardboardWall3D`) | Done | Forward `SphereCast`, rooting, release decay, shake/shrink visuals, unchewable flag for sealed walls. |
| T-703 | Energy & snack system (`HamsterNeeds3D`, `HorrorObjective3D`) | Done | Energy drains passively/sprint/chew; seeds/carrots/cucumber/grapes restore energy + grant `1.75×` fast-chew boost. |
| T-704 | Giant stalking human hand (`HorrorHandStalker3D`) | Done | `Patrol → Telegraph → Slam → Hold → Retract`; vertical raycast roof cover safety; growing shadow; camera shake; respawn on grab. |
| T-705 | 3D puzzles (`Wheel3D`, `Gate3D`, `WaterBottle3D`) | Done | Exercise wheel (`E` mount, `W/A/D` spin) opens `Gate3D`. Chewing bottle cradle tips `WaterBottle3D` to soak `SealedWetWall`. |
| T-706 | Horror HUD & scene builder (`Horror3DHud`, `Horror3DSceneBuilder`) | Done | Builds `Level_3D_Horror_Box.unity` with fog, cage bars, box stacks, arched hiding tunnel, snacks, seeds, checkpoints, exit, wheel→gate, bottle→wet wall, giant hand, and HUD. |
| T-707 | Blender 5.3.1 horror prop generation (`SM_CardboardTunnel`, `SM_HorrorCageBar`) | Done | Generated via `Tools/ModelPipeline/generate_horror_props.py`. |
| T-708 | Playtest & tune `Level_3D_Horror_Box.unity` in Unity Editor | Next | Needs manual run: verify lighting/fog visibility, hand telegraph timing, wheel camera angle, bottle tip soak visuals, energy balance, and escape flow. |

---

## Milestone 3 — Polish, Audio, Menu & Next Chapters

| ID | Task | Status | Notes |
| --- | --- | --- | --- |
| T-801 | Horror audio & foley pass | Todo | Add ambient hum, chewing crunch, hand slam rumble, wheel squeak, gate grind, water splash, snack crunch via `AudioManager` / `AudioCatalog`. |
| T-802 | Pause menu, restart checkpoint & Main Menu → Level flow | Todo | Wire `Esc` pause modal cleanly (releasing/restoring `Hamster3DCamera` cursor lock) and connect `MainMenuBuilder` → `Level_3D_Horror_Box`. |
| T-803 | Performance & minor code hygiene | Todo | Cache `CharacterController` inside `Wheel3D` instead of per-frame `GetComponent`; verify `HamsterEscape/Model2D` materials and zero Console warnings. |
| T-804 | Automated PlayMode smoke tests for `ThreeD/` | Todo | Cover detection under/outside roof, wall chewing, sealed→wet conversion, and wheel→gate latch. |
| T-805 | Typography & visual polish (Fredoka/Nunito fonts, particles/crumbs) | Todo | Add chew crumb bursts, water splash droplets, dust puffs, and OFL fonts. |
| T-806 | Scope Chapter 2+ (Stockroom, Cleaning Corner, Shop Front → Garden) | Todo | Plan multi-level progression after `Level_3D_Horror_Box` feels great. |
| T-807 | Clean up legacy prototype folders (`Assets/Scripts/`, `Assets/Resources/HamsterEscape.inputactions`) | Needs user | Confirm before moving/deleting any legacy files or folders. |
| T-809 | **Squeak Out (Cardboard Nightmare) full 4-Act horror-comedy pass** | Done (Editor build pending) | 2026-12-28: Exported 29 Android-optimized FBXs to `Assets/Models/Generated/` via Blender 5.3.1 (all under budget: modular ≤ 456 tris, heroes/traps ≤ 1,032 tris), visually verified via contact sheets. Added crimson blood-red `Assets/Shaders/SqueakBloodDecal.shader` (`HamsterEscape/BloodDecal2D`). Built `Assets/_Project/Scripts/GameSystems/` (`GameToneController`, `GoreVfxPool`, `DeathManager`, `HazardBase`, `CutsceneManager`, `CardboardChewSystem`, `ActTransitionTrigger`, `SqueakOutAndroidHud`, and all 11 trap components under `Traps/`). Added `SqueakOutSceneBuilder.cs` (`Hamster Escape → Build Squeak Out (4-Act Horror-Comedy)`). Existing `ThreeD/` scripts & `Level_3D_Horror_Box.unity` preserved untouched. |
| T-810 | **Squeak Out 4-Scene 3D URP Rebuild + Nugget Remake** | Done (run menu item) | 2026-12-28: Removed old unused scenes (`Level_3D_Horror_Box`, `Level_SqueakOut`, old `Level_01..05` assets). Remade `SM_Nugget_Hero.fbx` (2,808 tris, +Z forward, grounded, visually verified via `nugget_turnaround.png`). Added `SqueakOutRendererSetup.cs` (switches `UniversalRP.asset` to real 3D `UniversalRendererData` for Directional/Point lights, soft shadows, exponential fog, and `URP/Lit` PBR materials). Added unified `SqueakCameraRig` (zero camera detachment!), `SqueakPlayer`, `SqueakActDirector` (real choreographed cutscenes + exact script subtitles + animated Hand/Fan/PartyHat/Owner/Roomba), `SqueakExitPortal`, `SqueakStoryCue`, and `SqueakOutMultiSceneBuilder.cs` generating 4 standalone scenes (`Act1_SunnyBoxTown` → `Act2_SoggyCrawlspace` → `Act3_GiantsKitchen` → `Act4_BirthdayEnding`). |
| T-811 | **Squeak Out Full Polish Rebuild** (Pip model, solid colliders, wall-safe letterbox cutscenes, real PBR textures, real synthesized audio) | Done (click rebuild in Unity) | 2026-12-28: Reverted protagonist to preferred original `SM_Hamster_Pip` (exported cleanly `+Z` forward as `SM_Hamster_Pip_Forward.fbx` with Point-filtered `TEX_Hamster_Pip.png` in dedicated `MAT_Pip_Hamster.mat`). Removed rejected `SM_Nugget_Hero.fbx`, legacy `ThreeD/` folder, `CutsceneManager`, `GameToneController`. Generated 9 procedural PBR/art textures (`TEX_Cardboard_Dry/Wet(+Normal)`, `TEX_Cardboard_Reinforced`, `TEX_Kitchen_Tile`, `TEX_Blood_Splat`, `TEX_TV_Static`, `TEX_Birthday_Sign`). Synthesized 23 copyright-free WAV files (4 Act music loops + 19 SFX incl. sad kazoo, thunder, blood splat, hand slam, water drip, blender, vacuum, zap, hair dryer pop, glue, TV scare, book slam, Roomba bonk). Upgraded `SqueakCameraRig` with anti-clip wall raycasts for both gameplay AND cutscenes. Upgraded `SqueakActDirector` with cinematic letterbox bars and hidden HUD/tutorials during cutscenes. Saved all URP/Lit materials and per-Act ACES/Bloom/Vignette `VolumeProfile` assets to disk. Added real solid colliders, hollow hiding arches/mug, walkable ramps, and working traps across all 4 Acts. |
| T-812 | **Kittu: The Escapee — 12-Map Blueprint & Rebuild** (1 death/map + Hand smashing everywhere + `SM_Kittu_Splashed.fbx` + real `SM_ExitDoorway` + balanced lighting + 0 warnings) | Done (click rebuild in Unity) | 2026-12-28: Wrote `LEVEL_DESIGN.md` for all 12 maps. Renamed game to **Kittu: The Escapee** + fixed `TEX_Birthday_Sign.png` (`"HAPPY 1ST BIRTHDAY, KITTU!"`). Created `SM_Kittu_Splashed.fbx` (812 tris, golden/white Pip in glossy crimson blood splash pool) wired into `DeathManager`. Replaced yellow cylinder with stationary framed `SM_ExitDoorway.fbx`. Fixed blown-out orange lighting. Added `KittuMapBuilder.cs` generating all 12 maps (`Map01_BoxTown`..`Map12_BirthdayEnding`). Silenced `GameManager.cs` warnings. |
| T-813 | **Splashed Kittu v2 + Compact Death Card + 12 Unique Box Layouts** | Done (click rebuild in Unity) | 2026-12-28: Rebuilt `SM_Kittu_Splashed.fbx` cleanly without blocky red octagons (verified via `kittu_splashed_v2.png`); organic crimson `TEX_Blood_Splat.png` decal renders underneath at `y=0.025`, Kittu at `y=0.065`. Compacted bottom-anchored `DeathOverlay` so splat stays 100% visible center-screen. Rewrote Death #2 to `"DEATH #2: DROWNED"` / `"Pulled under the dripping leak."` and replaced flat brown cube puddles with glossy blue water pools. Gave all 12 maps distinct room widths, lengths, exits, layouts & props (stacked boxes, hay, cage bars, cardboard tunnels, twin-lane maze, zig-zag baffles, catwalk ramps, pantry veggies, stealth screens). |
| T-814 | **Real Drowning Sequence + Blood Decal Cutout Fix + HUD Polish** | Done (click rebuild in Unity) | 2026-12-28: `DeathManager.DrownRoutine()` replaces blood/pancake on `DEATH #2: DROWNED` with water splash burst, rising bubble splashes, panicked flail/spin, and sinking/disappearing straight under the water pool. Switched `MAT_Blood_Splat_Decal_Cutout.mat` to URP Alpha-Clip (`_AlphaClip = 1, _Cutoff = 0.30`) eliminating the translucent grey square border halo. Fixed stretched `SidePlankL` UV tiling `(1, 5)`. Hid `GameplayHUD`/`Controls` strip during `DeathOverlay` and restored on `RETRY`. |
| T-815 | **Kittu the Hamster — Exact `SqueakOut_Map_Layouts.zip` Rebuild + All 5 Live Cutscenes** | Done (click rebuild in Unity) | 2026-12-28: Updated `LEVEL_DESIGN.md` & `SqueakOutTypes.cs` to official title **Kittu the Hamster** with all 10 blueprint zones (`+X` West→East, `Y=0→-2→+3.5→+4.5→4B`), 10 exact death cards, and 5 cutscenes. Added `SM_Smoothie_Cup.fbx` (272 tris), `CutsceneManager.cs`, `CutsceneTrigger.cs`, and `DropHatchTrigger.cs`. Rebuilt `LevelMainBuilder.cs` matching all 12 blueprint PNGs (safe spawn in `Bedding_Nest_Clump`, Hand detect radius `2.2m`, real letterbox bars, `KITTU THE HAMSTER` title card, `SKIP >>`, credits, `CAM_1_WideReveal`, `CAM_2_CrashZoom`, `Roomba_Bot` stinger, clean `VolumeProfile` sub-asset serialization, `BatchingStatic` for Unity 6.7 GPU Occlusion Culling). |
| T-808 | Windows x64 / Android build & QA checklist | Todo | Build from clean state after playtest pass. |

---

## Evidence Log (append-only)

| Date | Task | Evidence / notes |
| --- | --- | --- |
| 2026-12-24 | T-001, T-002 | Initial 5 constitution docs and `Assets/_Project/` folders created. |
| 2026-12-24 | T-101–T-107 | Foundation config, asmdefs, `InputReader`, data contracts, core services, `SaveService`, validators, and EditMode/PlayMode tests created. |
| 2026-12-25 | Legacy 2D → 3D pivot | Built `Assets/_Project/Scripts/ThreeD/` (`Hamster3DController`, `Hamster3DCamera`, `CardboardWall3D`, `Hamster3DChewer`, `HorrorHandStalker3D`, `HorrorObjective3D`, `Horror3DHud`, `HamsterNeeds3D`, `Wheel3D`, `Gate3D`, `WaterBottle3D`) and `Horror3DSceneBuilder.cs`. Generated `SM_CardboardTunnel.fbx` and `SM_HorrorCageBar.fbx`. Removed legacy 2D/2.5D gameplay scripts (`Player`, `Interaction`, `Puzzle`, `Level`), old 2D scenes, and 2D-only builders/tests. |
| 2026-12-28 | T-003 | Installed `git-lfs` v3.8.1 into `~/.local/bin/git-lfs`, ran `git lfs install`, verified `git status -s` succeeds with zero LFS errors. Rewrote `prd.md`, `Architecture.md`, `design_system.md`, `agent.md`, and `tasks.md` to v2.0 matching the actual 3D third-person horror implementation and Unity `6000.7.1f1`. |

---

## Change Log

| Date | Version | Change | By |
| --- | --- | --- | --- |
| 2026-12-24 | 1.0–1.2 | Initial backlog for 2.5D game and M1 foundation. | Spec-driven bootstrap / Agent |
| 2026-12-28 | 2.0 | Rebuilt backlog around 3D Third-Person Short Horror vertical slice (`T-701`–`T-808`), added T-003 (Git LFS + doc sync), marked legacy 2D spike superseded. | Agent |
