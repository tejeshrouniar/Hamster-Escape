# Hamster Escape — Model Pipeline (Blender 5.3)

Raw user deliveries live in `Assets/ThirdParty/Incoming/HamsterModels/` (never referenced by scenes).
Cleaned, game-ready FBX files are written to `Assets/_Project/Art/...`.

## Re-run (from the repo root)

```powershell
& 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe' -b --factory-startup `
  --python Tools\ModelPipeline\convert_models.py
```

Outputs:
- `Assets/_Project/Art/Characters/Hamster/Models/SM_Hamster_Pip.fbx` + `TEX_Hamster_Pip.png`
- `Assets/_Project/Art/Environment/Props/Models/` — `SM_Carrot.fbx`, `SM_Cucumber.fbx`, `SM_Grapes.fbx`, `SM_Hay_Sheaf.fbx`
- `Assets/_Project/Art/Environment/Cardboard/Models/` — `SM_CardboardBox_Open.fbx`, `SM_CardboardBox_Single.fbx`, `SM_CardboardBox_SingleRectangle.fbx`, `SM_CardboardBox_Stack_A.fbx`, `SM_CardboardBox_Stack_B.fbx`
- `Tools/ModelPipeline/model_report.json` — measured bounds, materials, re-import verification
- `Tools/ModelPipeline/previews/contact_sheet.png` — rendered proof sheet (source: Blender re-import of the exported FBX)

## Conventions applied

- Export: binary FBX, `-Z` forward / `+Y` up, transforms applied (scale 1, rotation 0), pivot at feet/ground centre,
  flat-shaded low-poly facets, custom imported normals cleared.
- Materials: opaque, Principled BSDF, clean `MAT_*` names; Kittu's palette texture is embedded in the FBX **and**
  copied as `TEX_Hamster_Pip.png`.
- Target sizes follow `design_system.md` (1 unit = 1 m, Kittu ≈ 0.6 tall, tile = 0.5 units).

| Output FBX | Source | Final size X×Y×Z (m, Blender) | Notes |
|---|---|---|---|
| `SM_Hamster_Pip` | `Mesh_Hamster.obj` + `Tex_Hamster.png` | 0.92 × 0.50 × 0.58 | Rotated to face +X, squashed 3:1 source body into a chubby Kittu; texture fixed |
| `SM_Carrot` | `carrot.obj` | 0.10 × 0.08 × 0.36 | Standing upright, leaf/root materials cleaned |
| `SM_Cucumber` | `Cucumber_01.obj` | 0.50 × 0.25 × 0.10 | Laid along X, `d 0` materials made opaque |
| `SM_Grapes` | `Grapes_01.obj` | 0.46 × 0.32 × 0.26 | Laid along X with stem at left |
| `SM_Hay_Sheaf` | `Hay.fbx` | 0.51 × 0.52 × 0.75 | Was 0.12 m tall with alpha 0; scaled ×4.2 |
| `SM_CardboardBox_SingleRectangle` | `CardboardBoxes_1.fbx` | 0.90 × 0.67 × 0.47 | Alpha 0 materials fixed, scaled to 0.90 wide |
| `SM_CardboardBox_Single` | `CardboardBoxes_2.fbx` | 0.90 × 0.85 × 0.87 | Alpha 0 materials fixed, scaled to 0.90 wide |
| `SM_CardboardBox_Stack_A` | `CardboardBoxes_3.fbx` | 1.26 × 1.21 × 2.25 | Native size, transforms applied |
| `SM_CardboardBox_Stack_B` | `CardboardBoxes_4.fbx` | 1.42 × 0.99 × 1.75 | Object rotation + scale baked, alpha fixed |
| `SM_CardboardBox_Open` | `cardboardBoxOpen.obj` | 0.67 × 0.38 × 0.51 | Scaled ×1.8, recoloured to match the kraft box palette |

## Unity follow-up

Unity does not understand Blender's Principled materials. On import, remap each FBX's materials to URP 2D-renderer
compatible materials (or assign shared `MAT_*` materials created in Unity) so nothing renders magenta or invisible.

## Generated Missing Models (Blender 5.3.1)

Run from the repo root to regenerate all 9 procedural low-poly FBX props/hazards:

```powershell
& 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe' -b --factory-startup `
  --python Tools\ModelPipeline\generate_missing_models.py
```

Outputs (details in `Tools/ModelPipeline/generated_models_report.json`):
- `Assets/_Project/Art/Characters/HumanHand/Models/SM_HumanHand.fbx`
- `Assets/_Project/Art/Environment/Props/Models/SM_ExerciseWheel.fbx`
- `Assets/_Project/Art/Environment/Props/Models/SM_WaterBottle.fbx`
- `Assets/_Project/Art/Environment/Props/Models/SM_PuzzleGate.fbx`
- `Assets/_Project/Art/Environment/Props/Models/SM_PushableCrate.fbx`
- `Assets/_Project/Art/Environment/Props/Models/SM_SunflowerSeed.fbx`
- `Assets/_Project/Art/Environment/Props/Models/SM_CheckpointLantern.fbx`
- `Assets/_Project/Art/Environment/Props/Models/SM_ExitDoorway.fbx`
- `Assets/_Project/Art/Environment/Props/Models/SM_TapeWedge.fbx`
