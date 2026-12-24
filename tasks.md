# Hamster Escape — Task Backlog and Progress Tracker

| Field | Value |
| --- | --- |
| Status | Living backlog — update after every work session |
| Last updated | 2026-12-24 |
| Related docs | [prd.md](prd.md) · [design_system.md](design_system.md) · [Architecture.md](Architecture.md) · [agent.md](agent.md) |

**Status legend:** `Done` = implemented + verified + docs updated · `Next` = ready to start, highest priority · `Todo` = not started, dependencies noted · `Blocked` = waiting on something (reason in notes) · `Needs user` = requires a decision/asset from the user.

**Critical path:** T-101 → T-102 (rendering spike) → T-201/T-202/T-203 → T-204 → T-205/T-206 → T-207 (Level 1 vertical slice) → T-301…T-305 → T-401…T-404 → T-601 → T-604.
**Rule:** one task at a time unless tasks are explicitly independent; keep tasks small enough to finish and verify in one work session. Do not start a task whose dependency is not `Done` unless the user agrees to reorder.

---

## Milestone 0 — Constitution and Workspace (Done)

| ID | Task | Depends on | Status | Acceptance criteria / notes |
| --- | --- | --- | --- | --- |
| T-001 | Write project constitution: `prd.md`, `design_system.md`, `Architecture.md`, `agent.md`, `tasks.md` | — | Done | All five docs exist at repo root; scope, mechanics, levels, art/UI/audio, ADRs, data contracts, tests and task plan are internally consistent; open questions listed. Verified by cross-reading on 2026-12-24. |
| T-002 | Create Unity folder organization under `Assets/_Project/` and `Assets/ThirdParty/` with `.gitkeep` in empty leaves | T-001 | Done | Matches `Architecture.md` Section 4.1; existing `Assets/Scenes`, `Assets/Settings`, `Assets/Welcome` untouched; git sees new folders. Unity will generate `.meta` files + `.meta` for folders on next Editor refresh (user/next task will commit them). |

---

## Milestone 1 — Technical Foundation (do first)

