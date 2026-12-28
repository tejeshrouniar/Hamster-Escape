# Hamster Escape — Product Requirements Document (PRD)

| Field | Value |
| --- | --- |
| Status | Baseline v2.0 — 3D Third-Person Short Horror (active vertical slice) |
| Last updated | 2026-12-28 |
| Game | Hamster Escape |
| Engine | Unity 6000.7.1f1, Universal Render Pipeline, C# |
| Related docs | [design_system.md](design_system.md) · [Architecture.md](Architecture.md) · [agent.md](agent.md) · [tasks.md](tasks.md) |

> This PRD is the product source of truth. Any material change to scope, mechanics, levels or acceptance criteria must be reflected here in the same change set.

---

## 1. High Concept

**Hamster Escape** is a short, atmospheric **3D third-person horror escape game** about a tiny hamster trying to survive inside a dark, towering pet-shop cardboard box. From a low over-the-shoulder perspective, Kittu sprints through shadowed corridors, ducks under roofed cardboard tunnels to hide, scavenges snacks for energy, chews through cardboard barriers, solves physical wheel-and-water puzzles, and evades a giant stalking human hand.

- **Genre:** 3D third-person short horror / puzzle-stealth escape.
- **Playtime:** Vertical slice first (`Level_3D_Horror_Box`, ~3–5 minutes); full game target 15–20 minutes across compact interconnected box/shop areas.
- **Tone:** Cozy-creepy, claustrophobic, tense but fair, almost wordless. Low frustration with fast lantern-checkpoint respawns and zero combat.
- **Platform:** Windows x64 PC primary; Android and iOS (landscape only) remain planned targets via safe-area UGUI and Input System touch controls.
- **One-sentence pitch:** *Hide in the cardboard dark, chew your way through the box, and escape the giant hand before it grabs you.*

---

## 2. Goals and Non-Goals

### 2.1 Goals

1. Deliver palpable **scale horror** — tiny Kittu viewed from a low 3D over-the-shoulder camera surrounded by towering cardboard walls, cage bars, dense fog, and an enormous stalking human hand.
2. Make **hiding under roofed tunnels**, **chewing barriers**, and **managing sprint/chew energy** work together in one cohesive loop.
3. Combine tactile environmental puzzles (**exercise wheel → roll-up gate**, **chew cradle → tip water bottle → soften sealed wall**) inside the 3D space.
4. Keep the game small, readable and testable with fast checkpoint respawns and no unfair instant-kills.
5. Maintain clean modular scripts under `Assets/_Project/Scripts/ThreeD/` driven by one-click Editor scene generation (`Horror3DSceneBuilder`).

### 2.2 Non-Goals (explicitly out of MVP scope)

- Combat, weapons, health bars, boss fights, damage numbers, or gore.
- Complex enemy pathfinding AI (the hand stalks/patrols overhead and checks vertical roof cover).
- Dialogue trees, voice acting, crafting, upgrade trees, shops, or currencies.
- Procedural generation, level editor, multiplayer, online services, leaderboards, or cloud saves.
- Extra third-party Unity packages beyond what is already in `Packages/manifest.json` without explicit user approval.

---

## 3. Target Audience

- **Primary:** Casual horror and indie puzzle-escape players who enjoy short, memorable scale-horror experiences (e.g., *Little Nightmares*-inspired tension in a warm/creepy toy-box setting, without gore or extreme difficulty).
- **Session length:** 5–20 minutes in one sitting.
- **Accessibility baseline:** Clear telegraphing (shadow + trembling + captions) before every hand slam, generous safe hiding zones, lantern checkpoints, captions toggle, screen-shake toggle, volume sliders, safe-area-aware UI.

---

## 4. Story, Setting and Characters

### 4.1 Story (wordless, told through staging and captions)

Kittu is the last hamster left in a closed pet shop at night. The cardboard box sits in near-darkness beneath towering rusted cage bars and towering box stacks. Somewhere above, a giant human hand periodically searches the open floor. Kittu must sneak between roofed cardboard shelters, chew through weak panels, scavenge fallen snacks to keep up energy, power open a heavy gate via an exercise wheel, soak a sealed barrier with a hanging water bottle, and reach the lit exit doorway.

### 4.2 Characters

| Character | Role | Description |
| --- | --- | --- |
| **Kittu** | Player | Tiny golden-orange hamster (`SM_Hamster_Pip.fbx`), upright third-person silhouette facing away from the camera, procedural waddle/sprint/nibble animation. |
| **Giant Human Hand** | Stalker hazard | Enormous low-poly human hand (`SM_HumanHand.fbx`) hovering above open clearings. Detects Kittu only when exposed (no roof overhead), telegraphs with a growing warning shadow and shaking fingers, slams down, holds, and retracts. |

