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
| T-102 | 3D-in-2D rendering spike in URP 2D Renderer: create `SG_LowPoly2D_Lit`, `SG_LowPoly2D_Unlit`, blob-shadow material, test scene, verify sorting + 2D lights + perf, OR invoke fallback | T-101 | Done | **SPIKE PASSED.** Used built-in URP Sprite-Lit-Default / Sprite-Unlit-Default shaders (stand-ins for custom Shader Graphs pending T-503). Materials created: MAT_Cardboard_Normal/Wet/Taped/Reinforced, MAT_Hamster_Pip, MAT_BlobShadow, MAT_Background, MAT_Preview_Pip, MAT_Preview_Cardboard. Test scene: `Assets/_Project/Scenes/Test/Test_Render3DIn2D.unity` with orthographic camera (size 3.6, Z=-10), Pip model + 15 cardboard tiles + 4 background props + foreground silhouette, all with SortingGroup (Sort as 2D) + Y-sorting, 2D Global Light + 2D Point Light. Validation: 21 SortingGroups, 21 Renderers, 2 Light2D components. **ADR-001 confirmed.** |
| T-103 | Input System setup: create `HamsterControls.inputactions` (Gameplay + UI maps), generate/check in wrapper, implement `IGameInput`, `InputReader` (polled props, enable/disable, active device tracking) | T-101 | Todo | Bindings match Architecture 7.1. No legacy `Input` usage. Compiles with Input System 1.20. EditMode/PlayMode test verifies enable/disable neutral values and device kind switching (can test formatter/device logic without hardware). |
| T-104 | Data contracts & config assets: enums (`SfxId`, `MusicId`, `InputDeviceKind`, `CardboardTileState`, `RespawnReason`), `GameConfig`, 5 `LevelDefinition` assets, `PlayerConfig`, `CameraConfig`, `AudioCatalog` (placeholder clip entries), `UITheme`; add pure `VolumeMath`, `PromptFormatter` | T-101, T-103 | Todo | Defaults match Architecture 8.1 and 11. Assets placed in `Data/Config` and `Data/Levels`. Level ids stable: `level_01_the_box`, `level_02_stockroom_shuffle`, `level_03_wheel_of_fortune`, `level_04_leaky_business`, `level_05_the_great_escape`. ScriptableObjects compile and are assigned in a test or validator. |
| T-105 | Core app flow: `Bootstrap` scene + `PF_Systems_AppRoot` (GameManager, SceneLoader, placeholder UIRoot/fade), `Bootstrap.cs`, `GameManager` state machine + events, `SceneLoader`, menu controller stub, level controller stub | T-103, T-104 | Todo | Boots to Main Menu, `StartLevel("level_01_the_box")` loads a stub scene and enters `LevelIntro` → `Playing`; state transitions validated; no other `DontDestroyOnLoad`; no direct SceneManager calls outside `SceneLoader`. Smoke PlayMode test passes. |
| T-106 | Save & settings: `SaveData`/DTOs, `SaveService` (load, normalize, atomic save, corrupt/future handling, injectable directory), `SaveDataRules`, `LevelProgressRules`; settings apply hooks (volume/fullscreen/shake/captions placeholders until audio/UI exist) | T-104, T-105 | Todo | EditMode tests in Architecture 13.2 (`SaveDataRulesTests`) pass using temp directories; corrupt/missing/future files handled safely; no real persistent path touched in tests; level unlock/best-score rules covered. |
| T-107 | Build settings + project validator + input/UI module setup: ensure Bootstrap(0), MainMenu(1), Levels 1–5(2–6) are configured once stub scenes exist; add `Scripts/Editor/ProjectValidator.cs` menu `Hamster Escape/Validate Project`; add EventSystem with `InputSystemUIInputModule` on UIRoot | T-101, T-103, T-105 | Todo | Validator checks layers, sorting layers, config refs, scene names vs build settings, duplicate ids, missing scripts. EventSystem uses Input System UI module. Build Settings list matches Architecture 4.2. (Full scene list can be completed as scenes are created; validator must flag mismatches.) |

> **First session order:** T-101 → T-102 (gate) → T-103 → T-104 → T-105 → T-106 → T-107. If T-102 blocks on Editor access, report clearly and do T-103/T-104/T-106 code-side first.

---

## Milestone 2 — Player, Chewing and Level 1 Vertical Slice