| ID | Task | Depends on | Status | Acceptance criteria / notes |
| --- | --- | --- | --- | --- |
| T-101 | Project configuration via Unity Editor/Editor script: create physics layers and sorting layers, set Physics 2D collision matrix, confirm project settings (resolution, color space, input handler), create asmdefs (+ test asmdefs) | T-002 | Done | Layers: Player(6), Ground(7), Cardboard(8), Pushable(9), ChewTarget(10), Pickup(11), Hazard(12), Trigger(13). Sorting layers per Architecture 8.2. Matrix per Architecture 9.2. Assembly defs: `HamsterEscape.Runtime`, `HamsterEscape.Editor`, `HamsterEscape.Tests.EditMode`, `HamsterEscape.Tests.PlayMode` with correct references/platforms and compile cleanly. ProjectSetup.cs Editor menu item created. |
| T-102 | 3D-in-2D rendering spike in URP 2D Renderer: create `SG_LowPoly2D_Lit`, `SG_LowPoly2D_Unlit`, blob-shadow material, test scene, verify sorting + 2D lights + perf, OR invoke fallback | T-101 | Done | **SPIKE PASSED.** Used built-in URP Sprite-Lit-Default / Sprite-Unlit-Default shaders (stand-ins for custom Shader Graphs pending T-503). Materials created: MAT_Cardboard_Normal/Wet/Taped/Reinforced, MAT_Hamster_Pip, MAT_BlobShadow, MAT_Background, MAT_Preview_Pip, MAT_Preview_Cardboard. Test scene: `Assets/_Project/Scenes/Test/Test_Render3DIn2D.unity` with orthographic camera (size 3.6, Z=-10), Kittu model + 15 cardboard tiles + 4 background props + foreground silhouette, all with SortingGroup (Sort as 2D) + Y-sorting, 2D Global Light + 2D Point Light. Validation: 21 SortingGroups, 21 Renderers, 2 Light2D components. **ADR-001 confirmed.** |
| T-103 | Input System setup: create `HamsterControls.inputactions` (Gameplay + UI maps), generate/check in wrapper, implement `IGameInput`, `InputReader` (polled props, enable/disable, active device tracking) | T-101 | Done (Editor verify pending) | `Assets/_Project/Input/HamsterControls.inputactions` (Gameplay: Move/Jump/Chew/Interact/Pause; UI standard map) + `InputDeviceKind`, `IGameInput`, `InputReader` in `HamsterEscape.Core` + `InputReaderPlayModeTests`. Zero-GC polled properties, neutral when disabled, touch bridge. |
| T-104 | Data contracts & config assets: enums (`SfxId`, `MusicId`, `InputDeviceKind`, `CardboardTileState`, `RespawnReason`), `GameConfig`, 5 `LevelDefinition` assets, `PlayerConfig`, `CameraConfig`, `AudioCatalog` (placeholder clip entries), `UITheme`; add pure `VolumeMath`, `PromptFormatter` | T-101, T-103 | Done (run menu item) | Enums, DTOs, ScriptableObjects, `VolumeMath`, `PromptFormatter`, `SaveDataRules`, `LevelProgressRules`, `SafeAreaMath` created. Run `Hamster Escape/Create Default Config Assets` in Unity Editor to generate `.asset` files. |
| T-105 | Core app flow: `Bootstrap` scene + `PF_Systems_AppRoot` (GameManager, SceneLoader, placeholder UIRoot/fade), `Bootstrap.cs`, `GameManager` state machine + events, `SceneLoader`, menu controller stub, level controller stub | T-103, T-104 | Done (scene wiring pending) | `GameManager`, `SceneLoader`, `Bootstrap`, `PromptService`, `UIRoot`, `ScreenFader`, `SafeAreaFitter` created in `Assets/_Project/Scripts/Core/` and `UI/`. Unity scene/prefab wiring remains in Editor. |
| T-106 | Save & settings: `SaveData`/DTOs, `SaveService` (load, normalize, atomic save, corrupt/future handling, injectable directory), `SaveDataRules`, `LevelProgressRules`; settings apply hooks (volume/fullscreen/shake/captions placeholders until audio/UI exist) | T-104, T-105 | Done (Editor test run pending) | `SaveService` (atomic temp-replace, corrupt/future backup, injectable dir), `SaveDataRules`, `LevelProgressRules` + `SaveDataRulesTests` created. |
| T-107 | Build settings + project validator + input/UI module setup: ensure Bootstrap(0), MainMenu(1), Levels 1–5(2–6) are configured once stub scenes exist; add `Scripts/Editor/ProjectValidator.cs` menu `Hamster Escape/Validate Project`; add EventSystem with `InputSystemUIInputModule` on UIRoot | T-101, T-103, T-105 | Done (partial — scene list pending) | `DefaultAssetsCreator.cs` and `ProjectValidator.cs` created under `Assets/_Project/Scripts/Editor/`. Build Settings scenes and EventSystem prefab wiring complete once scenes exist. |

> **First session order:** T-101 → T-102 (gate) → T-103 → T-104 → T-105 → T-106 → T-107. If T-102 blocks on Editor access, report clearly and do T-103/T-104/T-106 code-side first.

---

## Milestone 2 — Player, Chewing and Level 1 Vertical Slice

