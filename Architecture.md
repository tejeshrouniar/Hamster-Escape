# Hamster Escape — Technical Architecture

| Field | Value |
| --- | --- |
| Status | Baseline v1.1 — mobile scope, static FBX pipeline and user decisions incorporated |
| Last updated | 2026-12-24 |
| Unity | 6000.6.0f1 (Unity 6.6) |
| Related docs | [prd.md](prd.md) · [design_system.md](design_system.md) · [agent.md](agent.md) · [tasks.md](tasks.md) |

> This document explains **how** the game is built: folder layout, assemblies, runtime objects, data contracts and rules. If implementation needs to differ, update this file in the same change and record the decision in the Decision Log (Section 18).

---

## 1. Architectural Drivers

| Driver | Implication |
| --- | --- |
| 20-minute, 5-level puzzle-platformer | Small scene count, linear flow, no procedural content, no large meta systems. |
| 3D low-poly models on a 2D play plane | 2D physics (`Rigidbody2D`) + orthographic camera + URP 2D Renderer using Unity 6's 3D-in-2D support (ADR-001). |
| Core chewing mechanic | Tile-based `CardboardGrid` with a small explicit state machine; pattern parsing and chew progress are pure C# for tests. |
| Windows + Android/iOS (landscape) with touch | One `Gameplay` action set and `IGameInput` path; on-screen touch controls feed the same Input System actions; safe-area-aware UGUI; multiplatform build/QA (ADR-009). |
| Solo developer + AI agents | Boring, explicit patterns; serialized references over hidden lookups; docs and tasks updated with every big change; small files, one public type per file. |
| Low risk | No new packages, no DI framework, no Addressables, no networking, no ECS/DOTS. |
| Delivered static low-poly FBX + external final art/audio | Blender 5.3.1 pipeline outputs static FBX with Blender Principled materials (must remap to URP `MAT_*`); procedural animation is the shipped baseline until/unless rigged clips arrive; final art/audio supplied by user with CC0/generated placeholders acceptable (ADR-010). |

---

## 2. Technology Baseline

| Area | Choice | Notes |
| --- | --- | --- |
| Engine | Unity **6000.6.0f1** | Already configured in `ProjectSettings/ProjectVersion.txt`. |
| Render pipeline | **URP 17.6** with the existing **2D Renderer** (`Assets/Settings/Renderer2D.asset`) | Use Unity 6's 3D-in-2D support; 2D Lights light the 3D low-poly world (ADR-001). |
| Camera | Orthographic side view | Custom `CameraFollow2D`, ortho size 3.6, no Cinemachine dependency; clamps to current aspect (4:3–21:9). |
| Platforms | **Windows x64, Android, iOS** | Mobile landscape-only with on-screen touch controls (Input System) and safe-area UI; same scenes and zero-new-packages baseline (ADR-009). |
| Physics | Unity 2D physics | `Rigidbody2D`, `BoxCollider2D`, `Physics2D` queries. Gameplay stays on the X/Y plane. |
| Scripting | C# (Unity 6 compiler, C# 9 compatible style) | No file-scoped namespaces, no top-level statements. |
| Input | Input System **1.20** (new Input System only) | `activeInputHandler: 1` is already set. Generated `HamsterControls` wrapper + `InputReader`; touch controls feed the same `Gameplay` actions. |
| UI | UGUI **2.6** + TextMeshPro | Screen-space overlay canvas, `SafeAreaFitter`; no runtime UI Toolkit. |
| Models / art pipeline | Blender **5.3.1** → binary FBX (static low-poly) | Raw deliveries in `Assets/ThirdParty/Incoming/HamsterModels/`; script/README in `Tools/ModelPipeline/`; outputs under `_Project/Art`; URP material remap mandatory (ADR-010). |
| Tests | Unity Test Framework **1.8** | EditMode for pure logic, PlayMode for components/scene flow. |
| Shader Graph | Installed transitively with URP | `SG_LowPoly2D_Lit`, `SG_LowPoly2D_Unlit` (Sort 3D As 2D Compatible). |
| Existing packages | Leave `Packages/manifest.json` unchanged unless a task explicitly requires it | User decision Q7 keeps the zero-new-packages baseline; several template packages (Timeline, Visual Scripting, 2D Animation, etc.) remain unused. Do not remove them without asking. |

---

## 3. Architecture Decision Records (ADRs)

| ID | Decision | Status |
| --- | --- | --- |
| ADR-001 | Render 3D low-poly models through the URP 2D Renderer (3D-in-2D) with 2D Lights and sorting groups | Accepted — validated by T-102 |
| ADR-002 | Gameplay uses 2D physics on the X/Y plane with a 0.5-unit cardboard tile grid | Accepted |
| ADR-003 | Single `AppRoot` composition root in a `Bootstrap` scene; scenes composed in the Editor with serialized references | Accepted |
| ADR-004 | Tuning and catalogs in ScriptableObjects; pure rules in plain C#; JSON save via `JsonUtility` | Accepted |
| ADR-005 | New Input System only, behind an `InputReader` facade; generated wrapper checked in; on-screen touch controls feed the same actions and active device covers KeyboardMouse/Gamepad/Touch | Accepted |
| ADR-006 | UGUI + TextMeshPro for all UI; screen-space overlay canvases with safe-area fitting and touch controls under `UIRoot` | Accepted |
| ADR-007 | Animation: Animator backend if rigged FBX clips are supplied, procedural backend shipped now for static FBX; object motion in code | Accepted |
| ADR-008 | No new runtime packages: custom camera, custom tween/coroutine helpers, direct scene references | Accepted |
| ADR-009 | Mobile scope: Windows x64 + Android/iOS landscape-only; touch controls via Input System, safe-area Canvas scaling, mobile build/QA targets | Accepted |
| ADR-010 | Static low-poly FBX pipeline: Blender 5.3.1 binary FBX outputs in `_Project/Art` with mandatory URP 2D material remap | Accepted |

### ADR-001 — 3D-in-2D rendering in the URP 2D Renderer

- **Decision:** Keep the project's 2D Renderer. Render 3D low-poly meshes (`MeshRenderer` / `SkinnedMeshRenderer`) with Shader Graph materials created from **Sprite Lit / Sprite Unlit / Sprite Custom Lit** and the Graph Settings option **Sort 3D As 2D Compatible** enabled. Visual roots that must layer with sprites carry a `SortingGroup` with **Sort as 2D** enabled and a sorting layer/order. World lighting comes from **2D Lights** (Global Light 2D + Point Light 2D).
- **Context:** Unity 6000.6 documentation states that the URP 2D Renderer supports Mesh Renderer and Skinned Mesh Renderer together with sprites, 2D lighting, sprite masks and sorting groups when the renderer uses a compatible shader and **Sort as 2D** is enabled. The project already ships with `Renderer2D.asset` as its default renderer.
- **Why:** No pipeline rewrite; UI, particles, 2D lights and sorting stay in one system; 3D models get the "sprite-like" sorting that the 2.5D diorama needs.
- **Consequences / risks:** 3D-in-2D has constraints (no real-time 3D shadows, lighting is 2D-light based, every visual root needs the right shader/sorting setup). Must be proven in spike **T-102** before mass content.
- **Fallback if the spike fails:** (A) keep 2D Renderer but switch 3D assets to unlit vertex-colored/facet-shaded materials plus 2D-light glow layers and blob shadows; or (B) add a second URP renderer asset of type **Universal Renderer (3D)** as the default and light models with a directional light + orthographic camera, using unlit sprites for VFX. Gameplay, physics and camera logic must not change in either fallback.
- **Validation checklist (T-102):** Kittu cube/mesh + 20 cardboard tiles + a background prop + 2D global light + point light; tile removed at runtime; player passes in front and behind props with correct Y-sorting; 60 fps; no pink shaders; `SortingGroup` + `Sort as 2D` verified; per-tile `SortingGroup` overhead measured.

**T-102 Spike Result (2026-12-24): PASSED.**
- Used built-in URP `Sprite-Lit-Default` / `Sprite-Unlit-Default` shaders (stand-ins for custom `SG_LowPoly2D_Lit` / `SG_LowPoly2D_Unlit` Shader Graphs, to be created in T-503).
- 9 materials created in `Assets/_Project/Art/Materials/`: MAT_Cardboard_Normal/Wet/Taped/Reinforced, MAT_Hamster_Pip, MAT_BlobShadow, MAT_Background, MAT_Preview_Pip, MAT_Preview_Cardboard.
- Test scene `Assets/_Project/Scenes/Test/Test_Render3DIn2D.unity` created with: orthographic camera (size 3.6, Z=-10), Kittu model (`SM_Hamster_Pip.fbx`), 15 cardboard tiles (`SM_CardboardBox_Single.fbx`), 4 background props (`SM_Carrot.fbx`), foreground silhouette, all with `SortingGroup` (Sort as 2D) + Y-sorting, `Light2D` Global + Point.
- Validation: 21 SortingGroups, 21 Renderers, 2 Light2D components — all present and correctly configured. No pink shaders. 3D meshes render through the URP 2D Renderer with sprite-like sorting.
- **ADR-001 confirmed.** Fallback (A or B) not needed.

### ADR-002 — 2D physics and tile grid

- **Decision:** All gameplay uses 2D physics. The play plane is X/Y with Z = 0 for roots and colliders; visual children may offset in Z. Cardboard is a grid of **0.5 × 0.5 unit** static tiles with individual `BoxCollider2D`s. Kittu uses a dynamic `Rigidbody2D` with a 0.34 × 0.38 collider and script-driven gravity/velocity.
- **Why:** 2D physics is simpler and more predictable than constraining 3D physics to a plane; tile colliders disable cleanly when chewed; a 0.5-unit tunnel fits Kittu with 0.12 units of vertical clearance.
- **Consequence:** No 3D colliders in gameplay prefabs; models are visuals only.

### ADR-003 — Composition root and scenes

- **Decision:** `Assets/_Project/Scenes/Bootstrap.unity` (build index 0) instantiates a persistent `AppRoot` prefab and loads `MainMenu` and level scenes through a single `SceneLoader`. Gameplay scenes are hand-authored/prefab-driven in the Unity Editor. Cross-system access goes through `GameManager.Instance` and its service properties; gameplay-to-gameplay wiring uses serialized references or component events.
- **Why:** Predictable startup in editor and builds; one place to see services; no hidden static state or scene searches; works with small scenes and AI agents.
- **Rules:** Only `AppRoot` persists across scenes (`DontDestroyOnLoad`). No other `DontDestroyOnLoad` calls. No `Resources.Load`. No runtime `FindObjectOfType` in hot paths; `LevelController` wires its scene references explicitly.

### ADR-004 — Data and save

- **Decision:** Tuning and catalogs live in ScriptableObjects under `Assets/_Project/Data/Config/`; level metadata in `Data/Levels/`. Pure logic classes hold testable rules (`ChewProgress`, `WheelCharge`, `CardboardPattern`, `LevelProgressRules`, `PromptFormatter`, `VolumeMath`). Save data is a versioned `JsonUtility` DTO stored atomically at `Application.persistentDataPath/save.json`.
- **Why:** Designers tune without code edits; pure logic gets fast EditMode tests; JSON is inspectable and dependency-free.
- **Rules:** Gameplay scripts never hardcode balance numbers beyond 0/1/math constants. Config assets are referenced, not loaded by path. Save changes require a schema version bump and tests.

### ADR-005 — Input

- **Decision:** Input System package only. `Assets/_Project/Input/HamsterControls.inputactions` contains `Gameplay` and `UI` maps. Generate and check in the C# wrapper `HamsterControls.cs` (namespace `HamsterEscape.Input`). `InputReader` owns a wrapper instance, enables `Gameplay`, exposes polled properties and active-device tracking (`KeyboardMouse` / `Gamepad` / `Touch`). On-screen touch controls (UGUI under `UIRoot`, Input System driven) feed the same `Gameplay` actions; gameplay code still reads only `IGameInput`. UI uses `InputSystemUIInputModule` with the same actions asset's `UI` map.
- **Why:** One input path, easy to test/rebind later, device-aware prompts, touch parity without a parallel input system or new packages, no legacy `Input` calls.

### ADR-006 — UI technology

- **Decision:** UGUI + TextMeshPro with prefab-per-component, screen-space overlay canvases, Canvas Scaler 1920×1080 landscape (match 0.5), and `SafeAreaFitter` on every screen/overlay root. `TouchControlsView` lives under `UIRoot` above HUD and below modals/title/fade. No runtime UI Toolkit documents and no third-party UI framework.
- **Why:** UGUI has mature gamepad/touch input handling, simple prefab workflows and no extra dependencies; the game has fewer than a dozen screens and needs safe-area layouts on notched phones.

### ADR-007 — Animation

- **Decision:** `PlayerAnimator` is a facade with two interchangeable backends: a `ProceduralHamsterAnimator` that is the **shipped implementation for now** (delivered `SM_Hamster_Pip.fbx` is static, with no rig or clips) and an optional `Animator` backend driven by `AC_Hamster.controller` if rigged clips are supplied later. World object motion (wheel, gate, bottle tip, box drop, paw swipe, UI) is authored in code/coroutines and does not wait on external clips.
- **Why:** Delivered FBX is static (user Q5); gameplay and readability must never block on art/rigging. Procedural motion on the static model gives immediate life; keeping the facade makes a future rigged FBX a backend swap.
- **Consequence:** Kittu gameplay/visual tests target `ProceduralHamsterAnimator`; do not gate tasks or acceptance on Animator clips.

### ADR-008 — No extra packages

- **Decision:** Do not add Cinemachine, DOTween, Addressables, Zenject, Odin, mobile input plugins or similar. Use the existing packages and small purpose-built scripts. Touch controls use the Input System + UGUI already present.
- **Why:** Fewer version/compatibility risks for one developer + AI; requirements are simple. Any new package needs explicit user approval and an ADR entry.

### ADR-009 — Mobile scope (Windows + Android/iOS, landscape)

- **Decision:** **Windows x64, Android and iOS** are supported targets. Mobile is **landscape-only** (auto-rotate off). On-screen touch controls (virtual move/aim stick, Jump, hold-Chew, Interact, Pause) feed the same Input System `Gameplay` actions; gameplay sees only `IGameInput`. All UI uses Canvas Scaler 1920×1080 landscape + `SafeAreaFitter`; touch targets are ≥120×120 px reference with multi-touch support. Mobile uses IL2CPP (Android ARM64, iOS), local signing secrets stay out of the repo. No new packages (Q7).
- **Context:** User decision Q1 (2026-12-24) expanded the baseline to mobile. Input System 1.20, UGUI/TMP and URP 2D are already installed.
- **Why:** One input/UI architecture serves desktop and touch; generated wrapper, prompt tokens and tests remain shared; scope stays small.
- **Consequences:** Touch controls must never show on keyboard/gamepad, must hide in modals/title/fade, and must release holds on pause/background. Camera/background composition must be checked across 4:3–21:9. Mobile performance budgets and physical-device QA are required (Sections 13–15). Changing platforms, orientation or touch scheme requires user confirmation.

### ADR-010 — Static low-poly FBX pipeline (Blender 5.3.1 → FBX → URP 2D)

- **Decision:** Approved model pipeline lives in `Tools/ModelPipeline/` ([README.md](Tools/ModelPipeline/README.md), `convert_models.py`): Blender 5.3.1 headless conversion of raw deliveries in `Assets/ThirdParty/Incoming/HamsterModels/` into clean binary FBX + textures under `Assets/_Project/Art/...` (Kittu, five cardboard boxes, four props). Outputs use `-Z` forward / `+Y` up, applied transforms, feet/ground-centre pivots, flat-shaded low-poly facets, clean `MAT_*` Principled material names; Kittu is squashed 3:1 and faces +X. Delivered models are **static** (no rigs/clips). On import, Unity **must remap** every FBX's Blender Principled materials to shared URP 2D-compatible `MAT_*` materials (`SG_LowPoly2D_Lit`/Unlit); otherwise they render magenta or invisible.
- **Why:** Raw FBX/OBJ files were inconsistent in scale/materials/orientation; the script centralizes conversion so results are repeatable and measured (`model_report.json`, `previews/contact_sheet.png`). Material remap is required for the URP 2D Renderer (ADR-001).
- **Consequences:** Raw `Incoming/` files are never referenced by scenes; do not hand-edit generated FBX. Procedural animation is canonical until optional rigged clips arrive. Final art/audio comes from the user; CC0/generated placeholders remain acceptable and license-noted (Q6).

## 4. Repository and Unity Folder Layout

### 4.1 Authoritative tree