### 4.3 Setting

A dark, foggy pet-shop cardboard enclosure (`Level_3D_Horror_Box.unity`) built at 1 Unity unit = 1 meter:
- **Starting Tunnel:** Safe roofed cardboard corridor with a chewable exit wall.
- **Open Danger Clearing:** Foggy arena stalked by the giant hand, bordered by towering cage bars (`SM_HorrorCageBar`), stacked boxes (`SM_CardboardBox_Stack_A/B`), hay sheaves, and a central arched hiding tunnel (`SM_CardboardTunnel`).
- **Wheel & Gate Wing:** Working ribbed exercise wheel (`SM_ExerciseWheel` + `_Stand`) wired to a heavy roll-up gate (`SM_PuzzleGate` / `Gate3D`).
- **Water Bottle & Sealed Wall:** Hanging bottle (`SM_WaterBottle`) held by a chewable cradle; chewing it tips the bottle and soaks the sealed wall so Kittu can chew straight through.
- **Exit:** Glowing exit doorway (`SM_ExitDoorway`) at the far end of the corridor.

---

## 5. Design Pillars

1. **Tiny vs. Towering.** Low camera, thick exponential fog, giant cage bars, and a looming hand create immediate dread from scale alone.
2. **Cover is safety.** If a roof sits directly above Kittu, the hand cannot see or grab them. Stepping into the open always carries tension.
3. **Chew is still the core verb.** Every major progression beat involves chewing through a barrier, cradle, or softened wall.
4. **Risk-reward energy.** Sprinting and chewing drain energy; eating fallen snacks (sunflower seeds, carrots, cucumber, grapes) refills energy and grants a temporary fast-chew boost.
5. **Fair horror.** Telegraphed slams (`1.05 s` telegraph, locks position at 65% so players can dodge), clear floor shadow, camera shake, and instant respawn at lantern checkpoints.

---

## 6. Core Gameplay

### 6.1 Core Loop

```text
Hide under tunnel → Peek at giant hand → Sprint to next cover / snack / puzzle
  → Chew barrier / spin wheel / tip water bottle → Unlock path → Reach lantern checkpoint
  → Collect optional seeds → Reach exit doorway
```

### 6.2 Player Controls

| Action | Keyboard / Mouse | Gamepad | Notes |
| --- | --- | --- | --- |
| Move | W / A / S / D or Arrow keys | Left stick | Camera-relative on the X/Z plane. |
| Look / Orbit | Mouse | Right stick (planned) | Locked cursor while playing; `Esc` unlocks cursor. |
| Sprint | Left / Right Shift (hold) | — (planned) | Drains energy; blocked when energy ≤ 8. |
| Jump | Space | South / A | Also exits the exercise wheel. |
| Chew (hold) | J or Left Mouse Button | West / X | Forward sphere-cast (`0.85 m` reach). Roots Kittu while biting. |
| Interact | E | North / Y | Enter / exit the exercise wheel. |
| Unlock Cursor / Pause | Esc | Start | `Hamster3DCamera` releases cursor lock; Pause menu integration planned. |

Input architecture notes:
- `Hamster3DController` and `Hamster3DChewer` read from `GameManager.Input` (`InputReader`) with a direct `Keyboard.current` / `Mouse.current` fallback so the scene is playable standalone in Editor Play Mode.
- On-screen touch controls (`Assets/_Project/Scripts/UI/TouchControlsView.cs`) exist for future mobile parity and need wiring into `Hamster3DController` during the mobile pass.

### 6.3 Player Movement and Feel (`Hamster3DController`)

- **Physics:** Unity 3D `CharacterController` (`height = 0.48`, `radius = 0.22`, `center = (0, 0.24, 0)`, `stepOffset = 0.22`).
- **Walk speed:** `2.8 m/s`. **Sprint speed:** `4.4 m/s`.
- **Turn speed:** `12` (slerp toward camera-relative move direction).
- **Jump height:** `1.05 m`, gravity `18 m/s²`.
- **Procedural animation:** Idle gentle bob, walk/sprint hop + side waddle tilt, forward nibble bob while rooted/chewing.

### 6.4 Camera (`Hamster3DCamera`)

- **Perspective:** Low over-the-shoulder 3D perspective camera (`FOV 62°`, `nearClipPlane 0.08`).
- **Orbit & Follow:** Distance `2.65 m`, height offset `0.72 m`, look-at height `0.28 m`, pitch clamped `[-18°, 42°]`, smooth follow `14`.
- **Anti-clip:** Sphere-cast (`radius 0.14`) pulls camera forward when near cardboard walls.
- **Impact shake:** `AddShake(intensity, duration)` triggered by hand slams (`0.28, 0.35 s`) and subtle wheel spin rumble.