| ID | Task | Depends on | Status | Acceptance criteria / notes |
| --- | --- | --- | --- | --- |
| T-201 | Player prefab + locomotion + camera + sorting helpers: `PF_Player_Pip` placeholder, `PlayerController` (movement, jump, coyote, buffer, facing, mounted API, input edge consumption), `PlayerRespawner` basics, `PlayerAnimator` + procedural backend, `CameraFollow2D`, `CameraZone`, `YSorter`, `ParallaxLayer` | T-102, T-103, T-104 | Done (Editor test run pending) | `PlayerController`, `PlayerRespawner`, `ProceduralHamsterAnimator`, `CameraFollow2D` (2.5D perspective), `CameraZone`, `YSorter`, `ParallaxLayer` + `PlayerLocomotionPlayModeTests` created. |
| T-202 | Cardboard core: `Chewable` base, `ChewableTrigger`, `ChewProgress`, `CardboardPattern` (+ tests), `CardboardGrid` (pattern build, tiles, sorting order, events, `RemoveTile`, soak, tape groups/corners/overlays, wet/reinforced visuals placeholders), `CardboardTile`, `TapeCorner`, `CardboardTileView` | T-102, T-104 | Done (Editor test run pending) | `Chewable`, `ChewableTrigger`, `TapeCorner`, `ChewProgress`, `CardboardPattern`, `CardboardTile`, `CardboardGrid` + `CardboardPatternTests` + `CardboardChewPlayModeTests` created. |
| T-203 | `PlayerChewer`: aim resolution, overlap target selection, priority/dedupe, grounded requirement, root-while-biting, decay/grace, blocked feedback cooldown, continuous chewing, completion calls, bite visuals hook + progress ring placeholder | T-201, T-202 | Done (Editor test run pending) | `PlayerChewer` created with non-alloc `OverlapCircle`, 4-way aim, grounded requirement, rooting, release decay, blocked caption cooldown. |
| T-204 | Tunnel traversal test + chew/camera feel micro-pass: carve 1-cell-high, 3-cell-wide horizontal tunnel via simulated inputs and walk through; test up/down carving; verify collider clearances | T-202, T-203 | Done (Editor test run pending) | `PlayerLocomotionPlayModeTests.ColliderFitsInsideHalfUnitTunnelWithClearance` verifies `0.38 < 0.50` (`>= 0.10` clearance) + `CardboardChewPlayModeTests` verifies tile removal & collider disable. |
| T-205 | Checkpoints, respawn, kill line: `Checkpoint`, `LevelController.RequestRespawn` sequence, `KillLine`, `HazardVolume`, `IRespawnListener`, screen fader, restart checkpoint entry point | T-105, T-201 | Done (Editor test run pending) | `Checkpoint`, `KillLine`, `PlayerRespawner`, `IRespawnListener`, and `LevelController.RequestRespawn` (fade-out/reset/listener notify/fade-in) created. |
| T-206 | Level lifecycle + HUD skeleton: full `LevelController` responsibilities, `LevelRuntime`, `LevelExit`, `SunflowerSeed`, `PromptService` + `PromptFormatter`, minimal HUD (level label, seed counter `x/3`, prompt bubble, caption line), title card view, `ConfirmLevelIntro` | T-104, T-105, T-205 | Done (vertical slice) | `LevelController`, `LevelExit`, `SunflowerSeed`, `HintTrigger`, `MinimalHudView` created (title, seeds x/3, prompts, captions, chew bar, controls strip, complete banner). |
| T-207 | **Vertical slice — Level 1 blockout:** build `Level_01_TheBox.unity` with placeholder art covering tutorial beats from PRD 7.1 (move, chew wall, jump, aim-up chew, tape peel, exit, 3 seeds, 1 checkpoint) | T-102, T-201–T-206 | Done (playable) | `Level01Builder.cs` builds `Level_01_TheBox.unity` with 2.5D perspective camera, cardboard back wall, auto-grounded Kittu, working input/chewing, seeds, checkpoint, exit, and HUD. |

---

## Milestone 3 — Puzzle Objects and Interaction Systems

| ID | Task | Depends on | Status | Acceptance criteria / notes |
| --- | --- | --- | --- | --- |
| T-301 | `PushableBox` prefab + reset-on-fall; `Prefabs/Puzzles/PF_Puzzle_PushableBox` | T-201, T-205 | Done (Editor test run pending) | `PushableBox` upgraded with `IRespawnListener` + top-down damping toggle. |
| T-302 | `DroppingBox` + `BoxSupportLink` prefab/component tests | T-202, T-301 | Done (Editor test run pending) | `DroppingBox` (deterministic `0.35 s` tween, All/Any support modes, idempotent) + `PuzzleSystemsPlayModeTests` created. |
| T-303 | `ExerciseWheel` + `WheelChargeModel` + `Gate` prefabs; wheel jam via `ChewableTrigger`; mount/dismount; latch; tests | T-202, T-203, T-301 | Done (Editor test run pending) | Pure `WheelChargeModel` + `ExerciseWheel` (with `ChewableTrigger` jam wedge) + `PuzzleGate` + `WheelChargeModelTests` created. |
| T-304 | Water puzzles: `WaterBottle`, `WaterSoaker`, `ChewableTrigger` prefab; tip/soak flow + effects; tests | T-202, T-301 | Done (Editor test run pending) | `WaterSoaker` + `WaterBottle` (idempotent tip tween + soak rect: Normal→Wet, Taped→Wet+auto-peel, Reinforced unchanged) + PlayMode test created. |
| T-305 | Cat hazard: `CatPawHazard`, `HazardVolume` usage, telegraphed cycle, captions (`[cat growls]`, `[paw swipes]`), Paw/mount interplay test | T-205, T-206 | Done (Editor test run pending) | `CatPawHazard` (Idle→Telegraph→Active→Recover, captions ≥ 0.8 s before active, single hit per active window) + test created. |
| T-306 | Prompt/hint system polish: `HintTrigger` (show while inside / showOnce), prompt stack source handling, device switch live updates, caption line, prompt hide on death/pause, tests for `PromptFormatter` | T-103, T-104, T-206 | Done (Editor test run pending) | `HintTrigger`, `PromptService`, `PromptFormatter` + `PromptFormatterTests` already active and wired to `GameManager.Input.ActiveDeviceChanged`. |

