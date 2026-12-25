# Hamster Escape — Product Requirements Document (PRD)

| Field | Value |
| --- | --- |
| Status | Baseline v1.1 — approved for implementation; user decisions Q1–Q7 recorded 2026-12-24 |
| Last updated | 2026-12-24 |
| Game | Hamster Escape |
| Engine | Unity 6000.6.0f1, Universal Render Pipeline 17.6, C# |
| Related docs | [design_system.md](design_system.md) · [Architecture.md](Architecture.md) · [agent.md](agent.md) · [tasks.md](tasks.md) |

> This PRD is the product source of truth. Any material change to scope, mechanics, levels or acceptance criteria must be reflected here in the same change set.

---

## 1. High Concept

**Hamster Escape** is a cozy, short 2.5D puzzle-platformer about a small hamster with very big teeth. Trapped in a pet-shop cardboard box, Kittu chews tunnels through boxes, shelves and barricades, solves physical cardboard-and-water puzzles, and escapes to a sunny garden.

- **Genre:** 2.5D side-view puzzle-platformer (2D gameplay plane, 3D low-poly diorama visuals, orthographic camera).
- **Playtime:** 15–20 minutes critical path; about 25 minutes for all 15 collectible seeds.
- **Tone:** Warm, playful, mischievous, almost entirely wordless. Low frustration, quick respawns, no combat.
- **Platform:** Windows x64 PC, Android and iOS (phones/tablets, **landscape only**). Keyboard/mouse and gamepad on Windows; on-screen touch controls via the Input System on mobile. 16:9 reference at 1920×1080, adaptive to 4:3–21:9 with safe-area UI.
- **One-sentence pitch:** *Chew your way out of the box, through the pet shop, and into the garden — one cardboard tunnel at a time.*

---

## 2. Goals and Non-Goals

### 2.1 Goals

1. Make **chewing cardboard to carve tunnels** feel tactile, readable and satisfying within the first 30 seconds.
2. Deliver a complete, polished, short story with a clear ending in **15–20 minutes** on a first playthrough.
3. Build five small levels that each introduce or combine one puzzle idea, never repeating the same solution twice.
4. Use a **2.5D diorama** presentation: 3D low-poly models lit and sorted inside the 2D renderer, with an orthographic side-view camera and 2D physics gameplay.
5. Keep the project small, robust and testable so one developer with AI assistance can finish it.
6. Ship on Windows, Android and iOS in landscape with keyboard/mouse, gamepad and touch controls, persistent save data, volume/display options and basic accessibility.

### 2.2 Non-Goals (explicitly out of MVP scope)

- Combat, enemies with AI/pathfinding, boss fights, health systems or damage numbers.
- Dialogue trees, voice acting, cutscene-heavy storytelling, localization (English only for MVP).
- Inventory, crafting, upgrade trees, currencies or shops.
- Procedural generation, in-game level editor, mod support, multiplayer, online services, leaderboards.
- Console/VR ports, portrait mobile mode, console certification, mid-level saving, cloud saves, Steam achievements/integration.
- Realistic PBR materials, 3D physics gameplay, real-time 3D shadows, or a perspective gameplay camera.

---

## 3. Target Audience

- **Primary:** Casual puzzle-platformer players (ages 10+) who enjoy short, charming indie games (for example *Untitled Goose Game* pacing, *A Short Hike* length, *Ori*-style tight platforming without the difficulty).
- **Session length:** 15–25 minutes in one or two sittings.
- **Skill floor:** Low. Platforming is forgiving; puzzles are about observation and experimentation, not execution. No fail state beyond a quick respawn.
- **Accessibility baseline:** Keyboard, gamepad or touch controls, volume sliders, fullscreen toggle (desktop), screen-shake toggle, closed captions for key audio cues, no color-only puzzle information, generous timing windows, safe-area-aware UI.

---

## 4. Story, Setting and Characters

### 4.1 Story (wordless, told through title cards and staging)

Kittu is the last hamster left in a pet shop. Every other animal has found a home. Tomorrow the shop will be cleaned out and Kittu's box will be thrown away with the recycling. Kittu does not intend to wait.

At night, Kittu wakes inside a shipping box, chews out, and travels through the shop's stockroom, back room, cleaning corner and shop floor. The cat sleeping by the front door is the final obstacle. Beyond the cat flap lies a garden full of sunflowers — and home.