### 6.5 Chewing System (`Hamster3DChewer` + `CardboardWall3D`)

- Forward `Physics.SphereCast` (`radius 0.28`, `reach 0.85`) detects a `CardboardWall3D` in front of Kittu.
- Holding Chew while grounded roots Kittu and advances progress (`Time.deltaTime * chewSpeedMultiplier / chewDuration`).
- Releasing Chew decays progress (`2.5/s`).
- Visual feedback: wall shakes (`sin` jitter) and shrinks slightly down to `0.84×` before disappearing when broken.
- **Normal wall:** `0.75 s` chew duration (`ChewWall_1`).
- **Bottle cradle:** `0.55 s` chew duration; breaking it tips the hanging bottle.
- **Sealed / unchewable wall:** Cannot be chewed (`"Too tough to chew..."` caption) until soaked by `WaterBottle3D`, which converts it to chewable (`0.28 s`) with wet material.

### 6.6 Energy & Snacks (`HamsterNeeds3D`)

| Parameter | Value |
| --- | --- |
| Max energy | `100` |
| Passive drain | `0.6 / s` |
| Sprint drain | `9.0 / s` (sprint disabled at `≤ 8`) |
| Chew drain | `6.0 / s` |
| Chew speed multiplier | `1.75×` when boosted, `0.55×` when energy `< 15`, else `1.0×` |

| Collectible (`HorrorObjective3D`) | Effect |
| --- | --- |
| **Sunflower Seed** (`Kind.Seed`, 3 per level) | `+1` seed counter, `+25` energy, `3.0 s` fast-chew boost |
| **Snacks** (`Kind.Snack` — Carrot, Cucumber, Grapes) | `+42` energy (default), `5.0 s` fast-chew boost |
| **Lantern Checkpoint** (`Kind.Checkpoint`) | Updates respawn position (`"Safe lantern reached."`) |
| **Exit Doorway** (`Kind.Exit`) | Displays `"YOU ESCAPED THE BOX!"` banner |

### 6.7 Puzzles and Hazard

- **Giant Human Hand (`HorrorHandStalker3D`):**
  - States: `Patrol` → `Telegraph` → `Slam` → `Hold` → `Retract`.
  - Exposure check: vertical raycast upward (`2.2 m`) from Kittu (`+0.35 m`). **Any collider overhead hides Kittu safely.**
  - Detect radius: `6.5 m` from patrol center (XZ plane).
  - Telegraph: `1.05 s` (tracks player during first 65%, then locks XZ position so player can dodge; growing floor shadow + shaking hand + caption `"[the giant hand hears you...]"`).
  - Slam: `0.16 s` cubic ease-in drop to `y = 0.95`; camera shake; grab radius `1.15 m` (respawns Kittu at last checkpoint if caught).
  - Hold: `0.65 s`; Retract: `1.1 s`.
- **Exercise Wheel & Gate (`Wheel3D` + `Gate3D`):**
  - Press `E` within `1.65 m` to mount inside the open ribbed drum; hold `W`/`A`/`D` (or arrows) to spin.
  - Reaching `100%` charge (`3.2 s` of running) permanently opens `Gate3D` (`+2.2 m` upward over `1.1 s`) and dismounts Kittu.
  - Letting go slowly decays charge (`0.12 / s`). Press `E` or `Space` to exit early.
- **Hanging Water Bottle (`WaterBottle3D`):**
  - Chewing `BottleCradle_ChewMe` triggers the bottle to tip (`68°`), splashing the sealed wall and turning it into a fast-chew wet barrier (`0.28 s`).

---

## 7. Current Level (`Level_3D_Horror_Box.unity`)

Built via **Hamster Escape → Build 3D Horror Prototype (Third-Person)** (`Horror3DSceneBuilder.cs`).

- Corridor bounds: `14 m` wide (`x = -7..7`), `28 m` long (`z = -3..25`).
- Atmosphere: exponential-squared fog (`#0F0D12`, density `0.055`), soft global light (`intensity 0.72`).
- Beats:
  1. Wake inside the safe roofed starting tunnel (`Checkpoint_Start`, `Seed_1`).
  2. Chew through `ChewWall_1` to enter the open clearing stalked by `GiantHorrorHand`.
  3. Duck under the arched hiding tunnel (`Checkpoint_Hide`) while dodging hand slams; grab `Snack_Carrot`, `Snack_Cucumber`, `Snack_Grapes`, `Seed_2`, `Seed_3`.
  4. Mount `WorkingWheel3D`, spin to 100% to lift `PowerGate`.
  5. Chew `BottleCradle_ChewMe` to tip `WaterBottle3D` onto `SealedWetWall`, then chew through the soaked wall.
  6. Enter `ExitDoorway` at `z = 22.0`.

