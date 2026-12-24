# Hamster Escape — Design System

| Field | Value |
| --- | --- |
| Status | Baseline v1.1 — user scope and asset decisions incorporated |
| Last updated | 2026-12-24 |
| Scope | Visual identity, UI/UX, 2.5D art direction, animation, VFX, audio and content style |
| Related docs | [prd.md](prd.md) · [Architecture.md](Architecture.md) · [agent.md](agent.md) · [tasks.md](tasks.md) |

> This file is the single source of truth for how **Hamster Escape** looks, sounds and feels, and for the tokens/components used to build it. When a visual or UX decision changes, update this file in the same change set.

---

## 1. Design Principles

1. **Kraft-paper cozy diorama.** Cardboard, cream paper, warm lamps, soft rounded shapes and toy-like proportions. Nothing harsh, glossy or hyper-real.
2. **Readable first, pretty second.** The player must be able to tell at a glance what is chewable, taped, wet, reinforced, dangerous or interactive — before any prompt appears.
3. **Chunky and tactile.** Thick outlines on UI, squash-and-stretch on Kittu, crumbs and tape curls on interactions, satisfying weight on buttons.
4. **Warm stage, cool background.** Warm kraft/amber foreground; cool sky/blue-green background and shadows for depth. Sunflower yellow is reserved for reward and focus.
5. **Quiet interface.** HUD is almost invisible until needed. Story is shown, not explained. Prompts use fewer than eight words.
6. **Accessible by default.** Contrast-checked text, shape cues in addition to color, readable type, keyboard/gamepad focus with touch parity, safe-area-aware layouts, motion that can be reduced (screen shake off).

---

## 2. Brand and Title Treatment