**Opening title cards (3 stills, skippable):**

1. "Kittu had a box. It was a very nice box."
2. "In the morning, the box was going in the recycling."
3. "Kittu was hungry. And Kittu had a plan."

**Ending (in-engine tableau, ~15 seconds):** Kittu sits in a sunflower patch outside the shop, a small chewed cardboard box behind them. Text: *"Home wasn't inside the box."* Then credits and main menu.

### 4.2 Characters

| Character | Role | Description |
| --- | --- | --- |
| **Kittu** | Player | Small golden-orange hamster, cream belly, oversized ears, two prominent buck teeth. Brave, hungry, easily distracted by sunflower seeds. No spoken dialogue; squeaks and munching sounds only. |
| **Grabbing Hands** | Final obstacle (not an enemy AI) | Human hands reaching into the shop box area periodically; a telegraphed, timed hazard, nothing more. |

Naming note: "Kittu" is a working name and can be changed without architectural impact (see Section 14).

### 4.3 Setting

A cozy neighborhood pet shop at night and dawn: cardboard stockroom, wooden shelves, cleaning corner, front counter, then a bright garden. The world is built as a **low-poly cardboard diorama** on a side-view stage.

---

## 5. Design Pillars

1. **Chew is the verb.** Every puzzle should be solvable by chewing, pushing, timing or water — chewing is always the star.
2. **Readable at a glance.** Before a player is stuck, the scene should communicate "that looks chewy", "that tape is loose", "that cardboard looks wet and soft".
3. **Cozy, never cruel.** No lives, no fail screens, no punishment beyond a 0.9-second respawn. Puzzles tease, never trap.
4. **Small and complete.** Five levels, four verbs, one clean ending. Cut anything that delays the ending.
5. **Toy-box 2.5D.** 3D low-poly models and depth staging on a flat 2D play plane, so the game looks handcrafted while staying mechanically simple.

---

## 6. Core Gameplay

### 6.1 Core Loop

```
Explore → Notice obstacle → Choose tool (chew / push / tape / wheel / water / timing)
      → Act → Immediate tactile feedback → Path opens → Collect optional seed
      → Reach exit → Level complete → Next box to escape
```

### 6.2 Player Controls

Bindings live in `Assets/_Project/Input/HamsterControls.inputactions`.

| Action | Keyboard / Mouse | Gamepad | Touch (on-screen) | Notes |
| --- | --- | --- | --- | --- |
| Move | A / D or Left / Right | Left stick | Virtual stick | X-axis on the play plane. |
| Aim chew | W / A / S / D or arrow keys | Left stick | Virtual stick (dominant axis) | 4-directional; if no direction is held, aims in facing direction. |
| Jump | Space | South / A | Jump button | Variable height; cancel chewing. |
| Chew (hold) | J or Left Mouse Button | West / X | Hold Chew button | Rooted while chewing. Hold to bite. |
| Interact | E | North / Y | Interact button | Hop into an exercise wheel, advance cards, context actions. |
| Pause | Esc | Start | Pause button | Opens pause menu. |
| UI navigation | Arrows / WASD / Enter / Esc, mouse | D-pad / stick / face buttons | Tap / drag | Uses Unity UI Input System module. |

Input notes:

- Only the new Input System is enabled (`activeInputHandler: 1` is already set in the project). Touch is read through the Input System only — no legacy `Input` calls and no new packages.
- On-screen touch controls (virtual move/aim stick, Jump, hold-Chew, Interact, Pause) feed the same `Gameplay` actions through the Input System. They are multi-touch (stick + button simultaneously), appear only when the last used device is touch, and hide during modals, title cards and fades.
- On-screen prompts change labels/glyphs based on the last used device: keyboard/mouse, gamepad or touch.
- Mobile targets are **landscape only**; the Canvas scales with the screen and insets UI to `Screen.safeArea` (notches, rounded corners, gesture bars).
- Keyboard bindings can be changed later via Input System rebinding; rebinding UI is **stretch**, not MVP.

### 6.3 Player Movement and Feel

- **Plane lock:** X/Y gameplay, Z fixed at 0. All physics is 2D (`Rigidbody2D`).
- **Run speed:** 3.2 units/s (ground acceleration 28 u/s², deceleration 32 u/s², air control 18 u/s²).
- **Jump:** apex ≈ 1.4 units, gravity ≈ −24 u/s², variable jump cut, fall gravity ×1.25, max fall speed 14 u/s.
- **Forgiveness:** 0.10 s coyote time, 0.12 s jump buffer. No edge slipping due to friction (zero-friction material; movement is velocity-driven).
- **No double jump, no dash, no attack.** The moveset stays this small.
- **Facing:** visual model flips/rotates on Y to face movement direction; the facing direction persists while idle.

