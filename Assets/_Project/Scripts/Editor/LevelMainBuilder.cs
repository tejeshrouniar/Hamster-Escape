using System.Collections.Generic;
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

#pragma warning disable UAL0010, UAL0013

namespace HamsterEscape.Editor
{
    /// <summary>
    /// Builds KITTU THE HAMSTER — Level_Main.unity EXACTLY matching SqueakOut_Map_Layouts.zip
    /// (West -> East +X flow, 1 grid = 1m x 1m, Y = 0.0 -> -2.0 -> +3.5 -> +4.5 -> Exterior Birthday Set),
    /// with ALL 5 REAL cutscenes (CutsceneManager.cs), 29 Blender 5.3.1 props + 7 Poly Pizza CC0 props,
    /// full safe-area Android UI (virtual controls, Fear/Heart, Death badge X/10, Pause, Death Log),
    /// and clean Unity 6.7 VolumeProfile asset serialization (zero MissingReferenceException / CS0618)!
    /// </summary>
    public static class LevelMainBuilder
    {
        private const string Gen = "Assets/Models/Generated/";
        private const string PP = "Assets/Models/PolyPizza/";
        private const string PropsOld = "Assets/_Project/Art/Environment/Props/Models/";
        private const string PrefabOut = "Assets/Prefabs/Props/";
        private const string TexDir = "Assets/_Project/Art/Textures/SqueakOut/";
        private const string AudDir = "Assets/_Project/Audio/SqueakOut/";
        private const string MatOutDir = "Assets/_Project/Art/Materials/Kittu/";
        private const string PostFxDir = "Assets/_Project/Settings/Kittu/";
        private const string PipFwd = "Assets/Models/Generated/SM_Hamster_Pip_Forward.fbx";
        private const string PipTex = "Assets/_Project/Art/Characters/Hamster/Textures/TEX_Hamster_Pip.png";
        private const string SplashedFbx = "Assets/Models/Generated/SM_Kittu_Splashed.fbx";
        private const string ScenePath = "Assets/_Project/Scenes/Level_Main.unity";

        private static readonly string[] AllNewProps =
        {
            "SM_Wooden_Toy_Block", "SM_Pushable_Cork", "SM_Marker_Pen_Ramp", "SM_Twine_Tie",
            "SM_Cardboard_Strut_Small", "SM_Bath_Sponge_Pad", "SM_Pushable_Glass_Marble", "SM_Seesaw_Base",
            "SM_Pushable_Soda_Cap", "SM_Ceramic_Water_Basin", "SM_Pushable_Rubber_Eraser", "SM_YellowMarked_Bypass",
            "SM_Saucer_Dish", "SM_Pushable_Sunflower_Seed", "SM_Cardboard_Switch_Pin",
            "SM_Pushable_Jam_Jar_Lid", "SM_Rubber_Band_Coil", "SM_Wooden_Spoon_Bridge", "SM_Spice_Box_Shield",
            "SM_Foil_Chip_Bag_Strip", "SM_Dangling_Cotton_String", "SM_Hinged_Switch_Flap",
            "SM_Pushable_Foam_Sponge", "SM_Pushable_Sugar_Cube", "SM_MouseTrap_Snap",
            "SM_Brittle_Flap_OneBite", "SM_Fluffy_Pastel_Pillow", "SM_Sunlit_Window_Frame", "SM_Smoothie_Cup"
        };

        private static readonly HashSet<string> Pushables = new HashSet<string>
        {
            "SM_Pushable_Cork", "SM_Pushable_Glass_Marble", "SM_Pushable_Soda_Cap",
            "SM_Pushable_Rubber_Eraser", "SM_Pushable_Sunflower_Seed",
            "SM_Pushable_Jam_Jar_Lid", "SM_Pushable_Foam_Sponge", "SM_Pushable_Sugar_Cube"
        };

        [MenuItem("Hamster Escape/Build KITTU THE HAMSTER (Exact Blueprint Level_Main + All 5 Cutscenes)")]
        public static void BuildLevelMain()
        {
            EnsureFolder("Assets/Prefabs/Props");
            EnsureFolder("Assets/_Project/Art/Materials/Kittu");
            EnsureFolder("Assets/_Project/Settings/Kittu");
            SqueakOutRendererSetup.Ensure3DRenderer();
            PhysicsMaterial lowFriction = GetOrCreateLowFrictionMat();
            GeneratePropPrefabs(lowFriction);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SetActiveScene(scene);

            var act1 = new GameObject("Act1");
            var act2 = new GameObject("Act2");
            var act3 = new GameObject("Act3");
            var act4 = new GameObject("Act4");
            var lightVols = new GameObject("Lighting_Volumes");
            var checkpoints = new GameObject("Checkpoints");

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.80f, 0.72f, 0.56f);
            RenderSettings.fogDensity = 0.014f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.33f, 0.29f);