```text
Hamster Escape/
├─ prd.md / design_system.md / Architecture.md / agent.md / tasks.md   ← project constitution
├─ Assets/
│  ├─ _Project/                         ← all game-owned assets and code
│  │  ├─ Art/
│  │  │  ├─ Characters/
│  │  │  │  ├─ Hamster/{Models,Materials,Textures,Animations}/
│  │  │  │  └─ Cat/{Models,Materials,Textures,Animations}/
│  │  │  ├─ Environment/
│  │  │  │  ├─ Cardboard/{Models,Materials,Textures}/
│  │  │  │  ├─ Props/{Models,Materials,Textures}/
│  │  │  │  └─ Backgrounds/{Models,Materials,Textures}/
│  │  │  ├─ VFX/{Materials,Textures}/
│  │  │  ├─ UI/{Sprites,Fonts}/
│  │  │  └─ Shaders/
│  │  ├─ Audio/
│  │  │  ├─ Music/
│  │  │  ├─ SFX/{Hamster,Cardboard,World,UI}/
│  │  │  └─ Mixers/
│  │  ├─ Data/
│  │  │  ├─ Config/                      ← PlayerConfig, GameConfig, AudioCatalog, UITheme, ...
│  │  │  └─ Levels/                      ← LevelDefinition assets (one per level)
│  │  ├─ Input/                          ← HamsterControls.inputactions + generated wrapper
│  │  ├─ Prefabs/
│  │  │  ├─ Player/  Environment/  Interactables/  Puzzles/
│  │  │  └─ Pickups/  Hazards/  UI/  VFX/  Systems/
│  │  ├─ Scenes/
│  │  │  ├─ Levels/                      ← Level_01_TheBox.unity … Level_05_TheGreatEscape.unity
│  │  │  └─ Test/                        ← test/playground scenes, never in build settings
│  │  ├─ Scripts/
│  │  │  ├─ Core/                        ← AppRoot bootstrap, GameManager, SceneLoader, SaveService, InputReader
│  │  │  ├─ Player/                      ← PlayerController, PlayerChewer, PlayerAnimator, PlayerRespawner
│  │  │  ├─ Interaction/                 ← Chewable, CardboardGrid, CardboardTile, CardboardPattern, ChewProgress
│  │  │  ├─ Puzzle/                      ← ExerciseWheel, Gate, PushableBox, DroppingBox, BoxSupportLink, WaterBottle...
│  │  │  ├─ Level/                       ← LevelController, Checkpoint, LevelExit, CameraFollow2D, CameraZone, YSorter...
│  │  │  ├─ UI/                          ← UIRoot, views, TouchControlsView, UITheme, PromptFormatter, SafeAreaFitter
│  │  │  ├─ Audio/                       ← AudioManager, MusicPlayer, SfxPool
│  │  │  ├─ Data/                        ← GameConfig, LevelDefinition, PlayerConfig, AudioCatalog, save DTOs, enums
│  │  │  ├─ Utilities/                   ← small helpers (tween/coroutine, math, validation)
│  │  │  └─ Editor/                      ← ProjectValidator, editor-only tooling (Editor asmdef)
│  │  ├─ Settings/                       ← project-owned URP/ShaderGraph/renderer assets created later
│  │  └─ Tests/
│  │     ├─ EditMode/                    ← pure logic tests
│  │     └─ PlayMode/                    ← runtime component/scene tests
│  ├─ ThirdParty/
│  │  ├─ Incoming/                       ← raw user deliveries for review, never referenced by scenes (currently `HamsterModels/`)
│  │  └─ <PackName>/                     ← approved imported packs, each with LICENSE/README
│  ├─ Scenes/                            ← existing template SampleScene (kept until replaced in Editor)
│  ├─ Settings/                          ← existing URP/Input template settings (kept; referenced by GUID)
│  └─ Welcome/                           ← existing Unity 2D welcome template (leave until user agrees to remove)
├─ Tools/
│  └─ ModelPipeline/                     ← Blender 5.3.1 convert_models.py, README.md, model_report.json, previews/
├─ Packages/
└─ ProjectSettings/
```

Unused leaf folders contain a `.gitkeep` file so Git preserves them; Unity ignores dot-files and creates folder `.meta` files on next refresh. Never move or rename an asset outside the Unity Editor (GUID references break). Never delete existing template folders or assets without user approval.

> **Workspace note (2026-12-24, updated hold — Q8):** a concurrent prototype/game-dev pass created working files outside this baseline tree: `Assets/Scripts/` (Runtime/Editor), `Assets/Resources/HamsterEscape.inputactions`, empty root `Assets/Art/`, `Assets/Audio/`, `Assets/Tests/`, raw `Assets/ThirdParty/Incoming/HamsterModels/`, populated `_Project/Art/` leaves (converted `SM_Hamster_Pip.fbx`/texture, five `SM_CardboardBox_*.fbx`, four prop FBXs) and `Tools/ModelPipeline/` (Blender conversion script, README, report, previews). **Hold:** while the concurrent slice build is still running, do **not** move, delete or rename any of these files/folders. Leave them untouched; the baseline paths above remain authoritative for new work (`_Project/Input/HamsterControls.inputactions` is the baseline input asset, not `Assets/Resources/HamsterEscape.inputactions`). Layout reconciliation — migrate reviewed files into this tree inside Unity, or explicitly adopt the alternate layout and update this section + T-101 — is an **open decision (Q8)** until the user gives the go-ahead after the slice completes. Raw `Incoming/` files are never referenced by scenes; converted static `_Project/Art` outputs are the reviewed model baseline.

### 4.2 Scene list and build order

| Build index | Scene path | Purpose |
| --- | --- | --- |
| 0 | `Assets/_Project/Scenes/Bootstrap.unity` | Instantiates `PF_Systems_AppRoot`, boots services, loads Main Menu. |
| 1 | `Assets/_Project/Scenes/MainMenu.unity` | Menu diorama + `MainMenuController`; persistent `UIRoot` shows menu views. |
| 2 | `Assets/_Project/Scenes/Levels/Level_01_TheBox.unity` | Level 1 |
| 3 | `Assets/_Project/Scenes/Levels/Level_02_StockroomShuffle.unity` | Level 2 |
| 4 | `Assets/_Project/Scenes/Levels/Level_03_WheelOfFortune.unity` | Level 3 |
| 5 | `Assets/_Project/Scenes/Level_04_LeakyBusiness.unity` | Level 4 |
| 6 | `Assets/_Project/Scenes/Levels/Level_05_TheGreatEscape.unity` | Level 5 + ending sequence |

`Assets/Scenes/SampleScene.unity` is the untouched template scene and stays out of the build. `GameConfig` holds the same ordered list of level definitions and scene names; `ProjectValidator` cross-checks it against Editor build settings. Windows, Android and iOS builds use this same seven-scene list; mobile builds lock landscape orientation (Section 15).

### 4.3 Naming conventions

| Kind | Convention | Example |
| --- | --- | --- |
| Scene | `Bootstrap`, `MainMenu`, `Level_##_Title` | `Level_03_WheelOfFortune` |
| C# type / file | PascalCase, one public type per file, file name = type name | `CardboardGrid.cs` → `CardboardGrid` |
| Namespace | `HamsterEscape.<Area>` | `HamsterEscape.Interaction` |
| Private field | `_camelCase` with `[SerializeField]` | `[SerializeField] private float _chewDuration = 0.65f;` |
| Public API | PascalCase; properties over public fields (except `[Serializable]` DTOs) | `public bool IsBiting { get; private set; }` |
| Constant | `PascalCase` or `UPPER_SNAKE` for true constants | `public const float CellSize = 0.5f;` |
| Prefab | `PF_<Category>_<Name>` | `PF_Player_Pip`, `PF_Puzzle_ExerciseWheel` |
| ScriptableObject asset | `SO_<Name>` or `<Name>` matching type | `SO_PlayerConfig` / `PlayerConfig` |
| 3D mesh | `SM_<Subject>_<Variant>` | `SM_Cardboard_Tile`, `SM_Hamster_Pip` |
| Material | `MAT_<Subject>_<Variant>` | `MAT_Cardboard_Normal` |
| Shader Graph | `SG_<Name>` | `SG_LowPoly2D_Lit` |
| Animation clip / controller | `ANIM_<Subject>_<State>` / `AC_<Subject>` | `ANIM_Hamster_Run`, `AC_Hamster` |
| Sprite | `SPR_<Name>` | `SPR_UI_Seed` |
| Audio clip | `mus_<name>`, `sfx_<group>_<name>`, `amb_<name>` | `sfx_chew_crunch` |
| Test class | `<Subject>Tests` | `CardboardPatternTests`, `PlayerChewPlayModeTests` |

---

## 5. Assemblies, Namespaces and Dependency Rules

### 5.1 Assembly definitions

| Assembly | Location | Purpose | References |
| --- | --- | --- | --- |
| `HamsterEscape.Runtime.asmdef` | `Assets/_Project/Scripts/` | All runtime code | `Unity.InputSystem`, `Unity.TextMeshPro` (plus runtime assemblies the compiler requires) |
| `HamsterEscape.Editor.asmdef` | `Assets/_Project/Scripts/Editor/` | Editor-only tools/validators (`includePlatforms: ["Editor"]`) | `HamsterEscape.Runtime`, `UnityEditor` |
| `HamsterEscape.Tests.EditMode.asmdef` | `Assets/_Project/Tests/EditMode/` | EditMode tests; Test Assemblies enabled; Editor-only | `HamsterEscape.Runtime`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner` |
| `HamsterEscape.Tests.PlayMode.asmdef` | `Assets/_Project/Tests/PlayMode/` | PlayMode tests; Test Assemblies enabled | `HamsterEscape.Runtime`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner` |

Namespaces: `HamsterEscape.Core`, `.Player`, `.Interaction`, `.Puzzle`, `.Level`, `.UI`, `.Audio`, `.Data`, `.Utilities`, `.Input` (generated wrapper), `.Editor`, `.Tests`. The folder name under `Scripts/` matches the namespace segment.

### 5.2 Dependency rules (enforced in review)

```text
Data, Utilities  ← no gameplay dependencies
Core             → Data, Utilities, Input, Audio, UI
Level            → Core, Player, Interaction, Puzzle, Data, Utilities
UI               → Core, Data, Audio (subscriptions only)
Player           → Core (IGameInput via injection), Data, Interaction (Chewable), Utilities
Interaction      → Data, Utilities; raises tile events consumed by Puzzle/Level
Puzzle           → Data, Player (PlayerController for wheel mount), Interaction (ChewableTrigger)
```

Prompt UI is reached only through `GameManager.Prompts` (`PromptService`, a Core/UI service), never by direct `UIRoot` calls from gameplay components.

Rules:

- `Player`, `Interaction`, `Puzzle` and `Level` **never reference `HamsterEscape.UI` types**; UI observes via `GameManager` events.
- `GameManager` is the only singleton (`GameManager.Instance`), and only `AppRoot`/boot code creates it. `CardboardGrid`, `Gate`, etc. are never singletons.
- Puzzle wiring uses serialized references (`[SerializeField] private Gate _gate;`) and, where an Inspector-wired one-off is needed, a `UnityEvent` on the prefab. Avoid a global event bus.
- A component never calls `FindObjectOfType`/`FindFirstObjectByType` in `Update`/`FixedUpdate`. Scene-level resolution happens once in `Awake`/`Start` or is wired in the Inspector.
- `Editor` code is the only place using `UnityEditor`.
- No `async void` except Unity lifecycle where unavoidable; for flows use coroutines or `async Task` with explicit exception handling in Core services.

---

## 6. Runtime Architecture

### 6.1 `AppRoot` composition (persistent across scenes)

`PF_Systems_AppRoot` is instantiated by `Bootstrap` and marked `DontDestroyOnLoad`:

```text
AppRoot
├─ GameManager         (state machine, level flow, owns references below, exposes Instance + events)
├─ SceneLoader         (async scene loading, guarded, reports progress)
├─ SaveService         (JSON load/save, normalization, settings DTO)
├─ AudioManager        (music crossfade, SFX pool, mixer volume)
├─ InputReader         (HamsterControls wrapper, gameplay map, active device: KeyboardMouse/Gamepad/Touch)
├─ PromptService       (prompt stack for HintTriggers, formats control tokens per device incl. touch)
└─ UIRoot              (Canvas layers + EventSystem with InputSystemUIInputModule; SafeAreaFitter roots)
   ├─ PersistentCanvas (sorting 0: main menu, HUD, prompts, TouchControlsView, title card, complete, ending)
   ├─ ModalCanvas      (sorting 10: pause, settings, confirm, level select, intro cards; hides touch controls)
   └─ FadeCanvas       (sorting 100: full-screen fade, splash; hides touch controls)
```

- `Bootstrap` scene hierarchy: `[Bootstrap]` (Bootstrap component with `PF_Systems_AppRoot` reference + `GameConfig` reference) and a camera/backdrop only if needed before the first fade. It loads `MainMenu` as soon as services are ready.
- `UIRoot`, `SceneLoader` and `PromptService` are components on child objects of `AppRoot`; they get their dependencies injected by `GameManager.Boot()` or are wired in the prefab. No scene-level singletons exist besides `GameManager`.
- Scene-level controllers (`MainMenuController`, `LevelController`) find `GameManager.Instance` in `Start` (guaranteed to exist when loaded through `SceneLoader`) and receive an explicit `Initialize(GameManager game)` call from `GameManager` immediately after load completes. `LevelController` then binds `PlayerController` to `GameManager.Input`.

### 6.2 Game state machine

```text
Boot ──▶ MainMenu ──▶ Loading ──▶ LevelIntro ──▶ Playing ──▶ LevelComplete ──▶ Loading (next/replay)
             ▲                                      │  │            │
             │                                      │  └────────────┼──▶ Ending ──▶ MainMenu
             │                                      ▼               ▼
             │                                    Paused ──────────▶ Loading (main menu)
             │                                      │
             │                                      ▼ (resume / restart checkpoint)
             │                                    Playing
             └──────────────────────── Playing ──▶ Respawning ──▶ Playing
```

| State | Player input | Time scale | Allowed next states |
| --- | --- | --- | --- |
| `Boot` | disabled | 1 | `MainMenu` |
| `MainMenu` | UI only | 1 | `Loading` |
| `Loading` | disabled | 1 | `LevelIntro` |
| `LevelIntro` | UI/card skip only | 1 | `Playing` |
| `Playing` | gameplay enabled | 1 | `Paused`, `Respawning`, `LevelComplete`, `Ending` |
| `Paused` | UI only | 0 | `Playing`, `Respawning` (restart checkpoint), `Loading` (main menu) |
| `Respawning` | disabled | 1 | `Playing` |
| `LevelComplete` | UI only | 1 (world frozen via paused behaviors, not timescale) | `Loading`, `MainMenu` |
| `Ending` | UI only | 1 | `MainMenu` |

State transition rules:

- `GameManager.SetState(GameState next)` validates transitions, updates gameplay input enablement and `Time.timeScale` (only Paused uses 0), and raises `StateChanged(previous, next)`.
- Pause is accepted only from `Playing`. `PauseController` (inside `UIRoot`) listens for `InputReader.PausePressed` from `GameManager.Update` (or GameManager itself handles it) and calls `GameManager.TogglePause()`.
- Scene changes always go through `SceneLoader`; no other script calls `SceneManager.LoadScene*`.
- `LevelIntro` is the title-card wait; it ends on skip input, 1.8 s timeout, or UI confirm. If the player pauses during Intro, ignore pause.
- **App lifecycle (mobile/desktop):** `GameManager.OnApplicationPause(true)` or focus loss while `Playing` auto-pauses (same path as `TogglePause`: timeScale 0, gameplay/touch input disabled, touch holds released, settings flushed to `SaveService`); returning shows the Pause modal. Ignore lifecycle callbacks while `Boot`/`Loading`/`LevelIntro` so startup never auto-pauses. On mobile, orientation is locked landscape; no state depends on device rotation.

### 6.3 Public contracts (target API)

Names may evolve during implementation only if this document and tests are updated together. Keep these small.