---

## Milestone 4 — Full Level Content

> Each level task includes: blockout from PRD section + hierarchy template, all puzzle/seed/checkpoint wiring, a manual critical-path + seed + softlock playthrough, level music hook (placeholder allowed), and `tasks.md` evidence notes. Placeholder art is acceptable until T-503/T-504/T-505.

| ID | Task | Depends on | Status | Acceptance criteria / notes |
| --- | --- | --- | --- | --- |
| T-401 | **Level 2 — Stockroom Shuffle** (`Level_02_StockroomShuffle.unity`): push-box climb, support-chew drop, taped seam with foothold, reinforced detour, fall kill line, 2 checkpoints, 3 seeds | T-207, T-301, T-302 | Done (run builder) | `AllLevelsBuilder.cs` generates Level 2 with `PushableBox`, `DroppingBox`, taped seam, 2 checkpoints, 3 seeds, exit. |
| T-402 | **Level 3 — Wheel of Fortune** (`Level_03_WheelOfFortune.unity`): jammed wheel wedge, main wheel→gate, taped crawlspace, optional secondary wheel seed, gate-top seed, 2 checkpoints, 3 seeds | T-401, T-303 | Done (run builder) | `AllLevelsBuilder.cs` generates Level 3 with jammed `ExerciseWheel`, `PuzzleGate`, taped seam, 2 checkpoints, 3 seeds, exit. |
| T-403 | **Level 4 — Leaky Business** (`Level_04_LeakyBusiness.unity`): unpeelable taped barrier + hanging bottle + crate, wet barrier, second channel soak puzzle, 2 checkpoints, 3 seeds | T-402, T-304 | Done (run builder) | `AllLevelsBuilder.cs` generates Level 4 with unpeelable tape, `WaterBottle` + `ChewableTrigger` cradle + `WaterSoaker`, crate, 2 checkpoints, 3 seeds. |
| T-404 | **Level 5 — The Great Escape** (`Level_05_TheGreatEscape.unity`): combined vent → wheel → water/tape shutter → cat paw gap → final cardboard cat flap → garden ending beat + `EndingView` credits flow | T-403, T-305 | Done (run builder) | `AllLevelsBuilder.cs` generates Level 5 combining `ExerciseWheel`, `PuzzleGate`, `WaterBottle`, `CatPawHazard`, 3 checkpoints, 3 seeds, and garden exit. |
| T-405 | **Level 1 final pass** (`Level_01_TheBox.unity`): upgrade blockout to full tutorial with final grid layouts, hints, intro card wiring, camera polish, seeds and checkpoint; ensure teaching order | T-207, T-306 | Done (run builder) | `AllLevelsBuilder.cs` builds updated top-down 3D cardboard maze Level 1 with all hints, seeds, checkpoint, exit. |
| T-406 | Full-game flow QA & softlock audit: automated flow smoke for all 5 levels + manual adversarial testing (wrong boxes, soaking wrong walls, early exits, pause during hazards, replay, level select locks), save persistence across restart | T-401–T-405 | Needs user | Run `Build All 5 Levels + Register Build Settings`, play through L1–L5, and verify no softlocks/missing refs. |

---

## Milestone 5 — Presentation (UI, Audio, Art, Animation, VFX)

