# Kittu: The Escapee — Master Level & Map Design Blueprint

| Field | Value |
| --- | --- |
| Game Title | **Kittu: The Escapee** (formerly Squeak Out) |
| Protagonist | **Kittu** (`SM_Hamster_Pip_Forward.fbx` + Point-filtered `TEX_Hamster_Pip.png`) |
| Death Model | **Splashed Kittu** (`SM_Kittu_Splashed.fbx` — flattened golden/cream hamster in crimson blood splash pool) |
| Engine | Unity 6000.7.1f1 (URP 3D Forward Renderer, ACES Tonemapping, Soft Shadows) |
| Core Rule | **1 Signature Death per Map + Active Smashing Giant Hand in EVERY playable map (Maps 1–11)** |

---

## Universal Diorama Layout Template (Maps 01–11)

Every playable map is a crisp, readable, symmetric-guided **10m × 26m** cardboard enclosure (`x = -5..+5`, `z = -3..+23`) so props are always tightly framed on screen with ZERO dead empty desert:

```text
  z = -3  ┌────────── WALL_BACK ──────────┐
          │   [START SAFE ZONE (roofed)]  │  Spawn: (0, 0.04, 0)
  z =  3  ├─── ARCHED ENTRANCE (hollow) ──┤  Hand CANNOT reach inside z < 3!
          │                               │
          │     [LEFT COVER]              │  Hollow Reinforced Cardboard Arch
  z =  8  │            (DEATH TRAP)       │  Signature Map Puzzle (DEAD CENTER!)
          │               [RIGHT COVER]   │  Hollow Reinforced Cardboard Arch
          │                               │
  z = 14  │     [MID COVER ARCH (hollow)] │  Hand actively patrols & smashes
          │                               │  open lanes (z = 4 .. 17)!
          │        (SECONDARY PROP)       │
  z = 18  ├────── WALKABLE RAMP ──────────┤  Optional elevated ledge (flush!)
  z = 21  │     [SM_ExitDoorway FRAME]    │  Real framed glowing doorway!
  z = 23  └────────── WALL_FRONT ─────────┘
```

### Lighting Balance Rules (fixing washed-out orange!)
- Never push `ambient` > `0.42` or `sunIntensity` > `1.20` on warm light colors.
- Floor is always **darker** than walls so golden-cream **Kittu pops cleanly** against the ground.
- Every cutscene camera sits strictly inside `x ∈ [-4.2, +4.2], z ∈ [-2.0, +21.5], y ∈ [0.9, 3.6]` (backed by `SqueakCameraRig` anti-clip `SphereCastNonAlloc`).
- **Exit:** ALWAYS `SM_ExitDoorway.fbx` with glowing doorway plane inside the arch (NO primitive yellow cylinders!).

---

## All 12 Maps

| # | Scene File | Theme / Lighting | Signature Death (#) | Smashing Hand + Puzzle Escape |
| --- | --- | --- | --- | --- |
| 01 | `Map01_BoxTown` | Warm morning (`sun 1.15`, `amb 0.36`, warm kraft shadows) | **#1 Pancake Protocol** | Opening cutscene → chew dry wall (`100%→50%→hole`) at `z=5` → dodge Hand between hollow arches at `z=9.5` & `z=14.5` → Exit Door! |
| 02 | `Map02_LeakyHall` | Damp amber-yellow flicker (`sun 0.62`, `amb 0.24`, flickering bulb) | **#2 Soggy Collapse** | Two dripping bottle nozzles form soggy pools dead-center at `z=9` & `z=14`. Dash past between safe arches while evading the Hand! |
| 03 | `Map03_SpinZone` | Golden-dusk cardboard (`sun 0.95`, `amb 0.32`) | **#3 Orbital Splat** | Spinning Wheel + overhead **Ceiling Fan** blades at `z=11`. Skirt the hazard cone under safe cover while evading the Hand! |
| 04 | `Map04_TapeDecoy` | Uneasy yellow flicker (`sun 0.72`, `amb 0.26`) | **#4 Splintered** | Read the wall grain! Chewable **dry tan** door on the right vs **wet/taped decoy** trap door on the left (`z=9.5`), plus Hand! |
| 05 | `Map05_VacuumHall` | Cold slate-yellow (`sun 0.62`, `amb 0.24`) | **#5 Into The Void** | Sweeping **Vacuum Hose** at `z=11.5`. Duck inside the **hollow Heavy Ceramic Mug** (`(-2.3, 0, 11.5)`) & arches while evading the Hand! |
| 06 | `Map06_SparkAlley` | Dim moody amber + cyan spark glow | **#6 Crispy Nugget** | Crackling **Exposed Copper Wires** block center lanes (`z=9.5`, `z=14`). Follow dry raised bypass planks while evading the Hand! |
| 07 | `Map07_HeatVent` | Warm industrial dark orange | **#7 Popcorn Mode** | **Hair Dryer Heat Vent** blasts cyclic glowing red waves across `z=11.5`. Wait in cover until the heat light turns off, then sprint past the Hand! |
| 08 | `Map08_GlueTrap` | Eerie dim brown-olive | **#8 Forbidden Snack** | Sticky golden **Glue Traps** baited with chocolate chunks (`z=9.5`, `z=14`). Steer wide along dry cardboard edges while dodging the Hand! |
| 09 | `Map09_KitchenBlender` | Cold kitchen blue + pulsing red glow (`TEX_Kitchen_Tile`) | **#9 Strawberry Smoothie** | Kitchen Reveal cutscene! Towering **Blender** + crimson blood splat on tile at `z=10.5`. Skirt wide behind hollow arches while dodging the Hand! |
| 10 | `Map10_QuietTV` | Dark quiet blue, crisp shadows | **#10 Heart Attack** | Retro CRT **Flashing Static TV** at `(-2.8, 0, 11.5)`. Hold **Sneak (`C`)** when screen flashes or shelter under arches to survive the Hand! |
| 11 | `Map11_BookBridge` | Red kitchen glow + blazing window sunbeam | **#11 Bookmark** | Leaning **Giant Dictionary** + **Mouse Trap** at `z=11.5`. Chew the **side support strut** from the safe side to drop it safely, climb ramp to sunlit Exit! |
| 12 | `Map12_BirthdayEnding` | Bright joyful daylight (`sun 1.35`, `amb 0.55`) | **Goofy Ending Twist!** | Giant seed bowl → Hand boops pink party hat onto Kittu → smiling Owner holds **`"HAPPY 1ST BIRTHDAY, KITTU!"`** sign → deadpan kazoo → Roomba bonk stinger! |
