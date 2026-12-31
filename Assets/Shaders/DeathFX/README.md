# DeathFX & Transparent Effect Shaders (URP 3D)

All 12 DeathFX shaders in `Assets/Shaders/DeathFX/` and 4 mobile-optimized transparent effect shaders in `Assets/Shaders/Effects/` target **Unity 6000.7.1f1 / URP 17.7.0**, are **SRP Batcher compatible** (`CBUFFER_START(UnityPerMaterial)` matched identically across every pass), and target **Android 60 FPS TBDR (Mali/Adreno)** (`#pragma prefer_hlslcc gles`, `#pragma target 3.0`, single `GetMainLight()` diffuse pass, zero heavy GrabPass/multi-light loops).

## URP 17.7.0 Notes

- **Fog:** All shaders use `#pragma multi_compile_fog` with URP 17.7's `BlendDistanceFog(...)` / `DistanceFogOcclusionFactor(...)` from `DistanceFog.hlsl` (included via `Lighting.hlsl`). In URP 17.7.0, legacy `MixFog`/`ComputeFogFactor` live in `Fog.deprecated.hlsl` and gate on `FOG_*_KEYWORD_DECLARED`, whereas `DistanceFog.hlsl` normalizes keywords cleanly for both `multi_compile_fog` and `dynamic_branch` while saving a vertex-to-fragment interpolator.
- **Shadows:** All 11 opaque DeathFX shaders include a lightweight `ShadowCaster` pass applying the same vertex deformation as `ForwardLit` and matching `CBUFFER_START(UnityPerMaterial)` identically. `Kittu/FadeToDepthFog` and the 4 transparent effect shaders omit `ShadowCaster`.
- **Blender `-90° X` FBX Axis Fix (`_UseZAsUp`):** Because `SM_Hamster_Pip_Forward.fbx` imports with an unbaked `-90° X` child rotation (object `+Z` = visual up, `-Y` = visual forward, `+X` = visual right; measured bounds in anim space: `X [-0.25, 0.25]`, `Y [0, 0.58]` with feet at `0`, `Z [-0.46, +0.46]` with nose at `+0.46`), all axis-deforming DeathFX shaders and `Kittu/XRaySkeletonBlink` expose `[ToggleUI] _UseZAsUp` (default `1.0` for Blender Pip FBXs; set `0.0` for standard Unity Y-up meshes). It uses `[ToggleUI]` (no shader keyword variants) and maps vertices/normals cleanly via `ToAnimSpace`/`FromAnimSpace`.
- **Safe Normalization, Long-Session Precision & Half Math:** All 16 shaders use `SafeNormalize(...)` (eliminating GLES3/Adreno `normalize(0)` NaNs on view dirs, tangents, and `halfVec`), wrap animated `_Time.y` trig/blink/swirl phases in `float` via `frac(...)` (preventing binary16 `half` flicker/stripe freeze after ~64–227s), and clamp `pow(...)` bases with `max(..., 1e-4h)`.
- **Meta Files:** Do not fabricate `.meta` files manually; Unity generates them on AssetDatabase refresh.

---

## DeathFX Shaders (`Assets/Shaders/DeathFX/`)

Each death animation follows four uniform phases: **Anticipation -> Impact -> Hero Gag -> Settle**. All property names driven by `DeathAnimationPlayer.cs` are preserved.

| Story Death | Shader | Key Properties (incl. new) | Passes | Notes |
| --- | --- | --- | --- | --- |
| `#1` Flattened | `Kittu/ComicSquashFlat` | `_ScaleY`, `_NormalFlatten`, `_UseZAsUp` (`1.0`) | `ForwardLit`, `ShadowCaster` | Squashes downward along visual up (`+Z` when `_UseZAsUp=1`), widens XZ, flattens normals upward |
| `#2` Soggy Soup | `Kittu/WetFurDarken` | `_Roughness`, `_Darken` | `ForwardLit`, `ShadowCaster` | `GetMainLight()` specular sheen + damp Fresnel rim |
| `#3` Orbital Splat | `Kittu/SmearStretchTrail` | `_VelocityStretch`, `_StretchDir` (`0,1,0,0`), `_UseZAsUp` (`1.0`) | `ForwardLit`, `ShadowCaster` | Visual-up launch default, smooth asymptotic stretch cap, volume-preserving perpendicular squash + inverse-transpose normal transform |
| `#4` Into the Void | `Kittu/FadeToDepthFog` | `_ClipFade`, `_FogColor` (`0.76,0.75,0.72,1`) | `ForwardLit` (Transparent) | Blends `_FogColor` with `unity_FogColor` when scene fog is enabled |
| `#5` Crispy Kittu | `Kittu/XRaySkeletonBlink` | `_XRayTex` (`[NoScaleOffset]`, default `"black"`), `_FlickerHz`, `_SootTint`, `_UseZAsUp` (`1.0`) | `ForwardLit`, `ShadowCaster` | Projects `_XRayTex` (and procedural skull/eye-sockets/spine/torso-clipped ribs fallback) in anim-space `(X, Z)` when `_UseZAsUp=1` so Pip's 4-quadrant atlas UVs never scramble the skeleton; detects assigned `_XRayTex` via `_XRayTex_TexelSize.z > 8.5`; float-precision blink phase never freezes |
| `#6` Forbidden Snack | `Kittu/CheekPuffThermal` | `_CheekScale`, `_BlushColor`, `_UseZAsUp` (`1.0`) | `ForwardLit`, `ShadowCaster` | Foot-anchored head/cheek mask biased toward Pip's front cheeks (`a.z > 0`) when `_UseZAsUp=1`, with pulsing blush |
| `#7` Popcorn Mode | `Kittu/CaramelToastRamp` | `_AmberColor`, `_ToastFactor` | `ForwardLit`, `ShadowCaster` | World-Y top caramel ramp + subtle heat rim |
| `#8` Strawberry Smoothie | `Kittu/SwirlSilhouetteMask` | `_BaseColor`, `_AngularVel`, `_SwirlAmount`, `_GoreBlend`, `_UseZAsUp` (`1.0`) | `ForwardLit`, `ShadowCaster` | Twists positions & normals around visual vertical axis with wrapped float spin/stripe phase and Pip-height `swirlY` scaling; respects `_BaseColor` in both normal & swirl states |
| `#9` Heart Attack | `Kittu/FreezeOutlineHighContrast` | `_BaseColor` (`1,1,1,1`), `_OutlineColor`, `_ShockAmount`, `_BlastRed` | `ForwardLit`, `ShadowCaster` | Respects `_BaseColor` cleanly in normal state; crisp shock silhouette flash & lit crimson blast |
| `#10` Bookmarked | `Kittu/RibbonBookmarkProp` | `_SquashZ`, `_UseZAsUp` (`1.0`) | `ForwardLit`, `ShadowCaster` | Flattens front-to-back thickness (visual Z) and elongates bookmark height/width |
| `#11` Toxic Spill | `Kittu/ToxicGreenRim` | `_FresnelColor`, `_PulseHz` | `ForwardLit`, `ShadowCaster` | Pulsing toxic green Fresnel rim + subtle tint pulse |
| `#12` Wind Blasted | `Kittu/WindStretchSoot` | `_SootRim`, `_EarFlap`, `_UseZAsUp` (`1.0`) | `ForwardLit`, `ShadowCaster` | Foot-anchored ear/head flutter backward along visual Z with wrapped wind phase |