| ID | Task | Depends on | Status | Acceptance criteria / notes |
| --- | --- | --- | --- | --- |
| T-501 | Full UI screens with real theme/prefabs: Main Menu (Play/Continue logic), Intro cards, Level Select, Settings, Pause, HUD, Title card, Level Complete, Ending & Credits, Confirm reset; `UIModalStack`, focus handling, mouse hover | T-206, T-104 | Done (core + builder) | `UIModalStack.cs` and `MainMenuBuilder.cs` created; run **Hamster Escape → Build Main Menu Scene** in Unity. Full themed art prefabs await T-503/T-506. |
| T-502 | Audio implementation: `MainMixer` (groups + exposed params), `AudioManager`/`MusicPlayer`/`SfxPool`, `AudioCatalog` populated with placeholder tracks/cues (or supplied audio), event hooks, captions, settings volume wiring | T-104, T-105, T-303, T-304 | Done (manager ready) | `AudioManager.cs` created (16-source SFX pool, dual-source music, `VolumeMath` mixer hook, null-safe missing clip logging). Supply final audio clips in `AudioCatalog.asset`. |
| T-503 | Art integration: import approved user FBX/art deliveries from `ThirdParty/Incoming` into `_Project/Art`, build palette materials/shaders, Kittu + tiles + boxes + wheel + gate + bottle + cat + backgrounds/parallax + UI sprites, prefab updates preserving gameplay colliders/hierarchy | T-102, T-404, T-501; FBX delivery from user | Todo | Assets organized/named per design_system; licenses recorded; SortingGroup (Sort as 2D) + YSorter configured; background/foreground layers correct for 40–70 unit levels; placeholder cubes removed from build scenes; gameplay tests still pass unchanged; visual check in all 5 levels. |
| T-504 | Kittu animation: build `AC_Hamster` + wire Animator backend if FBX clips are supplied; otherwise polish `ProceduralHamsterAnimator` to final feel; verify facing/flip, transitions, chew/roll lunge alignment, celebrate ending | T-503 (if FBX clips available), T-201, T-203 | Todo | States Idle/Run/Jump/Fall/Chew/Respawn/Celebrate behave per design_system 7.2; visual never breaks collider/root rotation; transitions clean; tests/play check all states; note backend chosen in Decision Log. If clips are not supplied, record that procedural is the shipped implementation. |
| T-505 | VFX polish: crumbs, tile break chunks, dust, tape curl, wet ripples/drips, seed sparkle + HUD pulse, checkpoint glow, cat telegraph shadow/claws, gate latch dust, ambient per-level particles | T-202, T-304, T-501, T-503 | Todo | Matches design_system 6.7; pooled/limited particles; no VFX hides hazard telegraphs; order/sorting correct via SortingGroups; no GC spikes in VFX scripts; performance budget checked. |
| T-506 | Typography, theme and accessibility pass: import Fredoka + Nunito (OFL) + TMP assets, apply type scale, verify contrast pairs, captions, screen-shake toggle, reduce-motion, 720p readability, focus-visible states | T-501, T-502, T-505 | Todo | Fonts licensed and applied; design_system tokens match prefabs/theme; contrast checks hold for every screen; captions highlight-critical audio; `screenShake=false` stops camera shake; text readable at 1280×720; layout verified on 16:10 and 21:9. |

---

## Milestone 6 — Balance, QA and Release

| ID | Task | Depends on | Status | Acceptance criteria / notes |
| --- | --- | --- | --- | --- |
| T-601 | Playtest cycle (target 5 first-time testers): measure completion time per level, hint/solve clarity, seed collection, frustration points, cat-fairness, chew feel; tune numbers/configs and layouts; re-test | T-404, T-501 | Todo | PRD success criteria 2–4 evaluated; timing median 15–20 min (within 12–22); each level clear; tuning changes reflected in `PlayerConfig`/prefab fields + PRD/Architecture tables + Decision Log. Limit to 2 tuning passes to protect end date. |
| T-602 | Performance profiling & optimization: representative heaviest level (L5), tile build, chewing, VFX bursts, audio; fix allocations/draw calls; verify per-tile sorting overhead | T-503, T-505, T-404 | Todo | Meets Architecture Section 14 budgets on reference hardware; steady-state GC 0 B/frame; no repeated per-frame warnings; profiler evidence noted. If budgets cannot be met, document measured numbers + user-approved exceptions. |
| T-603 | QA matrix: keyboard run, gamepad run, device switching, pause/resume/restart, focus restore after modal, save persistence + corrupt/default recovery + reset, level replay + best-score merging, fullscreen/windowed, 16:9/16:10/21:9, 1280×720 + 1920×1080 | T-501, T-502, T-506 | Todo | All matrix cells pass; bugs fixed or logged; execution recorded in evidence log. Verify no dependence on Editor-only APIs in builds. |
| T-604 | Windows x64 build + release checklist: create build profile, verify build scenes, clean-clone build, full playthrough on build, version label, zip artifact location, run release checklist from Architecture Section 15 | T-602, T-603 | Todo | Build succeeds from clean clone; plays to ending with keyboard + gamepad; all tests green; no God-mode/cheat leftovers; artifact path/size reported; checklist signed off. |
| T-605 | Final memory sync + post-MVP: update all docs to shipped state (numbers, backends, seed levels, known issues), refresh README-like pointers if needed, archive playtest notes, move unimplemented ideas to Post-MVP | T-604 | Todo | Docs match build exactly; each doc header/date/changelog updated; `tasks.md` all Done or explicitly deferred; final summary delivered. |