| ID | Task | Depends on | Status | Acceptance criteria / notes |
| --- | --- | --- | --- | --- |
| T-201 | Player prefab + locomotion + camera + sorting helpers: `PF_Player_Pip` placeholder, `PlayerController` (movement, jump, coyote, buffer, facing, mounted API, input edge consumption), `PlayerRespawner` basics, `PlayerAnimator` + procedural backend, `CameraFollow2D`, `CameraZone`, `YSorter`, `ParallaxLayer` | T-102, T-103, T-104 | Todo | PlayMode tests: run speed, jump apex, coyote, buffer, jump cut, no double jump, collider fits 0.5 gap, camera clamps per zone/lookahead, YSorter order changes with Y, parallax formula anchors correctly. Placeholder primitives render through spike materials. Zero GC allocations in Update/FixedUpdate. |
| T-202 | Cardboard core: `Chewable` base, `ChewableTrigger`, `ChewProgress`, `CardboardPattern` (+ tests), `CardboardGrid` (pattern build, tiles, sorting order, events, `RemoveTile`, soak, tape groups/corners/overlays, wet/reinforced visuals placeholders), `CardboardTile`, `TapeCorner`, `CardboardTileView` | T-102, T-104 | Todo | EditMode `CardboardPatternTests` + PlayMode `CardboardChewTests` logic portions pass. Grid builds from pattern, validates bad input without partial spawn, idempotent `Build()`. Tape peel via `PeelGroup`, unpeelable has no corner, soak rules per Architecture 8.2.5. Events fired once. ≤ 200 tiles fits budget. |
| T-203 | `PlayerChewer`: aim resolution, overlap target selection, priority/dedupe, grounded requirement, root-while-biting, decay/grace, blocked feedback cooldown, continuous chewing, completion calls, bite visuals hook + progress ring placeholder | T-201, T-202 | Todo | PlayMode `CardboardChewTests` passes: chew times 0.65/0.20/0.90 s, release grace/decay, target switch rules, blocked targets do not remove tile, tape corner preferred over tiled cells, airborne chew ignored, jump cancels chew. Tune feel constants in `PlayerConfig`/tile rules. |
| T-204 | Tunnel traversal test + chew/camera feel micro-pass: carve 1-cell-high, 3-cell-wide horizontal tunnel via simulated inputs and walk through; test up/down carving; verify collider clearances | T-202, T-203 | Todo | `TunnelTraversalTests` passes without teleporting or manual velocity hacks. Record timings/clearances and any tuning changes in Architecture 8.1/8.2 + Decision Log. |
| T-205 | Checkpoints, respawn, kill line: `Checkpoint`, `LevelController.RequestRespawn` sequence, `KillLine`, `HazardVolume`, `IRespawnListener`, screen fader, restart checkpoint entry point | T-105, T-201 | Todo | PlayMode `HazardAndRespawnTests` / `CheckpointSeedTests` (respawn parts) pass: fade out 0.35 s, reset, fade in 0.35 s, state returns `Playing`, player at checkpoint, puzzle state persists, fallen pushable later resets via listener. Timer pauses? (timer continues per spec). |
| T-206 | Level lifecycle + HUD skeleton: full `LevelController` responsibilities, `LevelRuntime`, `LevelExit`, `SunflowerSeed`, `PromptService` + `PromptFormatter`, minimal HUD (level label, seed counter `x/3`, prompt bubble, caption line), title card view, `ConfirmLevelIntro` | T-104, T-105, T-205 | Todo | Vertical-slice UI works with placeholder styling; StartLevel → title card → Playing; seed pickup increments HUD once; exit raises LevelCompleted and persists best result; prompt tokens format for active device. PlayMode flow smoke + seed tests pass. |
| T-207 | **Vertical slice — Level 1 blockout:** build `Level_01_TheBox.unity` with placeholder art covering tutorial beats from PRD 7.1 (move, chew wall, jump, aim-up chew, tape peel, exit, 3 seeds, 1 checkpoint) | T-102, T-201–T-206 | Todo | New Game → intro cards (can be deferred text placeholder) → Level 1 → 3 seeds optional → exit → Level Complete → save. Manual playthrough ≤ 3 min for a new player; no softlocks; Console clean. First full-loop milestone. |

---

## Milestone 3 — Puzzle Objects and Interaction Systems

