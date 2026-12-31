# Kittu the Hamster — Technical Architecture

| Field | Value |
| --- | --- |
| Status | Active v3.2 — Wave 5 Single-Scene + Android 60 FPS & itch.io WebGL Architecture (`Level_Main.unity`) |
| Last updated | 2026-12-31 |
| Unity | 6000.7.1f1 (URP 3D + Dedicated Android Mobile URP) |
| Related docs | [agent.md](agent.md) · [prd.md](prd.md) · [LEVEL_DESIGN.md](LEVEL_DESIGN.md) · [design_system.md](design_system.md) · [tasks.md](tasks.md) |

---

## 1. Architecture Overview

One game, one render pipeline (**URP 3D** via `Assets/Settings/SqueakOut_Renderer3D.asset` on desktop and **`Assets/Settings/Android_URP.asset`** on Android Quality level `2`), one scene (**`Assets/_Project/Scenes/Level_Main.unity`**), built deterministically from reusable prefabs by **`Assets/_Project/Scripts/Editor/ShowcaseGymBuilder.cs`**.

Removed legacy/story systems:
- Story/cutscene runtime (`CutsceneManager`, `SqueakActDirector`, `SqueakStoryCue`, `CutsceneTrigger`, `ActToneTrigger`, `SqueakExitTunnel`) and obsolete scene builder (`LevelMainBuilder.cs`).
- Dead legacy trap scripts (`VacuumTrap`, `ScareTvTrap`, `WheelLauncherTrap`, `FallingBookTrap`) — replaced by puzzle/hazard components (`VacuumCycleZone`, `StealthNoiseZone`, `WheelLauncherPuzzle`, `HingedTrapProp`, `RoombaHazard`, `CeilingFanHazard`, `MouseTrapHazard`).

---

## 2. Repository Layout (Active)

```text
Hamster-Escape/
├─ agent.md / prd.md / design_system.md / Architecture.md / LEVEL_DESIGN.md / tasks.md
├─ Tools/ModelPipeline/                  ← Blender 5.3.1 asset scripts & previews
├─ Assets/
│  ├─ Models/
│  │  ├─ Generated/                      ← Kept Blender 5.3.1 props/characters/walls (62 FBXs)
│  │  └─ PolyPizza/                      ← Kept CC0 props (6 FBXs: Book, Boxes, CeilingFan, ChocolateBar, Blender, TV)
│  ├─ Prefabs/
│  │  ├─ Player/PF_Kittu_Player.prefab
│  │  ├─ Deaths/PF_Death_01..12_*.prefab
│  │  ├─ Hazards/PF_Hazard_*.prefab      (7 animated hazards)
│  │  ├─ Puzzles/PF_Puzzle_*.prefab      (10 self-contained playable puzzles)
│  │  ├─ Props/SM_*.prefab, PP_*.prefab  (83 kept 3D model prefabs on rebuild)
│  │  └─ UI/PF_ShowcaseHUD.prefab
│  ├─ Shaders/
│  │  ├─ HamsterModel2D.shader
│  │  ├─ SqueakBloodDecal.shader
│  │  ├─ DeathFX/                        ← 12 salvaged & patched URP DeathFX shaders + README.md
│  │  └─ Effects/                        ← 4 single-pass transparent mobile shaders:
│  │                                        Kittu_MeshHighlightURP, Kittu_VacuumVortexURP,
│  │                                        Kittu_AirVentStreamURP, Kittu_WaterRippleURP
│  ├─ Settings/                          ← UniversalRP.asset, Android_URP.asset (Android Q2),
│  │                                        SqueakOut_Renderer3D.asset, InputSystem_Actions
│  ├─ ThirdParty/Incoming/               ← Raw source model deliveries
│  └─ _Project/
│     ├─ Art/
│     │  ├─ Characters/Hamster/          ← SM_Hamster_Pip.fbx, TEX_Hamster_Pip.png
│     │  ├─ Characters/HumanHand/        ← SM_HumanHand.fbx
│     │  ├─ Environment/{Cardboard,Props}/
│     │  ├─ Materials/{Showcase,Textures,DeathFX}/
│     │  └─ Textures/SqueakOut/          ← 24 PBR & VFX textures (+ TEX_Hamster_Pip.png = 25, ASTC)
│     ├─ Audio/SqueakOut/                ← 25 layered SFX WAVs (1.091 MB; act music removed)
│     ├─ Art/UI/                         ← 10 anti-aliased rounded UI sprites (96.9 KB, ASTC 4x4)
│     ├─ Data/{Config,Levels}/           ← Config assets + Level_Main.asset (via DefaultAssetsCreator)
│     ├─ Input/HamsterControls.inputactions
│     ├─ Scenes/Level_Main.unity         ← SOLE build scene (Showcase & Prefab Testing Map)
│     ├─ Settings/Kittu/PostFX_LevelMain.asset
│     ├─ Scripts/
│     │  ├─ GameSystems/                 ← SqueakPlayer, SqueakCameraRig, DeathManager, DeathAnimationPlayer,
│     │  │                                  DeathShowcasePad, HazardMotionDriver, ShowcaseBillboard (culled),
│     │  │                                  GoreVfxPool, MeshHighlightFX, CardboardChewSystem, SqueakPushable,
│     │  │                                  SqueakPowerLatch, SqueakWheel, SqueakOutAndroidHud, SqueakOutTypes,
│     │  │                                  HazardBase, BottleDiversionPuzzle, CeilingFanHazard,
│     │  │                                  HeatVentUpdraftVisual, MouseTrapHazard, MouthCarryProp, RoombaHazard
│     │  ├─ GameSystems/Traps/           ← 7 active trap components (Blender, ExposedWire, Glue, HairDryerVent,
│     │  │                                  HandFlattenHazardBridge, LeakyBottle, SoggyCardboard)
│     │  ├─ Puzzles/                     ← ChewableProp, PushableProp, SocketTrigger, HingedTrapProp,
│     │  │                                  SafeCoverZone, StealthNoiseZone, UpdraftLiftZone, VacuumCycleZone,
│     │  │                                  WheelLauncherPuzzle, FearMeter, DeathRegistry, CheckpointTrigger,
│     │  │                                  DropHatchTrigger, UniqueDeathTrigger
│     │  ├─ Core/                        ← Bootstrap, GameManager, InputReader, MobilePerformanceBootstrap, etc.
│     │  ├─ Data/, UI/, Audio/, Utilities/
│     │  └─ Editor/                      ← ShowcaseGymBuilder, AndroidUrpSetup (Wave 3), SqueakOutRendererSetup,
│     │                                     DefaultAssetsCreator, ProjectValidator
│     └─ Tests/{EditMode,PlayMode}/
└─ ProjectSettings/EditorBuildSettings.asset  ← Lists ONLY Assets/_Project/Scenes/Level_Main.unity
```

