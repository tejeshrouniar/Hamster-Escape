# agent.md — Working Agreement for Kittu the Hamster (3D Third-Person Horror)

| Field | Value |
| --- | --- |
| Status | Active v3.3 — Wave 5 High-Poly, Realism, Audio, Physics & Android/itch.io Polish (`Level_Main.unity`) |
| Last updated | 2026-12-31 |
| Applies to | Every AI agent and human contributor |
| Related docs | [prd.md](prd.md) · [design_system.md](design_system.md) · [Architecture.md](Architecture.md) · [LEVEL_DESIGN.md](LEVEL_DESIGN.md) · [tasks.md](tasks.md) |

> **Read this file first.** All work continues exclusively on the existing 3D third-person horror game in **`Assets/_Project/Scenes/Level_Main.unity`**. Do not start a new separate game, create parallel scenes, or re-import rejected packs. **Current phase:** prefab-first mechanics showcase + Android 60 FPS & touch overhaul (story & cutscenes removed until prefabs feel great).

---

## 1. Mandatory Single-Game & Single-Scene Directive

1. **ONE game, ONE main scene:** The active and ONLY game is the existing **3D third-person horror version** in **`Assets/_Project/Scenes/Level_Main.unity`** (registered as the sole scene in `ProjectSettings/EditorBuildSettings.asset`, built by `Assets/_Project/Scripts/Editor/ShowcaseGymBuilder.cs`).
2. **NO new separate games or parallel scenes:** Never create a separate prototype game, alternate world scene (e.g., `Kittu_World_v3.unity`, `Map01..Map12`, or new replacement levels), or parallel player/camera/UI stack.
3. **Current phase is Prefab-First (NO story/cutscenes yet):** Keep story, dialogue, act music, title cards, credits, and cutscenes **out** until every reusable prefab under `Assets/Prefabs/{Player,Deaths,Hazards,Puzzles,Props,UI}/` is tuned and feels great inside the 4-wing showcase map in `Level_Main.unity`.
4. **All changes happen inside the main game (`Level_Main.unity`) and its reusable prefabs:**
   - Camera & player: `SqueakCameraRig`, `SqueakPlayer` (`Assets/Prefabs/Player/PF_Kittu_Player.prefab`)
   - Deaths & VFX: `DeathManager`, `DeathAnimationPlayer`, `DeathShowcasePad`, `GoreVfxPool`, `DeathRegistry` (`Assets/Prefabs/Deaths/` + `Assets/Shaders/DeathFX/`)
   - Hazards & traps: `HazardMotionDriver` + `Assets/_Project/Scripts/GameSystems/Traps/` (`Assets/Prefabs/Hazards/`)
   - Puzzles: `Assets/_Project/Scripts/Puzzles/` (`Assets/Prefabs/Puzzles/`)
   - Core mobile runtime & UI: `MobilePerformanceBootstrap` (`Assets/_Project/Scripts/Core/`), `SqueakOutAndroidHud` (`Assets/Prefabs/UI/PF_ShowcaseHUD.prefab`), `MeshHighlightFX` (`Assets/_Project/Scripts/GameSystems/`)
   - Existing kept art & SFX: `Assets/Models/`, `Assets/Prefabs/Props/`, `Assets/_Project/Art/Textures/SqueakOut/` (24 PNGs + `TEX_Hamster_Pip.png` = 25), `Assets/_Project/Art/UI/` (10 rounded UI sprites), `Assets/_Project/Art/Materials/{Showcase,Textures,DeathFX}/`, `Assets/_Project/Audio/SqueakOut/` (25 SFX WAVs)
5. **Follow the existing docs and props:** Honor the 3D third-person horror design pillars, feel, controls, and props documented in `prd.md`, `design_system.md`, `Architecture.md`, and `LEVEL_DESIGN.md`.
6. **Antigravity Pack v3 is REMOVED and banned:** Do not re-add `KittuTheHamster_Antigravity_Pack_v3/`, `Assets/_Kittu/`, `LevelMainV3Enhancer.cs`, or `Assets/UI Toolkit/`. Only its 12 salvaged URP DeathFX shaders (`Assets/Shaders/DeathFX/`) are kept and wired into `Assets/Prefabs/Deaths/`.

---

## 2. Read Order and Source of Truth

