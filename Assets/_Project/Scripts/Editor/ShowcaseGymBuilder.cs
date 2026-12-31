using System.Collections.Generic;
using System.IO;
using HamsterEscape.GameSystems;
using HamsterEscape.Puzzles;
using HamsterEscape.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HamsterEscape.Editor
{
    /// <summary>
    /// Prefab-first showcase builder for Kittu the Hamster (3D Third-Person Horror).
    /// Configures Android URP &amp; texture importers, builds clean shader/particle materials and
    /// reusable procedural VFX meshes, Player prefab, 12 DeathFX animation prefabs, 7 Hazard prefabs,
    /// 10 playable Puzzle prefabs, all kept Prop prefabs, Android+Desktop HUD prefab, and the 4-wing
    /// Showcase Map inside Assets/_Project/Scenes/Level_Main.unity.
    /// </summary>
    public static class ShowcaseGymBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Level_Main.unity";
        private const string LegacyLevelAsset = "Assets/_Project/Data/Levels/Level_3D_Horror_Box.asset";
        private const string PostFxPath = "Assets/_Project/Settings/Kittu/PostFX_LevelMain.asset";

        private const string GenDir = "Assets/Models/Generated/";
        private const string PolyDir = "Assets/Models/PolyPizza/";
        private const string EnvPropsDir = "Assets/_Project/Art/Environment/Props/Models/";
        private const string TexDir = "Assets/_Project/Art/Textures/SqueakOut/";
        private const string AudDir = "Assets/_Project/Audio/SqueakOut/";
        private const string MeshDir = "Assets/_Project/Art/Meshes/";
        private const string PipFbxPath = "Assets/Models/Generated/SM_Hamster_Pip_Forward.fbx";
        private const string PipTexPath = "Assets/_Project/Art/Characters/Hamster/Textures/TEX_Hamster_Pip.png";
        private const string SplashedFbxPath = "Assets/Models/Generated/SM_Kittu_Splashed.fbx";

        private const string MatShowDir = "Assets/_Project/Art/Materials/Showcase/";
        private const string MatTexDir = "Assets/_Project/Art/Materials/Textures/";
        private const string MatDfxDir = "Assets/_Project/Art/Materials/DeathFX/";

        private const string PrefabPlayerDir = "Assets/Prefabs/Player/";
        private const string PrefabDeathDir = "Assets/Prefabs/Deaths/";
        private const string PrefabHazardDir = "Assets/Prefabs/Hazards/";
        private const string PrefabPuzzleDir = "Assets/Prefabs/Puzzles/";
        private const string PrefabPropDir = "Assets/Prefabs/Props/";
        private const string PrefabUiDir = "Assets/Prefabs/UI/";

        private const string VacuumConeMeshPath = MeshDir + "MS_VacuumCone.asset";
        private const string AirVentColMeshPath = MeshDir + "MS_AirVentColumn.asset";
        private const string WaterDiscMeshPath = MeshDir + "MS_WaterDisc.asset";

        private static readonly string[] DeathShaderNames =
        {
            "Kittu/ComicSquashFlat",
            "Kittu/WetFurDarken",
            "Kittu/SmearStretchTrail",
            "Kittu/FadeToDepthFog",
            "Kittu/XRaySkeletonBlink",
            "Kittu/CheekPuffThermal",
            "Kittu/CaramelToastRamp",
            "Kittu/SwirlSilhouetteMask",
            "Kittu/FreezeOutlineHighContrast",
            "Kittu/RibbonBookmarkProp",
            "Kittu/ToxicGreenRim",
            "Kittu/WindStretchSoot"
        };

        private static readonly string[] DeathSfxFiles =
        {
            "sfx_hand_slam.wav",
            "sfx_water_drip.wav",
            "sfx_wheel_spin.wav",
            "sfx_vacuum_roar.wav",
            "sfx_electric_zap.wav",
            "sfx_glue_squelch.wav",
            "sfx_hairdryer_pop.wav",
            "sfx_blender_whir.wav",
            "sfx_tv_scare.wav",
            "sfx_book_slam.wav",
            "sfx_glue_squelch.wav",
            "sfx_hairdryer_pop.wav"
        };

        private static readonly string[] PushableNames =
        {
            "SM_Pushable_Cork", "SM_Pushable_Foam_Sponge", "SM_Pushable_Glass_Marble",
            "SM_Pushable_Jam_Jar_Lid", "SM_Pushable_Rubber_Eraser", "SM_Pushable_Soda_Cap",
            "SM_Pushable_Sugar_Cube", "SM_Pushable_Sunflower_Seed"
        };

        private class Palette
        {
            public Material FloorMain;
            public Material FloorAlt;
            public Material FloorPuzzle;
            public Material FloorDeath;
            public Material FloorHazard;
            public Material FloorProps;
            public Material Plinth;
            public Material WallTrim;
            public Material MeshHighlight;
            public Material VacuumVortex;
            public Material AirVentRed;
            public Material AirVentAmber;
            public Material WaterRipple;
            public Material GlueAmber;
            public Material SignCardBg;
            public Material SocketIdle;
            public Material SocketSolved;
            public Material GlueSticky;
            public Material GlueBridged;
            public Material HeatRed;
            public Material HeatAmber;
            public Material WarningShadow;
            public Material PipHamster;
            public Material BloodDecal;
            public Material CardboardDry;
            public Material CardboardWet;
            public Material CardboardReinforced;
            public Material KitchenTile;
            public Material TvStatic;
            public Material BloodSwatch;
            public Material WaterRippleSwatch;
            public Material XRayRibsSwatch;
            public Material AccentGold;
            public Material AccentTeal;
            public Material AccentCoral;
            public Material NeutralGray;
            public Material CordOff;
            public Material CordOn;
            public Material ParticleSoft;
            public Material VfxSoftPuff;
            public Material VfxWindRibbon;
            public Material VfxDroplet;
            public Material VfxSpark;
            public Material VfxToxicPuff;
            public Material VfxFireSmoke;
            public Material[] DeathFx = new Material[DeathCatalog.TotalDeaths];
        }

        private class ProceduralMeshes
        {
            public Mesh VacuumCone;
            public Mesh AirVentColumn;
            public Mesh WaterDisc;
        }

        private class HudRefs
        {
            public GameObject Root;
            public GameObject GameplayHud;
            public Text ModeHintLabel;
            public GameObject ChewUiRoot;
            public Image ChewFill;
            public Text ChewPrompt;
            public GameObject WheelGaugeRoot;
            public Image WheelGaugeFill;
            public RectTransform WheelGaugeNeedle;
            public Text WheelPrompt;
            public GameObject FearBarRoot;
            public Image FearBarFill;
            public Text WarningText;
            public Image HeartIcon;
            public GameObject PausePanel;
            public Button PauseBtn;
            public Button ResumeBtn;
            public Button RestartBtn;
            public Button MuteBtn;
            public Text MuteLabel;
            public Button TouchToggleBtn;
            public Text TouchToggleLabel;
            public Slider SensSlider;
            public GameObject DeathOverlay;
            public Text DeathTitle;
            public Text DeathSubtitle;
            public Text DeathProgress;
            public Button RetryBtn;
            public Button DeathLogToggle;
            public Button DeathLogClose;
            public GameObject DeathLogPanel;
            public Image[] DeathLogSlots;
            public Text[] DeathLogLabels;
            public GameObject TouchControlsRoot;
            public VirtualJoystick Joystick;
            public TouchActionButton ChewBtn;
            public TouchActionButton JumpBtn;
            public TouchActionButton SneakBtn;
            public TouchActionButton SprintBtn;
            public TouchActionButton LaunchBtn;
        }

        [MenuItem("Hamster Escape/Build All Prefabs & Showcase Map (Level_Main)")]
        public static void BuildAll()
        {
            EnsureFolder(MatShowDir);
            EnsureFolder(MatTexDir);
            EnsureFolder(MatDfxDir);
            EnsureFolder(MeshDir);
            EnsureFolder(PrefabPlayerDir);
            EnsureFolder(PrefabDeathDir);
            EnsureFolder(PrefabHazardDir);
            EnsureFolder(PrefabPuzzleDir);
            EnsureFolder(PrefabPropDir);
            EnsureFolder(PrefabUiDir);
            EnsureFolder("Assets/_Project/Settings/Kittu");

            SqueakOutRendererSetup.Ensure3DRenderer();
            AndroidUrpSetup.EnsureAndroidUrp();
            DefaultAssetsCreator.CreateAll();
            if (AssetDatabase.LoadAssetAtPath<Object>(LegacyLevelAsset) != null)
            {
                AssetDatabase.DeleteAsset(LegacyLevelAsset);
            }

            ConfigureWave1Textures();
            ProceduralMeshes meshes = EnsureProceduralMeshes();
            Palette pal = BuildMaterials();
            List<string> propPrefabs = BuildAllPropPrefabs(pal);
            GameObject playerPrefab = BuildPlayerPrefab(pal);
            GameObject[] deathPrefabs = BuildDeathPrefabs(pal);
            Dictionary<string, GameObject> hazardPrefabs = BuildHazardPrefabs(pal, meshes);
            Dictionary<string, GameObject> puzzlePrefabs = BuildPuzzlePrefabs(pal, meshes);
            BuildShowcaseScene(pal, meshes, playerPrefab, deathPrefabs, hazardPrefabs, puzzlePrefabs, propPrefabs);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                $"[ShowcaseGymBuilder] DONE | Deaths={deathPrefabs.Length} | Hazards={hazardPrefabs.Count} | " +
                $"Puzzles={puzzlePrefabs.Count} | Props={propPrefabs.Count} | Scene={ScenePath}");
        }

        // ---------------------------------------------------------------------
        // TEXTURE IMPORTERS & PROCEDURAL VFX MESH ASSETS
        // ---------------------------------------------------------------------
        private static void ConfigureWave1Textures()
        {
            ConfigureTexImporter(TexDir + "TEX_Glue_Amber_Normal.png", TextureImporterType.NormalMap, false, false, TextureWrapMode.Repeat, true, 512, TextureImporterFormat.ASTC_4x4);
            ConfigureTexImporter(TexDir + "TEX_Water_Ripple_Normal.png", TextureImporterType.NormalMap, false, false, TextureWrapMode.Repeat, true, 512, TextureImporterFormat.ASTC_4x4);

            ConfigureTexImporter(TexDir + "TEX_Glue_Amber.png", TextureImporterType.Default, true, false, TextureWrapMode.Repeat, true, 512, TextureImporterFormat.ASTC_6x6);
            ConfigureTexImporter(TexDir + "TEX_Water_Ripple.png", TextureImporterType.Default, true, false, TextureWrapMode.Repeat, true, 512, TextureImporterFormat.ASTC_6x6);

            ConfigureTexImporter(TexDir + "TEX_VFX_Droplet.png", TextureImporterType.Default, true, true, TextureWrapMode.Clamp, false, 256, TextureImporterFormat.ASTC_6x6);
            ConfigureTexImporter(TexDir + "TEX_VFX_SoftPuff.png", TextureImporterType.Default, true, true, TextureWrapMode.Clamp, false, 256, TextureImporterFormat.ASTC_6x6);
            ConfigureTexImporter(TexDir + "TEX_VFX_WindRibbon.png", TextureImporterType.Default, true, true, TextureWrapMode.Clamp, false, 256, TextureImporterFormat.ASTC_6x6);
            ConfigureTexImporter(TexDir + "TEX_VFX_Spark.png", TextureImporterType.Default, true, true, TextureWrapMode.Clamp, false, 256, TextureImporterFormat.ASTC_4x4);
            ConfigureTexImporter(TexDir + "TEX_XRay_Ribs.png", TextureImporterType.Default, true, true, TextureWrapMode.Clamp, false, 256, TextureImporterFormat.ASTC_4x4);

            // Preserve crisp point-filtered character atlas for Pip.
            var pipImp = AssetImporter.GetAtPath(PipTexPath) as TextureImporter;
            if (pipImp != null)
            {
                bool dirty = false;
                if (pipImp.filterMode != FilterMode.Point) { pipImp.filterMode = FilterMode.Point; dirty = true; }
                if (pipImp.mipmapEnabled) { pipImp.mipmapEnabled = false; dirty = true; }
                if (dirty) pipImp.SaveAndReimport();
            }
        }

        private static void ConfigureTexImporter(
            string path,
            TextureImporterType type,
            bool srgb,
            bool alphaIsTransparency,
            TextureWrapMode wrap,
            bool mipmaps,
            int androidMaxSize,
            TextureImporterFormat androidFormat)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;

            bool dirty = false;
            if (ti.textureType != type) { ti.textureType = type; dirty = true; }
            if (ti.sRGBTexture != srgb) { ti.sRGBTexture = srgb; dirty = true; }
            if (type != TextureImporterType.NormalMap && ti.alphaIsTransparency != alphaIsTransparency)
            {
                ti.alphaIsTransparency = alphaIsTransparency;
                dirty = true;
            }
            if (ti.wrapMode != wrap) { ti.wrapMode = wrap; dirty = true; }
            if (ti.mipmapEnabled != mipmaps) { ti.mipmapEnabled = mipmaps; dirty = true; }

            TextureImporterPlatformSettings ps = ti.GetPlatformTextureSettings("Android");
            if (!ps.overridden || ps.maxTextureSize != androidMaxSize || ps.format != androidFormat)
            {
                ps.name = "Android";
                ps.overridden = true;
                ps.maxTextureSize = androidMaxSize;
                ps.format = androidFormat;
                ti.SetPlatformTextureSettings(ps);
                dirty = true;
            }

            if (dirty) ti.SaveAndReimport();
        }

        private static ProceduralMeshes EnsureProceduralMeshes()
        {
            return new ProceduralMeshes
            {
                VacuumCone = BuildAndSaveConeMesh(VacuumConeMeshPath, "MS_VacuumCone", 0.26f, 0.86f, 2.0f, 20, 4),
                AirVentColumn = BuildAndSaveVentColumnMesh(AirVentColMeshPath, "MS_AirVentColumn", 0.62f, 0.84f, 2.6f, 20, 6),
                WaterDisc = BuildAndSaveDiscMesh(WaterDiscMeshPath, "MS_WaterDisc", 1.0f, 24)
            };
        }

        /// <summary>Open tapered cone along +X: v=0 at nozzle mouth (x=0), v=1 at wide intake (x=length).</summary>
        private static Mesh BuildAndSaveConeMesh(string assetPath, string meshName, float rBase, float rTip, float length, int segs, int rings)
        {
            int stride = segs + 1;
            int vertCount = (rings + 1) * stride;
            var verts = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var tris = new List<int>(rings * segs * 6);

            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float x = v * length;
                float rad = Mathf.Lerp(rBase, rTip, v);
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    int idx = r * stride + s;
                    verts[idx] = new Vector3(x, Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int i0 = r * stride + s;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    tris.Add(i1); tris.Add(i3); tris.Add(i2);
                }
            }

            return SaveOrUpdateMeshAsset(assetPath, meshName, verts, uvs, tris.ToArray());
        }

        /// <summary>Open flared vertical column along +Y: v=0 anchored at grate (y=0), v=1 dissolving at top.</summary>
        private static Mesh BuildAndSaveVentColumnMesh(string assetPath, string meshName, float rBottom, float rTop, float height, int segs, int rings)
        {
            int stride = segs + 1;
            int vertCount = (rings + 1) * stride;
            var verts = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var tris = new List<int>(rings * segs * 6);

            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float y = v * height;
                float rad = Mathf.Lerp(rBottom, rTop, v);
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    int idx = r * stride + s;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int i0 = r * stride + s;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            }

            return SaveOrUpdateMeshAsset(assetPath, meshName, verts, uvs, tris.ToArray());
        }

        /// <summary>Flat XZ circular disc with UVs mapped cleanly 0..1 around center (0.5, 0.5) for radial ripples.</summary>
        private static Mesh BuildAndSaveDiscMesh(string assetPath, string meshName, float radius, int segs)
        {
            var verts = new Vector3[segs + 1];
            var uvs = new Vector2[segs + 1];
            var tris = new int[segs * 3];
            verts[0] = Vector3.zero;
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int s = 0; s < segs; s++)
            {
                float ang = (s / (float)segs) * Mathf.PI * 2f;
                float c = Mathf.Cos(ang);
                float sn = Mathf.Sin(ang);
                verts[s + 1] = new Vector3(c * radius, 0f, sn * radius);
                uvs[s + 1] = new Vector2(0.5f + c * 0.5f, 0.5f + sn * 0.5f);

                int curr = s + 1;
                int next = ((s + 1) % segs) + 1;
                tris[s * 3] = 0;
                tris[s * 3 + 1] = next;
                tris[s * 3 + 2] = curr;
            }

            return SaveOrUpdateMeshAsset(assetPath, meshName, verts, uvs, tris);
        }

        private static Mesh SaveOrUpdateMeshAsset(string assetPath, string meshName, Vector3[] verts, Vector2[] uvs, int[] tris)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = meshName };
                mesh.vertices = verts;
                mesh.uv = uvs;
                mesh.triangles = tris;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, assetPath);
            }
            else
            {
                mesh.Clear();
                mesh.name = meshName;
                mesh.vertices = verts;
                mesh.uv = uvs;
                mesh.triangles = tris;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
            }

            return mesh;
        }

        // ---------------------------------------------------------------------
        // MATERIALS
        // ---------------------------------------------------------------------
        private static Palette BuildMaterials()
        {
            var p = new Palette
            {
                FloorMain = MakeLit(MatShowDir + "MAT_Floor_Main.mat", new Color(0.24f, 0.25f, 0.28f), 0.18f),
                FloorAlt = MakeLit(MatShowDir + "MAT_Floor_Alt.mat", new Color(0.18f, 0.19f, 0.22f), 0.16f),
                FloorPuzzle = MakeLit(MatShowDir + "MAT_Floor_Puzzle.mat", new Color(0.18f, 0.30f, 0.34f), 0.22f),
                FloorDeath = MakeLit(MatShowDir + "MAT_Floor_Death.mat", new Color(0.32f, 0.16f, 0.19f), 0.22f),
                FloorHazard = MakeLit(MatShowDir + "MAT_Floor_Hazard.mat", new Color(0.38f, 0.26f, 0.14f), 0.22f),
                FloorProps = MakeLit(MatShowDir + "MAT_Floor_Props.mat", new Color(0.26f, 0.24f, 0.22f), 0.18f),
                Plinth = MakeLit(MatShowDir + "MAT_Plinth.mat", new Color(0.84f, 0.82f, 0.78f), 0.24f),
                WallTrim = MakeLit(MatShowDir + "MAT_Wall_Trim.mat", new Color(0.34f, 0.32f, 0.30f), 0.15f),
                SocketIdle = MakeLit(MatShowDir + "MAT_Socket_Idle.mat", new Color(0.95f, 0.56f, 0.16f), 0.3f, new Color(0.9f, 0.45f, 0.1f), 0.8f),
                SocketSolved = MakeLit(MatShowDir + "MAT_Socket_Solved.mat", new Color(0.22f, 0.86f, 0.36f), 0.35f, new Color(0.15f, 0.85f, 0.3f), 1.2f),
                GlueSticky = MakeLit(MatShowDir + "MAT_Glue_Sticky.mat", new Color(0.95f, 0.72f, 0.18f), 0.82f),
                GlueBridged = MakeLit(MatShowDir + "MAT_Glue_Bridged.mat", new Color(0.56f, 0.82f, 0.54f), 0.22f),
                HeatRed = MakeLit(MatShowDir + "MAT_Heat_Red.mat", new Color(0.95f, 0.20f, 0.14f), 0.4f, new Color(1.0f, 0.18f, 0.1f), 2.4f),
                HeatAmber = MakeLit(MatShowDir + "MAT_Heat_Amber.mat", new Color(1.0f, 0.78f, 0.26f), 0.35f, new Color(1.0f, 0.72f, 0.2f), 1.4f),
                WarningShadow = MakeLit(MatShowDir + "MAT_Warning_Shadow.mat", new Color(0.06f, 0.04f, 0.06f), 0.05f),
                AccentGold = MakeLit(MatShowDir + "MAT_Accent_Gold.mat", new Color(0.96f, 0.76f, 0.28f), 0.42f),
                AccentTeal = MakeLit(MatShowDir + "MAT_Accent_Teal.mat", new Color(0.24f, 0.78f, 0.74f), 0.35f),
                AccentCoral = MakeLit(MatShowDir + "MAT_Accent_Coral.mat", new Color(0.92f, 0.34f, 0.34f), 0.35f),
                NeutralGray = MakeLit(MatShowDir + "MAT_Neutral_Gray.mat", new Color(0.62f, 0.63f, 0.66f), 0.22f),
                CordOff = MakeLit(MatShowDir + "MAT_Cord_Off.mat", new Color(0.14f, 0.14f, 0.16f), 0.45f),
                CordOn = MakeLit(MatShowDir + "MAT_Cord_On.mat", new Color(0.22f, 0.96f, 0.48f), 0.4f, new Color(0.18f, 0.95f, 0.42f), 1.8f),
                CardboardDry = MakeTexLit(MatTexDir + "MAT_TEX_Cardboard_Dry.mat", "TEX_Cardboard_Dry.png", "TEX_Cardboard_Dry_Normal.png", 0.14f),
                CardboardWet = MakeTexLit(MatTexDir + "MAT_TEX_Cardboard_Wet.mat", "TEX_Cardboard_Wet.png", "TEX_Cardboard_Wet_Normal.png", 0.68f),
                CardboardReinforced = MakeTexLit(MatTexDir + "MAT_TEX_Cardboard_Reinforced.mat", "TEX_Cardboard_Reinforced.png", null, 0.25f),
                KitchenTile = MakeTexLit(MatTexDir + "MAT_TEX_Kitchen_Tile.mat", "TEX_Kitchen_Tile.png", null, 0.55f),
                TvStatic = MakeTexLit(MatTexDir + "MAT_TEX_TV_Static.mat", "TEX_TV_Static.png", null, 0.22f, Color.white, 1.8f),
                BloodSwatch = MakeTexLit(MatTexDir + "MAT_TEX_Blood_Splat.mat", "TEX_Blood_Splat.png", null, 0.45f),
                GlueAmber = MakeTexLit(MatShowDir + "MAT_GlueAmber.mat", "TEX_Glue_Amber.png", "TEX_Glue_Amber_Normal.png", 0.90f),
                WaterRippleSwatch = MakeTexLit(MatTexDir + "MAT_TEX_Water_Ripple.mat", "TEX_Water_Ripple.png", "TEX_Water_Ripple_Normal.png", 0.88f),
                XRayRibsSwatch = MakeTexLit(MatTexDir + "MAT_TEX_XRay_Ribs.mat", "TEX_XRay_Ribs.png", null, 0.20f, new Color(0.45f, 0.92f, 1.0f), 0.7f)
            };

            if (p.GlueAmber != null && p.GlueAmber.HasProperty("_BaseColor"))
            {
                p.GlueAmber.SetColor("_BaseColor", new Color(1.0f, 0.94f, 0.82f));
                EditorUtility.SetDirty(p.GlueAmber);
            }

            // Custom URP Effect Shader Materials (exact verbatim property names!)
            p.MeshHighlight = MakeCustomMat(MatShowDir + "MAT_MeshHighlight.mat", "Kittu/MeshHighlightURP", null, new Color(1.0f, 0.78f, 0.25f, 0.18f), 0.0f);
            if (p.MeshHighlight != null)
            {
                SetMatColor(p.MeshHighlight, "_HighlightColor", new Color(1.0f, 0.76f, 0.18f, 1.0f));
                SetMatFloat(p.MeshHighlight, "_OutlineWidth", 0.02f);
                SetMatFloat(p.MeshHighlight, "_FresnelPower", 2.2f);
                SetMatFloat(p.MeshHighlight, "_PulseSpeed", 6.0f);
                SetMatFloat(p.MeshHighlight, "_Alpha", 0.55f);
                EditorUtility.SetDirty(p.MeshHighlight);
            }

            p.VacuumVortex = MakeCustomMat(MatShowDir + "MAT_VacuumVortex.mat", "Kittu/VacuumVortexURP", null, new Color(0.72f, 0.90f, 1.0f, 0.65f), 0.0f);
            if (p.VacuumVortex != null)
            {
                SetMatColor(p.VacuumVortex, "_RingColor", new Color(0.95f, 0.99f, 1.0f, 1.0f));
                SetMatFloat(p.VacuumVortex, "_ScrollSpeed", 3.5f);
                SetMatFloat(p.VacuumVortex, "_SwirlTurns", 3.0f);
                SetMatFloat(p.VacuumVortex, "_Intensity", 1.2f);
                SetMatFloat(p.VacuumVortex, "_Alpha", 0.42f);
                EditorUtility.SetDirty(p.VacuumVortex);
            }

            p.AirVentRed = MakeCustomMat(MatShowDir + "MAT_AirVentRed.mat", "Kittu/AirVentStreamURP", null, new Color(1.0f, 0.30f, 0.08f, 0.90f), 0.0f);
            if (p.AirVentRed != null)
            {
                SetMatColor(p.AirVentRed, "_TipColor", new Color(1.0f, 0.72f, 0.20f, 0.65f));
                SetMatFloat(p.AirVentRed, "_ScrollSpeed", 2.8f);
                SetMatFloat(p.AirVentRed, "_WaveAmp", 0.09f);
                SetMatFloat(p.AirVentRed, "_Alpha", 0.52f);
                EditorUtility.SetDirty(p.AirVentRed);
            }

            p.AirVentAmber = MakeCustomMat(MatShowDir + "MAT_AirVentAmber.mat", "Kittu/AirVentStreamURP", null, new Color(1.0f, 0.74f, 0.18f, 0.78f), 0.0f);
            if (p.AirVentAmber != null)
            {
                SetMatColor(p.AirVentAmber, "_TipColor", new Color(1.0f, 0.94f, 0.52f, 0.52f));
                SetMatFloat(p.AirVentAmber, "_ScrollSpeed", 1.55f);
                SetMatFloat(p.AirVentAmber, "_WaveAmp", 0.05f);
                SetMatFloat(p.AirVentAmber, "_Alpha", 0.36f);
                EditorUtility.SetDirty(p.AirVentAmber);
            }

            p.WaterRipple = MakeCustomMat(MatShowDir + "MAT_WaterRipple.mat", "Kittu/WaterRippleURP", null, Color.white, 0.0f);
            if (p.WaterRipple != null)
            {
                SetMatColor(p.WaterRipple, "_ShallowColor", new Color(0.38f, 0.78f, 0.94f, 0.75f));
                SetMatColor(p.WaterRipple, "_DeepColor", new Color(0.08f, 0.36f, 0.62f, 0.95f));
                SetMatFloat(p.WaterRipple, "_RippleSpeed", 1.8f);
                SetMatFloat(p.WaterRipple, "_RippleScale", 8.0f);
                SetMatFloat(p.WaterRipple, "_Alpha", 0.72f);
                EditorUtility.SetDirty(p.WaterRipple);
            }

            // World-space dark translucent sign card background for crisp readable labels.
            p.SignCardBg = MakeCustomMat(MatShowDir + "MAT_SignCardBg.mat", "Universal Render Pipeline/Unlit", null, new Color(0.07f, 0.08f, 0.11f, 0.84f), 0.0f);
            if (p.SignCardBg != null)
            {
                ConfigureTransparentUnlit(p.SignCardBg, false, 2995);
                EditorUtility.SetDirty(p.SignCardBg);
            }

            // Soft transparent particle materials (zero opaque white squares!).
            p.ParticleSoft = MakeParticleMat(MatShowDir + "MAT_Particle_Soft.mat", "TEX_VFX_SoftPuff.png", Color.white, false);
            p.VfxSoftPuff = MakeParticleMat(MatShowDir + "MAT_VFX_SoftPuff.mat", "TEX_VFX_SoftPuff.png", new Color(0.95f, 0.93f, 0.90f, 0.85f), false);
            p.VfxWindRibbon = MakeParticleMat(MatShowDir + "MAT_VFX_WindRibbon.mat", "TEX_VFX_WindRibbon.png", new Color(0.94f, 0.98f, 1.0f, 0.82f), false);
            p.VfxDroplet = MakeParticleMat(MatShowDir + "MAT_VFX_Droplet.mat", "TEX_VFX_Droplet.png", new Color(0.36f, 0.82f, 1.0f, 0.92f), false);
            p.VfxSpark = MakeParticleMat(MatShowDir + "MAT_VFX_Spark.mat", "TEX_VFX_Spark.png", new Color(0.68f, 0.96f, 1.0f, 1.0f), true);
            p.VfxToxicPuff = MakeParticleMat(MatShowDir + "MAT_VFX_ToxicPuff.mat", "TEX_VFX_SoftPuff.png", new Color(0.40f, 0.94f, 0.34f, 0.88f), false);
            p.VfxFireSmoke = MakeParticleMat(MatShowDir + "MAT_VFX_FireSmoke.mat", "TEX_VFX_SoftPuff.png", new Color(1.0f, 0.48f, 0.14f, 0.88f), false);

            // Dedicated Pip hamster material (Point filter preserved for crisp texture!)
            Texture2D pipTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PipTexPath);
            if (pipTex != null)
            {
                pipTex.filterMode = FilterMode.Point;
            }
            p.PipHamster = MakeCustomMat(MatShowDir + "MAT_Pip_Hamster.mat", "Universal Render Pipeline/Lit", pipTex, Color.white, 0.15f);

            // Alpha-clipped blood decal material for GoreVfxPool
            Texture2D bloodTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "TEX_Blood_Splat.png");
            p.BloodDecal = MakeCustomMat(MatShowDir + "MAT_Blood_Decal.mat", "HamsterEscape/BloodDecal2D", bloodTex, Color.white, 0.5f);
            if (p.BloodDecal != null)
            {
                if (p.BloodDecal.HasProperty("_AlphaClip")) p.BloodDecal.SetFloat("_AlphaClip", 1f);
                if (p.BloodDecal.HasProperty("_Cutoff")) p.BloodDecal.SetFloat("_Cutoff", 0.30f);
                p.BloodDecal.EnableKeyword("_ALPHATEST_ON");
                EditorUtility.SetDirty(p.BloodDecal);
            }

            // 12 dedicated DeathFX shader materials with explicit resets for #3, #4, #5!
            Texture2D xrayTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "TEX_XRay_Ribs.png");
            for (int i = 0; i < DeathCatalog.TotalDeaths; i++)
            {
                DeathInfo info = DeathCatalog.All[i];
                string matPath = $"{MatDfxDir}MAT_DFX_{info.Number:00}_{info.ShortName.Replace(" ", "")}.mat";
                Color tint = info.Id == DeathId.StrawberrySmoothie ? new Color(0.92f, 0.06f, 0.12f) : Color.white;
                Material m = MakeCustomMat(matPath, DeathShaderNames[i], pipTex, tint, 0.2f);
                if (m != null)
                {
                    if (info.Id == DeathId.OrbitalSplat && m.HasProperty("_StretchDir"))
                    {
                        m.SetVector("_StretchDir", new Vector4(0f, 1f, 0f, 0f));
                        EditorUtility.SetDirty(m);
                    }
                    else if (info.Id == DeathId.IntoTheVoid && m.HasProperty("_FogColor"))
                    {
                        m.SetColor("_FogColor", new Color(0.76f, 0.75f, 0.72f, 1f));
                        EditorUtility.SetDirty(m);
                    }
                    else if (info.Id == DeathId.CrispyNugget && xrayTex != null && m.HasProperty("_XRayTex"))
                    {
                        m.SetTexture("_XRayTex", xrayTex);
                        EditorUtility.SetDirty(m);
                    }
                }
                p.DeathFx[i] = m;
            }

            return p;
        }

        // ---------------------------------------------------------------------
        // PREFABS: PROPS
        // ---------------------------------------------------------------------
        private static List<string> BuildAllPropPrefabs(Palette pal)
        {
            var outPaths = new List<string>();
            var pushSet = new HashSet<string>(PushableNames);

            string[] folders = { GenDir, PolyDir, EnvPropsDir };
            for (int f = 0; f < folders.Length; f++)
            {
                if (!Directory.Exists(folders[f])) continue;
                string[] fbxFiles = Directory.GetFiles(folders[f], "*.fbx");
                System.Array.Sort(fbxFiles);
                for (int i = 0; i < fbxFiles.Length; i++)
                {
                    string assetPath = fbxFiles[i].Replace("\\", "/");
                    string name = Path.GetFileNameWithoutExtension(assetPath);
                    GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                    if (src == null) continue;

                    var root = new GameObject(name);
                    GameObject vis = (GameObject)PrefabUtility.InstantiatePrefab(src, root.transform);
                    vis.name = "Mesh";
                    StripColliders(vis);
                    if (name == "SM_Hamster_Pip_Forward")
                    {
                        ApplyMaterialRecursive(vis, pal.PipHamster);
                    }

                    if (pushSet.Contains(name))
                    {
                        Bounds b = GetBounds(vis);
                        BoxCollider col = root.AddComponent<BoxCollider>();
                        col.center = b.center;
                        col.size = new Vector3(Mathf.Max(0.25f, b.size.x), Mathf.Max(0.25f, b.size.y), Mathf.Max(0.25f, b.size.z));
                        root.AddComponent<PushableProp>().Configure(name.Replace("SM_Pushable_", ""));
                    }

                    string outPath = $"{PrefabPropDir}{name}.prefab";
                    PrefabUtility.SaveAsPrefabAsset(root, outPath);
                    Object.DestroyImmediate(root);
                    outPaths.Add(outPath);
                }
            }

            return outPaths;
        }

        // ---------------------------------------------------------------------
        // PREFAB: PLAYER
        // ---------------------------------------------------------------------
        private static GameObject BuildPlayerPrefab(Palette pal)
        {
            var root = new GameObject("PF_Kittu_Player");
            root.tag = "Player";
            CharacterController cc = root.AddComponent<CharacterController>();
            cc.height = 0.56f;
            cc.radius = 0.24f;
            cc.center = new Vector3(0f, 0.28f, 0f);
            cc.stepOffset = 0.28f;

            var visPivot = new GameObject("VisualRoot");
            visPivot.transform.SetParent(root.transform, false);
            GameObject pip = InstantiateModel(PipFbxPath, visPivot.transform, pal.PipHamster);
            if (pip != null)
            {
                pip.name = "Pip_Mesh";
                pip.transform.localScale = Vector3.one * 0.95f;
            }

            SqueakPlayer sp = root.AddComponent<SqueakPlayer>();
            sp.Configure(null, visPivot.transform);

            string path = PrefabPlayerDir + "PF_Kittu_Player.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------------------------------------------------------------------
        // PREFABS: 12 DEATH ANIMATIONS
        // ---------------------------------------------------------------------
        private static GameObject[] BuildDeathPrefabs(Palette pal)
        {
            var arr = new GameObject[DeathCatalog.TotalDeaths];
            for (int i = 0; i < DeathCatalog.TotalDeaths; i++)
            {
                DeathInfo info = DeathCatalog.All[i];
                string fileName = $"PF_Death_{info.Number:00}_{info.ShortName.Replace(" ", "")}";
                var root = new GameObject(fileName);
                var animRoot = new GameObject("AnimRoot");
                animRoot.transform.SetParent(root.transform, false);

                // #1 Flattened uses flat splashed Kittu keeping its clean embedded materials!
                bool useSplashedMesh = info.Id == DeathId.PancakeProtocol;
                string modelPath = useSplashedMesh ? SplashedFbxPath : PipFbxPath;
                Material mat = useSplashedMesh ? null : pal.DeathFx[i];
                GameObject mesh = InstantiateModel(modelPath, animRoot.transform, mat);
                if (mesh != null)
                {
                    mesh.name = "DeathMesh";
                    mesh.transform.localScale = useSplashedMesh ? new Vector3(1.18f, 1.0f, 1.18f) : Vector3.one * 0.95f;
                }

                // Built-in crimson blood splash decal quad for #1, #3, #8, #9, #10!
                bool hasGoreBurst = info.Id == DeathId.OrbitalSplat ||
                                    info.Id == DeathId.StrawberrySmoothie ||
                                    info.Id == DeathId.HeartAttack ||
                                    info.Id == DeathId.Bookmark;

                GameObject decalQuad = null;
                if (info.Id == DeathId.PancakeProtocol || hasGoreBurst)
                {
                    decalQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    decalQuad.name = "BloodSplashDecal";
                    decalQuad.transform.SetParent(root.transform, false);
                    decalQuad.transform.localPosition = new Vector3(0f, 0.018f, info.Id == DeathId.OrbitalSplat ? 0.35f : 0f);
                    decalQuad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    float sz = info.Id == DeathId.StrawberrySmoothie ? 1.85f : 1.55f;
                    decalQuad.transform.localScale = new Vector3(sz, sz, 1f);
                    Object.DestroyImmediate(decalQuad.GetComponent<Collider>());
                    decalQuad.GetComponent<Renderer>().sharedMaterial = pal.BloodDecal;
                    decalQuad.SetActive(false);
                }

                // Selective cartoon bone + skull explosion children for #3, #8, #9, #10!
                Transform[] bones = null;
                Transform skull = null;
                if (hasGoreBurst)
                {
                    bones = new Transform[6];
                    for (int b = 0; b < 6; b++)
                    {
                        GameObject bg = InstantiateModel(GenDir + "SM_Bone_Chunk.fbx", root.transform, null);
                        if (bg == null) bg = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                        bg.name = $"Bone_{b}";
                        bg.transform.SetParent(root.transform, false);
                        bg.transform.localScale = Vector3.one * 0.9f;
                        StripColliders(bg);
                        bg.SetActive(false);
                        bones[b] = bg.transform;
                    }

                    GameObject sk = InstantiateModel(GenDir + "SM_Skull_Cartoon.fbx", root.transform, null);
                    if (sk != null)
                    {
                        sk.name = "Skull_Cartoon";
                        sk.transform.localScale = Vector3.one * 1.05f;
                        StripColliders(sk);
                        sk.SetActive(false);
                        skull = sk.transform;
                    }
                }

                DeathAnimationPlayer dap = root.AddComponent<DeathAnimationPlayer>();
                dap.Configure(info.Id, animRoot.transform, info.TotalSeconds, false, decalQuad, bones, skull);

                string path = $"{PrefabDeathDir}{fileName}.prefab";
                arr[i] = PrefabUtility.SaveAsPrefabAsset(root, path);
                Object.DestroyImmediate(root);
            }

            return arr;
        }

        // ---------------------------------------------------------------------
        // PREFABS: 7 ANIMATED HAZARDS
        // ---------------------------------------------------------------------
        private static Dictionary<string, GameObject> BuildHazardPrefabs(Palette pal, ProceduralMeshes meshes)
        {
            var map = new Dictionary<string, GameObject>();

            // 1. Giant Hand
            {
                var r = new GameObject("PF_Hazard_GiantHand");
                InstantiateModel(GenDir + "SM_Giant_Hand_Hero.fbx", r.transform, null);
                var shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                shadow.name = "WarningShadow";
                shadow.transform.SetParent(r.transform, false);
                shadow.transform.localPosition = new Vector3(0f, -4.5f, 0f);
                shadow.transform.localScale = new Vector3(2.2f, 0.02f, 2.2f);
                Object.DestroyImmediate(shadow.GetComponent<Collider>());
                shadow.GetComponent<Renderer>().sharedMaterial = pal.WarningShadow;
                r.AddComponent<HandFlattenHazardBridge>();
                map["GiantHand"] = SavePrefab(r, PrefabHazardDir + "PF_Hazard_GiantHand.prefab");
            }

            // 2. Blender
            {
                var r = new GameObject("PF_Hazard_Blender");
                InstantiateModel(PolyDir + "PP_KitchenBlender.fbx", r.transform, null);
                var bladePivot = new GameObject("BladeSpinPivot");
                bladePivot.transform.SetParent(r.transform, false);
                bladePivot.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                blade.transform.SetParent(bladePivot.transform, false);
                blade.transform.localScale = new Vector3(0.68f, 0.05f, 0.14f);
                Object.DestroyImmediate(blade.GetComponent<Collider>());
                blade.GetComponent<Renderer>().sharedMaterial = pal.NeutralGray;
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "DangerRing";
                ring.transform.SetParent(r.transform, false);
                ring.transform.localPosition = new Vector3(0f, 0.03f, 0f);
                ring.transform.localScale = new Vector3(1.5f, 0.02f, 1.5f);
                Object.DestroyImmediate(ring.GetComponent<Collider>());
                ring.GetComponent<Renderer>().sharedMaterial = pal.HeatRed;
                var col = r.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 0.6f, 0f);
                col.size = new Vector3(1.2f, 1.2f, 1.2f);
                r.AddComponent<BlenderTrap>().ConfigureVisual(bladePivot.transform, ring);
                map["Blender"] = SavePrefab(r, PrefabHazardDir + "PF_Hazard_Blender.prefab");
            }

            // 3. Ceiling Fan
            {
                var r = new GameObject("PF_Hazard_CeilingFan");
                var pivot = new GameObject("FanPivot");
                pivot.transform.SetParent(r.transform, false);
                InstantiateModel(PolyDir + "PP_CeilingFan.fbx", pivot.transform, null);
                var col = r.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 0.25f, 0f);
                col.size = new Vector3(2.5f, 0.9f, 2.5f);
                r.AddComponent<CeilingFanHazard>().Configure(pivot.transform, 320f, Clip("sfx_wheel_spin.wav"));
                map["CeilingFan"] = SavePrefab(r, PrefabHazardDir + "PF_Hazard_CeilingFan.prefab");
            }

            // 4. Roomba Bot
            {
                var r = new GameObject("PF_Hazard_RoombaBot");
                var mover = new GameObject("PatrolBody");
                mover.transform.SetParent(r.transform, false);
                InstantiateModel(GenDir + "SM_Roomba_Bot.fbx", mover.transform, null);
                var col = mover.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 0.24f, 0f);
                col.size = new Vector3(1.38f, 0.56f, 1.38f);
                mover.AddComponent<RoombaHazard>().Configure(2.0f, 4.5f, Clip("sfx_roomba_bonk.wav"));
                map["RoombaBot"] = SavePrefab(r, PrefabHazardDir + "PF_Hazard_RoombaBot.prefab");
            }

            // 5. Spark Wire (soft additive spark cross-quad + particles + shadowless point light!)
            {
                var r = new GameObject("PF_Hazard_SparkWire");
                InstantiateModel(GenDir + "SM_Exposed_Wire_Spark.fbx", r.transform, null);
                var sparkRoot = new GameObject("SparkFlash");
                sparkRoot.transform.SetParent(r.transform, false);
                sparkRoot.transform.localPosition = new Vector3(0f, 0.24f, 0f);
                MakeCrossQuad(sparkRoot.transform, "Glow", 0.52f, pal.VfxSpark);
                MakeSoftParticles(r.transform, "SparkParticles", new Vector3(0f, 0.22f, 0f), new Color(0.65f, 0.96f, 1.0f, 1.0f), 1.6f, 14f, 0.24f, 0.42f, 0.24f, pal.VfxSpark, Quaternion.Euler(-90f, 0f, 0f));

                Light l = MakePointLight(r.transform, "SparkLight", new Vector3(0f, 0.35f, 0f), new Color(0.35f, 0.92f, 1.0f), 4.0f, 2.0f);
                r.AddComponent<HazardMotionDriver>().Configure(HazardMotionDriver.MotionKind.SparkPulse, 0f, 0f, 2.6f, sparkRoot, l);
                var col = r.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 0.35f, 0f);
                col.size = new Vector3(1.1f, 0.8f, 1.1f);
                r.AddComponent<ExposedWireTrap>();
                map["SparkWire"] = SavePrefab(r, PrefabHazardDir + "PF_Hazard_SparkWire.prefab");
            }

            // 6. Mouse Trap (upgraded oak + copper springs + hinged SnapBar slamming +165 deg)
            {
                var r = new GameObject("PF_Hazard_MouseTrap");
                GameObject trapMesh = InstantiateModel(GenDir + "SM_MouseTrap_Snap.fbx", r.transform, null);
                Transform snapBar = trapMesh != null ? FindChildByName(trapMesh.transform, "MouseTrap_SnapBar") : null;
                var col = r.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 0.35f, 0.1f);
                col.size = new Vector3(1.75f, 0.75f, 2.35f);
                r.AddComponent<MouseTrapHazard>().Configure(snapBar, Clip("sfx_book_slam.wav"), 165f);
                map["MouseTrap"] = SavePrefab(r, PrefabHazardDir + "PF_Hazard_MouseTrap.prefab");
            }

            // 7. Hair Dryer Vent (AirVentRed translucent column + soft fire smoke + wind ribbons!)
            {
                var r = new GameObject("PF_Hazard_HairDryerVent");
                InstantiateModel(GenDir + "SM_Hair_Dryer_Vent.fbx", r.transform, null);
                Light l = MakePointLight(r.transform, "HeatLight", new Vector3(0f, 0.55f, 0f), new Color(1.0f, 0.30f, 0.12f), 4.8f, 8.0f);

                var blastGroup = new GameObject("HeatBlastVisual");
                blastGroup.transform.SetParent(r.transform, false);
                MakeMeshVisual(blastGroup.transform, "HeatStreamColumn", meshes.AirVentColumn, pal.AirVentRed, new Vector3(0f, 0.30f, 0f), Vector3.one);
                MakeSoftParticles(blastGroup.transform, "HeatEmbers", new Vector3(0f, 0.32f, 0f), new Color(1f, 0.42f, 0.12f, 0.85f), 2.8f, 22f, 0.42f, 0.88f, 0.50f, pal.VfxFireSmoke, Quaternion.Euler(-90f, 0f, 0f));
                MakeSoftParticles(blastGroup.transform, "HeatWindRibbons", new Vector3(0f, 0.38f, 0f), new Color(1f, 0.78f, 0.36f, 0.65f), 3.4f, 12f, 0.45f, 0.72f, 0.48f, pal.VfxWindRibbon, Quaternion.Euler(-90f, 0f, 0f));

                var col = r.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 0.55f, 0f);
                col.size = new Vector3(1.65f, 1.15f, 1.65f);
                r.AddComponent<HairDryerVentTrap>().ConfigureVisual(l, blastGroup, null, Clip("sfx_hairdryer_pop.wav"));
                map["HairDryerVent"] = SavePrefab(r, PrefabHazardDir + "PF_Hazard_HairDryerVent.prefab");
            }

            return map;
        }

        // ---------------------------------------------------------------------
        // PREFABS: 10 COMPLETE PLAYABLE PUZZLES
        // ---------------------------------------------------------------------
        private static Dictionary<string, GameObject> BuildPuzzlePrefabs(Palette pal, ProceduralMeshes meshes)
        {
            var map = new Dictionary<string, GameObject>();
            AudioClip chewClip = Clip("sfx_chew_crunch.wav");
            AudioClip ripClip = Clip("sfx_cardboard_rip.wav");
            AudioClip thudClip = Clip("sfx_reinforced_thud.wav");
            AudioClip wheelClip = Clip("sfx_wheel_spin.wav");
            AudioClip roarClip = Clip("sfx_vacuum_roar.wav");
            AudioClip staticClip = Clip("sfx_tv_scare.wav");
            AudioClip bookClip = Clip("sfx_book_slam.wav");
            AudioClip dripClip = Clip("sfx_water_drip.wav");
            AudioClip zapClip = Clip("sfx_electric_zap.wav");

            // 1. Chew Wall (3-stage with transparent Fresnel MeshHighlightFX!)
            {
                var r = new GameObject("PF_Puzzle_ChewWall");
                GameObject s100 = InstantiateModel(GenDir + "SM_Cardboard_Wall_Dry.fbx", r.transform, pal.CardboardDry);
                GameObject s50 = InstantiateModel(GenDir + "SM_Cardboard_Wall_Dry_50.fbx", r.transform, pal.CardboardDry);
                GameObject s0 = InstantiateModel(GenDir + "SM_Cardboard_Wall_Dry_Hole.fbx", r.transform, pal.CardboardDry);
                if (s50 != null) s50.SetActive(false);
                if (s0 != null) s0.SetActive(false);
                MeshHighlightFX hiFx = AttachMeshHighlight(s100, pal.MeshHighlight, new Color(1.0f, 0.76f, 0.18f, 1.0f));
                BoxCollider col = r.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.9f, 0f);
                col.size = new Vector3(2.0f, 1.8f, 0.25f);
                AudioSource aud = r.AddComponent<AudioSource>();
                aud.spatialBlend = 1f;
                r.AddComponent<CardboardChewSystem>().Configure(
                    CardboardChewSystem.WallKind.DryChewable, s100, s50, s0, col, null, aud, chewClip, ripClip, thudClip, hiFx);
                map["ChewWall"] = SavePrefab(r, PrefabPuzzleDir + "PF_Puzzle_ChewWall.prefab");
            }

            // 2. Bottle Diversion (SM_Bottle_Stand + translucent rippling pool + droplet redirect into basin, NO ghost wall!)
            {
                var r = new GameObject("PF_Puzzle_BottleDiversion");
                InstantiateModel(GenDir + "SM_Bottle_Stand.fbx", r.transform, null, new Vector3(0f, 0f, 0.3f));

                var pivot = new GameObject("BottleSwingPivot");
                pivot.transform.SetParent(r.transform, false);
                pivot.transform.localPosition = new Vector3(0f, 1.95f, 0.3f);
                GameObject bottle = InstantiateModel(EnvPropsDir + "SM_WaterBottle.fbx", pivot.transform, null, new Vector3(0f, -0.5f, 0f));
                if (bottle != null)
                {
                    Bounds bb = GetBounds(bottle);
                    float offsetFromPivot = (pivot.transform.position.y - 0.08f) - bb.max.y;
                    bottle.transform.localPosition += new Vector3(0f, offsetFromPivot, 0f);
                }

                InstantiateModel(GenDir + "SM_Ceramic_Water_Basin.fbx", r.transform, null, new Vector3(1.25f, 0f, 0.3f));
                var basinDripTarget = new GameObject("BasinDripTarget");
                basinDripTarget.transform.SetParent(r.transform, false);
                basinDripTarget.transform.localPosition = new Vector3(1.25f, 0.29f, 0.3f);

                // Falling water droplet stream positioned over danger puddle; BottleDiversionPuzzle lerps it to basinDripTarget!
                GameObject dripGo = MakeSoftParticles(
                    r.transform, "WaterDripStream", new Vector3(-0.95f, 1.05f, 0.3f),
                    new Color(0.32f, 0.80f, 1.0f, 0.92f), 2.7f, 18f, 0.16f, 0.55f, 0.06f,
                    pal.VfxDroplet, Quaternion.Euler(90f, 0f, 0f));
                ParticleSystem dripPs = dripGo.GetComponent<ParticleSystem>();

                // Translucent rippling puddle disc with tall lethal trigger collider.
                GameObject puddle = MakeMeshVisual(r.transform, "WetDecoyPool", meshes.WaterDisc, pal.WaterRipple, new Vector3(-0.95f, 0.03f, 0.3f), new Vector3(1.05f, 1f, 1.05f));
                Renderer puddleRend = puddle.GetComponent<Renderer>();
                BoxCollider pCol = puddle.AddComponent<BoxCollider>();
                pCol.isTrigger = true;
                pCol.center = new Vector3(0f, 1.6f, 0f);
                pCol.size = new Vector3(1.75f, 3.2f, 1.75f);
                LeakyBottleTrap leakyTrap = puddle.AddComponent<LeakyBottleTrap>();

                // Visible twine tie with MeshHighlightFX (distinct Done object for s0!).
                var twine = new GameObject("Chew_TwineTie");
                twine.transform.SetParent(r.transform, false);
                twine.transform.localPosition = new Vector3(0f, 0.25f, -0.55f);
                GameObject twVis = InstantiateModel(GenDir + "SM_Twine_Tie.fbx", twine.transform, pal.AccentGold);
                MeshHighlightFX twHiFx = AttachMeshHighlight(twVis, pal.MeshHighlight, new Color(1.0f, 0.78f, 0.18f, 1.0f));
                var twDone = new GameObject("Done");
                twDone.transform.SetParent(twine.transform, false);
                twDone.SetActive(false);
                BoxCollider twCol = twine.AddComponent<BoxCollider>();
                twCol.center = new Vector3(0f, 0.45f, 0f);
                twCol.size = new Vector3(0.75f, 1.0f, 0.75f);

                BottleDiversionPuzzle bdp = r.AddComponent<BottleDiversionPuzzle>();
                bdp.Configure(pivot.transform, puddle.transform, dripClip, leakyTrap, dripPs, basinDripTarget.transform, puddleRend);
                ChewableProp cp = twine.AddComponent<ChewableProp>();
                cp.Configure("CHEW TWINE -> DIVERT BOTTLE", twVis, twVis, twDone, twCol, null, false, true, false, chewClip, ripClip, thudClip, true, 1.1f, twHiFx);
                UnityEventTools.AddVoidPersistentListener(cp.OnChewedThrough, bdp.DivertToBasin);
                map["BottleDiversion"] = SavePrefab(r, PrefabPuzzleDir + "PF_Puzzle_BottleDiversion.prefab");
            }

            // 3. Wheel Launcher (faces +Z, subtle green/gold Fresnel on WheelDrum!)
            {
                var r = new GameObject("PF_Puzzle_WheelLauncher");
                var orient = new GameObject("WheelOrient");
                orient.transform.SetParent(r.transform, false);
                orient.transform.localPosition = new Vector3(0f, 0.79f, 0f);
                orient.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                var pivot = new GameObject("SeesawPivot");
                pivot.transform.SetParent(orient.transform, false);
                pivot.transform.localPosition = Vector3.zero;
                InstantiateModel(EnvPropsDir + "SM_ExerciseWheel_Stand.fbx", pivot.transform, pal.NeutralGray, Vector3.zero);
                var drum = new GameObject("WheelDrum");
                drum.transform.SetParent(pivot.transform, false);
                drum.transform.localPosition = Vector3.zero;
                GameObject wheelMesh = InstantiateModel(EnvPropsDir + "SM_ExerciseWheel.fbx", drum.transform, pal.AccentGold);
                AttachMeshHighlight(wheelMesh, pal.MeshHighlight, new Color(0.42f, 0.96f, 0.50f, 0.65f), true);

                for (int d = 1; d <= 5; d++)
                {
                    float u = d / 6f;
                    var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    dot.name = $"ArcDot_{d}";
                    dot.transform.SetParent(r.transform, false);
                    dot.transform.localPosition = new Vector3(0f, 0.35f + Mathf.Sin(u * Mathf.PI) * 1.9f, u * 3.1f);
                    dot.transform.localScale = Vector3.one * 0.14f;
                    Object.DestroyImmediate(dot.GetComponent<Collider>());
                    dot.GetComponent<Renderer>().sharedMaterial = pal.SocketSolved;
                }

                MakeBox(r.transform, "TargetLandingPad", new Vector3(0f, 0.10f, 3.1f), new Vector3(1.6f, 0.20f, 1.6f), pal.SocketSolved, true);
                MakeBox(r.transform, "TargetRing", new Vector3(0f, 0.21f, 3.1f), new Vector3(0.9f, 0.04f, 0.9f), pal.Plinth, false);
                var landing = new GameObject("SafeLanding");
                landing.transform.SetParent(r.transform, false);
                landing.transform.localPosition = new Vector3(0f, 0.24f, 3.1f);

                WheelLauncherPuzzle wlp = r.AddComponent<WheelLauncherPuzzle>();
                wlp.Configure(false, drum.transform, pivot.transform, landing.transform, null, null, null, null, null, wheelClip, 2.0f);
                map["WheelLauncher"] = SavePrefab(r, PrefabPuzzleDir + "PF_Puzzle_WheelLauncher.prefab");
            }

            // 4. Plug-In Cord (outlet rotated 180° Y so faceplate faces -Z; exact slot & LED coords!)
            {
                var r = new GameObject("PF_Puzzle_PlugInCord");
                var anchor = new GameObject("CordJunctionBox");
                anchor.transform.SetParent(r.transform, false);
                anchor.transform.localPosition = new Vector3(-2.1f, 0.35f, -0.5f);
                MakeBox(anchor.transform, "Box", Vector3.zero, new Vector3(0.55f, 0.70f, 0.55f), pal.NeutralGray, true);

                GameObject plug = InstantiateModel(GenDir + "SM_Power_Plug.fbx", r.transform, null, new Vector3(-1.3f, 0f, -0.5f));
                if (plug != null) plug.name = "PowerPlug_CarryMe";
                else plug = MakeBox(r.transform, "PowerPlug_CarryMe", new Vector3(-1.3f, 0.15f, -0.5f), new Vector3(0.38f, 0.28f, 0.55f), pal.AccentGold, false);
                MeshHighlightFX plugHiFx = AttachMeshHighlight(plug, pal.MeshHighlight, new Color(1.0f, 0.78f, 0.18f, 1.0f));

                var outlet = new GameObject("WallOutletSocket");
                outlet.transform.SetParent(r.transform, false);
                outlet.transform.localPosition = new Vector3(1.5f, 0f, 0.7f);
                var outletOrient = new GameObject("OutletOrient");
                outletOrient.transform.SetParent(outlet.transform, false);
                outletOrient.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                InstantiateModel(GenDir + "SM_Wall_Outlet_Socket.fbx", outletOrient.transform, null);

                var ledBulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ledBulb.name = "SocketLedBulb";
                ledBulb.transform.SetParent(outlet.transform, false);
                ledBulb.transform.localPosition = new Vector3(0f, 1.39f, -0.18f);
                ledBulb.transform.localScale = Vector3.one * 0.20f;
                Object.DestroyImmediate(ledBulb.GetComponent<Collider>());
                ledBulb.GetComponent<Renderer>().sharedMaterial = pal.HeatRed;

                var sockPt = new GameObject("PlugInsertTarget");
                sockPt.transform.SetParent(outlet.transform, false);
                sockPt.transform.localPosition = new Vector3(0f, 0.47f, -0.625f);
                sockPt.transform.localRotation = Quaternion.identity;

                GameObject gate = MakeBox(r.transform, "PoweredGate", new Vector3(2.8f, 0.9f, 0.55f), new Vector3(1.6f, 1.8f, 0.24f), pal.CardboardReinforced, true);

                var cordGo = new GameObject("LivePowerCord");
                cordGo.transform.SetParent(r.transform, false);
                LineRenderer lr = cordGo.AddComponent<LineRenderer>();
                lr.startWidth = 0.08f;
                lr.endWidth = 0.08f;
                lr.sharedMaterial = pal.CordOff;
                lr.useWorldSpace = true;

                r.AddComponent<MouthCarryProp>().Configure(
                    plug.transform, anchor.transform, sockPt.transform, lr,
                    ledBulb.GetComponent<Renderer>(), pal.SocketSolved, pal.CordOn, gate,
                    null, thudClip, zapClip, new Vector3(0f, 0.15f, -0.52f), Vector3.zero, 2.3f, plugHiFx);
                map["PlugInCord"] = SavePrefab(r, PrefabPuzzleDir + "PF_Puzzle_PlugInCord.prefab");
            }

            // 5. Vacuum & Safe Mug Cover (orient wrapper aims +Z nozzle straight +X; translucent vortex cone + wind ribbons!)
            {
                var r = new GameObject("PF_Puzzle_VacuumAndCover");
                var hoseOrient = new GameObject("HoseOrient");
                hoseOrient.transform.SetParent(r.transform, false);
                hoseOrient.transform.localPosition = new Vector3(-1.8f, 0f, 0.4f);
                // Unity left-handed +90° Y rotates nozzle mouth (+Z) straight along +X suction lane!
                hoseOrient.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                InstantiateModel(GenDir + "SM_Vacuum_Hose.fbx", hoseOrient.transform, null, Vector3.zero);

                // Subtle thin lane floor indicator (no thick opaque brick!).
                MakeBox(r.transform, "SuctionLaneMat", new Vector3(0.25f, 0.012f, 0.4f), new Vector3(2.2f, 0.02f, 1.4f), pal.FloorAlt, false);

                // Translucent vortex cone extending from nozzle mouth (-0.72, 0.36, 0.4) to (+1.28, 0.36, 0.4).
                GameObject cone = MakeMeshVisual(r.transform, "SuctionVisual", meshes.VacuumCone, pal.VacuumVortex, new Vector3(-0.72f, 0.36f, 0.4f), Vector3.one);

                // Inward wind-ribbon particles blowing -X straight into nozzle mouth!
                GameObject suctionPsGo = MakeSoftParticles(
                    r.transform, "SuctionVortex", new Vector3(1.25f, 0.42f, 0.4f),
                    new Color(0.92f, 0.98f, 1.0f, 0.80f), 2.5f, 20f, 0.34f, 0.78f, 0.56f,
                    pal.VfxWindRibbon, Quaternion.Euler(0f, -90f, 0f));

                Light l = MakePointLight(r.transform, "VacStatusLight", new Vector3(-1.5f, 1.6f, 0.4f), new Color(0.24f, 0.82f, 1.0f), 5.5f, 6.0f);
                AudioSource aud = r.AddComponent<AudioSource>();
                aud.spatialBlend = 1f;
                r.AddComponent<VacuumCycleZone>().Configure(
                    hoseOrient.transform, cone, l, aud, roarClip,
                    new Vector3(2.6f, 1.5f, 2.2f), suctionPsGo.GetComponent<ParticleSystem>());

                var mug = new GameObject("SafeMugCover");
                mug.transform.SetParent(r.transform, false);
                mug.transform.localPosition = new Vector3(1.6f, 0f, -0.8f);
                InstantiateModel(GenDir + "SM_Heavy_Mug_Cover.fbx", mug.transform, null);
                BoxCollider mCol = mug.AddComponent<BoxCollider>();
                mCol.isTrigger = true;
                mCol.center = new Vector3(0f, 0.55f, 0f);
                mCol.size = new Vector3(1.3f, 1.1f, 1.3f);
                mug.AddComponent<SafeCoverZone>();
                map["VacuumAndCover"] = SavePrefab(r, PrefabPuzzleDir + "PF_Puzzle_VacuumAndCover.prefab");
            }

            // 6. Glue Bridge (SM_Glue_Trap_Board with glossy honey-amber MAT_GlueAmber + highlighted sponge!)
            {
                var r = new GameObject("PF_Puzzle_GlueBridge");
                GameObject board = InstantiateModel(GenDir + "SM_Glue_Trap_Board.fbx", r.transform, null, new Vector3(0.45f, 0f, 0f));
                Renderer dedicatedGlueRend = ApplyMaterialToSlot(board, "Glue_Amber", pal.GlueAmber);

                var glueTriggerGo = new GameObject("StickyGlueStrip");
                glueTriggerGo.transform.SetParent(r.transform, false);
                glueTriggerGo.transform.localPosition = new Vector3(0.45f, 0f, 0f);
                BoxCollider gCol = glueTriggerGo.AddComponent<BoxCollider>();
                gCol.isTrigger = true;
                gCol.center = new Vector3(0f, 2.2f, 0f);
                gCol.size = new Vector3(2.05f, 4.5f, 1.85f);

                Renderer visualSwapRend = dedicatedGlueRend;
                if (visualSwapRend == null)
                {
                    // Fallback surface overlay so bridged swap never turns the red/kraft cardboard tray green.
                    GameObject padOverlay = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    padOverlay.name = "GlueSurfaceOverlay";
                    padOverlay.transform.SetParent(glueTriggerGo.transform, false);
                    padOverlay.transform.localPosition = new Vector3(0f, 0.095f, 0f);
                    padOverlay.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    padOverlay.transform.localScale = new Vector3(1.66f, 1.46f, 1f);
                    Object.DestroyImmediate(padOverlay.GetComponent<Collider>());
                    visualSwapRend = padOverlay.GetComponent<Renderer>();
                    visualSwapRend.sharedMaterial = pal.GlueAmber;
                }

                GlueTrap gt = glueTriggerGo.AddComponent<GlueTrap>();
                gt.ConfigureVisual(visualSwapRend, pal.GlueBridged);

                var pad = new GameObject("Pushable_SpongePad");
                pad.transform.SetParent(r.transform, false);
                pad.transform.localPosition = new Vector3(-1.55f, 0f, 0f);
                GameObject sponge = InstantiateModel(GenDir + "SM_Pushable_Foam_Sponge.fbx", pad.transform, pal.AccentGold);
                if (sponge != null)
                {
                    Bounds sb = GetBounds(sponge);
                    pad.transform.localPosition = new Vector3(-1.55f, -sb.min.y, 0f);
                }
                AttachMeshHighlight(sponge, pal.MeshHighlight, new Color(1.0f, 0.80f, 0.24f, 0.80f), true);
                BoxCollider pCol = pad.AddComponent<BoxCollider>();
                pCol.center = new Vector3(0f, 0.21f, 0f);
                pCol.size = new Vector3(0.95f, 0.42f, 0.95f);
                pad.AddComponent<SqueakPushable>().Configure(new[] { gt }, null, thudClip);
                map["GlueBridge"] = SavePrefab(r, PrefabPuzzleDir + "PF_Puzzle_GlueBridge.prefab");
            }

            // 7. Heat Vent Updraft (AirVentRed column + embers + wind ribbons + exact cable bridge + glowing switch!)
            {
                var r = new GameObject("PF_Puzzle_HeatVentUpdraft");
                InstantiateModel(GenDir + "SM_Hair_Dryer_Vent.fbx", r.transform, null, new Vector3(0.6f, 0f, 0f));

                var coil = MakeBox(r.transform, "HeatCoilPad", new Vector3(0.6f, 0.30f, 0f), new Vector3(1.4f, 0.6f, 1.4f), pal.HeatRed, true);
                coil.GetComponent<Renderer>().enabled = false;
                coil.GetComponent<Collider>().isTrigger = true;

                // Subtle grate coil indicator that cleanly flips HeatRed -> HeatAmber.
                GameObject coilGlow = MakeBox(r.transform, "CoilGlowIndicator", new Vector3(0.6f, 0.25f, 0f), new Vector3(1.18f, 0.05f, 1.18f), pal.HeatRed, false);
                Renderer coilRend = coilGlow.GetComponent<Renderer>();

                Light l = MakePointLight(r.transform, "CoilLight", new Vector3(0.6f, 0.9f, 0f), new Color(1f, 0.25f, 0.14f), 5.5f, 8.0f);

                GameObject streamCol = MakeMeshVisual(r.transform, "HeatStreamColumn", meshes.AirVentColumn, pal.AirVentRed, new Vector3(0.6f, 0.30f, 0f), Vector3.one);
                Renderer streamRend = streamCol.GetComponent<Renderer>();

                GameObject heatPsGo = MakeSoftParticles(
                    r.transform, "HeatUpdraftParticles", new Vector3(0.6f, 0.32f, 0f),
                    new Color(1f, 0.38f, 0.10f, 0.88f), 3.0f, 24f, 0.42f, 0.95f, 0.50f,
                    pal.VfxFireSmoke, Quaternion.Euler(-90f, 0f, 0f));
                MakeSoftParticles(
                    r.transform, "HeatWindRibbons", new Vector3(0.6f, 0.36f, 0f),
                    new Color(1f, 0.80f, 0.38f, 0.62f), 3.2f, 12f, 0.42f, 0.72f, 0.48f,
                    pal.VfxWindRibbon, Quaternion.Euler(-90f, 0f, 0f));

                // Exact gap between Switch CableGland (-1.45 + 0.56 = -0.89) and Vent CableCollar (0.6 - 1.04 = -0.44).
                GameObject cable = MakeBox(r.transform, "SwitchCable", new Vector3(-0.665f, 0.16f, 0f), new Vector3(0.56f, 0.10f, 0.14f), pal.HeatRed, false);

                MakeBox(r.transform, "TopLandingPlatform", new Vector3(2.35f, 1.15f, 0f), new Vector3(1.6f, 0.2f, 1.6f), pal.KitchenTile, true);
                GameObject ramp = MakeBox(r.transform, "ReturnRamp", new Vector3(2.35f, 0.55f, -1.65f), new Vector3(1.1f, 0.16f, 2.2f), pal.CardboardDry, true);
                ramp.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
                var land = new GameObject("LandingTarget");
                land.transform.SetParent(r.transform, false);
                land.transform.localPosition = new Vector3(2.35f, 1.45f, 0f);

                HeatVentUpdraftVisual hvv = r.AddComponent<HeatVentUpdraftVisual>();
                hvv.Configure(heatPsGo.GetComponent<ParticleSystem>(), cable.GetComponent<Renderer>(), pal.HeatAmber, streamRend, coilRend, pal.HeatAmber);
                UpdraftLiftZone lift = coil.AddComponent<UpdraftLiftZone>();
                lift.Configure(land.transform, coilRend, l, pal.HeatAmber, thudClip);
                UnityEventTools.AddVoidPersistentListener(lift.OnCooledToWarm, hvv.SetSafeWarm);

                var pin = new GameObject("Chew_SwitchLever");
                pin.transform.SetParent(r.transform, false);
                pin.transform.localPosition = new Vector3(-1.45f, 0f, 0f);
                GameObject pinVis = InstantiateModel(GenDir + "SM_Cardboard_Switch_Pin.fbx", pin.transform, null);
                MeshHighlightFX pinHiFx = AttachMeshHighlight(pinVis, pal.MeshHighlight, new Color(1.0f, 0.78f, 0.18f, 1.0f));
                var pinDone = new GameObject("Done");
                pinDone.transform.SetParent(pin.transform, false);
                pinDone.SetActive(false);
                BoxCollider pinCol = pin.AddComponent<BoxCollider>();
                pinCol.center = new Vector3(0f, 0.75f, 0f);
                pinCol.size = new Vector3(1.0f, 1.6f, 0.9f);
                ChewableProp cp = pin.AddComponent<ChewableProp>();
                cp.Configure("CHEW SWITCH -> COOL VENT", pinVis, pinVis, pinDone, pinCol, null, false, true, false, chewClip, ripClip, thudClip, true, 1.1f, pinHiFx);
                UnityEventTools.AddVoidPersistentListener(cp.OnChewedThrough, lift.SetSafeWarm);
                map["HeatVentUpdraft"] = SavePrefab(r, PrefabPuzzleDir + "PF_Puzzle_HeatVentUpdraft.prefab");
            }

            // 8. Stealth Foil + Static TV Fear (auto-flattened XZ LOS!)
            {
                var r = new GameObject("PF_Puzzle_StealthFoilTV");
                GameObject tv = InstantiateModel(PolyDir + "PP_VintageTV.fbx", r.transform, null, new Vector3(0f, 0f, 1.15f));
                Bounds tvB = tv != null ? GetBounds(tv) : new Bounds(new Vector3(0f, 0.6f, 1.15f), new Vector3(1.8f, 1.2f, 1.2f));
                GameObject screen = MakeBox(r.transform, "StaticScreen", new Vector3(tvB.center.x, tvB.center.y, tvB.min.z - 0.02f), new Vector3(tvB.size.x * 0.64f, tvB.size.y * 0.60f, 0.04f), pal.TvStatic, false);
                Light glow = MakePointLight(r.transform, "TvGlow", new Vector3(0f, 0.75f, tvB.min.z - 0.25f), new Color(0.75f, 0.88f, 1f), 6.5f, 1.0f);
                Light led = MakePointLight(r.transform, "RedLed", new Vector3(0.55f, 0.35f, tvB.min.z - 0.05f), Color.red, 2.0f, 1.0f);
                AudioSource aud = r.AddComponent<AudioSource>();
                aud.spatialBlend = 1f;
                FearMeter fm = r.AddComponent<FearMeter>();
                // Leave tvForwardLocal null so FearMeter auto-flattens XZ toward player safely across Blender FBX imports.
                fm.Configure(tv != null ? tv.transform : r.transform, screen, glow, led, aud, staticClip, null, null, null, null);

                GameObject spice = InstantiateModel(GenDir + "SM_Spice_Box_Shield.fbx", r.transform, null, new Vector3(-1.15f, 0f, -0.35f));
                Bounds spB = spice != null ? GetBounds(spice) : new Bounds(new Vector3(-1.15f, 1.25f, -0.35f), new Vector3(1.8f, 2.5f, 0.66f));
                var shieldColGo = new GameObject("ShieldCollider");
                shieldColGo.transform.SetParent(r.transform, false);
                shieldColGo.transform.position = spB.center;
                BoxCollider shieldCol = shieldColGo.AddComponent<BoxCollider>();
                shieldCol.size = spB.size;

                var foilRoot = new GameObject("NoisyFoilStrip");
                foilRoot.transform.SetParent(r.transform, false);
                foilRoot.transform.localPosition = new Vector3(1.1f, 0.03f, -0.75f);
                GameObject foilVis = InstantiateModel(GenDir + "SM_Foil_Chip_Bag_Strip.fbx", foilRoot.transform, pal.NeutralGray);
                if (foilVis != null) foilVis.transform.localScale = new Vector3(0.40f, 0.8f, 0.72f);
                BoxCollider fCol = foilRoot.AddComponent<BoxCollider>();
                fCol.isTrigger = true;
                fCol.center = new Vector3(0f, 0.25f, 0f);
                fCol.size = new Vector3(1.9f, 0.6f, 1.35f);
                foilRoot.AddComponent<StealthNoiseZone>().Configure(fm, 0.55f);
                map["StealthFoilTV"] = SavePrefab(r, PrefabPuzzleDir + "PF_Puzzle_StealthFoilTV.prefab");
            }

            // 9. Falling Book Bridge (3-stage SM_Book_Rope_Retainer bracing standing PP_Book!)
            {
                var r = new GameObject("PF_Puzzle_BookBridge");
                MakeBox(r.transform, "DeckStart", new Vector3(-1.85f, 0.22f, 0f), new Vector3(1.6f, 0.44f, 2.0f), pal.CardboardDry, true);
                MakeBox(r.transform, "DeckEnd", new Vector3(1.85f, 0.22f, 0f), new Vector3(1.6f, 0.44f, 2.0f), pal.CardboardDry, true);

                var hinge = new GameObject("BookHingePivot");
                hinge.transform.SetParent(r.transform, false);
                hinge.transform.localPosition = new Vector3(-1.0f, 0.23f, 0f);
                GameObject book = InstantiateModel(PolyDir + "PP_Book.fbx", hinge.transform, null, Vector3.zero);
                if (book != null) book.transform.localPosition = Vector3.zero;
                BoxCollider bridgeCol = hinge.AddComponent<BoxCollider>();
                bridgeCol.center = new Vector3(0f, 1.0f, 0f);
                bridgeCol.size = new Vector3(0.46f, 2.0f, 1.49f);
                HingedTrapProp htp = hinge.AddComponent<HingedTrapProp>();
                htp.Configure(Vector3.zero, new Vector3(0f, 0f, -90f), 0.55f, null, bridgeCol, bookClip);

                // SM_Book_Rope_Retainer BookRingAnchor is at (0, 0.98, -0.4225); Unity -90° Y maps -Z -> +X toward standing book!
                var strut = new GameObject("Chew_SupportStrut");
                strut.transform.SetParent(r.transform, false);
                strut.transform.localPosition = new Vector3(-1.4225f, 0.44f, 0f);
                var retainerOrient = new GameObject("RetainerOrient");
                retainerOrient.transform.SetParent(strut.transform, false);
                retainerOrient.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                GameObject retainer = InstantiateModel(GenDir + "SM_Book_Rope_Retainer.fbx", retainerOrient.transform, null);

                GameObject s100 = retainer != null ? FindChildGameObject(retainer.transform, "State_100") : null;
                GameObject s50 = retainer != null ? FindChildGameObject(retainer.transform, "State_50") : null;
                GameObject s0 = retainer != null ? FindChildGameObject(retainer.transform, "State_0") : null;
                if (s50 != null) s50.SetActive(false);
                if (s0 != null) s0.SetActive(false);

                GameObject highlightTarget = s100 != null ? s100 : retainer;
                MeshHighlightFX sHiFx = AttachMeshHighlight(highlightTarget, pal.MeshHighlight, new Color(1.0f, 0.78f, 0.18f, 1.0f));
                BoxCollider sCol = strut.AddComponent<BoxCollider>();
                sCol.center = new Vector3(0f, 0.56f, 0f);
                sCol.size = new Vector3(1.15f, 1.15f, 0.65f);
                ChewableProp cp = strut.AddComponent<ChewableProp>();
                cp.Configure("CHEW ROPE -> DROP BOOK", s100, s50, s0, sCol, null, false, false, false, chewClip, ripClip, thudClip, true, 1.1f, sHiFx);
                UnityEventTools.AddVoidPersistentListener(cp.OnChewedThrough, htp.TriggerHinge);
                map["BookBridge"] = SavePrefab(r, PrefabPuzzleDir + "PF_Puzzle_BookBridge.prefab");
            }

            // 10. Safe Hide Arch
            {
                var r = new GameObject("PF_Puzzle_SafeHideArch");
                InstantiateModel(EnvPropsDir + "SM_CardboardTunnel.fbx", r.transform, pal.CardboardReinforced);
                BoxCollider top = r.AddComponent<BoxCollider>();
                top.center = new Vector3(0f, 1.15f, 0f);
                top.size = new Vector3(2.2f, 0.25f, 2.7f);
                var triggerGo = new GameObject("SafeCoverTrigger");
                triggerGo.transform.SetParent(r.transform, false);
                BoxCollider tCol = triggerGo.AddComponent<BoxCollider>();
                tCol.isTrigger = true;
                tCol.center = new Vector3(0f, 0.65f, 0f);
                tCol.size = new Vector3(1.8f, 1.2f, 2.4f);
                triggerGo.AddComponent<SafeCoverZone>();
                map["SafeHideArch"] = SavePrefab(r, PrefabPuzzleDir + "PF_Puzzle_SafeHideArch.prefab");
            }

            return map;
        }

        // ---------------------------------------------------------------------
        // SHOWCASE SCENE (Level_Main.unity)
        // ---------------------------------------------------------------------
        private static void BuildShowcaseScene(
            Palette pal,
            ProceduralMeshes meshes,
            GameObject playerPrefab,
            GameObject[] deathPrefabs,
            Dictionary<string, GameObject> hazardPrefabs,
            Dictionary<string, GameObject> puzzlePrefabs,
            List<string> propPrefabs)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SetActiveScene(scene);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.76f, 0.75f, 0.72f);
            RenderSettings.fogDensity = 0.0045f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.54f, 0.52f);

            var lightingRoot = new GameObject("Lighting");
            var sunGo = new GameObject("DirectionalSun");
            sunGo.transform.SetParent(lightingRoot.transform, false);
            sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.97f, 0.92f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.6f;

            BuildPostFx(lightingRoot.transform);

            // Expanded seamless showcase floors sized cleanly for all 83 FBXs across 3 rows (28 x 3 = 84).
            var env = new GameObject("Showcase_Environment");
            MakeBox(env.transform, "MainFloor", new Vector3(36f, -0.25f, 1f), new Vector3(108f, 0.5f, 80f), pal.FloorMain, true);
            MakeBox(env.transform, "Wing1_FloorStrip", new Vector3(4f, 0.005f, 0f), new Vector3(20f, 0.01f, 11f), pal.FloorAlt, false);
            MakeBox(env.transform, "Wing2_FloorStrip", new Vector3(46f, 0.005f, 0f), new Vector3(60f, 0.01f, 19f), pal.FloorPuzzle, false);
            MakeBox(env.transform, "Wing3_DeathFloor", new Vector3(27.5f, 0.005f, 18f), new Vector3(65f, 0.01f, 8.8f), pal.FloorDeath, false);
            MakeBox(env.transform, "Wing3_HazardFloor", new Vector3(27.5f, 0.005f, 27.5f), new Vector3(62f, 0.01f, 8.8f), pal.FloorHazard, false);
            MakeBox(env.transform, "Wing4_PropsFloor", new Vector3(36f, 0.005f, -22.5f), new Vector3(94f, 0.01f, 22f), pal.FloorProps, false);

            // Core systems + Camera + Player + HUD
            var sys = new GameObject("Systems");
            GoreVfxPool vfx = sys.AddComponent<GoreVfxPool>();
            SetObjectRef(vfx, "_bloodDecalMat", pal.BloodDecal);
            vfx.SetBonePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPropDir + "SM_Bone_Chunk.prefab"));
            vfx.SetSkullPrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPropDir + "SM_Skull_Cartoon.prefab"));
            vfx.SetEffectMaterials(pal.VfxSoftPuff, pal.VfxToxicPuff, pal.VfxFireSmoke, pal.VfxSpark);

            DeathManager deathMgr = sys.AddComponent<DeathManager>();
            DeathRegistry deathReg = sys.AddComponent<DeathRegistry>();
            AudioSource sfxSrc = sys.AddComponent<AudioSource>();

            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.76f, 0.75f, 0.72f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            SqueakCameraRig camRig = camGo.AddComponent<SqueakCameraRig>();

            GameObject playerGo = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerGo.name = "Kittu_Player";
            playerGo.transform.position = new Vector3(0f, 0.06f, 0f);
            SqueakPlayer player = playerGo.GetComponent<SqueakPlayer>();

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            HudRefs hud = BuildHudPrefabAndInstance();
            camRig.Configure(player.transform, 90f, 3.0f);
            player.Configure(camRig, player.VisualRoot, hud.ChewUiRoot, hud.ChewFill, hud.ChewPrompt);

            var perDeathClips = new AudioClip[DeathCatalog.TotalDeaths];
            for (int i = 0; i < DeathCatalog.TotalDeaths; i++) perDeathClips[i] = Clip(DeathSfxFiles[i]);
            deathMgr.Configure(
                player, camRig, vfx, deathPrefabs,
                AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPropDir + "SM_Kittu_Splashed.prefab"),
                sfxSrc, Clip("sfx_blood_splat.wav"), Clip("sfx_squeak_scared.wav"), perDeathClips);
            deathReg.Configure(deathMgr);

            // -------------------- WING 1: Hub + Movement & Player Animations --------------------
            var w1 = new GameObject("Wing1_MovementAndAnimations");
            MakeLabel(w1.transform, "SPAWN HUB  |  PREFAB SHOWCASE\nEast (+X) -> 10 Puzzles\nNorth (+Z) -> 12 Deaths & 7 Hazards\nSouth (-Z) -> Props & Textures", new Vector3(6.0f, 2.75f, 0f), 0.11f, Color.white, pal.SignCardBg);
            MakeLabel(w1.transform, "CONTROLS\nWASD Move | Shift Sprint | Ctrl/C Sneak\nSpace Jump | J/E/Click Chew\nP Pause | L Death Log | Esc Cursor", new Vector3(3.5f, 2.35f, 4.2f), 0.085f, new Color(1f, 0.92f, 0.65f), pal.SignCardBg);

            var reinf = MakeBox(w1.transform, "Demo_ReinforcedWall", new Vector3(6.5f, 0.9f, -3.5f), new Vector3(2.2f, 1.8f, 0.28f), pal.CardboardReinforced, true);
            AudioSource reinfAud = reinf.AddComponent<AudioSource>();
            reinfAud.spatialBlend = 1f;
            reinf.AddComponent<CardboardChewSystem>().Configure(
                CardboardChewSystem.WallKind.ReinforcedCover, reinf, null, null, reinf.GetComponent<Collider>(), null, reinfAud, null, null, Clip("sfx_reinforced_thud.wav"), null);
            MakeLabel(w1.transform, "REINFORCED WALL\n(Cannot chew - cover)", new Vector3(6.5f, 2.4f, -3.5f), 0.072f, Color.white, pal.SignCardBg);

            MakeBox(w1.transform, "JumpStep_1", new Vector3(10.5f, 0.2f, -3.5f), new Vector3(1.4f, 0.4f, 1.4f), pal.AccentTeal, true);
            MakeBox(w1.transform, "JumpStep_2", new Vector3(12.2f, 0.45f, -3.5f), new Vector3(1.4f, 0.9f, 1.4f), pal.AccentGold, true);
            MakeLabel(w1.transform, "JUMP STEPS\nSpace to climb", new Vector3(11.3f, 2.2f, -3.5f), 0.072f, Color.white, pal.SignCardBg);

            // -------------------- WING 2: 10 Playable Puzzles --------------------
            var w2 = new GameObject("Wing2_PuzzlesShowcase");
            MakeLabel(w2.transform, "WING 2: ALL 10 PLAYABLE PUZZLES\nEach bay shows Goal + How to Solve", new Vector3(19f, 3.35f, 0f), 0.115f, new Color(0.55f, 0.98f, 0.92f), pal.SignCardBg);

            var puzzlePlacements = new (string key, Vector3 pos, string title, string how)[]
            {
                ("ChewWall", new Vector3(22f, 0f, 5.5f), "#1 CHEWABLE WALL", "Hold J / E / Click to chew\n3 stages (100 -> 50 -> Hole)"),
                ("BottleDiversion", new Vector3(34f, 0f, 5.5f), "#2 BOTTLE DIVERSION", "Chew Twine -> swings bottle\nto basin & drains lethal pool"),
                ("WheelLauncher", new Vector3(46f, 0f, 4.0f), "#3 WHEEL LAUNCHER", "Press E, hold W (faces +Z!),\n[SPACE] in GREEN -> target pad"),
                ("PlugInCord", new Vector3(58f, 0f, 5.5f), "#4 PLUG-IN CORD", "Press E to grab Plug in mouth,\ndrag cord -> plug into outlet!"),
                ("VacuumAndCover", new Vector3(70f, 0f, 5.5f), "#5 VACUUM & COVER", "Alive swaying hose! Wait pause\nOR duck inside Mug safe cover"),
                ("GlueBridge", new Vector3(22f, 0f, -5.5f), "#6 GLUE BRIDGE", "Unbridged glue kills! Push\nFoam Sponge over it to cross"),
                ("HeatVentUpdraft", new Vector3(34f, 0f, -5.5f), "#7 HEAT VENT UPDRAFT", "Chew glowing Switch Lever\n(red->amber) -> ride air up!"),
                ("StealthFoilTV", new Vector3(46f, 0f, -5.5f), "#8 STEALTH FOIL & TV", "Hold Ctrl/C over foil; hide\nbehind Spice Box from TV flash"),
                ("BookBridge", new Vector3(58f, 0f, -5.5f), "#9 BOOK BRIDGE", "Chew Rope Retainer -> drops Book\nflat across gap between decks"),
                ("SafeHideArch", new Vector3(70f, 0f, -5.5f), "#10 SAFE HIDE ARCH", "Roofed SafeCoverZone blocks\nGiant Hand & Vacuum pull")
            };

            WheelLauncherPuzzle wheelPuzzleRef = null;
            FearMeter fearMeterRef = null;
            for (int i = 0; i < puzzlePlacements.Length; i++)
            {
                var info = puzzlePlacements[i];
                if (!puzzlePrefabs.TryGetValue(info.key, out GameObject pf) || pf == null) continue;
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, w2.transform);
                inst.transform.position = info.pos;
                float padZ = info.pos.z >= 0f ? 5.5f : -5.5f;
                MakeBox(w2.transform, $"BayPad_{i + 1}", new Vector3(info.pos.x, 0.015f, padZ), new Vector3(7.6f, 0.03f, 6.4f), pal.FloorAlt, false);
                MakeLabel(w2.transform, $"{info.title}\n{info.how}", new Vector3(info.pos.x, 2.75f, padZ), 0.062f, Color.white, pal.SignCardBg);

                if (info.key == "WheelLauncher" && inst.TryGetComponent(out WheelLauncherPuzzle wlp))
                {
                    wheelPuzzleRef = wlp;
                    SetObjectRef(wlp, "_gaugeRoot", hud.WheelGaugeRoot);
                    SetObjectRef(wlp, "_gaugeFill", hud.WheelGaugeFill);
                    SetObjectRef(wlp, "_gaugeNeedle", hud.WheelGaugeNeedle);
                    SetObjectRef(wlp, "_promptText", hud.WheelPrompt);
                }

                if (info.key == "StealthFoilTV" && inst.TryGetComponent(out FearMeter fm))
                {
                    fearMeterRef = fm;
                    SetObjectRef(fm, "_fearBarRoot", hud.FearBarRoot);
                    SetObjectRef(fm, "_fearBarFill", hud.FearBarFill);
                    SetObjectRef(fm, "_warningText", hud.WarningText);
                }
            }

            // -------------------- WING 3: 12 Death FX Pedestals + 7 Live Hazards --------------------
            var w3 = new GameObject("Wing3_DeathsAndHazards");
            MakeLabel(w3.transform, "WING 3: 12 DEATH ANIMATION PREFABS\nStep on red circles to preview | Shaders looping live", new Vector3(27.5f, 3.6f, 15.2f), 0.11f, new Color(1f, 0.62f, 0.62f), pal.SignCardBg);

            for (int i = 0; i < DeathCatalog.TotalDeaths; i++)
            {
                DeathInfo d = DeathCatalog.All[i];
                float x = i * 5.0f;
                MakeBox(w3.transform, $"DeathPlinth_{d.Number:00}", new Vector3(x, 0.45f, 19.8f), new Vector3(1.5f, 0.9f, 1.5f), pal.Plinth, true);

                // Hilarious water & void swirl surface discs on #2 and #4 plinths!
                if (d.Id == DeathId.SoggyCollapse)
                {
                    MakeMeshVisual(w3.transform, "PlinthWaterDisc_02", meshes.WaterDisc, pal.WaterRipple, new Vector3(x, 0.91f, 19.8f), new Vector3(0.68f, 1f, 0.68f));
                }
                else if (d.Id == DeathId.IntoTheVoid)
                {
                    MakeMeshVisual(w3.transform, "PlinthVoidDisc_04", meshes.WaterDisc, pal.VacuumVortex, new Vector3(x, 0.91f, 19.8f), new Vector3(0.68f, 1f, 0.68f));
                }

                GameObject preview = (GameObject)PrefabUtility.InstantiatePrefab(deathPrefabs[i], w3.transform);
                preview.name = $"Preview_Death_{d.Number:00}_{d.ShortName}";
                preview.transform.position = new Vector3(x, 0.95f, 19.8f);
                preview.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                if (preview.TryGetComponent(out DeathAnimationPlayer dap))
                {
                    dap.SetLoopPreview(true, i * 0.25f);
                }

                var respawnPt = new GameObject($"Respawn_D{d.Number:00}");
                respawnPt.transform.SetParent(w3.transform, false);
                respawnPt.transform.position = new Vector3(x, 0.08f, 14.3f);

                GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = $"DeathPad_{d.Number:00}_{d.ShortName}";
                ring.transform.SetParent(w3.transform, false);
                ring.transform.position = new Vector3(x, 0.04f, 16.9f);
                ring.transform.localScale = new Vector3(1.45f, 0.05f, 1.45f);
                ring.GetComponent<Renderer>().sharedMaterial = pal.AccentCoral;
                ring.GetComponent<Collider>().isTrigger = true;
                ring.AddComponent<DeathShowcasePad>().Configure(d.Id, respawnPt.transform, deathMgr, ring.GetComponent<Renderer>());

                string shortShader = d.ShaderName.Replace("Kittu/", "");
                MakeLabel(w3.transform, $"#{d.Number} {d.ShortName.ToUpperInvariant()}\n{shortShader}\n[Step to preview]", new Vector3(x, 2.55f, 19.8f), 0.052f, Color.white, pal.SignCardBg);
            }

            // 7 Live Hazard Animations Row (Z = 27.5)
            MakeLabel(w3.transform, "ANIMATED HAZARD PREFABS (LIVE MOTION)", new Vector3(27.5f, 3.8f, 24.5f), 0.11f, new Color(1f, 0.85f, 0.45f), pal.SignCardBg);
            var hazList = new (string key, Vector3 pos, string label)[]
            {
                ("GiantHand", new Vector3(4f, 4.6f, 27.5f), "GIANT HAND\nTrack -> Telegraph -> Slam"),
                ("Blender", new Vector3(13f, 0f, 27.5f), "BLENDER TRAP\nPulse spin -> Smoothie (#8)"),
                ("CeilingFan", new Vector3(21f, 0.9f, 27.5f), "CEILING FAN\nShreds on touch (#3)"),
                ("RoombaBot", new Vector3(29f, 0f, 27.5f), "ROOMBA BOT\nPatrols & knocks you back!"),
                ("SparkWire", new Vector3(38f, 0f, 27.5f), "EXPOSED SPARK WIRE\nZaps on touch (#5)"),
                ("MouseTrap", new Vector3(45f, 0f, 27.5f), "MOUSE TRAP\nSnaps bar on touch (#10)"),
                ("HairDryerVent", new Vector3(52f, 0f, 27.5f), "HAIR DRYER VENT\nFiery stream + burns (#7)")
            };
            for (int i = 0; i < hazList.Length; i++)
            {
                var h = hazList[i];
                if (!hazardPrefabs.TryGetValue(h.key, out GameObject pf) || pf == null) continue;
                GameObject hi = (GameObject)PrefabUtility.InstantiatePrefab(pf, w3.transform);
                hi.transform.position = h.pos;
                if (h.key == "GiantHand" && hi.TryGetComponent(out HandFlattenHazardBridge hand))
                {
                    Transform sh = hi.transform.Find("WarningShadow");
                    hand.Configure(player, camRig, sh, Clip("sfx_hand_slam.wav"), 3.2f);
                }
                MakeLabel(w3.transform, h.label, new Vector3(h.pos.x, 3.05f, 27.5f), 0.058f, new Color(1f, 0.9f, 0.65f), pal.SignCardBg);
            }

            // -------------------- WING 4: Textures Wall & All Kept Props (83 FBXs) --------------------
            var w4 = new GameObject("Wing4_PropsAndTextures");
            MakeLabel(w4.transform, "WING 4: TEXTURES & ALL KEPT PROP PREFABS", new Vector3(36f, 3.6f, -12.6f), 0.12f, new Color(1f, 0.90f, 0.68f), pal.SignCardBg);

            var swatches = new (string label, Material mat)[]
            {
                ("TEX_Cardboard_Dry\n(+ Normal)", pal.CardboardDry),
                ("TEX_Cardboard_Wet\n(+ Normal)", pal.CardboardWet),
                ("TEX_Cardboard_Reinforced", pal.CardboardReinforced),
                ("TEX_Kitchen_Tile", pal.KitchenTile),
                ("TEX_TV_Static\n(Emissive)", pal.TvStatic),
                ("TEX_Blood_Splat", pal.BloodSwatch),
                ("TEX_Glue_Amber\n(+ Normal)", pal.GlueAmber),
                ("TEX_Water_Ripple\n(+ Normal)", pal.WaterRippleSwatch),
                ("TEX_XRay_Ribs", pal.XRayRibsSwatch),
                ("TEX_Hamster_Pip\n(Point Filter)", pal.PipHamster)
            };
            float swatchStartX = 36f - ((swatches.Length - 1) * 4.4f) * 0.5f;
            for (int i = 0; i < swatches.Length; i++)
            {
                float sx = swatchStartX + i * 4.4f;
                MakeBox(w4.transform, $"Swatch_{i}", new Vector3(sx, 1.15f, -15.2f), new Vector3(2.6f, 2.1f, 0.18f), swatches[i].mat, true);
                MakeLabel(w4.transform, swatches[i].label, new Vector3(sx, 2.75f, -15.2f), 0.050f, Color.white, pal.SignCardBg);
            }

            // 28 x 3 = 84 slots >= 83 kept FBXs, flush on top of each plinth (y=0.50).
            const int perRow = 28;
            for (int i = 0; i < propPrefabs.Count; i++)
            {
                int row = i / perRow;
                int col = i % perRow;
                float px = -6f + col * 3.1f;
                float pz = -20.5f - row * 5.2f;
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(propPrefabs[i]);
                if (pf == null) continue;
                MakeBox(w4.transform, $"PropPlinth_{i}", new Vector3(px, 0.25f, pz), new Vector3(1.1f, 0.5f, 1.1f), pal.Plinth, true);
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, w4.transform);
                Bounds b = GetBounds(inst);
                float maxDim = Mathf.Max(0.01f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
                float scale = maxDim > 1.4f ? 1.25f / maxDim : (maxDim < 0.25f ? 0.55f / maxDim : 1f);
                inst.transform.localScale = Vector3.one * scale;
                inst.transform.position = new Vector3(px, 0.50f, pz);
                Bounds bScaled = GetBounds(inst);
                inst.transform.position += new Vector3(0f, 0.50f - bScaled.min.y, 0f);
                string cleanName = pf.name.Replace("SM_", "").Replace("PP_", "");
                if (cleanName.Length > 14 && cleanName.Contains("_"))
                {
                    int split = cleanName.IndexOf('_', cleanName.Length / 3);
                    if (split > 0) cleanName = cleanName.Substring(0, split) + "\n" + cleanName.Substring(split + 1);
                }
                MakeLabel(w4.transform, cleanName, new Vector3(px, 2.0f, pz), 0.036f, Color.white, pal.SignCardBg);
            }

            hud.Root.GetComponent<SqueakOutAndroidHud>().Configure(
                deathMgr, camRig, wheelPuzzleRef, fearMeterRef, hud.HeartIcon,
                hud.WheelGaugeRoot, hud.WheelGaugeFill,
                hud.PausePanel, hud.PauseBtn, hud.ResumeBtn, hud.RestartBtn,
                hud.MuteBtn, hud.MuteLabel, hud.SensSlider,
                hud.DeathOverlay, hud.DeathTitle, hud.DeathSubtitle, hud.DeathProgress,
                hud.RetryBtn, hud.DeathLogToggle, hud.DeathLogPanel,
                hud.DeathLogSlots, hud.DeathLogLabels, hud.GameplayHud, hud.DeathLogClose,
                hud.WheelGaugeNeedle, hud.TouchControlsRoot, hud.TouchToggleBtn, hud.TouchToggleLabel,
                player, hud.Joystick, hud.ChewBtn, hud.JumpBtn, hud.SneakBtn, hud.SprintBtn, hud.LaunchBtn,
                hud.ModeHintLabel);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // ---------------------------------------------------------------------
        // ANDROID + DESKTOP HUD PREFAB (SafeAreaFitter + TouchControlsView)
        // ---------------------------------------------------------------------
        private static HudRefs BuildHudPrefabAndInstance()
        {
            var r = new HudRefs();
            var canvasGo = new GameObject("PF_ShowcaseHUD");
            Canvas c = canvasGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler cs = canvasGo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            canvasGo.AddComponent<SqueakOutAndroidHud>();

            Font font = GetDefaultFont();
            r.GameplayHud = MakeUiPanel(canvasGo.transform, "GameplayHUD", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));

            // Notch / rounded-corner safe-area container for all active gameplay HUD elements.
            GameObject safeRoot = MakeUiPanel(r.GameplayHud.transform, "SafeAreaRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            safeRoot.AddComponent<SafeAreaFitter>();

            // Top-left minimal mode tag / dynamic touch-vs-desktop hint.
            GameObject topLeft = MakeUiPanel(safeRoot.transform, "TopLeftTag", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -86f), new Vector2(780f, -20f), new Color(0.08f, 0.08f, 0.1f, 0.76f));
            r.ModeHintLabel = MakeUiText(topLeft.transform, "ModeLabel", "WASD Move | Shift Sprint | Ctrl/C Sneak | Space Jump | J/E/Click Chew | P Pause | L Log", font, 16, TextAnchor.MiddleLeft, Color.white);
            r.ModeHintLabel.horizontalOverflow = HorizontalWrapMode.Wrap;

            // Top-right Heart + Death Log + Pause
            GameObject topRight = MakeUiPanel(safeRoot.transform, "TopRightBar", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-360f, -80f), new Vector2(-24f, -20f), new Color(0.08f, 0.08f, 0.1f, 0.76f));
            r.HeartIcon = MakeUiPanel(topRight.transform, "FearHeart", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, -18f), new Vector2(52f, 18f), new Color(0.95f, 0.72f, 0.72f)).GetComponent<Image>();
            r.DeathLogToggle = MakeUiButton(topRight.transform, "DeathLogBtn", "DEATHS (12)", font, 16, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(68f, -20f), new Vector2(210f, 20f), new Color(0.55f, 0.14f, 0.18f), out _);
            r.PauseBtn = MakeUiButton(topRight.transform, "PauseBtn", "PAUSE", font, 16, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-114f, -20f), new Vector2(-12f, 20f), new Color(0.24f, 0.25f, 0.28f), out _);

            // Warning / Fear Bar
            r.WarningText = MakeUiText(MakeUiPanel(safeRoot.transform, "WarnBox", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-260f, -76f), new Vector2(260f, -28f), new Color(0f, 0f, 0f, 0f)).transform, "WarnText", "", font, 24, TextAnchor.MiddleCenter, new Color(1f, 0.35f, 0.25f));
            r.FearBarRoot = MakeUiPanel(safeRoot.transform, "FearBarRoot", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-150f, -108f), new Vector2(150f, -84f), new Color(0.08f, 0.08f, 0.1f, 0.85f));
            r.FearBarFill = MakeUiPanel(r.FearBarRoot.transform, "Fill", Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f), new Color(0.95f, 0.2f, 0.2f)).GetComponent<Image>();
            r.FearBarFill.type = Image.Type.Filled;
            r.FearBarFill.fillMethod = Image.FillMethod.Horizontal;
            r.FearBarRoot.SetActive(false);

            // Chew bar (bottom center)
            r.ChewUiRoot = MakeUiPanel(safeRoot.transform, "ChewBarRoot", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-180f, 70f), new Vector2(180f, 122f), new Color(0.08f, 0.08f, 0.1f, 0.84f));
            r.ChewFill = MakeUiPanel(r.ChewUiRoot.transform, "Fill", Vector2.zero, new Vector2(1f, 0.45f), new Vector2(6f, 6f), new Vector2(-6f, -2f), new Color(1f, 0.72f, 0.18f)).GetComponent<Image>();
            r.ChewFill.type = Image.Type.Filled;
            r.ChewFill.fillMethod = Image.FillMethod.Horizontal;
            r.ChewPrompt = MakeUiText(MakeUiPanel(r.ChewUiRoot.transform, "Lbl", new Vector2(0f, 0.45f), Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f)).transform, "ChewLbl", "HOLD [J / E] TO CHEW", font, 16, TextAnchor.MiddleCenter, Color.white);
            r.ChewUiRoot.SetActive(false);

            // Wheel gauge
            r.WheelGaugeRoot = MakeUiPanel(safeRoot.transform, "WheelGaugeRoot", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-210f, 134f), new Vector2(210f, 190f), new Color(0.08f, 0.08f, 0.1f, 0.86f));
            r.WheelGaugeFill = MakeUiPanel(r.WheelGaugeRoot.transform, "Fill", Vector2.zero, new Vector2(1f, 0.48f), new Vector2(8f, 6f), new Vector2(-8f, -2f), new Color(0.3f, 0.88f, 0.36f)).GetComponent<Image>();
            r.WheelGaugeFill.type = Image.Type.Filled;
            r.WheelGaugeFill.fillMethod = Image.FillMethod.Horizontal;
            r.WheelGaugeNeedle = MakeUiPanel(r.WheelGaugeRoot.transform, "Needle", new Vector2(0.5f, 0f), new Vector2(0.5f, 0.55f), new Vector2(-3f, 2f), new Vector2(3f, 2f), Color.white).GetComponent<RectTransform>();
            r.WheelPrompt = MakeUiText(MakeUiPanel(r.WheelGaugeRoot.transform, "Lbl", new Vector2(0f, 0.48f), Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f)).transform, "WheelLbl", "WHEEL CHARGE", font, 16, TextAnchor.MiddleCenter, Color.white);
            r.WheelGaugeRoot.SetActive(false);

            // Android Touch Controls overlay (visibility owned by SqueakOutAndroidHud; preview-safe in Editor!)
            r.TouchControlsRoot = MakeUiPanel(safeRoot.transform, "TouchControlsRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            GameObject touchGroup = MakeUiPanel(r.TouchControlsRoot.transform, "TouchControlsGroup", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));

            // Bottom-left Virtual Joystick (230x230 ring + 96x96 handle).
            GameObject joyBase = MakeUiPanel(touchGroup.transform, "VirtualJoystick", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(56f, 48f), new Vector2(286f, 278f), new Color(0.08f, 0.10f, 0.14f, 0.46f));
            GameObject joyInner = MakeUiPanel(joyBase.transform, "Ring", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-92f, -92f), new Vector2(92f, 92f), new Color(1f, 1f, 1f, 0.14f));
            joyInner.GetComponent<Image>().raycastTarget = false;
            GameObject joyHandle = MakeUiPanel(joyBase.transform, "Handle", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-48f, -48f), new Vector2(48f, 48f), new Color(0.95f, 0.96f, 1.0f, 0.72f));
            joyHandle.GetComponent<Image>().raycastTarget = false;
            r.Joystick = joyBase.AddComponent<VirtualJoystick>();
            r.Joystick.Configure(joyHandle.GetComponent<RectTransform>(), 82f, 0.12f);

            // Bottom-right Touch Action Cluster (comfortable 104-128px hit targets!).
            r.ChewBtn = MakeTouchButton(touchGroup.transform, "TouchBtn_CHEW", "CHEW", font, 20, new Vector2(1f, 0f), new Vector2(-178f, 52f), new Vector2(-50f, 180f), TouchActionButton.ActionKind.Chew, new Color(0.96f, 0.72f, 0.18f, 0.80f), new Color(0.76f, 0.52f, 0.08f, 0.96f));
            r.JumpBtn = MakeTouchButton(touchGroup.transform, "TouchBtn_JUMP", "JUMP", font, 19, new Vector2(1f, 0f), new Vector2(-322f, 56f), new Vector2(-206f, 172f), TouchActionButton.ActionKind.Jump, new Color(0.20f, 0.72f, 0.76f, 0.80f), new Color(0.12f, 0.52f, 0.58f, 0.96f));
            r.SprintBtn = MakeTouchButton(touchGroup.transform, "TouchBtn_SPRINT", "SPRINT", font, 16, new Vector2(1f, 0f), new Vector2(-170f, 200f), new Vector2(-66f, 304f), TouchActionButton.ActionKind.Sprint, new Color(0.90f, 0.36f, 0.24f, 0.78f), new Color(0.72f, 0.22f, 0.12f, 0.96f));
            r.SneakBtn = MakeTouchButton(touchGroup.transform, "TouchBtn_SNEAK", "SNEAK", font, 16, new Vector2(1f, 0f), new Vector2(-304f, 196f), new Vector2(-200f, 300f), TouchActionButton.ActionKind.Sneak, new Color(0.28f, 0.36f, 0.52f, 0.78f), new Color(0.20f, 0.26f, 0.40f, 0.95f), true, new Color(0.26f, 0.82f, 0.42f, 0.92f));
            r.LaunchBtn = MakeTouchButton(touchGroup.transform, "TouchBtn_LAUNCH", "LAUNCH!", font, 18, new Vector2(1f, 0f), new Vector2(-454f, 134f), new Vector2(-326f, 242f), TouchActionButton.ActionKind.Launch, new Color(0.24f, 0.82f, 0.38f, 0.88f), new Color(0.14f, 0.62f, 0.26f, 0.98f));
            r.LaunchBtn.gameObject.SetActive(false);

            TouchControlsView tcv = r.TouchControlsRoot.AddComponent<TouchControlsView>();
            tcv.Configure(touchGroup, r.Joystick, new[] { r.ChewBtn, r.JumpBtn, r.SneakBtn, r.SprintBtn, r.LaunchBtn });
            var tcvSo = new SerializedObject(tcv);
            SerializedProperty forceShow = tcvSo.FindProperty("_alwaysShowInEditorForPreview");
            if (forceShow != null)
            {
                forceShow.boolValue = true;
                tcvSo.ApplyModifiedPropertiesWithoutUndo();
            }
            r.TouchControlsRoot.SetActive(false);

            // Compact bottom-anchored Death Card
            r.DeathOverlay = MakeUiPanel(canvasGo.transform, "DeathOverlay", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-340f, 28f), new Vector2(340f, 210f), new Color(0.10f, 0.05f, 0.07f, 0.94f));
            r.DeathTitle = MakeUiText(MakeUiPanel(r.DeathOverlay.transform, "T", new Vector2(0f, 0.65f), Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f)).transform, "DeathTitle", "DEATH #1", font, 30, TextAnchor.MiddleCenter, new Color(1f, 0.35f, 0.35f));
            r.DeathSubtitle = MakeUiText(MakeUiPanel(r.DeathOverlay.transform, "S", new Vector2(0f, 0.42f), new Vector2(1f, 0.65f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f)).transform, "DeathSub", "", font, 18, TextAnchor.MiddleCenter, Color.white);
            r.DeathProgress = MakeUiText(MakeUiPanel(r.DeathOverlay.transform, "P", new Vector2(0f, 0.28f), new Vector2(1f, 0.42f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f)).transform, "DeathProg", "0 / 12", font, 16, TextAnchor.MiddleCenter, new Color(0.95f, 0.85f, 0.55f));
            r.RetryBtn = MakeUiButton(r.DeathOverlay.transform, "RetryBtn", "RETRY", font, 20, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-95f, 12f), new Vector2(95f, 50f), new Color(0.75f, 0.14f, 0.18f), out _);
            r.DeathOverlay.SetActive(false);

            // Pause Panel (includes Touch HUD toggle for Editor testing!)
            r.PausePanel = MakeUiPanel(canvasGo.transform, "PausePanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220f, -215f), new Vector2(220f, 215f), new Color(0.08f, 0.09f, 0.12f, 0.94f));
            MakeUiText(MakeUiPanel(r.PausePanel.transform, "Title", new Vector2(0f, 0.84f), Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f)).transform, "PauseTitle", "PAUSED", font, 28, TextAnchor.MiddleCenter, Color.white);
            r.ResumeBtn = MakeUiButton(r.PausePanel.transform, "ResumeBtn", "RESUME", font, 18, new Vector2(0.5f, 0.70f), new Vector2(0.5f, 0.70f), new Vector2(-140f, -22f), new Vector2(140f, 22f), new Color(0.22f, 0.62f, 0.34f), out _);
            r.RestartBtn = MakeUiButton(r.PausePanel.transform, "RespawnBtn", "RESPAWN", font, 18, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f), new Vector2(-140f, -22f), new Vector2(140f, 22f), new Color(0.32f, 0.34f, 0.40f), out _);
            r.MuteBtn = MakeUiButton(r.PausePanel.transform, "MuteBtn", "Audio: ON", font, 18, new Vector2(0.5f, 0.40f), new Vector2(0.5f, 0.40f), new Vector2(-140f, -22f), new Vector2(140f, 22f), new Color(0.28f, 0.30f, 0.35f), out r.MuteLabel);
            r.TouchToggleBtn = MakeUiButton(r.PausePanel.transform, "TouchToggleBtn", "Touch HUD: OFF", font, 18, new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), new Vector2(-140f, -22f), new Vector2(140f, 22f), new Color(0.22f, 0.42f, 0.54f), out r.TouchToggleLabel);
            var slGo = MakeUiPanel(r.PausePanel.transform, "SensSlider", new Vector2(0.5f, 0.10f), new Vector2(0.5f, 0.10f), new Vector2(-140f, -12f), new Vector2(140f, 12f), new Color(0.2f, 0.2f, 0.22f));
            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(slGo.transform, false);
            RectTransform faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero; faRt.anchorMax = Vector2.one;
            faRt.offsetMin = new Vector2(6f, 4f); faRt.offsetMax = new Vector2(-6f, -4f);
            GameObject fillGo = MakeUiPanel(fillArea.transform, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.35f, 0.78f, 0.92f));
            GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(slGo.transform, false);
            RectTransform haRt = handleArea.GetComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero; haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(8f, 0f); haRt.offsetMax = new Vector2(-8f, 0f);
            GameObject handleGo = MakeUiPanel(handleArea.transform, "Handle", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-10f, -14f), new Vector2(10f, 14f), Color.white);
            r.SensSlider = slGo.AddComponent<Slider>();
            r.SensSlider.fillRect = fillGo.GetComponent<RectTransform>();
            r.SensSlider.handleRect = handleGo.GetComponent<RectTransform>();
            r.SensSlider.targetGraphic = handleGo.GetComponent<Image>();
            r.SensSlider.direction = Slider.Direction.LeftToRight;
            r.SensSlider.minValue = 0.05f;
            r.SensSlider.maxValue = 0.45f;
            r.SensSlider.value = PlayerPrefs.GetFloat("SqueakOut_Sens", 0.16f);
            r.PausePanel.SetActive(false);

            // 12-Slot Death Log Panel (3 rows x 4 cols)
            r.DeathLogPanel = MakeUiPanel(canvasGo.transform, "DeathLogPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-420f, -230f), new Vector2(420f, 230f), new Color(0.08f, 0.07f, 0.09f, 0.95f));
            MakeUiText(MakeUiPanel(r.DeathLogPanel.transform, "Hdr", new Vector2(0f, 0.86f), Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f)).transform, "LogHdr", "DEATH ANIMATIONS LOG (12)", font, 24, TextAnchor.MiddleCenter, Color.white);
            r.DeathLogClose = MakeUiButton(r.DeathLogPanel.transform, "CloseLogBtn", "X", font, 20, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-54f, -50f), new Vector2(-12f, -10f), new Color(0.65f, 0.16f, 0.20f), out _);
            r.DeathLogSlots = new Image[DeathCatalog.TotalDeaths];
            r.DeathLogLabels = new Text[DeathCatalog.TotalDeaths];
            for (int i = 0; i < DeathCatalog.TotalDeaths; i++)
            {
                int row = i / 4;
                int col = i % 4;
                float x0 = 26f + col * 200f;
                float yTop = -78f - row * 124f;
                GameObject slot = MakeUiPanel(r.DeathLogPanel.transform, $"Slot_{i + 1:00}", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x0, yTop - 104f), new Vector2(x0 + 186f, yTop), new Color(0.18f, 0.16f, 0.18f, 0.92f));
                r.DeathLogSlots[i] = slot.GetComponent<Image>();
                r.DeathLogLabels[i] = MakeUiText(slot.transform, "Lbl", $"#{i + 1}\n???", font, 16, TextAnchor.MiddleCenter, Color.white);
            }
            r.DeathLogPanel.SetActive(false);

            string pfPath = PrefabUiDir + "PF_ShowcaseHUD.prefab";
            PrefabUtility.SaveAsPrefabAsset(canvasGo, pfPath);
            r.Root = canvasGo;
            return r;
        }

        // ---------------------------------------------------------------------
        // HELPERS
        // ---------------------------------------------------------------------
        private static MeshHighlightFX AttachMeshHighlight(GameObject targetRoot, Material highlightMat, Color? rimColor = null, bool startHighlighted = false)
        {
            if (targetRoot == null || highlightMat == null) return null;
            if (!targetRoot.TryGetComponent(out MeshHighlightFX fx))
            {
                fx = targetRoot.AddComponent<MeshHighlightFX>();
            }
            fx.Configure(highlightMat, targetRoot, rimColor);
            if (startHighlighted)
            {
                var so = new SerializedObject(fx);
                SerializedProperty startProp = so.FindProperty("_startHighlighted");
                if (startProp != null)
                {
                    startProp.boolValue = true;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                fx.SetHighlighted(true);
            }
            return fx;
        }

        private static GameObject MakeMeshVisual(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Vector3 localScale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        private static void MakeCrossQuad(Transform parent, string name, float size, Material mat)
        {
            for (int i = 0; i < 2; i++)
            {
                GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"{name}_{i}";
                q.transform.SetParent(parent, false);
                q.transform.localRotation = Quaternion.Euler(0f, i * 90f, 0f);
                q.transform.localScale = new Vector3(size, size, 1f);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                MeshRenderer mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        private static Renderer ApplyMaterialToSlot(GameObject root, string matNameContains, Material replacement)
        {
            if (root == null || replacement == null) return null;
            Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                Renderer rend = rends[i];
                Material[] mats = rend.sharedMaterials;
                bool matched = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] != null && mats[m].name.IndexOf(matNameContains, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        mats[m] = replacement;
                        matched = true;
                    }
                }
                if (matched)
                {
                    rend.sharedMaterials = mats;
                    if (mats.Length == 1) return rend;
                }
            }
            return null;
        }

        private static Light MakePointLight(Transform parent, string name, Vector3 localPos, Color col, float range, float intensity)
        {
            var lGo = new GameObject(name);
            lGo.transform.SetParent(parent, false);
            lGo.transform.localPosition = localPos;
            Light l = lGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        private static GameObject MakeSoftParticles(
            Transform parent,
            string name,
            Vector3 localPos,
            Color col,
            float speed,
            float rate,
            float startSize,
            float lifetime,
            float radius,
            Material mat,
            Quaternion localRot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = startSize;
            main.startColor = col;
            main.maxParticles = 64;
            main.loop = true;
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = rate;
            ParticleSystem.ShapeModule sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = radius;
            if (go.TryGetComponent(out ParticleSystemRenderer psr))
            {
                if (mat != null) psr.sharedMaterial = mat;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }
            return go;
        }

        private static Transform FindChildByName(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform hit = FindChildByName(root.GetChild(i), targetName);
                if (hit != null) return hit;
            }
            return null;
        }

        private static GameObject FindChildGameObject(Transform root, string targetName)
        {
            Transform t = FindChildByName(root, targetName);
            return t != null ? t.gameObject : null;
        }

        private static void BuildPostFx(Transform parent)
        {
            var volGo = new GameObject("GlobalPostFX");
            volGo.transform.SetParent(parent, false);
            Volume vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostFxPath) != null)
            {
                AssetDatabase.DeleteAsset(PostFxPath);
            }

            VolumeProfile prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, PostFxPath);
            AddVolumeComp<Tonemapping>(prof, tm => tm.mode.Override(TonemappingMode.ACES));
            AddVolumeComp<Bloom>(prof, bl => { bl.threshold.Override(1.1f); bl.intensity.Override(0.16f); });
            AddVolumeComp<Vignette>(prof, vig => { vig.intensity.Override(0.14f); vig.smoothness.Override(0.28f); });
            AddVolumeComp<ColorAdjustments>(prof, ca => { ca.postExposure.Override(0.05f); ca.contrast.Override(8f); });
            EditorUtility.SetDirty(prof);
            vol.sharedProfile = prof;
        }

        private static void AddVolumeComp<T>(VolumeProfile prof, System.Action<T> init) where T : VolumeComponent
        {
            T comp = ScriptableObject.CreateInstance<T>();
            comp.name = typeof(T).Name;
            comp.active = true;
            init?.Invoke(comp);
            AssetDatabase.AddObjectToAsset(comp, prof);
            prof.components.Add(comp);
        }

        private static GameObject SavePrefab(GameObject go, string path)
        {
            GameObject pf = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return pf;
        }

        private static GameObject InstantiateModel(string assetPath, Transform parent, Material overrideMat, Vector3 localPos = default)
        {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (src == null) return null;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            inst.transform.localPosition = localPos;
            StripColliders(inst);
            if (overrideMat != null) ApplyMaterialRecursive(inst, overrideMat);
            return inst;
        }

        private static void StripColliders(GameObject go)
        {
            Collider[] cols = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) Object.DestroyImmediate(cols[i]);
        }

        private static void ApplyMaterialRecursive(GameObject go, Material mat)
        {
            Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++) rends[i].sharedMaterial = mat;
        }

        private static Bounds GetBounds(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.one * 0.5f);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        private static GameObject MakeBox(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool solid)
        {
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(parent, false);
            b.transform.localPosition = pos;
            b.transform.localScale = size;
            if (!solid) Object.DestroyImmediate(b.GetComponent<Collider>());
            if (mat != null) b.GetComponent<Renderer>().sharedMaterial = mat;
            return b;
        }

        private static void MakeLabel(Transform parent, string text, Vector3 pos, float charSize, Color color, Material signBgMat)
        {
            string[] lines = text.Split('\n');
            int maxChars = 1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Length > maxChars) maxChars = lines[i].Length;
            }

            var go = new GameObject("Label_" + lines[0]);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 36;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            Font f = GetDefaultFont();
            if (f != null)
            {
                tm.font = f;
                if (go.TryGetComponent(out MeshRenderer mr) && f.material != null)
                {
                    mr.sharedMaterial = f.material;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }
            }

            if (signBgMat != null)
            {
                GameObject bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
                bg.name = "SignBg";
                bg.transform.SetParent(go.transform, false);
                bg.transform.localPosition = new Vector3(0f, 0f, 0.05f);
                float bgW = maxChars * charSize * 2.05f + charSize * 3.4f;
                float bgH = lines.Length * charSize * 4.55f + charSize * 2.2f;
                bg.transform.localScale = new Vector3(bgW, bgH, 1f);
                Object.DestroyImmediate(bg.GetComponent<Collider>());
                MeshRenderer bgMr = bg.GetComponent<MeshRenderer>();
                bgMr.sharedMaterial = signBgMat;
                bgMr.shadowCastingMode = ShadowCastingMode.Off;
                bgMr.receiveShadows = false;
            }

            go.AddComponent<ShowcaseBillboard>();
        }

        private static Material MakeLit(string path, Color col, float smoothness, Color? emission = null, float emPower = 1f)
        {
            Material m = MakeCustomMat(path, "Universal Render Pipeline/Lit", null, col, smoothness);
            if (m != null && emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value * emPower);
                EditorUtility.SetDirty(m);
            }
            return m;
        }

        private static Material MakeTexLit(string path, string texFile, string normalFile, float smoothness, Color? emission = null, float emPower = 1f)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + texFile);
            Material m = MakeCustomMat(path, "Universal Render Pipeline/Lit", tex, Color.white, smoothness);
            if (m != null && !string.IsNullOrEmpty(normalFile))
            {
                Texture2D nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + normalFile);
                if (nrm != null)
                {
                    m.EnableKeyword("_NORMALMAP");
                    m.SetTexture("_BumpMap", nrm);
                }
            }
            if (m != null && emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value * emPower);
            }
            if (m != null) EditorUtility.SetDirty(m);
            return m;
        }

        private static Material MakeParticleMat(string path, string texFile, Color tint, bool additive)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + texFile);
            Material m = MakeCustomMat(path, "Universal Render Pipeline/Particles/Unlit", tex, tint, 0.0f);
            if (m != null)
            {
                ConfigureTransparentUnlit(m, additive, (int)RenderQueue.Transparent);
                EditorUtility.SetDirty(m);
            }
            return m;
        }

        private static void ConfigureTransparentUnlit(Material m, bool additive, int queue)
        {
            SetMatFloat(m, "_Surface", 1f);
            SetMatFloat(m, "_Blend", additive ? 2f : 0f);
            SetMatFloat(m, "_AlphaClip", 0f);
            SetMatFloat(m, "_ZWrite", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            if (m.HasProperty("_SrcBlendAlpha")) m.SetInt("_SrcBlendAlpha", (int)BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetInt("_DstBlendAlpha", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.renderQueue = queue;
        }

        private static Material MakeCustomMat(string path, string shaderName, Texture2D tex, Color col, float smoothness)
        {
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find(shaderName) ?? Shader.Find("Universal Render Pipeline/Lit");
            if (existing == null)
            {
                existing = new Material(sh);
                AssetDatabase.CreateAsset(existing, path);
            }
            else if (existing.shader != sh)
            {
                existing.shader = sh;
            }

            if (existing.HasProperty("_BaseColor")) existing.SetColor("_BaseColor", col);
            if (existing.HasProperty("_Color")) existing.SetColor("_Color", col);
            if (existing.HasProperty("_Smoothness")) existing.SetFloat("_Smoothness", smoothness);
            if (tex != null)
            {
                if (existing.HasProperty("_BaseMap")) existing.SetTexture("_BaseMap", tex);
                if (existing.HasProperty("_MainTex")) existing.SetTexture("_MainTex", tex);
            }
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static void SetMatFloat(Material m, string prop, float val)
        {
            if (m != null && m.HasProperty(prop)) m.SetFloat(prop, val);
        }

        private static void SetMatColor(Material m, string prop, Color val)
        {
            if (m != null && m.HasProperty(prop)) m.SetColor(prop, val);
        }

        private static TouchActionButton MakeTouchButton(
            Transform parent,
            string name,
            string label,
            Font font,
            int fontSize,
            Vector2 anchor,
            Vector2 offsetMin,
            Vector2 offsetMax,
            TouchActionButton.ActionKind kind,
            Color normalColor,
            Color pressedColor,
            bool toggleMode = false,
            Color? toggledColor = null)
        {
            GameObject go = MakeUiPanel(parent, name, anchor, anchor, offsetMin, offsetMax, normalColor);
            Text txt = MakeUiText(go.transform, "Lbl", label, font, fontSize, TextAnchor.MiddleCenter, Color.white);
            txt.raycastTarget = false;
            TouchActionButton tab = go.AddComponent<TouchActionButton>();
            tab.Configure(kind, go.GetComponent<Image>(), normalColor, pressedColor, toggleMode, toggledColor);
            return tab;
        }

        private static GameObject MakeUiPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            Image img = go.AddComponent<Image>();
            img.color = col;
            // Invisible full-screen layout containers must NOT block Android right-side drag-to-look!
            img.raycastTarget = col.a > 0.01f;
            return go;
        }

        private static Text MakeUiText(Transform parent, string name, string text, Font font, int size, TextAnchor align, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(8f, 2f);
            rt.offsetMax = new Vector2(-8f, -2f);
            Text t = go.AddComponent<Text>();
            t.text = text;
            t.font = font;
            t.fontSize = size;
            t.alignment = align;
            t.color = col;
            t.raycastTarget = false;
            return t;
        }

        private static Button MakeUiButton(Transform parent, string name, string label, Font font, int size, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color bg, out Text labelOut)
        {
            GameObject go = MakeUiPanel(parent, name, aMin, aMax, oMin, oMax, bg);
            Button btn = go.AddComponent<Button>();
            labelOut = MakeUiText(go.transform, "Lbl", label, font, size, TextAnchor.MiddleCenter, Color.white);
            return btn;
        }

        private static Font GetDefaultFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return f != null ? f : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static AudioClip Clip(string fileName) => AssetDatabase.LoadAssetAtPath<AudioClip>(AudDir + fileName);

        private static void SetObjectRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void EnsureFolder(string path)
        {
            string trimmed = path.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(trimmed)) return;
            string[] parts = trimmed.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
