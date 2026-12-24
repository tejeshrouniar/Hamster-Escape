# agent.md — Working Agreement for Hamster Escape

| Field | Value |
| --- | --- |
| Status | Baseline v1.0 |
| Last updated | 2026-12-24 |
| Applies to | Every AI agent and human contributor, including work done in OpenCode or Antigravity Helium Max |
| Related docs | [prd.md](prd.md) · [design_system.md](design_system.md) · [Architecture.md](Architecture.md) · [tasks.md](tasks.md) |

> Read this file first. The five constitution files are the project's long-term memory. Code that disagrees with them is a bug in one of the two — fix both in the same change.

---

## 1. Read Order and Source of Truth

1. **`agent.md`** (this file) — how to work, guardrails, Definition of Done.
2. **`prd.md`** — what the game is: scope, mechanics, levels, acceptance criteria, open questions.
3. **`design_system.md`** — how it looks, sounds, reads and feels; tokens, UI, art/animation/audio rules.
4. **`Architecture.md`** — how it is built: ADRs, folders, assemblies, classes, data contracts, physics layers, testing strategy.
5. **`tasks.md`** — the ordered backlog with IDs, acceptance criteria, status and change log.

**Conflict priority:** latest explicit user instruction → `prd.md` → `design_system.md` → `Architecture.md` → `tasks.md` → existing code. If a user instruction conflicts with the docs, update the docs as part of the same work (ask first if it changes scope, controls, save data or structure).

**Source-of-truth rule:** if implementation must diverge from a doc, update the doc in the same change set and add an entry to the relevant Change Log / Decision Log. Never leave code and docs disagreeing.

---

## 2. Non-Negotiable Project Rules

1. **Stay small: 20-minute game.** Five levels, four verbs (chew, push, run the wheel, soak/use water), one ending. No combat, enemies with AI, crafting, upgrades, multiplayer, online features or extra packages. New ideas go to the "Post-MVP" list, not into the build.
2. **Chewing is the core.** Any feature that does not make chewing, or a puzzle built on chewing, better is suspect.
3. **Budget and scope over polish rabbit holes.** If a task grows beyond its acceptance criteria, stop, record the gap in `tasks.md`, and ask the user before expanding scope.
4. **Unity project safety.** This is a live Unity 6000.6 project. Follow Section 4 strictly.
5. **No new packages or render-pipeline changes without explicit user approval.** No changes to `Packages/manifest.json` unless the user agrees.
6. **No unrequested breaking changes.** Ask before changing public contracts listed in Section 8.
7. **Every big change updates the memory files.** See Section 9.
8. **No secrets, API keys or personal data in the repo.**

---

## 3. Standard Workflow

For each piece of work:

1. **Pick the next ready task** from `tasks.md` (respect dependencies). If the user asks for something not listed, add a task first or update an existing one.
2. **Read the relevant sections** of `prd.md`, `design_system.md` and `Architecture.md`. Check "Open Questions" before assuming an unanswered product decision.
3. **Check the working tree** (`git status`) — never overwrite or revert user changes you did not make. There may be unrelated changes in `ProjectSettings` or elsewhere.
4. **Plan briefly** (3–6 bullets in your head or response): files to add/change, tests to add, docs to update.
5. **Implement the smallest complete slice** in the existing folder/namespace conventions. Split large tasks; don't mix unrelated refactors.
6. **Test** — EditMode for pure logic, PlayMode for components/flow, manual play check where feasible. Do not claim success without running or clearly stating what was not run.
7. **Update memory files** (`tasks.md` status + notes, and any PRD/design/architecture changes + Change Log/Decision Log).
8. **Report** what changed, file paths, test evidence, and what remains open or needs user confirmation.

**When unsure:** ask a focused question (max 1–3 questions) rather than guessing on scope-breaking decisions. When a reasonable default exists (and is recorded in the docs), proceed and list the assumption.

---

## 4. Unity Safety Rules

