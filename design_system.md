# Kittu the Hamster — Design System

| Field | Value |
| --- | --- |
| Status | Active v3.2 — Wave 5 Realistic Lighting, Rounded Glassmorphic UI & PBR System |
| Last updated | 2026-12-31 |
| Engine / Pipeline | Unity 6000.7.1f1, URP 3D (`Assets/Settings/SqueakOut_Renderer3D.asset` + `Assets/Settings/Android_URP.asset`) |
| Related docs | [agent.md](agent.md) · [prd.md](prd.md) · [LEVEL_DESIGN.md](LEVEL_DESIGN.md) · [Architecture.md](Architecture.md) |

> **No story/cutscene UI yet.** In the current prefab-first phase, visuals prioritize **readability, silhouette, animation clarity, and tactile material feedback** inside `Level_Main.unity`. Moodier horror lighting passes can be layered on once all prefabs feel great and the new story is ready.

---

## 1. Visual Language & Lighting

### 1.1 Showcase Lighting (Current Active Map)
- **Key Sun:** Warm golden directional light (`#FFEDCC`, intensity `1.35`, `Soft` shadows `0.62`, `46°/-34°`).
- **Cool Rim Fill:** Secondary shadowless directional (`#9EC2FA`, intensity `0.28`, `28°/146°`) for crisp silhouette separation on curved high-poly models.
- **Ambient:** `AmbientMode.Trilight` — cool sky (`#99B3DB`), warm-neutral equator (`#8A8070`), grounded dark bounce (`#2E2926`).
- **Contact Shadows:** Soft radial Gaussian discs (`UI_CircleSoft.png`, `MAT_ContactShadow`) beneath Pip, hero hazards, and DeathFX plinths/previews.
- **Fog:** Exponential-squared distance fog (`#A8ADB8`, density `0.0042`).
- **Post-FX:** `Assets/_Project/Settings/Kittu/PostFX_LevelMain.asset` — ACES tonemapping, Bloom (`threshold 1.05, intensity 0.22`), Vignette (`0.18, smoothness 0.34`), ColorAdjustments (`postExposure 0.06, contrast 10, saturation 8`).

### 1.2 Wing Color Coding (`Assets/_Project/Art/Materials/Showcase/`)
| Wing / Role | Material | Hex-ish Intent |
| --- | --- | --- |
| Main floor | `MAT_Floor_Main` | Neutral slate-charcoal |
| Hub / Bay inset | `MAT_Floor_Alt` | Darker matte slate |
| Wing 2 (Puzzles) | `MAT_Floor_Puzzle` | Cool muted teal |
| Wing 3 (Deaths) | `MAT_Floor_Death` | Deep muted crimson |
| Wing 3 (Hazards) | `MAT_Floor_Hazard` | Warm muted amber |
| Wing 4 (Props & Textures) | `MAT_Floor_Props` | Warm taupe-brown |
| Plinths | `MAT_Plinth` | Crisp light stone |
| Interactable highlight | `Kittu_MeshHighlightURP` (`MeshHighlightFX`) | Transparent single-pass Fresnel pulse (amber/cyan/red by target state — replaces opaque cubes) |
| Socket idle / solved | `MAT_Socket_Idle` / `MAT_Socket_Solved` | Glowing orange → bright green |
| Heat danger / safe | `MAT_Heat_Red` / `MAT_Heat_Amber` | Hot emissive red → warm amber (`AirVentStreamURP` louver airflow) |
| Glue sticky / bridged | `TEX_Glue_Amber` + `MAT_Glue_Bridged` | High-smoothness glossy amber glue board → matte sage foam bridge |
| Vacuum vortex / water ripples | `Kittu_VacuumVortexURP` / `Kittu_WaterRippleURP` | Single-pass transparent cone + dust ribbons / animated concentric pool rings |

---

### 1.3 Single-Pass Transparent Mobile VFX & Highlight Shaders (`Assets/Shaders/Effects/`)
Designed for zero overdraw blowup on Android GPUs (single transparent pass, `ZWrite Off`, `MaterialPropertyBlock`-friendly):

| Shader File | Purpose | Palette / Visual Cue |
| --- | --- | --- |
| `Kittu_MeshHighlightURP.shader` | Interactable mesh outline/glow (`MeshHighlightFX`) | Transparent Fresnel rim hugging real mesh silhouette (never opaque proxy cubes) |
| `Kittu_VacuumVortexURP.shader` | `#5 PF_Puzzle_VacuumAndCover` & `#4 Into the Void` | Translucent scrolling cyan-white suction cone & swirling surface ring |
| `Kittu_AirVentStreamURP.shader` | `#7 PF_Puzzle_HeatVentUpdraft` louver airflow | Scrolling danger red → safe cool amber heat-stream ribbons |
| `Kittu_WaterRippleURP.shader` | `#2 PF_Puzzle_BottleDiversion` basin & `#2 Soggy Soup` | Concentric animated cool-blue ripples over `TEX_Water_Ripple` |