Future expansion levels (Stockroom, Cleaning Corner, Shop Front → Garden) will be scoped after the `Level_3D_Horror_Box` vertical slice is playtested and audio/VFX/lighting are polished.

---

## 8. Audio and Narrative

- **Mood:** Tense, minimal ambient pet-shop darkscape with sharp tactile foley (chewing crunch, tiny paws, wheel squeak, water splash, heavy gate grind, giant hand swoosh/slam).
- **Captions:** Driven by `GameManager.NotifyCaption(text)` and displayed by `Horror3DHud` (`"[the giant hand hears you...]"`, `"[SLAM!]"`, `"[crunch!]"`, `"[the heavy gate grinds open!]"`, `"[water splashes onto the sealed wall!]"`).
- **Voice:** None (wordless hamster squeaks/foley when audio clips are added).

---

## 9. Technical Constraints

- Unity **6000.7.1f1** with URP, Input System, UGUI/TextMeshPro, Unity Test Framework.
- **No additional packages** without explicit user approval.
- Gameplay uses **3D physics** (`CharacterController`, `BoxCollider`, `SphereCollider`, `Physics.SphereCast`/`Raycast`) inside `Assets/_Project/Scripts/ThreeD/`.
- Rendering uses `HamsterEscape/Model2D` (`ZWrite On`, baked moody facet shading) for 3D meshes and URP `Light2D` global lighting (3D lighting/shadow pass can be evaluated if desired, see ADR-011).
- All 3D models are static low-poly FBXs produced by the Blender 5.3.1 pipeline in `Tools/ModelPipeline/`; procedural motion animates Kittu and props.
- Git LFS is required (`.gitattributes` tracks `*.fbx`, `*.obj`, `*.png`, `*.zip`, audio, etc.).

---

## 10. Success Criteria (Vertical Slice)

1. `Level_3D_Horror_Box.unity` builds cleanly from `Horror3DSceneBuilder` with zero compile errors and zero runtime exceptions.
2. Kittu moves smoothly with camera-relative WASD, sprint, jump, and anti-clip mouse orbit camera.
3. Standing under a roofed tunnel prevents the giant hand from detecting/slamming Kittu; standing in the open triggers telegraph → slam → shake → respawn if caught.
4. Chewable walls shake, shrink, and open cleanly; sealed wall blocks chewing until soaked by `WaterBottle3D`.
5. `Wheel3D` mounts/dismounts cleanly and opens `Gate3D` at 100% charge.
6. Energy drains on sprint/chew, refills with snacks/seeds, and HUD reflects seeds, energy, chew progress, wheel charge, captions, and escape banner.
7. All five constitution docs match the actual 3D third-person horror implementation.

---

## 11. Post-MVP Ideas

- Additional 3D horror chapters (Stockroom Shelves, Cleaning Corner, Shop Front → Garden ending).
- Diegetic audio: spatialized hand slam rumble, crunch foley, wheel squeak, low ambient pet-shop hum.
- Full Pause / Settings / Main Menu loop integrated into `Level_3D_Horror_Box`.
- Mobile landscape touch controls wired directly to `Hamster3DController` / `Hamster3DChewer`.
- Real-time 3D shadow/flashlight lighting pass (if URP 3D renderer migration is approved).

---

## 12. Change Log

| Date | Version | Change | By |
| --- | --- | --- | --- |
| 2026-12-24 | 1.0 | Baseline PRD created (2.5D side-view puzzle-platformer). | Spec-driven bootstrap |
| 2026-12-24 | 1.1 | Recorded user decisions Q1–Q7. | Docs update pass |
| 2026-12-25 | 1.2 | Replaced shop cat paw hazard with grabbing human hands. | Agent |
| 2026-12-25 | 2.0 | Major pivot approved: 3D Third-Person Short Horror (`Assets/_Project/Scripts/ThreeD/`, `Level_3D_Horror_Box.unity`). | Agent |
| 2026-12-28 | 2.1 | Rewrote full PRD body to match the 3D third-person horror codebase (`Hamster3D*`, `HorrorHandStalker3D`, `HamsterNeeds3D`, `Wheel3D`, `Gate3D`, `WaterBottle3D`, Unity `6000.7.1f1`). | Agent |
