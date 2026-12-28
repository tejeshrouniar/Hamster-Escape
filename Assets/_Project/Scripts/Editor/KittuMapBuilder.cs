using HamsterEscape.GameSystems;
using HamsterEscape.UI;
using UnityEditor;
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
    /// Builds all 12 DISTINCT, handcrafted cardboard-diorama maps for KITTU: THE ESCAPEE.
    /// Every map has its own unique room dimensions, partitions, stacked boxes, tunnels,
    /// props, lighting mood, active smashing Giant Hand, 1 signature death puzzle,
    /// stationary framed SM_ExitDoorway, clean SM_Kittu_Splashed.fbx + organic crimson
    /// TEX_Blood_Splat.png decal, and bottom-anchored compact Death Overlay!
    /// </summary>
    public static class KittuMapBuilder
    {
        private const string SceneDir = "Assets/_Project/Scenes/";
        private const string Gen = "Assets/Models/Generated/";
        private const string PropsOld = "Assets/_Project/Art/Environment/Props/Models/";
        private const string BoxOld = "Assets/_Project/Art/Environment/Cardboard/Models/";
        private const string TexDir = "Assets/_Project/Art/Textures/SqueakOut/";
        private const string AudDir = "Assets/_Project/Audio/SqueakOut/";
        private const string MatOutDir = "Assets/_Project/Art/Materials/Kittu/";
        private const string PostFxDir = "Assets/_Project/Settings/Kittu/";
        private const string PipFwd = "Assets/Models/Generated/SM_Hamster_Pip_Forward.fbx";
        private const string PipTex = "Assets/_Project/Art/Characters/Hamster/Textures/TEX_Hamster_Pip.png";
        private const string SplashedFbx = "Assets/Models/Generated/SM_Kittu_Splashed.fbx";

        private static readonly string[] SceneOrder =
        {
            "Map01_BoxTown",
            "Map02_LeakyHall",
            "Map03_SpinZone",
            "Map04_TapeDecoy",
            "Map05_VacuumHall",
            "Map06_SparkAlley",
            "Map07_HeatVent",
            "Map08_GlueTrap",
            "Map09_KitchenBlender",
            "Map10_QuietTV",
            "Map11_BookBridge",
            "Map12_BirthdayEnding"
        };

        private readonly struct BoxSpec
        {
            public readonly float Width;
            public readonly float Length;
            public readonly float WallHeight;
            public readonly float ExitX;
            public readonly float ExitZ;

            public BoxSpec(float w, float l, float h, float ex, float ez)
            {
                Width = w; Length = l; WallHeight = h; ExitX = ex; ExitZ = ez;
            }
        }

        // EVERY map has its OWN distinct room dimensions & exit placement!
        private static readonly BoxSpec[] Specs =
        {
            new BoxSpec(12f, 24f, 4.4f,  0.0f, 18.8f),  // 01 BoxTown: Wide cozy courtyard castle
            new BoxSpec( 7.6f, 28f, 3.8f, 0.0f, 22.8f), // 02 LeakyHall: Tight narrow wet drain tunnel
            new BoxSpec(14f, 22f, 5.2f,  0.0f, 16.8f),  // 03 SpinZone: Big open circular play arena
            new BoxSpec(12f, 24f, 4.2f,  2.2f, 18.8f),  // 04 TapeDecoy: Twin-lane fork maze
            new BoxSpec(12f, 28f, 4.6f, -2.6f, 22.6f),  // 05 VacuumHall: Zig-zag cover gallery
            new BoxSpec( 8.2f, 28f, 4.0f, 0.0f, 22.6f), // 06 SparkAlley: Tight catwalk alleyway
            new BoxSpec(11f, 24f, 4.2f,  2.4f, 18.8f),  // 07 HeatVent: Cross-wind blast shield hall
            new BoxSpec(13.5f, 24f, 4.2f, 0.0f, 18.8f), // 08 GlueTrap: Wide pantry slalom
            new BoxSpec(15f, 24f, 5.6f,  0.0f, 18.8f),  // 09 KitchenBlender: Giant checkerboard island
            new BoxSpec(14f, 26f, 5.2f,  2.8f, 20.6f),  // 10 QuietTV: Dark living room stealth hall
            new BoxSpec( 9.2f, 28f, 5.4f, 0.0f, 22.8f), // 11 BookBridge: Dramatic narrow library chasm
            new BoxSpec(20f, 20f, 5.0f,  0.0f,  0.0f),  // 12 BirthdayEnding: Bright sunlit party stage
        };

        [MenuItem("Hamster Escape/Build KITTU: THE ESCAPEE (All 12 Maps)")]
        public static void BuildAll()
        {
            EnsureFolder("Assets/_Project/Art/Materials/Kittu");
            EnsureFolder("Assets/_Project/Settings/Kittu");
            SqueakOutRendererSetup.Ensure3DRenderer();
            ConfigureTextures();

            var buildScenes = new EditorBuildSettingsScene[SceneOrder.Length];
            for (int i = 0; i < SceneOrder.Length; i++)
            {
                string next = i < SceneOrder.Length - 1 ? SceneOrder[i + 1] : string.Empty;
                BuildMap(i, SceneOrder[i], next);
                buildScenes[i] = new EditorBuildSettingsScene(SceneDir + SceneOrder[i] + ".unity", true);
            }

            EditorBuildSettings.scenes = buildScenes;
            EditorSceneManager.OpenScene(SceneDir + SceneOrder[0] + ".unity", OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[KittuMapBuilder] Built all 12 UNIQUE balanced-lit maps for KITTU: THE ESCAPEE!");
        }

        private static void BuildMap(int index, string mapName, string nextMap)
        {
            BoxSpec spec = Specs[index];
            bool isEnding = index == 11;
            bool isKitchen = index >= 8 && index <= 10;
            bool isCrawlspace = index >= 1 && index <= 7;

            Color fogCol, ambCol, sunCol, floorCol, wallCol;
            float fogDens, sunInt, vigInt, bloomInt;
            string musicFile;

            if (isEnding)
            {
                fogCol = new Color(0.84f, 0.93f, 1.0f); fogDens = 0.008f;
                ambCol = new Color(0.55f, 0.54f, 0.52f);
                sunCol = new Color(1.0f, 0.97f, 0.88f); sunInt = 1.25f;
                vigInt = 0.05f; bloomInt = 0.22f;
                floorCol = new Color(0.86f, 0.80f, 0.70f); wallCol = new Color(0.80f, 0.74f, 0.64f);
                musicFile = "mus_act4_choir.wav";
            }
            else if (isKitchen)
            {
                fogCol = new Color(0.08f, 0.09f, 0.14f); fogDens = 0.030f;
                ambCol = new Color(0.24f, 0.27f, 0.36f);
                sunCol = new Color(0.76f, 0.86f, 1.0f); sunInt = 0.92f;
                vigInt = 0.36f; bloomInt = 0.50f;
                floorCol = Color.white; wallCol = new Color(0.26f, 0.22f, 0.22f);
                musicFile = "mus_act3_kitchen.wav";
            }
            else if (isCrawlspace)
            {
                fogCol = new Color(0.18f, 0.17f, 0.13f); fogDens = 0.036f;
                ambCol = new Color(0.29f, 0.27f, 0.19f);
                sunCol = new Color(0.95f, 0.84f, 0.48f); sunInt = 0.80f;
                vigInt = 0.28f; bloomInt = 0.36f;
                floorCol = new Color(0.36f, 0.28f, 0.20f); wallCol = new Color(0.46f, 0.36f, 0.24f);
                musicFile = "mus_act2_lullaby.wav";
            }
            else
            {
                fogCol = new Color(0.78f, 0.68f, 0.54f); fogDens = 0.015f;
                ambCol = new Color(0.34f, 0.30f, 0.28f);
                sunCol = new Color(1.0f, 0.92f, 0.76f); sunInt = 1.12f;
                vigInt = 0.16f; bloomInt = 0.20f;
                floorCol = new Color(0.50f, 0.36f, 0.22f); wallCol = new Color(0.68f, 0.52f, 0.34f);
                musicFile = "mus_act1_sunny.wav";
            }

            Scene scene = NewLitScene(mapName, fogCol, fogDens, ambCol, sunCol, sunInt,
                new Vector3(46f, -28f, 0f), vigInt, bloomInt, 0.0f);

            SetupCore(out SqueakPlayer player, out SqueakCameraRig camRig, out GoreVfxPool vfxPool,
                out GameObject hudRoot, out GameObject lbRoot, out Text sub, out Text obj, out Text titleTxt,
                out GameObject titleRoot, out GameObject creditsRoot, out Button skipBtn,
                out AudioSource musicSrc, out AudioSource sfxSrc, isEnding ? new Vector3(0f, 0.45f, 0f) : Vector3.zero);

            if (isEnding)
            {
                BuildEndingLayout(player, camRig, hudRoot, lbRoot, sub, obj, titleTxt, titleRoot, creditsRoot, skipBtn, musicSrc, sfxSrc);
                EditorSceneManager.SaveScene(scene, SceneDir + mapName + ".unity");
                return;
            }

            Material mFloor = isKitchen
                ? MakeTexturedMat("TEX_Kitchen_Tile.png", null, new Vector2(4f, 6f), 0.55f, Color.white)
                : MakeTexturedMat(isCrawlspace ? "TEX_Cardboard_Wet.png" : "TEX_Cardboard_Dry.png",
                                  isCrawlspace ? "TEX_Cardboard_Wet_Normal.png" : "TEX_Cardboard_Dry_Normal.png",
                                  new Vector2(Mathf.Round(spec.Width * 0.4f), Mathf.Round(spec.Length * 0.3f)),
                                  isCrawlspace ? 0.52f : 0.16f, floorCol);
            Material mWall = MakeTexturedMat("TEX_Cardboard_Dry.png", "TEX_Cardboard_Dry_Normal.png", new Vector2(5f, 2f), 0.14f, wallCol);
            Material mArch = MakeTexturedMat("TEX_Cardboard_Reinforced.png", null, new Vector2(2f, 1f), 0.20f, Color.white);
            Material mDry = MakeTexturedMat("TEX_Cardboard_Dry.png", "TEX_Cardboard_Dry_Normal.png", new Vector2(2f, 2f), 0.18f, new Color(0.76f, 0.58f, 0.36f));

            float zCenter = spec.Length * 0.5f - 3.2f;
            float hw = spec.Width * 0.5f;
            MakeSolidBox("Floor", new Vector3(0f, -0.25f, zCenter), new Vector3(spec.Width + 0.6f, 0.5f, spec.Length + 0.6f), mFloor);
            MakeSolidBox("Wall_L", new Vector3(-hw - 0.25f, spec.WallHeight * 0.5f, zCenter), new Vector3(0.5f, spec.WallHeight, spec.Length + 0.8f), mWall);
            MakeSolidBox("Wall_R", new Vector3(hw + 0.25f, spec.WallHeight * 0.5f, zCenter), new Vector3(0.5f, spec.WallHeight, spec.Length + 0.8f), mWall);
            MakeSolidBox("Wall_Back", new Vector3(0f, spec.WallHeight * 0.5f, -3.4f), new Vector3(spec.Width + 1.0f, spec.WallHeight, 0.5f), mWall);
            MakeSolidBox("Wall_Front", new Vector3(0f, spec.WallHeight * 0.5f, spec.Length - 3.0f), new Vector3(spec.Width + 1.0f, spec.WallHeight, 0.5f), mWall);

            // Seal start room doorway tightly (2.4m opening on Map 1 for StarterChewDoor!)
            float divW = Mathf.Max(0.8f, (spec.Width - 2.4f) * 0.5f);
            float divX = 1.2f + divW * 0.5f;
            MakeSolidBox("Start_DivL", new Vector3(-divX, 1.4f, 3.4f), new Vector3(divW, 2.8f, 0.4f), mArch);
            MakeSolidBox("Start_DivR", new Vector3(divX, 1.4f, 3.4f), new Vector3(divW, 2.8f, 0.4f), mArch);
            MakeSolidBox("Start_Lintel", new Vector3(0f, 2.3f, 3.4f), new Vector3(2.6f, 1.0f, 0.4f), mArch);
            MakeSolidBox("Start_Roof", new Vector3(0f, 3.2f, 0.1f), new Vector3(spec.Width + 0.2f, 0.25f, 7.0f), mArch);

            Light flicker = null;
            if (isCrawlspace) flicker = AddPointLight("Bulb", new Vector3(0f, 3.4f, 10.5f), new Color(1.0f, 0.86f, 0.36f), 16f, 14f);
            if (isKitchen) AddPointLight("RedGlow", new Vector3(-2.5f, 2.7f, 10.5f), new Color(1.0f, 0.12f, 0.14f), 20f, 13f);

            // ACTIVE SMASHING GIANT HAND on EVERY playable map!
            GameObject hand = SpawnProp(Gen + "SM_Giant_Hand_Hero.fbx", "GiantHorrorHand", new Vector3(0f, 4.6f, 11.2f), Quaternion.identity, Vector3.one * 2.1f, false, groundToPosY: false);
            var shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shadow.name = "HandWarningShadow";
            shadow.transform.position = new Vector3(0f, 0.025f, 11.2f);
            shadow.transform.localScale = new Vector3(2.2f, 0.015f, 2.2f);
            Object.DestroyImmediate(shadow.GetComponent<Collider>());
            shadow.GetComponent<Renderer>().sharedMaterial = MakeLitMat(new Color(0.04f, 0.03f, 0.04f), 0.1f);
            if (hand != null) hand.AddComponent<HandFlattenHazardBridge>().Configure(player, camRig, shadow.transform, Clip("sfx_hand_slam.wav"));

            // UNIQUE handcrafted architecture + props + 1 signature death per map!
            Transform fanRef = BuildUniqueMapLayout(index, mArch, mDry, mWall, sfxSrc, sub);

            // Stationary real framed Exit Doorway!
            MakeRealExitDoorway("ExitDoorway", new Vector3(spec.ExitX, 0f, spec.ExitZ), nextMap, isKitchen ? new Color(1f, 0.92f, 0.65f) : new Color(0.45f, 0.95f, 0.55f));

            SqueakActDirector.ActKind kind = index == 0 ? SqueakActDirector.ActKind.Act1Opening
                : (index == 1 ? SqueakActDirector.ActKind.Act2Shift
                : (index == 8 ? SqueakActDirector.ActKind.Act3Kitchen
                : SqueakActDirector.ActKind.Act2Shift));
            bool runCutscene = (index == 0 || index == 1 || index == 8);
            var dir = new GameObject("ActDirector").AddComponent<SqueakActDirector>();
            dir.Configure(kind, string.Empty, "KITTU: THE ESCAPEE",
                camRig, player, hudRoot, lbRoot, sub, obj, titleTxt, titleRoot, creditsRoot, skipBtn,
                handActor: index == 0 ? (hand != null ? hand.transform : null) : null,
                ceilingFanBlades: fanRef, flickerLight: flicker,
                musicSource: musicSrc, sfxSource: sfxSrc,
                actMusic: Clip(musicFile), thunderClip: Clip("sfx_thunder_boom.wav"),
                squeakHappyClip: Clip("sfx_squeak_happy.wav"), squeakScaredClip: Clip("sfx_squeak_scared.wav"),
                handSlamClip: Clip("sfx_hand_slam.wav"), waterDripClip: Clip("sfx_water_drip.wav"));
            if (!runCutscene) dir.RequestSkip();

            EditorSceneManager.SaveScene(scene, SceneDir + mapName + ".unity");
        }

        private static Transform BuildUniqueMapLayout(int index, Material mArch, Material mDry, Material mWall, AudioSource sfxSrc, Text sub)
        {
            Transform fanRef = null;
            switch (index)
            {
                case 0: // 01 BoxTown: Cozy Castle Courtyard with stacked shipping boxes & hay!
                    SpawnProp(Gen + "SM_Shredded_Bedding.fbx", "Bedding", new Vector3(0f, 0.01f, 0f), Quaternion.identity, Vector3.one * 1.25f, false);
                    SpawnProp(PropsOld + "SM_Hay_Sheaf.fbx", "Hay_Start", new Vector3(-2.6f, 0f, 0.6f), Quaternion.identity, Vector3.one * 1.1f, true);
                    MakeChewDoor("StarterChewDoor", new Vector3(0f, 0f, 3.4f), CardboardChewSystem.WallKind.DryChewable, sfxSrc);
                    MakeCue("Cue_1", new Vector3(0f, 0.7f, 2.0f), "Weak wall. Soft grain. My teeth are ready.", sub);
                    SpawnProp(BoxOld + "SM_CardboardBox_Stack_A.fbx", "StackA_L", new Vector3(-4.2f, 0f, 9.2f), Quaternion.Euler(0f, 18f, 0f), Vector3.one * 1.3f, true);
                    SpawnProp(BoxOld + "SM_CardboardBox_Stack_B.fbx", "StackB_R", new Vector3(4.1f, 0f, 13.0f), Quaternion.Euler(0f, -22f, 0f), Vector3.one * 1.2f, true);
                    SpawnProp(BoxOld + "SM_CardboardBox_Open.fbx", "OpenBox", new Vector3(3.0f, 0f, 7.6f), Quaternion.Euler(0f, -35f, 0f), Vector3.one * 1.4f, true);
                    MakeHollowArch("CoverArch_1", new Vector3(-1.8f, 0f, 11.4f), 2.1f, 1.35f, 2.2f, mArch);
                    MakeHollowArch("CoverArch_2", new Vector3(1.8f, 0f, 15.2f), 2.1f, 1.35f, 2.2f, mArch);
                    break;

                case 1: // 02 LeakyHall: Tight Drain Tunnel with cage bars + glossy water pools!
                    SpawnProp(PropsOld + "SM_HorrorCageBar.fbx", "Cage_L", new Vector3(-3.3f, 0f, 9.0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, true);
                    SpawnProp(PropsOld + "SM_HorrorCageBar.fbx", "Cage_R", new Vector3(3.3f, 0f, 15.5f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, true);
                    MakeHollowArch("DrainArch_1", new Vector3(-1.8f, 0f, 7.2f), 1.9f, 1.35f, 2.0f, mArch);
                    MakeHollowArch("DrainArch_2", new Vector3(1.8f, 0f, 17.5f), 1.9f, 1.35f, 2.0f, mArch);
                    PlaceLeakPool(new Vector3(0.4f, 0f, 10.6f));
                    PlaceLeakPool(new Vector3(-0.8f, 0f, 15.0f));
                    MakeSolidBox("SidePlankL", new Vector3(-2.6f, 0.08f, 12.8f), new Vector3(1.1f, 0.16f, 7.8f), mDry);
                    break;

                case 2: // 03 SpinZone: Big Playroom Arena with Wheel + Ceiling Fan + Cardboard Tunnel!
                    SpawnProp(PropsOld + "SM_CardboardTunnel.fbx", "Tunnel_L", new Vector3(-4.2f, 0f, 8.8f), Quaternion.identity, Vector3.one * 1.1f, false);
                    MakeHollowArch("TunnelCol_L", new Vector3(-4.2f, 0f, 8.8f), 1.8f, 1.3f, 2.6f, mArch, invisible: true);
                    SpawnProp(PropsOld + "SM_CardboardTunnel.fbx", "Tunnel_R", new Vector3(4.2f, 0f, 12.4f), Quaternion.identity, Vector3.one * 1.1f, false);
                    MakeHollowArch("TunnelCol_R", new Vector3(4.2f, 0f, 12.4f), 1.8f, 1.3f, 2.6f, mArch, invisible: true);
                    SpawnProp(BoxOld + "SM_CardboardBox_Stack_A.fbx", "CornerStack", new Vector3(-5.0f, 0f, 14.8f), Quaternion.identity, Vector3.one * 1.3f, true);
                    SpawnProp(PropsOld + "SM_ExerciseWheel_Stand.fbx", "WheelStand", new Vector3(0f, 0f, 10.2f), Quaternion.identity, Vector3.one * 1.3f, true);
                    SpawnProp(PropsOld + "SM_ExerciseWheel.fbx", "WheelDrum", new Vector3(0f, 0.35f, 10.0f), Quaternion.identity, Vector3.one * 1.3f, false);
                    GameObject fan = SpawnProp(Gen + "SM_Ceiling_Fan.fbx", "CeilingFan", new Vector3(0f, 3.8f, 10.2f), Quaternion.identity, Vector3.one * 1.65f, false, groundToPosY: false);
                    fanRef = fan != null ? fan.transform : null;
                    MakeTrigger("Trap_FanZone", new Vector3(0f, 2.9f, 10.2f), new Vector3(3.2f, 1.2f, 3.2f)).AddComponent<WheelLauncherTrap>().ConfigureAudio(Clip("sfx_wheel_spin.wav"));
                    break;

                case 3: // 04 TapeDecoy: Twin-Lane Fork Maze (Left Wet Decoy vs Right Dry Door!)
                    MakeSolidBox("CenterSpine", new Vector3(0f, 1.3f, 14.0f), new Vector3(0.55f, 2.6f, 7.6f), mArch);
                    MakeSolidBox("WallL", new Vector3(-4.4f, 1.3f, 10.4f), new Vector3(2.8f, 2.6f, 0.4f), mWall);
                    MakeSolidBox("WallR", new Vector3(4.4f, 1.3f, 10.4f), new Vector3(2.8f, 2.6f, 0.4f), mWall);
                    GameObject decoy = MakeChewDoor("Door_DecoyWet", new Vector3(-1.8f, 0f, 10.4f), CardboardChewSystem.WallKind.WetCollapseTrap, sfxSrc);
                    decoy.AddComponent<SoggyCardboardTrap>().ConfigureAudio(Clip("sfx_cardboard_rip.wav"));
                    MakeChewDoor("Door_SafeDry", new Vector3(1.8f, 0f, 10.4f), CardboardChewSystem.WallKind.DryChewable, sfxSrc);
                    SpawnProp(BoxOld + "SM_CardboardBox_Single.fbx", "BoxDecorL", new Vector3(-4.2f, 0f, 16.0f), Quaternion.identity, Vector3.one * 1.2f, true);
                    MakeHollowArch("CoverSafeR", new Vector3(3.4f, 0f, 15.2f), 2.1f, 1.35f, 2.2f, mArch);
                    break;

                case 4: // 05 VacuumHall: Zig-Zag Baffle Gallery + 2 Hollow Ceramic Mugs!
                    MakeSolidBox("Baffle_1", new Vector3(-2.6f, 1.1f, 7.6f), new Vector3(5.6f, 2.2f, 0.45f), mWall);
                    MakeSolidBox("Baffle_2", new Vector3(2.6f, 1.1f, 16.4f), new Vector3(5.6f, 2.2f, 0.45f), mWall);
                    GameObject vac = SpawnProp(Gen + "SM_Vacuum_Hose.fbx", "VacuumHose", new Vector3(3.8f, 0f, 12.0f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 1.3f, true);
                    if (vac != null) vac.AddComponent<VacuumTrap>().ConfigureAudio(Clip("sfx_vacuum_roar.wav"));
                    SpawnProp(Gen + "SM_Heavy_Mug_Cover.fbx", "SafeMug_1", new Vector3(-2.4f, 0f, 12.0f), Quaternion.identity, Vector3.one * 1.3f, false);
                    MakeHollowArch("SafeMugCol_1", new Vector3(-2.4f, 0f, 12.0f), 1.9f, 1.3f, 1.9f, mArch, invisible: true);
                    SpawnProp(Gen + "SM_Heavy_Mug_Cover.fbx", "SafeMug_2", new Vector3(1.2f, 0f, 19.6f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 1.3f, false);
                    MakeHollowArch("SafeMugCol_2", new Vector3(1.2f, 0f, 19.6f), 1.9f, 1.3f, 1.9f, mArch, invisible: true);
                    break;

                case 5: // 06 SparkAlley: Tight Industrial Catwalk hopping over sparkling wires!
                    PlaceWire(new Vector3(0f, 0f, 8.8f));
                    PlaceWire(new Vector3(0f, 0f, 14.2f));
                    PlaceWire(new Vector3(0f, 0f, 18.4f));
                    MakeWalkableRamp("BridgeRamp_1", new Vector3(-2.2f, 0f, 8.8f), 1.5f, 4.2f, 0.35f, mDry);
                    MakeWalkableRamp("BridgeRamp_2", new Vector3(2.2f, 0f, 14.2f), 1.5f, 4.2f, 0.35f, mDry);
                    MakeHollowArch("AlleyShelter", new Vector3(-2.0f, 0f, 17.6f), 2.0f, 1.35f, 2.0f, mArch);
                    break;

                case 6: // 07 HeatVent: Cross-wind blast shields pausing between hair dryer cycles!
                    SpawnProp(Gen + "SM_Hair_Dryer_Vent.fbx", "HairDryer", new Vector3(4.0f, 0f, 12.2f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 1.4f, true);
                    MakeTrigger("Trap_HeatBlast", new Vector3(0.4f, 0.6f, 12.2f), new Vector3(6.0f, 1.2f, 1.5f)).AddComponent<HairDryerVentTrap>().ConfigureAudio(Clip("sfx_hairdryer_pop.wav"));
                    MakeSolidBox("Shield_1", new Vector3(-1.4f, 0.9f, 9.2f), new Vector3(2.6f, 1.8f, 0.45f), mArch);
                    MakeSolidBox("Shield_2", new Vector3(1.6f, 0.9f, 15.2f), new Vector3(2.6f, 1.8f, 0.45f), mArch);
                    MakeHollowArch("VentShelter", new Vector3(-3.0f, 0f, 12.2f), 2.0f, 1.35f, 2.2f, mArch);
                    break;

                case 7: // 08 GlueTrap: Pantry Shelf Slalom with giant veggies & sticky strips!
                    PlaceGlue(new Vector3(-1.8f, 0f, 8.6f));
                    PlaceGlue(new Vector3(1.8f, 0f, 12.2f));
                    PlaceGlue(new Vector3(-1.6f, 0f, 15.8f));
                    SpawnProp(PropsOld + "SM_Carrot.fbx", "GiantCarrot", new Vector3(-4.6f, 0f, 10.6f), Quaternion.identity, Vector3.one * 2.2f, true);
                    SpawnProp(PropsOld + "SM_Cucumber.fbx", "GiantCucumber", new Vector3(4.4f, 0f, 8.8f), Quaternion.Euler(0f, 40f, 0f), Vector3.one * 2.2f, true);
                    SpawnProp(PropsOld + "SM_Grapes.fbx", "GiantGrapes", new Vector3(4.6f, 0f, 15.0f), Quaternion.identity, Vector3.one * 2.0f, true);
                    MakeHollowArch("PantryArch", new Vector3(0f, 0f, 12.2f), 2.0f, 1.35f, 2.0f, mArch);
                    break;

                case 8: // 09 KitchenBlender: Giant checkerboard counter island + red alarm!
                    SpawnProp(Gen + "SM_Blender_Trap.fbx", "GiantBlender", new Vector3(0f, 0f, 10.8f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 1.8f, true);
                    MakeTrigger("Trap_Blender", new Vector3(0f, 0.7f, 10.8f), new Vector3(2.4f, 1.5f, 2.4f)).AddComponent<BlenderTrap>().ConfigureAudio(Clip("sfx_blender_whir.wav"));
                    SpawnProp(BoxOld + "SM_CardboardBox_Stack_A.fbx", "IslandStack_L", new Vector3(-4.8f, 0f, 9.6f), Quaternion.identity, Vector3.one * 1.4f, true);
                    SpawnProp(BoxOld + "SM_CardboardBox_Stack_B.fbx", "IslandStack_R", new Vector3(4.8f, 0f, 12.8f), Quaternion.identity, Vector3.one * 1.4f, true);
                    MakeHollowArch("KitchenArch_1", new Vector3(-3.2f, 0f, 14.0f), 2.2f, 1.35f, 2.4f, mArch);
                    MakeHollowArch("KitchenArch_2", new Vector3(3.2f, 0f, 8.2f), 2.2f, 1.35f, 2.4f, mArch);
                    MakeBloodDecalQuad("KitchenBlood", new Vector3(-1.5f, 0.02f, 10.4f), 2.2f);
                    break;

                case 9: // 10 QuietTV: Dark Stealth Living Room with 3 diagonal screen walls!
                    MakeSolidBox("StealthWall_1", new Vector3(-2.6f, 1.1f, 7.6f), new Vector3(4.2f, 2.2f, 0.4f), mArch);
                    MakeSolidBox("StealthWall_2", new Vector3(2.2f, 1.1f, 12.4f), new Vector3(4.2f, 2.2f, 0.4f), mArch);
                    MakeSolidBox("StealthWall_3", new Vector3(-1.8f, 1.1f, 16.8f), new Vector3(4.2f, 2.2f, 0.4f), mArch);
                    GameObject tv = SpawnProp(Gen + "SM_TV_Set_Small.fbx", "ScareTV", new Vector3(-4.2f, 0f, 12.2f), Quaternion.Euler(0f, 65f, 0f), Vector3.one * 1.4f, true);
                    if (tv != null)
                    {
                        var matS = MakeTexturedMat("TEX_TV_Static.png", null, Vector2.one, 0.25f, Color.white, 1.35f);
                        foreach (Renderer r in tv.GetComponentsInChildren<Renderer>(true))
                        {
                            var ms = r.sharedMaterials;
                            for (int i = 0; i < ms.Length; i++) if (ms[i] != null && ms[i].name.Contains("Screen")) ms[i] = matS;
                            r.sharedMaterials = ms;
                        }
                        tv.AddComponent<ScareTvTrap>().ConfigureAudio(Clip("sfx_tv_scare.wav"));
                    }
                    break;

                case 10: // 11 BookBridge: Narrow library chasm + leaning book + sunlit final ramp!
                    SpawnProp(Gen + "SM_Mouse_Trap_Bar.fbx", "MouseTrap", new Vector3(0f, 0f, 11.4f), Quaternion.identity, Vector3.one * 1.3f, true);
                    SpawnProp(Gen + "SM_Giant_Book_Prop.fbx", "GiantDictionary", new Vector3(0f, 1.9f, 11.4f), Quaternion.identity, Vector3.one, true, groundToPosY: false);
                    MakeTrigger("Trap_Book", new Vector3(0f, 0.55f, 11.4f), new Vector3(2.0f, 1.2f, 2.4f)).AddComponent<FallingBookTrap>().ConfigureAudio(Clip("sfx_book_slam.wav"));
                    MakeHollowArch("LibArch_L", new Vector3(-2.6f, 0f, 15.8f), 2.0f, 1.35f, 2.2f, mArch);
                    MakeWalkableRamp("FinalRamp", new Vector3(0f, 0f, 19.6f), 3.0f, 3.8f, 0.9f, mDry);
                    AddPointLight("WindowBeam", new Vector3(0f, 4.6f, 22.8f), new Color(1.0f, 0.96f, 0.80f), 28f, 16f);
                    break;
            }
            return fanRef;
        }

        private static void BuildEndingLayout(
            SqueakPlayer player, SqueakCameraRig camRig, GameObject hudRoot, GameObject lbRoot,
            Text sub, Text obj, Text titleTxt, GameObject titleRoot, GameObject creditsRoot, Button skipBtn,
            AudioSource musicSrc, AudioSource sfxSrc)
        {
            MakeSolidBox("Floor", new Vector3(0f, -0.25f, 0f), new Vector3(22f, 0.5f, 22f), MakeLitMat(new Color(0.88f, 0.82f, 0.72f), 0.14f));
            SpawnProp(Gen + "SM_Bowl_Seeds_Ending.fbx", "GiantSeedBowl", Vector3.zero, Quaternion.identity, Vector3.one * 1.45f, false);
            GameObject hand = SpawnProp(Gen + "SM_Giant_Hand_Hero.fbx", "Hand_PartyBoop", new Vector3(0f, 4.4f, 0f), Quaternion.identity, Vector3.one * 2.0f, false, groundToPosY: false);
            GameObject hat = SpawnProp(Gen + "SM_Tiny_Party_Hat.fbx", "PinkPartyHat", new Vector3(0f, 2.8f, 0f), Quaternion.identity, Vector3.one * 0.65f, false, groundToPosY: false);

            var ownerGroup = new GameObject("OwnerBirthdayReveal");
            SpawnProp(Gen + "SM_Owner_Silhouette.fbx", "Owner", new Vector3(0f, 0f, 3.8f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 1.7f, false, ownerGroup.transform);
            var sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sign.name = "BirthdaySignBoard";
            sign.transform.SetParent(ownerGroup.transform, false);
            sign.transform.position = new Vector3(0f, 1.9f, 2.65f);
            sign.transform.localScale = new Vector3(3.2f, 1.6f, 0.10f);
            sign.GetComponent<Renderer>().sharedMaterial = MakeTexturedMat("TEX_Birthday_Sign.png", null, Vector2.one, 0.12f, Color.white);
            ownerGroup.SetActive(false);

            GameObject roomba = SpawnProp(Gen + "SM_Roomba_Bot.fbx", "RoombaStinger", new Vector3(-2.6f, 0f, 0f), Quaternion.identity, Vector3.one * 1.15f, false);

            new GameObject("ActDirector").AddComponent<SqueakActDirector>().Configure(
                SqueakActDirector.ActKind.Act4Ending,
                "HAPPY 1ST BIRTHDAY, KITTU!", "KITTU: THE ESCAPEE",
                camRig, player, hudRoot, lbRoot, sub, obj, titleTxt, titleRoot, creditsRoot, skipBtn,
                handActor: hand != null ? hand.transform : null,
                partyHat: hat != null ? hat.transform : null,
                ownerGroup: ownerGroup,
                roombaActor: roomba != null ? roomba.transform : null,
                musicSource: musicSrc, sfxSource: sfxSrc,
                actMusic: Clip("mus_act4_choir.wav"), squeakHappyClip: Clip("sfx_squeak_happy.wav"),
                squeakScaredClip: Clip("sfx_squeak_scared.wav"), sadKazooClip: Clip("sfx_sad_kazoo.wav"),
                roombaBonkClip: Clip("sfx_roomba_bonk.wav"));
        }

        private static void PlaceLeakPool(Vector3 pos)
        {
            // Smooth glossy translucent-look deep water pool flush on the floor (NO ugly raised brown cube!)
            var q = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            q.name = "WaterPool";
            q.transform.position = new Vector3(pos.x, 0.012f, pos.z);
            q.transform.localScale = new Vector3(2.3f, 0.012f, 2.3f);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.GetComponent<Renderer>().sharedMaterial = MakeLitMat(new Color(0.12f, 0.44f, 0.62f), 0.94f);
            SpawnProp(PropsOld + "SM_WaterBottle.fbx", "BottleNozzle", pos + Vector3.up * 2.6f, Quaternion.Euler(180f, 0f, 0f), Vector3.one * 1.35f, false, groundToPosY: false);
            MakeTrigger("Trap_Leak", pos + Vector3.up * 0.4f, new Vector3(2.0f, 0.9f, 2.0f)).AddComponent<LeakyBottleTrap>().ConfigureAudio(Clip("sfx_water_drip.wav"));
        }

        private static void PlaceWire(Vector3 pos)
        {
            SpawnProp(Gen + "SM_Exposed_Wire_Spark.fbx", "WireVisual", pos, Quaternion.identity, Vector3.one * 1.25f, false);
            MakeTrigger("Trap_Wire", pos + Vector3.up * 0.25f, new Vector3(1.8f, 0.6f, 0.9f)).AddComponent<ExposedWireTrap>().ConfigureAudio(Clip("sfx_electric_zap.wav"));
        }

        private static void PlaceGlue(Vector3 pos)
        {
            SpawnProp(Gen + "SM_Glue_Trap_Strip.fbx", "GlueVisual", pos + Vector3.up * 0.01f, Quaternion.identity, Vector3.one * 1.25f, false);
            SpawnProp(Gen + "SM_Chocolate_Chunk.fbx", "ChocBait", pos + Vector3.up * 0.08f, Quaternion.identity, Vector3.one, false);
            MakeTrigger("Trap_Glue", pos + Vector3.up * 0.15f, new Vector3(1.7f, 0.4f, 1.1f)).AddComponent<GlueTrap>().ConfigureAudio(Clip("sfx_glue_squelch.wav"));
        }

        private static void MakeRealExitDoorway(string name, Vector3 pos, string nextScene, Color glowColor)
        {
            var root = new GameObject(name); root.transform.position = pos;
            SpawnProp(PropsOld + "SM_ExitDoorway.fbx", "DoorFrame", pos, Quaternion.identity, Vector3.one * 2.15f, false, root.transform, groundToPosY: true);
            var pane = GameObject.CreatePrimitive(PrimitiveType.Quad); pane.name = "GlowPane";
            pane.transform.SetParent(root.transform, false);
            pane.transform.localPosition = new Vector3(0f, 1.12f, 0.02f); pane.transform.localScale = new Vector3(1.2f, 2.05f, 1f);
            Object.DestroyImmediate(pane.GetComponent<Collider>());
            pane.GetComponent<Renderer>().sharedMaterial = MakeLitMat(glowColor, 0.8f, glowColor, 2.2f);
            var trigger = root.AddComponent<BoxCollider>(); trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1.1f, 0f); trigger.size = new Vector3(1.8f, 2.2f, 1.2f);
            root.AddComponent<SqueakExitPortal>().Configure(nextScene);
            AddPointLight(name + "_Glow", pos + new Vector3(0f, 1.3f, -0.8f), glowColor, 10f, 7f);
        }

        private static GameObject MakeChewDoor(string name, Vector3 pos, CardboardChewSystem.WallKind kind, AudioSource sfxSrc)
        {
            var door = new GameObject(name); door.transform.position = pos;
            var col = door.AddComponent<BoxCollider>(); col.center = new Vector3(0f, 0.9f, 0f); col.size = new Vector3(2.4f, 1.8f, 0.36f);
            GameObject f = SpawnProp(Gen + "SM_Cardboard_Wall_Dry.fbx", "Stage_100", pos, Quaternion.identity, Vector3.one, false, door.transform, groundToPosY: true);
            GameObject h = SpawnProp(Gen + "SM_Cardboard_Wall_Dry_50.fbx", "Stage_50", pos, Quaternion.identity, Vector3.one, false, door.transform, groundToPosY: true);
            GameObject o = SpawnProp(Gen + "SM_Cardboard_Wall_Dry_Hole.fbx", "Stage_Hole", pos, Quaternion.identity, Vector3.one, false, door.transform, groundToPosY: true);
            door.AddComponent<CardboardChewSystem>().Configure(kind, f, h, o, col, sfxSrc, Clip("sfx_chew_crunch.wav"), Clip("sfx_cardboard_rip.wav"), Clip("sfx_reinforced_thud.wav"));
            if (kind == CardboardChewSystem.WallKind.WetCollapseTrap)
            {
                Material wetMat = MakeTexturedMat("TEX_Cardboard_Wet.png", "TEX_Cardboard_Wet_Normal.png", new Vector2(2f, 2f), 0.72f, Color.white);
                foreach (var obj in new[] { f, h, o }) if (obj != null) foreach (Renderer r in obj.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = wetMat;
            }
            return door;
        }

        private static Scene NewLitScene(string tag, Color fogColor, float fogDensity, Color ambient, Color sunColor, float sunInt, Vector3 sunRot,
            float vignetteIntensity, float bloomIntensity, float postExposure)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SetActiveScene(scene);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor; RenderSettings.fogDensity = fogDensity;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = ambient;

            var sunGo = new GameObject("DirectionalSun"); sunGo.transform.rotation = Quaternion.Euler(sunRot);
            var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.color = sunColor;
            sun.intensity = sunInt; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.72f;

            var volGo = new GameObject("PostProcessVolume"); var vol = volGo.AddComponent<Volume>(); vol.isGlobal = true;
            string profPath = PostFxDir + "PostFX_" + tag + ".asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, profPath); }
            profile.components.Clear();
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(0.95f); bloom.intensity.Override(bloomIntensity);
            profile.Add<Vignette>(true).intensity.Override(vignetteIntensity);
            profile.Add<ColorAdjustments>(true).postExposure.Override(postExposure);
            EditorUtility.SetDirty(profile); vol.sharedProfile = profile;
            return scene;
        }

        private static void SetupCore(
            out SqueakPlayer player, out SqueakCameraRig camRig, out GoreVfxPool vfxPool,
            out GameObject gameplayHudRoot, out GameObject letterboxRoot,
            out Text sub, out Text obj, out Text titleTxt, out GameObject titleRoot,
            out GameObject creditsRoot, out Button skipBtn,
            out AudioSource musicSrc, out AudioSource sfxSrc, Vector3 spawnPos)
        {
            var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>();
            var sys = new GameObject("KittuSystems");
            musicSrc = sys.AddComponent<AudioSource>(); sfxSrc = sys.AddComponent<AudioSource>();
            vfxPool = sys.AddComponent<GoreVfxPool>();
            vfxPool.Configure(
                MakeBloodDecalMat(), MakeLitMat(new Color(0.84f, 0.03f, 0.06f), 0.75f),
                MakeLitMat(new Color(0.96f, 0.85f, 0.66f), 0.08f), MakeLitMat(new Color(0.10f, 0.09f, 0.10f), 0.08f),
                MakeLitMat(new Color(0.76f, 0.57f, 0.34f), 0.12f),
                MakeLitMat(new Color(0.45f, 0.96f, 1.0f), 0.8f, new Color(0.4f, 0.95f, 1f), 2.5f),
                MakeLitMat(new Color(0.32f, 0.74f, 0.92f), 0.85f));
            var deathMgr = sys.AddComponent<DeathManager>();

            var pGo = new GameObject("Kittu_Player"); pGo.tag = "Player"; pGo.transform.position = spawnPos;
            var cc = pGo.AddComponent<CharacterController>();
            cc.height = 0.56f; cc.radius = 0.24f; cc.center = new Vector3(0f, 0.28f, 0f); cc.stepOffset = 0.28f;
            var vis = new GameObject("VisualRoot"); vis.transform.SetParent(pGo.transform, false);
            GameObject pipMesh = SpawnProp(PipFwd, "Kittu_PipModel", spawnPos, Quaternion.identity, Vector3.one * 0.72f, false, vis.transform, groundToPosY: true);
            if (pipMesh != null) foreach (Renderer r in pipMesh.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = MakePipMat();

            var camGo = new GameObject("MainCamera"); camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor; cam.fieldOfView = 56f; cam.nearClipPlane = 0.08f;
            camGo.AddComponent<AudioListener>(); camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            camRig = camGo.AddComponent<SqueakCameraRig>(); camRig.Configure(pGo.transform, 0f, 2.45f);
            player = pGo.AddComponent<SqueakPlayer>(); player.Configure(camRig, vis.transform);

            GameObject splashed = SpawnProp(SplashedFbx, "SplashedKittuTemplate", new Vector3(0f, -20f, 0f), Quaternion.identity, Vector3.one * 0.88f, false, groundToPosY: true);
            if (splashed != null) splashed.SetActive(false);
            deathMgr.Configure(player, camRig, vfxPool, splashed, sfxSrc, Clip("sfx_blood_splat.wav"), Clip("sfx_squeak_scared.wav"));

            var canvasGo = new GameObject("Kittu_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = canvasGo.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920f, 1080f); sc.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>(); Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            gameplayHudRoot = new GameObject("GameplayHUD"); gameplayHudRoot.transform.SetParent(canvasGo.transform, false);
            var ghRt = gameplayHudRoot.AddComponent<RectTransform>(); ghRt.anchorMin = Vector2.zero; ghRt.anchorMax = Vector2.one; ghRt.offsetMin = ghRt.offsetMax = Vector2.zero;
            obj = MakeText(gameplayHudRoot.transform, "StoryBanner", font, "", 24, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(44f, -34f), new Vector2(640f, 40f), new Color(1f, 0.94f, 0.62f, 0f));
            MakeText(gameplayHudRoot.transform, "Controls", font, "WASD: Move  |  Mouse: Look  |  Space: Jump  |  Hold J/Click: Chew  |  Hold C: Sneak", 18, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(1280f, 30f), new Color(1f, 1f, 1f, 0.55f));

            letterboxRoot = new GameObject("CutsceneLetterbox"); letterboxRoot.transform.SetParent(canvasGo.transform, false);
            var lbRt = letterboxRoot.AddComponent<RectTransform>(); lbRt.anchorMin = Vector2.zero; lbRt.anchorMax = Vector2.one; lbRt.offsetMin = lbRt.offsetMax = Vector2.zero;
            MakeBar(letterboxRoot.transform, "BarTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -55f), 110f);
            MakeBar(letterboxRoot.transform, "BarBot", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 55f), 110f);
            letterboxRoot.SetActive(false);

            sub = MakeText(canvasGo.transform, "Subtitle", font, "", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 68f), new Vector2(1420f, 70f), new Color(1f, 0.97f, 0.90f));

            titleRoot = new GameObject("TitleCard"); titleRoot.transform.SetParent(canvasGo.transform, false);
            var tcRt = titleRoot.AddComponent<RectTransform>(); tcRt.anchorMin = tcRt.anchorMax = new Vector2(0.5f, 0.5f); tcRt.sizeDelta = new Vector2(960f, 190f);
            titleRoot.AddComponent<Image>().color = new Color(0.08f, 0.06f, 0.05f, 0.90f);
            titleTxt = MakeText(titleRoot.transform, "Txt", font, "KITTU: THE ESCAPEE", 64, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 160f), new Color(1f, 0.86f, 0.34f));
            titleRoot.SetActive(false);

            creditsRoot = new GameObject("Credits"); creditsRoot.transform.SetParent(canvasGo.transform, false);
            var crRt = creditsRoot.AddComponent<RectTransform>(); crRt.anchorMin = Vector2.zero; crRt.anchorMax = Vector2.one; crRt.offsetMin = crRt.offsetMax = Vector2.zero;
            creditsRoot.AddComponent<Image>().color = Color.black;
            MakeText(creditsRoot.transform, "Txt", font, "KITTU: THE ESCAPEE\nThanks for playing!", 54, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 300f), new Color(1f, 0.94f, 0.78f));
            creditsRoot.SetActive(false);

            var skGo = new GameObject("SkipBtn"); skGo.transform.SetParent(canvasGo.transform, false);
            var skRt = skGo.AddComponent<RectTransform>(); skRt.anchorMin = skRt.anchorMax = new Vector2(1f, 1f); skRt.anchoredPosition = new Vector2(-108f, -52f); skRt.sizeDelta = new Vector2(150f, 48f);
            skGo.AddComponent<Image>().color = new Color(0.14f, 0.12f, 0.14f, 0.85f);
            skipBtn = skGo.AddComponent<Button>();
            MakeText(skGo.transform, "Lbl", font, "SKIP >>", 22, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140f, 42f), Color.white);

            // COMPACT bottom-anchored Death Overlay so Splashed Kittu in the blood pool stays 100% visible center-screen!
            var deathOv = new GameObject("DeathOverlay"); deathOv.transform.SetParent(canvasGo.transform, false);
            var doRt = deathOv.AddComponent<RectTransform>();
            doRt.anchorMin = doRt.anchorMax = new Vector2(0.5f, 0f);
            doRt.anchoredPosition = new Vector2(0f, 148f);
            doRt.sizeDelta = new Vector2(920f, 224f);
            deathOv.AddComponent<Image>().color = new Color(0.10f, 0.02f, 0.04f, 0.90f);
            Text stTitle = MakeText(deathOv.transform, "Stamp", font, "DEATH #1", 40, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(38f, -52f), new Vector2(600f, 54f), new Color(0.96f, 0.16f, 0.20f));
            Text stSub = MakeText(deathOv.transform, "Sub", font, "", 26, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(38f, -112f), new Vector2(580f, 40f), new Color(1f, 0.96f, 0.90f));
            Text stProg = MakeText(deathOv.transform, "Prog", font, "Deaths Seen: 0 / 11", 20, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(38f, 42f), new Vector2(380f, 34f), new Color(1f, 0.82f, 0.32f));
            var rBtnGo = new GameObject("RetryBtn"); rBtnGo.transform.SetParent(deathOv.transform, false);
            var rRt = rBtnGo.AddComponent<RectTransform>(); rRt.anchorMin = rRt.anchorMax = new Vector2(1f, 0.5f); rRt.anchoredPosition = new Vector2(-150f, 0f); rRt.sizeDelta = new Vector2(236f, 82f);
            rBtnGo.AddComponent<Image>().color = new Color(0.84f, 0.08f, 0.12f);
            Button retryBtn = rBtnGo.AddComponent<Button>();
            MakeText(rBtnGo.transform, "Lbl", font, "RETRY", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, 70f), Color.white);
            deathOv.SetActive(false);

            canvasGo.AddComponent<SqueakOutAndroidHud>().Configure(
                deathMgr, camRig, null, null, null, null, null, null, null, null, null, null, null, null,
                deathOv, stTitle, stSub, stProg, retryBtn, null, null, null, null);
        }

        private static void ConfigureTextures()
        {
            var pipImp = AssetImporter.GetAtPath(PipTex) as TextureImporter;
            if (pipImp != null) { pipImp.filterMode = FilterMode.Point; pipImp.mipmapEnabled = false; pipImp.textureCompression = TextureImporterCompression.Uncompressed; pipImp.SaveAndReimport(); }
            SetNormal(TexDir + "TEX_Cardboard_Dry_Normal.png");
            SetNormal(TexDir + "TEX_Cardboard_Wet_Normal.png");
            var bImp = AssetImporter.GetAtPath(TexDir + "TEX_Blood_Splat.png") as TextureImporter;
            if (bImp != null) { bImp.alphaIsTransparency = true; bImp.wrapMode = TextureWrapMode.Clamp; bImp.SaveAndReimport(); }
        }

        private static void SetNormal(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
        }

        private static void MakeSolidBox(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
            go.transform.position = pos; go.transform.localScale = scale; go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void MakeWalkableRamp(string name, Vector3 centerPos, float w, float len, float rise, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
            float angle = Mathf.Atan2(rise, len) * Mathf.Rad2Deg;
            float diag = Mathf.Sqrt(len * len + rise * rise);
            go.transform.position = centerPos + Vector3.up * (rise * 0.5f);
            go.transform.rotation = Quaternion.Euler(-angle, 0f, 0f);
            go.transform.localScale = new Vector3(w, 0.14f, diag);
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void MakeHollowArch(string name, Vector3 pos, float w, float h, float depth, Material mat, bool invisible = false)
        {
            var root = new GameObject(name); root.transform.position = pos; float t = 0.22f;
            var l = GameObject.CreatePrimitive(PrimitiveType.Cube); l.transform.SetParent(root.transform, false); l.transform.localPosition = new Vector3(-w * 0.5f + t * 0.5f, h * 0.5f, 0f); l.transform.localScale = new Vector3(t, h, depth);
            var r = GameObject.CreatePrimitive(PrimitiveType.Cube); r.transform.SetParent(root.transform, false); r.transform.localPosition = new Vector3(w * 0.5f - t * 0.5f, h * 0.5f, 0f); r.transform.localScale = new Vector3(t, h, depth);
            var rf = GameObject.CreatePrimitive(PrimitiveType.Cube); rf.transform.SetParent(root.transform, false); rf.transform.localPosition = new Vector3(0f, h + t * 0.5f, 0f); rf.transform.localScale = new Vector3(w, t, depth);
            foreach (var p in new[] { l, r, rf }) { if (invisible) p.GetComponent<Renderer>().enabled = false; else p.GetComponent<Renderer>().sharedMaterial = mat; }
        }

        private static GameObject MakeTrigger(string name, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name); go.transform.position = pos;
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size; return go;
        }

        private static void MakeCue(string name, Vector3 pos, string text, Text subText)
        {
            MakeTrigger(name, pos, new Vector3(9f, 2f, 2.2f)).AddComponent<SqueakStoryCue>().Configure(text, subText);
        }

        private static void MakeBloodDecalQuad(string name, Vector3 pos, float size)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = name;
            q.transform.position = pos; q.transform.rotation = Quaternion.Euler(90f, 0f, 0f); q.transform.localScale = new Vector3(size, size, 1f);
            Object.DestroyImmediate(q.GetComponent<Collider>()); q.GetComponent<Renderer>().sharedMaterial = MakeBloodDecalMat();
        }

        private static Light AddPointLight(string name, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name); go.transform.position = pos;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = color; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None; return l;
        }

        private static void MakeBar(Transform parent, string name, Vector2 min, Vector2 max, Vector2 pos, float h)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>(); rt.anchorMin = min; rt.anchorMax = max; rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(0f, h);
            go.AddComponent<Image>().color = Color.black;
        }

        private static GameObject SpawnProp(string path, string name, Vector3 pos, Quaternion rot, Vector3 scale, bool solidBoxCollider, Transform parent = null, bool groundToPosY = true)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) { Debug.LogWarning("[KittuMapBuilder] Missing model: " + path); return null; }

            var wrapper = new GameObject(name);
            if (parent != null) wrapper.transform.SetParent(parent, true);
            wrapper.transform.position = pos; wrapper.transform.rotation = rot; wrapper.transform.localScale = scale;

            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, wrapper.transform);
            model.name = "Mesh"; model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = asset.transform.localRotation; model.transform.localScale = Vector3.one;
            foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

            Bounds total = new Bounds(pos, Vector3.zero); bool hasB = false;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (!hasB) { total = r.bounds; hasB = true; } else total.Encapsulate(r.bounds);
                var ms = r.sharedMaterials; var dst = new Material[ms.Length];
                for (int i = 0; i < ms.Length; i++)
                {
                    Color col = new Color(0.76f, 0.64f, 0.50f); float sm = 0.22f;
                    if (ms[i] != null)
                    {
                        if (ms[i].HasProperty("_BaseColor")) col = ms[i].GetColor("_BaseColor");
                        else if (ms[i].HasProperty("_Color")) col = ms[i].GetColor("_Color");
                        if (ms[i].name.Contains("Glass") || ms[i].name.Contains("Eye") || ms[i].name.Contains("Metal") || ms[i].name.Contains("Blood")) sm = 0.80f;
                    }
                    dst[i] = MakeLitMat(col, sm);
                }
                r.sharedMaterials = dst;
            }
            if (groundToPosY && hasB) { float dy = pos.y - total.min.y; model.transform.position += new Vector3(0f, dy, 0f); total.center += new Vector3(0f, dy, 0f); }
            if (solidBoxCollider && hasB)
            {
                var bc = wrapper.AddComponent<BoxCollider>();
                bc.center = wrapper.transform.InverseTransformPoint(total.center);
                Vector3 ls = wrapper.transform.lossyScale;
                bc.size = new Vector3(total.size.x / Mathf.Max(0.01f, Mathf.Abs(ls.x)), total.size.y / Mathf.Max(0.01f, Mathf.Abs(ls.y)), total.size.z / Mathf.Max(0.01f, Mathf.Abs(ls.z)));
            }
            return wrapper;
        }

        private static Material MakeLitMat(Color color, float smoothness, Color? emission = null, float emissionPower = 0f)
        {
            string key = $"MAT_{ColorUtility.ToHtmlStringRGBA(color)}_{Mathf.RoundToInt(smoothness * 100)}_{Mathf.RoundToInt(emissionPower * 10)}";
            string path = MatOutDir + key + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", Mathf.Clamp01(smoothness));
            if (emission.HasValue && m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value * emissionPower); }
            AssetDatabase.CreateAsset(m, path); return m;
        }

        private static Material MakeTexturedMat(string albFile, string nrmFile, Vector2 tiling, float smoothness, Color tint, float emPow = 0f)
        {
            string key = $"MAT_T_{albFile.Replace(".png", "")}_{ColorUtility.ToHtmlStringRGB(tint)}_{Mathf.RoundToInt(tiling.x)}x{Mathf.RoundToInt(tiling.y)}";
            string path = MatOutDir + key + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", Mathf.Clamp01(smoothness));
            Texture2D alb = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + albFile);
            if (alb != null && m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", alb); m.SetTextureScale("_BaseMap", tiling); }
            if (!string.IsNullOrEmpty(nrmFile))
            {
                Texture2D nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + nrmFile);
                if (nrm != null && m.HasProperty("_BumpMap")) { m.EnableKeyword("_NORMALMAP"); m.SetTexture("_BumpMap", nrm); m.SetTextureScale("_BumpMap", tiling); }
            }
            if (emPow > 0f && m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.white * emPow); }
            EditorUtility.SetDirty(m); return m;
        }

        private static Material MakePipMat()
        {
            string path = MatOutDir + "MAT_Pip_Hamster.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.22f);
            Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(PipTex);
            if (t != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
            EditorUtility.SetDirty(m); return m;
        }

        private static Material MakeBloodDecalMat()
        {
            string path = MatOutDir + "MAT_Blood_Splat_Decal.mat";
            Material ex = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (ex != null) return ex;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "TEX_Blood_Splat.png");
            if (t != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.9f);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3020;
            AssetDatabase.CreateAsset(m, path); return m;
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