---

## 3. Key ADRs (Current)

| ID | Decision | Status |
| --- | --- | --- |
| ADR-003–008 | Core services, ScriptableObject configs, Input System, UGUI, procedural animation, zero new packages | Accepted |
| ADR-011 | URP 3D rendering (`SqueakOut_Renderer3D.asset`), 3D physics (`CharacterController`, `BoxCollider`, `SphereCast`/`Raycast`), perspective orbit camera (`SqueakCameraRig`) | Accepted |
| ADR-012 | **Single-Scene Mandate:** Only `Assets/_Project/Scenes/Level_Main.unity` is built and maintained. Antigravity Pack v3, `_Kittu/`, `Map01..Map12`, `MainMenu`, and legacy 2D folders are permanently removed. | Accepted (2026-12-31) |
| ADR-013 | **Prefab-First Mechanics Showcase:** Story/cutscenes removed. Reusable prefabs (`Player`, `Deaths`, `Hazards`, `Puzzles`, `Props`, `UI`) are generated deterministically by `ShowcaseGymBuilder.cs` and exercised inside `Level_Main.unity`. | Accepted (2026-12-31) |
| ADR-014 | **Unified 12 DeathFX Pipeline:** `DeathId` (`0..11`) maps 1-to-1 to 12 standalone URP shaders in `Assets/Shaders/DeathFX/`, 12 materials in `Materials/DeathFX/`, 12 prefabs in `Prefabs/Deaths/`, and `DeathAnimationPlayer` (`MaterialPropertyBlock`, 4-phase motion, selective bones/skull/blast bursts on `#3/#8/#9/#10`). | Accepted (2026-12-31) |
| ADR-015 | **Android 60 FPS & Mobile Input Stack:** Dedicated `Assets/Settings/Android_URP.asset` (via `AndroidUrpSetup.cs`) assigned to `Android` Quality level `2`; `MobilePerformanceBootstrap` enforces target 60 FPS & mobile runtime defaults; Landscape-only `ProjectSettings.asset`; ASTC overrides (`ASTC_6x6` albedo/VFX, `ASTC_4x4` normal maps & Pip); `EnhancedTouch` multi-touch right-side camera drag look decoupled from `VirtualJoystick` and `TouchActionButton`s; `Assets/Shaders/Effects/` uses single-pass transparent shaders; `ShowcaseBillboard` distance/frustum culling avoids unnecessary per-frame billboard transforms. | Accepted (2026-12-31) |

---

## 4. Runtime Flow & Asset Pipeline (`Level_Main.unity`)