---

## Transparent Effect Shaders (`Assets/Shaders/Effects/`)

All 4 effect shaders are single-pass transparent (`Blend SrcAlpha OneMinusSrcAlpha`, `ZWrite Off`, `Queue="Transparent"`), SRP Batcher compatible, and fade alpha smoothly with scene distance fog.

| Shader | File | Properties & Defaults | Cull | Purpose |
| --- | --- | --- | --- | --- |
| `Kittu/MeshHighlightURP` | `Effects/Kittu_MeshHighlightURP.shader` | `_BaseColor` (`1,0.78,0.25,0.18`), `_HighlightColor` (`1,0.76,0.18,1`), `_OutlineWidth` (`0.02`), `_FresnelPower` (`2.2`), `_PulseSpeed` (`6.0`), `_Alpha` (`0.55`) | `Back` | Mesh-shaped translucent amber/gold Fresnel rim + gentle world-space extrusion (never a square box). Fresnel is computed in the vertex shader for Android TBDR speed. |
| `Kittu/VacuumVortexURP` | `Effects/Kittu_VacuumVortexURP.shader` | `_BaseColor` (`0.72,0.90,1,0.65`), `_RingColor` (`0.95,0.99,1,1`), `_ScrollSpeed` (`3.5`), `_SwirlTurns` (`3.0`), `_Intensity` (`1.2`), `_Alpha` (`0.42`) | `Off` | Swirling suction cone/funnel fading smoothly at both ends (`smoothstep`) and grazing edges, with integer-quantized seamless spiral airflow rings pulling toward `uv.y = 0`. |
| `Kittu/AirVentStreamURP` | `Effects/Kittu_AirVentStreamURP.shader` | `_BaseColor` (`1,0.30,0.08,0.90`), `_TipColor` (`1,0.78,0.25,0.65`), `_ScrollSpeed` (`2.6`), `_WaveAmp` (`0.08`), `_Alpha` (`0.48`) | `Off` | Rising wavy airflow ribbons/columns for `#7 Heat Vent Updraft` & `HairDryerVent`; smoothly shifts from fiery red-orange to warm golden-amber via `_BaseColor`/`_TipColor`. |
| `Kittu/WaterRippleURP` | `Effects/Kittu_WaterRippleURP.shader` | `_ShallowColor` (`0.38,0.78,0.94,0.75`), `_DeepColor` (`0.08,0.36,0.62,0.95`), `_RippleSpeed` (`1.8`), `_RippleScale` (`8.0`), `_Alpha` (`0.72`) | `Back` | Translucent glossy animated puddle/stream water with concentric + cross ripples, orientation-independent specular sheen, and bright foam-rim highlights. |

---

## Integration Notes for Wave 2 (C# / Materials)

- `MAT_DFX_03_OrbitalSplat.mat` and `MAT_DFX_04_IntotheVoid.mat` currently hold previously serialized values (`_StretchDir = (1,0,0,0)` and `_FogColor = (0.07,0.07,0.09,1)`). Regenerating those materials (or resetting those two properties in code/builder) will pick up the new defaults `(0,1,0,0)` and `(0.76,0.75,0.72,1)`.
- To display a skull-and-ribcage texture during `#5 Crispy Kittu`, assign `Assets/_Project/Art/Textures/SqueakOut/TEX_XRay_Ribs.png` to `_XRayTex` on `MAT_DFX_05_CrispyKittu.mat` (no extra toggle needed). Note: `_XRayTex_TexelSize.z > 8.5` cannot distinguish a solid black placeholder texture larger than 8×8 from black background pixels in a real X-ray sheet; leave `_XRayTex` unassigned to use the procedural fallback.
- When applying `Kittu/ComicSquashFlat`, `Kittu/SmearStretchTrail`, `Kittu/XRaySkeletonBlink`, `Kittu/CheekPuffThermal`, `Kittu/SwirlSilhouetteMask`, `Kittu/RibbonBookmarkProp`, or `Kittu/WindStretchSoot` to standard Unity Y-up meshes (instead of Blender `-90° X` FBXs), set `_UseZAsUp = 0`.