- **Never hand-edit Unity serialized YAML** (`.unity`, `.prefab`, `.asset`, `.controller`, `.anim`, `.mat`, `.meta`, `.shadergraph`, `.inputactions` if complex) to create or modify assets unless it is a tiny, deliberate, reviewed change. Prefer the Unity Editor or a small Editor script (`Assets/_Project/Scripts/Editor/`). Hand-written scene/prefab YAML is brittle and can corrupt GUIDs.
- **Plain text/spec/code files are fine to edit directly:** `.md`, `.cs`, `.asmdef`, small `.json` (e.g., manifest — only with approval), `.gitignore`.
- **Never move, rename or delete assets outside the Unity Editor.** GUIDs break. Never hand-edit or delete `.meta` files. Every asset/folder needs its `.meta` tracked in Git.
- **Do not delete existing template content** (`Assets/Scenes/SampleScene.unity`, `Assets/Settings/*`, `Assets/Welcome/*`, template packages, `ProjectSettings` entries) unless the task explicitly says so and the user approved. `Assets/Settings/Renderer2D.asset` and URP assets are referenced by GUID.
- **Do not leave temporary scenes, debug objects, test scripts, or generated assets in `Assets/`** when finishing. Put test scenes in `Assets/_Project/Scenes/Test/` and label them clearly, or generate test objects in code.
- **One Unity Editor at a time.** If Unity is open, assets may reimport while you edit; avoid writing inside `Library/`, `Temp/`, `Logs/`, `obj/` or `UserSettings/`.
- **Console hygiene:** the Unity Console should have zero compile errors and zero runtime exceptions after a task. Warnings introduced by our code should be fixed. Check the Console/Editor log if you can; otherwise say you could not.
- **Scenes/asset creation via automation:** if you write an Editor script to generate assets (configs, prefabs, scenes), keep it in `Scripts/Editor/`, run it via the Editor, and note in `tasks.md` what was generated. Scripts that create/overwrite assets must be idempotent and confined to `Assets/_Project/`.
- **URP 2D renderer safety:** do not switch Graphics/Quality settings renderer assets without approval (see ADR-001). New visual assets must use the shader/sorting rules in `design_system.md` Section 6 and `Architecture.md` Sections 8–10.
- **Project settings:** current Unity version is **6000.6.0f1**, Input System handler is New (`activeInputHandler: 1`), color space Linear. Do not change these casually.
- **Working directory:** `C:\Users\Justy\Documents\Games\Hamster Escape` (the Unity project root). Prefer forward-slash relative paths in docs and reports.

**If the Unity Editor is not accessible from the agent environment:** you can still add/modify `.cs`, `.md`, `.gitkeep`, and `.asmdef` files, and create folders/files. Do not fabricate `.meta` files or fake Unity YAML; tell the user which Editor actions remain (for example "create the scene in Unity and add it to Build Settings"), and record them in `tasks.md`.

---

## 5. C# Coding Standards