### 6.4 Chewing System

This is the signature mechanic. Cardboard is built on a **0.5 × 0.5 unit tile grid**.

**Chewing rules**

1. The player holds **Chew** and a direction (or nothing, to use facing direction). A 4-directional aim picks the tile slot directly adjacent to Kittu's snout/feet in front of the aim direction.
2. If a chewable target is in range and the player is **grounded**, Kittu roots in place (zero horizontal velocity) and bites it. Jump cancels chewing; releasing Chew pauses progress; moving without holding Chew cancels.
3. Chewing works **only while grounded** (standing on ground, a box, or the floor of a tunnel). Aim up to chew the ceiling while standing below it; aim down to chew the floor. This keeps physics predictable.
4. A **bite progress ring** appears at the bite point, and the target visibly dents/cracks before breaking. Full progress removes one tile (or peels one tape strip) and immediately disables its collider.
5. On release, chew progress decays in 0.25 s instead of resetting instantly (forgiving input). If the target becomes invalid, progress resets.

**Tile types**

| Type | Visual language | Chew time | Behaviour |
| --- | --- | --- | --- |
| **Normal** | Plain kraft cardboard slab | 0.65 s | Chews away. |
| **Wet** | Darker, sagging cardboard with drip particles | 0.20 s | Chews quickly. Created by water, not placed in most scenes. |
| **Taped** | Grey tape band across the tiles, one loose dog-eared corner | Blocked until peeled | Cannot be chewed. A `TapeStrip` protects a group of tiles. Chewing the loose corner for **0.90 s** peels the strip; all tiles under it become Normal. If the strip has no loose corner, it cannot be peeled directly — find another way (water). Water on a taped strip automatically peels it and turns its tiles Wet. |
| **Reinforced** | Wax-printed / metal-cornered / labeled "FRAGILE" panels with a padlock-style markup | Never | Permanent barrier. Must be bypassed. |

**Wet rules**

- Water only comes from specific puzzle objects (bottles, drips). There are no deep-water hazards.
- Water applies to a defined rectangular soak area. It converts Normal → Wet, Taped → Wet (peeling tape), leaves Reinforced unchanged.
- Wet tiles stay wet for the session (no drying timer).

**Grid constraints**

- Tile colliders are individual `BoxCollider2D`s, disabled on removal.
- A one-tile-high tunnel is 0.5 units tall. Kittu's collider is 0.34 × 0.38 units, leaving 0.12 units of clearance. Visual height (with ears) is ~0.6 units so Kittu overlaps the tunnel edges slightly for a snug, readable look.
- Tiles are static; they never fall by themselves. Falling boxes are separate `Rigidbody2D` objects whose supports are chewed away.

### 6.5 Other Interactions

| Verb | Object | Rules |
| --- | --- | --- |
| Push | Pushable box / crate | Walk into a dynamic `Rigidbody2D` box to push it. Boxes slide, stop against obstacles, and can be climbed. Boxes may be marked non-chewable (they are crates, not chewable grid tiles). Boxes that fall below a reset line return to their spawn point when the player respawns. |
| Peel | Tape strip | See 6.4. Loose corner is always visually distinct and marked with a small peeling-tab icon when in chew range. |
| Run | Exercise wheel | Walk up to a free wheel and press **Interact** to hop in. Hold left/right to spin it; Jump or Interact hops out. Charge builds from 0→100% in about 4 s. On full charge, the linked gate latches open permanently. Brief interruptions of up to 1 s do not reset the charge. |
| Soak | Water bottle | Some bottles sit in chewable cardboard cradles. Chewing the cradle drops/tips the bottle; water soaks its soak area, turning cardboard Wet and loosening tape. |
| Wait | Cat paw hazard | A telegraphed, fixed-cycle swipe. Purr/tail twitch + shadow + audio cue precede the swipe by ≥0.6 s; active swipe lasts ~0.35 s; full cycle ~2.6 s. Contact during the active window respawns Kittu at the last checkpoint. |

### 6.6 Fail, Respawn and Checkpoints