            var sunGo = new GameObject("DirectionalSun");
            sunGo.transform.SetParent(lightVols.transform, false);
            sunGo.transform.rotation = Quaternion.Euler(46f, -32f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = new Color(1.0f, 0.93f, 0.78f);
            sun.intensity = 1.15f; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.70f;

            // Clean Unity 6.7 VolumeProfile (delete/recreate + AddObjectToAsset -> ZERO MissingReferenceException!)
            var volGo = new GameObject("GlobalPostFX");
            volGo.transform.SetParent(lightVols.transform, false);
            var vol = volGo.AddComponent<Volume>(); vol.isGlobal = true;
            string profPath = PostFxDir + "PostFX_LevelMain.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath) != null) AssetDatabase.DeleteAsset(profPath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profPath);
            var tm = profile.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES); AssetDatabase.AddObjectToAsset(tm, profile);
            var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(0.95f); bloom.intensity.Override(0.24f); AssetDatabase.AddObjectToAsset(bloom, profile);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.16f); AssetDatabase.AddObjectToAsset(vig, profile);
            var ca = profile.Add<ColorAdjustments>(true); ca.saturation.Override(0f); AssetDatabase.AddObjectToAsset(ca, profile);
            EditorUtility.SetDirty(profile); AssetDatabase.SaveAssets();
            vol.sharedProfile = profile;

            SetupCore(out SqueakPlayer player, out SqueakCameraRig camRig, out GoreVfxPool vfxPool,
                out DeathManager deathMgr, out DeathRegistry deathReg, out CutsceneManager cutMgr,
                out GameObject hudRoot, out GameObject lbRoot, out Text sub, out Text titleTxt,
                out GameObject titleRoot, out GameObject creditsRoot, out Button skipBtn,
                out GameObject wheelGaugeRoot, out Image wheelGaugeFill, out RectTransform wheelGaugeNeedle, out Text wheelPrompt,
                out GameObject fearBarRoot, out Image fearBarFill,
                out AudioSource musicSrc, out AudioSource sfxSrc);

            // Materials
            Material mDryFloor = MakeTexMat("TEX_Cardboard_Dry.png", "TEX_Cardboard_Dry_Normal.png", new Vector2(3, 2), 0.16f, new Color(0.56f, 0.42f, 0.26f));
            Material mDryWall = MakeTexMat("TEX_Cardboard_Dry.png", "TEX_Cardboard_Dry_Normal.png", new Vector2(3, 2), 0.14f, new Color(0.72f, 0.56f, 0.36f));
            Material mWetFloor = MakeTexMat("TEX_Cardboard_Wet.png", "TEX_Cardboard_Wet_Normal.png", new Vector2(3, 2), 0.62f, new Color(0.36f, 0.28f, 0.20f));
            Material mKitchenFloor = MakeTexMat("TEX_Kitchen_Tile.png", null, new Vector2(4, 3), 0.58f, Color.white);
            Material mArch = MakeTexMat("TEX_Cardboard_Reinforced.png", null, new Vector2(2, 1), 0.20f, Color.white);
            Material mSafeGreen = MakeLitMat(new Color(0.24f, 0.88f, 0.38f), 0.3f, new Color(0.20f, 0.80f, 0.30f), 0.7f);
            Material mWarnYellow = MakeLitMat(new Color(1.0f, 0.84f, 0.18f), 0.35f, new Color(1.0f, 0.80f, 0.14f), 1.4f);
            Material mRedHot = MakeLitMat(new Color(1.0f, 0.18f, 0.12f), 0.45f, new Color(1.0f, 0.16f, 0.10f), 2.4f);
            Material mAmberWarm = MakeLitMat(new Color(1.0f, 0.78f, 0.24f), 0.40f, new Color(1.0f, 0.74f, 0.22f), 1.2f);
            Material mTape = MakeLitMat(new Color(0.95f, 0.82f, 0.24f), 0.82f);

            // Exact Blueprint Checkpoints (West entrances!)
            MakeCheckpoint(checkpoints.transform, "CP-1A", new Vector3(1.5f, 0.05f, 3.0f));
            MakeCheckpoint(checkpoints.transform, "CP-1B", new Vector3(9.2f, 0.05f, 3.0f));
            MakeCheckpoint(checkpoints.transform, "CP-2A", new Vector3(19.2f, -1.95f, 3.0f));
            MakeCheckpoint(checkpoints.transform, "CP-2B", new Vector3(31.2f, -1.95f, 3.0f));
            MakeCheckpoint(checkpoints.transform, "CP-2C", new Vector3(45.2f, -1.95f, 3.0f));
            MakeCheckpoint(checkpoints.transform, "CP-3A", new Vector3(55.2f, 3.55f, 3.0f));
            MakeCheckpoint(checkpoints.transform, "CP-3B", new Vector3(67.2f, 3.55f, 3.0f));
            MakeCheckpoint(checkpoints.transform, "CP-3C", new Vector3(77.2f, 3.55f, 3.0f));
            MakeCheckpoint(checkpoints.transform, "CP-4A", new Vector3(86.2f, 3.55f, 3.0f));

            // Smooth Act Tone Triggers
            MakeToneTrigger(lightVols.transform, "Tone_Act1", new Vector3(1.5f, 1.0f, 3.0f), new Vector3(3f, 4f, 6f), sun, vol, musicSrc,
                new Color(1.0f, 0.93f, 0.78f), 1.15f, new Color(0.36f, 0.33f, 0.29f), new Color(0.80f, 0.72f, 0.56f), 0.014f, 0.16f, 0f, Clip("mus_act1_sunny.wav"), 1.0f);
            MakeToneTrigger(lightVols.transform, "Tone_Act2", new Vector3(19.5f, -1.0f, 3.0f), new Vector3(3f, 4f, 4f), sun, vol, musicSrc,
                new Color(0.95f, 0.82f, 0.45f), 0.72f, new Color(0.28f, 0.24f, 0.18f), new Color(0.18f, 0.16f, 0.12f), 0.032f, 0.28f, -12f, Clip("mus_act2_lullaby.wav"), 0.88f);
            MakeToneTrigger(lightVols.transform, "Tone_Act3", new Vector3(55.5f, 4.5f, 3.0f), new Vector3(3f, 4f, 6f), sun, vol, musicSrc,
                new Color(0.68f, 0.82f, 1.0f), 0.86f, new Color(0.20f, 0.24f, 0.32f), new Color(0.08f, 0.09f, 0.14f), 0.028f, 0.36f, -22f, Clip("mus_act3_kitchen.wav"), 1.0f);
            MakeToneTrigger(lightVols.transform, "Tone_Act4", new Vector3(86.5f, 4.5f, 3.0f), new Vector3(3f, 4f, 3f), sun, vol, musicSrc,
                new Color(1.0f, 0.96f, 0.86f), 1.25f, new Color(0.45f, 0.44f, 0.42f), new Color(0.84f, 0.92f, 1.0f), 0.010f, 0.08f, 10f, Clip("mus_act4_choir.wav"), 1.0f);

            // ================ ACT 1: SUNNY BOX TOWN (Y = 0.0m, X = 0..18) ================
            // Zone 1A — Cardboard Castle Nursery (8m x 6m, x=0..8, z=0..6)
            var z1a = BuildRoomX(act1.transform, "Zone1A_Nursery", 0f, 8f, 0f, 6f, 0f, 3.6f, mDryFloor, mDryWall, openWest: false, openEast: true);
            SpawnProp(Gen + "SM_Shredded_Bedding.fbx", "Bedding_Nest_Clump", new Vector3(1.5f, 0.01f, 3.0f), Quaternion.identity, Vector3.one * 1.25f, false, z1a.transform);
            MakeSafeArch(z1a.transform, "Arch_1A_North", new Vector3(3.5f, 0f, 4.9f), 2.4f, 1.35f, 1.6f, mArch);
            MakeSafeArch(z1a.transform, "Arch_1A_South", new Vector3(3.5f, 0f, 1.1f), 2.4f, 1.35f, 1.6f, mArch);
            // Hand detects only inside open courtyard (radius 2.2m around x=4.2) so spawn at x=1.5 is 100% safe!
            Transform hand1A = AddHand(z1a.transform, "Hand_1A", new Vector3(4.2f, 4.5f, 2.9f), player, camRig, 2.2f);
            GameObject block1A = SpawnProp(Gen + "SM_Wooden_Toy_Block.fbx", "Wooden_Toy_Block", new Vector3(6.2f, 0f, 2.8f), Quaternion.identity, Vector3.one * 1.35f, true, z1a.transform);
            var blockRoll = block1A.AddComponent<HingedTrapProp>(); blockRoll.Configure(Vector3.zero, new Vector3(90f, 0f, 0f), 0.55f);
            ChewableProp strut1A = MakeChewable(z1a.transform, "Cardboard_Strut_Small", "SM_Cardboard_Strut_Small.fbx", new Vector3(5.6f, 0f, 2.0f), "CHEW STRUT", false, false, false);
            UnityEventTools.AddVoidPersistentListener(strut1A.OnChewedThrough, blockRoll.TriggerHinge);
            MakeStaticBox(z1a.transform, "Tape_Strip_Shiny", new Vector3(7.65f, 0.6f, 1.4f), new Vector3(0.14f, 1.2f, 1.6f), mTape);
            GameObject climb1A = MakeStaticBox(z1a.transform, "ClimbLedge_1A", new Vector3(6.8f, 0.28f, 4.7f), new Vector3(1.4f, 0.56f, 1.2f), mDryFloor);
            climb1A.SetActive(false);
            MakePushable(z1a.transform, "Pushable_Cork", "SM_Pushable_Cork.fbx", new Vector3(5.0f, 0f, 4.7f), "Cork", mWarnYellow);
            MakeSocket(z1a.transform, "CorkSocket_1A", new Vector3(5.9f, 0.08f, 4.7f), "Cork", mWarnYellow, mSafeGreen, climb1A);
            MakeChewable(z1a.transform, "Cardboard_Flap_Window", "SM_Cardboard_Wall_Dry.fbx", new Vector3(7.9f, 0f, 3.0f), "CHEW EXIT FLAP", false, false, false, "SM_Cardboard_Wall_Dry_50.fbx", "SM_Cardboard_Wall_Dry_Hole.fbx")
                .transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            MakeCue(z1a.transform, "Cue_1A_Cover", new Vector3(3.0f, 0.7f, 3.0f), "Duck under the thick brown arch! Flat hands can't crush cardboard that thick.", sub);

            // Zone 1B — Sunroom Box Maze (10m x 6m, x=8..18, z=0..6)
            var z1b = BuildRoomX(act1.transform, "Zone1B_SunroomBoxMaze", 8f, 18f, 0f, 6f, 0f, 4.4f, mDryFloor, mDryWall, openWest: true, openEast: true, hasFloor: false);
            MakeStaticBox(z1b.transform, "WestDeck_1B", new Vector3(10.8f, -0.25f, 3.0f), new Vector3(5.6f, 0.5f, 6.0f), mDryFloor);
            MakeStaticBox(z1b.transform, "EastDeck_1B", new Vector3(16.8f, -0.25f, 3.0f), new Vector3(2.8f, 0.5f, 6.0f), mDryFloor);
            GameObject marker1B = SpawnProp(Gen + "SM_Marker_Pen_Ramp.fbx", "Marker_Pen_Ramp", new Vector3(10.2f, 0f, 4.5f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, true, z1b.transform, groundToPosY: false);
            var markerHinge = marker1B.AddComponent<HingedTrapProp>(); markerHinge.Configure(new Vector3(-68f, 90f, 0f), new Vector3(0f, 90f, 0f), 0.5f);
            ChewableProp twine1B = MakeChewable(z1b.transform, "Twine_Tie", "SM_Twine_Tie.fbx", new Vector3(9.6f, 0f, 3.9f), "CHEW TWINE", false, false, false);
            UnityEventTools.AddVoidPersistentListener(twine1B.OnChewedThrough, markerHinge.TriggerHinge);
            var seesawPivot = new GameObject("HamsterWheel_SeesawRig"); seesawPivot.transform.SetParent(z1b.transform, false); seesawPivot.transform.position = new Vector3(12.6f, 0.2f, 3.0f);
            SpawnProp(Gen + "SM_Seesaw_Base.fbx", "SeesawBase", new Vector3(12.6f, 0.2f, 3.0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, false, seesawPivot.transform, groundToPosY: false);
            SpawnProp(PropsOld + "SM_ExerciseWheel_Stand.fbx", "WheelStand_1B", new Vector3(12.6f, 0.2f, 3.0f), Quaternion.identity, Vector3.one * 1.25f, false, seesawPivot.transform);
            GameObject drum1B = SpawnProp(PropsOld + "SM_ExerciseWheel.fbx", "WheelDrum_1B", new Vector3(12.6f, 1.18f, 3.0f), Quaternion.identity, Vector3.one * 1.25f, false, seesawPivot.transform, groundToPosY: false);
            GameObject fan1B = SpawnProp(PP + "PP_CeilingFan.fbx", "Ceiling_Mobile_Blades", new Vector3(14.5f, 3.9f, 3.0f), Quaternion.identity, Vector3.one, false, z1b.transform, groundToPosY: false);
            SpawnProp(Gen + "SM_Bath_Sponge_Pad.fbx", "Bath_Sponge_Pad", new Vector3(16.6f, 0f, 3.0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 1.35f, false, z1b.transform);
            var land1B = new GameObject("LandTarget_1B"); land1B.transform.SetParent(z1b.transform, false); land1B.transform.position = new Vector3(16.6f, 0.35f, 3.0f);
            var wheel1B = new GameObject("WheelPuzzle_1B").AddComponent<WheelLauncherPuzzle>();
            wheel1B.transform.SetParent(z1b.transform, false); wheel1B.transform.position = new Vector3(12.6f, 0.2f, 3.0f); wheel1B.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            wheel1B.Configure(true, drum1B != null ? drum1B.transform : null, seesawPivot.transform, land1B.transform, fan1B != null ? fan1B.transform : null,
                wheelGaugeRoot, wheelGaugeFill, wheelGaugeNeedle, wheelPrompt, Clip("sfx_wheel_spin.wav"), 3.1f);
            MakePushable(z1b.transform, "Pushable_Glass_Marble", "SM_Pushable_Glass_Marble.fbx", new Vector3(9.4f, 0f, 4.9f), "Marble", mWarnYellow);
            SocketTrigger mSock = MakeSocket(z1b.transform, "Counterweight_Socket", new Vector3(11.6f, 0.1f, 4.3f), "Marble", mWarnYellow, mSafeGreen);
            UnityEventTools.AddBoolPersistentListener(mSock.OnPuzzleStepComplete, wheel1B.SetTiltFixed, true);
            MakeCue(z1b.transform, "Cue_1B", new Vector3(9.6f, 0.7f, 2.8f), "Drop the marker ramp. Roll that glass marble onto the back flap to fix the angle.", sub);
            // Drop Hatch -> 2A (Y=-2.0m)
            var dest2A = new GameObject("Dest_2A"); dest2A.transform.SetParent(z1b.transform, false); dest2A.transform.position = new Vector3(19.2f, -1.95f, 3.0f);
            MakeStaticBox(z1b.transform, "DropHatchPad", new Vector3(17.5f, 0.04f, 4.5f), new Vector3(1.2f, 0.08f, 1.2f), mSafeGreen);
            MakeTriggerObj(z1b.transform, "DropHatch_1BTo2A", new Vector3(17.5f, 0.5f, 4.5f), new Vector3(1.2f, 1.0f, 1.2f)).AddComponent<DropHatchTrigger>().Configure(dest2A.transform, Clip("sfx_cardboard_rip.wav"));

            // ================ ACT 2: SOGGY CRAWLSPACE (Y = -2.0m, X = 18..54) ================
            // Zone 2A — Leaky Water-Bottle Tunnel (12m x 4m, x=18..30, z=1..5)
            var z2a = BuildRoomX(act2.transform, "Zone2A_WaterBottleTunnel", 18f, 30f, 1f, 5f, -2f, 3.6f, mWetFloor, mDryWall, openWest: false, openEast: true);
            MakeTriggerObj(z2a.transform, "Trig_Act2Intro", new Vector3(19.6f, -1.2f, 3.0f), new Vector3(1.8f, 2f, 3.8f)).AddComponent<CutsceneTrigger>().Configure(CutsceneTrigger.Beat.Act2Intro, cutMgr);
            MakeStaticBox(z2a.transform, "DryNorthShelf_2A", new Vector3(23.5f, -1.55f, 4.35f), new Vector3(8.5f, 0.9f, 1.3f), mDryFloor);
            SpawnProp(PropsOld + "SM_WaterBottle.fbx", "WaterBottle_Giant", new Vector3(23.8f, 0.3f, 2.5f), Quaternion.Euler(180f, 0f, 0f), Vector3.one * 1.55f, false, z2a.transform, groundToPosY: false);
            SpawnProp(Gen + "SM_Ceramic_Water_Basin.fbx", "Ceramic_Water_Basin", new Vector3(23.8f, -2f, 2.5f), Quaternion.identity, Vector3.one * 1.15f, false, z2a.transform);
            MakeStaticBox(z2a.transform, "Side_Catch_Tray", new Vector3(23.8f, -1.9f, 1.35f), new Vector3(2.2f, 0.2f, 0.7f), mArch);
            var wetKill = MakeTriggerObj(z2a.transform, "WetKill_2A", new Vector3(23.8f, -1.6f, 2.5f), new Vector3(4.8f, 0.7f, 2.4f)).AddComponent<UniqueDeathTrigger>();
            wetKill.Configure(DeathRegistry.StoryDeathId.Drowned, deathReg, true);
            GameObject cap2A = MakePushable(z2a.transform, "Pushable_Soda_Cap", "SM_Pushable_Soda_Cap.fbx", new Vector3(26.2f, -1.1f, 4.35f), "SodaCap", mWarnYellow);
            cap2A.SetActive(false);
            ChewableProp capStr = MakeChewable(z2a.transform, "CapString_2A", "SM_Twine_Tie.fbx", new Vector3(25.4f, -1.1f, 4.35f), "CHEW CAP STRING", false, false, false);
            UnityEventTools.AddBoolPersistentListener(capStr.OnChewedThrough, cap2A.SetActive, true);
            SocketTrigger spoutSock = MakeSocket(z2a.transform, "SpoutSocket_2A", new Vector3(23.8f, -1.9f, 2.5f), "SodaCap", mWarnYellow, mSafeGreen);
            UnityEventTools.AddBoolPersistentListener(spoutSock.OnPuzzleStepComplete, wetKill.SetArmed, false);

            // Zone 2B — Utility Duct & Vacuum Hall (14m x 5m, x=30..44, z=0.5..5.5)
            var z2b = BuildRoomX(act2.transform, "Zone2B_UtilityDuctVacuumHall", 30f, 44f, 0.5f, 5.5f, -2f, 3.8f, mWetFloor, mDryWall, openWest: true, openEast: true);
            SpawnProp(Gen + "SM_Vacuum_Hose.fbx", "Vacuum_Hose_Nozzle", new Vector3(40.2f, -2f, 3.0f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 1.4f, true, z2b.transform);
            var vacCone = GameObject.CreatePrimitive(PrimitiveType.Cube); vacCone.name = "VacuumCone_2B";
            vacCone.transform.SetParent(z2b.transform, false); vacCone.transform.position = new Vector3(36.0f, -1.5f, 3.0f); vacCone.transform.localScale = new Vector3(8.2f, 0.85f, 4.4f);
            Object.DestroyImmediate(vacCone.GetComponent<Collider>()); vacCone.GetComponent<Renderer>().sharedMaterial = MakeGlassMat(new Color(0.95f, 0.22f, 0.22f, 0.22f));
            Light vacLight = AddPtLight(z2b.transform, "VacLight_2B", new Vector3(39.4f, 0.0f, 3.0f), Color.red, 16f, 9f);
            var vacAud = new GameObject("VacAudio_2B").AddComponent<AudioSource>(); vacAud.transform.SetParent(z2b.transform, false); vacAud.spatialBlend = 0f;
            var vacZone = new GameObject("VacuumCycle_2B").AddComponent<VacuumCycleZone>();
            vacZone.transform.SetParent(z2b.transform, false); vacZone.transform.position = new Vector3(36.0f, -1.5f, 3.0f);
            vacZone.Configure(vacCone.transform, vacCone, vacLight, vacAud, Clip("sfx_vacuum_roar.wav"), new Vector3(4.5f, 1.5f, 2.5f));
            MakeMugShelter(z2b.transform, "Ceramic_Mug_Cover_1", new Vector3(34.0f, -2f, 1.8f));
            MakeMugShelter(z2b.transform, "Ceramic_Mug_Cover_2", new Vector3(37.5f, -2f, 4.2f));
            ChewableProp badWire = MakeChewable(z2b.transform, "Exposed_Wire_Spark", "SM_Exposed_Wire_Spark.fbx", new Vector3(42.0f, -2f, 1.5f), "DANGER WIRE", false, false, true);
            var wireKill = MakeTriggerObj(z2b.transform, "WireKill_2B", new Vector3(42.0f, -1.6f, 3.0f), new Vector3(1.1f, 0.6f, 4.8f)).AddComponent<UniqueDeathTrigger>();
            wireKill.Configure(DeathRegistry.StoryDeathId.CrispyNugget, deathReg, true);
            UnityEventTools.AddPersistentListener(badWire.OnLethalChew, wireKill.TriggerForPlayer);
            GameObject eraBridge = MakeStaticBox(z2b.transform, "EraserBridge_2B", new Vector3(42.0f, -1.84f, 3.0f), new Vector3(2.8f, 0.16f, 3.2f), mSafeGreen); eraBridge.SetActive(false);
            MakePushable(z2b.transform, "Pushable_Rubber_Eraser", "SM_Pushable_Rubber_Eraser.fbx", new Vector3(41.1f, -2f, 4.3f), "Eraser", mWarnYellow);
            SocketTrigger eSock = MakeSocket(z2b.transform, "EraserSocket_2B", new Vector3(42.0f, -1.9f, 3.0f), "Eraser", mWarnYellow, mSafeGreen, eraBridge);
            UnityEventTools.AddBoolPersistentListener(eSock.OnPuzzleStepComplete, wireKill.SetArmed, false);
            MakeChewable(z2b.transform, "YellowMarked_Bypass_Panel", "SM_YellowMarked_Bypass.fbx", new Vector3(43.8f, -2f, 3.0f), "CHEW BYPASS PANEL", false, false, false)
                .transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            MakeCue(z2b.transform, "Cue_2B", new Vector3(31.8f, -1.2f, 3.0f), "Use the mugs when it pulls. Push the rubber eraser over the sparking wire!", sub);

            // Zone 2C — Pantry Shelf & Heat Vent (10m x 5m, x=44..54, z=0.5..5.5 -> exit Y=+3.5m)
            var z2c = BuildRoomX(act2.transform, "Zone2C_PantryShelfHeatVent", 44f, 54f, 0.5f, 5.5f, -2f, 4.0f, mWetFloor, mDryWall, openWest: true, openEast: true);
            SpawnProp(Gen + "SM_Saucer_Dish.fbx", "Saucer_Dish", new Vector3(45.8f, -2f, 4.4f), Quaternion.identity, Vector3.one * 1.25f, false, z2c.transform);
            MakePushable(z2c.transform, "Seed_1", "SM_Pushable_Sunflower_Seed.fbx", new Vector3(45.5f, -1.85f, 4.1f), "Seed", mWarnYellow);
            MakePushable(z2c.transform, "Seed_2", "SM_Pushable_Sunflower_Seed.fbx", new Vector3(46.0f, -1.85f, 4.5f), "Seed", mWarnYellow);
            MakePushable(z2c.transform, "Seed_3", "SM_Pushable_Sunflower_Seed.fbx", new Vector3(46.4f, -1.85f, 4.2f), "Seed", mWarnYellow);
            MakeStaticBox(z2c.transform, "Glue_Trap_Card", new Vector3(49.0f, -1.98f, 2.5f), new Vector3(3.6f, 0.04f, 3.8f), MakeLitMat(new Color(0.72f, 0.52f, 0.14f), 0.90f));
            SpawnProp(PP + "PP_ChocolateBar.fbx", "Chocolate_Chip_Bait", new Vector3(49.0f, -1.95f, 1.3f), Quaternion.identity, Vector3.one * 0.85f, false, z2c.transform);
            for (int si = -1; si <= 1; si++)
            {
                var gk = MakeTriggerObj(z2c.transform, $"GlueKill_{si}", new Vector3(49.0f + si * 1.15f, -1.85f, 2.5f), new Vector3(1.1f, 0.3f, 3.6f)).AddComponent<UniqueDeathTrigger>();
                gk.Configure(DeathRegistry.StoryDeathId.ForbiddenSnack, deathReg, true);
                var ss = MakeSocket(z2c.transform, $"SeedSock_{si}", new Vector3(49.0f + si * 1.15f, -1.9f, 2.5f), "Seed", mWarnYellow, mSafeGreen);
                UnityEventTools.AddBoolPersistentListener(ss.OnPuzzleStepComplete, gk.SetArmed, false);
            }
            SpawnProp(Gen + "SM_Hair_Dryer_Vent.fbx", "HairDryer_Nozzle", new Vector3(52.3f, -2f, 1.5f), Quaternion.identity, Vector3.one * 1.4f, true, z2c.transform);
            var coil = MakeStaticBox(z2c.transform, "DryerCoil_2C", new Vector3(52.4f, -1.9f, 3.8f), new Vector3(2.2f, 0.18f, 2.2f), mRedHot);
            Light dLight = AddPtLight(z2c.transform, "DryerLight_2C", new Vector3(52.4f, -0.5f, 3.8f), Color.red, 16f, 6f);
            var arr3A = new GameObject("Arrival_3A"); arr3A.transform.SetParent(z2c.transform, false); arr3A.transform.position = new Vector3(55.4f, 3.6f, 3.0f);
            var updraft = MakeTriggerObj(z2c.transform, "UpdraftLift_2C", new Vector3(52.4f, -1.2f, 3.8f), new Vector3(2.4f, 1.8f, 2.4f)).AddComponent<UpdraftLiftZone>();
            updraft.Configure(arr3A.transform, coil.GetComponent<Renderer>(), dLight, mAmberWarm, Clip("sfx_cardboard_rip.wav"));
            ChewableProp pin2C = MakeChewable(z2c.transform, "Cardboard_Switch_Pin", "SM_Cardboard_Switch_Pin.fbx", new Vector3(51.4f, -2f, 3.2f), "CHEW SWITCH PIN", false, false, false);
            UnityEventTools.AddVoidPersistentListener(pin2C.OnChewedThrough, updraft.SetSafeWarm);
            MakeCue(z2c.transform, "Cue_2C", new Vector3(45.5f, -1.2f, 3.0f), "Free chocolate? Definitely a trap. Push sunflower seeds, then cool the red dryer!", sub);

            // ================ ACT 3: THE GIANT'S KITCHEN (Y = +3.5m, X = 54..85) ================
            // Zone 3A — Countertop Blender Maze (12m x 6m, x=54..66, z=0..6)
            var z3a = BuildRoomX(act3.transform, "Zone3A_BlenderMaze", 54f, 66f, 0f, 6f, 3.5f, 4.8f, mKitchenFloor, mArch, openWest: false, openEast: true);
            MakeTriggerObj(z3a.transform, "Trig_Act3Kitchen", new Vector3(55.8f, 4.2f, 3.0f), new Vector3(1.8f, 2f, 5f)).AddComponent<CutsceneTrigger>().Configure(CutsceneTrigger.Beat.Act3Kitchen, cutMgr);
            Transform hand3A = AddHand(z3a.transform, "Hand_3A", new Vector3(61.5f, 8.0f, 3.0f), player, camRig, 2.8f);
            SpawnProp(Gen + "SM_Spice_Box_Shield.fbx", "Spice_3A_1", new Vector3(57.5f, 3.5f, 4.6f), Quaternion.identity, Vector3.one, true, z3a.transform);
            SpawnProp(Gen + "SM_Spice_Box_Shield.fbx", "Spice_3A_2", new Vector3(60.2f, 3.5f, 5.2f), Quaternion.identity, Vector3.one, true, z3a.transform);
            SpawnProp(Gen + "SM_Spice_Box_Shield.fbx", "Spice_3A_3", new Vector3(63.6f, 3.5f, 4.6f), Quaternion.identity, Vector3.one, true, z3a.transform);
            SpawnProp(PP + "PP_KitchenBlender.fbx", "Blender_Trap", new Vector3(60.6f, 3.5f, 2.6f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 1.45f, true, z3a.transform);
            MakeStaticBox(z3a.transform, "Blender_RedButton", new Vector3(60.6f, 3.6f, 1.1f), new Vector3(0.8f, 0.2f, 0.8f), mRedHot);
            var bKill = MakeTriggerObj(z3a.transform, "BlenderKill_3A", new Vector3(60.6f, 4.1f, 2.2f), new Vector3(3.0f, 1.3f, 3.4f)).AddComponent<UniqueDeathTrigger>();
            bKill.Configure(DeathRegistry.StoryDeathId.StrawberrySmoothie, deathReg, true);
            MakePushable(z3a.transform, "Pushable_Jam_Jar_Lid", "SM_Pushable_Jam_Jar_Lid.fbx", new Vector3(57.5f, 3.5f, 2.8f), "JamLid", mWarnYellow);
            SocketTrigger lSock = MakeSocket(z3a.transform, "LidSocket_3A", new Vector3(60.6f, 3.6f, 2.6f), "JamLid", mWarnYellow, mSafeGreen);
            UnityEventTools.AddBoolPersistentListener(lSock.OnPuzzleStepComplete, bKill.SetArmed, false);
            GameObject spoon = SpawnProp(Gen + "SM_Wooden_Spoon_Bridge.fbx", "Wooden_Spoon_Bridge", new Vector3(62.4f, 3.85f, 2.8f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 1.3f, true, z3a.transform, groundToPosY: false);
            var spHinge = spoon.AddComponent<HingedTrapProp>(); spHinge.Configure(new Vector3(-75f, -90f, 0f), new Vector3(0f, -90f, 0f), 0.5f);
            ChewableProp rb3A = MakeChewable(z3a.transform, "Rubber_Band_Coil", "SM_Rubber_Band_Coil.fbx", new Vector3(63.6f, 3.5f, 2.8f), "CHEW RUBBER BAND", false, false, false);
            UnityEventTools.AddVoidPersistentListener(rb3A.OnChewedThrough, spHinge.TriggerHinge);

            // Zone 3B — Silent TV Shelf (10m x 5m, x=66..76, z=0.5..5.5)
            var z3b = BuildRoomX(act3.transform, "Zone3B_SilentTVShelf", 66f, 76f, 0.5f, 5.5f, 3.5f, 4.4f, mKitchenFloor, mArch, openWest: true, openEast: true);
            GameObject tvObj = SpawnProp(PP + "PP_VintageTV.fbx", "Retro_CRT_TV", new Vector3(71.5f, 3.5f, 4.9f), Quaternion.identity, Vector3.one * 1.2f, true, z3b.transform);
            var tvStat = GameObject.CreatePrimitive(PrimitiveType.Quad); tvStat.name = "StaticScreen_3B";
            tvStat.transform.SetParent(tvObj.transform, false); tvStat.transform.localPosition = new Vector3(0.08f, 0.60f, -0.61f); tvStat.transform.localScale = new Vector3(0.95f, 0.72f, 1f);
            Object.DestroyImmediate(tvStat.GetComponent<Collider>()); tvStat.GetComponent<Renderer>().sharedMaterial = MakeTexMat("TEX_TV_Static.png", null, Vector2.one, 0.25f, Color.white, 2.4f);
            Light tvGlow = AddPtLight(z3b.transform, "TVGlow_3B", new Vector3(71.5f, 4.4f, 3.4f), new Color(0.75f, 0.9f, 1f), 20f, 11f);
            Light tvLed = AddPtLight(z3b.transform, "TVLed_3B", new Vector3(70.8f, 4.2f, 4.2f), Color.red, 8f, 4f);
            var tvAud = new GameObject("TVStaticAudio_3B").AddComponent<AudioSource>(); tvAud.transform.SetParent(z3b.transform, false); tvAud.spatialBlend = 0f;
            var fear = new GameObject("FearMeter_3B").AddComponent<FearMeter>(); fear.transform.SetParent(z3b.transform, false);
            fear.Configure(tvObj.transform, tvStat, tvGlow, tvLed, tvAud, Clip("sfx_tv_scare.wav"), wheelPrompt, fearBarRoot, fearBarFill);
            SpawnProp(Gen + "SM_Foil_Chip_Bag_Strip.fbx", "Foil_1", new Vector3(69.5f, 3.52f, 1.8f), Quaternion.identity, new Vector3(1.1f, 1f, 1.2f), false, z3b.transform);
            SpawnProp(Gen + "SM_Foil_Chip_Bag_Strip.fbx", "Foil_2", new Vector3(72.5f, 3.52f, 1.8f), Quaternion.identity, new Vector3(1.1f, 1f, 1.2f), false, z3b.transform);
            MakeTriggerObj(z3b.transform, "NoiseZone_3B", new Vector3(71.0f, 3.85f, 1.8f), new Vector3(6.8f, 0.8f, 2.2f)).AddComponent<StealthNoiseZone>().Configure(fear, 0.62f);
            SpawnProp(Gen + "SM_Spice_Box_Shield.fbx", "Spice_3B_1", new Vector3(69.2f, 3.5f, 3.4f), Quaternion.identity, Vector3.one, true, z3b.transform);
            SpawnProp(Gen + "SM_Spice_Box_Shield.fbx", "Spice_3B_2", new Vector3(71.2f, 3.5f, 3.4f), Quaternion.identity, Vector3.one, true, z3b.transform);
            SpawnProp(Gen + "SM_Spice_Box_Shield.fbx", "Spice_3B_3", new Vector3(73.2f, 3.5f, 3.4f), Quaternion.identity, Vector3.one, true, z3b.transform);
            GameObject flap3B = SpawnProp(Gen + "SM_Hinged_Switch_Flap.fbx", "Hinged_Switch_Flap", new Vector3(74.8f, 4.8f, 3.0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, false, z3b.transform, groundToPosY: false);
            var flHinge = flap3B.AddComponent<HingedTrapProp>(); flHinge.Configure(new Vector3(0f, 90f, 0f), new Vector3(0f, 90f, -90f), 0.45f);
            ChewableProp str3B = MakeChewable(z3b.transform, "Dangling_Cotton_String", "SM_Dangling_Cotton_String.fbx", new Vector3(74.8f, 3.5f, 4.2f), "CHEW STRING", false, false, false);
            UnityEventTools.AddVoidPersistentListener(str3B.OnChewedThrough, fear.DisableScare);
            UnityEventTools.AddVoidPersistentListener(str3B.OnChewedThrough, flHinge.TriggerHinge);
            MakePushable(z3b.transform, "Pushable_Foam_Sponge", "SM_Pushable_Foam_Sponge.fbx", new Vector3(74.2f, 3.5f, 1.6f), "Sponge", mWarnYellow);
            SocketTrigger spSock = MakeSocket(z3b.transform, "SpongeSocket_3B", new Vector3(74.8f, 3.6f, 3.0f), "Sponge", mWarnYellow, mSafeGreen);
            UnityEventTools.AddVoidPersistentListener(spSock.OnPuzzleStepComplete, fear.DisableScare);

            // Zone 3C — Book-Bridge & Mouse Trap (9m x 6m, x=76..85, z=0..6)
            var z3c = BuildRoomX(act3.transform, "Zone3C_BookBridge", 76f, 85f, 0f, 6f, 3.5f, 4.8f, mKitchenFloor, mArch, openWest: true, openEast: true);
            GameObject trap3C = SpawnProp(Gen + "SM_MouseTrap_Snap.fbx", "MouseTrap_Snap", new Vector3(80.6f, 3.5f, 2.8f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 1.3f, false, z3c.transform);
            Transform barT = trap3C != null ? trap3C.transform.Find("Mesh/MouseTrap_Bar") : null;
            var barH = barT != null ? barT.gameObject.AddComponent<HingedTrapProp>() : null;
            if (barH != null) barH.Configure(barT.localEulerAngles, Vector3.zero, 0.14f);
            var tKill = MakeTriggerObj(z3c.transform, "TrapKill_3C", new Vector3(80.6f, 3.9f, 2.8f), new Vector3(2.8f, 1.0f, 3.8f)).AddComponent<UniqueDeathTrigger>();
            tKill.Configure(DeathRegistry.StoryDeathId.Bookmarked, deathReg, true);
            MakePushable(z3c.transform, "Pushable_Sugar_Cube", "SM_Pushable_Sugar_Cube.fbx", new Vector3(78.5f, 3.5f, 1.4f), "Sugar", mWarnYellow);
            SocketTrigger sugSock = MakeSocket(z3c.transform, "TrapSocket_3C", new Vector3(80.0f, 3.6f, 2.2f), "Sugar", mWarnYellow, mSafeGreen);
            if (barH != null) UnityEventTools.AddVoidPersistentListener(sugSock.OnPuzzleStepComplete, barH.TriggerHinge);
            GameObject dict = SpawnProp(PP + "PP_Book.fbx", "Dictionary_Hardcover_Bridge", new Vector3(82.4f, 5.2f, 3.0f), Quaternion.Euler(62f, 90f, 90f), new Vector3(0.55f, 2.0f, 1.85f), true, z3c.transform, groundToPosY: false);
            var dHinge = dict.AddComponent<HingedTrapProp>(); dHinge.Configure(new Vector3(62f, 90f, 90f), new Vector3(90f, 90f, 90f), 0.55f, new[] { tKill.gameObject });
            ChewableProp side3C = MakeChewable(z3c.transform, "Side_Cardboard_Strut", "SM_Cardboard_Strut_Small.fbx", new Vector3(81.6f, 3.5f, 5.0f), "CHEW SIDE STRUT", false, false, false);
            UnityEventTools.AddVoidPersistentListener(side3C.OnChewedThrough, dHinge.TriggerHinge);

            // ================ ACT 4: WINDOW SPRINT & BIRTHDAY ENDING (X = 85..118) ================
            // Zone 4A — Window Sprint Ramp (12m x 3m, x=85..97, z=1.5..4.5, Y=3.5 -> 4.5)
            var z4a = BuildRoomX(act4.transform, "Zone4A_WindowSprintRamp", 85f, 97f, 1.5f, 4.5f, 3.5f, 4.6f, mDryFloor, mArch, openWest: true, openEast: true, hasFloor: false);
            MakeRampX(z4a.transform, "Finale_Cardboard_Ramp", 85f, 97f, 3.5f, 4.5f, 3.0f, mDryFloor);
            MakeTriggerObj(z4a.transform, "Trig_Act4Chase", new Vector3(86.4f, 4.2f, 3.0f), new Vector3(1.6f, 2f, 2.8f)).AddComponent<CutsceneTrigger>().Configure(CutsceneTrigger.Beat.Act4Chase, cutMgr);
            Transform hand4A = AddHand(z4a.transform, "Hand_4A_Chase", new Vector3(87.8f, 8.2f, 3.0f), player, camRig, 2.8f);
            MakeChewable(z4a.transform, "Brittle_Flap_OneBite", "SM_Brittle_Flap_OneBite.fbx", new Vector3(89.0f, 3.85f, 3.0f), "CHOMP!", false, true, false)
                .transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            MakeSafeArch(z4a.transform, "FinaleTunnel_4A", new Vector3(91.8f, 4.05f, 3.0f), 2.4f, 1.45f, 3.6f, mArch);
            SpawnProp(Gen + "SM_Sunlit_Window_Frame.fbx", "Sunlit_Window_Frame", new Vector3(96.8f, 4.5f, 3.0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 1.25f, false, z4a.transform);
            SpawnProp(PropsOld + "SM_ExerciseWheel_Stand.fbx", "WheelStand_4A", new Vector3(94.8f, 4.3f, 3.0f), Quaternion.identity, Vector3.one * 1.25f, false, z4a.transform);
            GameObject drum4A = SpawnProp(PropsOld + "SM_ExerciseWheel.fbx", "WheelDrum_4A", new Vector3(94.8f, 5.28f, 3.0f), Quaternion.identity, Vector3.one * 1.25f, false, z4a.transform, groundToPosY: false);

            // Zone 4B — Exterior Birthday Set (8m x 6m, x=110..118, z=0..6, Y=4.5)
            var z4b = new GameObject("Zone4B_ExteriorBirthdaySet"); z4b.transform.SetParent(act4.transform, false);
            MakeStaticBox(z4b.transform, "Floor_4B", new Vector3(114f, 4.25f, 3f), new Vector3(14f, 0.5f, 12f), MakeLitMat(new Color(0.92f, 0.86f, 0.76f), 0.14f));
            SpawnProp(Gen + "SM_Fluffy_Pastel_Pillow.fbx", "Fluffy_Pastel_Pillow", new Vector3(112.0f, 4.5f, 3.0f), Quaternion.identity, Vector3.one, false, z4b.transform);
            GameObject bowl = SpawnProp(Gen + "SM_Bowl_Seeds_Ending.fbx", "Giant_Seed_Bowl", new Vector3(114.4f, 4.5f, 3.0f), Quaternion.identity, Vector3.one * 1.45f, false, z4b.transform);
            SpawnProp(PP + "PP_BirthdayCake.fbx", "PP_BirthdayCake", new Vector3(115.6f, 4.5f, 4.7f), Quaternion.identity, Vector3.one * 1.15f, false, z4b.transform, overrideTexPath: PP + "TEX_BirthdayCake.png");
            SpawnProp(Gen + "SM_Smoothie_Cup.fbx", "SM_Smoothie_Cup", new Vector3(116.8f, 4.5f, 3.2f), Quaternion.identity, Vector3.one * 1.25f, false, z4b.transform);
            GameObject hat = SpawnProp(Gen + "SM_Tiny_Party_Hat.fbx", "Tiny_Party_Hat", new Vector3(114.4f, 5.4f, 3.0f), Quaternion.identity, Vector3.one * 0.65f, false, z4b.transform, groundToPosY: false);
            var ownerGroup = new GameObject("OwnerBirthdayReveal"); ownerGroup.transform.SetParent(z4b.transform, false);
            SpawnProp(Gen + "SM_Owner_Silhouette.fbx", "Owner_Silhouette", new Vector3(116.2f, 4.5f, 5.0f), Quaternion.Euler(0f, 195f, 0f), Vector3.one * 1.7f, false, ownerGroup.transform);
            var sign = GameObject.CreatePrimitive(PrimitiveType.Cube); sign.name = "Birthday_Cardboard_Sign";
            sign.transform.SetParent(ownerGroup.transform, false); sign.transform.position = new Vector3(115.8f, 6.2f, 4.3f); sign.transform.rotation = Quaternion.Euler(0f, 20f, 0f); sign.transform.localScale = new Vector3(3.0f, 1.5f, 0.1f);
            sign.GetComponent<Renderer>().sharedMaterial = MakeTexMat("TEX_Birthday_Sign.png", null, Vector2.one, 0.12f, Color.white);
            GameObject roomba = SpawnProp(Gen + "SM_Roomba_Bot.fbx", "Roomba_Bot", new Vector3(116.0f, 4.5f, 1.2f), Quaternion.identity, Vector3.one * 1.15f, false, z4b.transform);
            var cam1 = new GameObject("CAM_1_WideReveal"); cam1.transform.SetParent(z4b.transform, false); cam1.transform.position = new Vector3(112.2f, 7.0f, -1.0f);
            var cam2 = new GameObject("CAM_2_CrashZoom"); cam2.transform.SetParent(z4b.transform, false); cam2.transform.position = new Vector3(113.1f, 5.3f, 1.7f);
            var land4B = new GameObject("Landing_4B"); land4B.transform.SetParent(z4b.transform, false); land4B.transform.position = new Vector3(114.4f, 5.0f, 3.0f);

            var wheel4A = new GameObject("Final_HamsterWheel_Rig").AddComponent<WheelLauncherPuzzle>();
            wheel4A.transform.SetParent(z4a.transform, false); wheel4A.transform.position = new Vector3(94.8f, 4.3f, 3.0f); wheel4A.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            wheel4A.Configure(false, drum4A != null ? drum4A.transform : null, null, land4B.transform, null,
                wheelGaugeRoot, wheelGaugeFill, wheelGaugeNeedle, wheelPrompt, Clip("sfx_wheel_spin.wav"), 6.0f);
            UnityEventTools.AddVoidPersistentListener(wheel4A.OnSafeLaunchLanded, cutMgr.TriggerEndingCutscene);

            // Wire ALL 5 real cutscenes into CutsceneManager!
            cutMgr.Configure(camRig, player, hudRoot, lbRoot, sub, titleRoot, titleTxt, creditsRoot, skipBtn,
                hand1A, hand3A, hand4A, fan1B != null ? fan1B.transform : null,
                hat != null ? hat.transform : null, ownerGroup, roomba != null ? roomba.transform : null,
                bowl != null ? bowl.transform : land4B.transform, cam1.transform, cam2.transform,
                musicSrc, sfxSrc,
                Clip("mus_act1_sunny.wav"), Clip("mus_act2_lullaby.wav"), Clip("mus_act3_kitchen.wav"), Clip("mus_act4_choir.wav"),
                Clip("sfx_thunder_boom.wav"), Clip("sfx_squeak_happy.wav"), Clip("sfx_squeak_scared.wav"),
                Clip("sfx_water_drip.wav"), Clip("sfx_hand_slam.wav"), Clip("sfx_sad_kazoo.wav"), Clip("sfx_roomba_bonk.wav"));

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LevelMainBuilder] Built KITTU THE HAMSTER Level_Main.unity matching all 12 blueprints + 5 live cutscenes + 29 prefabs!");
        }

        private static GameObject BuildRoomX(Transform parent, string name, float x0, float x1, float z0, float z1, float y, float h, Material mFloor, Material mWall, bool openWest, bool openEast, bool hasFloor = true)
        {
            var r = new GameObject(name); r.transform.SetParent(parent, false);
            float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f, w = x1 - x0, d = z1 - z0;
            if (hasFloor) MakeStaticBox(r.transform, "Floor", new Vector3(cx, y - 0.25f, cz), new Vector3(w + 0.2f, 0.5f, d + 0.2f), mFloor);
            MakeStaticBox(r.transform, "WallN", new Vector3(cx, y + h * 0.5f, z1 + 0.15f), new Vector3(w + 0.4f, h, 0.3f), mWall);
            MakeStaticBox(r.transform, "WallS", new Vector3(cx, y + h * 0.5f, z0 - 0.15f), new Vector3(w + 0.4f, h, 0.3f), mWall);
            if (!openWest) MakeStaticBox(r.transform, "WallW", new Vector3(x0 - 0.15f, y + h * 0.5f, cz), new Vector3(0.3f, h, d + 0.4f), mWall);
            if (!openEast) MakeStaticBox(r.transform, "WallE", new Vector3(x1 + 0.15f, y + h * 0.5f, cz), new Vector3(0.3f, h, d + 0.4f), mWall);
            else
            {
                float side = (d - 2.2f) * 0.5f;
                if (side > 0.1f)
                {
                    MakeStaticBox(r.transform, "EastN", new Vector3(x1, y + h * 0.5f, z1 - side * 0.5f), new Vector3(0.3f, h, side), mWall);
                    MakeStaticBox(r.transform, "EastS", new Vector3(x1, y + h * 0.5f, z0 + side * 0.5f), new Vector3(0.3f, h, side), mWall);
                    MakeStaticBox(r.transform, "EastTop", new Vector3(x1, y + 1.8f + (h - 1.8f) * 0.5f, cz), new Vector3(0.3f, h - 1.8f, 2.3f), mWall);
                }
            }
            return r;
        }

        private static void MakeRampX(Transform parent, string name, float x0, float x1, float y0, float y1, float d, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.SetParent(parent, false);
            float dx = x1 - x0, dy = y1 - y0, len = Mathf.Sqrt(dx * dx + dy * dy), ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            go.transform.position = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f - 0.08f, 3.0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            go.transform.localScale = new Vector3(len, 0.16f, d);
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void GeneratePropPrefabs(PhysicsMaterial lowFriction)
        {
            foreach (string propName in AllNewProps)
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(Gen + propName + ".fbx");
                if (asset == null) continue;
                var root = new GameObject(propName);
                var mesh = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
                mesh.name = "Mesh"; mesh.transform.localPosition = Vector3.zero; mesh.transform.localRotation = asset.transform.localRotation;
                var bc = root.AddComponent<BoxCollider>();
                if (Pushables.Contains(propName)) { bc.material = lowFriction; bc.size = new Vector3(0.75f, 0.45f, 0.75f); bc.center = new Vector3(0f, 0.225f, 0f); }
                else { Bounds b = ComputeBounds(root.transform); bc.center = b.center; bc.size = b.size; }
                PrefabUtility.SaveAsPrefabAsset(root, PrefabOut + propName + ".prefab");
                Object.DestroyImmediate(root);
            }
        }

        private static PhysicsMaterial GetOrCreateLowFrictionMat()
        {
            string p = PostFxDir + "Pushable_LowFriction.physicMaterial";
            var ex = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(p); if (ex != null) return ex;
            var pm = new PhysicsMaterial("Pushable_LowFriction") { dynamicFriction = 0.05f, staticFriction = 0.05f, bounciness = 0f, frictionCombine = PhysicsMaterialCombine.Minimum };
            AssetDatabase.CreateAsset(pm, p); return pm;
        }

        private static GameObject MakeStaticBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
            go.transform.SetParent(parent, false); go.transform.position = pos; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        private static void MakeSafeArch(Transform parent, string name, Vector3 pos, float w, float h, float depth, Material mat)
        {
            var root = new GameObject(name); root.transform.SetParent(parent, false); root.transform.position = pos; float t = 0.20f;
            MakeStaticBox(root.transform, "W", pos + new Vector3(-w * 0.5f + t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, depth), mat);
            MakeStaticBox(root.transform, "E", pos + new Vector3(w * 0.5f - t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, depth), mat);
            MakeStaticBox(root.transform, "Top", pos + new Vector3(0f, h + t * 0.5f, 0f), new Vector3(w, t, depth), mat);
            MakeTriggerObj(root.transform, "SafeZone", pos + new Vector3(0f, h * 0.5f, 0f), new Vector3(w - 0.3f, h, depth)).AddComponent<SafeCoverZone>();
        }

        private static void MakeMugShelter(Transform parent, string name, Vector3 pos)
        {
            SpawnProp(Gen + "SM_Heavy_Mug_Cover.fbx", name, pos, Quaternion.Euler(0f, 90f, 0f), Vector3.one * 1.3f, false, parent);
            MakeTriggerObj(parent, name + "_Safe", pos + new Vector3(0f, 0.65f, 0f), new Vector3(1.8f, 1.3f, 1.8f)).AddComponent<SafeCoverZone>();
        }

        private static Transform AddHand(Transform parent, string name, Vector3 pos, SqueakPlayer player, SqueakCameraRig camRig, float detectRadius)
        {
            var hand = SpawnProp(Gen + "SM_Giant_Hand_Hero.fbx", name, pos, Quaternion.identity, Vector3.one * 2.0f, false, parent, groundToPosY: false);
            var shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder); shadow.name = name + "_Shadow";
            shadow.transform.SetParent(parent, false); shadow.transform.position = new Vector3(pos.x, pos.y - 4.48f, pos.z);
            shadow.transform.localScale = new Vector3(2.1f, 0.012f, 2.1f);
            Object.DestroyImmediate(shadow.GetComponent<Collider>()); shadow.GetComponent<Renderer>().sharedMaterial = MakeLitMat(Color.black, 0.1f);
            if (hand != null) hand.AddComponent<HandFlattenHazardBridge>().Configure(player, camRig, shadow.transform, Clip("sfx_hand_slam.wav"), detectRadius);
            return hand != null ? hand.transform : null;
        }

        private static ChewableProp MakeChewable(Transform parent, string name, string fbxFile, Vector3 pos, string label, bool reinforced, bool oneBite, bool lethalWire, string alt50 = null, string alt0 = null)
        {
            var root = new GameObject(name); root.transform.SetParent(parent, false); root.transform.position = pos;
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(Gen + fbxFile);
            GameObject s100 = null, s50 = null, s0 = null;
            if (asset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
                inst.name = "States"; inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = asset.transform.localRotation;
                Transform t1 = inst.transform.Find("State_100"), t2 = inst.transform.Find("State_50"), t3 = inst.transform.Find("State_0");
                s100 = t1 != null ? t1.gameObject : inst; s50 = t2 != null ? t2.gameObject : null; s0 = t3 != null ? t3.gameObject : null;
            }
            if (s50 == null && !string.IsNullOrEmpty(alt50)) { var a = AssetDatabase.LoadAssetAtPath<GameObject>(Gen + alt50); if (a != null) { s50 = (GameObject)PrefabUtility.InstantiatePrefab(a, root.transform); s50.transform.localPosition = Vector3.zero; s50.transform.localRotation = a.transform.localRotation; } }
            if (s0 == null && !string.IsNullOrEmpty(alt0)) { var a = AssetDatabase.LoadAssetAtPath<GameObject>(Gen + alt0); if (a != null) { s0 = (GameObject)PrefabUtility.InstantiatePrefab(a, root.transform); s0.transform.localPosition = Vector3.zero; s0.transform.localRotation = a.transform.localRotation; } }
            var bc = root.AddComponent<BoxCollider>(); bc.size = new Vector3(1.4f, 1.4f, 0.45f); bc.center = new Vector3(0f, 0.7f, 0f);
            var hl = GameObject.CreatePrimitive(PrimitiveType.Cube); hl.name = "Highlight"; hl.transform.SetParent(root.transform, false); hl.transform.localPosition = new Vector3(0f, 0.7f, 0f); hl.transform.localScale = new Vector3(1.55f, 1.5f, 0.5f);
            Object.DestroyImmediate(hl.GetComponent<Collider>()); hl.GetComponent<Renderer>().sharedMaterial = MakeGlassMat(new Color(1f, 0.85f, 0.18f, 0.30f));
            var cp = root.AddComponent<ChewableProp>(); cp.Configure(label, s100, s50, s0, bc, hl, reinforced, oneBite, lethalWire, Clip("sfx_chew_crunch.wav"), Clip("sfx_cardboard_rip.wav"), Clip("sfx_reinforced_thud.wav"));
            return cp;
        }

        private static GameObject MakePushable(Transform parent, string name, string fbxFile, Vector3 pos, string tag, Material glowMat)
        {
            GameObject go = SpawnProp(Gen + fbxFile, name, pos, Quaternion.identity, Vector3.one * 1.15f, true, parent);
            var glow = GameObject.CreatePrimitive(PrimitiveType.Cylinder); glow.name = "Glow"; glow.transform.SetParent(go.transform, false); glow.transform.localPosition = new Vector3(0f, 0.05f, 0f); glow.transform.localScale = new Vector3(1.1f, 0.03f, 1.1f);
            Object.DestroyImmediate(glow.GetComponent<Collider>()); glow.GetComponent<Renderer>().sharedMaterial = glowMat;
            go.AddComponent<PushableProp>().Configure(tag, 2.75f, glow, true);
            return go;
        }

        private static SocketTrigger MakeSocket(Transform parent, string name, Vector3 pos, string tag, Material waitMat, Material okMat, GameObject enableOnSolve = null)
        {
            var go = MakeTriggerObj(parent, name, pos, new Vector3(1.5f, 0.8f, 1.5f));
            var vis = GameObject.CreatePrimitive(PrimitiveType.Cylinder); vis.name = "Ring"; vis.transform.SetParent(go.transform, false); vis.transform.localScale = new Vector3(1.3f, 0.03f, 1.3f);
            Object.DestroyImmediate(vis.GetComponent<Collider>()); Renderer mr = vis.GetComponent<Renderer>(); mr.sharedMaterial = waitMat;
            var s = go.AddComponent<SocketTrigger>(); s.Configure(tag, mr, okMat, Clip("sfx_cardboard_rip.wav"), 1.25f, enableOnSolve); return s;
        }

        private static GameObject MakeTriggerObj(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = pos;
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size; return go;
        }

        private static void MakeCheckpoint(Transform parent, string id, Vector3 pos) { MakeTriggerObj(parent, id, pos, new Vector3(2.2f, 3f, 4f)).AddComponent<CheckpointTrigger>().Configure(id); }
        private static void MakeToneTrigger(Transform p, string n, Vector3 pos, Vector3 sz, Light sun, Volume vol, AudioSource mus, Color sc, float si, Color ac, Color fc, float fd, float vig, float sat, AudioClip c, float pitch)
        { MakeTriggerObj(p, n, pos, sz).AddComponent<ActToneTrigger>().Configure(sun, vol, mus, sc, si, ac, fc, fd, vig, sat, c, pitch); }
        private static void MakeCue(Transform p, string n, Vector3 pos, string txt, Text sub) { MakeTriggerObj(p, n, pos, new Vector3(2.2f, 2f, 5f)).AddComponent<SqueakStoryCue>().Configure(txt, sub); }
        private static Light AddPtLight(Transform p, string n, Vector3 pos, Color col, float i, float r) { var g = new GameObject(n); g.transform.SetParent(p, false); g.transform.position = pos; var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = col; l.intensity = i; l.range = r; return l; }

        private static GameObject SpawnProp(string path, string name, Vector3 pos, Quaternion rot, Vector3 scale, bool solidCol, Transform parent = null, bool groundToPosY = true, string overrideTexPath = null)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (asset == null) { Debug.LogWarning("[LevelMainBuilder] Missing model: " + path); return null; }
            var wrapper = new GameObject(name); if (parent != null) wrapper.transform.SetParent(parent, true);
            wrapper.transform.position = pos; wrapper.transform.rotation = rot; wrapper.transform.localScale = scale;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, wrapper.transform); model.name = "Mesh"; model.transform.localPosition = Vector3.zero; model.transform.localRotation = asset.transform.localRotation; model.transform.localScale = Vector3.one;
            foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            Bounds total = new Bounds(pos, Vector3.zero); bool hasB = false;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (!hasB) { total = r.bounds; hasB = true; } else total.Encapsulate(r.bounds);
                var ms = r.sharedMaterials; var dst = new Material[ms.Length];
                for (int i = 0; i < ms.Length; i++)
                {
                    if (!string.IsNullOrEmpty(overrideTexPath)) { dst[i] = MakeTexAbs(overrideTexPath, name + "_Tex"); continue; }
                    Color col = new Color(0.76f, 0.64f, 0.50f); float sm = 0.22f; float met = 0f; bool glass = false;
                    string mn = ms[i] != null ? ms[i].name.ToLowerInvariant() : string.Empty;
                    if (ms[i] != null)
                    {
                        if (ms[i].HasProperty("_BaseColor")) col = ms[i].GetColor("_BaseColor"); else if (ms[i].HasProperty("_Color")) col = ms[i].GetColor("_Color");
                        if (mn.Contains("glass")) { glass = true; col.a = 0.36f; } else if (mn.Contains("metal") || mn.Contains("brass") || mn.Contains("foil")) { met = 0.84f; sm = 0.78f; }
                    }
                    dst[i] = glass ? MakeGlassMat(col) : MakeLitMat(col, sm, metallic: met);
                }
                r.sharedMaterials = dst;
            }
            if (groundToPosY && hasB) { float dy = pos.y - total.min.y; model.transform.position += new Vector3(0f, dy, 0f); total.center += new Vector3(0f, dy, 0f); }
            if (solidCol && hasB)
            {
                Vector3 c = total.center, e = total.extents; Bounds lb = new Bounds(wrapper.transform.InverseTransformPoint(c), Vector3.zero);
                for (int sx = -1; sx <= 1; sx += 2) for (int sy = -1; sy <= 1; sy += 2) for (int sz = -1; sz <= 1; sz += 2)
                    lb.Encapsulate(wrapper.transform.InverseTransformPoint(c + new Vector3(sx * e.x, sy * e.y, sz * e.z)));
                var bc = wrapper.AddComponent<BoxCollider>(); bc.center = lb.center; bc.size = lb.size;
            }
            return wrapper;
        }

        private static Bounds ComputeBounds(Transform root)
        {
            Bounds b = new Bounds(Vector3.up * 0.25f, new Vector3(0.5f, 0.5f, 0.5f)); bool has = false;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true)) { if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds); }
            return b;
        }

        private static void SetupCore(
            out SqueakPlayer player, out SqueakCameraRig camRig, out GoreVfxPool vfxPool,
            out DeathManager deathMgr, out DeathRegistry deathReg, out CutsceneManager cutMgr,
            out GameObject hudRoot, out GameObject lbRoot, out Text sub, out Text titleTxt,
            out GameObject titleRoot, out GameObject creditsRoot, out Button skipBtn,
            out GameObject wheelGaugeRoot, out Image wheelGaugeFill, out RectTransform wheelGaugeNeedle, out Text wheelPrompt,
            out GameObject fearBarRoot, out Image fearBarFill,
            out AudioSource musicSrc, out AudioSource sfxSrc)
        {
            var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>();
            var sys = new GameObject("KittuSystems");
            musicSrc = sys.AddComponent<AudioSource>(); sfxSrc = sys.AddComponent<AudioSource>();
            vfxPool = sys.AddComponent<GoreVfxPool>();
            vfxPool.Configure(MakeBloodDecalMat(), MakeLitMat(new Color(0.84f, 0.03f, 0.06f), 0.75f), MakeLitMat(new Color(0.96f, 0.85f, 0.66f), 0.08f),
                MakeLitMat(new Color(0.1f, 0.09f, 0.1f), 0.08f), MakeLitMat(new Color(0.76f, 0.57f, 0.34f), 0.12f),
                MakeLitMat(new Color(0.45f, 0.96f, 1f), 0.8f, new Color(0.4f, 0.95f, 1f), 2.5f), MakeLitMat(new Color(0.32f, 0.74f, 0.92f), 0.85f));
            deathMgr = sys.AddComponent<DeathManager>();
            deathReg = sys.AddComponent<DeathRegistry>();
            deathReg.Configure(deathMgr, new[] { null, Clip("sfx_hand_slam.wav"), Clip("sfx_water_drip.wav"), Clip("sfx_wheel_spin.wav"), Clip("sfx_vacuum_roar.wav"), Clip("sfx_electric_zap.wav"), Clip("sfx_glue_squelch.wav"), Clip("sfx_hairdryer_pop.wav"), Clip("sfx_blender_whir.wav"), Clip("sfx_tv_scare.wav"), Clip("sfx_book_slam.wav") });
            cutMgr = sys.AddComponent<CutsceneManager>();

            var pGo = new GameObject("Kittu_Player"); pGo.tag = "Player"; pGo.transform.position = new Vector3(1.5f, 0.02f, 3.0f); pGo.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var cc = pGo.AddComponent<CharacterController>(); cc.height = 0.56f; cc.radius = 0.24f; cc.center = new Vector3(0f, 0.28f, 0f); cc.stepOffset = 0.28f;
            var vis = new GameObject("VisualRoot"); vis.transform.SetParent(pGo.transform, false);
            GameObject pipMesh = SpawnProp(PipFwd, "Kittu_PipModel", pGo.transform.position, Quaternion.Euler(0f, 90f, 0f), Vector3.one * 0.72f, false, vis.transform);
            if (pipMesh != null) foreach (Renderer r in pipMesh.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = MakePipMat();

            var camGo = new GameObject("MainCamera"); camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = RenderSettings.fogColor; cam.fieldOfView = 56f; cam.nearClipPlane = 0.08f;
            camGo.AddComponent<AudioListener>(); camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            camRig = camGo.AddComponent<SqueakCameraRig>(); camRig.Configure(pGo.transform, 90f, 2.45f);
            player = pGo.AddComponent<SqueakPlayer>();
            GameObject splashed = SpawnProp(SplashedFbx, "SplashedKittuTemplate", new Vector3(0f, -20f, 0f), Quaternion.identity, Vector3.one * 0.88f, false);
            if (splashed != null) splashed.SetActive(false);
            deathMgr.Configure(player, camRig, vfxPool, splashed, sfxSrc, Clip("sfx_blood_splat.wav"), Clip("sfx_squeak_scared.wav"));

            // FULL SAFE-AREA ANDROID UI
            var uiGo = new GameObject("UI");
            var canvas = uiGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = uiGo.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            uiGo.AddComponent<GraphicRaycaster>(); Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            hudRoot = new GameObject("GameplayHUD"); hudRoot.transform.SetParent(uiGo.transform, false);
            var gh = hudRoot.AddComponent<RectTransform>(); gh.anchorMin = Vector2.zero; gh.anchorMax = Vector2.one; gh.offsetMin = gh.offsetMax = Vector2.zero;
            MakeText(hudRoot.transform, "Controls", font, "WASD: Move  |  Mouse: Look  |  Space: Jump  |  Hold J/Click: Chew  |  E: Wheel  |  Hold C: Sneak", 18, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(1380, 28), new Color(1, 1, 1, 0.55f));

            // Chew prompt + progress bar
            var chewUi = new GameObject("ChewPromptUI"); chewUi.transform.SetParent(hudRoot.transform, false);
            var cuRt = chewUi.AddComponent<RectTransform>(); cuRt.anchorMin = cuRt.anchorMax = new Vector2(0.5f, 0); cuRt.anchoredPosition = new Vector2(0, 118); cuRt.sizeDelta = new Vector2(440, 76);
            chewUi.AddComponent<Image>().color = new Color(0.10f, 0.08f, 0.04f, 0.88f);
            Text chewTxt = MakeText(chewUi.transform, "Label", font, "HOLD [J / CLICK] TO CHEW", 22, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(420, 34), new Color(1, 0.86f, 0.24f));
            var barBg = new GameObject("BarBg"); barBg.transform.SetParent(chewUi.transform, false);
            var bbRt = barBg.AddComponent<RectTransform>(); bbRt.anchorMin = bbRt.anchorMax = new Vector2(0.5f, 0); bbRt.anchoredPosition = new Vector2(0, 18); bbRt.sizeDelta = new Vector2(360, 18);
            barBg.AddComponent<Image>().color = new Color(0.22f, 0.18f, 0.12f);
            var bfGo = new GameObject("Fill"); bfGo.transform.SetParent(barBg.transform, false);
            var bfRt = bfGo.AddComponent<RectTransform>(); bfRt.anchorMin = Vector2.zero; bfRt.anchorMax = Vector2.one; bfRt.offsetMin = new Vector2(2, 2); bfRt.offsetMax = new Vector2(-2, -2);
            Image chewFill = bfGo.AddComponent<Image>(); chewFill.type = Image.Type.Filled; chewFill.fillMethod = Image.FillMethod.Horizontal; chewFill.color = new Color(1, 0.82f, 0.18f);
            chewUi.SetActive(false); player.Configure(camRig, vis.transform, chewUi, chewFill, chewTxt);

            // Diegetic Wheel Launch Gauge (Amber/Green/Red + Needle)
            wheelGaugeRoot = new GameObject("WheelLaunchGauge"); wheelGaugeRoot.transform.SetParent(hudRoot.transform, false);
            var wgRt = wheelGaugeRoot.AddComponent<RectTransform>(); wgRt.anchorMin = wgRt.anchorMax = new Vector2(0.5f, 0.5f); wgRt.anchoredPosition = new Vector2(0, -150); wgRt.sizeDelta = new Vector2(400, 36);
            wheelGaugeRoot.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.10f, 0.94f);
            MakeZone(wheelGaugeRoot.transform, 0f, 0.45f, new Color(0.86f, 0.64f, 0.18f, 0.45f));
            MakeZone(wheelGaugeRoot.transform, 0.45f, 0.78f, new Color(0.22f, 0.88f, 0.34f, 0.65f));
            MakeZone(wheelGaugeRoot.transform, 0.78f, 1f, new Color(0.92f, 0.12f, 0.16f, 0.60f));
            var wfg = new GameObject("Fill"); wfg.transform.SetParent(wheelGaugeRoot.transform, false);
            var wfgRt = wfg.AddComponent<RectTransform>(); wfgRt.anchorMin = Vector2.zero; wfgRt.anchorMax = Vector2.one; wfgRt.offsetMin = new Vector2(4, 10); wfgRt.offsetMax = new Vector2(-4, -10);
            wheelGaugeFill = wfg.AddComponent<Image>(); wheelGaugeFill.type = Image.Type.Filled; wheelGaugeFill.fillMethod = Image.FillMethod.Horizontal;
            var nd = new GameObject("Needle"); nd.transform.SetParent(wheelGaugeRoot.transform, false);
            wheelGaugeNeedle = nd.AddComponent<RectTransform>(); wheelGaugeNeedle.anchorMin = wheelGaugeNeedle.anchorMax = new Vector2(0.5f, 0.5f); wheelGaugeNeedle.sizeDelta = new Vector2(6, 44); nd.AddComponent<Image>().color = Color.white;
            wheelGaugeRoot.SetActive(false);
            wheelPrompt = MakeText(hudRoot.transform, "WheelPrompt", font, "", 28, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -202), new Vector2(780, 44), new Color(1, 0.95f, 0.65f));

            // Fear Bar
            fearBarRoot = new GameObject("FearBar"); fearBarRoot.transform.SetParent(hudRoot.transform, false);
            var fbRt = fearBarRoot.AddComponent<RectTransform>(); fbRt.anchorMin = fbRt.anchorMax = new Vector2(0.5f, 1f); fbRt.anchoredPosition = new Vector2(0, -48); fbRt.sizeDelta = new Vector2(340, 26);
            fearBarRoot.AddComponent<Image>().color = new Color(0.12f, 0.04f, 0.06f, 0.88f);
            var ff = new GameObject("Fill"); ff.transform.SetParent(fearBarRoot.transform, false);
            var ffRt = ff.AddComponent<RectTransform>(); ffRt.anchorMin = Vector2.zero; ffRt.anchorMax = Vector2.one; ffRt.offsetMin = new Vector2(3, 3); ffRt.offsetMax = new Vector2(-3, -3);
            fearBarFill = ff.AddComponent<Image>(); fearBarFill.type = Image.Type.Filled; fearBarFill.fillMethod = Image.FillMethod.Horizontal;
            fearBarRoot.SetActive(false);

            // Real Cinema Letterbox Bars (solid black top/bottom!)
            lbRoot = new GameObject("CutsceneLetterbox"); lbRoot.transform.SetParent(uiGo.transform, false);
            var lbRt = lbRoot.AddComponent<RectTransform>(); lbRt.anchorMin = Vector2.zero; lbRt.anchorMax = Vector2.one; lbRt.offsetMin = lbRt.offsetMax = Vector2.zero;
            MakeBar(lbRoot.transform, "BarTop", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -55), 110);
            MakeBar(lbRoot.transform, "BarBot", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 55), 110);
            lbRoot.SetActive(false);

            sub = MakeText(uiGo.transform, "Subtitle", font, "", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 68), new Vector2(1420, 74), new Color(1, 0.97f, 0.90f));

            // Styled Title Card ("KITTU THE HAMSTER")
            titleRoot = new GameObject("TitleCard"); titleRoot.transform.SetParent(uiGo.transform, false);
            var tcRt = titleRoot.AddComponent<RectTransform>(); tcRt.anchorMin = tcRt.anchorMax = new Vector2(0.5f, 0.5f); tcRt.sizeDelta = new Vector2(960, 190);
            titleRoot.AddComponent<Image>().color = new Color(0.08f, 0.06f, 0.05f, 0.90f);
            titleTxt = MakeText(titleRoot.transform, "Txt", font, "KITTU THE HAMSTER", 64, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920, 160), new Color(1, 0.86f, 0.34f));
            titleRoot.SetActive(false);

            // Full Credits Screen
            creditsRoot = new GameObject("Credits"); creditsRoot.transform.SetParent(uiGo.transform, false);
            var crRt = creditsRoot.AddComponent<RectTransform>(); crRt.anchorMin = Vector2.zero; crRt.anchorMax = Vector2.one; crRt.offsetMin = crRt.offsetMax = Vector2.zero;
            creditsRoot.AddComponent<Image>().color = Color.black;
            MakeText(creditsRoot.transform, "Txt", font, "KITTU THE HAMSTER\nThanks for playing!", 56, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 300), new Color(1, 0.94f, 0.78f));
            creditsRoot.SetActive(false);

            // Visible SKIP >> button
            var skGo = new GameObject("SkipBtn"); skGo.transform.SetParent(uiGo.transform, false);
            var skRt = skGo.AddComponent<RectTransform>(); skRt.anchorMin = skRt.anchorMax = new Vector2(1, 1); skRt.anchoredPosition = new Vector2(-112, -52); skRt.sizeDelta = new Vector2(160, 50);
            skGo.AddComponent<Image>().color = new Color(0.14f, 0.12f, 0.14f, 0.88f);
            skipBtn = skGo.AddComponent<Button>();
            MakeText(skGo.transform, "Lbl", font, "SKIP >>", 22, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(146, 44), Color.white);
            skGo.SetActive(false);

            // Compact bottom Death Overlay (single-line stamp!)
            var deathOv = new GameObject("DeathOverlay"); deathOv.transform.SetParent(uiGo.transform, false);
            var doRt = deathOv.AddComponent<RectTransform>(); doRt.anchorMin = doRt.anchorMax = new Vector2(0.5f, 0); doRt.anchoredPosition = new Vector2(0, 148); doRt.sizeDelta = new Vector2(960, 224);
            deathOv.AddComponent<Image>().color = new Color(0.10f, 0.02f, 0.04f, 0.92f);
            Text stTitle = MakeText(deathOv.transform, "Stamp", font, "DEATH #1", 32, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(36, -50), new Vector2(670, 48), new Color(0.96f, 0.16f, 0.20f));
            Text stSub = MakeText(deathOv.transform, "Sub", font, "", 24, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(36, -110), new Vector2(650, 40), new Color(1, 0.96f, 0.90f));
            Text stProg = MakeText(deathOv.transform, "Prog", font, "Deaths: 0 / 10", 20, TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(36, 42), new Vector2(380, 34), new Color(1, 0.82f, 0.32f));
            var rBtnGo = new GameObject("RetryBtn"); rBtnGo.transform.SetParent(deathOv.transform, false);
            var rRt = rBtnGo.AddComponent<RectTransform>(); rRt.anchorMin = rRt.anchorMax = new Vector2(1, 0.5f); rRt.anchoredPosition = new Vector2(-148, 0); rRt.sizeDelta = new Vector2(236, 82);
            rBtnGo.AddComponent<Image>().color = new Color(0.84f, 0.08f, 0.12f);
            Button retryBtn = rBtnGo.AddComponent<Button>();
            MakeText(rBtnGo.transform, "Lbl", font, "RETRY", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220, 70), Color.white);
            deathOv.SetActive(false);

            uiGo.AddComponent<SqueakOutAndroidHud>().Configure(
                deathMgr, camRig, null, null, null, null, null, null, null, null, null, null, null, null,
                deathOv, stTitle, stSub, stProg, retryBtn, null, null, null, null, hudRoot);
        }

        private static void MakeBar(Transform parent, string name, Vector2 min, Vector2 max, Vector2 pos, float h)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>(); rt.anchorMin = min; rt.anchorMax = max; rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(0, h);
            go.AddComponent<Image>().color = Color.black;
        }

        private static void MakeZone(Transform parent, float xMin, float xMax, Color c)
        {
            var z = new GameObject("Z"); z.transform.SetParent(parent, false);
            var rt = z.AddComponent<RectTransform>(); rt.anchorMin = new Vector2(xMin, 0f); rt.anchorMax = new Vector2(xMax, 1f);
            rt.offsetMin = new Vector2(4, 4); rt.offsetMax = new Vector2(-4, -4); z.AddComponent<Image>().color = c;
        }

        private static Material MakeLitMat(Color color, float sm, Color? em = null, float emPow = 0f, float metallic = 0f)
        {
            string p = MatOutDir + $"MAT_{ColorUtility.ToHtmlStringRGBA(color)}_{Mathf.RoundToInt(sm * 100)}_{Mathf.RoundToInt(emPow * 10)}_{Mathf.RoundToInt(metallic * 100)}.mat";
            Material ex = AssetDatabase.LoadAssetAtPath<Material>(p); if (ex != null) return ex;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", sm); m.SetFloat("_Metallic", metallic);
            if (em.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", em.Value * emPow); }
            AssetDatabase.CreateAsset(m, p); return m;
        }

        private static Material MakeGlassMat(Color color)
        {
            string p = MatOutDir + $"MAT_Glass_{ColorUtility.ToHtmlStringRGBA(color)}.mat";
            Material ex = AssetDatabase.LoadAssetAtPath<Material>(p); if (ex != null) return ex;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", 0.92f); m.SetFloat("_Surface", 1f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000;
            AssetDatabase.CreateAsset(m, p); return m;
        }

        private static Material MakeTexMat(string file, string nrm, Vector2 tile, float sm, Color tint, float em = 0f)
        {
            string p = MatOutDir + $"MAT_LM_{file.Replace(".png", "")}_{ColorUtility.ToHtmlStringRGB(tint)}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")); AssetDatabase.CreateAsset(m, p); }
            m.SetColor("_BaseColor", tint); m.SetFloat("_Smoothness", sm);
            Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + file); if (t != null) { m.SetTexture("_BaseMap", t); m.SetTextureScale("_BaseMap", tile); }
            if (!string.IsNullOrEmpty(nrm)) { Texture2D nt = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + nrm); if (nt != null) { m.EnableKeyword("_NORMALMAP"); m.SetTexture("_BumpMap", nt); m.SetTextureScale("_BumpMap", tile); } }
            if (em > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.white * em); }
            EditorUtility.SetDirty(m); return m;
        }

        private static Material MakeTexAbs(string path, string key)
        {
            string p = MatOutDir + "MAT_C_" + key + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")); AssetDatabase.CreateAsset(m, p); }
            Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(path); if (t != null) m.SetTexture("_BaseMap", t);
            m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.30f); EditorUtility.SetDirty(m); return m;
        }

        private static Material MakePipMat()
        {
            string p = MatOutDir + "MAT_Pip_Hamster.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")); AssetDatabase.CreateAsset(m, p); }
            Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(PipTex); if (t != null) m.SetTexture("_BaseMap", t);
            m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.22f); EditorUtility.SetDirty(m); return m;
        }

        private static Material MakeBloodDecalMat()
        {
            string p = MatOutDir + "MAT_Blood_Splat_Decal_Cutout.mat";
            Material ex = AssetDatabase.LoadAssetAtPath<Material>(p); if (ex != null) return ex;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "TEX_Blood_Splat.png"); if (t != null) m.SetTexture("_BaseMap", t);
            m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.90f); m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.30f);
            m.EnableKeyword("_ALPHATEST_ON"); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = 2450;
            AssetDatabase.CreateAsset(m, p); return m;
        }

        private static AudioClip Clip(string f) => AssetDatabase.LoadAssetAtPath<AudioClip>(AudDir + f);

        private static Text MakeText(Transform parent, string name, Font font, string text, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 dims, Color color)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = pos;
            var t = go.AddComponent<Text>(); CrispTextFactory.ApplyCrispFormatting(t, font, text, size, align, color, dims, true); return t;
        }

        private static void EnsureFolder(string p)
        {
            if (AssetDatabase.IsValidFolder(p)) return;
            string[] parts = p.Split('/'); string cur = parts[0];
            for (int i = 1; i < parts.Length; i++) { string nxt = cur + "/" + parts[i]; if (!AssetDatabase.IsValidFolder(nxt)) AssetDatabase.CreateFolder(cur, parts[i]); cur = nxt; }
        }
    }
}