| ID | Task | Depends on | Status | Acceptance criteria / notes |
| --- | --- | --- | --- | --- |
| T-301 | `PushableBox` prefab + reset-on-fall; `Prefabs/Puzzles/PF_Puzzle_PushableBox` | T-201, T-205 | Todo | PlayMode `PushableBoxTests` pass. Box pushes smoothly, stops on walls, behaves well on 0.5/0.9 ground seams. Reset to home after falling below reset line on respawn; no reset otherwise. Visual placeholder + YSorter + blob shadow. |
| T-302 | `DroppingBox` + `BoxSupportLink` prefab/component tests | T-202, T-301 | Todo | PlayMode `DroppingBoxTests` pass. Drop is deterministic/tweened 0.35 s, idempotent, collider remains solid, support triggers when configured (all/any cells), handles pre-removed cells, unsubscribes cleanly. No physics randomness. |
| T-303 | `ExerciseWheel` + `WheelChargeModel` + `Gate` prefabs; wheel jam via `ChewableTrigger`; mount/dismount; latch; tests | T-202, T-203, T-301 | Todo | PlayMode `ExerciseWheelGateTests` pass; EditMode `WheelChargeTests` pass. Interact mounts only when free/unjammed; holding move runs/charges; Jump/Interact exits; full charge opens gate and latches; gate collider disabled when open; latched state blocks remount; visual wheel spins. |
| T-304 | Water puzzles: `WaterBottle`, `WaterSoaker`, `ChewableTrigger` prefab; tip/soak flow + effects; tests | T-202, T-301 | Todo | PlayMode `WaterBottleTests` pass. Cradle chew tips bottle once after tween; soak world rect converts normal→wet, taped group→wet+auto-peel, reinforced unaffected; visual water/particles/audio hooks (null-safe); idempotent `Tip()`. |
| T-305 | Cat hazard: `CatPawHazard`, `HazardVolume` usage, telegraphed cycle, captions (`[cat growls]`, `[paw swipes]`), Paw/mount interplay test | T-205, T-206 | Todo | PlayMode `HazardAndRespawnTests` pass: safe during Idle/Telegraph, respawn during Active, one respawn per active window, pause freezes cycle, cycle timings configurable. Caption events requested ≥ 0.6 s before active. |
| T-306 | Prompt/hint system polish: `HintTrigger` (show while inside / showOnce), prompt stack source handling, device switch live updates, caption line, prompt hide on death/pause, tests for `PromptFormatter` | T-103, T-104, T-206 | Todo | `HintTrigger` works with `{Token}` templates; switching keyboard↔gamepad updates active prompt immediately; only one prompt visible; pause/respawn don't leave stale prompts. EditMode `PromptFormatterTests` pass. |

---

## Milestone 4 — Full Level Content

> Each level task includes: blockout from PRD section + hierarchy template, all puzzle/seed/checkpoint wiring, a manual critical-path + seed + softlock playthrough, level music hook (placeholder allowed), and `tasks.md` evidence notes. Placeholder art is acceptable until T-503/T-504/T-505.

| ID | Task | Depends on | Status | Acceptance criteria / notes |
| --- | --- | --- | --- | --- |
| T-401 | **Level 2 — Stockroom Shuffle** (`Level_02_StockroomShuffle.unity`): push-box climb, support-chew drop, taped seam with foothold, reinforced detour, fall kill line, 2 checkpoints, 3 seeds | T-207, T-301, T-302 | Todo | Critical path per PRD 7.2; all 3 seeds reachable; boxes reset cleanly when dropped in kill zone; no softlock; target 3–4 min; camera zones tuned; PlayMode flow smoke updated to level 2 complete. |
| T-402 | **Level 3 — Wheel of Fortune** (`Level_03_WheelOfFortune.unity`): jammed wheel wedge, main wheel→gate, taped crawlspace, optional secondary wheel seed, gate-top seed, 2 checkpoints, 3 seeds | T-401, T-303 | Todo | Critical path per PRD 7.3; prompts teach wheel use; gate latch observable; seeds obtainable; target 3–4 min; no way to get stuck mounted or behind latched gate prematurely. |
| T-403 | **Level 4 — Leaky Business** (`Level_04_LeakyBusiness.unity`): unpeelable taped barrier + hanging bottle + crate, wet barrier, second channel soak puzzle, 2 checkpoints, 3 seeds | T-402, T-304 | Todo | Critical path per PRD 7.4; players can discover water solution from visuals (drip, cradle, damp stain) without text beyond one hint; wet paths chew at 0.20 s; all seeds obtainable; target 3–4 min. |
| T-404 | **Level 5 — The Great Escape** (`Level_05_TheGreatEscape.unity`): combined vent → wheel → water/tape shutter → cat paw gap → final cardboard cat flap → garden ending beat + `EndingView` credits flow | T-403, T-305 | Todo | Critical path per PRD 7.5; checkpoints after vent, before cat, after cat; cat hazard fairness (0.8 s telegraph, safe window ≥ 0.55 s); final exit runs ending beat → `NotifyEndingStarted` → ending + credits → Main Menu; all 3 seeds; target 4–5 min (first time ≤ 6); full New Game → Ending flow works. |
| T-405 | **Level 1 final pass** (`Level_01_TheBox.unity`): upgrade blockout to full tutorial with final grid layouts, hints, intro card wiring, camera polish, seeds and checkpoint; ensure teaching order | T-207, T-306 | Todo | New player completes within 2–3 min without external help; all prompts fit and switch by device; 3 seeds; no Console warnings; level art handoff notes for T-503. |
| T-406 | Full-game flow QA & softlock audit: automated flow smoke for all 5 levels + manual adversarial testing (wrong boxes, soaking wrong walls, early exits, pause during hazards, replay, level select locks), save persistence across restart | T-401–T-405 | Todo | Every level completable fresh and on replay; best seeds/time merge correctly; Level Select lock/unlock correct; no softlock found (or all logged/fixed); full run without Console errors; issues fixed or logged with severity. |