- **No health, lives or score.**
- Falling below a level's kill line or touching an active hazard triggers a respawn at the last touched checkpoint.
- Respawn: 0.35 s fade out → reposition player, zero velocity, reset input and camera → 0.35 s fade in. Total under 1 second. Time keeps counting (cosmetic), no penalty.
- **Puzzle state persists** through respawn. Pushable boxes that fell into a kill zone reset to their starting position. Level design must guarantee no permanent softlocks; an optional "Restart Checkpoint" in pause restarts from the current checkpoint (and returns all fallen boxes).
- Checkpoints are automatic triggers (soft glow + click), 1–3 per level.

### 6.7 Collectibles

- **Sunflower Seeds:** exactly **3 per level**, 15 total. Optional; no mechanical gate. Each is placed along a small optional detour that reuses the level's mechanic in a slightly different way. Maximum per level is saved and shown on level-select cards.
- Seed pickup: chime, brief sparkle burst, HUD counter updates `Seeds 1/3`.
- No other collectibles or currency.

### 6.8 Camera and World Scale

- **World scale:** 1 Unity unit = 1 meter. Cardboard tile = 0.5 units. Kittu visual height ≈ 0.6 units, collider 0.34 × 0.38 units.
- **Camera:** side-on orthographic camera on the X/Y plane, looking along +Z toward the action, placed at Z = −10. **Orthographic size = 3.6** (7.2 units tall, 12.8 units wide at 16:9). Damped follow with horizontal lookahead (~1.4 units) and room bounds defined by camera zones. Vertical follow is gentle so jumping does not jolt the camera.
- **Illusion:** 3D low-poly models sit on the play plane at Z≈0, with background diorama sets at Z = 5…25 and foreground props at Z = −1…−3. There are no visual 3D real-time shadows; soft blob shadows anchor every character and prop to the 2D plane.
- **Resolution:** reference 16:9 landscape; camera bounds clamp to the current aspect and UI adapts from 4:3 to 21:9 (including 19.5:9 phones) with safe-area insets. No pixel-perfect rendering requirement.

### 6.9 Game Flow and Saving

- **Flow:** Splash (1.0 s) → Main Menu → Intro title cards (first launch; skippable) → Level 1 → … → Level 5 → Ending → Credits → Main Menu.
- **Main Menu options:** Play / Continue, Level Select (unlocked levels, best seeds/times), Settings, Quit. Quit is hidden on Android/iOS (the OS owns app lifecycle) and disabled in WebGL builds if ever added.
- **Pause menu:** Resume, Restart Checkpoint, Settings, Main Menu.
- **Level Complete screen:** seeds collected (x/3), time, total seeds, Next Level / Finish button, Replay, Main Menu.
- **Save data:** persistent JSON in `Application.persistentDataPath`. Stores highest unlocked level, per-level completion/best seeds/best time, total seeds, settings and intro-seen flag. Auto-save on level completion and settings changes. No mid-level save; a level run starts fresh when loaded. Design each level to be completed in 3–5 minutes.
- **Settings:** Master / Music / SFX volume sliders, Fullscreen toggle (Windows only), Screen Shake toggle, Captions toggle (key audio cues), Reset Save (with confirm).
- **Mobile lifecycle:** leaving the app while a level is running auto-pauses (input and game time stop) and saves settings; returning resumes on the Pause menu. Mobile orientation is locked to landscape (left/right).

---

## 7. Level Plan

Five compact levels; each title is shown on a paper-style title card at level start.

| # | Scene / Title | New idea | Target time | Checkpoints | Seeds |
| --- | --- | --- | --- | --- | --- |
| 1 | `Level_01_TheBox` — **The Box** | Move, jump, 4-way chew, peel loose tape | 2–3 min | 1 | 3 |
| 2 | `Level_02_StockroomShuffle` — **Stockroom Shuffle** | Push boxes, drop boxes by chewing supports, reinforced barriers | 3–4 min | 2 | 3 |
| 3 | `Level_03_WheelOfFortune` — **Wheel of Fortune** | Exercise wheel charges and latches a gate | 3–4 min | 2 | 3 |
| 4 | `Level_04_LeakyBusiness` — **Leaky Business** | Water softens cardboard and loosens tape | 3–4 min | 2 | 3 |
| 5 | `Level_05_TheGreatEscape` — **The Great Escape** | Combine verbs + timed cat-paw hazard + ending | 4–5 min | 3 | 3 |