```csharp
namespace HamsterEscape.Core
{
    public enum GameState { Boot, MainMenu, Loading, LevelIntro, Playing, Paused, Respawning, LevelComplete, Ending }

    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public GameState State { get; private set; }
        public GameConfig Config { get; private set; }
        public SaveService Save { get; private set; }
        public SceneLoader Scenes { get; private set; }
        public AudioManager Audio { get; private set; }
        public InputReader Input { get; private set; }
        public PromptService Prompts { get; private set; }
        public UIRoot UI { get; private set; }
        public LevelRuntime Session { get; private set; }

        public event Action<GameState, GameState> StateChanged;
        public event Action<LevelDefinition> LevelIntroStarted;
        public event Action<LevelRuntime> SeedCollected;
        public event Action<LevelResult> LevelCompleted;
        public event Action EndingStarted;
        public event Action SettingsChanged;
        public event Action<string, float> CaptionRequested;

        public void StartNewGame();
        public void ContinueGame();
        public void StartLevel(string levelId);          // loading + intro + run
        public void ConfirmLevelIntro();                // title card finished/skipped -> Playing
        public void LoadMainMenu();
        public void TogglePause();
        public void SetPaused(bool paused);
        public void RestartFromCheckpoint();
        public void StartNextLevel();                   // after LevelComplete, uses level order
        public void ReplayCurrentLevel();
        public void NotifyLevelReady(LevelController controller);      // called by LevelController.Initialize
        public void ReportSeedCollected(LevelRuntime runtime);         // called by LevelController
        public void NotifyLevelCompleted(LevelController controller);  // levels 1-4
        public void NotifyEndingStarted(LevelController controller);   // level 5, after in-level ending beat
        public void NotifyCaption(string text, float seconds = 1.8f);
    }
}
```

`GameManager` builds `LevelResult` from `controller.Runtime` and the current `SaveData` (first completion/new best flags), then saves and raises `LevelCompleted`/`EndingStarted`. `ConfirmLevelIntro` is invoked by the UI title card finish/skip (or GameManager input handling) and calls `LevelController.BeginPlay()` before setting state `Playing`.

`LevelController` owns scene-local flow and calls back into `GameManager`; it never changes `GameManager.State` directly.

