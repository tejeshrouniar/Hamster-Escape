# Kittu the Hamster — Showcase Map & Prefab Layout (`Level_Main.unity`)

| Field | Value |
| --- | --- |
| Official Game Title | **Kittu the Hamster** (3D Third-Person Horror) |
| Active Scene | **`Assets/_Project/Scenes/Level_Main.unity`** (SOLE scene in Build Settings) |
| Phase | **Prefab-First Showcase + Android 60 FPS Overhaul** — Story & cutscenes removed until prefabs feel great |
| Builder Menu | **`Hamster Escape → Build All Prefabs & Showcase Map (Level_Main)`** (`ShowcaseGymBuilder.cs`) |
| Scale Rule | `1 Unity unit = 1 meter` · Seamless flat showroom floor (`96m × 74m`) · Landscape-only Android target (60 FPS) |
| Last updated | 2026-12-31 |

> All previous story/act zones, intro/ending cutscenes, birthday props, and owner reveal scripts were intentionally removed. Once every prefab, puzzle, animation, death FX, and prop feels great in this showcase map, a new story and cutscenes will be built cleanly on top of these prefabs inside `Level_Main.unity`.

---

## 4-Wing Showcase Layout (`Assets/_Project/Scenes/Level_Main.unity`)

| Wing | World Bounds | Contents |
| --- | --- | --- |
| **Wing 1 — Hub & Movement Gym** | `X = -6..14, Z = -6..6` | Player spawn `(0, 0.06, 0)`, Controls signboard, Demo Reinforced Wall (cannot chew — wobble reject), Jump Steps (`Space`). |
| **Wing 2 — 10 Playable Puzzles** | `X = 18..76, Z = -10..10` | Wide central aisle with 5 bays North (`Z = +5.5`) and 5 bays South (`Z = -5.5`), each holding a reusable `PF_Puzzle_*.prefab` and a **dark-backed readable world-space sign card** (`ShowcaseBillboard`, culled at distance). |
| **Wing 3 — 12 Deaths & 7 Hazards** | `X = -6..58, Z = 14..32` | Row 1 (`Z = 19.8`): **12 live looping DeathFX pedestals** + interactive `DeathShowcasePad` circles (`Z = 16.9`, surface rings on `#2/#4`). Row 2 (`Z = 27.5`): **7 live animated Hazard prefabs**. |
| **Wing 4 — Textures & Props Museum** | `X = -6..74, Z = -15..-30` | **13 Texture, Normal & VFX Swatch boards** (`Z = -15.2`, incl. `TEX_Showroom_Floor`, `TEX_Wood_Oak`, `TEX_Brushed_Metal`, `TEX_Glue_Amber`, `TEX_Water_Ripple`, `TEX_XRay_Ribs`, `512×512` Bilinear `TEX_Hamster_Pip.png`) + **`28×3` museum plinth grid** displaying all **83 kept prop FBXs**. |

---

## Wing 2 — All 10 Puzzle Prefabs & How to Solve

| # | Prefab (`Assets/Prefabs/Puzzles/`) | Pos | How to Solve & Key Visuals |
| --- | --- | --- | --- |
| 1 | `PF_Puzzle_ChewWall` | `(22, 0, +5.5)` | Hold `J / E / Click` (or Touch `Chew`) to chew through 3 stages (`100% → 50% → Hole`); transparent `MeshHighlightFX` Fresnel glow. |
| 2 | `PF_Puzzle_BottleDiversion` | `(34, 0, +5.5)` | Chew visible twine on the real `SM_Bottle_Stand` or take the Yellow Bypass; avoid the `1.50m` porcelain basin (`WaterRippleURP`). No ghost wall. |
| 3 | `PF_Puzzle_WheelLauncher` | `(46, 0, +5.5)` | Approach wheel, spin, and release (`Launch`) inside the **GREEN** gauge zone; grounded forward arc dots lead to target pad. |
| 4 | `PF_Puzzle_PlugInCord` | `(58, 0, +5.5)` | Press `E / J / Chew` to grab Power Plug in Kittu's mouth, drag live cord to the front-faceplate Wall Outlet (rotated `180° Y`) → opens gate. |
| 5 | `PF_Puzzle_VacuumAndCover` | `(70, 0, +5.5)` | Time the vacuum pause window (transparent `VacuumVortexURP` cone + dust ribbons) OR duck inside the ceramic mug `SafeCoverZone`. |
| 6 | `PF_Puzzle_GlueBridge` | `(22, 0, -5.5)` | Push `Foam_Sponge` pad over the high-smoothness glossy amber glue board (`SM_Glue_Trap_Board` + `TEX_Glue_Amber`) to neutralize & cross it. |
| 7 | `PF_Puzzle_HeatVentUpdraft` | `(34, 0, -5.5)` | Chew `SwitchPin` (aligned switch cable) to cool glowing red louver air vent to amber, then ride the `AirVentStreamURP` updraft stream up. |
| 8 | `PF_Puzzle_StealthFoilTV` | `(46, 0, -5.5)` | Hold `Ctrl / C / Sneak` past the centered noisy foil strip and hide behind the un-sunk Spice Box shield from TV static flashes (horizontal LOS check). |
| 9 | `PF_Puzzle_BookBridge` | `(58, 0, -5.5)` | Chew `SM_Book_Rope_Retainer` bracing `PP_Book` to hinge the heavy book down into a walkable bridge. |
| 10 | `PF_Puzzle_SafeHideArch` | `(70, 0, -5.5)` | Duck under the reinforced cardboard tunnel (`SafeCoverZone`) for overhead protection. |