### 7.1 Level 1 — The Box (tutorial)

- **Setting:** Inside Kittu's shipping box, early dawn light, packing peanuts and shredded paper.
- **Critical path beats:**
  1. Wake-up beat; move prompt. Walk to the right wall, marked with a chew glyph. Prompt: "Hold [Chew] to chew".
  2. Chew through one normal wall tile, jump a small step.
  3. Aim up and chew through the box lid/upper panel; hop out onto the box flap.
  4. Final seam: taped strip with a clearly loose corner. Prompt: "Loose tape? Hold [Chew] on the corner". Peel, then chew through.
  5. Exit onto the stockroom floor. Level complete.
- **Seeds:** (1) on an inner ledge reachable by chewing a step and jumping; (2) tucked under the packing paper after chewing down through a floor tile; (3) behind an optional taped side pocket.
- **No hazards.** First checkpoint is at the top of the box (or auto at level start if simpler).

### 7.2 Level 2 — Stockroom Shuffle

- **Setting:** Tall cardboard shelves, stacked shipping boxes, stockroom floor with a gap to a lower loading area.
- **Critical path beats:**
  1. Push a light box to climb onto a shelf lip.
  2. Chew the cardboard support under a heavy box so it drops and becomes a step/ramp to the next ledge. (Box drop is deterministic, not a physics accident.)
  3. Find the loose tape corner on an upper seam by chewing a small foothold; peel and pass.
  4. A reinforced printed panel blocks the direct route; push a box and chew a route underneath the shelf instead.
  5. Drop to the loading area and reach the exit; first fall hazard (kill line) is visible with a soft "!" prompt.
- **Seeds:** (1) behind the first pushable box's optional side recess; (2) in a low tunnel under the shelf that requires carving down and up; (3) on top of the dropped box stack, reached by a second support cut.
- **Rules introduced:** Pushable boxes, deterministic falling boxes, reinforced tiles, kill line.

### 7.3 Level 3 — Wheel of Fortune

- **Setting:** Back room with a squeaky storage-bin door and an old exercise wheel wired to a roll-up gate.
- **Critical path beats:**
  1. Find the wheel, jammed by a cardboard wedge. Chew the wedge free.
  2. Enter the wheel (prompt: "Use the exercise wheel"), then hold left/right to run and charge it. HUD-free diegetic feedback: wheel spins faster, counterweights rise, lamp lights.
  3. Gate latches open. Exit the wheel and pass through the gate.
  4. A short final taped crawlspace leads to the exit.
- **Seeds:** (1) behind a taped vent in the wheel room; (2) in an alcove behind a small secondary wheel that must also be charged (prefab reuse); (3) on top of the gate housing, reached by pushing a box and jumping.
- **Rules introduced:** `ExerciseWheel`, jam target, `Gate` with latch.

### 7.4 Level 4 — Leaky Business

- **Setting:** Pet-shop cleaning corner; sink, mop bucket, shelves of bottles, wet-floor sign.
- **Critical path beats:**
  1. A tall taped barrier has **no loose corner** — direct peeling is impossible.
  2. Push a crate under a hanging water bottle held in a chewable cardboard cradle.
  3. Climb the crate, chew the cradle; the bottle tips and soaks the barrier. Tape auto-peels, cardboard turns Wet.
  4. Chew the softened barrier quickly and continue.
  5. A second, smaller soak puzzle: chew a trough support so water runs along a channel into a floor-level taped hatch; chew through.
  6. Reach the shop-floor door; exit.
- **Seeds:** (1) behind a dry taped side panel with a loose corner; (2) on top of the sink pipes, reached by stacking/pushing two crates; (3) in a side nook behind a second optional wet wall.
- **Rules introduced:** Wet cardboard, automatic tape peel by water, shallow decorative puddles (cosmetic only; no slowdown).

### 7.5 Level 5 — The Great Escape

- **Setting:** Starts in the back hallway, moves to the shop front (moonlit windows) and bursts into a bright sunflower garden for the ending.
- **Critical path beats:**
  1. Combine push + chew: push a crate to a vent, chew the taped vent cover, crawl through.
  2. Find and charge the shutter wheel; a support-chew drops a box that redirects water from a tipped mop bucket onto a stubborn taped stockroom shutter. Chew through the softened shutter. (This is the "final exam" puzzle; keep each step visible from the previous one, and keep checkpoints between sub-puzzles so failure never repeats a solved step.)
  3. Enter the shop front. The cat is asleep by the door. A periodic paw swipe crosses a 3-tile gap. Read the telegraph, cross during the safe window.
  4. Chew through the final cardboard cat-flap cover and step into the garden → ending trigger.