- **Title:** "Hamster Escape" set in Fredoka Bold, cream (#FFF6E5) with a cocoa (#2E2118) drop shadow/extrude, sitting on a slightly tilted kraft cardboard label. A small sunflower seed replaces the dot if a decorative mark is needed.
- **Tagline (optional marketing):** *Small paws. Big appetite. One very chewy way out.*
- **Logo files:** `Assets/_Project/Art/UI/Sprites/Logo_Title.png` (and `Logo_Title@2x.png`), plus `AppIcon_512.png` later.
- **Mascot mark:** Kittu's head peeking over a chewed cardboard edge — used on the app icon, main menu scene, level-complete stamp and loading fade.
- **Tone of voice:** Warm, lightly mischievous, concise. Sentence case for buttons and prompts. No memes, no sarcasm at the player, no exclamation-mark spam. Prompts are authored with device-neutral tokens, e.g. "Hold {Chew} to chew" (never hardcoded key labels).

---

## 3. Color System

### 3.1 Primitive palette

| Token | Hex | Notes |
| --- | --- | --- |
| `kraft-50` | `#F7E7CE` | Light paper highlight |
| `kraft-300` | `#DDB27A` | Cardboard highlight facet |
| `kraft-500` | `#C98B4B` | Primary cardboard |
| `kraft-700` | `#8C5A2B` | Cardboard shadow side |
| `kraft-900` | `#5A3A1E` | Deep cardboard / dark wood |
| `cocoa-900` | `#2E2118` | Ink, outlines, primary text on light |
| `cocoa-700` | `#4B3728` | Secondary text on light, dark panels |
| `cream-50` | `#FFF6E5` | Primary light surface / text on dark |
| `cream-100` | `#F4E3C7` | Secondary light surface |
| `sunflower-300` | `#FFD766` | Accent highlight, hover |
| `sunflower-400` | `#F6C445` | Primary action, seeds, focus reward |
| `sunflower-600` | `#C8931A` | Sunflower shadow/edge |
| `carrot-500` | `#E8893A` | Kittu's fur, playful accent |
| `carrot-600` | `#C56E25` | Kittu shadow / accent pressed |
| `leaf-400` | `#7DB25E` | Garden foliage highlight |
| `leaf-600` | `#4E7D3F` | Success, foliage shadow |
| `sky-300` | `#A9DCE3` | Background sky, cool highlight |
| `sky-500` | `#5FB6C6` | Cool accent |
| `water-700` | `#2F6F89` | Water dark / focus ring inner |
| `water-500` | `#3F88A6` | Water mid |
| `water-200` | `#BFE3EC` | Water highlight, puddle |
| `berry-600` | `#C9473F` | Danger, error, cat accent |
| `berry-800` | `#96312C` | Danger pressed / dark edge |
| `tape-300` | `#C9CED1` | Packing tape light |
| `tape-500` | `#9AA3A8` | Packing tape base |
| `tape-700` | `#6D767C` | Tape shadow |
| `metal-500` | `#7B848D` | Rivets / reinforced corners |
| `metal-700` | `#545B63` | Reinforced panel shadow |
| `white` | `#FFFFFF` | Pure light surfaces, rare |

### 3.2 Semantic color tokens

| Semantic token | Value | Usage |
| --- | --- | --- |
| `surface.canvas` | `cream-50` | Menu backgrounds, card base |
| `surface.card` | `cream-50` with `cocoa-900` 3 px border | Panels, cards, dialogs |
| `surface.sunken` | `cream-100` | Input fields, slider tracks, inset rows |
| `surface.ink` | `cocoa-900` | Text on light, outline, icon detail |
| `text.primary` | `cocoa-900` on light / `cream-50` on dark | Body and headings |
| `text.secondary` | `cocoa-700` on light / `cream-100` (80%) on dark | Helper text, captions |
| `text.disabled` | `cocoa-700` at 45% | Locked levels, disabled buttons |
| `action.primary.bg` | `sunflower-400` | Main CTA (Play, Next level) |
| `action.primary.hover` | `sunflower-300` | Hover / selected |
| `action.primary.pressed` | `sunflower-600` | Pressed |
| `action.primary.text` | `cocoa-900` | Text/icon on primary |
| `action.secondary.bg` | `cream-50` | Secondary buttons |
| `action.secondary.border` | `cocoa-900` | 3 px outline |
| `action.focus` | `#1E6E86` 4 px outer ring + 2 px `cream-50` inner gap | Gamepad/keyboard focus; visible on both light and dark |
| `status.success` | `leaf-600` (icons) / `leaf-600` fill with `cream-50` text | Completion, positive feedback |
| `status.danger` | `berry-600` with `white` text | Destructive actions, hazards |
| `overlay.dim` | `cocoa-900` at 65% | Pause / modal scrim |
| `shadow.chunky` | `cocoa-900` at 22% | Offset UI shadow (0, 6, 0, 0) |

### 3.3 Gameplay readability palette

| Element | Colors | Shape / motion cue (never color alone) |
| --- | --- | --- |
| Kittu | `carrot-500` fur, `cream-50` belly/muzzle, `cocoa-900` eyes/nose, `sunflower-300` inner ear | Big-eared silhouette, buck teeth |
| Normal cardboard | `kraft-500` face, `kraft-300` top highlight, `kraft-700` side faces | Plain slab with corrugation edges |
| Wet cardboard | `#7B5638` body, `water-500`/`water-200` damp edges | Darker, drooping corners, hanging drip particles, occasional ripple |
| Tape strip | `tape-300`/`tape-500` band, `tape-700` edge | Cross-hatched strip; loose corner is a curled `cream-50` dog-ear with a moving `sunflower-400` tab prompt when in range |
| Reinforced cardboard | `#6E5B4A` body + `metal-700` corner caps, `sunflower-400`/`cocoa-900` hazard stripe | Metal corners, padlock glyph, "FRAGILE" print |
| Chew target highlight | `sunflower-400` outline + bite progress ring | Growing bite dent/crack decals; progress ring fills clockwise |
| Pushable box | `kraft-500` with `cream-50` shipping label and `cocoa-900` arrows, no corrugation grid | Labels/handles; distinct from chewable wall tiles |
| Sunflower seed | `sunflower-400` body, `cocoa-900` stripes, `cream-50` glint | Slow hover/bob + sparkle; never just a yellow dot |
| Checkpoint | `sky-500` lantern with `sunflower-300` glow | Lit/unlit clearly different |
| Hazard (cat paw) | `cat orange #D98B4A`, `berry-600` claw warning flash, grow shadow | Paw shadow + audio + growl caption ≥0.6 s before swipe |
| Water | `water-500`/`water-200` with `cream-50` highlights | Droplets, ripples, wet sheen |
| Gate | `metal-500` frame, `sunflower-400`/`cocoa-900` hazard stripes, `leaf-600` latch lamp | Roll-up slats; lamp turns green + click when latched |

### 3.4 Contrast checks (WCAG 2.1 pairs)

| Foreground / background | Ratio | Result |
| --- | --- | --- |
| `cocoa-900` on `cream-50` | 14.53:1 | AAA normal text |
| `cocoa-900` on `sunflower-400` | 9.58:1 | AAA normal text |
| `cocoa-900` on `carrot-500` | 5.99:1 | AA normal text |
| `cocoa-900` on `sky-300` | 10.42:1 | AAA |
| `cocoa-900` on `kraft-500` | 5.40:1 | AA |
| `cream-50` on `cocoa-900` | 14.53:1 | AAA |
| `cream-50` on `leaf-600` | 4.52:1 | AA (large text/preferred for labels; keep bold) |
| `white` on `berry-600` | 4.71:1 | AA normal text |
| `cream-50` on `water-700` | 5.21:1 | AA — use for water chips |

**Rule:** body text uses only approved pairs above. Never put `cream-50` text on `sunflower-400`, `carrot-500` or `kraft-500` (all fail). If a new pair is introduced, add it to this table with its computed ratio.

### 3.5 Lighting and mood per level

| Level | Global light | Accent lights | Mood |
| --- | --- | --- | --- |
| Menu | Warm cream `#FFF1D6`, 0.9 | Sunflower lamp behind logo | Inviting, safe |
| 1 — The Box | Warm amber 0.85 | Single desk-lamp point light, soft rim | Dawn inside a cozy box |
| 2 — Stockroom | Amber 0.8 + cool `#8FC7D8` fill 0.25 | High shelf lamp, window shafts | Dusty, tall, curious |
| 3 — Wheel Room | Cool teal `#B9E0E6` 0.75 | Sunflower spotlight over wheel; gate latch green | Focused, mechanical |
| 4 — Cleaning Corner | Aqua `#CDE9EC` 0.8 + warm highlights | Under-shelf warm strip, wet glints | Damp, sparkling, calm |
| 5 — Shop Front → Garden | Shop: amber/indigo night 0.75 → Garden: bright `#FFF3D2` 1.0 | Cat bed lamp, then full sun + sky | Cozy night into joyful dawn |

No scene uses pure black (`#000000`) or pure white for large areas; deepest darks are `cocoa-900`/`#1B1410`.

---

## 4. Typography

| Role | Font | Weight | Reference size (1080p) | Usage |
| --- | --- | --- | --- | --- |
| Display | Fredoka | Bold 700 | 72 px | Logo, ending title |
| H1 | Fredoka | SemiBold 600 | 56 px | Main menu section, level-complete headline |
| H2 | Fredoka | SemiBold 600 | 40 px | Screen titles, pause title |
| H3 | Fredoka | SemiBold 600 | 30 px | Card headings, level names |
| Title card | Fredoka | SemiBold 600 | 48 px | Level intro banner |
| Body large | Nunito | SemiBold 600 | 26 px | Menu descriptions, settings labels |
| Body | Nunito | Regular 400 / SemiBold 600 | 22 px | Standard copy and buttons |
| Label | Nunito | Bold 700 | 20 px | HUD tags, chips, small buttons |
| Caption | Nunito | SemiBold 600 | 18 px | Helper text, captions, credits (minimum 16 px for legal/fine print) |
| Button | Fredoka | SemiBold 600 | 26 px (primary) / 22 px (secondary) | All buttons |

- **Licensing:** Fredoka and Nunito are SIL Open Font License fonts. Add license files under `Assets/ThirdParty/Fonts/` when fonts are imported. Until then use TextMeshPro's default LiberationSans SDF as a placeholder without changing layout.
- **Text settings:** TextMeshPro, sharp/clean anti-aliasing, line height 1.15 for headings and 1.35 for body. Avoid all caps except tiny tags (`SEEDS`, `PAUSED`), never for sentences.
- **Line length:** 45–70 characters for body copy.
- **Canvas scaling:** Reference resolution 1920×1080 **landscape**, Canvas Scaler "Scale With Screen Size", match 0.5. Safe margins: 64 px left/right, 48 px top/bottom at 16:9. Every screen and overlay root uses `SafeAreaFitter` (`Screen.safeArea`) so HUD, prompts, modals and touch controls clear notches, rounded corners and gesture bars. Validate layouts at 4:3, 16:9, 16:10, 19.5:9 (phone) and 21:9. Never place text over busy art without a cream card or dark scrim behind it.

---

## 5. Spacing, Shape, Elevation and Motion

### 5.1 Spacing scale (4 px base)

`4, 8, 12, 16, 24, 32, 48, 64, 96` px at 1080p. Component padding: button 32×14 px (pill), card 32 px, modal 40 px, HUD chip 16×10 px. Stack gap: 12 px between related controls, 24 px between groups, 48 px between screen sections.

### 5.2 Shape

| Token | Value | Usage |
| --- | --- | --- |
| `radius.sm` | 12 px | Chips, key glyphs, small icon backplates |
| `radius.md` | 20 px | Cards, input rows, level cards |
| `radius.lg` | 28 px | Modals, pause panel |
| `radius.pill` | height / 2 | Buttons, prompt bubble, HUD pills |
| `stroke.ink` | 3 px `cocoa-900` | Cards, buttons, panels |
| `stroke.subtle` | 2 px `cocoa-900` at 20% | Inner dividers, table lines |

Chunky offset shadow: `0 6px 0 0 rgba(46,33,24,0.22)` on cards and buttons. On press, translate down 4 px and reduce shadow to `0 2px 0 0`. Do not use soft blur-heavy drop shadows in UI.

### 5.3 Motion tokens

| Token | Duration | Easing | Usage |
| --- | --- | --- | --- |
| `motion.instant` | 80 ms | linear | Button press offset, toggle knob |
| `motion.quick` | 140 ms | OutCubic | Hover, focus, icon pop |
| `motion.standard` | 220 ms | OutCubic | Panels, prompts, title card slide |
| `motion.emphasized` | 380 ms | OutBack (overshoot ≤ 1.12) | Seed pickup, level-complete stamp |
| `motion.fade` | 350 ms each way | SmoothStep | Scene transitions |
| `motion.titlecard` | 1800 ms hold | OutCubic in / InCubic out | Level intro card |

- **Camera:** SmoothDamp for X lookahead (~0.18 s), slower Y (~0.28 s), bounds clamp. Screen shake amplitude ≤ 0.08 world units, ≤ 0.18 s, disabled by Settings or during fades.
- **Reduced motion:** Screen-shake toggle disables all camera shake; no essential information is carried by motion alone; parallax stays within the bounded factors in Section 6.6, and the camera always keeps the player on screen.
- **Respecting pause:** All gameplay tweens stop when `Time.timeScale = 0`; UI uses unscaled time.

### 5.4 Elevation order (UI)

Canvas sorting: `Background` (diorama) → `HUD` (lowest canvas layer above world) → `TouchControls` → `TitleCard` → `Pause/Settings` → `Fade` → `System/Error`. One Canvas per layer or one Canvas with ordered child canvases; UI is screen-space overlay (not lit by 2D lights). `TouchControls` sits above HUD but below modals/title/fade and is hidden whenever gameplay input is disabled, during title cards, fades and all modals.

---

## 6. Art Direction: The 2.5D Cardboard Diorama

### 6.1 Rendering model (see Architecture ADR-001)

- **Camera:** Orthographic, side-on, looking along +Z. Ortho size **3.6** world units, Z = −10. 16:9 reference; Kittu occupies ~8.3% of screen height. Ortho size stays 3.6 across aspects: 19.5:9/21:9 show extra horizontal space and 4:3 shows less, guarded by `CameraZone` bounds and ≥20% background bleed on wide aspects.
- **Gameplay plane:** X = horizontal, Y = vertical, Z = 0. Gameplay and colliders only move in X/Y.
- **Rendering path:** URP **2D Renderer** with Unity 6's 3D-in-2D support:
  - 3D meshes use Shader Graph materials based on **Sprite Lit / Sprite Unlit / Sprite Custom Lit** with **Sort 3D As 2D Compatible** enabled in Graph Settings.
  - Every visual root that should sort like a sprite has a `SortingGroup` with **Sort as 2D** enabled.
  - World illumination comes from **2D Lights** (Global Light 2D + Point Light 2D). No 3D lights and no real-time 3D shadows.
  - See [Architecture.md](Architecture.md) ADR-001 for verification and fallback.
- **Depth staging:** Background diorama at Z = +5…+25, gameplay at Z = 0 (±0.3 visual thickness), foreground silhouettes at Z = −2…−4. Because orthographic projection has no true perspective parallax, background and foreground layers scroll via `ParallaxLayer` scripts, not by camera perspective.
- **Flipping:** Kittu and other characters flip by rotating their visual root 180° around Y (never negative scale on physics or colliders, and keep UI/child VFX off the flipped root).

### 6.2 Sorting layers and Y-sorting

Sorting layers (to be created in Tags & Layers, in this order):

1. `BackgroundFar` — painted sky/garden backdrop meshes.
2. `BackgroundMid` — far shelves, windows, wallpaper.
3. `BackgroundNear` — props just behind the play lane (lamps, pipes, crates).
4. `Gameplay` — cardboard grids, pushable boxes, Kittu, pickups, gates, props on the play plane.
5. `VFX` — particles, chew crumbs, tape curls, dust (some VFX can sit on Gameplay/Background as authored).
6. `Foreground` — out-of-focus silhouette props passing in front (parallax, non-colliding).
7. `UIWorld` — world-space prompts/indicators if any (usually use HUD instead).

**Y-sort rule inside `Gameplay`:** sortingOrder = `BaseOrder − round(footY × 100)` so objects lower on screen draw in front. `YSorter` updates this when a sorting group moves. Cardboard tiles use their cell bottom Y. Static props set their order once. Background layers use fixed orders and never Y-sort. Never rely on transform Z to resolve overlap within the same sorting layer.

### 6.3 Shape language and craft rules

- **Silhouette:** chunky, rounded, low-frequency shapes. Boxes have slightly imperfect, softened edges; props are toy-like with a handmade feel.
- **Facets:** flat shading, visible triangular/quad facets, deliberately low-poly. No bumpy noise, no photoreal materials. Use bevels on hero pieces (Kittu, wheel, water bottle) to catch facet lighting.
- **Cardboard logotype:** every cardboard surface reads as cardboard: corrugated edge strips on tile sides (a 3-layer wavy line motif), kraft mid-tone faces, lighter top facets and darker side facets.
- **Proportions:** Kittu's head+ears ≈ 50% of total height; body round; paws tiny. Props can be 15–25% chunkier than real-world equivalents so silhouettes read at small camera scale.
- **Scale reference:** 1 unit = 1 m. Cardboard tile 0.5×0.5×~0.14. Design target: Kittu ~0.6 tall, ~0.55 wide including ears; the delivered `SM_Hamster_Pip.fbx` (measured bounds in [Tools/ModelPipeline/README.md](Tools/ModelPipeline/README.md)) is the working visual, faces +X and is fitted under `VisualRoot` without changing the 0.34×0.38 gameplay collider. Pushable box 0.9×0.9×0.6 (visual); exercise wheel diameter ~1.8; gate opening ≥ 1.5 units tall × 1.5 units wide. Delivered static cardboard/prop meshes (`SM_CardboardBox_*`, carrot, cucumber, grapes, hay) are listed in the same README.
- **No clutter in the play lane:** background richness stays behind Z > +4 or above/below the path. Playable surfaces use clear kraft/cream contrast.

### 6.4 Geometry and texture budgets

| Category | Triangle budget | Materials | Texture |
| --- | --- | --- | --- |
| Kittu (hero) | ≤ 3,000 tris | 1–2 | None or ≤ 512 palette |
| Cat paw + cat bed | ≤ 1,500 tris | 1–2 | ≤ 512 |
| Gameplay props (wheel, gate, bottle, box) | 150–1,200 tris each | 1–2 | ≤ 512 (optional) |
| Cardboard tile mesh | ≤ 40 tris | 1 shared (+1 overlay) | None (tileable edge detail optional) |
| Background set per level | 2,000–8,000 tris total | 2–4 shared | Atlas ≤ 1024 |
| Single level total | ≤ 150,000 tris | ≤ 20 unique materials | ≤ 30 MB textures |

- Textures: 128–512 px typical, 1024 max, sRGB, no normal/roughness/metallic maps. Prefer flat colors or small palette textures; vertex colors optional.
- Shaders: `SG_LowPoly2D_Lit` (base color, shadow tint/ambient tint, optional rim amount for hero), `SG_LowPoly2D_Unlit` (backgrounds, VFX, glow), both with **Sort 3D As 2D Compatible**. Blob shadow uses an unlit soft-alpha material on a quad/sprite.
- Blob shadows: soft ellipse, `cocoa-900` at 22–28% alpha, ~0.55×0.25 units under Kittu, ~0.8×0.35 under boxes and props. Keep as a child of the entity root (not the flipped visual root), sorting order just below the entity. Remove/hide when a cardboard tile is chewed away.
- No Unity 3D real-time shadows, no reflection probes, no 3D post-processing stack required. Optional subtle 2D vignette via UI overlay or volume if free.
- **Mobile budgets:** ASTC texture compression on Android/iOS, max 4 active 2D lights, MSAA 2x max (off is acceptable), and capped particle counts per VFX. Physical-device performance targets are in `Architecture.md` Section 14.

### 6.5 FBX and asset intake rules

- **Delivered baseline (2026-12-24):** static low-poly models are already converted into `Assets/_Project/Art/` using **Blender 5.3.1** and `Tools/ModelPipeline/convert_models.py`. Exact command, measured sizes and notes live in [Tools/ModelPipeline/README.md](Tools/ModelPipeline/README.md). Raw deliveries stay in `Assets/ThirdParty/Incoming/HamsterModels/` and are never referenced by scenes.
  - Kittu: `Art/Characters/Hamster/Models/SM_Hamster_Pip.fbx` + `Art/Characters/Hamster/Textures/TEX_Hamster_Pip.png`.
  - Cardboard: `Art/Environment/Cardboard/Models/SM_CardboardBox_Open.fbx`, `SM_CardboardBox_Single.fbx`, `SM_CardboardBox_SingleRectangle.fbx`, `SM_CardboardBox_Stack_A.fbx`, `SM_CardboardBox_Stack_B.fbx`.
  - Props: `Art/Environment/Props/Models/SM_Carrot.fbx`, `SM_Cucumber.fbx`, `SM_Grapes.fbx`, `SM_Hay_Sheaf.fbx`.
- **Pipeline conventions:** binary FBX, exported `-Z` forward / `+Y` up, transforms applied (scale 1, rotation 0), pivot at feet/ground centre, flat-shaded low-poly facets, clean `MAT_*` material names (Blender Principled BSDF). Kittu is rotated to face **+X**; the source `Mesh_Hamster.obj` was squashed 3:1 into the chubby Kittu silhouette. Re-run from the repo root with the Blender command in the README; do not hand-edit generated FBX files.
- **Unity material remap (mandatory):** Unity does not render Blender Principled FBX materials correctly in the URP 2D Renderer. On import, every delivered FBX must be remapped to URP 2D-compatible shared `MAT_*` materials (built on `SG_LowPoly2D_Lit` for gameplay/Kittu or `SG_LowPoly2D_Unlit` for backgrounds/VFX) so nothing renders magenta or invisible. Prefer shared palette materials over per-asset materials.
- **Rig/animation status:** delivered FBX files are **static meshes** with no rigs, skins or clips. Procedural motion is the shipped baseline (Section 7.3); keep optional Animator hooks on prefabs for later rigged deliveries.
- **Location & naming:** final assets live in `Assets/_Project/Art/...`; raw user deliveries go to `Assets/ThirdParty/Incoming/<delivery-name>/`, are reviewed/licensed, then converted or copied into `_Project` (or kept in `ThirdParty/<PackName>/` with attribution). Naming: `SM_<Subject>_<Variant>` (e.g. `SM_Hamster_Pip`, `SM_CardboardBox_Single`), textures `TEX_<Subject>_<Purpose>`, materials `MAT_<Subject>_<Variant>`, animations `ANIM_Hamster_<State>`, controllers `AC_<Subject>`, prefabs `PF_<Category>_<Name>`, ScriptableObjects `SO_<Name>`, scenes `Level_##_<Name>`.
- **Unity import defaults:** Scale Factor 1 (adjust only if Blender→Unity unit conversion requires it; record the decision), Mesh Compression Medium, Read/Write Off, Optimize Mesh on, Generate Colliders **off** (we add 2D colliders manually), Import Cameras/Lights off, Materials remapped as above. If rigged FBX clips arrive later: rig Animation Type **Generic**, Root Motion **off**, Loop Time set per clip.
- **No 3D colliders** in gameplay prefabs. Visual children must have no physics components; gameplay colliders never change when art is swapped.

### 6.6 Backgrounds and parallax

- Each level has 2–4 background layers plus one foreground layer. Layer order: sky/back wall (`BackgroundFar`) → room structure (`BackgroundMid`) → set dressing (`BackgroundNear`) → gameplay (`Gameplay`) → foreground (`Foreground` with parallax > 1 for speed).
- `ParallaxLayer` scrolls its visual root in X relative to the camera using **screen-space parallax factor `p`** (how much the layer appears to move on screen relative to the camera): `worldX = baseX + (cameraX − anchorX) × (1 − p)`. Use `p` 0.25–0.45 for far, 0.50–0.75 for mid/near, and 1.10–1.20 for foreground. (Example: `p = 0.3` → layer shifts +0.7Δ with the camera, so it appears to scroll only 0.3Δ. `p = 1.15` → shifts −0.15Δ, appearing to sweep past 1.15Δ.) Layers are authored wider than needed by at least 20% on each side to avoid gaps; no looping copies are required for ≤ 70-unit levels.
- Example: Level 2 stockroom — huge moonlit window with shelf silhouettes (far), tall shelves with box stacks (mid), foreground hanging lamp cable and a dangling price tag passing occasionally (foreground). Level 5 transitions from night shop interior to bright garden through the exit doorway; the garden layer can be staged just outside and revealed by camera zone/trigger.

### 6.7 VFX language

| Event | VFX | Duration / notes |
| --- | --- | --- |
| Chewing (loop) | 2–4 cardboard flecks per bite from bite point; subtle mesh wobble/crack state on target; bite progress ring (HUD/world) | Flecks in `kraft-300`, `cream-50`, `kraft-500`; gravity, 0.4–0.6 s life |
| Tile destroyed | 10–16 crumbs + 2–3 larger paper chunks + small dust puff | 0.6–0.9 s; no screen shake beyond tiny 0.03 kick |
| Tape peel | Curling tape ribbon sprite/mesh; 4–6 tiny adhesive sparkles; strip lifts and vanishes | 0.45 s forward, matched to peel finish |
| Tape protected hit | Small "boing" wobble + lock/tape icon flash | No progress ring fill; communicates "can't chew here" |
| Wet transition | Ripple ring + 4–6 falling droplets after soak | 0.5 s |
| Seed pickup | 8–10 sunflower sparkles in a quick burst, icon arcs toward HUD seed counter | 0.35 s world + 0.25 s HUD pulse |
| Checkpoint | Soft vertical lantern glow pulse | 0.5 s |
| Respawn | Kittu pops in with small dust puff (squash 1.15, 0.85 → 1.0) | 0.18 s after fade-in |
| Cat swipe | Grow shadow, purr caption + audio, claw flash on active frames, impact dust | Telegraph ≥ 0.6 s before active swipe |
| Gate latch | Small dust burst from rails, green latch glow | Gate travel 0.8–1.2 s |

All VFX use unlit or alpha-blended materials; keep transparency overdraw low and sorting on `VFX` (or a specified world layer). No particle effect should obscure hazard telegraphs.

---

## 7. Character and Animation Direction

### 7.1 Kittu design checklist

- Golden-orange body (`carrot-500`) with `cream-50` belly and muzzle, dark cocoa eyes with a single white glint, tiny pink nose, big round ears with warm inner ear, oversized front teeth (`cream-50`, slightly warm edge), stubby paws and tail.
- Resting pose: alert, upright on hind legs or perched on all fours — must read as a hamster at 90 px tall. Large ears + buck teeth are the identity.
- Expression changes are minimal (blink, happy eyes on celebrate). No facial rig required for MVP; ear/teeth motion is procedural.
- **Delivered model (working baseline):** `SM_Hamster_Pip.fbx` (static, faces +X, palette texture `TEX_Hamster_Pip.png`; measured bounds in the pipeline README). It is remapped to URP `MAT_*` materials and animated procedurally until optional rigged clips arrive.

### 7.2 Animation states (Kittu)

These states define the optional Animator contract and the cues the procedural backend reproduces. The delivered FBX has no rig or clips, so Section 7.3 is the shipped implementation for now.

| Clip | Type | Length | Trigger / parameter | Notes |
| --- | --- | --- | --- | --- |
| `Idle` | Loop | 1.2–2.0 s | `Grounded && Speed < 0.1 && !IsChewing` | Gentle breathing, occasional ear twitch |
| `Run` | Loop | 0.45–0.65 s | `Grounded && Speed ≥ 0.1` | Speed-scaled playback 0.8–1.25 |
| `Jump` | One-shot / hold last | 0.20 s | `!Grounded && VerticalSpeed > 0.1` | Push-off stretch |
| `Fall` | Loop | 0.5–0.8 s | `!Grounded && VerticalSpeed ≤ 0.1` | Ears up, paws tucked |
| `Chew` | Loop | 0.25–0.35 s per bite | `IsChewing` (grounded) | Fast head bob + teeth snap; body braced |
| `Peel` (optional) | Loop | 0.30 s | `IsPeeling` | Can reuse Chew if clip budget is tight |
| `Land` (optional) | One-shot | 0.12 s | `Grounded` after air | Squash |
| `Respawn` | One-shot | 0.35 s | `Respawn` trigger | Pop-in; can be procedural only |
| `Celebrate` | One-shot | 0.8–1.2 s | `Celebrate` trigger | Ending tableau |

- **Animator parameters:** `Speed` (float, absolute horizontal speed), `Grounded` (bool), `VerticalSpeed` (float), `IsChewing` (bool), `Respawn` (trigger), `Celebrate` (trigger). No root motion. Transitions: 0.06 s for locomotion, 0.04 s into Chew, 0.08 s out of Chew; loco states have Exit Time = 0; one-shots use exit time.
- **Facing** is handled by `PlayerVisuals` rotating the visual root 0°/180° around Y; the Animator must not key the visual root's world rotation or scale X.
- **Tooth contact:** chewing animation's forward lunge must align with the bite point used by `PlayerChewer` (snout offset ≈ 0.22 forward, 0.02 up from entity origin; target tile center is 0.25 + 0.25 = ~0.5 forward from Kittu center when adjacent).

### 7.3 Shipped procedural backend (static FBX baseline)

The delivered `SM_Hamster_Pip.fbx` is static (no rig or clips), so `ProceduralHamsterAnimator` is the **canonical shipped implementation** for now. `PlayerAnimator` is a facade with two backends:

1. **Animator backend (optional, dormant until clips arrive)** — used only if an `AnimatorController` (`AC_Hamster`) with the states above is assigned.
2. **Procedural backend (`ProceduralHamsterAnimator`, shipped now)** — transforms the static-model `ModelPivot` under `VisualRoot` with lightweight code-driven motion:
   - Idle: breathing scale Y 1.0 → 1.03 at 0.7 Hz; occasional ear/head tilt.
   - Run: bob 0.025 units at 2.2 cycles/unit of distance, body tilt ±6° in movement direction, tiny dust puffs every 0.22 s.
   - Jump/Fall: takeoff squash-stretch (scale 0.9×1.12 → 1.0), fall stretch 0.94×1.06, lean into movement.
   - Chew: bob ±0.03 units at ~7 Hz, tiny forward lunge, ears wiggle; pauses when chew progress is decaying.
   - Respawn: scale 0 → overshoot 1.12 → 1.0 in 0.2 s; Celebrate: happy squash-hop with ear flaps.

Both backends expose the same API (`SetLocomotion`, `SetChewing`, `PlayRespawn`, `PlayCelebrate`) and never affect physics colliders or the entity root's Z/scale.

### 7.4 Optional later rigged FBX deliveries

- **Current baseline:** the delivered static low-poly FBX set is accepted as the working visual baseline; procedural motion ships until rigged clips are supplied.
- **If rigged FBX clips arrive later:** import the rigged FBX with embedded clips, configure Generic rig, extract clips, build `AC_Hamster.controller`, wire parameters, test transitions, and blend with procedural squash/lunge via the parent/child hierarchy. Object animations (wheel spin, gate roll-up, bottle tip, cat paw swipe, box drop, UI/seed tweens) stay code-driven regardless.
- **Cannot do from scratch:** hand-key believable skeletal character animation without a rigged source or clips. If a future FBX has no animation, keep the procedural backend (or source CC0 clips with explicit user approval and license notes).
- **FBX delivery checklist (future rigged clips only):** include the rig and all clips named exactly as in Section 7.2 if possible (or tell us the clip names). Character must face **+X** in its default pose, be ~0.6 units tall, have feet at Y=0, X=0, and no negative scales. Animations must not contain root translation (in-place). Supply any custom textures/materials too. If the model is larger, tell us and we will normalize the import scale rather than editing the FBX by hand.

---

## 8. UI and UX System

### 8.1 Screen inventory

| Screen | When | Key elements | Exit paths |
| --- | --- | --- | --- |
| Splash / fade | App start | Cream screen with small Kittu mark, 0.6–1.0 s, data load | Main Menu |
| Main Menu | Boot / return | Diorama backdrop, logo, Play/Continue, Level Select, Settings, Quit (hidden on Android/iOS), version label, total seeds `x/15`; safe-area fitted | Play → intro/level; Level Select; Settings |
| Intro cards | First Play only (skippable) | 3 paper cards, still art, 1–2 lines each, progress dots, `Skip` button/hint | Level 1 |
| Level title card | Level load | Paper banner: "Level 1" eyebrow, title, subtitle, tap/`Interact` to skip | Auto after 1.8 s |
| HUD | Gameplay | Top-left level label; top-right seed pill `x/3` + pause icon; prompt bubble (bottom-center on desktop, top-center on touch); transient caption line above prompt when captions on; inside safe area | Pause |
| Touch controls | Playing when last device is touch | Virtual move/aim stick bottom-left; Jump, hold-Chew, Interact buttons bottom-right; Pause top-right; multi-touch; hidden in modals/title/fade | Automatic |
| Prompt bubble | Contextual tutorial/trigger | Control glyph chips + ≤ 7 words, e.g. `Hold [Chew] to chew` (formatted per device); one at a time | Automatic |
| Pause | Esc / Start / touch Pause | Scrim + card: "Paused", Resume, Restart checkpoint, Settings, Main menu; current seeds/time | Resume / settings / restart / menu |
| Settings | Menu or pause | Volume sliders (Master, Music, SFX), Fullscreen (Windows only), Screen shake, Captions, Back/Close; Reset save (main menu only, with confirm) | Back |
| Level Complete | Exit reached (levels 1–4) | "Escaped!" stamp, seeds `x/3`, time, total seeds, Next level (primary), Replay, Main menu | Next / replay / menu |
| Ending & credits | Level 5 exit | Garden tableau, ending line, credits cards, "Main menu" at end; skippable after first play | Main Menu |

### 8.2 Wireframes (schematic, 1920×1080 reference)

```
MAIN MENU                                  PAUSE
┌──────────────────────────────────────┐   ┌──────────────────────────────────────┐
│  [diorama: Kittu peeking from box]     │   │  (dimmed game, cocoa 65%)            │
│                                      │   │      ┌──────────────────────┐        │
│   HAMSTER ESCAPE                     │   │      │ Paused               │        │
│   Small paws. Big appetite.          │   │      │ Level 2 · Seeds 1/3  │        │
│                                      │   │      │ [ Resume          ]  │        │
│      [ Play / Continue ]  (primary)  │   │      │ [ Restart checkpoint]│        │
│      [ Level select    ]             │   │      │ [ Settings        ]  │        │
│      [ Settings        ]             │   │      │ [ Main menu       ]  │        │
│      [ Quit            ]             │   │      └──────────────────────┘        │
│  v0.1 · Seeds 7/15                   │   │                                      │
└──────────────────────────────────────┘   └──────────────────────────────────────┘

HUD (gameplay)                             LEVEL COMPLETE
┌──────────────────────────────────────┐   ┌──────────────────────────────────────┐
│ Level 2 · Stockroom Shuffle   [x/3]⏸ │   │ (dimmed game)                        │
│                                      │   │      ┌──────────────────────┐        │
│       (gameplay, unobstructed)       │   │      │  Escaped!  [stamp]   │        │
│                                      │   │      │  Stockroom Shuffle   │        │
│                                      │   │      │  Seeds  ● ● ○   2/3  │        │
│      [J] Hold to chew   (bubble)     │   │      │  Time   02:41        │        │
│                                      │   │      │ [ Next level     ]   │        │
│                                      │   │      │ [ Replay ] [ Menu ]  │        │
└──────────────────────────────────────┘   │      └──────────────────────┘        │
                                           └──────────────────────────────────────┘

TOUCH LAYOUT (landscape phone, insets follow Screen.safeArea)
┌──────────────────────────────────────────────┐
│ [notch]  Level 2 · Stockroom   2/3 seeds  ⏸  │ ← HUD and Pause inside safe area
│                                              │
│               (gameplay visible)             │
│          [Hold Chew to chew]  ← prompt moves │
│                                top-center    │
│     ◯  move / aim                     Jump   │
│    (virtual stick)          Interact  Chew   │
│                           ← buttons ≥120 px  │
└──────────────────────────────────────────────┘
```

- On touch, prompts sit top-center below the HUD so the bottom thumb zones stay clear; hazards and puzzle cues are never covered by the controls. The stick is bottom-left; Jump/Chew/Interact are thumb-arc bottom-right with Pause top-right.

### 8.3 Components

| Component | Prefab path | Rules |
| --- | --- | --- |
| Primary button | `Prefabs/UI/PF_UI_Button_Primary` | Pill, `sunflower-400` fill, 3 px cocoa stroke, cocoa label, chunky shadow; hover/press/focus states; min height 64 px, min width 280 px. |
| Secondary button | `Prefabs/UI/PF_UI_Button_Secondary` | Cream fill, cocoa stroke/label, same sizing; used for non-primary actions. |
| Icon button | `Prefabs/UI/PF_UI_Button_Icon` | 64×64 px round square cream button; pause/back icons; requires accessible label string in inspector. |
| Panel / card | `Prefabs/UI/PF_UI_Card` | Cream fill, 20 px radius, 3 px stroke, chunky shadow, 32 px padding. |
| Seed counter | `Prefabs/UI/PF_UI_SeedCounter` | Sunflower seed icon + `x/3` text; pulses scale 1.0→1.12→1.0 on pickup. |
| Prompt bubble | `Prefabs/UI/PF_UI_PromptBubble` | Dark `cocoa-900` pill at 92% alpha with cream text and control chips; bottom-center on desktop, top-center on touch (clear of thumb zones), 220 ms slide/fade; one at a time; never exceeds safe width. |
| Key glyph | `Prefabs/UI/PF_UI_KeyGlyph` | Rounded cream chip/cap with cocoa label; switches with last input device: keyboard (`J`, `Space`, `WASD`), gamepad (`X`, `A`, `Left stick`), touch (`Stick`, `Chew`, `Jump`, `Interact`). Icons may replace labels; accessible label string required. |
| Touch controls | `Prefabs/UI/PF_UI_TouchControls` | Safe-area overlay (Canvas sorting above HUD): bottom-left virtual stick for Move/Aim, bottom-right Jump, hold-Chew and Interact buttons, top-right Pause. Hit areas ≥120×120 px at 1080p with ≥16 px gaps; multi-touch; feeds the same `Gameplay` actions through the Input System; hidden when last device is not touch or gameplay input is disabled. |
| Slider row | `Prefabs/UI/PF_UI_SliderRow` | Label left, slider (cream track, sunflower fill, cocoa stroke, 28 px knob), value `%` right; step 5%. |
| Toggle row | `Prefabs/UI/PF_UI_ToggleRow` | Label left, pill switch (sunflower when on, cream-100 when off, cocoa knob), On/Off text. |
| Level card | `Prefabs/UI/PF_UI_LevelCard` | Card showing index, title, 3 seed icons (filled/empty), best time or `--:--`, lock overlay for locked; focus ring on selection. |
| Title card | `Prefabs/UI/PF_UI_TitleCard` | Paper strip with slight rotation (-1.5°), level eyebrow, title, subtitle; slides in from left, holds 1.8 s total, skippable. |
| Modal | `Prefabs/UI/PF_UI_Modal` | Scrim + centered card; traps focus; `Esc`/`B` closes; used for pause, settings, confirms. |

### 8.4 Interaction and focus rules

- **Gamepad/keyboard navigation:** Every screen opens with a focused control. Focus ring = 4 px `action.focus` ring plus 2 px cream gap, plus scale 1.03. D-pad/left stick moves focus with a 0.2 s repeat delay; Submit = South/A or Enter; Cancel/Back = East/B or Esc. On mouse hover, focus follows hover.
- **Input device switching:** `InputReader` tracks last used device (`KeyboardMouse`, `Gamepad`, `Touch`); prompt text and icons update immediately. Touch controls appear for `Touch` (auto on mobile) and hide for keyboard/gamepad. Never show keyboard keys to a gamepad-only player during first-time hints if a gamepad was last used, or key labels on touch controls.
- **Touch controls:** tapping a button/card activates it; the virtual stick handles Move and 4-way Aim (dominant axis); holding Chew while steering the stick must work (multi-touch) and hold semantics are identical to keyboard/gamepad. No swipe, pinch, double-tap or long-press gestures are required for gameplay or UI. Pause hides touch controls and pauses the game.
- **Pause behavior:** Pause stores previous state, sets `Time.timeScale = 0` (UI uses unscaled time), disables gameplay input, hides touch controls, unlocks cursor if mouse was last used, pauses/filters music (-6 dB low-pass optional skip).
- **Mobile lifecycle:** app backgrounding/pause during `Playing` auto-opens Pause (game time stops, touch controls released, settings saved); returning shows the Pause menu. Landscape is locked. Modals never rely on hover; hover states are optional desktop enhancement.
- **Restart checkpoint:** Fade out, reset player to checkpoint and reset kill-line boxes, fade in; no scene reload. Confirm only if player presses it from pause? Direct action is fine (it is a low-cost recovery).
- **No dead ends:** Buttons that do nothing are disabled or removed. Settings saves immediately; Back returns to the screen that opened it (main menu or pause). Fullscreen toggle is hidden on Android/iOS; Quit is hidden on Android/iOS.
- **Mouse:** Hover plus click works for all UI on desktop; keyboard/gamepad must complete the full game without a mouse, and touch must complete the full game without a mouse or keyboard.

### 8.5 Accessibility requirements

- Contrast pairs from Section 3.4 only; validate new colors before use.
- Minimum interactive target 64×64 px at 1080p (at least 44 px physical when downscaled to 720p). On-screen touch controls use ≥120×120 px hit areas at 1080p with ≥16 px gaps between actions.
- All UI roots use `SafeAreaFitter`; HUD, prompts, modals and touch controls stay inside `Screen.safeArea` (notches, rounded corners, gesture bars) and touch controls never cover prompts, hazards or critical puzzle cues.
- Touch supports simultaneous virtual stick + button holds (for example steer while holding Chew); no gameplay or menu action depends on swipe, pinch, hover, double-tap or long-press.
- All gameplay-critical cues use shape/motion/audio **and** color. Hazard telegraphs are never only a red flash.
- Closed captions can be toggled; caption line uses `cocoa-900` pill with cream text above the prompt bubble, max 2 lines, shown ≥ 1.2 s.
- Screen-shake toggle (default on for small chew kicks, off stops all shake).
- Volume sliders 0–100% in 5% steps; full mute at 0.
- No timed choices, no rapid button mashing, no precision pixel jumps. Chew is hold-to-complete.
- Pause and settings accessible at any time during gameplay.

---

## 9. Audio Direction

### 9.1 Music

| Cue | Mood / instrumentation | Length | Usage |
| --- | --- | --- | --- |
| `mus_menu` | Gentle ukulele + glockenspiel + soft shaker; 92 BPM, major | 45–60 s loop | Main menu, level select, settings |
| `mus_level1` | Sparse music-box/marimba + warm pad; intimate, waking up | 45–60 s loop | The Box |
| `mus_level2` | Playful pizzicato bass, shaker, marimba; curious | 60–75 s loop | Stockroom Shuffle |
| `mus_level3` | Light mechanical ticks + brushed kit + bouncy bass | 60–75 s loop | Wheel of Fortune |
| `mus_level4` | Gentle glockenspiel droplets, soft pad, lazy ukulele | 60–75 s loop | Leaky Business |
| `mus_level5` | Night-shop suspense-lite (soft bass pulse, ticking) | 60–75 s loop | Shop front until the garden exit |
| `mus_ending` | Full warm ensemble restating the menu melody; resolved cadence | 30–45 s one-shot | Garden tableau + credits |

- Music lives in `Assets/_Project/Audio/Music/` as compressed OGG (or WAV for short placeholders). One active music track at a time, crossfade 1.2 s. Pause lowers music to −6 dB (or to 60% volume) while paused.
- Placeholder music may be generated/simple loops only until final tracks are supplied; mark placeholders clearly in `tasks.md`.

### 9.2 SFX library (names = planned asset keys)

| Group | Keys | Notes |
| --- | --- | --- |
| UI | `sfx_ui_hover`, `sfx_ui_click`, `sfx_ui_back`, `sfx_ui_slider_tick`, `sfx_ui_toggle`, `sfx_ui_error` | Quiet, soft wooden/paper taps; never harsh |
| Player | `sfx_player_step_1..3`, `sfx_player_jump`, `sfx_player_land`, `sfx_player_squeak_1..2`, `sfx_player_respawn` | Tiny paws; squeaks short and cute, not constant |
| Chewing | `sfx_chew_normal_loop`, `sfx_chew_wet_loop`, `sfx_chew_crunch`, `sfx_tape_peel_loop`, `sfx_tape_peel_done`, `sfx_taped_locked`, `sfx_tile_break` | Loop pitch rises with progress 0.9→1.15; `crunch` on completion; `taped_locked` soft muffled thud |
| World | `sfx_box_push_loop`, `sfx_box_thud`, `sfx_support_snap`, `sfx_wheel_run_loop`, `sfx_wheel_free`, `sfx_gate_rumble`, `sfx_gate_latch`, `sfx_bottle_tip`, `sfx_water_pour_loop`, `sfx_water_splash`, `sfx_soak`, `sfx_seed_pickup`, `sfx_checkpoint`, `sfx_cat_purr_loop`, `sfx_cat_growl`, `sfx_cat_swipe`, `sfx_cat_yawn`, `sfx_vent_break` | Most cues spatialized via position; must-hear cues stay audible over music |
| Ambience (optional) | `amb_stockroom`, `amb_cleaning_room`, `amb_garden` | Very quiet beds; can be skipped for MVP if time-constrained |

- **Sound hierarchy:** safety/critical cues (cat growl, gate latch, bottle tip, water soak) > tactile feedback (chew, tape, tile break) > seed/checkpoint chimes > UI > ambience. Duck music −4 dB for 0.4 s on gate latch and seed pickup if needed.
- **Captions** (closed captions toggle): map key events to short bracketed text (`[cat growls]`, `[paw swipes]`, `[bottle tips]`, `[water splashes]`, `[tape peels]`, `[wheel clicks]`, `[gate opens]`).

### 9.3 Mixer and format

- AudioMixer: `Assets/_Project/Audio/Mixers/MainMixer.mixer` with groups `Master`, `Music`, `SFX`, `UI` (UI child of SFX). Exposed parameters match settings: `MasterVolume`, `MusicVolume`, `SfxVolume`.
- SFX: mono, 44.1 or 48 kHz, 16-bit WAV (loops normalized; no clipping). Music: stereo OGG Vorbis, quality ~0.6, or WAV placeholders.
- Loudness target: music −16 LUFS-ish background, SFX peaks −3 dBFS; overall mix should feel comfortable at 50% system volume. Verify no clipping with all layers active.
- **Mobile audio lifecycle:** pause or duck music/loops cleanly when the app is backgrounded or loses focus, release touch-driven loops on auto-pause, and resume without stuck loop handles; keep long music compressed to protect mobile memory. Respect OS volume/silent behavior where applicable.

---

## 10. Content and Copy Style

| Context | Style | Examples |
| --- | --- | --- |
| Story cards | Quiet, whimsical, one or two short sentences | "Kittu had a box. It was a very nice box." / "In the morning, the box was going in the recycling." / "Kittu was hungry. And Kittu had a plan." |
| Tutorial prompts | Verb-first, ≤ 7 words, include a device token (never hardcode keys) | "Hold {Chew} to chew", "Aim up and chew", "Loose tape? Chew the corner", "Press {Interact} to hop in", "Hold {Move} to run", "Push the box" |
| Context hints | One short sentence, no scolding | "This cardboard is too tough to chew.", "Wait for the paw to pass.", "The water made the cardboard soft!" |
| Buttons | Sentence case, verb-first | "Play", "Continue", "Level select", "Restart checkpoint", "Next level", "Main menu" |
| Level complete | Warm, celebratory, brief | "Escaped!" / "Seeds 2/3" / "Time 02:41" |
| Ending | One payoff line only | "Home wasn't inside the box." |
| Errors (save/load) | Calm and actionable | "Couldn't read your save file. Starting fresh — your progress will be saved again." |

Prompt tokens `{Move}`, `{Aim}`, `{Jump}`, `{Chew}`, `{Interact}`, `{Pause}` are formatted by `PromptService`/`PromptFormatter` for keyboard/mouse, gamepad or touch. On touch devices the prompt appears in the top-center bubble so it stays clear of the thumb controls.

Avoid: sarcasm at the player, lore dumps, more than one exclamation mark, all-caps sentences, and hint text that names the exact solution step-by-step unless the player fails a puzzle repeatedly. (Repeated-failure adaptive hints are post-MVP.)

---

## 11. Token Mapping for Implementation

- Runtime UI theme: `Assets/_Project/Scripts/UI/UITheme.cs` (ScriptableObject) and `.asset` in `Assets/_Project/Data/Config/` holding semantic colors, font assets, focus color and motion durations. Prefabs already carry correct static values; `UITheme` is used for runtime accents (seed success, danger flashes, focus ring).
- Shader Graph files: `Assets/_Project/Art/Shaders/SG_LowPoly2D_Lit.shadergraph`, `SG_LowPoly2D_Unlit.shadergraph`, `SG_BlobShadow.shadergraph` (or built-in sprite material for the blob shadow).
- Palette materials live in `Assets/_Project/Art/Environment/Cardboard/Materials/`, `Assets/_Project/Art/Characters/Hamster/Materials/` and `Assets/_Project/Art/Environment/Props/Materials/`. Prefer shared palette materials over per-asset materials. The delivered Blender FBX files use Principled `MAT_*` materials that **must be remapped** to shared URP 2D-compatible `MAT_*` materials on import; see [Tools/ModelPipeline/README.md](Tools/ModelPipeline/README.md).
- The delivered static FBX set (`SM_Hamster_Pip.fbx`, `SM_CardboardBox_*.fbx`, `SM_Carrot/Cucumber/Grapes/Hay_Sheaf.fbx`) is the working art baseline; raw files in `Assets/ThirdParty/Incoming/` are never referenced by scenes.
- Any placeholder or later final-art swap (including user-supplied art/audio) must keep the same silhouette, sorting layers and gameplay collider dimensions so gameplay tests remain valid. Final art/audio comes from the user; CC0/generated placeholders are acceptable meanwhile and must be license-noted.

---

## 12. Resolved and Open Design Questions

**Resolved (user confirmed 2026-12-24):**
- **Camera (Q4):** straight-on orthographic side view; no perspective tilt.
- **Kittu/animation (Q5):** delivered FBX models are static low-poly meshes with no rigs/clips; procedural motion ships now and optional Animator hooks stay for later clips.
- **Final art/audio (Q6):** user supplies final art and audio; CC0/generated placeholders are acceptable meanwhile and must be marked/license-noted.

**Still open (low impact, non-blocking):**
1. Is the Fredoka + Nunito pairing acceptable, or do you already have brand fonts you want used? (Default: use both under OFL in T-506.)

---

## 13. Change Log

| Date | Version | Change | By |
| --- | --- | --- | --- |
| 2026-12-24 | 1.0 | Baseline design system: palette and contrast checks, typography, spacing/motion, 2.5D rendering/sorting art direction, Kittu animation spec and FBX intake, UI screens/components, audio direction, copy style. | Spec-driven bootstrap |
| 2026-12-24 | 1.1 | Incorporated Q1–Q7 decisions: mobile landscape/touch controls + safe-area/responsive layouts and touch UI components/prompts; static delivered FBX baseline with Blender 5.3.1 pipeline paths and mandatory URP material remap; procedural motion marked shipped, optional Animator retained; user-supplied final art/audio with placeholders accepted; touch accessibility/audio lifecycle; design questions resolved. | Docs update pass |