1. **`agent.md`** (this file) — single-scene mandate, guardrails, workflow, Definition of Done.
2. **`LEVEL_DESIGN.md`** — active 4-wing showcase map in `Level_Main.unity` (10 puzzles, 12 DeathFX animations, 7 live hazards, 83 kept prop prefabs, upgraded textures), NO cutscenes yet.
3. **`prd.md`** — core 3D third-person horror pillars, mechanics, feel, and acceptance criteria.
4. **`design_system.md`** — palette, lighting, HUD, 3D art/animation/audio rules.
5. **`Architecture.md`** — Unity setup, shared services, ADRs, testing.
6. **`tasks.md`** — backlog, status, and append-only evidence log.

**Conflict priority:** latest explicit user instruction → `agent.md` single-scene mandate → `LEVEL_DESIGN.md` / `prd.md` → `design_system.md` → `Architecture.md` → `tasks.md` → existing code.

---

## 3. Non-Negotiable Project Rules

1. **Stay focused: 3D third-person horror (Android-first).** Tiny Kittu, low over-the-shoulder perspective (`SqueakCameraRig`), cardboard tunnels, chewing barriers, cover safety, physical puzzles, stalking giant human hand, **12 stylized DeathFX animations (with selective bones/skull/blast bursts on `#3/#8/#9/#10`), 7 working hazards, 10 playable puzzles, Android-first touch + 60 FPS target, NO story/cutscenes yet!**
2. **Do not create replacement games, duplicate controllers, or duplicate UI frameworks.** Use the existing UGUI (`SqueakOutAndroidHud` / `Assets/_Project/Scripts/UI/`), Input System, and URP 3D renderer (`Assets/Settings/SqueakOut_Renderer3D.asset`).
3. **Unity project safety.** Live Unity **6000.7.1f1** project. Follow Section 5 strictly.
4. **No new packages without explicit user approval.** Leave `Packages/manifest.json` untouched unless approved.
5. **No secrets, API keys or personal data in the repo.**
6. **Git LFS required.** `.gitattributes` tracks `*.fbx`, `*.obj`, `*.png`, `*.zip`, audio, etc. Ensure `git-lfs` is installed before running git operations that invoke clean/smudge filters.

---

## 4. Standard Workflow

1. Check `git status` — never overwrite or revert unrelated user changes.
2. Read the relevant sections of `LEVEL_DESIGN.md`, `prd.md`, `design_system.md`, and `Architecture.md`.
3. Implement the smallest complete slice directly in **`Level_Main.unity`** (via `ShowcaseGymBuilder.cs` / `AndroidUrpSetup.cs` / `ProjectValidator.cs` when modifying scene structure, prefabs, or Android URP config) and existing scripts under `Assets/_Project/Scripts/GameSystems/`, `Puzzles/`, `Core/`, `UI/`, `Data/`, or `Utilities/`.
4. Keep `ProjectSettings/EditorBuildSettings.asset` pointing to **`Assets/_Project/Scenes/Level_Main.unity`**.
5. Test (EditMode/PlayMode or manual Unity Editor play check) and state clearly what was and was not verified.
6. Update `tasks.md` (status + evidence log) and any affected docs + Change Log rows.
7. Summarize changes, file paths, verification, and next recommended task.

---

## 5. Unity Safety Rules

- **Never hand-edit Unity serialized YAML** (`.unity`, `.prefab`, `.asset`, `.mat`, `.meta`, `.inputactions`) unless tiny, deliberate, and reviewed. Prefer Editor scripts under `Assets/_Project/Scripts/Editor/` (`ShowcaseGymBuilder.cs`, `AndroidUrpSetup.cs`, `ProjectValidator.cs`).
- **Plain text/code files are safe to edit directly:** `.md`, `.cs`, `.asmdef`, `.py`, `.shader`, small `.json`.
- **Never move, rename, or delete assets outside the Unity Editor** without moving their matching `.meta` files (GUIDs break). Never fabricate or hand-edit `.meta` files.
- **Keep `Assets/Settings/` intact** (`UniversalRP.asset`, `Android_URP.asset`, `SqueakOut_Renderer3D.asset`, `InputSystem_Actions.inputactions` are referenced by GUID).
- **3D gameplay convention:** Use 3D physics (`CharacterController`, `BoxCollider`, `SphereCollider`, `Physics.SphereCast`/`Raycast`). Strip auto-imported colliders from visual-only FBX child meshes.
- **Shader convention:** Use URP 3D materials (`Universal Render Pipeline/Lit`), `HamsterEscape/Model2D` where appropriate, `HamsterEscape/BloodDecal2D` for decals, salvaged URP death-FX shaders in `Assets/Shaders/DeathFX/`, and single-pass transparent mobile VFX/highlight shaders in `Assets/Shaders/Effects/` (`Kittu_MeshHighlightURP`, `Kittu_VacuumVortexURP`, `Kittu_AirVentStreamURP`, `Kittu_WaterRippleURP`).
- **One Unity Editor at a time.** Never write inside `Library/`, `Temp/`, `Logs/`, `obj/`, or `UserSettings/`.

