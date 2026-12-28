# Hamster Escape — Technical Architecture

| Field | Value |
| --- | --- |
| Status | Baseline v2.0 — 3D Third-Person Short Horror |
| Last updated | 2026-12-28 |
| Unity | 6000.7.1f1 |
| Related docs | [prd.md](prd.md) · [design_system.md](design_system.md) · [agent.md](agent.md) · [tasks.md](tasks.md) |

> This document explains **how** the game is built: folder layout, assemblies, runtime objects, physics, rendering, data contracts and testing. If implementation diverges, update this file in the same change and record the decision in Section 3 (ADRs).

---

## 1. Architectural Drivers

| Driver | Implication |
| --- | --- |
| 3D third-person short horror | Unity 3D physics (`CharacterController`, `BoxCollider`, `SphereCollider`, `Physics.SphereCast`/`Raycast`), perspective orbit camera (`Hamster3DCamera`), exponential-squared fog. |
| Single cohesive vertical slice first | `Level_3D_Horror_Box.unity` built deterministically by `Horror3DSceneBuilder.cs`. |
| Solo developer + AI agents | Small, explicit, single-responsibility MonoBehaviours under `Assets/_Project/Scripts/ThreeD/`; serialized references over hidden lookups. |
| Static low-poly FBX pipeline | Blender 5.3.1 converts raw assets and generates procedural props into `Assets/_Project/Art/`; procedural animation drives Kittu and hazards. |
| Low risk / zero new packages | No Cinemachine, DOTween, Addressables, Zenject, or extra runtime packages. |

---

## 2. Technology Baseline

| Area | Choice | Notes |
| --- | --- | --- |
| Engine | Unity **6000.7.1f1** | Per `ProjectSettings/ProjectVersion.txt`. |
| Render pipeline | **URP** with `Assets/Shaders/HamsterModel2D.shader` (`HamsterEscape/Model2D`) | `ZWrite On`, baked moody facet shading; `Light2D` global light used currently. See ADR-011. |
| Camera | 3D perspective over-the-shoulder | `Hamster3DCamera` (`FOV 62°`, anti-clip sphere-cast, mouse orbit, impact shake). |
| Physics | Unity **3D physics** | `CharacterController`, `BoxCollider`, `SphereCollider`, `Raycast`/`SphereCast`. |
| Input | New Input System (`activeInputHandler: 1`) | `InputReader` (`Assets/_Project/Input/HamsterControls.inputactions`) + direct `Keyboard.current`/`Mouse.current` fallback inside `ThreeD/` scripts for standalone Editor playability. |
| UI | UGUI (`Canvas`, `Image`, `Text`, `CrispTextFactory`) | `Horror3DHud` built by `Horror3DSceneBuilder`; `SafeAreaFitter` and touch controls exist in `Scripts/UI/` for future mobile integration. |
| Models | Blender **5.3.1** → binary FBX | `Tools/ModelPipeline/` (`convert_models.py`, `generate_missing_models.py`, `generate_horror_props.py`). |
| Source control | Git + **Git LFS** | `.gitattributes` tracks `*.fbx`, `*.obj`, `*.png`, `*.zip`, audio, video, archives. |
| Tests | Unity Test Framework | EditMode tests for pure utilities; PlayMode tests for `InputReader`. |

---

## 3. Architecture Decision Records (ADRs)

| ID | Decision | Status |
| --- | --- | --- |
| ADR-001 | 3D-in-2D rendering spike (URP 2D Renderer + Sprite-Lit) | **Superseded by ADR-011** (2026-12-25 pivot to 3D horror) |
| ADR-002 | 2D physics on X/Y plane with 0.5-unit cardboard tile grid | **Superseded by ADR-011** |
| ADR-003 | `GameManager` / `InputReader` / `SceneLoader` core services under `Assets/_Project/Scripts/Core/` | Accepted |
| ADR-004 | Tuning/configs in ScriptableObjects (`Data/`); pure rules in `Utilities/`; JSON save via `SaveService` | Accepted |
| ADR-005 | New Input System only (`HamsterControls.inputactions` + `InputReader`); fallback reads allowed only in `ThreeD/` standalone prototype until wired through `IGameInput` | Accepted |
| ADR-006 | UGUI for all UI (`CrispTextFactory`, `SafeAreaFitter`, `TouchControlsView`) | Accepted |
| ADR-007 | Procedural animation on static low-poly FBX models (no rigs/clips required) | Accepted |
| ADR-008 | Zero new Unity packages without explicit user approval | Accepted |
| ADR-009 | Windows x64 primary; Android/iOS landscape planned via safe-area UGUI + touch controls | Accepted |
| ADR-010 | Blender 5.3.1 static FBX pipeline in `Tools/ModelPipeline/`; raw files stay in `Assets/ThirdParty/Incoming/` | Accepted |
| ADR-011 | **3D Third-Person Short Horror architecture:** 3D physics (`CharacterController`, 3D colliders), perspective orbit camera, exponential fog, `HamsterEscape/Model2D` (`ZWrite On`) shader, modular `HamsterEscape.ThreeD` namespace | **Accepted (2026-12-25)** |

