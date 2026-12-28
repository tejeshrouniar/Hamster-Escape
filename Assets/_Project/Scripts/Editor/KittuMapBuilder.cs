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
    /// Builds all 12 LINEAR "God of War"-style maps for KITTU: THE ESCAPEE!
    /// - NO green crystal exit! Every map STARTS inside a roofed tunnel with a chewable flap
    ///   and ENDS inside a matching dark crawl-tunnel with a chewable flap that seamlessly
    ///   fades straight into the next map!
    /// - Accessible pulsing AMBER chew-target highlight + bite progress bar on every chew door!
    /// - REAL working puzzles: interactive SqueakWheel launch (Map 3), wet vs dry decoy (Map 4),
    ///   hollow ceramic mug vs Vacuum (Map 5), catwalk over wires (Map 6), heat shields (Map 7),
    ///   pushable golden seed bridge over glue traps (Map 8), Poly Pizza Kenney/Quaternius CC0
    ///   Blender/TV/Book/Chocolate/CardboardBoxes/CeilingFan/BirthdayCake, and chewable side-strut
    ///   book bridge (Map 11)!
    /// </summary>
    public static class KittuMapBuilder
    {
        private const string SceneDir = "Assets/_Project/Scenes/";
        private const string Gen = "Assets/Models/Generated/";
        private const string PP = "Assets/Models/PolyPizza/";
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
            "Map01_BoxTown", "Map02_LeakyHall", "Map03_SpinZone", "Map04_TapeDecoy",
            "Map05_VacuumHall", "Map06_SparkAlley", "Map07_HeatVent", "Map08_GlueTrap",
            "Map09_KitchenBlender", "Map10_QuietTV", "Map11_BookBridge", "Map12_BirthdayEnding"
        };

        private readonly struct BoxSpec
        {
            public readonly float Width, Length, WallHeight, ExitX;
            public BoxSpec(float w, float l, float h, float ex) { Width = w; Length = l; WallHeight = h; ExitX = ex; }
        }

        private static readonly BoxSpec[] Specs =
        {
            new BoxSpec(12.0f, 24f, 4.6f,  0.0f), // 01 BoxTown (kept as-is)
            new BoxSpec( 8.0f, 28f, 4.0f,  0.0f), // 02 LeakyHall (kept as-is)
            new BoxSpec(14.0f, 24f, 5.2f,  0.0f), // 03 SpinZone (kept as-is)
            new BoxSpec(10.0f, 24f, 4.4f,  1.8f), // 04 TapeDecoy (sealed twin-door choice)
            new BoxSpec( 7.6f, 28f, 4.4f,  0.0f), // 05 VacuumHall (tight duct — must use mugs!)
            new BoxSpec( 8.4f, 28f, 4.2f,  0.0f), // 06 SparkAlley (full-width wires — must use bridges!)
            new BoxSpec( 8.0f, 26f, 4.4f,  0.0f), // 07 HeatVent (alternating full-width dryers!)
            new BoxSpec(10.0f, 24f, 4.4f,  0.0f), // 08 GlueTrap (full-width sticky rivers — push rafts!)
            new BoxSpec(11.6f, 25f, 5.4f,  0.0f), // 09 KitchenBlender (locked gate — chew plug latch!)
            new BoxSpec( 8.8f, 26f, 5.0f,  0.0f), // 10 QuietTV (tight stealth corridor — sneak/hide!)
            new BoxSpec( 9.6f, 28f, 5.4f,  0.0f), // 11 BookBridge (full-width trap chasm — drop bridge!)
            new BoxSpec(20.0f, 20f, 5.0f,  0.0f), // 12 BirthdayEnding (kept as-is)
        };

        [MenuItem("Hamster Escape/Build KITTU: THE ESCAPEE (Linear Tunnels + Poly Pizza)")]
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
            Debug.Log("[KittuMapBuilder] Built all 12 LINEAR tunnel maps with Poly Pizza CC0 assets, chew highlights, and working puzzles!");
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
                fogCol = new Color(0.08f, 0.09f, 0.14f); fogDens = 0.028f;
                ambCol = new Color(0.24f, 0.27f, 0.36f);
                sunCol = new Color(0.76f, 0.86f, 1.0f); sunInt = 0.95f;
                vigInt = 0.34f; bloomInt = 0.45f;
                floorCol = Color.white; wallCol = new Color(0.26f, 0.22f, 0.22f);
                musicFile = "mus_act3_kitchen.wav";
            }
            else if (isCrawlspace)
            {
                fogCol = new Color(0.18f, 0.17f, 0.13f); fogDens = 0.034f;
                ambCol = new Color(0.30f, 0.28f, 0.20f);
                sunCol = new Color(0.95f, 0.84f, 0.48f); sunInt = 0.82f;
                vigInt = 0.26f; bloomInt = 0.34f;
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

            Scene scene = NewLitScene(mapName, fogCol, fogDens, ambCol, sunCol, sunInt, new Vector3(46f, -28f, 0f), vigInt, bloomInt, 0.0f);

            SetupCore(out SqueakPlayer player, out SqueakCameraRig camRig, out GoreVfxPool vfxPool,
                out GameObject hudRoot, out GameObject lbRoot, out Text sub, out Text obj, out Text titleTxt,
                out GameObject titleRoot, out GameObject creditsRoot, out Button skipBtn,
                out Image fadeOverlay, out GameObject wheelGaugeRoot, out Image wheelGaugeFill, out RectTransform wheelGaugeNeedle, out Text wheelPrompt,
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

            float zEnd = spec.Length - 3.2f;
            float zCenter = spec.Length * 0.5f - 3.2f;
            float hw = spec.Width * 0.5f;

            // Main floor + enclosing walls
            MakeSolidBox("Floor", new Vector3(0f, -0.25f, zCenter), new Vector3(spec.Width + 0.6f, 0.5f, spec.Length + 6.0f), mFloor);
            MakeSolidBox("Wall_L", new Vector3(-hw - 0.25f, spec.WallHeight * 0.5f, zCenter), new Vector3(0.5f, spec.WallHeight, spec.Length + 6.0f), mWall);
            MakeSolidBox("Wall_R", new Vector3(hw + 0.25f, spec.WallHeight * 0.5f, zCenter), new Vector3(0.5f, spec.WallHeight, spec.Length + 6.0f), mWall);
            MakeSolidBox("Wall_Back", new Vector3(0f, spec.WallHeight * 0.5f, -3.4f), new Vector3(spec.Width + 1.0f, spec.WallHeight, 0.5f), mWall);

            // EVERY MAP STARTS inside a roofed tunnel sealed by a CHEWABLE cardboard flap (flush to Start_Roof bottom)!
            float divW = Mathf.Max(0.8f, (spec.Width - 2.4f) * 0.5f);
            float divX = 1.2f + divW * 0.5f;
            MakeSolidBox("Start_DivL", new Vector3(-divX, 1.575f, 3.4f), new Vector3(divW, 3.15f, 0.4f), mArch);
            MakeSolidBox("Start_DivR", new Vector3(divX, 1.575f, 3.4f), new Vector3(divW, 3.15f, 0.4f), mArch);
            MakeSolidBox("Start_Lintel", new Vector3(0f, 2.475f, 3.4f), new Vector3(2.6f, 1.35f, 0.4f), mArch);
            MakeSolidBox("Start_Roof", new Vector3(0f, 3.2f, 0.1f), new Vector3(spec.Width + 0.2f, 0.25f, 7.0f), mArch);
            MakeChewDoor("StartChewDoor", new Vector3(0f, 0f, 3.4f), CardboardChewSystem.WallKind.DryChewable, sfxSrc);

            // EVERY MAP ENDS with a matching dark CHEWABLE CRAWL-TUNNEL (NO green crystal!) leading seamlessly into the next map!
            BuildExitChewTunnel(spec.ExitX, zEnd, spec.Width, spec.WallHeight, mArch, mWall, nextMap, fadeOverlay, sfxSrc);

            Light flicker = null;
            if (isCrawlspace) flicker = AddPointLight("Bulb", new Vector3(0f, 3.4f, 10.5f), new Color(1.0f, 0.86f, 0.36f), 16f, 14f);
            if (isKitchen) AddPointLight("RedGlow", new Vector3(-2.5f, 2.7f, 10.5f), new Color(1.0f, 0.12f, 0.14f), 20f, 13f);

            // Active smashing Giant Hand on EVERY playable map!
            GameObject hand = SpawnProp(Gen + "SM_Giant_Hand_Hero.fbx", "GiantHorrorHand", new Vector3(0f, 4.6f, 11.2f), Quaternion.identity, Vector3.one * 2.1f, false, groundToPosY: false);
            var shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder); shadow.name = "HandWarningShadow";
            shadow.transform.position = new Vector3(0f, 0.025f, 11.2f); shadow.transform.localScale = new Vector3(2.2f, 0.015f, 2.2f);
            Object.DestroyImmediate(shadow.GetComponent<Collider>());
            shadow.GetComponent<Renderer>().sharedMaterial = MakeLitMat(new Color(0.04f, 0.03f, 0.04f), 0.1f);
            if (hand != null) hand.AddComponent<HandFlattenHazardBridge>().Configure(player, camRig, shadow.transform, Clip("sfx_hand_slam.wav"));

            // UNIQUE handcrafted architecture + REAL WORKING PUZZLES + Poly Pizza CC0 assets!
            Transform fanRef = BuildUniqueMapLayout(index, zEnd, spec.ExitX, mArch, mDry, mWall, player, wheelGaugeRoot, wheelGaugeFill, wheelGaugeNeedle, wheelPrompt, sfxSrc, sub);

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
                handSlamClip: Clip("sfx_hand_slam.wav"), waterDripClip: Clip("sfx_water_drip.wav"),
                playCutsceneOnStart: runCutscene);

            EditorSceneManager.SaveScene(scene, SceneDir + mapName + ".unity");
        }

        private static void BuildExitChewTunnel(float exitX, float zEnd, float roomW, float wallH, Material mArch, Material mWall, string nextMap, Image fadeOverlay, AudioSource sfxSrc)
        {
            float leftW = Mathf.Max(0.4f, (exitX + roomW * 0.5f) - 1.2f);
            float rightW = Mathf.Max(0.4f, (roomW * 0.5f - exitX) - 1.2f);
            float lintelH = Mathf.Max(1.0f, wallH - 1.8f);
            MakeSolidBox("EndWall_L", new Vector3(-roomW * 0.5f + leftW * 0.5f, wallH * 0.5f, zEnd), new Vector3(leftW, wallH, 0.5f), mWall);
            MakeSolidBox("EndWall_R", new Vector3(roomW * 0.5f - rightW * 0.5f, wallH * 0.5f, zEnd), new Vector3(rightW, wallH, 0.5f), mWall);
            MakeSolidBox("EndWall_Lintel", new Vector3(exitX, 1.8f + lintelH * 0.5f, zEnd), new Vector3(2.6f, lintelH, 0.5f), mWall);

            // Dark roofed crawl-tunnel extending 4.5m forward past zEnd
            MakeHollowArch("ExitTunnelShell", new Vector3(exitX, 0f, zEnd + 2.2f), 2.5f, 1.85f, 4.4f, mArch);
            MakeSolidBox("ExitTunnelBack", new Vector3(exitX, 1.0f, zEnd + 4.4f), new Vector3(2.7f, 2.2f, 0.4f), MakeLitMat(Color.black, 0.0f));
            // Subtle warm lantern glow inside the tunnel mouth inviting the player!
            AddPointLight("TunnelInviteGlow", new Vector3(exitX, 1.1f, zEnd + 1.0f), new Color(1.0f, 0.86f, 0.45f), 10f, 6.5f);

            // Chewable flap sealing the entrance to the exit tunnel!
            MakeChewDoor("EndChewDoor", new Vector3(exitX, 0f, zEnd), CardboardChewSystem.WallKind.DryChewable, sfxSrc);

            // God-of-War seamless fade trigger INSIDE the tunnel!
            MakeTrigger("ExitTunnelTrigger", new Vector3(exitX, 0.9f, zEnd + 2.2f), new Vector3(2.2f, 1.8f, 2.2f))
                .AddComponent<SqueakExitTunnel>().Configure(nextMap, fadeOverlay);
        }

        private static Transform BuildUniqueMapLayout(
            int index, float zEnd, float exitX, Material mArch, Material mDry, Material mWall,
            SqueakPlayer player, GameObject wheelGaugeRoot, Image wheelGaugeFill, RectTransform wheelGaugeNeedle, Text wheelPrompt,
            AudioSource sfxSrc, Text sub)
        {
            Transform fanRef = null;
            switch (index)
            {
                case 0: // 01 BoxTown: Cozy Courtyard with Quaternius Cardboard Boxes + Hay!
                    SpawnProp(Gen + "SM_Shredded_Bedding.fbx", "Bedding", new Vector3(0f, 0.01f, 0f), Quaternion.identity, Vector3.one * 1.25f, false);
                    SpawnProp(PropsOld + "SM_Hay_Sheaf.fbx", "Hay_Start", new Vector3(-2.6f, 0f, 0.6f), Quaternion.identity, Vector3.one * 1.1f, true);
                    MakeCue("Cue_1", new Vector3(0f, 0.7f, 2.0f), "Weak wall. Soft grain. My teeth are ready.", sub);
                    SpawnProp(PP + "PP_CardboardBoxes.fbx", "PPBoxes_L", new Vector3(-4.0f, 0f, 9.2f), Quaternion.Euler(0f, 16f, 0f), Vector3.one, true);
                    SpawnProp(BoxOld + "SM_CardboardBox_Stack_B.fbx", "StackB_R", new Vector3(4.0f, 0f, 13.0f), Quaternion.Euler(0f, -22f, 0f), Vector3.one * 1.2f, true);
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
                    MakeSolidBox("SidePlankL", new Vector3(-2.6f, 0.08f, 12.8f), new Vector3(1.1f, 0.16f, 7.8f),
                        MakeTexturedMat("TEX_Cardboard_Dry.png", "TEX_Cardboard_Dry_Normal.png", new Vector2(1f, 5f), 0.18f, new Color(0.76f, 0.58f, 0.36f)));
                    break;

                case 2: // 03 SpinZone: REAL WORKING Interactive Wheel + Kenney Ceiling Fan!
                    SpawnProp(PropsOld + "SM_CardboardTunnel.fbx", "Tunnel_L", new Vector3(-4.2f, 0f, 9.2f), Quaternion.identity, Vector3.one * 1.1f, false);
                    MakeHollowArch("TunnelCol_L", new Vector3(-4.2f, 0f, 9.2f), 1.8f, 1.3f, 2.6f, mArch, invisible: true);
                    // Both stand & drum rotated 90 deg Y so the wheel opens sideways & rolls forward along +Z toward BarrierGap!
                    SpawnProp(PropsOld + "SM_ExerciseWheel_Stand.fbx", "WheelStand", new Vector3(0f, 0f, 9.8f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 1.35f, false);
                    GameObject drum = SpawnProp(PropsOld + "SM_ExerciseWheel.fbx", "WheelDrum", new Vector3(0f, 0.79f * 1.35f, 9.8f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 1.35f, false, groundToPosY: false);
                    GameObject fan = SpawnProp(PP + "PP_CeilingFan.fbx", "PPCeilingFan", new Vector3(0f, 3.8f, 10.0f), Quaternion.identity, Vector3.one, false, groundToPosY: false);
                    fanRef = fan != null ? fan.transform : null;
                    MakeSolidBox("BarrierGap", new Vector3(0f, 0.65f, 13.5f), new Vector3(14f, 1.3f, 0.6f), mArch);
                    var landing = new GameObject("WheelLandingPoint"); landing.transform.position = new Vector3(0f, 0.15f, 16.2f);
                    var wheelHost = new GameObject("WheelController"); wheelHost.transform.position = new Vector3(0f, 0.2f, 9.8f);
                    wheelHost.AddComponent<SqueakWheel>().Configure(
                        drum != null ? drum.transform : null, landing.transform, fanRef,
                        player, wheelGaugeRoot, wheelGaugeFill, wheelPrompt, Clip("sfx_wheel_spin.wav"), wheelGaugeNeedle);
                    MakeCue("Cue_Wheel", new Vector3(0f, 0.7f, 6.2f), "Spin fast. Jump at the green. Do NOT become a pancake.", sub);
                    Debug.Log($"[KittuMapBuilder] Map03 Wheel aligned: drum={(drum != null ? drum.transform.position.ToString() : "NULL")} fan={(fan != null ? fan.transform.position.ToString() : "NULL")}");
                    break;

                case 3: // 04 TapeDecoy: Sealed Twin-Door Choice (LEFT wet/taped trap vs RIGHT sunlit dry door!)
                    MakeSolidBox("CenterSpine", new Vector3(0f, 1.3f, 14.4f), new Vector3(0.55f, 2.6f, 7.6f), mArch);
                    MakeSolidBox("WallL", new Vector3(-4.0f, 2.2f, 10.4f), new Vector3(2.0f, 4.4f, 0.45f), mWall);
                    MakeSolidBox("WallMid", new Vector3(0.0f, 2.2f, 10.4f), new Vector3(1.25f, 4.4f, 0.45f), mWall);
                    MakeSolidBox("WallR", new Vector3(4.0f, 2.2f, 10.4f), new Vector3(2.0f, 4.4f, 0.45f), mWall);
                    MakeSolidBox("LintelTwin", new Vector3(0f, 3.1f, 10.4f), new Vector3(10.0f, 2.6f, 0.45f), mWall);
                    GameObject decoy = MakeChewDoor("Door_DecoyWet", new Vector3(-1.8f, 0f, 10.4f), CardboardChewSystem.WallKind.WetCollapseTrap, sfxSrc);
                    decoy.AddComponent<SoggyCardboardTrap>().ConfigureAudio(Clip("sfx_cardboard_rip.wav"));
                    // Unmistakable glossy yellow packing-tape X + dripping bottle + puddle on Left Door!
                    Material tapeWarnMat = MakeLitMat(new Color(0.95f, 0.80f, 0.22f), 0.78f);
                    var tx1 = GameObject.CreatePrimitive(PrimitiveType.Cube); tx1.name = "TapeX_1";
                    tx1.transform.position = new Vector3(-1.8f, 0.92f, 10.20f); tx1.transform.rotation = Quaternion.Euler(0f, 0f, 38f);
                    tx1.transform.localScale = new Vector3(2.15f, 0.16f, 0.04f); Object.DestroyImmediate(tx1.GetComponent<Collider>()); tx1.GetComponent<Renderer>().sharedMaterial = tapeWarnMat;
                    var tx2 = GameObject.CreatePrimitive(PrimitiveType.Cube); tx2.name = "TapeX_2";
                    tx2.transform.position = new Vector3(-1.8f, 0.92f, 10.20f); tx2.transform.rotation = Quaternion.Euler(0f, 0f, -38f);
                    tx2.transform.localScale = new Vector3(2.15f, 0.16f, 0.04f); Object.DestroyImmediate(tx2.GetComponent<Collider>()); tx2.GetComponent<Renderer>().sharedMaterial = tapeWarnMat;
                    SpawnProp(PropsOld + "SM_WaterBottle.fbx", "DecoyBottle", new Vector3(-1.8f, 2.85f, 9.5f), Quaternion.Euler(180f, 0f, 0f), Vector3.one * 1.15f, false, groundToPosY: false);
                    var decoyPuddle = GameObject.CreatePrimitive(PrimitiveType.Cylinder); decoyPuddle.name = "DecoyPuddle";
                    decoyPuddle.transform.position = new Vector3(-1.8f, 0.012f, 9.5f); decoyPuddle.transform.localScale = new Vector3(2.2f, 0.012f, 1.4f);
                    Object.DestroyImmediate(decoyPuddle.GetComponent<Collider>());
                    decoyPuddle.GetComponent<Renderer>().sharedMaterial = MakeLitMat(new Color(0.12f, 0.44f, 0.62f), 0.94f);
                    AddPointLight("DecoyRedWarn", new Vector3(-1.8f, 1.6f, 9.4f), new Color(1.0f, 0.25f, 0.20f), 5f, 4.5f);
                    // Clean dry door on Right beckons with warm sunlight!
                    MakeChewDoor("Door_SafeDry", new Vector3(1.8f, 0f, 10.4f), CardboardChewSystem.WallKind.DryChewable, sfxSrc);
                    AddPointLight("SafeSunPeek", new Vector3(1.8f, 1.35f, 11.8f), new Color(1.0f, 0.90f, 0.56f), 14f, 6.5f);
                    SpawnProp(PP + "PP_CardboardBoxes.fbx", "BoxDecorL", new Vector3(-3.8f, 0f, 16.0f), Quaternion.identity, Vector3.one * 0.9f, true);
                    MakeHollowArch("CoverSafeR", new Vector3(2.6f, 0f, 15.2f), 2.1f, 1.35f, 2.2f, mArch);
                    MakeCue("Cue_Decoy", new Vector3(0f, 0.7f, 6.0f), "Wet tape means collapse. Chew the dry sunlit door.", sub);
                    break;

                case 4: // 05 VacuumHall: Tight 7.6m Duct — Vacuum pulls FULL width; MUST hide in Heavy Ceramic Mugs!
                    SpawnProp(Gen + "SM_Vacuum_Hose.fbx", "VacuumHose", new Vector3(3.15f, 0f, 12.6f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 1.45f, true);
                    var sucCone = GameObject.CreatePrimitive(PrimitiveType.Cube); sucCone.name = "VacuumSuctionZone";
                    sucCone.transform.position = new Vector3(-0.35f, 0.48f, 12.6f); sucCone.transform.localScale = new Vector3(6.8f, 0.85f, 5.4f);
                    Object.DestroyImmediate(sucCone.GetComponent<Collider>());
                    sucCone.GetComponent<Renderer>().sharedMaterial = MakeGlassMat(new Color(0.95f, 0.22f, 0.22f, 0.24f));
                    Light vacLight = AddPointLight("VacuumStatusLight", new Vector3(2.2f, 2.0f, 12.6f), new Color(1.0f, 0.14f, 0.14f), 18f, 9f);
                    var vacRoar = new GameObject("VacuumRoarAudio").AddComponent<AudioSource>(); vacRoar.spatialBlend = 0f;
                    var vacHost = new GameObject("VacuumController"); vacHost.transform.position = new Vector3(2.8f, 0.4f, 12.6f);
                    vacHost.AddComponent<VacuumTrap>().ConfigureVacuum(vacHost.transform, 8.8f, 4.4f, sucCone, vacLight, vacRoar, Clip("sfx_vacuum_roar.wav"), laneHalfDepth: 2.9f);
                    // Two hollow ceramic mug shelters right along the escape lane!
                    SpawnProp(Gen + "SM_Heavy_Mug_Cover.fbx", "SafeMug_1", new Vector3(-1.4f, 0f, 9.0f), Quaternion.identity, Vector3.one * 1.35f, false);
                    MakeHollowArch("SafeMugCol_1", new Vector3(-1.4f, 0f, 9.0f), 1.95f, 1.3f, 2.0f, mArch, invisible: true);
                    AddPointLight("MugGlow_1", new Vector3(-1.4f, 0.7f, 9.0f), new Color(0.60f, 1.0f, 0.72f), 5f, 3.8f);
                    SpawnProp(Gen + "SM_Heavy_Mug_Cover.fbx", "SafeMug_2", new Vector3(0.4f, 0f, 16.4f), Quaternion.identity, Vector3.one * 1.35f, false);
                    MakeHollowArch("SafeMugCol_2", new Vector3(0.4f, 0f, 16.4f), 1.95f, 1.3f, 2.0f, mArch, invisible: true);
                    AddPointLight("MugGlow_2", new Vector3(0.4f, 0.7f, 16.4f), new Color(0.60f, 1.0f, 0.72f), 5f, 3.8f);
                    MakeCue("Cue_Vac", new Vector3(0f, 0.7f, 5.8f), "Wait inside the mugs when it glows red, then dash!", sub);
                    break;

                case 5: // 06 SparkAlley: Full-width Electrified Wire Fences — MUST climb raised dry bridges!
                    Material wireWarnMat = MakeLitMat(new Color(0.25f, 0.92f, 1.0f), 0.7f, new Color(0.25f, 0.92f, 1.0f), 2.2f);
                    Material safeStripMat = MakeLitMat(new Color(0.98f, 0.84f, 0.24f), 0.25f, new Color(0.98f, 0.80f, 0.16f), 0.6f);
                    float[] wireZs = { 9.0f, 13.5f, 18.0f };
                    float[] bridgeXs = { -2.2f, 2.2f, 0.0f };
                    for (int wi = 0; wi < 3; wi++)
                    {
                        float wz = wireZs[wi];
                        float bx = bridgeXs[wi];
                        // Full wall-to-wall sparking cable barrier!
                        MakeSolidBox($"WireDangerStrip_{wi}", new Vector3(0f, 0.02f, wz), new Vector3(8.4f, 0.04f, 0.75f), wireWarnMat);
                        SpawnProp(Gen + "SM_Exposed_Wire_Spark.fbx", $"WireL_{wi}", new Vector3(-2.6f, 0f, wz), Quaternion.identity, Vector3.one * 1.15f, false);
                        SpawnProp(Gen + "SM_Exposed_Wire_Spark.fbx", $"WireM_{wi}", new Vector3( 0.0f, 0f, wz), Quaternion.identity, Vector3.one * 1.15f, false);
                        SpawnProp(Gen + "SM_Exposed_Wire_Spark.fbx", $"WireR_{wi}", new Vector3( 2.6f, 0f, wz), Quaternion.identity, Vector3.one * 1.15f, false);
                        MakeTrigger($"Trap_Wire_{wi}", new Vector3(0f, 0.20f, wz), new Vector3(8.4f, 0.40f, 0.72f)).AddComponent<ExposedWireTrap>().ConfigureAudio(Clip("sfx_electric_zap.wav"));
                        // Raised flat walkable dry cardboard bridge spanning OVER the wire (deck top y=0.58 > trigger top 0.40)!
                        MakeSolidBox($"WireBridgeDeck_{wi}", new Vector3(bx, 0.50f, wz), new Vector3(2.1f, 0.16f, 1.9f), mDry);
                        MakeSolidBox($"BridgeGuide_{wi}", new Vector3(bx, 0.59f, wz), new Vector3(0.45f, 0.02f, 1.85f), safeStripMat);
                        MakeSlopedBridgeRamp($"BridgeUp_{wi}", new Vector3(bx, 0f, wz - 1.95f), 2.1f, 2.0f, 0.58f, ascendingToPlusZ: true, mDry);
                        MakeSlopedBridgeRamp($"BridgeDown_{wi}", new Vector3(bx, 0f, wz + 1.95f), 2.1f, 2.0f, 0.58f, ascendingToPlusZ: false, mDry);
                    }
                    MakeCue("Cue_Wire", new Vector3(0f, 0.7f, 5.8f), "Live wires wall to wall! Follow the yellow bridges!", sub);
                    break;

                case 6: // 07 HeatVent: Two Alternating Full-Width Hair Dryer Furnace Blasts!
                    Material heatBeamMat = MakeGlassMat(new Color(1.0f, 0.36f, 0.08f, 0.42f));
                    // Dryer #1 (Right -> Left)
                    SpawnProp(Gen + "SM_Hair_Dryer_Vent.fbx", "HairDryer_1", new Vector3(3.4f, 0f, 11.4f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 1.45f, true);
                    var hb1 = GameObject.CreatePrimitive(PrimitiveType.Cube); hb1.name = "HeatBeam_1";
                    hb1.transform.position = new Vector3(-0.3f, 0.58f, 11.4f); hb1.transform.localScale = new Vector3(7.4f, 0.72f, 1.65f);
                    Object.DestroyImmediate(hb1.GetComponent<Collider>()); hb1.GetComponent<Renderer>().sharedMaterial = heatBeamMat;
                    Light hl1 = AddPointLight("HeatLight_1", new Vector3(0.0f, 1.5f, 11.4f), new Color(1.0f, 0.40f, 0.12f), 22f, 9f);
                    var wind1 = new GameObject("WindAudio_1").AddComponent<AudioSource>(); wind1.spatialBlend = 0f;
                    MakeTrigger("Trap_HeatBlast_1", new Vector3(-0.3f, 0.6f, 11.4f), new Vector3(7.4f, 1.2f, 1.65f))
                        .AddComponent<HairDryerVentTrap>().ConfigureVisual(hl1, hb1, wind1, Clip("sfx_hairdryer_pop.wav"), phaseOffset: 0f);
                    // Dryer #2 (Left -> Right, alternating rhythm!)
                    SpawnProp(Gen + "SM_Hair_Dryer_Vent.fbx", "HairDryer_2", new Vector3(-3.4f, 0f, 16.4f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 1.45f, true);
                    var hb2 = GameObject.CreatePrimitive(PrimitiveType.Cube); hb2.name = "HeatBeam_2";
                    hb2.transform.position = new Vector3(0.3f, 0.58f, 16.4f); hb2.transform.localScale = new Vector3(7.4f, 0.72f, 1.65f);
                    Object.DestroyImmediate(hb2.GetComponent<Collider>()); hb2.GetComponent<Renderer>().sharedMaterial = heatBeamMat;
                    Light hl2 = AddPointLight("HeatLight_2", new Vector3(0.0f, 1.5f, 16.4f), new Color(1.0f, 0.40f, 0.12f), 22f, 9f);
                    var wind2 = new GameObject("WindAudio_2").AddComponent<AudioSource>(); wind2.spatialBlend = 0f;
                    MakeTrigger("Trap_HeatBlast_2", new Vector3(0.3f, 0.6f, 16.4f), new Vector3(7.4f, 1.2f, 1.65f))
                        .AddComponent<HairDryerVentTrap>().ConfigureVisual(hl2, hb2, wind2, Clip("sfx_hairdryer_pop.wav"), phaseOffset: 2.2f);
                    // Safe shelter baffles positioned between blasts
                    MakeHollowArch("VentShelter_1", new Vector3(-2.0f, 0f, 8.6f), 2.1f, 1.35f, 2.0f, mArch);
                    MakeHollowArch("VentShelter_2", new Vector3(2.0f, 0f, 13.9f), 2.1f, 1.35f, 2.0f, mArch);
                    MakeCue("Cue_Heat", new Vector3(0f, 0.7f, 5.8f), "Wait for the furnace beam to stop, then sprint across!", sub);
                    break;

                case 7: // 08 GlueTrap: 2 FULL-WIDTH Sticky Chocolate Rivers — MUST push golden seed rafts onto them!
                    GlueTrap g1 = PlaceFullGlueRiver(10.6f, 10.0f);
                    GlueTrap g2 = PlaceFullGlueRiver(15.2f, 10.0f);
                    Material guideMat = MakeLitMat(new Color(0.98f, 0.88f, 0.30f), 0.3f, new Color(0.98f, 0.84f, 0.22f), 0.5f);
                    MakeSolidBox("PushGuide_1", new Vector3(0f, 0.01f, 8.9f), new Vector3(0.6f, 0.015f, 2.0f), guideMat);
                    MakeSolidBox("PushGuide_2", new Vector3(0f, 0.01f, 13.6f), new Vector3(0.6f, 0.015f, 2.0f), guideMat);
                    MakeSeedRaft("PushableSeedBridge_1", new Vector3(0f, 0.11f, 7.6f), g1);
                    MakeSeedRaft("PushableSeedBridge_2", new Vector3(0f, 0.11f, 12.8f), g2);
                    MakeCue("Cue_Glue", new Vector3(0f, 0.7f, 5.8f), "Sticky wall to wall! Push the golden pads to bridge across!", sub);
                    SpawnProp(PropsOld + "SM_Carrot.fbx", "GiantCarrot", new Vector3(-4.0f, 0f, 12.8f), Quaternion.identity, Vector3.one * 2.0f, true);
                    SpawnProp(PropsOld + "SM_Cucumber.fbx", "GiantCucumber", new Vector3(4.0f, 0f, 8.4f), Quaternion.Euler(0f, 40f, 0f), Vector3.one * 2.0f, true);
                    break;

                case 8: // 09 KitchenBlender: Locked Gate + Spinning Blender — MUST chew plug latch to cut power!
                    GameObject blenderObj = SpawnProp(PP + "PP_KitchenBlender.fbx", "PPKitchenBlender", new Vector3(0f, 0f, 10.8f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 1.45f, true);
                    var bRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder); bRing.name = "BlenderDangerRing";
                    bRing.transform.position = new Vector3(0f, 0.025f, 10.8f); bRing.transform.localScale = new Vector3(2.9f, 0.02f, 2.9f);
                    Object.DestroyImmediate(bRing.GetComponent<Collider>());
                    bRing.GetComponent<Renderer>().sharedMaterial = MakeGlassMat(new Color(0.95f, 0.08f, 0.12f, 0.45f));
                    BlenderTrap blenderTrap = MakeTrigger("Trap_Blender", new Vector3(0f, 0.7f, 10.8f), new Vector3(2.5f, 1.5f, 2.5f)).AddComponent<BlenderTrap>();
                    blenderTrap.ConfigureAudio(Clip("sfx_blender_whir.wav"));
                    blenderTrap.ConfigureVisual(blenderObj != null ? blenderObj.transform : null, bRing);
                    // Full-width locked counter gate sealing exit until plug latch is chewed!
                    MakeSolidBox("GateWall_L", new Vector3(-4.0f, 2.7f, 14.4f), new Vector3(3.6f, 5.4f, 0.55f), mArch);
                    MakeSolidBox("GateWall_R", new Vector3(4.0f, 2.7f, 14.4f), new Vector3(3.6f, 5.4f, 0.55f), mArch);
                    MakeSolidBox("GateLintel", new Vector3(0f, 3.9f, 14.4f), new Vector3(4.6f, 3.0f, 0.55f), mArch);
                    var exitGate = GameObject.CreatePrimitive(PrimitiveType.Cube); exitGate.name = "BlenderExitGate";
                    exitGate.transform.position = new Vector3(0f, 1.2f, 14.4f); exitGate.transform.localScale = new Vector3(4.4f, 2.4f, 0.35f);
                    exitGate.GetComponent<Renderer>().sharedMaterial = MakeLitMat(new Color(0.28f, 0.12f, 0.14f), 0.72f, metallic: 0.75f);
                    Light alarmLight = AddPointLight("GateAlarmLight", new Vector3(0f, 2.3f, 13.6f), new Color(1.0f, 0.10f, 0.12f), 20f, 9f);
                    // Red power cable linking Blender to Chewable Plug Latch on the Left!
                    MakeSolidBox("PowerCable", new Vector3(-1.9f, 0.03f, 10.8f), new Vector3(3.8f, 0.06f, 0.24f),
                        MakeLitMat(new Color(0.95f, 0.14f, 0.16f), 0.5f, new Color(0.95f, 0.14f, 0.16f), 1.4f));
                    GameObject plugLatch = MakeChewDoor("ChewPlugLatch", new Vector3(-3.8f, 0f, 10.8f), CardboardChewSystem.WallKind.DryChewable, sfxSrc);
                    plugLatch.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                    new GameObject("BlenderPowerLatch").AddComponent<SqueakPowerLatch>().Configure(
                        plugLatch.GetComponent<CardboardChewSystem>(), blenderTrap, exitGate.transform, alarmLight, Clip("sfx_cardboard_rip.wav"));
                    MakeHollowArch("KitchenArch_L", new Vector3(-3.2f, 0f, 7.6f), 2.2f, 1.35f, 2.2f, mArch);
                    MakeHollowArch("KitchenArch_R", new Vector3(3.2f, 0f, 8.2f), 2.2f, 1.35f, 2.2f, mArch);
                    MakeBloodDecalQuad("KitchenBlood", new Vector3(1.6f, 0.02f, 10.4f), 2.2f);
                    MakeCue("Cue_Blend", new Vector3(0f, 0.7f, 6.2f), "Follow the red cord! Chew the latch to kill the blender!", sub);
                    break;

                case 9: // 10 QuietTV: Tight 8.8m Dark Corridor Swept by Flashing Vintage TV (Real Line-of-Sight Stealth!)
                    MakeSolidBox("StealthWall_1", new Vector3(0.8f, 1.15f, 8.2f), new Vector3(3.8f, 2.3f, 0.45f), mArch);
                    MakeSolidBox("StealthWall_2", new Vector3(0.4f, 1.15f, 12.4f), new Vector3(0.45f, 2.3f, 3.8f), mArch);
                    MakeSolidBox("StealthWall_3", new Vector3(-1.2f, 1.15f, 16.8f), new Vector3(4.0f, 2.3f, 0.45f), mArch);
                    // Safe shadow strips tucked cleanly in the TV's shadow behind each wall!
                    Material safeShadowMat = MakeLitMat(new Color(0.18f, 0.34f, 0.56f), 0.25f);
                    MakeSolidBox("SafeZone_1", new Vector3(0.8f, 0.01f, 7.3f), new Vector3(3.6f, 0.015f, 1.2f), safeShadowMat);
                    MakeSolidBox("SafeZone_2", new Vector3(1.5f, 0.01f, 12.4f), new Vector3(1.6f, 0.015f, 3.4f), safeShadowMat);
                    MakeSolidBox("SafeZone_3", new Vector3(-1.2f, 0.01f, 15.9f), new Vector3(3.6f, 0.015f, 1.2f), safeShadowMat);
                    GameObject tv = SpawnProp(PP + "PP_VintageTV.fbx", "PPVintageTV", new Vector3(-3.4f, 0f, 12.4f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 1.2f, true);
                    if (tv != null)
                    {
                        var staticScreen = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        staticScreen.name = "TVStaticOverlay";
                        staticScreen.transform.SetParent(tv.transform, false);
                        staticScreen.transform.localPosition = new Vector3(0.08f, 0.60f, -0.61f);
                        staticScreen.transform.localRotation = Quaternion.identity;
                        staticScreen.transform.localScale = new Vector3(0.95f, 0.72f, 1f);
                        Object.DestroyImmediate(staticScreen.GetComponent<Collider>());
                        staticScreen.GetComponent<Renderer>().sharedMaterial = MakeTexturedMat("TEX_TV_Static.png", null, Vector2.one, 0.25f, Color.white, 2.4f);
                        staticScreen.SetActive(false);
                        Light tvGlow = AddPointLight("TVFlashGlow", tv.transform.position + new Vector3(1.8f, 0.9f, 0f), new Color(0.76f, 0.92f, 1.0f), 22f, 12f);
                        tvGlow.enabled = false;
                        var tvAudio = new GameObject("TVStaticAudio").AddComponent<AudioSource>(); tvAudio.spatialBlend = 0f;
                        var tvTrap = tv.AddComponent<ScareTvTrap>();
                        tvTrap.ConfigureVisual(tvGlow, staticScreen, wheelPrompt, tvAudio, Clip("sfx_tv_scare.wav"));
                    }
                    MakeCue("Cue_TV", new Vector3(0f, 0.7f, 5.8f), "Hold [C] to sneak or duck behind walls when TV flashes!", sub);
                    break;

                case 10: // 11 BookBridge: FULL-WIDTH 3-Trap Mouse Trap Chasm — MUST chew side leg to drop Dictionary Bridge!
                    MakeSolidBox("TrapChasmFloor", new Vector3(0f, 0.015f, 11.4f), new Vector3(9.6f, 0.03f, 3.4f),
                        MakeLitMat(new Color(0.55f, 0.08f, 0.08f), 0.35f));
                    SpawnProp(Gen + "SM_Mouse_Trap_Bar.fbx", "MouseTrap_L", new Vector3(-3.0f, 0f, 11.4f), Quaternion.identity, Vector3.one * 1.35f, false);
                    SpawnProp(Gen + "SM_Mouse_Trap_Bar.fbx", "MouseTrap_M", new Vector3( 0.0f, 0f, 11.4f), Quaternion.identity, Vector3.one * 1.35f, false);
                    SpawnProp(Gen + "SM_Mouse_Trap_Bar.fbx", "MouseTrap_R", new Vector3( 3.0f, 0f, 11.4f), Quaternion.identity, Vector3.one * 1.35f, false);
                    GameObject fullTrapKill = MakeTrigger("Trap_Book_Chasm", new Vector3(0f, 0.55f, 11.4f), new Vector3(9.6f, 1.1f, 3.0f));
                    // Propped hardcover Dictionary towering over chasm; drops flat into a wide 2.76m x 4.0m walkable bridge!
                    GameObject book = SpawnProp(PP + "PP_Book.fbx", "PPGiantBook", new Vector3(0f, 1.72f, 11.4f), Quaternion.Euler(62f, 0f, 90f), new Vector3(0.55f, 2.0f, 1.85f), true, groundToPosY: false);
                    GameObject strut = MakeChewDoor("BookSideStrut", new Vector3(-2.2f, 0f, 8.8f), CardboardChewSystem.WallKind.DryChewable, sfxSrc);
                    fullTrapKill.AddComponent<FallingBookTrap>().Configure(
                        book != null ? book.transform : null,
                        strut != null ? strut.GetComponent<CardboardChewSystem>() : null,
                        Clip("sfx_book_slam.wav"),
                        fallDropY: 1.58f,
                        hazardsToDisable: new[] { fullTrapKill });
                    MakeCue("Cue_Book", new Vector3(0f, 0.7f, 6.2f), "Wall-to-wall mouse traps! Chew the wooden leg to drop a bridge!", sub);
                    MakeHollowArch("LibArch_L", new Vector3(-2.6f, 0f, 15.8f), 2.0f, 1.35f, 2.2f, mArch);
                    MakeWalkableRamp("FinalRamp", new Vector3(0f, 0f, zEnd - 4.2f), 3.0f, 3.8f, 0.08f, mDry);
                    Debug.Log($"[KittuMapBuilder] Map11 BookBridge wired: book={(book != null ? book.transform.position.ToString() : "NULL")} strut={(strut != null ? strut.name : "NULL")}");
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
            // Isa Lousberg CC0 Birthday Cake with its restored 1024x1024 frosting texture!
            SpawnProp(PP + "PP_BirthdayCake.fbx", "PPBirthdayCake", new Vector3(2.4f, 0f, 1.8f), Quaternion.identity, Vector3.one * 1.15f, false, overrideTexPath: PP + "TEX_BirthdayCake.png");
            GameObject hand = SpawnProp(Gen + "SM_Giant_Hand_Hero.fbx", "Hand_PartyBoop", new Vector3(0f, 4.4f, 0f), Quaternion.identity, Vector3.one * 2.0f, false, groundToPosY: false);
            GameObject hat = SpawnProp(Gen + "SM_Tiny_Party_Hat.fbx", "PinkPartyHat", new Vector3(0f, 2.8f, 0f), Quaternion.identity, Vector3.one * 0.65f, false, groundToPosY: false);

            var ownerGroup = new GameObject("OwnerBirthdayReveal");
            SpawnProp(Gen + "SM_Owner_Silhouette.fbx", "Owner", new Vector3(0f, 0f, 3.8f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 1.7f, false, ownerGroup.transform);
            var sign = GameObject.CreatePrimitive(PrimitiveType.Cube); sign.name = "BirthdaySignBoard";
            sign.transform.SetParent(ownerGroup.transform, false); sign.transform.position = new Vector3(0f, 1.9f, 2.65f);
            sign.transform.localScale = new Vector3(3.2f, 1.6f, 0.10f);
            sign.GetComponent<Renderer>().sharedMaterial = MakeTexturedMat("TEX_Birthday_Sign.png", null, Vector2.one, 0.12f, Color.white);
            ownerGroup.SetActive(false);

            GameObject roomba = SpawnProp(Gen + "SM_Roomba_Bot.fbx", "RoombaStinger", new Vector3(-2.6f, 0f, 0f), Quaternion.identity, Vector3.one * 1.15f, false);

            new GameObject("ActDirector").AddComponent<SqueakActDirector>().Configure(
                SqueakActDirector.ActKind.Act4Ending, "HAPPY 1ST BIRTHDAY, KITTU!", "KITTU: THE ESCAPEE",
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
            var q = GameObject.CreatePrimitive(PrimitiveType.Cylinder); q.name = "WaterPool";
            q.transform.position = new Vector3(pos.x, 0.012f, pos.z); q.transform.localScale = new Vector3(2.3f, 0.012f, 2.3f);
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

        private static void MakeSlopedBridgeRamp(string name, Vector3 centerPos, float w, float len, float rise, bool ascendingToPlusZ, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
            float angle = Mathf.Atan2(rise, len) * Mathf.Rad2Deg;
            float diag = Mathf.Sqrt(len * len + rise * rise);
            go.transform.position = centerPos + Vector3.up * (rise * 0.5f - 0.04f);
            go.transform.rotation = Quaternion.Euler(ascendingToPlusZ ? -angle : angle, 0f, 0f);
            go.transform.localScale = new Vector3(w, 0.14f, diag);
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static GlueTrap PlaceFullGlueRiver(float z, float width)
        {
            var river = GameObject.CreatePrimitive(PrimitiveType.Cube); river.name = $"GlueRiver_{z:F0}";
            river.transform.position = new Vector3(0f, 0.015f, z);
            river.transform.localScale = new Vector3(width, 0.03f, 1.55f);
            Object.DestroyImmediate(river.GetComponent<Collider>());
            Renderer rr = river.GetComponent<Renderer>();
            rr.sharedMaterial = MakeLitMat(new Color(0.68f, 0.50f, 0.14f), 0.90f);
            // Scatter tempting Quaternius chocolate bars across the sticky river!
            SpawnProp(PP + "PP_ChocolateBar.fbx", $"ChocL_{z:F0}", new Vector3(-2.8f, 0.04f, z), Quaternion.Euler(0f, 18f, 0f), Vector3.one * 0.85f, false);
            SpawnProp(PP + "PP_ChocolateBar.fbx", $"ChocC_{z:F0}", new Vector3(0.0f, 0.04f, z), Quaternion.Euler(0f, -12f, 0f), Vector3.one * 0.85f, false);
            SpawnProp(PP + "PP_ChocolateBar.fbx", $"ChocR_{z:F0}", new Vector3(2.8f, 0.04f, z), Quaternion.Euler(0f, 25f, 0f), Vector3.one * 0.85f, false);
            var gt = MakeTrigger($"Trap_Glue_{z:F0}", new Vector3(0f, 0.10f, z), new Vector3(width, 0.22f, 1.40f)).AddComponent<GlueTrap>();
            gt.ConfigureAudio(Clip("sfx_glue_squelch.wav"));
            gt.ConfigureVisual(rr, MakeLitMat(new Color(0.28f, 0.84f, 0.42f), 0.28f));
            return gt;
        }

        private static void MakeSeedRaft(string name, Vector3 pos, GlueTrap targetTrap)
        {
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cube); pad.name = name;
            pad.transform.position = pos; pad.transform.localScale = new Vector3(2.4f, 0.22f, 1.85f);
            pad.GetComponent<Renderer>().sharedMaterial = MakeLitMat(new Color(0.96f, 0.78f, 0.22f), 0.35f);
            var rim = GameObject.CreatePrimitive(PrimitiveType.Cube); rim.name = "GlowRim";
            rim.transform.SetParent(pad.transform, false);
            rim.transform.localPosition = Vector3.zero;
            rim.transform.localScale = new Vector3(1.06f, 0.55f, 1.06f);
            Object.DestroyImmediate(rim.GetComponent<Collider>());
            rim.GetComponent<Renderer>().sharedMaterial = MakeLitMat(new Color(1.0f, 0.86f, 0.20f), 0.3f, new Color(1.0f, 0.82f, 0.14f), 1.9f);
            pad.AddComponent<SqueakPushable>().Configure(new[] { targetTrap }, rim, Clip("sfx_cardboard_rip.wav"));
        }

        private static GameObject MakeChewDoor(string name, Vector3 pos, CardboardChewSystem.WallKind kind, AudioSource sfxSrc)
        {
            var door = new GameObject(name); door.transform.position = pos;
            var col = door.AddComponent<BoxCollider>(); col.center = new Vector3(0f, 0.9f, 0f); col.size = new Vector3(2.4f, 1.8f, 0.36f);
            GameObject f = SpawnProp(Gen + "SM_Cardboard_Wall_Dry.fbx", "Stage_100", pos, Quaternion.identity, Vector3.one, false, door.transform, groundToPosY: true);
            GameObject h = SpawnProp(Gen + "SM_Cardboard_Wall_Dry_50.fbx", "Stage_50", pos, Quaternion.identity, Vector3.one, false, door.transform, groundToPosY: true);
            GameObject o = SpawnProp(Gen + "SM_Cardboard_Wall_Dry_Hole.fbx", "Stage_Hole", pos, Quaternion.identity, Vector3.one, false, door.transform, groundToPosY: true);

            // ACCESSIBLE pulsing amber-yellow HIGHLIGHT outline frame when Kittu targets this door!
            var hl = new GameObject("ChewHighlightFrame"); hl.transform.SetParent(door.transform, false);
            Material hlMat = MakeLitMat(new Color(1.0f, 0.82f, 0.16f), 0.2f, new Color(1.0f, 0.78f, 0.12f), 2.4f);
            MakeHlBar(hl.transform, new Vector3(0f, 1.84f, 0f), new Vector3(2.58f, 0.10f, 0.34f), hlMat);
            MakeHlBar(hl.transform, new Vector3(0f, 0.05f, 0f), new Vector3(2.58f, 0.10f, 0.34f), hlMat);
            MakeHlBar(hl.transform, new Vector3(-1.24f, 0.95f, 0f), new Vector3(0.10f, 1.88f, 0.34f), hlMat);
            MakeHlBar(hl.transform, new Vector3(1.24f, 0.95f, 0f), new Vector3(0.10f, 1.88f, 0.34f), hlMat);
            hl.SetActive(false);

            door.AddComponent<CardboardChewSystem>().Configure(kind, f, h, o, col, hl, sfxSrc, Clip("sfx_chew_crunch.wav"), Clip("sfx_cardboard_rip.wav"), Clip("sfx_reinforced_thud.wav"));
            if (kind == CardboardChewSystem.WallKind.WetCollapseTrap)
            {
                Material wetMat = MakeTexturedMat("TEX_Cardboard_Wet.png", "TEX_Cardboard_Wet_Normal.png", new Vector2(2f, 2f), 0.72f, Color.white);
                foreach (var obj in new[] { f, h, o }) if (obj != null) foreach (Renderer r in obj.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = wetMat;
            }
            return door;
        }

        private static void MakeHlBar(Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.transform.SetParent(parent, false); b.transform.localPosition = localPos; b.transform.localScale = scale;
            Object.DestroyImmediate(b.GetComponent<Collider>());
            b.GetComponent<Renderer>().sharedMaterial = mat;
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
            out GameObject creditsRoot, out Button skipBtn, out Image fadeOverlay,
            out GameObject wheelGaugeRoot, out Image wheelGaugeFill, out RectTransform wheelGaugeNeedle, out Text wheelPrompt,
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
            player = pGo.AddComponent<SqueakPlayer>();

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
            MakeText(gameplayHudRoot.transform, "Controls", font, "WASD: Move  |  Mouse: Look  |  Space: Jump  |  Hold J/Click: Chew  |  E: Wheel  |  Hold C: Sneak", 18, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(1380f, 30f), new Color(1f, 1f, 1f, 0.55f));

            // ACCESSIBLE Chew Prompt + Bite Progress Bar (appears ONLY when facing chewable cardboard!)
            var chewUi = new GameObject("ChewPromptUI"); chewUi.transform.SetParent(gameplayHudRoot.transform, false);
            var cuRt = chewUi.AddComponent<RectTransform>(); cuRt.anchorMin = cuRt.anchorMax = new Vector2(0.5f, 0f); cuRt.anchoredPosition = new Vector2(0f, 118f); cuRt.sizeDelta = new Vector2(420f, 76f);
            chewUi.AddComponent<Image>().color = new Color(0.10f, 0.08f, 0.04f, 0.88f);
            Text chewTxt = MakeText(chewUi.transform, "Label", font, "HOLD [J / CLICK] TO CHEW", 22, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(400f, 34f), new Color(1f, 0.86f, 0.24f));
            var barBg = new GameObject("BarBg"); barBg.transform.SetParent(chewUi.transform, false);
            var bbRt = barBg.AddComponent<RectTransform>(); bbRt.anchorMin = bbRt.anchorMax = new Vector2(0.5f, 0f); bbRt.anchoredPosition = new Vector2(0f, 18f); bbRt.sizeDelta = new Vector2(360f, 18f);
            barBg.AddComponent<Image>().color = new Color(0.22f, 0.18f, 0.12f);
            var barFillGo = new GameObject("Fill"); barFillGo.transform.SetParent(barBg.transform, false);
            var bfRt = barFillGo.AddComponent<RectTransform>(); bfRt.anchorMin = Vector2.zero; bfRt.anchorMax = Vector2.one; bfRt.offsetMin = new Vector2(2f, 2f); bfRt.offsetMax = new Vector2(-2f, -2f);
            Image chewFill = barFillGo.AddComponent<Image>(); chewFill.type = Image.Type.Filled; chewFill.fillMethod = Image.FillMethod.Horizontal; chewFill.color = new Color(1f, 0.82f, 0.18f);
            chewUi.SetActive(false);
            player.Configure(camRig, vis.transform, chewUi, chewFill, chewTxt);

            // Diegetic Wheel Launch Gauge (Map 3) with clear AMBER (0-45%) / GREEN (45-78%) / RED (78-100%) zones + needle!
            wheelGaugeRoot = new GameObject("WheelLaunchGauge"); wheelGaugeRoot.transform.SetParent(gameplayHudRoot.transform, false);
            var wgRt = wheelGaugeRoot.AddComponent<RectTransform>(); wgRt.anchorMin = wgRt.anchorMax = new Vector2(0.5f, 0.5f); wgRt.anchoredPosition = new Vector2(0f, -150f); wgRt.sizeDelta = new Vector2(400f, 36f);
            wheelGaugeRoot.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.10f, 0.94f);
            MakeZoneStrip(wheelGaugeRoot.transform, "ZoneAmber", 0.00f, 0.45f, new Color(0.86f, 0.64f, 0.18f, 0.42f));
            MakeZoneStrip(wheelGaugeRoot.transform, "ZoneGreen", 0.45f, 0.78f, new Color(0.22f, 0.88f, 0.34f, 0.62f));
            MakeZoneStrip(wheelGaugeRoot.transform, "ZoneRed",   0.78f, 1.00f, new Color(0.92f, 0.12f, 0.16f, 0.58f));
            var wfg = new GameObject("Fill"); wfg.transform.SetParent(wheelGaugeRoot.transform, false);
            var wfgRt = wfg.AddComponent<RectTransform>(); wfgRt.anchorMin = Vector2.zero; wfgRt.anchorMax = Vector2.one; wfgRt.offsetMin = new Vector2(4f, 10f); wfgRt.offsetMax = new Vector2(-4f, -10f);
            wheelGaugeFill = wfg.AddComponent<Image>(); wheelGaugeFill.type = Image.Type.Filled; wheelGaugeFill.fillMethod = Image.FillMethod.Horizontal;
            var ndGo = new GameObject("Needle"); ndGo.transform.SetParent(wheelGaugeRoot.transform, false);
            wheelGaugeNeedle = ndGo.AddComponent<RectTransform>(); wheelGaugeNeedle.anchorMin = wheelGaugeNeedle.anchorMax = new Vector2(0.5f, 0.5f); wheelGaugeNeedle.sizeDelta = new Vector2(6f, 44f);
            ndGo.AddComponent<Image>().color = Color.white;
            wheelGaugeRoot.SetActive(false);
            wheelPrompt = MakeText(gameplayHudRoot.transform, "WheelPrompt", font, "", 28, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -202f), new Vector2(680f, 44f), new Color(1f, 0.95f, 0.65f));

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

            // Compact bottom-anchored Death Overlay
            var deathOv = new GameObject("DeathOverlay"); deathOv.transform.SetParent(canvasGo.transform, false);
            var doRt = deathOv.AddComponent<RectTransform>(); doRt.anchorMin = doRt.anchorMax = new Vector2(0.5f, 0f); doRt.anchoredPosition = new Vector2(0f, 148f); doRt.sizeDelta = new Vector2(920f, 224f);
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

            // Seamless Black Tunnel Transition Fade!
            var fdGo = new GameObject("TunnelFade"); fdGo.transform.SetParent(canvasGo.transform, false);
            var fdRt = fdGo.AddComponent<RectTransform>(); fdRt.anchorMin = Vector2.zero; fdRt.anchorMax = Vector2.one; fdRt.offsetMin = fdRt.offsetMax = Vector2.zero;
            fadeOverlay = fdGo.AddComponent<Image>(); fadeOverlay.color = new Color(0f, 0f, 0f, 0f); fadeOverlay.raycastTarget = false;
            fdGo.SetActive(false);

            canvasGo.AddComponent<SqueakOutAndroidHud>().Configure(
                deathMgr, camRig, null, null, null, null, null, null, null, null, null, null, null, null,
                deathOv, stTitle, stSub, stProg, retryBtn, null, null, null, null, gameplayHudRoot);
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

        private static void MakeZoneStrip(Transform parent, string name, float xMin, float xMax, Color color)
        {
            var z = new GameObject(name); z.transform.SetParent(parent, false);
            var rt = z.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(xMin, 0f); rt.anchorMax = new Vector2(xMax, 1f);
            rt.offsetMin = new Vector2(4f, 4f); rt.offsetMax = new Vector2(-4f, -4f);
            z.AddComponent<Image>().color = color;
        }

        private static GameObject SpawnProp(string path, string name, Vector3 pos, Quaternion rot, Vector3 scale, bool solidBoxCollider, Transform parent = null, bool groundToPosY = true, string overrideTexPath = null)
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
                    if (!string.IsNullOrEmpty(overrideTexPath))
                    {
                        dst[i] = MakeCustomTexMat(overrideTexPath, name + "_Tex");
                        continue;
                    }

                    Color col = new Color(0.76f, 0.64f, 0.50f); float sm = 0.22f; float metallic = 0f; bool glass = false;
                    string mn = ms[i] != null ? ms[i].name.ToLowerInvariant() : string.Empty;
                    if (ms[i] != null)
                    {
                        if (ms[i].HasProperty("_BaseColor")) col = ms[i].GetColor("_BaseColor");
                        else if (ms[i].HasProperty("_Color")) col = ms[i].GetColor("_Color");
                        if (mn.Contains("glass")) { sm = 0.92f; glass = true; col.a = 0.38f; }
                        else if (mn.Contains("metal")) { sm = 0.72f; metallic = 0.80f; }
                        else if (mn.Contains("eye") || mn.Contains("blood")) sm = 0.80f;
                    }
                    dst[i] = glass ? MakeGlassMat(col) : MakeLitMat(col, sm, metallic: metallic);
                }
                r.sharedMaterials = dst;
            }
            if (groundToPosY && hasB) { float dy = pos.y - total.min.y; model.transform.position += new Vector3(0f, dy, 0f); total.center += new Vector3(0f, dy, 0f); }
            if (solidBoxCollider && hasB)
            {
                // Transform all 8 world AABB corners into wrapper local space so rotated props (e.g. flat PP_Book) get exact BoxCollider dimensions!
                Vector3 c = total.center, e = total.extents;
                Bounds lb = new Bounds(wrapper.transform.InverseTransformPoint(c), Vector3.zero);
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = -1; sy <= 1; sy += 2)
                        for (int sz = -1; sz <= 1; sz += 2)
                            lb.Encapsulate(wrapper.transform.InverseTransformPoint(c + new Vector3(sx * e.x, sy * e.y, sz * e.z)));
                var bc = wrapper.AddComponent<BoxCollider>();
                bc.center = lb.center;
                bc.size = lb.size;
            }
            return wrapper;
        }

        private static Material MakeCustomTexMat(string assetPath, string key)
        {
            string path = MatOutDir + "MAT_C_" + key + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
            Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (t != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.30f);
            EditorUtility.SetDirty(m); return m;
        }

        private static Material MakeGlassMat(Color color)
        {
            string key = $"MAT_Glass_{ColorUtility.ToHtmlStringRGBA(color)}";
            string path = MatOutDir + key + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.92f);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3000;
            AssetDatabase.CreateAsset(m, path); return m;
        }

        private static Material MakeLitMat(Color color, float smoothness, Color? emission = null, float emissionPower = 0f, float metallic = 0f)
        {
            string key = $"MAT_{ColorUtility.ToHtmlStringRGBA(color)}_{Mathf.RoundToInt(smoothness * 100)}_{Mathf.RoundToInt(emissionPower * 10)}_{Mathf.RoundToInt(metallic * 100)}";
            string path = MatOutDir + key + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", Mathf.Clamp01(smoothness));
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", Mathf.Clamp01(metallic));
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
            string path = MatOutDir + "MAT_Blood_Splat_Decal_Cutout.mat";
            Material ex = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (ex != null) return ex;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "TEX_Blood_Splat.png");
            if (t != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.90f);
            if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 1f);
            if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.30f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = 2450;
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
