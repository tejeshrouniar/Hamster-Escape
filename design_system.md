# Hamster Escape — Design System

| Field | Value |
| --- | --- |
| Status | Baseline v2.0 — Cozy-Creepy 3D Third-Person Horror |
| Last updated | 2026-12-28 |
| Scope | Visual identity, atmosphere, lighting/fog, UI tokens, 3D art pipeline, animation and audio direction |
| Related docs | [prd.md](prd.md) · [Architecture.md](Architecture.md) · [agent.md](agent.md) · [tasks.md](tasks.md) |

> This file is the single source of truth for how **Hamster Escape** looks, sounds, and feels. When a visual or UX decision changes, update this file in the same change set.

---

## 1. Design Principles

1. **Cozy-creepy cardboard diorama.** Warm kraft cardboard and golden hamster tones contrasted against deep plum-charcoal fog, rusted cage bars, and looming shadows.
2. **Scale creates dread.** Kittu is tiny (`~0.5 m`), the cardboard corridors tower overhead, and the human hand is monstrously large (`2.8×` scale).
3. **Readable in the dark.** Chewable cardboard (`#C28C4C`), sealed grey walls (`#858C94`), wet soaked walls (`#476B7A`), golden seeds (`#F6C445`), and warm checkpoints (`#FFD766`) stand out unmistakably against dark structural walls (`#3D2B1F`).
4. **Quiet, diegetic UI.** Minimal HUD during play — seeds, energy bar, contextual chew/wheel bars, and crisp bracketed captions.
5. **Accessible horror.** Never rely on color alone: shape, motion, floor shadows, camera shake, and captions telegraph every threat and interaction.

---

## 2. Color System

### 2.1 Atmosphere & World Palette (3D Horror)

| Role | Color / Hex | Notes |
| --- | --- | --- |
| Fog / Sky / Backdrop | `#0F0D12` (`0.06, 0.05, 0.07`) | Exponential-squared fog, density `0.055`. No pure black (`#000000`). |
| Solid Cardboard Walls | `#3D2B1F` (`0.24, 0.17, 0.12`) | Enclosing walls and dark tunnel interiors. |
| Floor | `#523D2E` (`0.32, 0.24, 0.18`) | Slightly lighter than walls for silhouette contrast. |
| Tunnel Roof | `#4D3829` (`0.30, 0.22, 0.16`) | Distinct overhead cover plane. |
| Chewable Cardboard | `#C28C4C` (`0.76, 0.55, 0.30`) | Bright warm kraft so chew targets read immediately in fog. |
| Sealed / Unchewable Wall | `#858C94` (`0.52, 0.55, 0.58`) | Cool metallic-grey barrier indicating "can't chew yet". |
| Wet Soaked Wall | `#476B7A` (`0.28, 0.42, 0.48`) | Damp teal-blue after water bottle tips; fast to chew. |
| Power Gate | `#616B75` (`0.38, 0.42, 0.46`) | Heavy metal-grey roll-up gate. |
| Cage Bars | `#473833` (`0.28, 0.22, 0.20`) | Dark rusted perimeter framing. |
| Kittu (Hero) | `#E8893A` (`0.91, 0.54, 0.23`) | Warm carrot-orange fur + cream belly (`TEX_Hamster_Pip.png`). |
| Giant Human Hand | `#E8B892` | Warm skin tone contrasting sharply against dark fog. |
| Hand Warning Shadow | `#0D0A0D` (`0.05, 0.04, 0.05`) | Expanding circle on floor telegraphing the slam zone. |
| Sunflower Seed | `#F6C445` | Primary reward accent. |
| Checkpoint Lantern | `#FFD766` | Warm safety beacon inside cover. |
| Snacks (Carrot / Cucumber / Grapes) | `#E8893A` / `#7DB25E` / `#9A4EB2` | Distinct food silhouettes, rotating gently. |
| Exit Doorway | `#73E680` (`0.45, 0.92, 0.50`) | Bright escape glow. |

### 2.2 UI Semantic Palette

| Token | Hex | Usage |
| --- | --- | --- |
| `ui.ink` | `#2E2118` | Text outlines, shadows, borders. |
| `ui.cream` | `#FFF6E5` | Captions, labels, primary light text on dark. |
| `ui.sunflower` | `#F6C445` | Seed counter, chew bar fill, escape headline. |
| `ui.boost` | `#FFD766` | Energy bar fill during fast-chew boost. |
| `ui.energy` | `#7DB25E` | Normal energy bar fill. |
| `ui.danger` | `#C9473F` | Low energy bar fill (`< 25%`). |
| `ui.wheel` | `#E8893A` | Wheel charge bar fill. |
| `ui.banner.bg` | `#141217` (94% alpha) | Escape banner backdrop. |
| `ui.bar.bg` | `#1F1714` (88% alpha) | Progress bar track. |

---

## 3. Typography & HUD