- **Seeds:** (1) optional wheel alcove early; (2) behind a reinforced bin reached by a box-stack drop; (3) above the cat's safe zone in a taped ceiling pocket (cross back during the next window).
- **Rules combined:** Everything, plus `CatPawHazard` and the ending sequence.
- **Checkpoints:** after vent, before the cat, after the cat.

### 7.6 Level Design Rules

1. Every new mechanic gets a safe, low-stakes introduction before it is combined with anything else.
2. Critical path must be readable without text after the first tutorial level; prompts only for new verbs.
3. Optional seeds must never require executing a mechanic before it is taught on the critical path in that level.
4. No irreversible softlocks: if a box can leave the playfield, provide a kill-line reset; if a one-way drop would lock the player out, either make it the level exit route or add a retry mechanism.
5. Levels are single-screen-wide at most times, with horizontal flow left-to-right. Max level width ~70 units.
6. Every puzzle solution must be discoverable from on-screen visual cues (loose tape corner, dripping bottle, wedge in wheel, chewing indentations).
7. On landscape phones, prompts and critical cues stay inside the safe area and are never covered by the touch controls; touch targets stay thumb-reachable and readable from 4:3 to 21:9.

---

## 8. Audio and Narrative

- **Music:** cozy acoustic palette (ukulele, marimba, glockenspiel, soft brushes, upright bass), one gentle loop per level mood, shorter main-menu theme, warm full ending theme. Music ducks slightly while pause is open.
- **SFX:** chewy, tactile and pitched for satisfaction — layered munch loop that rises in pitch, cardboard crack on tile break, crisp tape peel, box thud, wheel squeak, water glug, seed chime, cat purr/swipe, gate latch, checkpoint bell, UI clicks.
- **Voice:** none; Kittu's squeaks are short synthesized/recorded chirps. No spoken dialogue.
- **Captions:** optional closed captions for gameplay-critical cues (`[cat growls]`, `[bottle tips]`, `[wheel clicks into place]`, `[water splashes]`).

Detailed visual and audio direction lives in [design_system.md](design_system.md).

---

## 9. Technical Constraints and Dependencies

- Unity **6000.6.0f1** with URP **17.6**, Input System **1.20**, 2D physics, UGUI/TextMeshPro, Unity Test Framework **1.8**. **No additional packages** are required or planned for the baseline (Q7).
- Build targets: **Windows x64, Android and iOS**; mobile is **landscape-only** with touch controls and safe-area UI. See [Architecture.md](Architecture.md) ADR-005/ADR-009.
- Rendering approach: stay on the existing **URP 2D Renderer** using Unity 6's 3D-in-2D support (compatible Shader Graph materials with **Sort 3D As 2D**, `SortingGroup` with **Sort as 2D**, 2D Lights). This must be validated by a technical spike before mass content production (see [Architecture.md](Architecture.md), ADR-001).
- Delivered art baseline: static low-poly FBX models converted with **Blender 5.3.1** via [Tools/ModelPipeline/README.md](Tools/ModelPipeline/README.md) into `Assets/_Project/Art/` (Kittu, five cardboard boxes, four props). They have **no rigs or animation clips**, so procedural motion ships until optional clips arrive. Blender Principled materials must be remapped in Unity to URP 2D-compatible shared `MAT_*` materials.
- Gameplay physics is 2D; gameplay transforms are locked to the X/Y plane. Visual-only children may be offset in Z.
- Scripts are organized under `Assets/_Project/Scripts` with assembly definitions; all game-specific assets live under `Assets/_Project/`. Imported packs go in `Assets/ThirdParty/<PackName>/`; raw deliveries stay in `Assets/ThirdParty/Incoming/` and are never referenced by scenes.
- Authoritative technical details, class responsibilities and folder rules are in [Architecture.md](Architecture.md).

---

## 10. Assumptions and Open Questions

### Assumptions made for this baseline

