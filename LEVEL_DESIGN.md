# Kittu the Hamster — Master Level & Blueprint Specification

| Field | Value |
| --- | --- |
| Official Game Title | **Kittu the Hamster** (older working names *Squeak Out* / *Nugget* superseded) |
| Protagonist | **Kittu** (`SM_Hamster_Pip_Forward.fbx`, `0.36m × 0.42m × 0.66m`) |
| Death Model | **Splashed Kittu** (`SM_Kittu_Splashed.fbx`) + crimson berry-red decal (`TEX_Blood_Splat.png`) |
| Birthday Sign | **`"HAPPY 1ST BIRTHDAY, KITTU!"`** |
| Target Playtime | 20–25 minutes across 4 Acts, 10 Zones, 10 Unique Deaths |
| Scale Rule | `1 grid square = 1m × 1m` · `1 corridor width ≈ 5× hamster width` · West → East (`+X`) |
| Occlusion Strategy | Unity 6.7 LTS uses **GPU Occlusion Culling** (legacy CPU Occlusion Bake is deprecated). Static architecture uses `StaticEditorFlags.BatchingStatic`. |

---

## Connected Elevation & Zone Table (`Level_Main.unity`)

| Zone | Act | Size (`X × Z`) | World Origin (`X, Y, Z`) | Checkpoint | Deaths | Blueprint Source |
| --- | --- | --- | --- | --- | --- | --- |
| **1A** Cardboard Castle Nursery | 1 | `8m × 6m` | `(0, 0.0, 0)` | `CP-1A` | `#1` Flattened | `01_Act1_Zone1A_Cardboard_Castle_Nursery.png` |
| **1B** Sunroom Box Maze | 1 | `10m × 6m` | `(8, 0.0, 0)` | `CP-1B` | `#3` Orbital Splat | `02_Act1_Zone1B_Sunroom_Box_Maze.png` |
| **2A** Leaky Water-Bottle Tunnel | 2 | `12m × 4m` | `(18, -2.0, 1)` | `CP-2A` | `#2` Soggy Soup | `03_Act2_Zone2A_Water_Bottle_Tunnel.png` |
| **2B** Utility Duct & Vacuum Hall | 2 | `14m × 5m` | `(30, -2.0, 0.5)` | `CP-2B` | `#4` Void, `#5` Crispy | `04_Act2_Zone2B_Utility_Duct_Vacuum_Hall.png` |
| **2C** Pantry Shelf & Heat Vent | 2 | `10m × 5m` | `(44, -2.0, 0.5)` → `+3.5m` | `CP-2C` | `#6` Snack, `#7` Popcorn | `05_Act2_Zone2C_Pantry_Shelf_Heat_Vent.png` |
| **3A** Countertop Blender Maze | 3 | `12m × 6m` | `(54, 3.5, 0)` | `CP-3A` | `#8` Smoothie | `06_Act3_Zone3A_Countertop_Blender_Maze.png` |
| **3B** Silent TV Shelf | 3 | `10m × 5m` | `(66, 3.5, 0.5)` | `CP-3B` | `#9` Heart Attack | `07_Act3_Zone3B_Silent_TV_Shelf.png` |
| **3C** Book-Bridge & Mouse Trap | 3 | `9m × 6m` | `(76, 3.5, 0)` | `CP-3C` | `#10` Bookmarked | `08_Act3_Zone3C_Book_Bridge_Mouse_Trap.png` |
| **4A** Window Sprint Ramp | 4 | `12m × 3m` | `(85, 3.5→4.5, 1.5)` | `CP-4A` | `#1`, `#3` | `09_Act4_Zone4A_Window_Sprint_Ramp.png` |
| **4B** Exterior Birthday Set | 4 | `8m × 6m` | `(110, 4.5, 0)` | None | None (Win!) | `10_Act4_Zone4B_Exterior_Birthday_Set.png` |

---

## 10 Unique Death Cards

| # | Card Title | Subtitle | Zone | Handler |
| --- | --- | --- | --- | --- |
| 1 | `DEATH #1: FLATTENED` | Should have stayed under the arch. | 1A, 4A | Existing Hand slam |
| 2 | `DEATH #2: SOGGY SOUP` | Divert the bottle next time. | 2A | Existing `DrownRoutine()` |
| 3 | `DEATH #3: ORBITAL SPLAT` | Aimed for the window. Hit the blades. | 1B, 4A | `WheelLauncherPuzzle` |
| 4 | `DEATH #4: INTO THE VOID` | Hide in the mug. | 2B | `VacuumCycleZone` (`3s` Pull / `4.5s` Pause) |
| 5 | `DEATH #5: CRISPY KITTU` | Spicy black vine. | 2B | `ChewableProp` / `UniqueDeathTrigger` |
| 6 | `DEATH #6: FORBIDDEN SNACK` | Never trust floor chocolate. | 2C | `UniqueDeathTrigger` |
| 7 | `DEATH #7: POPCORN MODE` | Cool it to amber first. | 2C | `UpdraftLiftZone` |
| 8 | `DEATH #8: STRAWBERRY SMOOTHIE` | Now I match the owner's breakfast. | 3A | `UniqueDeathTrigger` |
| 9 | `DEATH #9: HEART ATTACK` | Too loud. Too spooky. | 3B | `FearMeter` (`+35%/flash` + foil) |
| 10 | `DEATH #10: BOOKMARKED` | Saved your spot on Page 412. | 3C | `UniqueDeathTrigger` |

---

## 5 Story Cutscenes (`CutsceneManager.cs`)

1. **Opening Cutscene (12s, Zone 1A)** — Sleeping Kittu → giant shadow & Hand → *"Okay. No more morning pets..."* → **`KITTU THE HAMSTER`** title card.
2. **Act 2 Intro (8s, Zone 2A)** — Flickering yellow bulb, distorted lullaby, dripping bottle → *"Great. I fell behind the boxes..."*
3. **Act 3 Kitchen Reveal (10s, Zone 3A)** — Blender + red smoothie streaks + Hand slam → *"Wait... is that red juice inside a glass tornado machine?!"*
4. **Act 4 Pre-Launch Chase (8s, Zone 4A)** — Frantic ramp toward sunlit window → *"One brittle flap. One thick tunnel. One last wheel."*
5. **Zone 4B Goofy Ending (18s)** — Pillow bounce → Seed Bowl → Party Hat boop → **`CAM_1_WideReveal`** (`Owner` + `"HAPPY 1ST BIRTHDAY, KITTU!"` + strawberry smoothie cup) → **`CAM_2_CrashZoom`** + flat kazoo → 8s Credits → 3s `Roomba_Bot` bonk stinger!