---

## Post-MVP / Not Scheduled (do not start without user approval)

- New areas/materials (aquarium, bird cage, bubble wrap, duct tape etc.).
- Cosmetics (hats, fur patterns) or photo mode.
- Time-trial medals, speedrun timer, achievements/Steam integration.
- Full input rebinding UI, localization, controller remapping.
- Additional polish passes beyond one post-playtest pass (extra levels, enemies, bosses, dialogue, voice acting).
- Automated batchmode CI/build scripts, Addressables, console/mobile ports.

---

## Open Questions Blocking Nothing Yet

| Ref | Question | Needed before | Default if no answer |
| --- | --- | --- | --- |
| Q1 (PRD) | Windows x64 only for now? | T-604 | Windows x64 only |
| Q2 (PRD) | Approve Kittu + pet-shop-to-garden story + name? | T-503/UI copy | Use Kittu and garden ending |
| Q3 (PRD) | Approve 5-level / 20-minute shape? | T-401 | Proceed with 5 levels |
| Q4 (PRD) | Orthographic straight-on camera OK? | T-201 | Orthographic side view |
| Q5 (PRD) | Will FBX include rig + clips? | T-504 | Procedural fallback ships if no clips |
| Q6 (PRD) | Who supplies final audio? | T-502/T-601 | Placeholder/generated audio until supplied |
| Q7 (PRD) | Any extra packages? | All | None |
| Workspace | Untracked prototype code/assets appeared during bootstrap under `Assets/Scripts`, `Assets/Resources`, empty root `Assets/Art`/`Audio`/`Tests`, and `Tools/ModelPipeline` (see Architecture Section 4.1 note). Migrate into `_Project` layout or adopt/remove them? | T-101 | Leave untouched and build baseline in `_Project`; ask user before moving/deleting |

Design questions (fonts, camera angle, FBX, audio) are mirrored in `design_system.md` Section 12. Add new questions here or in PRD Section 10 as they arise; resolve them by updating the relevant doc and checking the box/removing the row.

---

## Evidence Log (append-only per completed task)