---

## Wing 3 — All 12 Death Animation Prefabs (`Assets/Prefabs/Deaths/`)

Every death prefab uses `DeathAnimationPlayer` (`Anticipation → Impact → Hero Gag → Settle`) paired with its dedicated URP shader from [Assets/Shaders/DeathFX/README.md](Assets/Shaders/DeathFX/README.md).

| # | Prefab | Shader | Pad Trigger Effect |
| --- | --- | --- | --- |
| 1 | `PF_Death_01_Flattened` | `Kittu/ComicSquashFlat` | Vertical squash + flat `SM_Kittu_Splashed` + crimson splash & dust crumbs |
| 2 | `PF_Death_02_SoggySoup` | `Kittu/WetFurDarken` | Flail spin + darken + sink + water splashes + **`WaterRippleURP` surface ring** |
| 3 | `PF_Death_03_OrbitalSplat` | `Kittu/SmearStretchTrail` | Spin launch arc + stretch + flat splat + **bones/skull/blast burst** |
| 4 | `PF_Death_04_IntoTheVoid` | `Kittu/FadeToDepthFog` | Vacuum/Void suction tumble + fog clip fade + **`VacuumVortexURP` surface ring** |
| 5 | `PF_Death_05_CrispyKittu` | `Kittu/XRaySkeletonBlink` | Electric jitter + cyan `TEX_XRay_Ribs` blink + sparks |
| 6 | `PF_Death_06_ForbiddenSnack` | `Kittu/CheekPuffThermal` | Sticky Glue Board trap + cheek puff pulse + belly flop + crumbs |
| 7 | `PF_Death_07_PopcornMode` | `Kittu/CaramelToastRamp` | Triple popcorn hops + caramel toast + soot |
| 8 | `PF_Death_08_StrawberrySmoothie` | `Kittu/SwirlSilhouetteMask` | Escalating crimson vortex spin + berry splash + **bones/skull/blast burst** |
| 9 | `PF_Death_09_HeartAttack` | `Kittu/FreezeOutlineHighContrast` | Startled freeze shock → **BOOM blood & bones/skull burst** |
| 10 | `PF_Death_10_Bookmarked` | `Kittu/RibbonBookmarkProp` | Snap Mouse Trap / Z-axis snap flat + paper flutter + **bones/skull/blast burst** |
| 11 | `PF_Death_11_ToxicSpill` | `Kittu/ToxicGreenRim` | Green pulsing rim + dizzy sway + faint |
| 12 | `PF_Death_12_WindBlasted` | `Kittu/WindStretchSoot` | Gust blowback + pinwheel tumble + ear flap |

## Wing 3 (Row 2) — All 7 Live Animated Hazard Prefabs (`Assets/Prefabs/Hazards/`)

`PF_Hazard_GiantHand` · `PF_Hazard_Blender` (`t ∈ [0.55, 0.88]` pulse spin) · `PF_Hazard_CeilingFan` · `PF_Hazard_RoombaBot` · `PF_Hazard_SparkWire` · `PF_Hazard_MouseTrap` · `PF_Hazard_HairDryerVent`.

---

## Change Log

| Date | Version | Change | By |
| --- | --- | --- | --- |
| 2026-12-31 | 3.1 | Initial 4-wing Prefab-First Showcase layout (`Level_Main.unity`). | Agent |
| 2026-12-31 | 3.2 | Updated Wing 2 (`#2` real `SM_Bottle_Stand` + `1.50m` porcelain basin + visible twine + no ghost wall, `#4` front-faceplate outlet `180° Y`, `#5` transparent vortex cone + dust ribbons, `#6` glossy amber glue board, `#7` red→amber louver air vent + aligned switch cable, `#8` un-sunk spice box + centered foil + horizontal LOS, `#9` `SM_Book_Rope_Retainer` bracing `PP_Book`), Wing 3 (12 DeathFX aligned to showcase hazards, selective bone/skull/blast bursts on `#3/#8/#9/#10`, surface rings on `#2/#4`, 7 live hazards), Wing 4 (`83` FBXs across `28×3` grid + new texture swatches), and dark-backed world sign cards. | Agent |
| 2026-12-31 | 3.3 | Wave 5 polish: Trilight lighting + cool rim fill + ambient drifting dust motes across Wings 1–4; textured `TEX_Showroom_Floor` wing decks + `TEX_Wood_Oak` plinths + `TEX_Brushed_Metal`; 13 texture swatches in Wing 4; `wave5_coords_report.json` exact nozzle alignment (`Vacuum` `(-0.69, 0.24, 0.4)`) + curved `SphereCollider`/`CapsuleCollider` fits; full `ParticleSystem` & 6-new-SFX wiring across Player, Puzzles, Hazards, and `GoreVfxPool`. | Agent |