### ADR-011 — 3D Third-Person Short Horror

- **Decision:** Replace the legacy 2D/2.5D side-view gameplay (`Scripts/Player`, `Interaction`, `Puzzle`, `Level`, old 2D scenes and 2D builders) with a true **3D third-person horror** architecture in `Assets/_Project/Scripts/ThreeD/`.
- **Why:** Scale horror (tiny hamster under towering cage bars and a giant stalking human hand) reads dramatically better from a low 3D over-the-shoulder perspective with exponential fog, roofed hiding tunnels, and vertical raycast cover detection.
- **Consequences:** All gameplay physics is 3D. `HamsterEscape/Model2D` (`ZWrite On`, `ZTest LEqual`, baked facet shading) renders all 3D models cleanly without magenta shaders. Real-time 3D lights/shadows remain an optional future upgrade if URP Universal Renderer (3D) is enabled with user approval.

---

## 4. Repository and Unity Folder Layout

### 4.1 Active tree

```text
Hamster Escape/
├─ prd.md / design_system.md / Architecture.md / agent.md / tasks.md
├─ Tools/
│  └─ ModelPipeline/
│     ├─ convert_models.py               ← Blender 5.3.1 converter for Incoming/ raw assets
│     ├─ generate_missing_models.py      ← Generates 9 props/hazards (hand, wheel, bottle, gate, etc.)
│     ├─ generate_horror_props.py        ← Generates SM_CardboardTunnel & SM_HorrorCageBar
│     ├─ README.md / model_report.json / generated_models_report.json
│     └─ previews/
├─ Assets/
│  ├─ Shaders/
│  │  └─ HamsterModel2D.shader           ← HamsterEscape/Model2D (ZWrite On, facet shading)
│  ├─ _Project/
│  │  ├─ Art/
│  │  │  ├─ Characters/Hamster/{Models,Textures}/   ← SM_Hamster_Pip.fbx, TEX_Hamster_Pip.png
│  │  │  ├─ Characters/HumanHand/Models/            ← SM_HumanHand.fbx
│  │  │  ├─ Environment/Cardboard/Models/           ← SM_CardboardBox_*.fbx (5 variants)
│  │  │  ├─ Environment/Props/Models/               ← SM_CardboardTunnel, SM_HorrorCageBar, SM_ExerciseWheel(_Stand),
│  │  │  │                                             SM_WaterBottle, SM_PuzzleGate, SM_PushableCrate,
│  │  │  │                                             SM_SunflowerSeed, SM_CheckpointLantern, SM_ExitDoorway,
│  │  │  │                                             SM_TapeWedge, SM_Carrot, SM_Cucumber, SM_Grapes, SM_Hay_Sheaf
│  │  │  └─ Materials/                              ← Shared MAT_* materials
│  │  ├─ Data/
│  │  │  ├─ Config/                                 ← GameConfig, PlayerConfig, CameraConfig, AudioCatalog, UITheme
│  │  │  └─ Levels/                                 ← Level_3D_Horror_Box.asset (+ legacy assets pending cleanup)
│  │  ├─ Input/                                     ← HamsterControls.inputactions
│  │  ├─ Scenes/
│  │  │  └─ Levels/
│  │  │     └─ Level_3D_Horror_Box.unity            ← Active 3D horror vertical slice
│  │  ├─ Scripts/
│  │  │  ├─ ThreeD/                                 ← Active 3D third-person horror gameplay
│  │  │  ├─ Core/                                   ← GameManager, InputReader, SceneLoader, SaveService, PromptService
│  │  │  ├─ Data/                                   ← Config ScriptableObjects, enums, SaveData DTOs
│  │  │  ├─ UI/                                     ← CrispTextFactory, SafeAreaFitter, ScreenFader, TouchControlsView, UIModalStack, UIRoot
│  │  │  ├─ Utilities/                              ← VolumeMath, PromptFormatter, SaveDataRules, LevelProgressRules, SafeAreaMath
│  │  │  └─ Editor/                                 ← Horror3DSceneBuilder, MainMenuBuilder, DefaultAssetsCreator, ProjectValidator
│  │  └─ Tests/
│  │     ├─ EditMode/                               ← PromptFormatterTests, SafeAreaMathTests, SaveDataRulesTests, VolumeMathTests
│  │     └─ PlayMode/                               ← InputReaderPlayModeTests
│  ├─ ThirdParty/Incoming/HamsterModels/            ← Raw deliveries (never referenced by scenes)
│  ├─ Scripts/                                      ← Legacy prototype folder (kept untouched until user approves cleanup)
│  ├─ Resources/HamsterEscape.inputactions          ← Legacy prototype input asset (do not confuse with _Project/Input/)
│  ├─ Scenes/SampleScene.unity                      ← Untouched Unity template scene
│  ├─ Settings/                                     ← URP template settings (referenced by GUID)
│  └─ Welcome/                                      ← Untouched Unity 2D welcome template
```