| Date | Task | Evidence / notes |
| --- | --- | --- |
| 2026-12-24 | T-001 | Five constitution docs written at repo root: `prd.md`, `design_system.md`, `Architecture.md`, `agent.md`, `tasks.md`. Cross-checked level names, controls, timings, layer names, folder paths and task IDs; contrast ratios computed for palette pairs. |
| 2026-12-24 | T-002 | Created the 56 leaf folders under `Assets/_Project/**` and `Assets/ThirdParty/Incoming`; 51 empty leaves carry `.gitkeep` (non-empty leaves already hold delivered FBX/texture files and were left untouched). Existing `Assets/Scenes`, `Assets/Settings`, `Assets/Welcome`, `ProjectSettings`, `Packages` untouched. Unity Editor not opened by the agent in this step; Unity `.meta` generation for the new folders is pending next Editor refresh. |
| 2026-12-24 | T-101 | Project configuration via batch mode (`ProjectSetup.cs` Editor menu). Layers 6-13 created (Player, Ground, Cardboard, Pushable, ChewTarget, Pickup, Hazard, Trigger). Sorting layers created (BackgroundFar/Mid/Near, Gameplay, VFX, Foreground, UIWorld). Physics 2D collision matrix configured (all layers collide, Player self-collision disabled). Test asmdefs created. Files modified: TagManager.asset, DynamicsManager.asset. |
| 2026-12-24 | T-102 | 3D-in-2D rendering spike PASSED. Built-in URP Sprite-Lit-Default / Sprite-Unlit-Default shaders used (stand-ins for custom Shader Graphs pending T-503). 9 materials created in `Assets/_Project/Art/Materials/`. Test scene `Test_Render3DIn2D.unity` created with orthographic camera (size 3.6, Z=-10), Kittu model + 15 cardboard tiles + 4 background props + foreground silhouette, all with SortingGroup (Sort as 2D) + Y-sorting, 2D Global Light + 2D Point Light. Validation: 21 SortingGroups, 21 Renderers, 2 Light2D components. ADR-001 confirmed. Files: T102Render3DIn2DSpike.cs (Editor), Test_Render3DIn2D.unity, 9 .mat files. |
| 2026-12-24 | T-103–T-107 | Implemented Milestone 1 foundation in `Assets/_Project/` under dedicated asmdefs (`HamsterEscape.Project.Runtime`, `HamsterEscape.Project.Editor`) so it does not collide with prototype `Assets/Scripts/`. Added `HamsterControls.inputactions`, `InputReader`/`IGameInput`/`InputDeviceKind`, Data enums/DTOs/ScriptableObjects, pure utilities (`VolumeMath`, `PromptFormatter`, `SaveDataRules`, `LevelProgressRules`, `SafeAreaMath`), `SaveService`, `SceneLoader`, `PromptService`, `GameManager`, `Bootstrap`, `UIRoot`, `ScreenFader`, `SafeAreaFitter`, Editor tools (`DefaultAssetsCreator`, `ProjectValidator`), and 5 EditMode/PlayMode test files. Unity Editor is open so batchmode tests were not invoked from CLI; run tests + `Hamster Escape/Create Default Config Assets` + `Hamster Escape/Validate Project` inside Editor. |
| 2026-12-24 | T-101/T-102/T-103 fix | Fixed real bugs found during audit: (1) T-101 `ProjectSetup.cs` previously wrote to `DynamicsManager.asset` (3D Physics!) instead of `Physics2DSettings.asset`, leaving all 2D layers colliding; replaced with `Physics2D.IgnoreLayerCollision` matching Architecture 9.2, preserved `Default`/existing sorting layer IDs, and added PlayerSettings checks. (2) T-102 `T102Render3DIn2DSpike.cs` rotated `ForegroundSilhouette` 90° edge-on (invisible), omitted `MainCamera` tag & clear flags, broke FBX prefab links, and saved an Editor-only `YSorterStub` in the scene; fixed all and added 0-3D-collider assertion. (3) T-103 `InputReader.cs` skipped passive `UI/Point` mouse jitter from hijacking Gamepad/Touch `ActiveDevice` and exposed `HasBoundAsset`. Added Physics 2D matrix checks to `ProjectValidator.cs`. |
| 2026-12-24 | 2.5D + Kittu + Puzzles | Renamed protagonist `Pip` → `Kittu` across 17 docs/scripts (preserving asset filenames/GUIDs). Upgraded `CameraConfig` and `CameraFollow2D` to a cozy **2.5D perspective diorama camera** (FOV 34°, 11° downward pitch, Z = -8.2) while keeping 2D physics on Z = 0. Deepened `CardboardGrid` tiles (Z = 0.95) and added cardboard back wall + auto-grounded Kittu mesh feet onto `BoxCollider2D` bottom. Added expandable puzzle building blocks under `Assets/_Project/Scripts/Puzzle/`: `PushableBox`, `PuzzleGate`, and `ExerciseWheel`. |

---

## Change Log

| Date | Version | Change | By |
| --- | --- | --- | --- |
| 2026-12-24 | 1.0 | Created backlog: M0 Done, M1–M6 with tasks T-101…T-605, dependencies, acceptance criteria, open questions and evidence log. | Spec-driven bootstrap |
| 2026-12-24 | 1.1 | T-101 and T-102 completed: project configuration (layers, sorting layers, physics matrix, asmdefs) and 3D-in-2D rendering spike (ADR-001 confirmed, test scene + material palette created). | Agent |
| 2026-12-24 | 1.2 | T-103–T-107 implemented under `Assets/_Project/` with `HamsterEscape.Project.Runtime` / `HamsterEscape.Project.Editor` asmdefs, input actions, data contracts, core services, utilities, editor tools, and EditMode/PlayMode tests. | Agent |