- **Namespaces & folders:** `HamsterEscape.<Area>` matching `Assets/_Project/Scripts/<Area>/`. One public type per file, file name matches type. C# 9-compatible syntax (no file-scoped namespaces, no primary constructors, no top-level statements).
- **Formatting:** 4 spaces, Allman braces, one statement per line, blank line between methods, file-scoped usings? No — standard `using` directives at top, sorted (System first, then Unity, then project). Trim trailing whitespace; final newline.
- **Fields:** `[SerializeField] private` with `_camelCase`. No public fields except `[Serializable]` DTOs (`SaveData`, `SettingsData`, `LevelProgress`, `TapeGroupDefinition`). Expose get-only properties.
- **Unity API:** cache component lookups in `Awake`; use `TryGetComponent`; avoid `GetComponent` in `Update`/`FixedUpdate`; avoid `GameObject.Find*`/`FindObjectOfType*`/`FindFirstObjectByType` in hot paths or at all when serialized references can be used.
- **Null & lifecycle:** Unity objects can be destroyed; do not use `?.` on UnityEngine.Object-derived types where destroyed-object semantics matter. Guard external references in `OnEnable`/`OnDisable` pairs. Subscribe in `OnEnable`, unsubscribe in `OnDisable`/`OnDestroy`.
- **Physics:** `Rigidbody2D.linearVelocity` (not `velocity`). Gameplay roots move in X/Y only, Z = 0. Never use 3D colliders. Never use `transform.Translate` to move physics bodies; set velocity in `FixedUpdate`.
- **Input:** only `InputReader` / injected `IGameInput`. No `UnityEngine.Input`, no direct `Keyboard.current`/`Gamepad.current` reads outside `InputReader`, no polling `InputSystem.actions` in gameplay scripts.
- **Time:** gameplay uses scaled `Time.deltaTime`/`Time.fixedDeltaTime`; UI and transitions use unscaled time. Pausing uses `Time.timeScale = 0`. Never leave `Time.timeScale` at 0 after leaving Pause or an exception.
- **Allocations:** zero steady-state GC allocations in `Update`/`FixedUpdate`/`LateUpdate`. Use cached arrays/lists, non-alloc physics queries, cached layer masks, string constants or cached prompt templates. No LINQ or lambdas in hot paths.
- **Numbers:** tuning constants come from ScriptableObjects in `Assets/_Project/Data/Config/` or serialized fields, not magic numbers in code. Parser/math code may use named constants (e.g., `CellSize = 0.5f`).
- **API design:** small, composable MonoBehaviours with explicit responsibilities. No DI framework, no service locator beyond `GameManager.Instance`, no global event bus, no reflection. Prefer serialized references and direct method calls over events when there is one owner.
- **Names:** methods/classes say what they do (`CompleteLevel`, `RequestRespawn`, `SoakWorldRect`), booleans read as assertions (`IsGrounded`, `HasDropped`). Avoid abbreviations except `Sfx`, `Ui`/`UI` naming as established (`UIRoot`, `SfxId`).
- **Comments & docs:** XML `<summary>` on public components/methods with non-obvious behavior; comment *why* for non-obvious rules, not *what* line-by-line. Reference doc sections for tuned logic when useful. Keep `TODO` comments tied to a `tasks.md` ID (`// TODO(T-403): ...`).
- **Errors:** log once with context (`Debug.LogWarning("[CardboardGrid] ...", this)`), do not spam per frame. Editor validations use `OnValidate` for data checks, not runtime gameplay.
- **Tests:** pure logic classes (`ChewProgress`, `WheelCharge`, `CardboardPattern`, `SaveDataRules`, `PromptFormatter`, `VolumeMath`) stay free of Unity scene dependencies where practical. PlayMode tests use fake `IGameInput` and generated minimal objects.

---

## 6. Gameplay, Art, UI and Audio Rules (short form)

- **Names and numbers** from `prd.md` and `Architecture.md` Section 11 are canonical. If playtesting changes a number, update the config default, PRD/Architecture table and `tasks.md` note together.
- **Layers:** use `LayerMask.GetMask`/serialized masks, never layer numbers. Physics and sorting layer lists live in `Architecture.md` Section 9 and `design_system.md` Section 6.2.
- **Cardboard visuals must communicate state without color alone:** normal = plain slab; taped = grey cross-hatch band + curled corner; reinforced = corner caps + padlock/FRAGILE; wet = sag + droplets. Any new look must keep these cues.
- **Prompt text:** always go through `PromptService` with `{Move}`, `{Aim}`, `{Jump}`, `{Chew}`, `{Interact}`, `{Pause}` tokens. Never hardcode `[J]` in scene text or code strings; `PromptFormatter` handles device labels.
- **UI:** follow `design_system.md` tokens; UGUI + TMP; prefab-per-view; views subscribe to GameManager events, `UIRoot` toggles them; only one modal at a time; always set a first selected control for gamepad and give an accessible label to icon-only buttons.
- **Art:** 3D low-poly visuals on the 2D plane, no 3D colliders/lights, no negative scales, visuals under `VisualRoot` children so sorting/flip logic stays intact. Put approved assets in `_Project/Art/...`; raw deliveries go to `ThirdParty/Incoming/` first. Record licenses for third-party assets.
- **Animation:** Animator if FBX clips are supplied; otherwise `ProceduralHamsterAnimator` fallback. Never block gameplay or tests on final FBX/animation availability. Object animations (wheels, gates, bottles, boxes, paw, UI) are authored in code/coroutines and must work in placeholder scenes.
- **Audio:** `AudioManager` + `AudioCatalog` + `MainMixer` only; no stray `AudioSource` components playing UI/gameplay SFX outside the manager/pool. Missing clips must not throw. Safety-critical cues need captions via `GameManager.NotifyCaption`.
- **Accessibility:** never encode critical info in color alone; respect `screenShake` and `captions`; maintain contrast pairs from the design system.