---

## 6. C# Coding Standards

- **Namespaces & folders:** `HamsterEscape.<Area>` matching `Assets/_Project/Scripts/<Area>/` (active gameplay in `HamsterEscape.GameSystems` and `HamsterEscape.Puzzles`). One public type per file; file name matches type. C# 9 compatible syntax.
- **Formatting:** 4 spaces, Allman braces, `[SerializeField] private _camelCase` fields, get-only public properties, sorted `using` directives.
- **Unity API:** Cache components in `Awake`, use `TryGetComponent`, avoid `Find*` in hot paths. Subscribe in `OnEnable`, unsubscribe in `OnDisable`.
- **Time:** Gameplay uses `Time.deltaTime`; UI/cutscene skips use `Time.unscaledDeltaTime`. Pause sets `Time.timeScale = 0`.
- **Numbers:** Prefer serialized `[SerializeField]` tuning fields over buried magic constants.

---

## 7. Definition of Done (DoD)

- [ ] All changes live inside the existing main 3D third-person game (`Assets/_Project/Scenes/Level_Main.unity`) — no separate scenes/games/packs created.
- [ ] Follows existing PRD/props/design pillars and C# conventions; no new warnings/errors.
- [ ] No `.meta`/GUID breakage, no unrelated file edits, no temp/debug leftovers.
- [ ] `EditorBuildSettings.asset` still points to `Assets/_Project/Scenes/Level_Main.unity`.
- [ ] `tasks.md` and any affected docs updated with Change Log entries.
- [ ] Concise user-facing summary lists files changed, verification performed, and next steps.

---

## 8. Git Rules

- Do **not** `git commit`, amend, rebase, reset, or push unless explicitly asked.
- Never revert pre-existing user modifications unless explicitly requested.
- Never commit `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `obj/`, builds, or generated solution files.

---

## 9. Change Log

| Date | Version | Change | By |
| --- | --- | --- | --- |
| 2026-12-24 | 1.0 | Baseline working agreement created. | Spec-driven bootstrap |
| 2026-12-28 | 2.0 | Aligned working agreement with 3D Third-Person Short Horror. | Agent |
| 2026-12-31 | 3.1 | Pivoted to Prefab-First Showcase Phase (`ShowcaseGymBuilder.cs`, 12 DeathFX prefabs, 7 Hazard prefabs, 10 Puzzle prefabs, Props/Textures museum in `Level_Main.unity`); removed story/cutscene scripts, act music, birthday props, and 315 duplicate materials. | Agent |
| 2026-12-31 | 3.2 | Visual/alignment overhaul + Android 60 FPS & touch overhaul: fixed stale v2/v3 doc drift (`ShowcaseGymBuilder.cs`, `AndroidUrpSetup.cs`, `ProjectValidator.cs`, `Android_URP.asset`, `Assets/Shaders/Effects/`), transparent mesh-shaped Fresnel highlighting (`MeshHighlightFX`), selective bones/skull/blast bursts on `#3/#8/#9/#10`, 12 DeathFX shader/animation fixes, 83 kept prop prefabs, upgraded textures, Landscape-only multi-touch controls, ASTC overrides, and `MobilePerformanceBootstrap`. | Agent |
| 2026-12-31 | 3.3 | Wave 5 swarm polish: 35 high-poly smooth FBXs (`120,708` tris, `wave5_coords_report.json`), 25 pow2 realistic PBR/VFX textures (`5.22 MB`, Bilinear `512×512` Pip), 25 layered SFX (`1.09 MB`, 6 new game-feel clips), 10 anti-aliased rounded UI sprites (`96.9 KB`), Trilight lighting + cool rim fill + radial contact shadows + capped ParticleSystem rigs, controller/push/death physics polish, `Android_URP` (`PerVertex`, `24m` shadows), and itch.io WebGL (`1280×720`, Brotli + Decompression Fallback). | Agent |