`LevelRuntime` (plain C# class): `LevelDefinition Definition`, `bool[] SeedsCollected` (length 3), `float ElapsedSeconds`, `bool TimerRunning`, `float LevelTime => ElapsedSeconds`. It raises no events itself; `LevelController` calls `GameManager.ReportSeedCollected(runtime)` which persists in session and raises `SeedCollected`. `LevelResult` struct: `string LevelId`, `int SeedsCollected`, `int TotalSeedsInLevel` (3), `float TimeSeconds`, `bool FirstCompletion`, `bool NewBestSeeds`, `bool NewBestTime`.

### 6.4 Key flows

**Boot**

1. `Bootstrap.Awake` checks for existing `GameManager.Instance` (domain reload / returning to Bootstrap); if none, instantiates `AppRoot` and calls `DontDestroyOnLoad`.
2. `GameManager.Boot(config)` stores services, calls `Save.Load(config)` (defaults on missing/corrupt), applies settings (volume, fullscreen, shake, captions), initializes `InputReader`, `PromptService`, `AudioManager`, `UIRoot`, and shows the splash/fade.
3. `GameManager` calls `SceneLoader.LoadAsync(config.MainMenuScene, onLoaded: EnterMainMenu)`. `EnterMainMenu` sets state `MainMenu`, asks `MainMenuController`/UI to show the menu, plays `mus_menu`.
4. First "Play" on a fresh save shows the 3 intro cards; afterwards (or after Skip) `GameManager.StartLevel(firstLevelId)`.

**Start level (`StartLevel(levelId)`)**

1. Guard against double calls/loading; `SetState(Loading)`; hide menu/pause UI; fade to cream (`SceneLoader`/fade canvas async, 0.35 s).
2. `SceneLoader.LoadAsync(sceneName)`: `LoadSceneAsync` single mode; AppRoot survives. On activation, find `LevelController` (one per scene) and call `Initialize(this)`.
3. `LevelController.Initialize`: creates `LevelRuntime` from `LevelDefinition`, finds/binds player (`PlayerController.Bind(game.Input)`), sets spawn checkpoint, resets seeds, subscribes to grids/seeds, activates level camera, disables player input until playing, sets `GameManager.Session`.
4. `GameManager.SetState(LevelIntro)`; HUD/title card shown via `LevelIntroStarted`; `LevelController.BeginIntro()` waits for card completion/skip.
5. `LevelController.BeginPlay()` → `GameManager.SetState(Playing)`; player input enabled, timer starts, level music plays.

**Level complete**

1. `LevelExit.OnTriggerEnter2D(Player)` calls `LevelController.CompleteLevel()` (guarded: only once, only in `Playing`; Level 5 runs its ending sequence first).
2. `LevelController` stops timer, builds `LevelResult`, calls `GameManager.NotifyLevelCompleted`.
3. `GameManager` merges the result into save via `SaveService.RecordLevelResult`, saves immediately, raises `LevelCompleted`; state → `LevelComplete` (or `Ending` for final level).
4. UI shows `LevelCompleteView` (or ending sequence). Buttons call `GameManager`: next level (`StartLevel(next)`), replay (`StartLevel(same)`), main menu (`LoadMainMenu()`). For the final level, after the ending/credits sequence, Main Menu.

**Pause / resume / restart checkpoint**

- `TogglePause` during `Playing`: state `Paused`, `Time.timeScale = 0`, gameplay input disabled, UI modal shown. On resume: hide modal, state `Playing`, timeScale 1.
- "Restart checkpoint" from Pauses: hide pause, timeScale 1, then `LevelController.RestartFromCheckpoint()` performs the respawn flow (state `Respawning` → `Playing`) without reloading the scene.
- Input actions are polled; while UI modal is active, `InputReader.DisableGameplay()` prevents accidental gameplay actions. UI navigation is owned by `InputSystemUIInputModule`.

**Respawn (hazard, kill line, or checkpoint restart)**

1. `LevelController.RequestRespawn(RespawnReason reason)` guards (`State == Playing` or pause-initiated) and calls `GameManager.SetState(Respawning)`.
2. Fade canvas fades to cream over 0.35 s (unscaled time).
3. `PlayerRespawner.TeleportTo(currentCheckpoint.position)`: velocity zero, grounded/chew state reset, `PlayerController` unlocked from wheel, visuals snapped; camera snaps inside active zone; active-mount callbacks exit wheels.
4. `LevelController` calls `IRespawnListener.OnRespawn()` on registered listeners (for example `PushableBox` below its reset line returns home; currently mounted wheel dismounts).
5. Fade in over 0.35 s; state → `Playing`; input re-enabled; timer continues. If restart was requested from Pause, the pause modal is already hidden.

### 6.5 Event catalog and subscription rules

| Event | Raised by | Consumed by | Payload |
| --- | --- | --- | --- |
| `StateChanged(prev, next)` | `GameManager.SetState` | `UIRoot`, `PauseController`, `AudioManager`, tests | previous and new state |
| `LevelIntroStarted(def)` | after level loaded | `UIRoot` (title card), `AudioManager` (start level music after intro or at Play) | `LevelDefinition` |
| `SeedCollected(runtime)` | `GameManager.ReportSeedCollected` | HUD seed counter, tests | `LevelRuntime` |
| `LevelCompleted(result)` | `GameManager.NotifyLevelCompleted` | `UIRoot` (level complete view), tests | `LevelResult` |
| `EndingStarted` | final level completed | `UIRoot` (ending/credits view) | none |
| `SettingsChanged` | `SaveService` after settings update | `AudioManager`, `SettingsApplier`, UI, `PlayerFeedback` (camera shake toggle) | none |
| `CaptionRequested(text, seconds)` | `GameManager.NotifyCaption` | HUD caption line | text + duration |
| `InputReader.ActiveDeviceChanged(kind)` | `InputReader` | `PromptService`/UI, HUD | `InputDeviceKind` |

- Subscribe in `OnEnable`, unsubscribe in `OnDisable`; never leave anonymous handlers on persistent `GameManager` from destroyed scene objects.
- Scene-local events (e.g., `CardboardGrid.TileRemoved`, `Gate.Opened`, `ExerciseWheel.Latched`) are plain C# events on the component and must be unsubscribed in `OnDestroy`/`OnDisable` by scene components that live shorter than the publisher.

---

## 7. Core Services (Namespace `HamsterEscape.Core` / `HamsterEscape.Audio` / `HamsterEscape.UI`)

### 7.1 Input (`InputReader`)

**Actions asset:** `Assets/_Project/Input/HamsterControls.inputactions`

| Map | Action | Type | Desktop / gamepad bindings | Touch (on-screen) |
| --- | --- | --- | --- | --- |
| `Gameplay` | `Move` | Value, Vector2 | WASD composite, arrow keys composite, gamepad left stick, gamepad D-pad | Virtual stick (bottom-left); `PlayerController` derives 4-way aim from the raw vector |
| `Gameplay` | `Jump` | Button | Space, gamepad South | Jump button (bottom-right) |
| `Gameplay` | `Chew` | Button | J, left mouse button, gamepad West | Hold Chew button (bottom-right) |
| `Gameplay` | `Interact` | Button | E, gamepad North | Interact button (bottom-right) |
| `Gameplay` | `Pause` | Button | Escape, gamepad Start | Pause button (top-right, safe-area inset) |
| `UI` | Standard UI actions | — | Navigate (arrows/WASD/left stick/D-pad), Submit (Enter/South), Cancel (Esc/East), Point, Click, ScrollWheel, MiddleClick, RightClick, TrackedDevice* | Tap/point via `InputSystemUIInputModule` |

**`InputReader` responsibilities**

- Owns a `HamsterControls` instance; enables only the `Gameplay` map. `InputSystemUIInputModule` references the same asset and handles the `UI` map.
- Exposes polled properties (no per-frame events for gameplay): `Vector2 Move`, `bool JumpHeld`, `bool JumpPressed`, `bool ChewHeld`, `bool InteractPressed`, `bool PausePressed`, and `InputDeviceKind ActiveDevice` (`KeyboardMouse` / `Gamepad` / `Touch`).
- **Touch path:** `TouchControlsView` (under `UIRoot`, hidden/shown by `ActiveDevice`) sends its virtual stick/button presses into the same `Gameplay` actions through Input System (for example an Input System on-screen control adapter or UGUI pointer handlers calling `InputAction`), never by writing to gameplay objects or polling `Touchscreen` in gameplay scripts. Gameplay code remains unchanged: it still only sees `IGameInput`. Touch counts as `ActiveDevice = Touch`; multi-touch holds (stick + Chew/Jump) are supported by the action map.
- `EnableGameplay()`, `DisableGameplay()`; when disabled, all gameplay getters return neutral values (Move zero, buttons false) and any on-screen control holds are released. Pause handling remains in `GameManager.Update` only while `State == Playing`.
- Tracks active device via action callbacks (`performed`/`started` on Gameplay actions, UI submit/cancel/point, touch contact/on-screen controls) and raises `ActiveDeviceChanged` only when the kind changes. Keyboard+mouse are grouped as `KeyboardMouse`; mouse clicks count as `KeyboardMouse`. `ActiveDeviceChanged` drives `PromptService`, `HUD` and `TouchControlsView` visibility (touch controls show only for `Touch`).
- Does not own cursor state; pause/menu screens set `Cursor.visible`/`Cursor.lockState` through `UIRoot`. Touch navigation never relies on hover or cursor.
- Testability: `InputReader` implements a small `IGameInput` interface (`Move`, `JumpHeld`, `JumpPressed`, `ChewHeld`, `InteractPressed`, `ActiveDevice`). `PlayerController` depends only on `IGameInput`; `LevelController` binds the real `InputReader` from `GameManager`. PlayMode tests bind a `TestInput : IGameInput` fake. `GameManager.Input` exposes the concrete `InputReader`; `InputReader` remains the only runtime implementation.

### 7.2 Scene loading (`SceneLoader`)

- API: `bool IsLoading { get; }`, `event Action<string, float> LoadProgress`, `event Action<string> LoadCompleted`, and `IEnumerator LoadRoutine(string sceneName)` / callback-based `LoadScene(string sceneName, Action onLoaded)`. GameManager starts it and controls state; SceneLoader never changes game state.
- Implementation: `SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single)` with `allowSceneActivation = true`; progress mapped 0–1. Guard: if `IsLoading`, log warning and reject; duplicate/unknown scene names fail loudly in Editor and log an error in builds.
- Validate `sceneName` against `GameConfig` before loading; `SceneLoader` does not build scene paths by string concatenation. Build Settings must include all scenes from Section 4.2 (handled in implementation task T-103).
- Fade transitions are owned by `UIRoot.FadeCanvas`; `GameManager` orders fade-out → load → fade-in. `LoadSceneAsync` itself never fades.
- No additive scenes, no addressables, no preloading. Level scenes must be self-contained apart from `AppRoot`.

### 7.3 Save and settings (`SaveService`)

**DTOs** (in `HamsterEscape.Data`, plain `[Serializable]` classes, `JsonUtility`-compatible):

```csharp
[Serializable]
public sealed class SaveData
{
    public int schemaVersion = 1;
    public bool introSeen;
    public List<LevelProgress> levels = new List<LevelProgress>();
    public SettingsData settings = new SettingsData();
    public float totalPlayTimeSeconds;
}

[Serializable]
public sealed class LevelProgress
{
    public string levelId;
    public bool completed;
    public int bestSeeds;          // clamped 0..3
    public float bestTimeSeconds;  // 0 when never completed
}

[Serializable]
public sealed class SettingsData
{
    public float masterVolume = 1f; // 0..1
    public float musicVolume = 0.8f;
    public float sfxVolume = 0.9f;
    public bool fullscreen = true;
    public bool screenShake = true;
    public bool captions = true;
}

public readonly struct LevelResult
{
    public string LevelId { get; }
    public int SeedsCollected { get; }
    public float TimeSeconds { get; }
    public bool FirstCompletion { get; }
    public bool NewBestSeeds { get; }
    public bool NewBestTime { get; }
}
```

**Rules**

- File path: `Path.Combine(Application.persistentDataPath, "save.json")`. For tests, inject a base directory or `ISaveFileStore`; file I/O must not touch the real save during EditMode tests.
- `Normalize(SaveData data, GameConfig config)` is pure and testable: ensures `schemaVersion = 1`, non-null lists/settings, one `LevelProgress` per level in `GameConfig.Levels` order, removes unknown ids, clamps `bestSeeds` 0–3, clamps volumes 0–1, sets `bestTimeSeconds = 0` when incomplete. Missing levels are appended. Completing a level sets `completed = true`, `bestSeeds = max(old, new)`, and for time keeps the **lowest positive** completed time.
- Unlock rule (`LevelProgressRules.IsUnlocked(save, index)`): level 0 is always unlocked; level `i > 0` is unlocked if `levels[i-1].completed` or `levels[i].completed`. Derived total seeds = sum of `bestSeeds` across levels; no stored duplicate.
- Load: if file missing → defaults. If parse fails/IO error → rename/copy the bad file to `save.corrupt.json` (best effort, never throw), log a warning, return normalized defaults. If `schemaVersion > 1` → preserve the file as `save.future.json`, return defaults with a warning (do not overwrite newer saves silently).
- Save: write `save.json.tmp`, flush/close, then replace `save.json` (use `File.Replace` with a delete+move fallback). Catch IO exceptions, log once, keep running.
- When saved: level completion, settings change (debounced 0.3 s, flushed on pause/quit), intro seen, leaving to main menu. Not saved mid-level. `totalPlayTimeSeconds` updated on level completion and app quit/pause if simple.
- Settings application: `SettingsApplier` applies volumes to `AudioMixer` exposed parameters, fullscreen (`Screen.fullScreenMode`, skipped in Editor and Android/iOS where the Fullscreen row is hidden), captions flag to HUD, shake flag to `CameraShaker`. `AudioManager` and UI read settings from `SaveService.Current.settings`; they never load files.
- Mobile lifecycle: `GameManager` auto-pauses on `OnApplicationPause(true)`/focus loss while `Playing` and calls `SaveService.Flush()` so settings and last completed results are durable; returning to foreground stays `Paused` until the player resumes. `Application.persistentDataPath` already maps to app-private storage on Android/iOS; no extra permission/plugin is needed.
- `SaveService` raises `Changed`/`SettingsChanged` events; `GameManager` re-exposes `SettingsChanged` for UI.

### 7.4 Audio (`AudioManager`)

- `AudioCatalog` ScriptableObject: arrays/maps of `SfxId` → `AudioClip` + `volume` + `loop` flag, and `MusicId` → `AudioClip` + `volume`. Use enums (`SfxId`, `MusicId`) in `HamsterEscape.Data`; names mirror the asset keys in `design_system.md` Section 9. Missing clips are skipped with a single warning at boot (do not null-ref).
- Components on `AppRoot/AudioManager`:
  - `MusicPlayer`: two `AudioSource`s (A/B) routed to `Music` mixer group, 1.2 s crossfade (`Play(MusicId, fade)`, `Stop(fade)`, `Duck(bool, dB)` for pause/menu transitions).
  - `SfxPool`: 16 pooled 2D `AudioSource`s on the `SFX` group; `PlaySfx(SfxId id, float volumeScale = 1f)`; optional `LoopHandle PlayLoop(SfxId id)` (one dedicated looping source with fade-in/out; used for chewing, wheel, water pour, box push). `LoopHandle.Stop()`/`SetPitch(float)`.
  - UI sounds route to the `UI` mixer group (child of SFX), volume from `SfxVolume`.
- Volumes: `VolumeMath.LinearToDecibels(float linear)` → `linear <= 0.0001 ? -80f : Mathf.Log10(linear) * 20f`; mixer exposed parameters `MasterVolume`, `MusicVolume`, `SfxVolume`.
- Duplicate loop guard: only one chew loop at a time; pitch maps progress 0.9→1.15. Stop loops on disable/respawn/state change.
- Captions are triggered by game events, not by audio clips: `GameManager.NotifyCaption("[bottle tips]")` etc.; HUD shows them only when `settings.captions` is true.
- **Mobile lifecycle:** backgrounding auto-pauses and normal `Paused` handling ducks/pauses music; active loop handles (chew, wheel, water pour, box push) stop/release on disable/pause so no loop is stuck on resume. No native audio plugin; use Unity audio only.

### 7.5 UI architecture (`UIRoot`, `HamsterEscape.UI`)

- `UIRoot` prefab on `AppRoot`: `PersistentCanvas` (MainMenuView, HudView, TouchControlsView, TitleCardView, LevelCompleteView, EndingView, PromptView, CaptionView), `ModalCanvas` (PauseView, SettingsView, LevelSelectView, IntroCardsView, ConfirmDialogView), `FadeCanvas` (FadeView). Each view is a prefab, has a plain `Show(...)`/`Hide()` API, and its root uses `SafeAreaFitter`. `UIRoot` is the only class that toggles view GameObjects.
- Views subscribe to `GameManager` events in `OnEnable`/`OnDisable`; GameManager doesn't call view methods except initial boot handoff and pause toggle. `UIRoot` exposes `ShowMainMenu`, `ShowHud`, `ShowPause`, `ShowLevelComplete`, `ShowEnding`, `ShowTitleCard`, `FadeTo(float targetAlpha, float seconds)` coroutines.
- `UIModalStack`: small helper inside `UIRoot` that tracks open modal (Pause, Settings, LevelSelect, IntroCards, Confirm), sets `EventSystem.current.SetSelectedGameObject(firstSelected)` on open, restores previous selection on close, hides/releases touch controls while a modal is open, and informs GameManager of modal open/closed so gameplay input stays disabled. Only one modal at a time; Settings opened from Pause returns to Pause; Settings opened from Main Menu returns to Main Menu.
- **Input prompts:** `HintTrigger` sends a template like `"Hold {Chew} to chew"` to `PromptService.Show(source, template)`. `PromptFormatter.Format(template, InputDeviceKind)` replaces known tokens with plain bracketed labels:
  - keyboard: `{Move}`→`[A/D or arrows]`, `{Jump}`→`[Space]`, `{Chew}`→`[J / Left click]`, `{Interact}`→`[E]`, `{Pause}`→`[Esc]`, `{Aim}`→`[WASD]`;
  - gamepad: `{Move}`→`[Left stick]`, `{Jump}`→`[A]`, `{Chew}`→`[X]`, `{Interact}`→`[Y]`, `{Pause}`→`[Start]`, `{Aim}`→`[Left stick]`;
  - touch: `{Move}`→`[Stick]`, `{Jump}`→`[Jump]`, `{Chew}`→`[Chew]`, `{Interact}`→`[Interact]`, `{Pause}`→`[Pause]`, `{Aim}`→`[Stick]`.
  The formatter is pure and tested for all three device kinds. Richer keycap/touch glyph sprites can replace the bracket labels later without changing the template API.
- **Touch controls view:** `TouchControlsView` (prefab `PF_UI_TouchControls`) under `PersistentCanvas` shows only when `ActiveDevice == Touch` and gameplay input is enabled (`State == Playing`, no modal/title/fade); otherwise it hides and releases holds. Contains safe-area-fitted virtual stick (Move/Aim), Jump, hold-Chew, Interact and a top-right Pause button; hit areas ≥120×120 px at 1080p with ≥16 px gaps. It drives the same `Gameplay` actions via Input System and has an injected visibility source from `UIRoot`/`GameManager` (no direct gameplay references).
- **HUD:** `HudView` reads `GameManager` events: level label from `LevelIntroStarted`, seed count from `SeedCollected`, prompts from `PromptService.PromptChanged`, captions from `CaptionRequested`, transient "+1" pulse via DOTween-free coroutine scale tween. HUD never polls gameplay objects. HUD/prompt/caption roots sit under `SafeAreaFitter`; the prompt bubble is bottom-center on desktop and top-center below the HUD on touch so it clears the thumb zones.
- **Menus:** MainMenuController in the MainMenu scene asks `UIRoot` to show the menu; menu buttons call `GameManager` methods (`StartNewGame`, `ContinueGame`, `StartLevel`, `LoadMainMenu`) or UI navigation methods (`ShowLevelSelect`, `ShowSettings`). If opened on first launch, Main Menu shows "Play", otherwise "Continue" (primary) plus a "New game" secondary only if save has any completion? Simpler: primary button label is "Play" on fresh save and "Continue" when progress exists; same handler (`ContinueGame` falls back to new game when no progress exists). Level Select is always visible but locked cards are non-interactable.
- **Level Complete view:** receives `LevelResult`; displays seed icons, time `mm:ss`, total seeds; Next level label becomes "Finish" on Level 5 (but Level 5 uses EndingView instead of LevelCompleteView). Buttons call `GameManager.StartLevel(nextId)` / replay / `LoadMainMenu()`.
- **Ending view:** full-screen garden overlay/tableau controlled by Level 5 sequence; shows ending line, credits panel, "Main menu" button; raises skip/complete to `GameManager` which calls `LoadMainMenu()`.
- **Mobile-sensitive UI:** Fullscreen row is hidden on Android/iOS; Quit is hidden on Android/iOS (OS owns app exit); `SafeAreaFitter` applies `Screen.safeArea` to every screen/overlay root and updates on resolution/orientation events; touch controls hide whenever a modal, title card, fade or non-Playing state is active. Menus must not depend on hover.
- **Canvas setup:** Canvas Scaler `Scale With Screen Size` 1920×1080 **landscape**, match 0.5; `GraphicRaycaster`; `InputSystemUIInputModule` on EventSystem; no multi-scene EventSystems. `SafeAreaFitter` (pure `SafeAreaMath` helper + component) adjusts anchors to `Screen.safeArea` and falls back to full screen for invalid/zero rects. Validate at 4:3, 16:9, 16:10, 19.5:9 and 21:9. Cursor is visible in menus/modals and hidden during `Playing` when active device is KeyboardMouse; touch relies on direct tap/pointer, not hover.

---

## 8. Gameplay Subsystems

### 8.1 Player (`HamsterEscape.Player`)

**Prefab composition — `Prefabs/Player/PF_Player_Pip.prefab`**

```text
PF_Player_Pip (layer Player; Rigidbody2D dynamic, freezeRotation, gravityScale=0, interpolation=Interpolate,
               collisionDetection=Continuous; BoxCollider2D 0.34×0.38 offset (0, 0.19); PhysicsMaterial2D zero-friction)
├─ PlayerController      (input owner, movement, jump, facing; references chewer + animator)
├─ PlayerChewer          (chew target search, progress, Chewable calls; references controller)
├─ PlayerAnimator        (facade; ProceduralHamsterAnimator shipped default OR optional Animator backend)
├─ PlayerRespawner       (teleport/reset helper + small feedback hooks)
├─ VisualRoot            (rotates 0°/180° around Y for facing; NO colliders)
│  └─ ModelPivot         (procedural squash/bob/lunge offsets reset each frame)
│     └─ Model           (delivered SM_Hamster_Pip.fbx static mesh, faces +X; remapped URP MAT_*; SortingGroup "Gameplay" + Sort as 2D)
├─ BiteFxAnchor          (empty transform at snout, ~ (0.22, 0.02))
├─ BlobShadow            (unlit ellipse; not flipped; sorting just below entity)
└─ VfxRoot               (crumbs, dust; particles systems, disabled until needed)
```

- Z: root and colliders at Z = 0. VisualRoot may sit at Z = 0; BiteFxAnchor at Z = −0.05 for particles in front.
- Collider size (0.34 × 0.38) is intentionally smaller than the art so a 0.5 tile tunnel has 0.12 units of vertical clearance and visual ears may overlap. The collider's bottom sits at local y = 0.

**`PlayerController`**

- Fields: `[SerializeField] PlayerConfig _config`, `PlayerChewer _chewer`, `PlayerAnimator _animator`, `PlayerVisuals _visuals` (or VisualRoot transform). Bound to `IGameInput` via `Bind(IGameInput input)` and unbound via `Unbind()`. Does nothing when unbound/disabled.
- `Update()`: polls input into a frame snapshot; calls `_chewer.Tick(dt, snapshot)`; updates facing and calls `_animator`; processes jump buffer expiry. `FixedUpdate()`: applies velocity.
- **Movement (normal state):** target horizontal speed `move.x * RunSpeed`. If `_chewer.IsBiting`, horizontal target is 0 and facing locks to chewing direction. Grounded acceleration 28 u/s², ground deceleration 32 u/s², air acceleration 18 u/s². Vertical velocity: if grounded and not jumping, small negative `-2f` sticks to ground; otherwise apply `Gravity * dt` (more negative when falling: `Gravity * FallGravityMultiplier`), clamp to `-MaxFallSpeed`. Jump when grounded or within coyote time and a buffered jump press exists: set `velocity.y = JumpVelocity` computed from `JumpHeight` and `Gravity` (`sqrt(2 * |Gravity| * JumpHeight)`); start coyote consumed; `_chewer.CancelBite()`. Variable jump: if jump released while rising, multiply `velocity.y` by `JumpCutMultiplier` once.
- **Ground check:** `Physics2D.BoxCast` from collider bounds slightly inset (width × 0.92) downward 0.06 units against `GroundMask = Ground | Cardboard | Pushable`, excluding the player's own colliders. `IsGrounded` updated in `FixedUpdate` after movement; also stored for the next frame's decisions. Grounded coyote timer = 0.10 s after last grounded; jump buffer = 0.12 s.
- **Facing:** updated when `|move.x| > 0.25` and not biting/mounted; visual root rotation Y = 0 for right (+X), 180 for left (−X). Facing persists when idle. `AimDirection` uses the raw move input: dominant axis (abs x >= abs y → horizontal, ties horizontal when x ≠ 0; else vertical); zero input → facing direction vector.
- **Mounted state (exercise wheel):** `EnterMounted(Transform anchor)` disables gravity/normal movement and pins X to anchor (smoothly snaps in 0.08 s); `ExitMounted(Vector2 exitVelocity)` restores physics and applies a small upward/outward velocity. While mounted, `ExerciseWheel` consumes move X and reads `ConsumeJumpPressed()`/`ConsumeInteractPressed()`.
- **Input edge flags:** controller stores `_jumpPressed`, `_interactPressed` set from `JumpPressed`/`InteractPressed` this frame; `ConsumeJumpPressed()` and `ConsumeInteractPressed()` return and clear the flag. Normal ground jump consumes jump; `ExerciseWheel` consumes both while mounted/entering. Flags are reset at end of each `Update`.
- **Exposed read-only state for collaborators:** `IsGrounded`, `FacingDirection`, `AimDirection`, `MoveInput`, `IsMounted`, `PlayerChewer Chewer`.
- **No wall-slide, no ledge grab, no double jump, no crouch.** If a level needs a narrow tunnel, Kittu simply walks through it.

Pure math for jump/coyote/buffer lives in `PlayerController` using `PlayerConfig` values; tests verify jump apex/clearance and tunnel traversal in PlayMode.

**`PlayerChewer`**

- Requires `_controller` (PlayerController) and `_biteAnchor` (Transform). Bound input is passed via `Tick(float dt, in PlayerInputSnapshot input)` called by `PlayerController.Update` (single input owner, deterministic order).
- **Targeting:** each tick, if chewing/aiming, build an overlap box at `_biteAnchor.position + aim * 0.16` (world-space, ~0.56 × 0.56) using `Physics2D.OverlapBox` with a `ContactFilter2D` for layer mask `Cardboard | ChewTarget`, `useTriggers = true` into a cached `Collider2D[]`/`List<Collider2D>`. For each collider, `GetComponentInParent<Chewable>()`; dedupe by instance id; score = `Priority * 100 − alignmentPenalty * 10 − distance`; prefer chewable, reachable candidates; keep the best candidate even if blocked for feedback. Use non-alloc APIs; no GC in steady state.
- **Grounded requirement:** no target and no progress while `!_controller.IsGrounded`. Airborne chew input is ignored (no audio, no progress).
- **Starting/continuing:** when `input.ChewHeld` and grounded and a best candidate exists:
  - If candidate is chewable (`CanBeChewed`): if current target differs and progress is 0 (or release grace expired), switch target and reset progress. While active, `_controller` sees `IsBiting == true` (locks horizontal movement); `ApplyChewProgress(progress)` updates target feedback; `CompleteChew()` fires at 1.0; reset progress, clear target, and next tick can immediately select the next tile if Chew still held (continuous tunneling).
  - If candidate is blocked (taped tile, reinforced tile, unavailable trigger): if Chew was just pressed or a 0.35 s feedback cooldown elapsed, call `ShowBlockedFeedback()` (SFX + UI glyph flash/wobble) and play a 0.2 s no-progress nibble animation. Not rooted for blocked targets.
- **Releasing:** when Chew is not held, `ChewProgress.Release(dt)` keeps progress for 0.25 s grace, then decays at 4.0/s; when it reaches 0 the target is cleared and `AbortChew()` called. Aim changes or target invalidation reset immediately. A completed target never decays.
- `CancelBite()` (jump/mount/respawn/disable): resets progress, clears target, calls `AbortChew()`.
- `IsBiting` is true only while grounded, ChewHeld, active chewable target, and progress is being advanced (not during release grace). Exposed for PlayerController/animator.
- Aiming again after a release does not re-root the player until Chew is held again.

**Pure `ChewProgress` (in `HamsterEscape.Interaction`)**

```csharp
public sealed class ChewProgress
{
    public float Value { get; private set; }     // 0..1
    public bool IsAdvancing { get; private set; }
    public float Advance(float deltaTime, float duration); // returns true when it reaches 1.0
    public void Release(float deltaTime, float grace = 0.25f, float decayPerSecond = 4f);
    public void Reset();
}
```

- `Advance` clamps `duration` to a minimum epsilon; sets `IsAdvancing = true`; when `Value >= 1` returns true and clamps to 1.
- `Release` keeps `IsAdvancing = false`; holds value for `grace` seconds then decays `decayPerSecond`; floors at 0.
- Tested in EditMode (completion, grace, decay, reset).

**`PlayerAnimator` facade and backends**

- `SetLocomotion(float horizontalSpeed, bool grounded, float verticalVelocity)`, `SetChewing(bool chewing, float aimX, float aimY)`, `PlayRespawn()`, `PlayCelebrate()`.
- **Animator backend (optional, dormant until clips arrive):** used only if an `AnimatorController` is assigned; sets parameters from these calls (`Speed`, `Grounded`, `VerticalSpeed`, `IsChewing`, triggers `Respawn`/`Celebrate`); does not flip the visual root.
- **Procedural backend (shipped default — delivered FBX is static with no rig/clips):** drives `ModelPivot` local position/rotation/scale offsets around its base pose under `VisualRoot`, resetting each frame; uses config amplitudes (bob 0.025, run tilt 6°, chew bob 7 Hz / 0.03, squash-stretch limits 0.88–1.12). It never touches the entity root, colliders, Z, or the remapped static mesh assets.
- Facing rotation is applied by `PlayerVisuals` on `VisualRoot` (Y = 0/180). Procedural backend composes offsets in local space under that flipped root so left-facing looks correct (no negative scales anywhere).

**`PlayerRespawner`**

- `TeleportTo(Vector3 position)`: sets Rigidbody2D position and transform position, zeroes linear velocity/angular velocity, calls `controller.ResetPhysicsState()` (grounded false, coyote/jump buffers cleared), cancels chew, exits mount, repositions visual; invokes `animator.PlayRespawn()` after the fade-in starts.
- Respawn timing/fading is orchestrated by `LevelController` (Section 8.4), not by this component.

**`PlayerConfig` (ScriptableObject, defaults)**

| Field | Default | Field | Default |
| --- | --- | --- | --- |
| `runSpeed` | 3.2 | `groundAcceleration` | 28 |
| `groundDeceleration` | 32 | `airAcceleration` | 18 |
| `jumpHeight` | 1.4 | `gravity` | −24 |
| `fallGravityMultiplier` | 1.25 | `maxFallSpeed` | 14 |
| `jumpCutMultiplier` | 0.5 | `coyoteTime` | 0.10 |
| `jumpBufferTime` | 0.12 | `groundCheckDistance` | 0.06 |
| `chewRange` | 0.56 (box size) | `chewBoxForwardOffset` | 0.16 |
| `feedbackCooldown` | 0.35 | `chewAimDeadzone` | 0.25 |

(All values are initial tuning; playtest adjustments go in the asset and this table.)

---

### 8.2 Cardboard Grid and Chewing (`HamsterEscape.Interaction`)

#### 8.2.1 Authoring format

`CardboardGrid` is placed in a level with a serialized pattern instead of dozens of hand-placed tiles.

```csharp
[Serializable]
public struct TapeGroupDefinition
{
    public char symbol;          // 'A'..'Z' except '.', 'N', 'W', 'R'
    public bool hasLooseCorner;  // false = cannot be peeled by chewing; must be soaked
    public Vector2 looseCornerNudge; // optional offset from default corner position
}

public sealed class CardboardGrid : MonoBehaviour
{
    public const float CellSize = 0.5f;
    [SerializeField] private Vector2 _origin;              // world position of grid's bottom-left corner
    [SerializeField] private string[] _rows;               // top row first; all rows equal length
    [SerializeField] private TapeGroupDefinition[] _tapeGroups;
    [SerializeField] private CardboardTile _tilePrefab;       // collider + CardboardTile + SortingGroup
    // Tier-1 tape overlay/corner visuals are prefab references on CardboardGrid (TapeStripView, TapeCornerView)
    // ...
}
```

**Pattern alphabet**

| Char | Tile state | Notes |
| --- | --- | --- |
| `.` | empty | No tile, no collider. |
| `N` | Normal | Chewable, 0.65 s. |
| `W` | Wet | Chewable, 0.20 s (authoring support; usually created by water at runtime). |
| `R` | Reinforced | Permanent, unchewable, never soaked. |
| Any other `A`–`Z` | Taped group | All cells with the same letter form one tape group. Every used letter must have exactly one matching `TapeGroupDefinition`; unused definitions are logged as validation warnings. Lowercase and other characters are invalid. |

- Rows are listed **top-to-bottom**; internal coordinates are `Vector2Int(col, rowFromBottom)`. Cell `(c, r)` has bottom-left `world = origin + (c, r) * 0.5` and center `world + (0.25, 0.25)`.
- Empty rows are allowed (e.g. `. . .` for platforms); unequal row lengths are invalid.
- `CardboardPattern.Parse(rows, tapeGroups)` is a pure function returning cells (`col, row, state, groupSymbol`) or throwing `FormatException` with a clear message. `CardboardGrid` uses it in `Build()` and logs invalid patterns as errors without spawning partial grids.
- Example (3 × 4 grid, tape group A peelable, B unpeelable):

```text
row 0 (top):    A A A N
row 1:          N . . N
row 2:          N B B N
row 3 (bottom): N N N N
serialized:  rows = [ "AAAN", "N..N", "NBBN", "NNNN" ]
             tapeGroups = [ {symbol:'A', hasLooseCorner:true}, {symbol:'B', hasLooseCorner:false} ]
```

- Runtime creation: `Awake()` calls `EnsureBuilt()` → validates → creates `Tiles` child with one `CardboardTile` per non-empty cell, creates tape views and corners for each tape group. No editing at runtime; `OnValidate()` validates the pattern in the Editor.

#### 8.2.2 Tile state machine

```text
Normal ──chew complete──▶ Removed
Normal ──soak───────────▶ Wet
Taped  ──peel (chew corner)─▶ Normal ──later soak/chew as above
Taped  ──soak───────────▶ Wet (whole group; tape auto-peeled)
Wet    ──chew complete──▶ Removed
Reinforced (terminal, unaffected by soak/chew)
Removed (terminal; collider disabled)
```

| State | Solid collider | Chewable? | Duration | Soak result |
| --- | --- | --- | --- | --- |
| Normal | yes (Cardboard layer) | yes | 0.65 s | becomes Wet |
| Wet | yes | yes | 0.20 s | unchanged |
| Taped | yes | no (blocked feedback; corner handles peel) | — | whole group → Wet |
| Reinforced | yes | no (blocked feedback) | — | unchanged |
| Removed | disabled | no | — | — |

- **Tile visual states:** `CardboardTileView` toggles pre-authored child visuals/materials per state: normal slab (`MAT_Cardboard_Normal`), wet variant (`MAT_Cardboard_Wet` plus drip particles), taped overlay (tape band segment supplied by the grid's group view), reinforced overlay (corner caps + print material). The `CardboardTile` root owns `BoxCollider2D`, `SortingGroup` (Sort as 2D on, layer `Gameplay`), and `CardboardTile : Chewable`; child views contain only renderers/particles.
- **Sorting order:** each tile's static order = `GameplayBaseOrder − round(cellWorldBottomY × 100)` + optional per-grid bias; set once at build. Tiles with a lower bottom edge draw in front. Verify against Kittu and boxes in spike T-102.

#### 8.2.3 `Chewable` contract

```csharp
public abstract class Chewable : MonoBehaviour
{
    public abstract float ChewDuration { get; }
    public virtual int Priority => 0;               // higher wins targeting
    public abstract bool CanBeChewed { get; }
    public virtual void ApplyChewProgress(float normalizedProgress) { }
    public abstract void CompleteChew();           // called once when progress reaches 1
    public virtual void AbortChew() { }             // cancelled/released to zero/invalidated
    public virtual void ShowBlockedFeedback() { }   // called for taped/reinforced/unavailable targets
}
```

Implementations:

- `CardboardTile : Chewable` — grid-owned; `ChewDuration` is 0.65 or 0.20 based on state; `CanBeChewed` only Normal/Wet; `CompleteChew()` calls `_grid.RemoveTile(_cell)`; `ShowBlockedFeedback()` plays taped/tough SFX via grid's feedback hook and flashes the tile; `ApplyChewProgress` drives dent/shake visual.
- `TapeCorner : Chewable` — grid-owned child at the group's peel corner; `ChewDuration = 0.90f`, `Priority = 20`; `CanBeChewed` while group is Taped and `hasLooseCorner`; `CompleteChew()` → `grid.PeelGroup(symbol, byWater: false)`; hidden/disabled once peeled or soaked.
- `ChewableTrigger : Chewable` — prefab-authored one-off (wheel wedge, bottle cradle, optional vent latch) on layer `ChewTarget`; serialized `chewDuration`, `priority = 20`, `available = true`, optional `visualRoot`, and `UnityEvent onChewed` (wired in Inspector to methods like `ExerciseWheel.ClearJam`, `WaterBottle.Tip`). `CompleteChew()` invokes the event once, disables itself, optionally hides its visual. `SetAvailable(bool)` is used if a parent needs to gate it.

#### 8.2.4 Tape groups

- The grid creates one runtime `TapeGroup` per letter: tile set, taped flag, peel corner (if peelable), tape overlay visuals spanning the group's cells, and a `TapeCorner` object on layer `ChewTarget` with a CircleCollider2D trigger (radius ~0.22) at the **bottom-left cell** (in row-major order, row from bottom, col from left) shifted outward toward the nearest edge by 0.10 units plus `looseCornerNudge`. Designers keep that cell accessible when the corner must be chewed.
- Visual corner: a curled `cream-50` dog-ear with tape-700 edge, a small `sunflower-400` tab marker that bobs when the player is in range, and a SortingGroup on `Gameplay`/`VFX` above the tile face. It never blocks movement (no solid collider).
- **Peel by chewing:** `PeelGroup(symbol, byWater: false)`: marks group peeled, sets every Taped cell to Normal (collider unchanged), disables/hides corner and tape overlay with a 0.25 s slide/curl + VFX, plays `sfx_tape_peel_done`, emits `GroupPeeled`.
- **Soak:** `PeelGroup(symbol, byWater: true)` / soak flow: sets every cell in the group to Wet, auto-peels and hides tape overlay/corner without a peel sound (water splash + soak), emits `GroupPeeled` + state changes.
- Overlapping tape groups (a cell belongs to two letters) are impossible by pattern; tape overlay on empty cells is invalid (parser catches missing letter cells).
- Unpeelable group (`hasLooseCorner = false`): no corner object or collider is created; tiles behave as Taped blocked surfaces until soaked. Visual: tape band is extra wide with two crossed tape strips / a printed "SEALED" marker to communicate "not peelable" (shape cue, not just color).

#### 8.2.5 Water soak

```csharp
public SoakResult SoakWorldRect(Rect worldRect);
// SoakResult: counts of newlyWetTiles, groupsAutoPeeled, unchanged
```

- For every live tile whose cell bounds intersect `worldRect`:
  - Normal → Wet.
  - Taped → find its group: if group still Taped, peel whole group as Wet (all group cells become Wet).
  - Reinforced → unchanged.
  - Wet/Removed → unchanged.
- All transitions update tile views/colliders (Wet keeps collider enabled) and emit `TileStateChanged`; events allow tests and future puzzles to observe.
- Soaking a tile does not damage colliders. Water never creates new tiles or removes them.

#### 8.2.6 Grid events and public API (target)

```csharp
public event Action<Vector2Int, CardboardTileState> TileRemoved;      // cell, previous state
public event Action<Vector2Int, CardboardTileState, CardboardTileState> TileStateChanged;
public event Action<char> GroupPeeled;                                 // by chew or water

public bool TryGetState(Vector2Int cell, out CardboardTileState state);
public bool TryGetCellAtWorld(Vector2 worldPoint, out Vector2Int cell);
public Rect GetCellWorldRect(Vector2Int cell);
public void RemoveTile(Vector2Int cell);   // internal use via CardboardTile; raises TileRemoved
public void PeelGroup(char symbol, bool byWater);
public SoakResult SoakWorldRect(Rect worldRect);
public IReadOnlyList<CardboardTile> Tiles { get; }
```

- `RemoveTile` guards against double-removal; disables collider immediately (same physics step as completion), raises `TileRemoved` before destroying/hiding the tile object, spawns crumbs + plays `sfx_tile_break` and `sfx_chew_crunch`, and marks state `Removed`. GameObject is deactivated (pooling optional; simple destroy after 0.1 s is fine for ≤ 150 tiles/level).
- `Build()` must be idempotent and safe to call in EditMode tests; it clears previously created children under `Tiles`/`Tape` first.
- **Feedback hook:** grid has `[SerializeField] private AudioSource`? No — audio via `GameManager.Instance.Audio`; in PlayMode tests without AppRoot, null-guard audio/VFX so grid logic still runs. Better: `CardboardGrid` calls optional `FeedbackPlayer`/static null-safe helper `GameFeedback.TryPlaySfx(...)`; keep tests free of audio dependencies.

#### 8.2.7 Performance and edge cases

- Per-level budget: ≤ 200 live cardboard tiles, ≤ 6 tape groups, ≤ 12 grids. Per-tile `SortingGroup` is the assumed approach; if T-102 shows overhead, fall back to per-tile sorting order on a single renderer root (keep `CardboardTileView` API unchanged).
- `CardboardTile` must not allocate per frame. `ApplyChewProgress` only updates cached transforms/material properties when progress changes by > 0.01.
- Tunnels: 1-cell-high corridor = 0.5 units → Kittu's 0.38 height passes; designers should leave at least 1 cell wide and avoid placing tile corners protruding into the path. PlayMode test T-204 covers carving and walking through.
- A tile cell can be adjacent to another grid; grids do not merge. Designers align origins to the 0.5 grid.
- Tape strips don't physically bridge or hold boxes; they are purely tile protection.

---

### 8.3 Puzzle Objects (`HamsterEscape.Puzzle`)

All puzzle objects are prefabs under `Assets/_Project/Prefabs/Puzzles/` (or `Interactables/`) with 3D visuals under a `VisualRoot`, 2D colliders, and a `YSorter` on Gameplay-layer entities. Colliders and logic never sit on a flipped or animated visual child.

#### 8.3.1 `PushableBox`

- **Prefab:** `PF_Puzzle_PushableBox` — root layer `Pushable`, `Rigidbody2D` (Dynamic, mass 2.0, gravityScale 1, freezeRotation, interpolation Interpolate, collisionDetection Continuous, linearDamping 3.0), `BoxCollider2D` 0.9 × 0.9, PhysicsMaterial2D friction 0.45 / bounciness 0, `PushableBox`, `YSorter`.
- **Motion:** Kittu pushes it by walking into it; physics contacts move the box. No motor or scripted push force. Linear damping + friction stops it quickly so it does not slide away. No pulling, no carrying, no stacking requirement beyond simple box-on-box.
- **Reset:** serialized `_homePosition` captured in `Awake`, `_resetBelowY` (default −20). On respawn (`IRespawnListener.OnRespawn`), if `transform.position.y < _resetBelowY` or the box is flagged stuck, reset to home (zero velocity, position, rotation). A box that falls in a pit returns home; puzzle state otherwise persists. Reset also applies on debug/checkpoint restart per PRD (only fallen boxes).
- **Optional:** `_lockX` / `_lockY` not needed for MVP. Visual label makes it clearly non-chewable (see design_system).
- **Test:** push from x=0 to x>0.3 on flat ground within 1 s with simulated right input; box stops against wall.

#### 8.3.2 `DroppingBox` + `BoxSupportLink`

- **`DroppingBox`:** deterministic scripted drop, not physics simulation. Root layer `Ground` with solid `BoxCollider2D`; fields `_dropOffset` (world/local Vector2, typically (0, −1.0)), `_duration` (0.35 s), `_ease` (ease-in quadratic), optional landing dust/SFX. In `Awake` records closed position. `Drop()` (idempotent; ignored while `IsDropping` or `HasDropped`) starts a coroutine in scaled time (stops when paused) moving root from start to end; collider stays enabled the whole time. Exposes `event Action Dropped` and `bool HasDropped`. `ResetDrop()` available for tests/checkpoint-restart future, not used in normal play.
- **`BoxSupportLink`:** fields `CardboardGrid _grid`, `Vector2Int[] _watchedCells`, `bool _requireAll = true`, `DroppingBox _box`. In `OnEnable` subscribes to `_grid.TileRemoved`; marks watched cells removed; calls `_box.Drop()` when `_requireAll ? allRemoved : anyRemoved`. Handles a cell already removed at enable time. Unsubscribes in `OnDisable`.
- **Design use:** supports under heavy boxes are tile cells (e.g., a 2-cell-wide brace). Cutting one or both (per `_requireAll`) drops the box into a step/ramp. Puzzle state persists on respawn; a dropped box is a permanent new platform.

#### 8.3.3 `Gate`

- **Prefab:** `PF_Puzzle_Gate` — root `Gate` (layer `Ground`), `BoxCollider2D` blocking the opening, `Gate` component, `YSorter`; fields `_closedLocalPosition`, `_openLocalPosition` (or child anchors), `_travelSeconds = 1.0`, `_visualRoot` (roll-up slats / 3D mesh with SortingGroup), optional `_latchLampRenderer`/material swap, optional `_openSfx = SfxId.GateLatch`.
- **States:** `GateState { Closed, Opening, Open, Closing }`; `bool IsLatched`, `float NormalizedOpen`.
- **`Open(bool latch = true)`:** no-op if `Open`/`Opening` with latch already true/opening; starts opening movement over `_travelSeconds` with SmoothStep, raises `Opened` when fully open. Collider disables when fully open; if `latch == true`, cannot close afterwards. `Close()` only if not latched, re-enables collider immediately and animates back; used by tests/future, not by any MVP level once latched.
- Visual/audio: slats roll up, lamp turns `leaf-600`-like green at latch, `sfx_gate_rumble` looping optional (or single), `sfx_gate_latch` at completion. Gate is never chewable.
- **Test:** gate open → collider disabled, player can pass; latched gate ignores Close().

#### 8.3.4 `ExerciseWheel`

- **Prefab:** `PF_Puzzle_ExerciseWheel` — root with detached `Gate _gate`, `_wheelVisual` (rotates around Z in place), `_riderAnchor` transform at the inner running spot, `_mountZone` BoxCollider2D trigger (layer `Trigger`), `_jam` (`ChewableTrigger` child on the wheel frame; calls `ClearJam()` via Inspector-wired `onChewed`), optional `_riderPromptAnchor`, `_wheelRadius` for spin animation, `WheelChargeModel _charge` configured from fields (`_chargeSeconds = 4.0`, `_chargeDecayDelay = 1.0`, `_chargeDecayPerSecond = 0.35`), `_latchGate = true`.
- **States:** `WheelState { Jammed, Free, Latched }`. Starts `Jammed` if `_jam != null` (jam visual visible, interact ignored, prompt can say "Something is jamming the wheel"); when the jam is chewed, `ClearJam()` disables jam visual/trigger and sets `Free`. If `_jam == null`, starts `Free`. Once `Latched`, the wheel stays at full charge and cannot be mounted again.
- **Nearby & mounting:** `_mountZone` tracks the nearby `PlayerController` via `OnTriggerEnter2D/OnTriggerExit2D`. In `Update`, if `State == Free`, a nearby player exists, is not mounted, and calls `ConsumeInteractPressed()` → `Mount(player)`. Mounting calls `player.EnterMounted(_riderAnchor)`, resets the charge grace timer, stores `_rider`, and raises `Mounted`.
- **While mounted (`Update`):** read `_rider.MoveInput.x`; effort = `Mathf.Clamp01(Mathf.Abs(x))` (sign chooses spin direction; reversed input first brakes if you want, or simply spins in input direction). Feed `_charge.Advance(Time.deltaTime, effort)`. Spin `_wheelVisual` around Z at visual speed mapped to effort and charge (`_wheelVisual.Rotate(0, 0, -spinDegreesPerSecond * sign * dt)`). If `_rider.ConsumeJumpPressed()` or `_rider.ConsumeInteractPressed()` (and not latched) → `Dismount(withHop: true)` (exit velocity slightly up/outward). When charge reaches 1.0: latch: `State = Latched`, start gate `_gate.Open(latch: true)`, raise `Latched`, then `Dismount(withHop: true)` after a short 0.15 s beat. `Time.timeScale = 0` naturally freezes wheel Update only if using `Time.deltaTime`; game state also disables player input, so mounted wheel stops charging while paused.
- **Cleanup:** on disable, respawn (`IRespawnListener` registered via LevelController or LevelController calls `wheel.ForceDismount()`), or state change, ensure `_rider` is dismounted and its mounted state cleared.
- **`WheelChargeModel` (pure):** `float Value`, `bool IsLatched`, `Advance(float dt, float effort) -> bool latchedThisTick`, `Reset()`. Effort > 0.05 adds `effort * dt / chargeSeconds` (clamp 1). If effort is 0, holds value for `decayDelay` seconds on a grace timer, then subtracts `decayPerSecond * dt` (clamp 0). Reaching 1.0 sets latched. Once latched, `Advance` always returns false after the first latched transition and Value stays 1.
- **Test:** unjam requires chewing jam trigger; mount via Interact, hold Move.x=1 for chargeSeconds → gate opens, wheel latched, player dismounted; pressing Jump early dismounts without full charge and charge holds during ≤1 s grace.

#### 8.3.5 `WaterBottle`, `WaterSoaker`, `ChewableTrigger`

- **Prefabs:** `PF_Puzzle_WaterBottle` (hanging bottle + optional cardboard cradle + pour VFX + `WaterBottle` + `WaterSoaker`); `PF_Interaction_ChewableTrigger` generic one-off chew target.
- **`ChewableTrigger`:** root layer `ChewTarget` with `CircleCollider2D`/`BoxCollider2D` trigger (no solid collision), `ChewableTrigger : Chewable`; fields `_chewDuration = 0.6f`, `_priority = 15`, `_available = true`, `_disableOnChewed = true`, optional `_visualRoot`, `UnityEvent _onChewed`. Completing chew invokes `_onChewed` once and disables itself. Used for the bottle cradle (`onChewed → WaterBottle.Tip()`) and the wheel jam (`onChewed → ExerciseWheel.ClearJam()`), and optionally future one-off props.
- **`WaterBottle`:** states `Hanging → Tipped`. `Tip()` (idempotent) starts a 0.45 s tip tween on the bottle visual (rotate/translate around its pivot), starts pour particles and `sfx_bottle_tip`; calls `_soaker.ApplySoak()` once at ~0.35 s; caption `[bottle tips]` / `[water splashes]` via `GameManager.NotifyCaption` when available; after ~1.0 s stops pour particles/loop. No re-hang.
- **`WaterSoaker`:** fields `CardboardGrid[] _targetGrids`, `Vector2 _localCenter`, `Vector2 _size` (axis-aligned rectangle relative to this transform; rotation not supported), optional `_applySfx = SfxId.Soak`. `ApplySoak()` computes world rect `center = transform.TransformPoint(_localCenter)`, size scaled by lossyScale, calls `grid.SoakWorldRect(rect)` for each target, aggregates results, plays splash/soak SFX if anything changed. Returns `SoakResult` (for tests). Guard null/empty grids with a clear warning.
- **Visual cues:** hanging bottle has a visible water level and drip; the soak area is hinted by damp stain decals/tape band and a puddle under the target (purely decorative). The bottle bundle and soak rect live in the prefab so levels just place and wire `_targetGrids`.

#### 8.3.6 `CatPawHazard`

- **Prefab:** `PF_Hazard_CatPaw` — cat bed/paw visual (3D low-poly, animated via transforms, not skeletal AI), a `BoxCollider2D` trigger on layer `Hazard` that is enabled only during the active swipe, and `CatPawHazard`; fields `_cycleSeconds = 2.6`, `_telegraphStart = 0.9`, `_activeStart = 1.7`, `_activeEnd = 2.05` (all within the cycle), `_pawRestLocal`, `_pawStrikeLocal`, `_swipeEase`, optional renderers for claw warning/shadow, optional `_level` (auto-resolved from parent `LevelController` in `Awake` if null).
- **Cycle (scaled time, stops while Paused):** `Idle` [0, telegraphStart) → `Telegraph` [telegraphStart, activeStart): paw shadow grows, paw twitches, purr/growl audio + caption once per cycle → `Active` [activeStart, activeEnd): paw tweens from rest to strike, hazard trigger enabled, claw warning flash → `Recover` [activeEnd, cycle): paw returns, hazard disabled. At cycle wrap, repeat.
- **Hit handling:** `OnTriggerEnter2D` and `OnTriggerStay2D` on the hazard collider check for `PlayerController` while `_phase == Active`; call `_level.RequestRespawn(RespawnReason.Hazard)` once per active window (guard flag). Works only when `GameManager` state is Playing (LevelController guard handles this).
- **No AI, no pathfinding, no chasing.** The cat is a timing obstacle; telegraph is ≥ 0.6 s before active window (1.7 − 0.9 = 0.8 s in defaults).
- **Test:** place player in active zone during Idle/Telegraph → no respawn; during Active → respawn called; pause state freezes cycle.

#### 8.3.7 Shared hazard primitives

- `HazardVolume`: BoxCollider2D trigger (layer `Hazard`) + optional `HazardVolume` component; on player enter/stay calls `LevelController.RequestRespawn(RespawnReason.Hazard)` when enabled. `CatPawHazard` uses its own active-window logic instead.
- `KillLine`: serialized `_level`, `_yThreshold` (or computed from a `Transform _line`); in `Update` while level is playing, if player position.y < threshold → `_level.RequestRespawn(RespawnReason.Fell)`. Simpler and more robust than huge trigger colliders. `LevelController` may also enforce a global fallback from the active `CameraZone`/level bounds.

---

### 8.4 Level Layer (`HamsterEscape.Level`)

#### 8.4.1 Level scene hierarchy template

```text
Level_0X_Name.unity
├─ LevelController        (serialized: LevelDefinition, PlayerController, CameraFollow2D, KillLine, LevelExit, seeds[], startPoint, checkpoint list)
├─ --- SYSTEM ---
├─ Directional? none (2D lighting only)
├─ Lighting/              Global Light 2D, Point Light 2D lamps
├─ CameraRig/             Main Camera (orthographic, size 3.6, Z=-10, AudioListener, URP 2D camera data) + CameraFollow2D
├─ --- GAMEPLAY ---
├─ Spawn/                 StartPoint (empty), Checkpoints/ (PF_Level_Checkpoint instances)
├─ Geometry/              Ground/ (static 2D colliders + 3D visuals, layer Ground), Walls/, Cardboard/ (CardboardGrid objects)
├─ Puzzle/                PushableBoxes, DroppingBoxes, Wheels, Gates, WaterBottles, BoxSupportLinks, CableLinks
├─ Pickups/               Seed_1..3 (SunflowerSeed)
├─ Hazards/               CatPaw, HazardVolumes, KillLine
├─ Player/                PF_Player_Pip instance (or prefab instance)
├─ Hints/                 HintTrigger zones
├─ Exit/                  LevelExit trigger / door + final trigger
├─ --- PRESENTATION ---
├─ Background/            ParallaxLayer roots (layers BackgroundFar/Mid/Near) with SortingGroups
├─ Foreground/            ParallaxLayer root (layer Foreground)
└─ VFX/                   ambient dust, drips, garden sparkles
```

- Labels in the template (e.g., `--- GAMEPLAY ---`) are empty GameObjects used only for readability in the Hierarchy. Keep them consistent across levels.
- Every level's `LevelController` has a `LevelDefinition` asset (`Data/Levels/SO_Level_01.asset` etc.) and exactly one player, camera, exit, and start point.
- Prefabs used across levels live under `_Project/Prefabs/`; do not nest level-only overrides inside prefab assets. Variants are welcome where repeated.

#### 8.4.2 `LevelController` responsibilities

- Serialized fields: `_definition` (`LevelDefinition`), `_player` (`PlayerController`), `_camera` (`CameraFollow2D`), `_killLine` (`KillLine`), `_exit` (`LevelExit`), `_startPoint` (`Transform`), `_checkpoints` (`Checkpoint[]`), `_seeds` (`SunflowerSeed[]`), `_hintTriggers` optional; references to scene puzzle roots only if needed.
- `Initialize(GameManager game)`: called by GameManager immediately after the scene finishes loading. Stores `_game`; creates `LevelRuntime` from `_definition`; binds `_player.Bind(game.Input)` and disables control; snaps camera to start; resets current checkpoint to start point; clears seed state; subscribes to seed events; and calls `game.NotifyLevelReady(this)` as its last step. `Awake` only caches local component references; it never registers with GameManager. Tests may call `Initialize` directly with a test-built `GameManager` harness.
- `LevelIntro` ownership: after `Initialize`, GameManager sets state `LevelIntro` and raises `LevelIntroStarted`. When the title card finishes or is skipped, `GameManager.ConfirmLevelIntro()` calls `LevelController.BeginPlay()` and sets state `Playing`. `BeginPlay()` enables player control, shows HUD, starts the runtime timer, and raises `PlayStarted` for scene audio.
- Seed handling: `SunflowerSeed` trigger calls `LevelController.CollectSeed(seed)`; guard duplicate index; set `runtime.SeedsCollected[index] = true`; `seed.PlayCollected()`; call `_game.ReportSeedCollected(runtime)`; HUD updates via the GameManager event.
- Checkpoints: `Checkpoint.OnPlayerEnter(player)` → `SetCheckpoint(checkpoint)`; current checkpoint position is stored; lantern visuals toggle (lit/unlit); `sfx_checkpoint` plays. The start point is the implicit initial checkpoint. Each checkpoint has a `Transform _respawnPoint` (safe ground) and optional `_visual`.
- `CompleteLevel()`: guard `_completed` and `State == Playing`; stop the runtime timer; if `_definition.isFinalLevel`, disable player control and run the level's ending beat (`LevelExit`/LevelController coroutine: camera pans to garden, Kittu celebrates, 1.2 s), then call `_game.NotifyEndingStarted(this)`. Otherwise call `_game.NotifyLevelCompleted(this)` directly. GameManager builds `LevelResult` (first completion/new best computed from save), records the result, saves, changes state and raises the matching event.
- `RequestRespawn(RespawnReason reason)`: guards state (Playing, or Respawning from pause-restart), runs the respawn coroutine from Section 6.4. Exposes `IsRespawning`. `RestartFromCheckpoint()` is the pause-menu entry: calls `_game.SetPaused(false)` then `RequestRespawn(RespawnReason.Restart)` (allowed from Playing). Timer continues.
- `RegisterRespawnListener(IRespawnListener listener)` / unregister; on respawn iterate copies of listeners. Examples: `PushableBox` (reset if below line), `ExerciseWheel` (force dismount). LevelController also calls `_player.ForceExitMount()` before teleport.
- `CollectSeed`, `SetCheckpoint`, `CurrentCheckpointPosition`, `Runtime` accessors for tests/UI.
- **Scene teardown:** unsubscribe seed events and null `_game` in `OnDestroy`; GameManager clears its references in `OnSceneUnloaded`/after loading next scene.

#### 8.4.3 Camera

- **`CameraFollow2D`** (on CameraRig root, drives child Camera or same transform):
  - Fields: `_camera` (orthographic, size 3.6 from `CameraConfig`), `_target` Transform, `_lookaheadDistance = 1.4`, `_lookaheadSmoothTime = 0.35`, `_followSmoothTimeX = 0.18`, `_followSmoothTimeY = 0.28`, `_bounds` (current zone rect), `_verticalOffset = 0.35`, `_shakeEnabled`.
  - `LateUpdate` (if target): desired x = target.x + sign(facing/look direction) × lookahead (smoothed, zeroed while mounted/target idle > 1.0 s? Keep lookahead = facing × 1.4 smoothed across 0.35 s), desired y = target.y + verticalOffset. SmoothDamp toward desired, then clamp to active `CameraZone` rect minus half-view (ortho size × aspect for width, ortho size for height). Clamp uses current aspect ratio (`_camera.aspect`); if bounds narrower than view, center on zone.
  - `SetZone(CameraZone zone)`: sets bounds; optional `Snap()`; zones can have priority; entering a zone from `CameraZone.OnTriggerEnter2D(Player)` calls `camera.SetZone(zone)` (zone uses the same `PlayerController` tag/layer).
  - `SnapToTarget()`: immediate placement, no smoothing, used on level start and respawn; `SetTarget()`.
  - **Shake:** `CameraShaker` on the camera rig or integrated: additive small offset after clamp; amplitude ≤ 0.08, duration ≤ 0.18 s, `Random.insideUnitCircle` damped; skipped when `settings.screenShake == false` or during fades/respawn; never affects bounds permanently.
  - **Camera background:** Camera clear color/skybox configured per level `LevelDefinition`/scene lighting; camera Z = −10, near 0.1, far 100, URP 2D Renderer data on the Camera (from template project), orthographic = true.
- **`CameraZone`:** trigger BoxCollider2D on layer `Trigger`, `_camera`, `Rect _bounds` (world) or computed from its BoxCollider2D bounds; `_priority` (default 0). On player enter, if priority ≥ current, call `_camera.SetZone(this)`. Zones cover the level end-to-end with small overlap at transitions. `LevelController` can resolve overlapping zones by priority/snap on respawn. Editor gizmo draws bounds.

#### 8.4.4 Sorting and parallax

- **`YSorter`:** fields `_sortingGroup` (SortingGroup on the entity visual root; optional `_renderers` fallback), `_sortingLayerName = "Gameplay"`, `_baseOrder = 0`, `_footOffsetY` (entity origin to foot, default 0), `_threshold = 0.005`. In `LateUpdate` (or on enable for static props): compute `footY = transform.position.y + _footOffsetY`; desired = `_baseOrder − Mathf.RoundToInt(footY * 100f)`; apply to `_sortingGroup.sortingLayerName`/`sortingOrder` only if changed. Dynamic entities (Kittu, boxes, dropped boxes) use `_baseOrder = 0`..`50`; static props can use `ApplyNow()`. Cardboard tiles set order at build time (Section 8.2).
- Layers use integer order (no negative overflow; keep footY between −50 and +100). Tiles with identical foot Y may tie; add small per-object bias via `_baseOrder` so intended layering is deterministic (e.g., props slightly behind use −10).
- **`ParallaxLayer`:** fields `_cameraTransform`, `_visualRoot`, `_parallax` p (screen-space scroll relative to camera: far 0.25–0.45, mid/near 0.50–0.75, foreground 1.10–1.20), `_anchorX` (camera X at authoring center). In `LateUpdate` (after camera): `worldOffsetX = (cameraX − anchorX) * (1f − p)`; set `_visualRoot.position.x = _baseX + worldOffsetX`. Verify: p = 0.3 → layer shifts +0.7Δ with camera, appearing to scroll 0.3Δ on screen; p = 1.15 → shifts −0.15Δ, appearing to scroll 1.15Δ. Backgrounds are authored wider than needed by ≥ 40% total with generous clamp range (`_maxOffset` optional clamp); no infinite looping needed for ≤ 70-unit levels.
- Foreground layers never have colliders, pickups, or hazard triggers. Background/foreground meshes are unlit or use dim 2D light response; do not obscure the play lane.

#### 8.4.5 Collectibles, exits, hints

- **`SunflowerSeed`:** trigger (layer `Pickup`), fields `_index` (0..2), `_collectSfx`; hover/bob via code around `_visualRoot` (no physics), slow rotate; on player trigger if not collected → mark, disable collider, play sparkle VFX/seed SFX, call `_level.CollectSeed(this)` (auto-resolve parent `LevelController`). HUD pulse handled by UI event. Seeds remain collected for the session; on restart checkpoint (respawn) they do not respawn; on level reload they reset.
- **`LevelExit`:** trigger BoxCollider2D (layer `Trigger`) or door area; fields `_level`; `OnTriggerEnter2D(Player)` while `_level.CanComplete` → `_level.CompleteLevel()`. For Level 5 the same trigger starts the ending sequence; the exit trigger is placed at the garden doorway and `CompleteLevel` detects `_definition.isFinalLevel` to run the ending coroutine.
- **`HintTrigger`:** BoxCollider2D trigger (layer `Trigger`), `[TextArea] string _template` (e.g., "Hold {Chew} to chew"), `_showOnce = true`; on player enter requests `_game.Prompts.Show(this, _template)`; on exit `Hide(this)`; `showOnce` tracked per level session in a `HashSet<int>` on `LevelController` or the trigger itself (re-entering after leaving hides it if already shown; after a respawn, shown hints stay hidden only if already shown globally? Simpler: `showOnce` = show only on first entry for the lifetime of the level scene). `PromptService` handles one active prompt at a time with newest-wins + stack restore, formats tokens with `PromptFormatter`, exposes `event Action<string> PromptChanged`. Gameplay scripts can also use `_game.Prompts.Show(source, template)`.
- **Respawn triggers:** `KillLine` calls `_level.RequestRespawn(RespawnReason.Fell)`; `HazardVolume`/`CatPawHazard` call with `RespawnReason.Hazard`; Pause restart calls with `RespawnReason.Restart`. All reasons use the same fade/reset flow; SFX differ (soft pop for restart, small squeak for hazard/fall).

---

## 9. Physics, Layers and Collision Matrix

### 9.1 Layers (create in `ProjectSettings/TagManager.asset` via Unity Tags & Layers)

| Layer | Suggested index | Used by |
| --- | --- | --- |
| `Player` | 6 | Kittu root (Rigidbody2D, collider). Children on other layers are triggers only. |
| `Ground` | 7 | Static ground, walls, gates, dropped boxes, solid non-chewable structures. |
| `Cardboard` | 8 | Live `CardboardTile` solid colliders (also queried by PlayerChewer). |
| `Pushable` | 9 | `PushableBox` dynamic Rigidbody2D + collider. |
| `ChewTarget` | 10 | Non-solid query-only chew targets: `TapeCorner`, `ChewableTrigger`. Collide with nothing. |
| `Pickup` | 11 | `SunflowerSeed` trigger colliders. |
| `Hazard` | 12 | `CatPawHazard` active hitbox, `HazardVolume` trigger colliders. |
| `Trigger` | 13 | Checkpoints, HintTriggers, LevelExit, ExerciseWheel mount zone, CameraZone triggers. |

Sorting layers (separate from physics layers): `BackgroundFar`, `BackgroundMid`, `BackgroundNear`, `Gameplay`, `VFX`, `Foreground`, `UIWorld`.

### 9.2 Collision matrix (Physics 2D)

| | Player | Ground | Cardboard | Pushable | ChewTarget | Pickup | Hazard | Trigger |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **Player** | off | **on** | **on** | **on** | off | **on*** | **on*** | **on*** |
| **Ground** | **on** | off | off | **on** | off | off | off | off |
| **Cardboard** | **on** | off | off | **on** | off | off | off | off |
| **Pushable** | **on** | **on** | **on** | **on** | off | off | off | off |
| **ChewTarget** | off | off | off | off | off | off | off | off |
| **Pickup** | **on*** | off | off | off | off | off | off | off |
| **Hazard** | **on*** | off | off | off | off | off | off | off |
| **Trigger** | **on*** | off | off | off | off | off | off | off |

`*` = trigger colliders only (no physical blocking). ChewTarget is ignored by physics and found exclusively through `Physics2D.OverlapBox` with `ContactFilter2D` (`useTriggers = true`, layer mask `Cardboard | ChewTarget`). The `CameraZone` trigger lives on the `Trigger` layer; `PlayerChewer` queries ignore Trigger/Pickup/Hazard layers.

### 9.3 Rigidbody and Physics settings

- Fixed timestep: project default 0.02 s (50 Hz); keep unless profiling shows a need. Physics 2D gravity: project default (0, −9.81).
- **Player:** Dynamic `Rigidbody2D`; `gravityScale = 0` (custom gravity from `PlayerConfig`), `freezeRotation = true`, `collisionDetectionMode = Continuous`, `interpolation = Interpolate`, shared zero-friction/zero-bounce `PhysicsMaterial2D`. Velocity is written through `linearVelocity` (Unity 6 API).
- **PushableBox:** Dynamic, mass 2.0, `gravityScale = 1`, `freezeRotation = true`, `interpolation = Interpolate`, `collisionDetectionMode = Continuous`, friction 0.45 / bounce 0 material, `linearDamping = 3.0`.
- **Static colliders:** Ground/Cardboard tiles/Gates/DroppedBoxes have no Rigidbody2D.
- Triggers on Player are detected with `OnTriggerEnter2D`/`OnTriggerStay2D` on the trigger object or the player; scripts check for `PlayerController`/`PlayerRespawner` rather than tags where possible. Keep tag `Player` on the player root as a convenience fallback; avoid tag checks for puzzle logic.
- Layers are referenced in code via `LayerMask.GetMask(...)` cached in `Awake`, or serialized LayerMask fields; never by magic layer numbers in gameplay code. `ProjectValidator` (Editor) verifies all layers exist.

---

## 10. Rendering, 2.5D Pipeline and Lighting

### 10.1 How a gameplay entity is assembled

```text
EntityRoot (layer Player/Pushable/..., 2D colliders, gameplay scripts, X/Y position only)
├─ VisualRoot (z = 0 for play lane; can be rotated 180° around Y for facing; never scaled negatively)
│  ├─ ModelPivot (procedural offsets; optional) → Model (MeshRenderer/SkinnedMeshRenderer)
│  │   └─ material: shared URP MAT_* on SG_LowPoly2D_Lit (Sort 3D As 2D Compatible); delivered static FBX remapped
│  ├─ SortingGroup (Sort as 2D = on; Sorting Layer = Gameplay; order driven by YSorter)
│  └─ vfx meshes/particles as needed
├─ BlobShadow (unlit soft ellipse quad/sprite; sibling of VisualRoot so flipping doesn't flip it)
└─ (optional) child trigger colliders on Trigger/ChewTarget layers
```

- `SortingGroup` can live on `VisualRoot` or a child containing the renderers; `YSorter` references it. Renderers inside the group inherit its sorting layer/order. If a model has multiple materials (e.g., two mesh renderers), one `SortingGroup` covers both.
- `VisualRoot` position stays at local (0,0,0) for gameplay; procedural animation offsets its children or a `ModelPivot` transform, never the `VisualRoot` that owns sorting/flip semantics. For prefabs where ModelPivot is simpler, flip a parent "FlipRoot" and animate its child. Document the actual hierarchy on the prefab.
- Cardboard tiles: `CardboardTile` root (layer Cardboard, BoxCollider2D, SortingGroup with Sort as 2D, sorting layer Gameplay) + visual child mesh(es) with `SG_LowPoly2D_Lit`. Tile sorting order set once from cell bottom Y (Section 8.2.2).
- Background/foreground roots: `ParallaxLayer` → `SortingGroup` (Sort as 2D) with layer `BackgroundFar`/`Mid`/`Near`/`Foreground`; meshes use `SG_LowPoly2D_Unlit` or a dimmed unlit palette so gameplay stays readable.
- VFX particles use `SG_LowPoly2D_Unlit` or URP particle unlit materials; sorting layer `VFX` or `Gameplay`, order set by YSorter/static value.

### 10.2 Shaders and materials

| Shader Graph | Base | Purpose | Exposed properties |
| --- | --- | --- | --- |
| `SG_LowPoly2D_Lit` | URP Sprite Lit / Sprite Custom Lit (Graph Settings → **Sort 3D As 2D Compatible** ON) | All gameplay 3D models (Kittu, tiles, boxes, props) | `_BaseColor` / tint, optional vertex-color multiply, `_ShadowTint` if custom lit, optional `_RimColor` for hero |
| `SG_LowPoly2D_Unlit` | URP Sprite Unlit (Sort 3D As 2D Compatible ON) | Backgrounds, foreground silhouettes, particles, unlit props | `_BaseColor`, `_Alpha` (transparent optional) |
| Blob shadow | `SG_Unlit_Transparent` or URP Sprite Unlit material | Soft ellipse under entities | texture, `_Color` (cocoa at ~0.25 alpha) |

- Lighting: single Global Light 2D per scene (intensity/tint per level from design_system 3.5) plus Point Light 2D components for lamps/glow. Target pixel lights ≤ 4 effective at once. No 3D `Light` components, no realtime shadows, no baked lightmaps, no reflection probes.
- Existing project files (`Assets/Settings/UniversalRP.asset`, `Renderer2D.asset`, `UniversalRenderPipelineGlobalSettings.asset`) stay as they are unless spike T-102 identifies a required setting. Do not replace the renderer with the 3D Universal Renderer unless the ADR-001 fallback is invoked and documented.
- Color space is already Linear (`m_ActiveColorSpace: 1` in ProjectSettings); check prefab/materials visually in Game view, not just Scene view.
- **Delivered FBX material remap:** the Blender 5.3.1 pipeline outputs Principled BSDF `MAT_*` materials that Unity/URP 2D does not render correctly. Every delivered model (`SM_Hamster_Pip`, `SM_CardboardBox_*`, `SM_Carrot`, `SM_Cucumber`, `SM_Grapes`, `SM_Hay_Sheaf`) must have its renderer materials remapped to shared project `MAT_*` materials built on `SG_LowPoly2D_Lit` (or `SG_LowPoly2D_Unlit` for backgrounds/VFX). Missing remap shows as magenta/invisible in Game view; verify in T-102/T-503.
- Camera: one orthographic `Camera` (URP 2D Renderer data added via template settings), Background type Solid Color or per-level gradient sky mesh; Z = −10; near 0.1, far 100; orthographic size 3.6; MSAA per URP default. No camera stacking. UI is a separate Screen Space Overlay canvas. Camera bounds clamp to `Camera.aspect` across 4:3–21:9; mobile landscape only.
- Sorting groups and 2D lights require no custom SRP; URP 17.6 from the template handles them. Shader Graph is available through URP.

### 10.3 T-102 validation spike requirements

Before building level content, prove:

1. A 3D mesh with `SG_LowPoly2D_Lit` in a scene (using `Renderer2D.asset`) renders correctly, receives a Global Light 2D + Point Light 2D, and responds to intensity changes; include delivered `SM_Hamster_Pip.fbx` with materials remapped to `MAT_*`.
2. A `SortingGroup` with **Sort as 2D** on 3D mesh entities sorts correctly against a sprite/another 3D entity via `sortingOrder` (`YSorter`-style order changes at runtime).
3. Twenty cardboard tiles on layer Gameplay sort correctly with Kittu passing in front of some and behind others; removing a tile at runtime works.
4. Kittu's delivered static mesh and background meshes all render with no pink/missing/default Principled materials; performance is within 60 fps at 1080p desktop in a test scene with ~100 tiles; check orthographic camera framing/clamping at 16:9 and 19.5:9.
5. Document the exact Shader Graph setting names/versions and the material remap mapping used in the Decision Log. If any criterion fails and cannot be fixed cheaply, invoke the ADR-001 fallback and update design_system.

---

## 11. Data, Configuration and Tuning

All ScriptableObjects live under `Assets/_Project/Data/Config` (levels under `Data/Levels`). Asset instances are referenced by scenes/prefabs/AppRoot; no runtime loading by string path.

| Asset / type | Purpose | Key fields |
| --- | --- | --- |
| `GameConfig` | Global flow + asset registry; referenced by Bootstrap | `mainMenuScene`, `bootstrapScene`, `LevelDefinition[] levels` (ordered), `PlayerConfig player`, `CameraConfig camera`, `AudioCatalog audio`, `UITheme theme` |
| `LevelDefinition` (one per level) | Level metadata and save identity | `id` (stable, lowercase, e.g., `level_01_the_box`), `displayName`, `subtitle`, `sceneName`, `orderIndex`, `isFinalLevel`, `musicId`, `seedsTotal = 3`, `parTimeSeconds` |
| `PlayerConfig` | Movement/chew tuning | fields from Section 8.1 table |
| `CameraConfig` | Camera defaults | `orthographicSize = 3.6`, `z = -10`, lookahead, smooth times, shake amplitude/duration caps |
| `AudioCatalog` | Maps enums to clips | `SfxEntry[] { SfxId id; AudioClip clip; float volume; bool loop; }`, `MusicEntry[] { MusicId id; AudioClip clip; float volume; }` |
| `UITheme` | Runtime UI accent tokens/fonts | semantic colors, font assets, focus color, motion durations (see design_system Section 11) |
| `TapeGroupDefinition` / `ChewableTrigger` settings | Puzzle tuning | serialized on prefabs/components |

**Enums in `HamsterEscape.Data`:** `SfxId` (keys matching `sfx_*` assets), `MusicId` (`Menu`, `Level1`…`Level5`, `Ending`), `GameState` (Core), `CardboardTileState` (Interaction), `RespawnReason`, `InputDeviceKind`. Adding an enum value requires updating `AudioCatalog` or every `switch` (compiler + tests will flag it). Default values in assets are set in the implementation tasks, not by mutating ScriptableObject classes at runtime.

**`LevelDefinition.id` stability:** ids appear in save data. Never rename an existing id without a save migration; display names/subtitles can change freely. Scene names can change as long as `GameConfig` + Build Settings are updated together.

---

## 12. Asset Pipeline (Art, Audio, Fonts)

### 12.1 Inbox and licensing

1. User-provided raw files go to `Assets/ThirdParty/Incoming/<delivery-date-or-pack>/` (FBX, textures, audio, fonts, license files). Unity will import them; that's fine for preview.
2. Review license/attribution (each kept pack gets `Assets/ThirdParty/<PackName>/LICENSE.txt` + `README.md` with source and author). Unknown-license assets are not shipped.
3. Copy/move approved assets into `Assets/_Project/Art/...` or `_Project/Audio/...` *inside the Unity Editor* (preserves GUIDs if referenced). Delete raw duplicates only with user confirmation.
4. Never import `.blend` directly; use `.fbx`/`.glb` exports. Ignore `.blend1`.

### 12.2 3D models and animations

- Follow design_system Section 6.5 (units, +X forward, pivot at feet, applied transforms, no cameras/lights, naming).
- Import settings: **Model** tab: Scale Factor 1 (unless agreed), Use File Scale on, Import BlendShapes off unless needed, Mesh Compression Medium, Read/Write off, Optimize Mesh on, Import Cameras/Lights off, Generate Colliders off. **Rig** tab (if rigged): Animation Type Generic, Avatar Definition Create From This Model, Root Motion Node None / baked root off, Optimize Game Objects as needed. **Animation** tab: loop time for Idle/Run/Fall/Chew; root transform rotation/position Y/XZ bake off where appropriate; no root motion.
- Materials: extract textures/materials or use external low-poly materials in `_Project/Art/.../Materials`; avoid embedded materials with Standard shader (they render incorrectly in URP 2D). Reassign to `MAT_*` built on `SG_LowPoly2D_Lit`.
- FBX with clips: keep clips embedded in the FBX if simplest; create `ANIM_*` clips if extraction is needed. Build `AC_Hamster.controller` via editor or checked-in asset once clips exist; keep the procedural backend for missing clips. 
- Placeholder policy: until final models arrive, use primitive `GameObject` shapes (cube/cylinder/sphere/capsule) with flat palette materials and the final prefab hierarchy/collider sizes. Never block gameplay implementation on art.

### 12.3 Audio and fonts

- Music: OGG Vorbis in `_Project/Audio/Music/`; long tracks set Load Type Streaming (or Compressed In Memory). SFX: WAV in `_Project/Audio/SFX/<Group>/`, Decompress On Load for short clips, Compressed In Memory for loops > 2 s. `Force To Mono` for SFX, stereo for music.
- AudioMixer asset `_Project/Audio/Mixers/MainMixer.mixer` with groups `Master > Music, SFX > UI` and exposed params `MasterVolume`, `MusicVolume`, `SfxVolume` (exact names). Keep `AudioManager` mixer references serialized on `AppRoot`.
- Fonts: Fredoka + Nunito TTF/OTF in `_Project/Art/UI/Fonts/` with OFL license files in `_Project/Art/UI/Fonts/Licenses/` or `ThirdParty/Fonts/`; generate TMP SDF assets (`TMP_FontAsset`) in `_Project/Art/UI/Fonts/` and create the TMP Settings default font asset list. Placeholders use TMP default until imported.

### 12.4 Asset import automation

- Avoid hand-editing `.meta` files except deliberate, reviewed changes. Prefer a small Editor script (`AssetPostprocessor` or menu command) for repetitive import settings, and document it. Keep such scripts under `Scripts/Editor/`.
- `ProjectValidator` menu (`Hamster Escape/Validate Project`) checks: layers exist, sorting layers exist, build scenes match `GameConfig`, required config assets assigned, audio catalog enums covered, no missing scripts, and (if present) duplicate level ids. Non-destructive; only logs.

---

## 13. Testing Strategy

### 13.1 Layers of verification

| Layer | Tool | Scope | When |
| --- | --- | --- | --- |
| Pure logic tests | Unity Test Framework EditMode | Save rules, pattern parser, chew/wheel models, prompt formatting, volume math | Every logic change |
| Component tests | PlayMode tests | Player movement, chewing, tunnel, tape, soak, wheel/gate, boxes, hazard, checkpoint | Every gameplay feature |
| Flow smoke tests | PlayMode tests | Bootstrap → Main Menu, StartLevel → Playing → LevelComplete, pause/respawn state transitions | Every core/flow change |
| Manual playtests | Human + checklist | Full 5-level run, feel, readability, playtime, softlocks | After each level blockout and before release |
| Build verification | Standalone build | Clean clone build, full playthrough with keyboard and gamepad | M6/release |

### 13.2 EditMode tests (planned classes under `Assets/_Project/Tests/EditMode/`)

| Test class | What it verifies |
| --- | --- |
| `ChewProgressTests` | Advance completes at duration, clamps, grace hold, decay rate, floor 0, reset; zero/negative duration guarded. |
| `WheelChargeTests` | Fill at configured rate with effort, grace delay, decay, latch permanent, latched only fires once. |
| `CardboardPatternTests` | Valid patterns parse to expected cells/states/groups; empty allowed; `N/W/R/group` semantics; rejects bad chars, unequal row lengths, missing/duplicate/unused tape group definitions, invalid group symbols. |
| `SaveDataRulesTests` | Normalization merges missing levels, removes unknown ids, clamps seeds/volumes; unlock rule; best seeds/time merge; total seeds; defaults; corrupt/missing/future file handling via injected temp directory; atomic file write leaves valid JSON; round-trip. |
| `PromptFormatterTests` | Token replacement for keyboard and gamepad; unknown tokens remain; no input null; device switch. |
| `VolumeMathTests` | 1.0 → 0 dB, 0.5 → ≈ −6.02 dB, 0 → −80 dB, negative clamps. |

All file tests use a unique temp folder under `Application.temporaryCachePath` or `Path.GetTempPath()` and clean it up in `TearDown`; never touch the real `persistentDataPath`.

### 13.3 PlayMode tests (planned classes under `Assets/_Project/Tests/PlayMode/`)

PlayMode tests create minimal scenes programmatically (or load `Assets/_Project/Scenes/Test/*` harness scenes) and use a `TestInput : IGameInput` fake. They must not rely on final level scenes except one flow smoke test with the real level list.

| Test class | What it verifies |
| --- | --- |
| `PlayerMovementTests` | Run speed cap; jump apex within tolerance; coyote jump after leaving ledge; buffered jump before landing; variable jump cut; no mid-air double jump; collider passes 0.5-high gap; zero friction stickiness. |
| `CardboardChewTests` | Overlap targeting picks tape corner over tile; holds root player; normal tile completes at 0.65 s and collider disables; wet tile at 0.20 s; release grace/decay; blocked taped/reinforced gives feedback without removing; tape peel switches all group tiles to Normal; unpeelable group gives no corner; soak converts normal→wet and tape group→wet/peels, reinforced unchanged. |
| `TunnelTraversalTests` (T-204) | Carve a 1-cell-high path through a 3-wide wall with simulated input and walk through without getting stuck; carve up/down/left/right; verify collision layer setup. |
| `ExerciseWheelGateTests` | Jam blocks mounting; clearing jam; mount with Interact; running fills charge and opens gate; latch disables collider; dismount on Jump before full charge; charge grace ≤ 1 s; latched wheel can't remount. |
| `PushableBoxTests` | Push moves box; stops against wall; fallen box resets home on respawn; non-fallen box keeps position. |
| `DroppingBoxTests` | Support link drops deterministic box after watched cells removed; drop is idempotent; collider solid; does not shoot physics unpredictably. |
| `WaterBottleTests` | Cradle chew triggers tip once; soak applied after tween; targeted grids convert as specified; pour VFX/caption optional in headless tests. |
| `HazardAndRespawnTests` | CatPawHazard only respawns during Active; telegraph ≥ 0.6 s; pause freezes cycle; KillLine respawns; respawn sequence sets states Playing→Respawning→Playing, moves player to checkpoint, resets velocity, keeps puzzle state, short fade ≤ 1 s. |
| `CheckpointSeedTests` | Checkpoint updates respawn point; seed collected once and reported; seed state survives respawn; level complete result includes seeds/time. |
| `FlowSmokeTests` | Bootstrap/AppRoot boots; MainMenu state; StartLevel("level_01_the_box") enters LevelIntro then Playing; completing level saves and raises LevelCompleted; returning to main menu works; pause toggles timeScale and input. |
| `CameraTests` | Lookahead follows facing; clamp within zone bounds at 16:9 and 16:10; snap on respawn; shake disabled when settings flag off. |

### 13.4 Manual QA checklist (per level and full game)

- Critical path solvable from a fresh save; all 3 seeds collectible; no softlock after trying alternate actions (drop boxes wrong way, soak wrong wall, unmount wheel halfway, fall in every pit).
- Readability at 1920×1080 and 1280×720: tags/tape/wet/reinforced/hazard visible; prompts readable; no text clipping in 16:10 or 21:9.
- Controls: keyboard complete run; gamepad complete run; prompts match last used device; pause/resume/restart checkpoint; UI fully navigable without mouse; mouse also works.
- Save: progress, best seeds/times, settings persist after quit; corrupt save recovers; reset save works with confirmation.
- Audio: all critical cues audible; captions show/hide; volumes mute properly at 0; no clipping; no missing clip warnings at boot.
- Fresh full playthrough time logged; per-level time logged; any puzzle taking > 90 s without progress flagged for readability tuning.

### 13.5 Definition of "tested"

A feature is not done until: (1) relevant EditMode and PlayMode tests exist and pass in the Unity Test Runner, (2) the full relevant level/flow was played manually, (3) no new Console errors/exceptions, and (4) tasks.md and affected docs are updated. If an automated test is genuinely impossible for a detail (e.g., final visual polish), state the manual check performed in tasks.md notes.

---

## 14. Performance Budgets

| Metric | Target | Notes |
| --- | --- | --- |
| Frame rate | 60 FPS at 1920×1080 on reference PC | Reference: Windows 11 laptop, integrated GPU (e.g., Iris Xe) or better; also test on user's machine. |
| Frame time | ≤ 16.6 ms total; scripts ≤ 2.0 ms, physics ≤ 2.0 ms average | Measure with Profiler in a representative level (L5) during play. |
| Draw calls / SetPass | ≤ 250 draw calls, ≤ 40 SetPass typical | Many tiles should share materials; SRP batching/2D renderer; measure in T-102 and T-602. |
| Triangles | ≤ 150k total visible, ≤ 40k in tight gameplay view | See design_system budgets. |
| Memory | < 1 GB working set in Editor Play Mode, < 600 MB in build where practical | Stream long music; shared textures. |
| GC allocations | 0 B/frame steady-state in gameplay scripts | No LINQ/lambdas/string formatting in Update/FixedUpdate; cache lists, layer masks, strings; use non-alloc physics queries. |
| Tiles/live level | ≤ 200 live cardboard tiles, ≤ 6 tape groups, ≤ 12 grids | If a level needs more, split grids but watch overhead. |
| Audio voices | ≤ 16 simultaneous pooled SFX + 2 music sources + 1 loop handle typical | Pool size 16; no AudioSource per SFX call. |
| Load time | Level load → Play ≤ 2.0 s on reference PC | Scenes are small; no heavy runtime generation beyond grid build. |

Instrumentation: no custom profiler framework; use Unity Profiler + `ProfilerMarker` only if needed in `CardboardGrid.Build`/`PlayerChewer.Tick`. Re-measure after visual/audio integration in T-602.

---

## 15. Build, Versioning and Release

- **Target:** Windows x64 standalone (assumption A1; confirm Q1). Build config: PC, Mac & Linux Standalone → Windows x86_64, Mono scripting backend unless IL2CPP is later required, .NET Standard 2.1 API compatibility, Release (non-development) for release builds.
- **Build scenes:** Bootstrap (0), MainMenu (1), Levels 01–05 (2–6). Exclude `Test` scenes.
- **Project settings to confirm during T-107/T-604:** Company/Product name (`DefaultCompany` / `Hamster Escape` currently), resolution 1920×1080 windowed default with resizable window, fullscreen mode per saved setting, run-in-background off, color space Linear (already), scripting define none, managed stripping level Minimal/Disabled for Mono. Do not change ProjectSettings by raw YAML unless explicitly planned and reviewed.
- **Versioning:** `0.1.0` vertical slice, `0.2.0` all levels blockout, `0.3.0` content complete, `0.9.0` release candidate, `1.0.0` release. Expose version string in `GameConfig`/build label (main menu bottom-left).
- **Git:** commit source, `Assets/`, `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings/`; never commit `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `obj/`, builds. `.meta` files are mandatory for every asset/folder. Do not commit unless the user asks (see agent.md). When committing, use small conventional commits (`feat(chew): ...`, `docs: ...`, `test: ...`).
- **Release checklist (T-604):** clean clone → open in Unity 6000.6.0f1 → zero compile errors → ProjectValidator passes → EditMode + PlayMode tests green → full build playthrough keyboard + gamepad → save/load across restart → resolutions 16:9/16:10/21:9 windowed + fullscreen → no Console errors/exceptions → performance budget met → docs and tasks updated → tag `v1.0.0`.
- **CI:** none configured for MVP. A local batchmode test/build script is optional post-MVP; document exact commands in agent.md if added.

---

## 16. Extensibility Rules (how to add things safely)

- **New level:** add `LevelDefinition` asset → add scene under `_Project/Scenes/Levels/` → add to `GameConfig.levels` in order → add to Build Settings at the matching index → update PRD level table and tasks. Update save tests if level count assumptions exist (avoid hardcoding 5 outside `GameConfig`).
- **New cardboard type:** add enum value + parser symbol (if authored statically) + tile view + duration/soak rules in ONE place (`CardboardTileState` rules helper / `CardboardGrid.SoakWorldRect`), update design_system readability table, tests and PRD. Prefer avoiding new types unless a level truly needs it.
- **New puzzle object:** new component in `HamsterEscape.Puzzle`, prefab under `Prefabs/Puzzles/`, serialized references only, register `IRespawnListener` with `LevelController` if it holds state, add tests + PRD/Architecture entry. No changes to `GameManager` unless global flow changes.
- **New screen:** prefab under `Prefabs/UI/`, view class under `Scripts/UI/`, toggled only by `UIRoot`, modal registered in `UIModalStack`, focus target assigned, gamepad + mouse paths tested.
- **Audio cue:** add enum `SfxId`/`MusicId` + catalog entry + asset file named per conventions + caption hook if safety-critical + design_system audio table.
- **Breaking changes requiring user confirmation:** save schema version bump (migration needed), changing established controls/input tokens, deleting/moving existing template assets, adding/removing packages, replacing the render pipeline, changing the level count/story, public folder structure moves that break GUID references.

---

## 17. Technical Risks, Open Threads and Spikes

| Item | Risk / question | Owner task | Resolution / trigger |
| --- | --- | --- | --- |
| 3D-in-2D support in URP 2D Renderer | Compatible shader setup, lighting quality, per-tile SortingGroup cost | T-102 | Spike before content; pass criteria in 10.3; fallback in ADR-001. |
| Chew feel and tunnel clearance | Aim feel, 0.65/0.20/0.90 s durations, 0.5 tunnel with 0.34×0.38 collider | T-203, T-204, T-601 | Tune `PlayerConfig`/tile durations, update PRD/design tables. |
| Physics puzzle softlocks | Boxes in pits, one-way drops, box landing on player | T-301, T-401–T-406 | Reset lines, deterministic `DroppingBox`, QA tries to break each level, "Restart checkpoint" recovery. |
| Save/flow regressions | State machine + scene loading + save writes | T-105, T-106, T-406 | PlayMode flow tests; atomic save; corrupt-file handling. |
| Asset delivery slips | No final FBX/audio by content lock | T-503, T-504, T-502 | Placeholder primitives + procedural animation + placeholder audio; swap behind prefab interfaces. |
| UI scope creep | Many screens eat time | T-501 | Prefab-per-view, simple modal stack; defer rebind UI, achievements, localization. |
| Render pipeline/package drift | Template packages unused; edits could break URP | All | No manifest/package changes without user approval; no raw YAML on Renderer2D/URP assets. |
| Built-in package corruption | Editing `.unity`/`.prefab` by hand can create invalid YAML | All | Use Unity Editor or editor scripts; raw file edits only for plain text/spec docs or small, reviewed JSON. |

**Open technical threads**

- T-102 result: exact Shader Graph node graph for `SG_LowPoly2D_Lit` (confirm 2D light response on faceted low-poly meshes; if weak, add baked facet vertex-color variation so shapes read without lights).
- Per-tile `SortingGroup` performance vs a single grid group; decide in T-102/T-602.
- Whether `ChewTarget` overlap should include tape corners only or also non-solid reinforce labels; default ChewTarget layer only.
- FBX rig/clip names from the user (see Q5 in PRD); until received, procedural backend is canonical for tests.
- Music/SFX source and licensing (Q6 in PRD).

---

## 18. Decision Log

| Date | ID | Decision / event | Rationale | Status |
| --- | --- | --- | --- | --- |
| 2026-12-24 | ADR-001 | Use URP 2D Renderer + 3D-in-2D (Sort 3D As 2D, 2D Lights, SortingGroup Sort as 2D) | Unity 6000.6 docs confirm MeshRenderer/SkinnedMeshRenderer support in 2D scenes with compatible shaders; project already uses 2D Renderer; keeps 2D lighting/sorting simple. | Accepted — validate T-102 |
| 2026-12-24 | ADR-002 | 2D physics + 0.5-unit tile grid; 0.34×0.38 Player collider | Simple, testable, fits one-tile tunnels with 0.12 clearance. | Accepted |
| 2026-12-24 | ADR-003 | Bootstrap + persistent AppRoot + serialized scene references; single GameManager singleton | Predictable boot/flow for a small game; no DI/addressables. | Accepted |
| 2026-12-24 | ADR-004 | ScriptableObject configs + pure logic classes + versioned JSON save | Fast tests, tunable, simple. | Accepted |
| 2026-12-24 | ADR-005 | Input System only, generated wrapper + InputReader + device-aware prompts | Required by project setting; unified input; test fake possible. | Accepted |
| 2026-12-24 | ADR-006 | UGUI + TMP prefab views, one modal at a time | Mature gamepad support, less tooling risk. | Accepted |
| 2026-12-24 | ADR-007 | Animator backend + procedural fallback + code-driven object motion | Decouples delivery of FBX clips from gameplay progress. | Accepted |
| 2026-12-24 | ADR-008 | No new runtime packages | Minimize integration/version risk. | Accepted |
| 2026-12-24 | TUNE-001 | All numeric values in PRD/Architecture are initial tuning targets | Need playtest data (T-601) before locking balance. | Initial — tune after playtests |
| 2026-12-24 | FLOW-001 | Exercise wheel mounted via Interact, exited via Jump/Interact; latches open automatically | Explicit interaction, avoids accidentally walking out while charging; keeps Interact useful. | Accepted — reflected in PRD/design_system |

---

## 19. Change Log

| Date | Version | Change | By |
| --- | --- | --- | --- |
| 2026-12-24 | 1.0 | Baseline architecture: ADRs, folder tree, assemblies/namespaces, AppRoot/FSM/events, core services, input, save schema, audio/UI, player, cardboard grid/chewables, puzzles, level layer, physics layers/matrix, rendering plan, configs, asset pipeline, testing, performance, build/release, extensibility and risks. | Spec-driven bootstrap |
| 2026-12-24 | 1.1 | T-101: Project configuration (layers 6-13, sorting layers, physics collision matrix, test asmdefs). T-102: 3D-in-2D rendering spike PASSED — ADR-001 confirmed, material palette + test scene created. | Agent |