- **Builder:** `Hamster Escape → Build All Prefabs & Showcase Map (Level_Main)` (`ShowcaseGymBuilder.cs`) runs idempotently: creates materials → prop prefabs (83 kept FBXs) → player prefab → 12 death prefabs → 7 hazard prefabs → 10 puzzle prefabs → HUD prefab → 4-wing `Level_Main.unity` → updates `EditorBuildSettings.asset`. `AndroidUrpSetup.cs` creates/binds `Assets/Settings/Android_URP.asset` to Android Quality level `2`.
- **Blender → Unity Axis Rule:** Exported Blender models transform **`Blender (+X, +Y, +Z) → Unity (-X, +Z, -Y)`** while **preserving the unbaked `-90° X` FBX root rotation**. Do not bake `-90° X` out of imported FBX hierarchies when aligning hinges, outlets (e.g., `#4` outlet rotated `180° Y`), or pivots in prefabs.
- **Highlighting & VFX:** `MeshHighlightFX` swaps/layers `Kittu_MeshHighlightURP` using `MaterialPropertyBlock` (zero opaque proxy cubes, zero material leaks). Water ripples (`Kittu_WaterRippleURP`), vacuum vortex (`Kittu_VacuumVortexURP`), and louver air stream (`Kittu_AirVentStreamURP`) run single-pass transparent shaders.
- **Death Playback:** `DeathShowcasePad` (or any hazard/trap via `DeathRegistry` / `HazardBase`) calls `DeathManager.TriggerDeath(DeathId, pos)`. `DeathManager` hides `SqueakPlayer.VisualRoot`, emits matching `GoreVfxPool` bursts (including selective bone/skull/blast bursts on `#3/#8/#9/#10`), instantiates the matching `PF_Death_XX_*.prefab`, calls `DeathAnimationPlayer.PlayOnce()`, plays SFX, punches `SqueakCameraRig`, waits for the clip duration, and raises `DeathOverlayReady` for `SqueakOutAndroidHud` (`RETRY` restores zero-reload at checkpoint).
- **Live Previews & Billboard Culling:** Each Death Pedestal runs `DeathAnimationPlayer.SetLoopPreview(true, phaseOffset)` so all 12 animations and shaders loop live in Wing 3. `ShowcaseBillboard` culls distant/behind-camera world-space sign cards to keep Android frame time lean.
- **Android Touch & Perf:** `MobilePerformanceBootstrap` initializes Landscape-only 60 FPS runtime settings before first frame. `SqueakCameraRig` uses `EnhancedTouch` to track independent finger IDs for right-side camera drag look simultaneously with the left `VirtualJoystick` and `Sneak`/`Sprint`/`Chew`/`Jump`/`Launch` touch buttons inside `SafeAreaFitter`.
- **Hazard Motion:** `HazardMotionDriver` drives deterministic `Time.time` motion with zero AI/NavMesh overhead.

---

## 5. Change Log

| Date | Version | Change | By |
| --- | --- | --- | --- |
| 2026-12-24–28 | 1.0–2.0 | Earlier 2.5D and `ThreeD/` architecture docs. | Agent |
| 2026-12-31 | 3.0 | Updated architecture to match `ShowcaseGymBuilder.cs`, `PF_*` prefab library, 12 DeathFX shaders + `DeathAnimationPlayer`, `HazardMotionDriver`, removed story/cutscene runtime, and ADRs 012–014. | Agent |
| 2026-12-31 | 3.1 | Removed stale refs to deleted `LevelMainBuilder.cs`, `VacuumTrap`, `ScareTvTrap`, `WheelLauncherTrap`, and `FallingBookTrap`; documented `AndroidUrpSetup.cs` (`Android_URP.asset` on Android Q2), `MobilePerformanceBootstrap.cs`, `MeshHighlightFX.cs`, `Assets/Shaders/Effects/`, Blender→Unity axis rule (`(+X,+Y,+Z) → (-X,+Z,-Y)` with unbaked `-90° X`), `EnhancedTouch` multi-touch right-side look, ASTC texture overrides (`ASTC_6x6` / `ASTC_4x4`), `ShowcaseBillboard` culling, updated script/FBX counts, and ADR-015. | Agent |
| 2026-12-31 | 3.2 | Wave 5 integration: `Android_URP.asset` tuned to `PerVertex` additional lights (limit 4), `ShadowDistance=24m`, `RenderScale=0.8`, `MSAA=Off`; WebGL itch.io `1280×720`, Brotli + `Decompression Fallback`, `64MB` initial heap; `wave5_coords_report.json` exact coordinates & curved `SphereCollider`/`CapsuleCollider` fits; 25 textures, 10 UI sprites, 25 SFX, expanded `ProjectValidator.cs`. | Agent |