- **A1.** Windows x64, Android and iOS (landscape-only on mobile) are the supported targets; keyboard/mouse, gamepad and touch are all first-class input paths; English only.
- **A2.** The playable hamster is named **Kittu** and the story is the pet-shop-to-garden escape described above.
- **A3.** The delivered art baseline is the Blender 5.3.1 converted **static** low-poly FBX set in `Assets/_Project/Art/` (Kittu, five cardboard boxes, four props) with no rigs or clips; the user supplies final art/audio and CC0/generated placeholders are acceptable meanwhile.
- **A4.** "Antigravity Helium max" is the user's coding model/tool; no engine or runtime dependency is implied.
- **A5.** The existing template assets (`Assets/Scenes/SampleScene.unity`, `Assets/Settings/*`, `Assets/Welcome/*`) remain in place until intentionally replaced in the Editor; do not delete them blindly.
- **A6.** No extra Unity packages will be added without asking the user (Q7 keeps the zero-new-packages baseline).
- **A7.** Prototype files created concurrently under `Assets/Scripts/`, `Assets/Resources/`, `Assets/Art/`, `Assets/Audio/`, `Assets/Tests/` and `Tools/ModelPipeline/` are **not** moved, deleted or renamed while the concurrent slice build runs; workspace layout reconciliation (Q8) waits for the user's go-ahead.

### Resolved decisions (user confirmed 2026-12-24)

| ID | Question | Decision |
| --- | --- | --- |
| Q1 | Required build targets? | **Windows x64 + Android + iOS**; mobile landscape-only, on-screen touch controls via Input System, safe-area Canvas scaling. |
| Q2 | Kittu + pet-shop-to-garden story + name? | **Approved** as the working direction. |
| Q3 | 5 levels / ~20 minutes? | **Approved**; build the Level 1 vertical slice first. |
| Q4 | Camera angle? | **Straight-on orthographic side view** (ortho size 3.6). |
| Q5 | Rigs and animation clips in supplied FBX? | Delivered models are **static low-poly meshes with no rigs/clips**. Procedural motion ships now; optional Animator hooks stay for later clips. |
| Q6 | Who supplies final art/audio? | **User supplies final art/audio**; CC0/generated placeholders are acceptable meanwhile and must be license-noted. |
| Q7 | Add extra packages? | **No** — keep the zero-new-packages baseline. |

No product open questions remain. Workspace layout reconciliation (Q8) is tracked in [tasks.md](tasks.md) and [Architecture.md](Architecture.md) Section 4.1.

---

## 11. Success Criteria and Acceptance

The MVP is complete when all of the following are true:

1. **End-to-end flow:** New Game → all 5 levels → ending → credits → main menu works without errors on Windows, Android and iOS builds.
2. **Playtime:** 5–7 first-time testers finish in **12–22 minutes** (median 15–20); no tester needs external hints to pass the first two levels.
3. **Puzzle clarity:** At least 4 of 5 testers solve each level's critical path without help; 3 of 5 collect at least one seed per level on first try.
4. **No softlocks:** No tester can reach an unrecoverable state; all dead ends recover via reset line or "Restart Checkpoint".
5. **Chewing feel:** Chew target is readable, holds are never dropped unintentionally, and a 1-tile tunnel is passable comfortably on first attempt.
6. **Persistence:** Completed levels, best seeds, settings and intro-seen flag survive an application restart on all platforms; corrupt/missing save loads safe defaults without a crash.
7. **Controls:** All five levels are completable with keyboard/mouse, with gamepad, and with on-screen touch controls on Android/iOS. Prompts switch between keyboard/mouse, gamepad and touch. Mobile stays landscape-locked; the virtual stick and Jump/Chew/Interact buttons work simultaneously (multi-touch).
8. **Performance:** 60 FPS at 1920×1080 on the reference Windows PC (mid-range integrated GPU or better); on supported Android/iOS test devices, 60 FPS target with a **30 FPS minimum floor** (device profiles recorded in T-603). Stable frame time and no GC spikes during chewing or respawn.
9. **Quality:** Unity Console shows no compile errors and no runtime exceptions during a full playthrough; all EditMode/PlayMode tests pass.
10. **Builds:** Clean-clone builds succeed from the same commit for **Windows x64, Android and iOS**; mobile builds are landscape-only; Windows build size target < 150 MB, mobile build sizes reported.
11. **Presentation:** UI, prompts and touch controls fit inside safe areas across 4:3, 16:9, 16:10, 19.5:9 and 21:9 landscape; touch controls never cover prompts, hazards or critical puzzle cues; no clipped text.
12. **Documentation:** PRD, design system, architecture, agent guide and task list match the shipped build.