- **Reference resolution:** `1920×1080` landscape, Canvas Scaler (`Scale With Screen Size`, match `0.5`, `dynamicPixelsPerUnit = 2f`).
- **Crisp formatting:** `CrispTextFactory.ApplyCrispFormatting` applies supersampled outlines for readability over dark foggy 3D scenes.
- **Font:** Currently built-in `LegacyRuntime.ttf` in `Horror3DSceneBuilder`; target fonts **Fredoka** (headings/display) and **Nunito** (body/labels, SIL OFL) remain planned for polish.
- **HUD Layout (`Horror3DHud`):**
  - Top-left: `ENERGY` label + horizontal fill bar (`220×20 px`). Shifts green → yellow (boost) → red (low `< 25%`).
  - Top-right: `Seeds: X / 3` (`32 px`, `#F6C445`).
  - Top-center: Transient caption / objective text (`28 px`, `#FFF6E5`, holds `2.4 s`).
  - Bottom-center: Contextual `ChewBar` (`280×22 px`, hidden when not chewing) and `WheelChargeBar` (`320×24 px`, hidden when idle/complete).
  - Bottom-edge: Compact controls strip (`20 px`, `#F2E6D6` at 78% alpha).
  - Center (on exit): `EscapeBanner` (`680×170 px`, `"YOU ESCAPED THE BOX!"`).

---

## 4. Camera & Framing

- **Perspective:** Low over-the-shoulder 3D camera (`FOV 62°`, `nearClipPlane 0.08`).
- **Framing:** Keeps tiny Kittu in the lower-center third while showing towering tunnel ceilings, fog depth, and the looming hand above.
- **Anti-clip:** Sphere-cast prevents wall clipping inside narrow tunnels.
- **Impact shake:** Short, punchy camera shake on hand slam (`0.28`, `0.35 s`) and subtle vibration while spinning the wheel (`0.015`, `0.08 s`).

---

## 5. 3D Art Pipeline & Assets

- **Pipeline:** Blender **5.3.1** headless scripts in `Tools/ModelPipeline/`:
  - `convert_models.py` — converts raw deliveries from `Assets/ThirdParty/Incoming/HamsterModels/` into `Assets/_Project/Art/`.
  - `generate_missing_models.py` — procedurally builds 9 low-poly flat-shaded FBX assets (`SM_HumanHand`, `SM_ExerciseWheel`, `SM_WaterBottle`, `SM_PuzzleGate`, `SM_PushableCrate`, `SM_SunflowerSeed`, `SM_CheckpointLantern`, `SM_ExitDoorway`, `SM_TapeWedge`).
  - `generate_horror_props.py` — procedurally builds `SM_CardboardTunnel` and `SM_HorrorCageBar`.
- **Shader:** `HamsterEscape/Model2D` (`Assets/Shaders/HamsterModel2D.shader`) — `ZWrite On`, `ZTest LEqual`, baked directional facet shading with cool shadow tint (`_ShadeColor`, `_ShadeContrast`).
- **Orientation:** Binary FBX, `-Z` forward / `+Y` up in Blender, applied transforms, flat-shaded low-poly facets, no embedded 3D colliders kept in scenes.
- **No rigs/clips:** All delivered models are static meshes animated procedurally in code.

---

## 6. Animation & Motion Language

| Subject | Motion (procedural in code) |
| --- | --- |
| Kittu idle | Soft vertical breathing bob. |
| Kittu walk / sprint | Rapid hop bob + side-to-side waddle roll (`±6°` walk, `±9°` sprint). |
| Kittu chewing | Rooted in place, fast forward nibble lunge + head pitch (`24 rad/s`). |
| Chewable wall | Rapid high-frequency horizontal shake + slight shrink (`1.0 → 0.84`) until break. |
| Giant human hand | Smooth patrol drift → rising shake telegraph (`1.05 s`) → cubic ease-in slam (`0.16 s`) → hold → retract. |
| Warning shadow | Scales `0.3× → 1.15×` during telegraph, shrinks to `0` on retract. |
| Exercise wheel | Drum spins continuously around local Z (`-340°/s`) while running. |
| Roll-up gate | Smoothstep vertical slide (`+2.2 m` over `1.1 s`). |
| Water bottle | Quadratic tip (`68°`) when cradle breaks. |
| Pickups (seeds/snacks) | Continuous Y-axis rotation (`65°/s`). |

---

## 7. Audio & Caption Direction (Planned)

- **SFX targets:** `sfx_chew_normal`, `sfx_chew_crunch`, `sfx_taped_locked`, `sfx_hand_telegraph`, `sfx_hand_slam`, `sfx_wheel_spin`, `sfx_gate_grind`, `sfx_bottle_tip`, `sfx_water_splash`, `sfx_snack_eat`, `sfx_seed_pickup`, `sfx_checkpoint`, `sfx_exit_escape`.
- **Captions:** Bracketed cues for critical audio/hazard moments (`[the giant hand hears you...]`, `[SLAM!]`, `[crunch!]`, `[the heavy gate grinds open!]`, `[water splashes onto the sealed wall!]`).

---

## 8. Change Log

| Date | Version | Change | By |
| --- | --- | --- | --- |
| 2026-12-24 | 1.0–1.1 | Baseline cozy 2.5D kraft diorama design system. | Spec-driven bootstrap |
| 2026-12-28 | 2.0 | Updated design system for 3D Third-Person Short Horror: dark foggy palette, `Horror3DHud` tokens, perspective framing, `HamsterEscape/Model2D` shader, 3D model pipeline (incl. `SM_CardboardTunnel`, `SM_HorrorCageBar`), procedural motion table, and horror audio/caption cues. | Agent |