---

## 7. Testing and Verification

- **Before claiming a task done:** run the relevant tests (or explain exactly why you could not, e.g., Unity Editor not open in this environment), check for compile errors, and do a manual play check when behavior is interactive.
- **EditMode tests** live in `Assets/_Project/Tests/EditMode/`; **PlayMode tests** in `Assets/_Project/Tests/PlayMode/`. Name them `<Subject>Tests`. Follow the planned classes in `Architecture.md` Section 13.
- **Bug fixes need a regression test** at the lowest level that can reproduce the bug (pure logic preferred, PlayMode if physics/Unity lifecycle is involved).
- **Test isolation:** never touch `Application.persistentDataPath` in tests; use injected temp directories. Tests must leave no scene objects or timeScale changes behind (`TearDown` resets `Time.timeScale = 1f`).
- **Manual checklist:** use `Architecture.md` Section 13.4. For level tasks, verify critical path, all seeds, softlock attempts, save on completion, pause/restart, and death/respawn.
- **Performance:** when adding many objects/particles or changing rendering, check the frame in the Profiler and stay within `Architecture.md` Section 14.
- **Evidence:** report test names/counts and what was verified manually. Do not write "all tests pass" unless you actually ran them.

---

## 8. Ask Before Breaking These (or Changing Scope)

Ask the user before:

1. Adding, removing or upgrading Unity packages (`Packages/manifest.json`), or changing render pipeline/renderer assets.
2. Changing established controls/bindings or input action names.
3. Changing the save schema in a non-backward-compatible way or changing saved field meaning.
4. Moving/renaming existing folders or files that have Unity `.meta` GUIDs, deleting template assets, or changing the project folder structure.
5. Changing the game's scope: number of levels, story/character name, core verbs, mechanics, ending, target platform, or adding a major feature.
6. Making destructive edits outside `Assets/_Project/` and the five docs + `tasks.md`.
7. Using paid, externally downloaded, or unknown-license assets/APIs; or generating AI assets that need attribution/licensing notes.
8. Any change that would make a task in `tasks.md` obsolete or alter its acceptance criteria.

If asking would block progress on non-breaking work, do the non-breaking part first and list the question in your report and in `tasks.md` "Open questions".

---

## 9. Project Memory: What to Update After a Big Change

| Change type | Update at minimum |
| --- | --- |
| Any task started/finished/blocked | `tasks.md` — status checkbox, date/notes, acceptance evidence |
| Scope, mechanic, controls, level, collectible, story, acceptance change | `prd.md` (affected section + Change Log) and `tasks.md` |
| Visual style, token, UI screen, animation, VFX, audio direction, copy rule | `design_system.md` (affected section + Change Log) |
| Architecture, class/service responsibility, folder, assembly, data contract, save schema, physics layer, rendering decision | `Architecture.md` (affected section, Decision Log if a decision, Change Log) |
| New working convention / guardrail / command | `agent.md` (and Change Log at bottom if material) |
| New open question or answered question | `prd.md` Section 10 / `design_system.md` Section 12 / `tasks.md` Open Questions, as appropriate |

- Add a row to each file's **Change Log** and bump its header **Last updated** / version for material changes.
- Add architectural decisions to `Architecture.md` **Decision Log** (date, ID, decision, rationale, status). If a decision replaces an ADR, mark the old one "Superseded by ADR-xxx".
- `tasks.md` is the single backlog. Do not keep a separate private TODO list; put it there.
- Keep docs concise when editing: replace stale statements instead of layering contradictions.

---

## 10. Definition of Done (DoD)

A task is done only when all applicable items are true:

- [ ] Acceptance criteria in `tasks.md` are met and evidenced (tests run + manual check if interactive).
- [ ] Code follows folder/namespace/asmdef and C# standards; no new warnings/errors.
- [ ] Relevant EditMode/PlayMode tests added or updated and passing.
- [ ] No hardcoded scene lookups, magic tuning numbers, legacy input, or 3D colliders introduced.
- [ ] No unrelated files or assets modified; no `.meta`/GUID breakage; no temp/debug leftovers.
- [ ] `tasks.md` updated (checkbox, notes, evidence). Any affected PRD/design/architecture/agent docs updated with Change Log rows.
- [ ] User-facing summary lists files changed, how it was verified, anything not verified, and next recommended task.

---

## 11. Git and Commit Rules

- Do **not** `git commit`, amend, rebase, reset or push unless the user asks.
- Never revert unrelated user changes. If `git status` shows pre-existing modifications (for example `ProjectSettings/ProjectSettings.asset`), leave them alone.
- When asked to commit: small, focused commits with Conventional Commit subjects (`feat(chew): add tape corner peel`, `fix(camera): clamp bounds on 16:10`, `docs: update level plan`, `test(wheel): cover charge grace`). Include code + tests + doc updates together when they form one task.
- Never commit `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `obj/`, `.vs/`, builds, or generated solution files. `.meta` files for everything in `Assets/` must be committed.
- Before committing, run `git status` and `git diff --stat`; check for stray files.

---

## 12. Quick Recipes

- **Start a new task:** `tasks.md` → find ready task → read linked PRD/Architecture sections → implement → test → update docs.
- **Create a UI screen:** prefab under `Prefabs/UI/PF_UI_<Name>`, view under `Scripts/UI/`, register in `UIRoot`, add to design_system screen/component tables if new, test keyboard/gamepad/mouse.
- **Create a puzzle object:** component in `Scripts/Puzzle/`, prefab in `Prefabs/Puzzles/`, explicit refs, optional `IRespawnListener`, PlayMode tests, Architecture 8.3 entry if behavior is non-obvious.
- **Create a level:** `LevelDefinition` asset + scene from hierarchy template + `GameConfig` + Build Settings + PRD-level notes + softlock/seed QA. Task IDs T-401…T-405.
- **Create a cardboard layout:** use `CardboardGrid` pattern rows (`.` `N` `W` `R`, `A`–`Z` tape groups), validate in `OnValidate`/PlayMode tests, keep a clear visual for loose vs unpeelable tape.
- **Import user FBX:** put in `Assets/ThirdParty/Incoming/<delivery>/`, review scale/orientation/rig/clip names/licenses, copy into `_Project/Art/...`, set import rules from design_system 6.5, assign `SG_LowPoly2D_Lit` materials, add `SortingGroup` (Sort as 2D), wire to prefab `VisualRoot`/Animator; never change gameplay colliders for art fitting.
- **Add sound:** add `SfxId`/`MusicId` value, add asset to `AudioCatalog`, call via `AudioManager`, add caption if safety-critical, update design_system audio table if new cue.

---

## 13. Known Constraints and Current Decisions (snapshot)

- Unity **6000.6.0f1**, URP **17.6** with existing **2D Renderer**; 3D-in-2D approach chosen (ADR-001) pending validation spike **T-102**.
- Input System **1.20** only; UGUI **2.6** + TMP; Unity Test Framework **1.8**; no new packages planned.
- Game: **Hamster Escape**, working protagonist **Kittu**, 5 levels, ~20 minutes, Windows PC primary (**TBD** user confirmation on final platform).
- Working title/tagline and open questions Q1–Q7 are tracked in `prd.md` Section 10.
- Folder structure under `Assets/_Project/` is established in `Architecture.md` Section 4; unused leaf folders contain `.gitkeep` until populated via Unity Editor.

---

## 14. Change Log

| Date | Version | Change | By |
| --- | --- | --- | --- |
| 2026-12-24 | 1.0 | Baseline working agreement created: read order, guardrails, workflow, Unity/C#/UI/art/audio rules, testing, ask-first list, project-memory update matrix, DoD, git rules, recipes. | Spec-driven bootstrap |