### 4.2 Scene build list

| Build index | Scene path | Notes |
| --- | --- | --- |
| 0 | `Assets/_Project/Scenes/Levels/Level_3D_Horror_Box.unity` | Registered by `Horror3DSceneBuilder.Build()`. |

`MainMenuBuilder.cs` can also generate a Main Menu scene; wiring `Bootstrap → MainMenu → Level_3D_Horror_Box` is a follow-up task once the slice loop is finalized.

---

## 5. Assemblies and Namespaces

| Assembly | Path | Platform |
| --- | --- | --- |
| `HamsterEscape.Project.Runtime` | `Assets/_Project/Scripts/HamsterEscape.Project.Runtime.asmdef` | All |
| `HamsterEscape.Project.Editor` | `Assets/_Project/Scripts/Editor/HamsterEscape.Project.Editor.asmdef` | Editor only |
| `HamsterEscape.Tests.EditMode` | `Assets/_Project/Tests/EditMode/HamsterEscape.Tests.EditMode.asmdef` | Editor test runner |
| `HamsterEscape.Tests.PlayMode` | `Assets/_Project/Tests/PlayMode/HamsterEscape.Tests.PlayMode.asmdef` | PlayMode test runner |

Active namespaces under `Assets/_Project/Scripts/`:
- `HamsterEscape.ThreeD` — all 3D horror gameplay components.
- `HamsterEscape.Core` — `GameManager`, `InputReader`, `IGameInput`, `SceneLoader`, `SaveService`, `PromptService`, `Bootstrap`.
- `HamsterEscape.Data` — enums, ScriptableObjects, `SaveData` DTOs.
- `HamsterEscape.UI` — `CrispTextFactory`, `SafeAreaFitter`, `ScreenFader`, `UIModalStack`, `UIRoot`, touch controls.
- `HamsterEscape.Utilities` — pure testable math/rules helpers.
- `HamsterEscape.Editor` — Editor builders and validators.

---

## 6. Runtime Architecture (`HamsterEscape.ThreeD`)

| Component | Responsibility |
| --- | --- |
| `Hamster3DController` | `CharacterController`-based camera-relative movement (`walk 2.8`, `sprint 4.4`), jump (`1.05 m`), rooting while chewing/mounted, checkpoint respawn, procedural waddle/nibble animation on `VisualRoot`. |
| `Hamster3DCamera` | Low over-the-shoulder perspective orbit camera (`FOV 62°`, distance `2.65`), cursor lock/unlock (`Esc`/click), anti-clip `SphereCast`, screen shake (`AddShake`). |
| `Hamster3DChewer` | Forward `SphereCast` (`reach 0.85`, `radius 0.28`) for `CardboardWall3D`. Roots player while chewing, applies energy speed multiplier, decays on release, fires captions (`[crunch!]`, `Too tough to chew...`). |
| `CardboardWall3D` | Chewable 3D barrier (`BoxCollider`). Configurable `chewDuration` and `unchewable` flag. Shakes & shrinks during chewing; disables collider and GameObject on break. |
| `HamsterNeeds3D` | Energy/stamina (`0..100`): passive (`0.6/s`), sprint (`9.0/s`), chew (`6.0/s`). Snacks/seeds call `Feed(amount, boostSeconds)` to restore energy and grant `1.75×` fast-chew boost. |
| `HorrorHandStalker3D` | Giant stalking hand state machine: `Patrol → Telegraph (1.05 s) → Slam (0.16 s) → Hold (0.65 s) → Retract (1.1 s)`. Vertical raycast (`2.2 m`) detects overhead tunnel cover; locks XZ at 65% telegraph for fair dodging; shakes camera and respawns player if caught inside `1.15 m` grab radius. |
| `Wheel3D` | Interactive exercise wheel (`[E]` to mount/dismount, `[W/A/D]` to spin). Rotates drum around local Z, charges to 100% in `3.2 s`, then calls `Gate3D.OpenGate()`. |
| `Gate3D` | Heavy roll-up gate that smoothly translates upward (`+2.2 m` over `1.1 s`) and disables its collider when opened by `Wheel3D`. |
| `WaterBottle3D` | Watches its chewable cradle (`CardboardWall3D`). When broken, tips the bottle (`68°`), swaps the sealed target wall's material to wet, and reconfigures it to chewable (`0.28 s`). |
| `HorrorObjective3D` | Trigger volume for `Seed`, `Snack`, `Checkpoint`, and `Exit`. Spins pickups, feeds `HamsterNeeds3D`, updates `Horror3DHud`, updates player checkpoint, or shows escape banner. |
| `Horror3DHud` | Screen-space overlay HUD subscribing to `GameManager.CaptionRequested`. Displays seeds (`x/3`), energy bar (color shifts on boost/low), transient captions, controls hint, contextual chew bar, contextual wheel charge bar, and escape banner. |