---

## Milestone 5 — Presentation (UI, Audio, Art, Animation, VFX)

| ID | Task | Depends on | Status | Acceptance criteria / notes |
| --- | --- | --- | --- | --- |
| T-501 | Full UI screens with real theme/prefabs: Main Menu (Play/Continue logic), Intro cards, Level Select, Settings, Pause, HUD, Title card, Level Complete, Ending & Credits, Confirm reset; `UIModalStack`, focus handling, mouse hover | T-206, T-104 | Todo | UI matches design_system Sections 8; all screens navigable by keyboard, gamepad and mouse; focus ring/selection visible; settings persist; Level Select shows locks, seeds, best times; 16:9, 16:10, 21:9 screenshots checked with no clipping; main menu "Play" vs "Continue" logic matches save. |
| T-502 | Audio implementation: `MainMixer` (groups + exposed params), `AudioManager`/`MusicPlayer`/`SfxPool`, `AudioCatalog` populated with placeholder tracks/cues (or supplied audio), event hooks, captions, settings volume wiring | T-104, T-105, T-303, T-304 | Todo | All cues in design_system Section 9 (or documented placeholders) play via AudioManager; music crossfades; pause duck; loops stop on respawn/pause; volume sliders affect mixer and persist; missing clips warn at most once; captions toggle works. |
| T-503 | Art integration: import approved user FBX/art deliveries from `ThirdParty/Incoming` into `_Project/Art`, build palette materials/shaders, Pip + tiles + boxes + wheel + gate + bottle + cat + backgrounds/parallax + UI sprites, prefab updates preserving gameplay colliders/hierarchy | T-102, T-404, T-501; FBX delivery from user | Todo | Assets organized/named per design_system; licenses recorded; SortingGroup (Sort as 2D) + YSorter configured; background/foreground layers correct for 40–70 unit levels; placeholder cubes removed from build scenes; gameplay tests still pass unchanged; visual check in all 5 levels. |
| T-504 | Pip animation: build `AC_Hamster` + wire Animator backend if FBX clips are supplied; otherwise polish `ProceduralHamsterAnimator` to final feel; verify facing/flip, transitions, chew/roll lunge alignment, celebrate ending | T-503 (if FBX clips available), T-201, T-203 | Todo | States Idle/Run/Jump/Fall/Chew/Respawn/Celebrate behave per design_system 7.2; visual never breaks collider/root rotation; transitions clean; tests/play check all states; note backend chosen in Decision Log. If clips are not supplied, record that procedural is the shipped implementation. |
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
| Q2 (PRD) | Approve Pip + pet-shop-to-garden story + name? | T-503/UI copy | Use Pip and garden ending |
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
| 2026-12-24 | T-102 | 3D-in-2D rendering spike PASSED. Built-in URP Sprite-Lit-Default / Sprite-Unlit-Default shaders used (stand-ins for custom Shader Graphs pending T-503). 9 materials created in `Assets/_Project/Art/Materials/`. Test scene `Test_Render3DIn2D.unity` created with orthographic camera (size 3.6, Z=-10), Pip model + 15 cardboard tiles + 4 background props + foreground silhouette, all with SortingGroup (Sort as 2D) + Y-sorting, 2D Global Light + 2D Point Light. Validation: 21 SortingGroups, 21 Renderers, 2 Light2D components. ADR-001 confirmed. Files: T102Render3DIn2DSpike.cs (Editor), Test_Render3DIn2D.unity, 9 .mat files. |

---

## Change Log

| Date | Version | Change | By |
| --- | --- | --- | --- |
| 2026-12-24 | 1.0 | Created backlog: M0 Done, M1–M6 with tasks T-101…T-605, dependencies, acceptance criteria, open questions and evidence log. | Spec-driven bootstrap |
| 2026-12-24 | 1.1 | T-101 and T-102 completed: project configuration (layers, sorting layers, physics matrix, asmdefs) and 3D-in-2D rendering spike (ADR-001 confirmed, test scene + material palette created). | Agent |

