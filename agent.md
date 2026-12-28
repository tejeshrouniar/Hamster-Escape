# agent.md — Working Agreement for Hamster Escape

| Field | Value |
| --- | --- |
| Status | Baseline v2.0 — 3D Third-Person Short Horror |
| Last updated | 2026-12-28 |
| Applies to | Every AI agent and human contributor |
| Related docs | [prd.md](prd.md) · [design_system.md](design_system.md) · [Architecture.md](Architecture.md) · [tasks.md](tasks.md) |

> Read this file first. The five constitution files are the project's long-term memory. Code that disagrees with them is a bug in one of the two — fix both in the same change.

---

## 1. Read Order and Source of Truth

1. **`agent.md`** (this file) — how to work, guardrails, Definition of Done.
2. **`prd.md`** — what the game is: 3D third-person short horror scope, mechanics, level beats, acceptance criteria.
3. **`design_system.md`** — how it looks, sounds, reads and feels; palette, HUD, 3D art/animation/audio rules.
4. **`Architecture.md`** — how it is built: ADRs (notably ADR-011), folders, assemblies, `HamsterEscape.ThreeD` components, testing.
5. **`tasks.md`** — the ordered backlog, status, and append-only evidence log.

**Conflict priority:** latest explicit user instruction → `prd.md` → `design_system.md` → `Architecture.md` → `tasks.md` → existing code.

---

## 2. Non-Negotiable Project Rules

1. **Stay focused: 3D third-person short horror.** Tiny Kittu, low over-the-shoulder perspective, dark cardboard fog, roofed hiding tunnels, chewing barriers, energy/snacks, wheel→gate, water bottle→wet wall, giant stalking human hand. No combat, weapons, crafting, multiplayer, or unrelated feature creep.
2. **Chewing + hiding + scale horror are the core.** Every new mechanic must strengthen tension, hiding, or chewing puzzles.
3. **Unity project safety.** Live Unity **6000.7.1f1** project. Follow Section 4 strictly.
4. **No new packages without explicit user approval.** Leave `Packages/manifest.json` untouched unless approved.
5. **No secrets, API keys or personal data in the repo.**
6. **Git LFS required.** `.gitattributes` tracks `*.fbx`, `*.obj`, `*.png`, `*.zip`, audio, etc. Ensure `git-lfs` is installed in the environment before running git operations that invoke clean/smudge filters.

---

## 3. Standard Workflow

1. Pick the next ready task from `tasks.md`.
2. Read the relevant sections of `prd.md`, `design_system.md`, and `Architecture.md`.
3. Check `git status` — never overwrite or revert unrelated user changes (e.g., `ProjectSettings/`, `Packages/`, `Assets/Settings/`).
4. Implement the smallest complete slice inside `Assets/_Project/Scripts/ThreeD/` (or shared `Core/`/`UI/`/`Data/`/`Utilities/`).
5. Test (EditMode/PlayMode or manual Editor play check) and state clearly what was and was not verified.
6. Update `tasks.md` (status + evidence log) and any affected constitution docs + Change Log rows.
7. Summarize changes, file paths, verification, and next recommended task.

---

## 4. Unity Safety Rules

- **Never hand-edit Unity serialized YAML** (`.unity`, `.prefab`, `.asset`, `.mat`, `.meta`, `.inputactions`) unless tiny, deliberate, and reviewed. Prefer Editor scripts under `Assets/_Project/Scripts/Editor/` (e.g. `Horror3DSceneBuilder.cs`).
- **Plain text/code files are safe to edit directly:** `.md`, `.cs`, `.asmdef`, `.py`, small `.json`.
- **Never move, rename, or delete assets outside the Unity Editor** (GUIDs break). Never fabricate or hand-edit `.meta` files.
- **Do not delete template or legacy folders** (`Assets/Scenes/SampleScene.unity`, `Assets/Settings/*`, `Assets/Welcome/*`, legacy `Assets/Scripts/`) without explicit user approval.
- **3D gameplay convention:** Use 3D physics (`CharacterController`, `BoxCollider`, `SphereCollider`, `Physics.SphereCast`/`Raycast`) inside `Assets/_Project/Scripts/ThreeD/`. Strip auto-imported 3D colliders from visual-only FBX child meshes.
- **Shader convention:** Use `HamsterEscape/Model2D` (`Assets/Shaders/HamsterModel2D.shader`, `ZWrite On`) for 3D meshes so depth sorting works cleanly.
- **One Unity Editor at a time.** Never write inside `Library/`, `Temp/`, `Logs/`, `obj/`, or `UserSettings/`.

---

## 5. C# Coding Standards

- **Namespaces & folders:** `HamsterEscape.<Area>` matching `Assets/_Project/Scripts/<Area>/` (active gameplay in `HamsterEscape.ThreeD`). One public type per file; file name matches type. C# 9 compatible syntax (no file-scoped namespaces or top-level statements).
- **Formatting:** 4 spaces, Allman braces, `[SerializeField] private _camelCase` fields, get-only public properties, sorted `using` directives.
- **Unity API:** Cache components in `Awake`, use `TryGetComponent`, avoid `Find*` in hot paths. Subscribe in `OnEnable`, unsubscribe in `OnDisable`.
- **Input:** Prefer `GameManager.Input` (`InputReader`). Any standalone fallback reads (`Keyboard.current` / `Mouse.current`) stay isolated in `ThreeD/` input entry points.
- **Time:** Gameplay uses `Time.deltaTime`; UI captions use `Time.unscaledDeltaTime`. Pause sets `Time.timeScale = 0`.
- **Numbers:** Prefer serialized `[SerializeField]` tuning fields over buried magic constants.

---

## 6. Definition of Done (DoD)

- [ ] Acceptance criteria in `tasks.md` met and evidenced (or clearly noted if Unity Editor wasn't available).
- [ ] Follows `Assets/_Project/Scripts/ThreeD/` folder/namespace and C# conventions; no new warnings/errors.
- [ ] No `.meta`/GUID breakage, no unrelated file edits, no temp/debug leftovers.
- [ ] `tasks.md` and any affected constitution docs updated with Change Log entries.
- [ ] Concise user-facing summary lists files changed, verification performed, and next steps.

---

## 7. Git Rules

- Do **not** `git commit`, amend, rebase, reset, or push unless explicitly asked.
- Never revert pre-existing user modifications.
- Never commit `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `obj/`, builds, or generated solution files.

---

## 8. Change Log

| Date | Version | Change | By |
| --- | --- | --- | --- |
| 2026-12-24 | 1.0 | Baseline working agreement created. | Spec-driven bootstrap |
| 2026-12-28 | 2.0 | Aligned working agreement with 3D Third-Person Short Horror (`HamsterEscape.ThreeD`, 3D physics, `HamsterEscape/Model2D`, Unity `6000.7.1f1`, Git LFS requirement). | Agent |