---

## 2. Kept & Upgraded Texture Library (`Assets/_Project/Art/Textures/SqueakOut/` + Pip)

ASTC mobile compression policy: **`ASTC_6x6`** for albedo & VFX sprites; **`ASTC_4x4`** for normal maps and crisp Pip markings.

| Texture | Material / Consumer | Notes |
| --- | --- | --- |
| `TEX_Cardboard_Dry.png` + `_Normal.png` | `MAT_TEX_Cardboard_Dry` | Matte dry corrugated cardboard (`smoothness 0.14`) |
| `TEX_Cardboard_Wet.png` + `_Normal.png` | `MAT_TEX_Cardboard_Wet` | Glossy soggy cardboard (`smoothness 0.68`) |
| `TEX_Cardboard_Reinforced.png` | `MAT_TEX_Cardboard_Reinforced` | Taped unchewable cover wall (`smoothness 0.25`) |
| `TEX_Kitchen_Tile.png` | `MAT_TEX_Kitchen_Tile` | Semi-gloss tile (`smoothness 0.55`) |
| `TEX_TV_Static.png` | `MAT_TEX_TV_Static` | Emissive CRT static (`1.8×` glow) |
| `TEX_Blood_Splat.png` | `MAT_TEX_Blood_Splat` & `MAT_Blood_Decal` | Organic puddle + droplets, alpha-clipped `HamsterEscape/BloodDecal2D` (`_Cutoff 0.30`) |
| `TEX_Glue_Amber.png` + `_Normal.png` | `SM_Glue_Trap_Board` / `#6 GlueBridge` | High-smoothness glossy amber sticky glue surface with meniscus normal ripples |
| `TEX_Water_Ripple.png` + `_Normal.png` | `WaterRippleURP` / `#2 BottleDiversion` | Concentric basin water base + ripple normal detail |
| `TEX_VFX_SoftPuff.png` | Dust, steam, smoke, updraft particles | Soft radial alpha sprite (`ASTC_6x6`) |
| `TEX_VFX_WindRibbon.png` | Vacuum suction & fan/dryer wind trails | Directional tapered streak sprite (`ASTC_6x6`) |
| `TEX_VFX_Droplet.png` | Water splash, drip, berry/blood droplets | Crisp teardrop alpha sprite (`ASTC_6x6`) |
| `TEX_VFX_Spark.png` | `#5 Crispy Kittu` & exposed wire arcs | Hot star-streak electric spark sprite (`ASTC_6x6`) |
| `TEX_VFX_DustMote.png` | Ambient floating wing dust motes (`128×128`) | Soft bokeh alpha speck (`ASTC_6x6`, mips OFF) |
| `TEX_Showroom_Floor.png` + `_Normal.png` | `MAT_Floor_*` showroom decks (`M=0, S=0.36`) | Dark slate concrete panels (`ASTC_6x6` / `4x4` normal) |
| `TEX_Wood_Oak.png` + `_Normal.png` | `MAT_Plinth` & wood surfaces (`M=0, S=0.45`) | Warm varnished oak planks (`ASTC_6x6` / `4x4` normal) |
| `TEX_Brushed_Metal.png` + `_Normal.png` | `MAT_Neutral_Gray` metal (`M=1, S=0.68`) | Tintable brushed steel grain (`ASTC_6x6` / `4x4` normal) |
| `TEX_XRay_Ribs.png` | `#5 Crispy Kittu` (`Kittu_XRaySkeletonBlink`) | Stylized ribcage overlay texture for cyan electrocution blink |
| `TEX_Hamster_Pip.png` | `MAT_Pip_Hamster` + all 12 `MAT_DFX_*` | Upgraded **`512×512` `FilterMode.Bilinear`** (`ASTC_4x4`, Clamp, mips OFF) matching smooth Pip 2×2 UV layout |

> Removed: `TEX_Birthday_Sign.png`, `TEX_BirthdayCake.png`, and 315 duplicate hex-named materials previously under `Assets/_Project/Art/Materials/Kittu/`.

---

## 3. Animation Feel System

### 3.1 Player Procedural Motion (`SqueakPlayer`)
- **Idle:** gentle vertical breathing scale (`±2.5%`).
- **Walk / Sprint:** bouncy hop + Z-axis waddle roll (`15–21 rad/s`).
- **Sneak (`Ctrl/C`):** crouched squash (`scaleY 0.72×`, `scaleXZ 1.14×`) + slow creeping tilt.
- **Chew (`J/E/Click` / Touch `Chew`):** rapid forward nibble oscillation (`26 rad/s`) + transparent mesh-shaped Fresnel highlight (`MeshHighlightFX`) + crumb bursts.