---

## 7. Editor Tooling (`Assets/_Project/Scripts/Editor/`)

- **`Horror3DSceneBuilder.cs`** — `Hamster Escape → Build 3D Horror Prototype (Third-Person)`: idempotently builds `Level_3D_Horror_Box.unity` (fog, lighting, `AppRoot`, `EventSystem`, corridor, tunnels, cage bars, box stacks, hay, Kittu, camera, `Wheel3D` + `Gate3D`, `WaterBottle3D` + cradle + sealed wall, objectives, snacks, `GiantHorrorHand`, `Horror3DHud`), saves it, and registers it in Build Settings.
- **`DefaultAssetsCreator.cs`** — `Hamster Escape → Create Default Config Assets`: creates/verifies `GameConfig`, `PlayerConfig`, `CameraConfig`, `AudioCatalog`, `UITheme`, and `Level_3D_Horror_Box.asset`.
- **`MainMenuBuilder.cs`** — Generates a Main Menu scene.
- **`ProjectValidator.cs`** — Validates project setup/references.

---

## 8. Shared Services (`Core/`, `Data/`, `Utilities/`, `UI/`)

- `GameManager` exposes `State`, `Config`, `Save`, `Scenes`, `Input`, `Prompts`, `UI`, and `CaptionRequested` event.
- `SaveService` stores versioned JSON atomically in `Application.persistentDataPath/save.json` (with injectable directory for EditMode tests).
- `InputReader` wraps `HamsterControls.inputactions` with `ActiveDevice` tracking (`KeyboardMouse`, `Gamepad`, `Touch`).
- `CrispTextFactory` configures crisp supersampled UI text (`dynamicPixelsPerUnit = 2f`, cocoa outline).

---

## 9. Testing Strategy

- **EditMode (`Assets/_Project/Tests/EditMode/`):** Pure logic tests — `PromptFormatterTests`, `SafeAreaMathTests`, `SaveDataRulesTests`, `VolumeMathTests`.
- **PlayMode (`Assets/_Project/Tests/PlayMode/`):** `InputReaderPlayModeTests` (+ planned `ThreeD` PlayMode smoke tests for cover detection, wall chewing, wheel→gate, and bottle→wet wall).
- **Manual checklist:** Run `Horror3DSceneBuilder`, press Play in `Level_3D_Horror_Box.unity`, verify movement, mouse orbit, tunnel cover safety, hand telegraph/slam/respawn, chewable wall break, snacks/energy boost, wheel→gate, bottle→wet wall, seeds, checkpoints, and exit banner.

---

## 10. Performance & Rendering Notes

- Use `HamsterEscape/Model2D` (`ZWrite On`, `ZTest LEqual`) on all 3D meshes so depth sorting works properly with zero transparent/overdraw glitches.
- Keep static low-poly mesh counts lean; strip any auto-imported 3D colliders on visual child prefabs (`StripCollidersAndApplyMat` in `Horror3DSceneBuilder`).
- Steady-state scripts in `ThreeD/` avoid LINQ and per-frame allocations (minor cleanup note: cache `CharacterController` inside `Wheel3D` instead of calling `GetComponent` while mounted).

---

## 11. Change Log

| Date | Version | Change | By |
| --- | --- | --- | --- |
| 2026-12-24 | 1.0–1.1 | Baseline 2.5D URP 2D Renderer architecture, ADRs 001–010. | Spec-driven bootstrap |
| 2026-12-28 | 2.0 | Updated entire architecture to 3D Third-Person Short Horror (ADR-011), Unity `6000.7.1f1`, `HamsterEscape.ThreeD` component table, active repo tree, `Horror3DSceneBuilder`, and Git LFS baseline. | Agent |