---

## 12. Risks and Mitigations

| Risk | Likelihood | Impact | Mitigation |
| --- | --- | --- | --- |
| 3D-in-2D rendering/sorting behaves unexpectedly in URP 2D Renderer | Medium | High | Week-1 spike T-102 with one tile grid + delivered `SM_Hamster_Pip` (remapped materials) + shader + sorting; fallback to 3D Universal Renderer or unlit vertex-colored meshes while keeping 2D camera/physics. |
| Blender Principled FBX materials render magenta/invisible in URP 2D | High if skipped | High | Mandatory material remap to shared URP 2D-compatible `MAT_*` materials in T-102/T-503 via the [Tools/ModelPipeline/README.md](Tools/ModelPipeline/README.md) follow-up; validate every delivered FBX. |
| Mobile performance/thermals on low-end phones | Medium | High | Mobile budgets in Architecture Section 14; profile on physical Android/iOS devices in T-602/T-603; cap pixel lights/VFX, tune URP quality; no new packages needed. |
| Touch controls crowd the screen or fall under notches | Medium | Medium | Dedicated T-108/T-507 touch + safe-area work: thumb-zone layout, ≥120 px targets at 1080p, `SafeAreaFitter`, prompts clear of controls, 4:3–21:9 checks on device. |
| Mobile toolchain/signing blocks release builds (Android modules, Xcode) | Medium | Medium | Verify Unity Android/iOS modules and local signing early (T-604); keep signing secrets out of git; document exact build steps. |
| Chewing tunnels feel cramped or fiddly | Medium | High | 0.34×0.38 collider inside 0.5 tunnel, forgiving aim/decay, dedicated test T-203; tune cell size/collider after playtest. |
| Physics puzzles cause softlocks or flaky box drops | Medium | High | Deterministic drop scripts where needed; box reset lines; checkpoint restart; puzzle rules in PRD 7.6. |
| Scope creep (extra mechanics, enemies, levels) | High | High | Non-goals list, 4 verbs + 5 levels freeze; new ideas go to a "Post-MVP" list in tasks.md. |
| Final art/animation/audio assets arrive late or static-only | Medium | Medium | Delivered static low-poly FBX set + procedural animation are the working baseline; CC0/generated placeholders acceptable; final art/audio supplied by user and swapped behind prefab interfaces. |
| Cat hazard feels unfair | Low | Medium | ≥0.6 s telegraph, fixed 2.6 s cycle, generous safe window, checkpoint immediately before. |
| Save compatibility breaks during development | Medium | Low | Schema version field + migration/default fallback + tests. |

---

## 13. Post-MVP Ideas (parked, not planned)

- Additional pet-shop areas (bird cage, aquarium) with new chewable materials.
- Cosmetic hats or fur patterns for Kittu.
- Time-trial medals and speedrun timer.
- Full input rebinding UI, touch control customization, localization.
- Portrait-mode layouts or tablet-specific UI arrangements.
- Photo mode for the diorama.

---

## 14. Change Log

| Date | Version | Change | By |
| --- | --- | --- | --- |
| 2026-12-24 | 1.0 | Baseline PRD created: concept, 5-level plan, mechanics, scope, acceptance criteria, risks and open questions. | Spec-driven bootstrap |
| 2026-12-24 | 1.1 | Recorded user decisions Q1–Q7: Windows + Android/iOS landscape, touch controls/safe areas, Kittu story, 5-level shape, orthographic camera, static FBX/procedural motion, user-supplied final art/audio with placeholders allowed, zero new packages. Updated controls, settings, tech constraints, acceptance, risks and post-MVP; Q8 workspace hold noted in Architecture/tasks. | Docs update pass |
| 2026-12-25 | 1.2 | Replaced shop cat paw hazard with grabbing human hands per user direction. | Agent |
| 2026-12-25 | 2.0 | **Major pivot approved by user:** Removed legacy 2D/2.5D side-view setup and committed to **3D Third-Person Short Horror** (`Assets/_Project/Scripts/ThreeD/`, `Level_3D_Horror_Box.unity`). Tiny Kittu runs, jumps, hides under roofed cardboard tunnels, chews barriers to escape, and evades a towering stalking human hand in a dark pet-shop box. | Agent |