### 3.2 4-Phase Stylized DeathFX (`DeathAnimationPlayer` + `Assets/Shaders/DeathFX/`)
Every death prefab plays **Anticipation (`0–18%`) → Impact (`18–32%`) → Hero Gag (`32–80%`) → Settle (`80–100%`)**, driving shader parameters via `MaterialPropertyBlock` (zero material cloning). See [Assets/Shaders/DeathFX/README.md](Assets/Shaders/DeathFX/README.md).

### 3.3 Deterministic Hazard Motion (`HazardMotionDriver`)
No NavMesh/AI runtime — pure `Time.time` motion for Blender pulse spin (`t ∈ [0.55, 0.88]`), continuous Ceiling Fan spin, Roomba X patrol, Spark Wire flicker, Mouse Trap snap cycle, and Hair Dryer hover bob.

---

## 4. Minimal Showcase HUD & Android Touch Ergonomics (`Assets/Prefabs/UI/PF_ShowcaseHUD.prefab`)

- **No story text, no title card, no letterbox bars, no ending credits.**
- **Safe-Area Layout (`SafeAreaFitter`):** Landscape-only UI padded clear of notches, punch-holes, and gesture navigation bars.
- **Left Thumb Zone:** Virtual joystick (`VirtualJoystick`) for camera-relative movement & pushing.
- **Right Look Zone:** Open screen area feeds `EnhancedTouch` multi-touch right-side camera drag look without stealing joystick or button presses.
- **Right Action Cluster (`TouchActionButton`):** High-contrast, generously spaced **`Sneak`**, **`Sprint`**, **`Chew`**, **`Jump`**, and contextual **`Launch`** buttons sized for thumb reach and rapid alternating input.
- Top-left: compact Showcase mode tag + controls cheat sheet (hidden/simplified on touch).
- Top-right: Fear Heart pulse icon, **DEATHS (12)** log button, **PAUSE** button.
- Bottom-center: contextual **Chew Bar** & **Wheel Charge Gauge** (shown only when interacting).
- Bottom-anchored **Death Overlay**: compact so the animated death prefab stays 100% visible center-screen, with `RETRY` button & `X / 12` count.
- **Death Log Modal:** `3×4` grid covering all 12 DeathFX prefabs.
- **World-Space Signage:** **Dark-backed readable world-space sign cards** (`TextMesh` over dark matte card backing + `ShowcaseBillboard` with distance culling), replacing washed-out raw white `TextMesh` so every puzzle's **Goal + How to Solve**, death shader name, hazard motion label, and prop name stays crisp against bright showroom lighting.

---

## 5. Audio Baseline (`Assets/_Project/Audio/SqueakOut/`)
- **25 layered SFX WAVs (`1.091 MB` total, 32 kHz mono 16-bit PCM, `-1.00 dBFS` peak):** 19 upgraded originals + 6 new game-feel clips (`sfx_footstep_patter`, `sfx_jump_boing`, `sfx_land_soft`, `sfx_plug_click`, `sfx_mouse_snap`, `sfx_ui_tap`).
- Removed **4 story act music loops** (`mus_act1_sunny`, `mus_act2_lullaby`, `mus_act3_kitchen`, `mus_act4_choir`). New music will be scored for the new story later.

---

## 6. Change Log

| Date | Version | Change | By |
| --- | --- | --- | --- |
| 2026-12-24–28 | 1.0–2.0 | Earlier 2.5D and dark-box design specs. | Agent |
| 2026-12-31 | 3.0 | Updated to Prefab-First Showcase visual system: clean showroom lighting, wing color coding, 9 kept textures, 12 DeathFX shaders, minimal 12-slot HUD, 19 kept SFX, and zero story UI. | Agent |
| 2026-12-31 | 3.1 | Added 4 single-pass mobile VFX/highlight shaders (`Assets/Shaders/Effects/`), glossy `TEX_Glue_Amber` + `_Normal`, `TEX_Water_Ripple` + `_Normal`, soft VFX sprites (`SoftPuff`, `WindRibbon`, `Droplet`, `Spark`), `TEX_XRay_Ribs`, upgraded `256×256` Point-filtered `TEX_Hamster_Pip.png`, dark-backed world-space sign cards, ASTC texture standards, and Android Landscape safe-area touch HUD ergonomics. | Agent |
| 2026-12-31 | 3.2 | Wave 5 visual/UI/audio polish: Trilight ambient + warm sun + cool rim fill + radial contact shadows; 10 anti-aliased rounded glassmorphic UI sprites (`Assets/_Project/Art/UI/`, `96.9 KB`, `UI_WheelZones` 0.45..0.78); 3 new seamless PBR surfaces (`Showroom_Floor`, `Wood_Oak`, `Brushed_Metal`) + `TEX_VFX_DustMote`; `TEX_Hamster_Pip` upgraded to `512×512` Bilinear; capped ParticleSystem rigs; 25 layered SFX (`1.091 MB`). | Agent |
