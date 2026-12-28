using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HamsterEscape.EditorTools
{
    /// <summary>
    /// Procedurally draws the placeholder pixel-art sprites and UI sprites into
    /// Assets/Art/Placeholders and configures their texture importers. Everything here is
    /// generated in code (no external art), and every file can be replaced by supplied art
    /// through ContentSyncTool.
    /// </summary>
    public static class PlaceholderArtGenerator
    {
        public const string PlaceholderDir = "Assets/Art/Placeholders";
        public const int PixelsPerUnit = 64;

        public const string UiPanel = "ui_panel";
        public const string UiCircle = "ui_circle";
        public const string UiRing = "ui_ring";
        public const string UiKnob = "ui_knob";

        public static readonly string[] UiSpriteNames = { UiPanel, UiCircle, UiRing, UiKnob };

        /// <summary>Slot key -> frame count. Single-frame slots use "key.png"; multi-frame use "key_00.png"...</summary>
        public static readonly Dictionary<string, int> FrameCounts = new Dictionary<string, int>
        {
            { AssetKeys.HamsterIdle, 2 },
            { AssetKeys.HamsterRun, 4 },
            { AssetKeys.HamsterJump, 1 },
            { AssetKeys.HamsterFall, 1 },
            { AssetKeys.HamsterHurt, 1 },
            { AssetKeys.Seed, 2 },
            { AssetKeys.Key, 2 },
            { AssetKeys.CageOpen, 1 },
            { AssetKeys.TilePlatform, 1 },
            { AssetKeys.BgLiving, 1 },
            { AssetKeys.BgHallway, 1 },
            { AssetKeys.BgKitchen, 1 },
            { AssetKeys.PlateUp, 1 },
            { AssetKeys.PlateDown, 1 },
            { AssetKeys.Gate, 1 },
            { AssetKeys.WeightCheese, 1 },
            { AssetKeys.CheckpointOff, 1 },
            { AssetKeys.CheckpointOn, 1 },
            { AssetKeys.HazardStrip, 1 },
            { AssetKeys.ExitDoorClosed, 1 },
            { AssetKeys.ExitDoorOpen, 1 },
            { AssetKeys.IconSeed, 1 },
            { AssetKeys.IconKey, 1 }
        };

        private static readonly HashSet<string> RepeatKeys = new HashSet<string>
        {
            AssetKeys.TilePlatform, AssetKeys.HazardStrip
        };

        public static string PlaceholderPath(string key, int frameIndex)
        {
            if (frameIndex < 0)
                return PlaceholderDir + "/" + key + ".png";
            return PlaceholderDir + "/" + key + "_" + frameIndex.ToString("00") + ".png";
        }

        public static string UiPath(string spriteName)
        {
            return PlaceholderDir + "/" + spriteName + ".png";
        }

        /// <summary>Generates every placeholder sprite (and UI sprite). Returns slot key -> frames.</summary>
        public static Dictionary<string, Sprite[]> GenerateAll()
        {
            Directory.CreateDirectory(PlaceholderDir);
            var result = new Dictionary<string, Sprite[]>();

            result[AssetKeys.HamsterIdle] = GenerateHamsterSlot(AssetKeys.HamsterIdle, HamsterFrame.Idle0, HamsterFrame.Idle1);
            result[AssetKeys.HamsterRun] = GenerateHamsterSlot(AssetKeys.HamsterRun, HamsterFrame.Run0, HamsterFrame.Run1, HamsterFrame.Run2, HamsterFrame.Run3);
            result[AssetKeys.HamsterJump] = GenerateHamsterSlot(AssetKeys.HamsterJump, HamsterFrame.Jump);
            result[AssetKeys.HamsterFall] = GenerateHamsterSlot(AssetKeys.HamsterFall, HamsterFrame.Fall);
            result[AssetKeys.HamsterHurt] = GenerateHamsterSlot(AssetKeys.HamsterHurt, HamsterFrame.Hurt);

            result[AssetKeys.Seed] = GenerateSeed();
            result[AssetKeys.Key] = GenerateKey();
            result[AssetKeys.CageOpen] = SaveSingle(AssetKeys.CageOpen, 128, 128, DrawCageOpen);
            result[AssetKeys.TilePlatform] = SaveSingle(AssetKeys.TilePlatform, 64, 64, DrawTilePlatform);
            result[AssetKeys.BgLiving] = SaveSingle(AssetKeys.BgLiving, 1024, 576, c => DrawBackground(c, BgRoom.Living));
            result[AssetKeys.BgHallway] = SaveSingle(AssetKeys.BgHallway, 1024, 576, c => DrawBackground(c, BgRoom.Hallway));
            result[AssetKeys.BgKitchen] = SaveSingle(AssetKeys.BgKitchen, 1024, 576, c => DrawBackground(c, BgRoom.Kitchen));
            result[AssetKeys.PlateUp] = SaveSingle(AssetKeys.PlateUp, 64, 16, c => DrawPlate(c, false));
            result[AssetKeys.PlateDown] = SaveSingle(AssetKeys.PlateDown, 64, 16, c => DrawPlate(c, true));
            result[AssetKeys.Gate] = SaveSingle(AssetKeys.Gate, 64, 192, DrawGate);
            result[AssetKeys.WeightCheese] = SaveSingle(AssetKeys.WeightCheese, 64, 64, DrawWeightCheese);
            result[AssetKeys.CheckpointOff] = SaveSingle(AssetKeys.CheckpointOff, 64, 96, c => DrawCheckpoint(c, false));
            result[AssetKeys.CheckpointOn] = SaveSingle(AssetKeys.CheckpointOn, 64, 96, c => DrawCheckpoint(c, true));
            result[AssetKeys.HazardStrip] = SaveSingle(AssetKeys.HazardStrip, 64, 32, DrawHazardStrip);
            result[AssetKeys.ExitDoorClosed] = SaveSingle(AssetKeys.ExitDoorClosed, 128, 192, c => DrawExitDoor(c, false));
            result[AssetKeys.ExitDoorOpen] = SaveSingle(AssetKeys.ExitDoorOpen, 128, 192, c => DrawExitDoor(c, true));
            result[AssetKeys.IconSeed] = SaveSingle(AssetKeys.IconSeed, 32, 32, DrawIconSeed);
            result[AssetKeys.IconKey] = SaveSingle(AssetKeys.IconKey, 32, 32, DrawIconKey);

            GenerateUiSprites();
            return result;
        }

        // =====================================================================================
        // Pixel canvas
        // =====================================================================================

        public sealed class PixelCanvas
        {
            public readonly int Width;
            public readonly int Height;
            private readonly Color32[] _pixels;

            public PixelCanvas(int width, int height)
            {
                Width = width;
                Height = height;
                _pixels = new Color32[width * height];
                Clear(new Color32(0, 0, 0, 0));
            }

            public void Clear(Color32 c)
            {
                for (int i = 0; i < _pixels.Length; i++) _pixels[i] = c;
            }

            public void Set(int x, int y, Color32 c)
            {
                if (x < 0 || y < 0 || x >= Width || y >= Height) return;
                _pixels[y * Width + x] = c;
            }

            public void Blend(int x, int y, Color32 src)
            {
                if (x < 0 || y < 0 || x >= Width || y >= Height) return;
                if (src.a == 0) return;
                if (src.a == 255) { _pixels[y * Width + x] = src; return; }
                int idx = y * Width + x;
                Color32 dst = _pixels[idx];
                float sa = src.a / 255f;
                float da = dst.a / 255f;
                float outA = sa + da * (1f - sa);
                if (outA <= 0.0001f) { _pixels[idx] = new Color32(0, 0, 0, 0); return; }
                float r = (src.r * sa + dst.r * da * (1f - sa)) / outA;
                float g = (src.g * sa + dst.g * da * (1f - sa)) / outA;
                float b = (src.b * sa + dst.b * da * (1f - sa)) / outA;
                _pixels[idx] = new Color32((byte)Mathf.RoundToInt(r), (byte)Mathf.RoundToInt(g), (byte)Mathf.RoundToInt(b), (byte)Mathf.RoundToInt(outA * 255f));
            }

            public void Erase(int x, int y) { Set(x, y, new Color32(0, 0, 0, 0)); }

            public void Rect(int x0, int y0, int x1, int y1, Color32 c)
            {
                if (x0 > x1) { int t = x0; x0 = x1; x1 = t; }
                if (y0 > y1) { int t = y0; y0 = y1; y1 = t; }
                x0 = Mathf.Max(0, x0); y0 = Mathf.Max(0, y0);
                x1 = Mathf.Min(Width - 1, x1); y1 = Mathf.Min(Height - 1, y1);
                for (int y = y0; y <= y1; y++)
                {
                    int row = y * Width;
                    for (int x = x0; x <= x1; x++) _pixels[row + x] = c;
                }
            }

            public void BlendRect(int x0, int y0, int x1, int y1, Color32 c)
            {
                if (x0 > x1) { int t = x0; x0 = x1; x1 = t; }
                if (y0 > y1) { int t = y0; y0 = y1; y1 = t; }
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++) Blend(x, y, c);
            }

            public void RectOutline(int x0, int y0, int x1, int y1, int thickness, Color32 c)
            {
                Rect(x0, y0, x1, y0 + thickness - 1, c);
                Rect(x0, y1 - thickness + 1, x1, y1, c);
                Rect(x0, y0, x0 + thickness - 1, y1, c);
                Rect(x1 - thickness + 1, y0, x1, y1, c);
            }

            public void Ellipse(float cx, float cy, float rx, float ry, Color32 c, bool blend = false)
            {
                int minX = Mathf.FloorToInt(cx - rx), maxX = Mathf.CeilToInt(cx + rx);
                int minY = Mathf.FloorToInt(cy - ry), maxY = Mathf.CeilToInt(cy + ry);
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float dx = (x - cx) / rx;
                        float dy = (y - cy) / ry;
                        if (dx * dx + dy * dy <= 1f)
                        {
                            if (blend) Blend(x, y, c); else Set(x, y, c);
                        }
                    }
                }
            }

            public void Circle(float cx, float cy, float r, Color32 c) => Ellipse(cx, cy, r, r, c);

            public void Ring(float cx, float cy, float rOuter, float rInner, Color32 c)
            {
                int minX = Mathf.FloorToInt(cx - rOuter), maxX = Mathf.CeilToInt(cx + rOuter);
                int minY = Mathf.FloorToInt(cy - rOuter), maxY = Mathf.CeilToInt(cy + rOuter);
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float dx = x - cx, dy = y - cy;
                        float d2 = dx * dx + dy * dy;
                        if (d2 <= rOuter * rOuter && d2 >= rInner * rInner) Set(x, y, c);
                    }
                }
            }

            public void EraseCircle(float cx, float cy, float r)
            {
                int minX = Mathf.FloorToInt(cx - r), maxX = Mathf.CeilToInt(cx + r);
                int minY = Mathf.FloorToInt(cy - r), maxY = Mathf.CeilToInt(cy + r);
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float dx = x - cx, dy = y - cy;
                        if (dx * dx + dy * dy <= r * r) Erase(x, y);
                    }
                }
            }

            public void Line(int x0, int y0, int x1, int y1, Color32 c, int thickness = 1)
            {
                int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
                int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
                int err = dx + dy;
                while (true)
                {
                    if (thickness <= 1) Set(x0, y0, c);
                    else
                    {
                        for (int oy = 0; oy < thickness; oy++)
                            for (int ox = 0; ox < thickness; ox++)
                                Set(x0 + ox, y0 + oy, c);
                    }
                    if (x0 == x1 && y0 == y1) break;
                    int e2 = 2 * err;
                    if (e2 >= dy) { err += dy; x0 += sx; }
                    if (e2 <= dx) { err += dx; y0 += sy; }
                }
            }

            public byte[] EncodePng()
            {
                var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false, false);
                tex.SetPixels32(_pixels);
                tex.Apply(false, false);
                byte[] png = tex.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(tex);
                return png;
            }
        }

        // =====================================================================================
        // Save / import helpers
        // =====================================================================================

        private static Sprite SaveSprite(PixelCanvas canvas, string path, int ppu, bool repeat, bool fullRect, Vector4 border, FilterMode filter, bool decompress)
        {
            byte[] png = canvas.EncodePng();
            File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                importer = AssetImporter.GetAtPath(path) as TextureImporter;
            }
            if (importer == null)
            {
                Debug.LogError("[PlaceholderArtGenerator] No TextureImporter for " + path);
                return null;
            }

            ConfigureSpriteImporter(importer, ppu, repeat, fullRect, border, filter, decompress);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static void ConfigureSpriteImporter(TextureImporter importer, int ppu, bool repeat, bool fullRect, Vector4 border, FilterMode filter, bool decompress)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = filter;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = decompress;
            importer.alphaIsTransparency = true;
            importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.sRGBTexture = true;
            importer.isReadable = false;
            importer.spriteBorder = border;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePixelsPerUnit = ppu;
            settings.spriteBorder = border;
            settings.spriteExtrude = 1;
            settings.spriteGenerateFallbackPhysicsOutline = false;
            settings.filterMode = filter;
            settings.mipmapEnabled = decompress;
            settings.alphaIsTransparency = true;
            settings.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();
        }

        private static Sprite[] SaveFrames(string key, int w, int h, int frameCount, Action<PixelCanvas, int> draw)
        {
            var sprites = new Sprite[frameCount];
            bool repeat = RepeatKeys.Contains(key);
            for (int i = 0; i < frameCount; i++)
            {
                var canvas = new PixelCanvas(w, h);
                draw(canvas, i);
                int frameIndex = frameCount > 1 ? i : -1;
                string path = PlaceholderPath(key, frameIndex);
                sprites[i] = SaveSprite(canvas, path, PixelsPerUnit, repeat, true, Vector4.zero, FilterMode.Point, false);
            }
            return sprites;
        }

        private static Sprite[] SaveSingle(string key, int w, int h, Action<PixelCanvas> draw)
        {
            return SaveFrames(key, w, h, 1, (c, i) => draw(c));
        }

        // =====================================================================================
        // Colours
        // =====================================================================================

        private static Color32 C(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);

        // =====================================================================================
        // Hamster
        // =====================================================================================

        private enum HamsterFrame { Idle0, Idle1, Run0, Run1, Run2, Run3, Jump, Fall, Hurt }

        private enum EyeMode { Open, Closed, X }

        private static Sprite[] GenerateHamsterSlot(string key, params HamsterFrame[] frames)
        {
            int count = frames.Length;
            return SaveFrames(key, 64, 64, count, (c, i) => DrawHamster(c, frames[i]));
        }

        private static void DrawHamster(PixelCanvas c, HamsterFrame frame)
        {
            var gold = C(234, 174, 78);
            var shade = C(206, 142, 58);
            var belly = C(252, 236, 200);
            var earInner = C(246, 176, 166);
            var pink = C(244, 150, 142);
            var eye = C(36, 26, 22);
            var nose = C(240, 128, 138);
            var mouth = C(150, 70, 72);

            int bob = 0;
            int backX = 22, backY = 4;
            int frontX = 39, frontY = 4;
            int earDx = 0, earDy = 0;
            int tailDy = 0;
            bool mouthOpen = false;
            EyeMode eyeMode = EyeMode.Open;

            switch (frame)
            {
                case HamsterFrame.Idle0: break;
                case HamsterFrame.Idle1:
                    bob = -1;
                    eyeMode = EyeMode.Closed;
                    break;
                case HamsterFrame.Run0:
                    backX = 22; frontX = 39;
                    break;
                case HamsterFrame.Run1:
                    bob = 1; backX = 19; backY = 6; frontX = 41; earDy = -1;
                    break;
                case HamsterFrame.Run2:
                    backX = 23; frontX = 38;
                    break;
                case HamsterFrame.Run3:
                    bob = 1; backX = 24; frontX = 37; frontY = 6; earDy = -1;
                    break;
                case HamsterFrame.Jump:
                    bob = 1; backX = 23; backY = 8; frontX = 39; frontY = 8; earDy = 2; tailDy = 2;
                    break;
                case HamsterFrame.Fall:
                    bob = -1; backX = 18; backY = 5; frontX = 43; frontY = 5; earDx = 1; earDy = -3; mouthOpen = true; tailDy = 2;
                    break;
                case HamsterFrame.Hurt:
                    bob = 0; backX = 20; backY = 6; frontX = 42; frontY = 6; earDy = -2; mouthOpen = true; tailDy = -2;
                    eyeMode = EyeMode.X;
                    break;
            }

            // Body (shaded bottom layer + main golden ellipse)
            c.Ellipse(29, 23 + bob, 17f, 14f, shade);
            c.Ellipse(29, 26 + bob, 17f, 13f, gold);
            // Cream belly
            c.Ellipse(34, 20 + bob, 11f, 8f, belly);
            // Tail
            c.Ellipse(11, 21 + bob + tailDy, 3.5f, 3f, pink);
            // Feet (stay planted on the ground row)
            c.Ellipse(backX, backY, 5.5f, 3f, pink);
            c.Ellipse(frontX, frontY, 5.5f, 3f, pink);
            // Ear
            c.Ellipse(41 + earDx, 44 + bob + earDy, 5.2f, 5.2f, gold);
            c.Ellipse(41 + earDx, 44 + bob + earDy, 2.8f, 2.8f, earInner);
            // Head
            c.Ellipse(44, 32 + bob, 12f, 11.5f, gold);
            // Muzzle / cheek
            c.Ellipse(50, 28 + bob, 6f, 4.5f, belly);
            // Nose
            c.Rect(55, 31 + bob, 56, 32 + bob, nose);
            // Mouth
            if (mouthOpen)
                c.Rect(52, 25 + bob, 54, 26 + bob, mouth);
            // Eye
            switch (eyeMode)
            {
                case EyeMode.Open:
                    c.Rect(48, 35 + bob, 50, 37 + bob, eye);
                    c.Set(48, 37 + bob, C(255, 255, 255));
                    break;
                case EyeMode.Closed:
                    c.Rect(47, 35 + bob, 51, 35 + bob, eye);
                    break;
                case EyeMode.X:
                    c.Line(47, 34 + bob, 51, 38 + bob, eye, 1);
                    c.Line(47, 38 + bob, 51, 34 + bob, eye, 1);
                    c.Line(48, 35 + bob, 50, 37 + bob, eye, 1);
                    c.Line(48, 37 + bob, 50, 35 + bob, eye, 1);
                    break;
            }
        }

        // =====================================================================================
        // Seed / Key
        // =====================================================================================

        private static void DrawSeedBase(PixelCanvas c, int dy)
        {
            c.Ellipse(16, 15 + dy, 6.5f, 9f, C(74, 48, 30));
            c.Ellipse(16, 16 + dy, 5.5f, 8f, C(112, 78, 48));
            c.Ellipse(15, 16 + dy, 1.8f, 6f, C(170, 130, 86));
            c.Ellipse(16, 23 + dy, 2f, 1.5f, C(236, 222, 190));
        }

        private static void DrawSparkle(PixelCanvas c, int cx, int cy, Color32 col)
        {
            c.Set(cx, cy, col);
            c.Set(cx - 1, cy, col); c.Set(cx + 1, cy, col);
            c.Set(cx, cy - 1, col); c.Set(cx, cy + 1, col);
        }

        private static Sprite[] GenerateSeed()
        {
            return SaveFrames(AssetKeys.Seed, 32, 32, 2, (c, i) =>
            {
                if (i == 0) DrawSeedBase(c, 0);
                else
                {
                    DrawSeedBase(c, 1);
                    DrawSparkle(c, 25, 25, C(255, 244, 200));
                }
            });
        }

        private static void DrawKeyBase(PixelCanvas c, bool shimmer)
        {
            var dark = C(174, 126, 40);
            var brass = C(238, 192, 74);
            var light = C(255, 232, 140);

            // Teeth
            c.Rect(32, 15, 36, 21, dark);
            c.Rect(32, 16, 35, 21, brass);
            c.Rect(39, 13, 43, 21, dark);
            c.Rect(39, 14, 42, 21, brass);
            // Shaft
            c.Rect(22, 21, 42, 26, dark);
            c.Rect(22, 22, 41, 25, brass);
            // Ring
            c.Circle(13, 24, 10.5f, dark);
            c.Circle(13, 24, 9.2f, brass);
            c.EraseCircle(13, 24, 4.6f);

            if (shimmer)
            {
                c.Set(26, 25, light); c.Set(27, 25, light);
                c.Set(30, 25, light); c.Set(31, 25, light);
                c.Set(36, 25, light);
                c.Set(8, 30, light); c.Set(9, 29, light); c.Set(10, 31, light);
                DrawSparkle(c, 43, 36, C(255, 244, 200));
            }
        }

        private static Sprite[] GenerateKey()
        {
            return SaveFrames(AssetKeys.Key, 48, 48, 2, (c, i) => DrawKeyBase(c, i == 1));
        }

        // =====================================================================================
        // Cage
        // =====================================================================================

        private static void DrawCageOpen(PixelCanvas c)
        {
            var steel = C(120, 128, 146);
            var steelLight = C(158, 168, 186);
            var steelDark = C(88, 94, 110);
            var door = C(178, 188, 206);
            var doorShade = C(146, 156, 176);

            // Base tray
            c.Rect(10, 0, 117, 14, steel);
            c.Rect(10, 12, 117, 14, steelLight);
            c.Rect(10, 0, 117, 2, steelDark);
            // Top bar
            c.Rect(8, 108, 119, 118, steel);
            c.Rect(8, 115, 119, 118, steelLight);
            // Frame posts
            c.Rect(8, 14, 13, 108, steel);
            c.Rect(115, 14, 119, 108, steel);
            c.Rect(8, 14, 9, 108, steelLight);
            // Doorway threshold
            c.Rect(14, 13, 72, 15, steelDark);
            // Left bars
            DrawBar(c, 19, 14, 108, steel, steelLight);
            // Mid post (right jamb of the open doorway)
            c.Rect(73, 14, 78, 108, steel);
            c.Rect(73, 14, 74, 108, steelLight);
            // Right bars
            DrawBar(c, 85, 14, 108, steel, steelLight);
            DrawBar(c, 96, 14, 108, steel, steelLight);
            DrawBar(c, 107, 14, 108, steel, steelLight);

            // Open door swung out toward the viewer (skewed frame leaning right)
            int bx = 46, topDx = 16;
            DrawSlantedBar(c, bx, 20, bx + topDx, 104, 3, door);
            DrawSlantedBar(c, bx + 12, 20, bx + 12 + topDx, 104, 3, door);
            DrawSlantedBar(c, bx + 24, 20, bx + 24 + topDx, 104, 3, door);
            c.Line(bx - 1, 20, bx + 26, 20, doorShade, 2);
            c.Line(bx + topDx - 1, 103, bx + 26 + topDx, 103, doorShade, 2);
            // Latch
            c.Rect(bx + 6, 58, bx + 11, 64, C(232, 196, 96));
        }

        private static void DrawBar(PixelCanvas c, int x, int y0, int y1, Color32 col, Color32 highlight)
        {
            c.Rect(x, y0, x + 3, y1, col);
            c.Rect(x, y0, x, y1, highlight);
        }

        private static void DrawSlantedBar(PixelCanvas c, int x0, int y0, int x1, int y1, int thickness, Color32 col)
        {
            int steps = Mathf.Abs(y1 - y0);
            for (int i = 0; i <= steps; i++)
            {
                float t = steps == 0 ? 0f : (float)i / steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                c.Rect(x, y, x + thickness - 1, y, col);
            }
        }

        // =====================================================================================
        // Platform tile
        // =====================================================================================

        private static void DrawTilePlatform(PixelCanvas c)
        {
            var baseCol = C(152, 112, 76);
            var shade = C(122, 88, 58);
            var dark = C(104, 74, 48);
            var light = C(188, 148, 104);

            c.Rect(0, 0, 63, 63, baseCol);
            // Top bevel
            c.Rect(0, 59, 63, 61, light);
            c.Rect(0, 62, 63, 63, C(212, 174, 128));
            // Bottom shade
            c.Rect(0, 0, 63, 3, dark);
            c.Rect(0, 4, 63, 5, shade);
            // Plank seams (staggered so horizontal tiling stays seamless)
            c.Rect(0, 46, 63, 47, shade);
            c.Rect(0, 24, 63, 25, shade);
            c.Rect(15, 48, 16, 58, shade);
            c.Rect(47, 48, 48, 58, shade);
            c.Rect(0, 26, 1, 45, shade);
            c.Rect(31, 26, 32, 45, shade);
            c.Rect(15, 6, 16, 23, shade);
            c.Rect(47, 6, 48, 23, shade);
            // Grain speckles
            for (int i = 0; i < 28; i++)
            {
                int x = (i * 23 + 7) % 63;
                int y = 8 + (i * 37 + 5) % 48;
                if (y == 24 || y == 25 || y == 46 || y == 47) continue;
                c.Set(x, y, i % 3 == 0 ? dark : shade);
            }
            // Nail heads
            c.Rect(5, 50, 6, 51, C(220, 200, 170));
            c.Rect(57, 50, 58, 51, C(220, 200, 170));
        }

        // =====================================================================================
        // Backgrounds
        // =====================================================================================

        private enum BgRoom { Living, Hallway, Kitchen }

        private const int BgHorizon = 160; // bg pixel row that matches world y = 0

        private static void DrawBackground(PixelCanvas c, BgRoom room)
        {
            switch (room)
            {
                case BgRoom.Living: DrawLivingRoom(c); break;
                case BgRoom.Hallway: DrawHallway(c); break;
                default: DrawKitchen(c); break;
            }
            // Everything below the floor line is hidden by the floor layers; fill with a solid under-floor colour.
            c.Rect(0, 0, c.Width - 1, BgHorizon - 1, C(104, 86, 70));
        }

        private static void DrawStripedWall(PixelCanvas c, Color32 wall, Color32 stripe)
        {
            c.Rect(0, 0, c.Width - 1, c.Height - 1, wall);
            for (int x = 0; x < c.Width; x += 96)
                c.Rect(x + 16, BgHorizon, x + 47, c.Height - 1, stripe);
        }

        private static void DrawWindow(PixelCanvas c, int x0, int y0, int x1, int y1, Color32 frame, bool curtains)
        {
            // Curtains behind frame
            if (curtains)
            {
                c.Rect(x0 - 26, y0 - 20, x0 + 10, y1 + 22, C(222, 148, 128));
                c.Rect(x1 - 10, y0 - 20, x1 + 26, y1 + 22, C(222, 148, 128));
                for (int x = x0 - 22; x < x0 + 10; x += 12) c.Rect(x, y0 - 20, x + 2, y1 + 22, C(202, 128, 110));
                for (int x = x1 - 6; x < x1 + 26; x += 12) c.Rect(x, y0 - 20, x + 2, y1 + 22, C(202, 128, 110));
                c.Rect(x0 - 32, y1 + 22, x1 + 32, y1 + 30, C(140, 100, 66));
                c.Circle(x0 - 34, y1 + 26, 5f, C(206, 166, 96));
                c.Circle(x1 + 34, y1 + 26, 5f, C(206, 166, 96));
            }
            // Frame
            c.Rect(x0, y0, x1, y1, frame);
            // Glass
            int gx0 = x0 + 14, gy0 = y0 + 14, gx1 = x1 - 14, gy1 = y1 - 14;
            c.Rect(gx0, gy0, gx1, gy1, C(134, 192, 236));
            // Sky gradient bands
            int gh = gy1 - gy0;
            c.Rect(gx0, gy0, gx1, gy0 + gh / 4, C(160, 208, 240));
            // Sun
            c.Circle(gx1 - 46, gy1 - 52, 24f, C(255, 234, 156));
            // Clouds
            c.Ellipse(gx0 + 60, gy0 + gh * 0.62f, 34f, 14f, C(244, 248, 252));
            c.Ellipse(gx0 + 86, gy0 + gh * 0.68f, 26f, 14f, C(244, 248, 252));
            c.Ellipse(gx0 + 44, gy0 + gh * 0.66f, 20f, 10f, C(244, 248, 252));
            // Hill
            c.Ellipse(gx0 + 90, gy0 - 6, 110f, 44f, C(128, 174, 120));
            // Mullions
            int midX = (gx0 + gx1) / 2;
            int midY = (gy0 + gy1) / 2;
            c.Rect(midX - 5, gy0, midX + 5, gy1, frame);
            c.Rect(gx0, midY - 5, gx1, midY + 5, frame);
            // Sill
            c.Rect(x0 - 10, y0 - 10, x1 + 10, y0, C(236, 226, 208));
            c.Rect(x0 - 10, y0 - 12, x1 + 10, y0 - 10, C(204, 192, 172));
        }

        private static void DrawLivingRoom(PixelCanvas c)
        {
            DrawStripedWall(c, C(228, 216, 192), C(235, 225, 203));

            // Baseboard
            c.Rect(0, BgHorizon, c.Width - 1, BgHorizon + 26, C(186, 168, 140));
            c.Rect(0, BgHorizon + 24, c.Width - 1, BgHorizon + 26, C(206, 190, 164));

            // Bookshelf
            c.Rect(14, BgHorizon, 88, 476, C(132, 96, 66));
            c.Rect(14, 468, 88, 476, C(158, 118, 84));
            var bookColors = new[] { C(190, 96, 86), C(110, 146, 184), C(226, 190, 108), C(122, 168, 128), C(166, 128, 186) };
            int shelfY = BgHorizon + 16;
            for (int shelf = 0; shelf < 4; shelf++)
            {
                c.Rect(22, shelfY, 80, shelfY + 4, C(110, 80, 54));
                int x = 24;
                int k = shelf;
                while (x < 74)
                {
                    int w = 8 + (k * 5 + shelf * 3) % 8;
                    int h = 34 + (k * 7 + shelf * 11) % 22;
                    c.Rect(x, shelfY + 5, x + w, shelfY + 5 + h, bookColors[(k + shelf) % bookColors.Length]);
                    x += w + 2;
                    k++;
                }
                shelfY += 74;
            }

            // Sofa
            c.Rect(102, BgHorizon, 412, BgHorizon + 12, C(78, 118, 124));       // plinth shadow
            c.Rect(116, BgHorizon - 18, 130, BgHorizon + 2, C(96, 70, 50));     // legs
            c.Rect(384, BgHorizon - 18, 398, BgHorizon + 2, C(96, 70, 50));
            c.Rect(104, BgHorizon, 410, BgHorizon + 70, C(104, 150, 156));      // seat base
            c.Rect(110, BgHorizon + 52, 404, BgHorizon + 132, C(92, 140, 146)); // back rest
            c.Rect(122, BgHorizon + 74, 250, BgHorizon + 130, C(126, 174, 178));
            c.Rect(264, BgHorizon + 74, 392, BgHorizon + 130, C(126, 174, 178));
            c.Rect(84, BgHorizon, 116, BgHorizon + 106, C(86, 130, 136));       // arms
            c.Rect(398, BgHorizon, 428, BgHorizon + 106, C(86, 130, 136));
            c.Rect(84, BgHorizon + 100, 116, BgHorizon + 110, C(112, 158, 164));
            c.Rect(398, BgHorizon + 100, 428, BgHorizon + 110, C(112, 158, 164));
            c.Rect(118, BgHorizon + 54, 394, BgHorizon + 62, C(82, 122, 128));   // seat seam
            c.Ellipse(160, BgHorizon + 92, 24f, 22f, C(240, 196, 120));          // cushion
            c.Ellipse(160, BgHorizon + 92, 12f, 11f, C(250, 214, 148));

            // Picture frame
            c.Rect(474, 360, 592, 470, C(150, 112, 78));
            c.Rect(486, 372, 580, 458, C(178, 208, 198));
            c.Circle(550, 432, 15f, C(250, 220, 140));
            c.Rect(486, 372, 580, 394, C(124, 164, 118));
            c.Ellipse(516, 396, 26f, 20f, C(98, 140, 100));

            // Window
            DrawWindow(c, 670, 310, 890, 520, C(244, 240, 232), true);

            // Plant
            c.Rect(932, BgHorizon, 986, BgHorizon + 58, C(196, 120, 84));
            c.Rect(926, BgHorizon + 52, 992, BgHorizon + 66, C(214, 138, 100));
            c.Line(959, BgHorizon + 64, 959, BgHorizon + 124, C(92, 136, 94), 4);
            c.Ellipse(959, BgHorizon + 132, 26f, 46f, C(104, 156, 108));
            c.Ellipse(932, BgHorizon + 104, 18f, 34f, C(92, 144, 98));
            c.Ellipse(986, BgHorizon + 104, 18f, 34f, C(92, 144, 98));

            // Rug strip hint (partly hidden by floor)
            c.Rect(150, BgHorizon - 14, 620, BgHorizon - 1, C(190, 130, 110));
        }

        private static void DrawHallway(PixelCanvas c)
        {
            var wall = C(204, 218, 228);
            DrawStripedWall(c, wall, C(212, 225, 234));

            // Wainscot
            c.Rect(0, BgHorizon, c.Width - 1, 300, C(188, 204, 216));
            c.Rect(0, 296, c.Width - 1, 304, C(166, 184, 200));
            c.Rect(0, BgHorizon, c.Width - 1, BgHorizon + 24, C(150, 168, 184));
            c.Rect(0, BgHorizon + 22, c.Width - 1, BgHorizon + 24, C(170, 188, 202));
            // Wainscot panels
            for (int x = 30; x < c.Width; x += 150)
                c.RectOutline(x, BgHorizon + 44, x + 110, 276, 3, C(172, 190, 204));

            // Door 1
            DrawDoor(c, 130, 470, C(240, 236, 228), C(168, 124, 88), C(186, 142, 104));
            // Door 2
            DrawDoor(c, 730, 460, C(240, 236, 228), C(158, 128, 100), C(178, 148, 118));

            // Wall lamp
            c.BlendRect(504, 408, 534, 434, C(255, 236, 170, 50));
            c.Ellipse(504, 408, 56f, 34f, C(255, 236, 170, 46), true);
            c.Rect(501, 432, 505, 512, C(80, 88, 100));
            c.Rect(470, 420, 536, 434, C(244, 208, 120));
            c.Rect(454, 434, 552, 442, C(220, 180, 96));
            c.Circle(503, 412, 8f, C(255, 242, 190));

            // Console table with vase and frame
            c.Rect(376, 254, 616, 268, C(140, 104, 74));
            c.Rect(376, 268, 616, 272, C(166, 128, 94));
            c.Rect(386, BgHorizon, 400, 256, C(114, 84, 58));
            c.Rect(594, BgHorizon, 608, 256, C(114, 84, 58));
            c.Ellipse(500, 292, 16f, 24f, C(150, 170, 190));
            c.Rect(492, 312, 508, 322, C(126, 146, 168));
            c.Circle(492, 330, 8f, C(236, 150, 140));
            c.Circle(510, 336, 8f, C(240, 186, 120));
            c.Circle(500, 346, 7f, C(214, 140, 170));
            c.Rect(448, 348, 552, 440, C(150, 112, 78));
            c.Rect(459, 359, 541, 429, C(226, 204, 176));
            c.Circle(500, 394, 20f, C(190, 166, 140));
            c.Circle(494, 400, 4f, C(128, 104, 84));
            c.Circle(506, 400, 4f, C(128, 104, 84));
            c.Circle(500, 388, 4f, C(128, 104, 84));
            c.Ellipse(500, 380, 8f, 6f, C(128, 104, 84));
        }

        private static void DrawDoor(PixelCanvas c, int x0, int topY, Color32 frame, Color32 slab, Color32 panel)
        {
            c.Rect(x0, BgHorizon, x0 + 170, topY, frame);
            c.Rect(x0 + 14, BgHorizon, x0 + 156, topY - 14, slab);
            c.RectOutline(x0 + 30, topY - 120, x0 + 140, topY - 30, 5, panel);
            c.RectOutline(x0 + 30, BgHorizon + 44, x0 + 140, topY - 150, 5, panel);
            c.Circle(x0 + 140, 304, 7f, C(232, 190, 80));
            c.Circle(x0 + 140, 304, 3f, C(176, 128, 44));
        }

        private static void DrawKitchen(PixelCanvas c)
        {
            DrawStripedWall(c, C(230, 226, 202), C(222, 218, 194));

            // Backsplash tiles
            for (int y = 312; y < 576; y += 44)
                c.Rect(0, y, c.Width - 1, y + 1, C(212, 208, 182));
            for (int x = 0; x < c.Width; x += 48)
                c.Rect(x, 312, x + 1, 575, C(212, 208, 182));

            // Baseboard strip behind lower cabinets is hidden; add floor trim
            c.Rect(0, BgHorizon, c.Width - 1, BgHorizon + 18, C(190, 180, 154));

            // Lower cabinets
            c.Rect(36, BgHorizon, 624, 300, C(110, 150, 150));
            c.Rect(36, BgHorizon, 624, BgHorizon + 10, C(88, 122, 122));
            for (int i = 0; i < 4; i++)
            {
                int dx0 = 56 + i * 142;
                c.RectOutline(dx0, BgHorizon + 26, dx0 + 122, 280, 4, C(90, 128, 128));
                c.Circle(dx0 + 108, 262, 5f, C(232, 190, 80));
            }
            // Countertop
            c.Rect(24, 300, 636, 318, C(228, 218, 200));
            c.Rect(24, 300, 636, 304, C(194, 182, 160));
            c.Rect(24, 316, 636, 318, C(246, 238, 224));

            // Jar + kettle on the counter
            c.Rect(360, 318, 398, 362, C(240, 222, 172));
            c.Rect(356, 358, 402, 368, C(150, 110, 70));
            c.Rect(420, 318, 462, 356, C(206, 128, 104));
            c.Rect(430, 356, 452, 364, C(176, 102, 82));
            c.Rect(458, 332, 474, 340, C(176, 102, 82));

            // Upper cabinets
            c.Rect(36, 402, 300, 544, C(120, 160, 158));
            c.RectOutline(50, 414, 162, 532, 4, C(96, 134, 134));
            c.RectOutline(174, 414, 286, 532, 4, C(96, 134, 134));
            c.Circle(150, 424, 5f, C(232, 190, 80));
            c.Circle(186, 424, 5f, C(232, 190, 80));

            // Window
            DrawWindow(c, 660, 340, 856, 524, C(246, 242, 232), false);

            // Fridge
            c.Rect(880, BgHorizon, 1002, 502, C(212, 218, 222));
            c.Rect(986, BgHorizon, 1002, 502, C(190, 198, 204));
            c.Rect(880, 340, 986, 346, C(176, 184, 190));
            c.Rect(892, 360, 899, 430, C(150, 158, 166));
            c.Rect(892, 236, 899, 300, C(150, 158, 166));
            c.Rect(928, 444, 942, 458, C(214, 120, 110));
            c.Rect(950, 456, 962, 468, C(236, 204, 110));
            c.Rect(966, 432, 978, 444, C(120, 160, 214));

            // Hanging lamp
            c.Ellipse(518, 472, 60f, 32f, C(255, 236, 170, 44), true);
            c.Rect(516, 502, 520, 575, C(80, 88, 100));
            c.Rect(480, 476, 556, 490, C(236, 170, 110));
            c.Rect(494, 490, 542, 500, C(214, 148, 92));
            c.Circle(518, 470, 8f, C(255, 240, 186));
        }

        // =====================================================================================
        // Plate / gate / cheese / checkpoint / hazard / exit door
        // =====================================================================================

        private static void DrawPlate(PixelCanvas c, bool pressed)
        {
            var dark = C(108, 114, 126);
            var mid = C(150, 158, 172);
            var light = C(198, 206, 218);
            if (!pressed)
            {
                c.Rect(2, 0, 61, 6, dark);
                c.Rect(0, 6, 63, 12, mid);
                c.Rect(0, 11, 63, 12, light);
                c.Rect(2, 7, 61, 8, C(128, 136, 150));
            }
            else
            {
                c.Rect(2, 0, 61, 2, dark);
                c.Rect(0, 3, 63, 7, mid);
                c.Rect(0, 6, 63, 7, light);
                c.Rect(8, 8, 55, 10, C(250, 212, 88));
                c.Rect(14, 11, 49, 12, C(255, 232, 140));
            }
        }

        private static void DrawGate(PixelCanvas c)
        {
            var wood = C(176, 126, 72);
            var seam = C(136, 94, 52);
            var frame = C(122, 84, 46);
            var frameLight = C(152, 108, 64);
            var metal = C(122, 128, 142);
            var metalLight = C(176, 182, 196);
            var metalDark = C(92, 98, 112);

            c.Rect(0, 0, 63, 191, wood);
            // Plank seams
            c.Rect(20, 10, 21, 181, seam);
            c.Rect(42, 10, 43, 181, seam);
            // Wood grain
            for (int i = 0; i < 26; i++)
            {
                int x = 6 + (i * 13 + 3) % 32;
                int y = 14 + (i * 29 + 7) % 150;
                if (x > 18 && x < 23) x += 6;
                if (x > 40 && x < 45) x += 4;
                if (x > 56) x = 56;
                c.Rect(x, y, x + 4 + i % 5, y, C(162, 114, 64));
            }
            // Frame caps
            c.Rect(0, 0, 63, 9, frame);
            c.Rect(0, 8, 63, 9, frameLight);
            c.Rect(0, 182, 63, 191, frame);
            c.Rect(0, 190, 63, 191, frameLight);
            c.Rect(0, 10, 5, 181, frame);
            c.Rect(4, 10, 5, 181, frameLight);
            c.Rect(58, 10, 63, 181, frame);

            // Metal bands
            for (int b = 0; b < 2; b++)
            {
                int y0 = b == 0 ? 50 : 126;
                c.Rect(0, y0, 63, y0 + 14, metal);
                c.Rect(0, y0 + 12, 63, y0 + 14, metalLight);
                c.Rect(0, y0, 63, y0 + 1, metalDark);
                for (int k = 0; k < 3; k++)
                {
                    float cx = 14 + k * 18;
                    c.Circle(cx, y0 + 7, 2.6f, metalDark);
                    c.Circle(cx, y0 + 7, 1.6f, metalLight);
                }
            }
            // Lock plate with keyhole
            c.Rect(22, 84, 42, 112, metalDark);
            c.Rect(24, 86, 40, 110, metal);
            c.Rect(24, 108, 40, 110, metalLight);
            c.Circle(32, 101, 4.5f, C(66, 58, 50));
            c.Rect(30, 90, 34, 99, C(66, 58, 50));
        }

        private static void DrawWeightCheese(PixelCanvas c)
        {
            var rind = C(196, 148, 52);
            var cheese = C(250, 206, 92);
            var cheeseShade = C(230, 180, 68);
            var cheeseLight = C(255, 232, 140);
            var hole = C(206, 152, 56);

            c.Circle(32, 32, 28f, rind);
            c.Circle(32, 33, 26f, cheese);
            // Bottom-right shading crescent
            c.Circle(34, 29, 24f, cheeseShade);
            c.Circle(31, 34, 23f, cheese);
            // Highlight
            c.Ellipse(23, 44, 8f, 4.5f, cheeseLight);
            // Holes
            c.Circle(22, 26, 5f, hole);
            c.Circle(43, 36, 6f, hole);
            c.Circle(30, 15, 4f, hole);
            c.Circle(47, 17, 3f, hole);
            c.Circle(14, 38, 3f, hole);
            c.Circle(24, 27, 2f, cheeseShade);
            c.Circle(45, 38, 2.4f, cheeseShade);
        }

        private static void DrawCheckpoint(PixelCanvas c, bool lit)
        {
            var pole = C(150, 116, 82);
            var poleLight = C(182, 148, 110);
            var poleShade = C(116, 88, 60);
            var baseCol = C(112, 84, 60);
            var flag = lit ? C(86, 216, 152) : C(124, 138, 158);
            var flagShade = lit ? C(64, 186, 126) : C(106, 120, 140);

            // Glow when lit
            if (lit)
                c.Ellipse(46, 70, 26f, 24f, C(140, 255, 190, 44), true);

            // Base
            c.Rect(20, 0, 40, 8, baseCol);
            c.Rect(20, 7, 40, 8, C(142, 110, 80));
            // Pole
            c.Rect(27, 8, 33, 88, pole);
            c.Rect(27, 8, 28, 88, poleLight);
            c.Rect(32, 8, 33, 88, poleShade);
            // Cap
            c.Circle(30, 90, 5f, C(226, 184, 84));
            c.Circle(29, 91, 2f, C(252, 226, 140));

            // Swallow-tail flag
            for (int y = 58; y <= 83; y++)
            {
                int cut = Mathf.Max(0, 9 - Mathf.Abs(y - 70));
                c.Rect(34, y, 59 - cut, y, flag);
            }
            for (int y = 58; y <= 61; y++)
            {
                int cut = Mathf.Max(0, 9 - Mathf.Abs(y - 70));
                c.Rect(34, y, 59 - cut, y, flagShade);
            }
            if (lit)
            {
                var white = C(250, 252, 250);
                c.Line(40, 71, 45, 64, white, 2);
                c.Line(45, 64, 54, 78, white, 2);
            }
            else
            {
                c.Line(43, 63, 51, 77, flagShade, 1);
                c.Line(51, 63, 43, 77, flagShade, 1);
            }
        }

        private static void DrawHazardStrip(PixelCanvas c)
        {
            var wood = C(124, 86, 54);
            var woodLight = C(152, 110, 72);
            var woodDark = C(96, 64, 40);
            var metal = C(140, 146, 160);
            var metalLight = C(186, 192, 206);
            var metalDark = C(104, 110, 124);
            var spike = C(218, 224, 236);
            var spikeLight = C(244, 248, 252);

            c.Rect(0, 0, 63, 13, wood);
            c.Rect(0, 12, 63, 13, woodLight);
            c.Rect(0, 0, 63, 1, woodDark);
            // Metal bar
            c.Rect(0, 14, 63, 19, metal);
            c.Rect(0, 18, 63, 19, metalLight);
            c.Rect(0, 14, 63, 14, metalDark);
            // Springs
            for (int k = 0; k < 2; k++)
            {
                float cx = 16 + k * 32;
                c.Circle(cx, 12, 7f, metalDark);
                c.Circle(cx, 12, 5.2f, metal);
                c.Circle(cx, 12, 2.2f, metalDark);
            }
            // Spikes (4 per tile, tile-safe)
            for (int k = 0; k < 4; k++)
            {
                int cx = k * 16 + 8;
                for (int j = 0; j < 14; j++)
                {
                    int y = 18 + j;
                    int half = Mathf.RoundToInt(6f * (1f - j / 13f));
                    c.Rect(cx - half, y, cx + half, y, spike);
                    c.Set(cx - half, y, spikeLight);
                    if (j < 2) c.Rect(cx - half, y, cx + half, y, metalDark);
                }
            }
        }

        private static void DrawExitDoor(PixelCanvas c, bool open)
        {
            var frame = C(134, 94, 60);
            var frameLight = C(164, 120, 80);
            var frameDark = C(104, 72, 46);
            var lintel = C(150, 108, 70);

            // Outer frame
            c.Rect(0, 0, 127, 191, frame);
            c.Rect(0, 189, 127, 191, frameLight);
            c.Rect(0, 0, 2, 191, frameLight);
            c.Rect(125, 0, 127, 191, frameDark);
            c.Rect(0, 0, 127, 2, frameDark);

            // Opening
            int ox0 = 16, ox1 = 111, oy0 = 2, oy1 = 158;
            if (!open)
            {
                c.Rect(ox0, oy0, ox1, oy1, C(64, 92, 122));
                for (int y = oy0 + 18; y < oy1; y += 18)
                    c.Rect(ox0, y, ox1, y + 1, C(50, 76, 104));
                c.Rect(ox0, oy0, ox0 + 3, oy1, C(50, 76, 104));
                c.Rect(ox1 - 3, oy0, ox1, oy1, C(50, 76, 104));
                // Top flap hinge band
                c.Rect(ox0, oy1 - 16, ox1, oy1, C(52, 78, 106));
                // Knob
                c.Circle(64, 118, 10f, C(170, 126, 44));
                c.Circle(64, 118, 8f, C(226, 184, 84));
                c.Circle(62, 121, 3f, C(252, 226, 140));
            }
            else
            {
                c.Rect(ox0, oy0, ox1, oy1, C(26, 30, 44));
                // Warm light pouring through the open doorway
                int inner0 = ox0 + 12, inner1 = ox1 - 12;
                for (int y = 6; y <= oy1; y++)
                {
                    float t = Mathf.Clamp01((y - 6) / (float)(oy1 - 6));
                    float k = Mathf.Pow(t, 0.65f);
                    var col = Color.Lerp(new Color32(255, 234, 158, 255), new Color32(58, 52, 62, 255), k);
                    c.Rect(inner0, y, inner1, y, col);
                }
                // brighter core
                c.Rect(inner0 + 14, 6, inner1 - 14, oy1 - 40, C(255, 244, 196, 200));
                for (int y = 6; y <= oy1 - 40; y++)
                {
                    float t = Mathf.Clamp01((y - 6) / (float)(oy1 - 46));
                    var col = Color.Lerp(new Color32(255, 244, 196, 255), new Color32(226, 190, 130, 255), Mathf.Pow(t, 0.8f));
                    c.Rect(inner0 + 14, y, inner1 - 14, y, col);
                }
                // Light spill on the threshold
                c.Rect(ox0, oy0, ox1, oy0 + 5, C(255, 236, 164));
                // Lifted flap at the top of the opening
                c.Rect(ox0, oy1 - 18, ox1, oy1, C(84, 116, 152));
                c.Rect(ox0, oy1 - 18, ox1, oy1 - 16, C(122, 154, 190));
            }

            // Lintel
            c.Rect(6, 158, 121, 174, lintel);
            c.Rect(6, 171, 121, 174, C(180, 136, 92));
            c.Rect(6, 158, 121, 160, frameDark);
            // Paw print on lintel
            var paw = C(250, 224, 176);
            c.Ellipse(40, 165, 6f, 4.5f, paw);
            c.Circle(31, 172, 2.2f, paw);
            c.Circle(37, 174, 2.2f, paw);
            c.Circle(44, 174, 2.2f, paw);
            c.Circle(50, 172, 2.2f, paw);

            // Indicator lamp
            c.Circle(102, 182, 8f, C(44, 44, 52));
            c.Circle(102, 182, 6f, open ? C(110, 232, 130) : C(224, 84, 72));
            c.Circle(100, 184, 2f, open ? C(200, 255, 214) : C(255, 180, 164));
        }

        private static void DrawIconSeed(PixelCanvas c)
        {
            c.Ellipse(16, 15, 9f, 12f, C(74, 48, 30));
            c.Ellipse(16, 16, 8f, 11f, C(120, 82, 50));
            c.Ellipse(15, 16, 2.5f, 8f, C(186, 144, 96));
            c.Ellipse(16, 25, 3f, 2.5f, C(238, 224, 190));
            DrawSparkle(c, 26, 7, C(255, 244, 200));
        }

        private static void DrawIconKey(PixelCanvas c)
        {
            var dark = C(174, 126, 40);
            var brass = C(238, 192, 74);
            var light = C(255, 236, 150);

            c.Rect(22, 11, 25, 15, dark);
            c.Rect(22, 12, 24, 15, brass);
            c.Rect(26, 10, 29, 15, dark);
            c.Rect(26, 11, 28, 15, brass);
            c.Rect(13, 14, 29, 19, dark);
            c.Rect(14, 15, 28, 18, brass);
            c.Circle(8, 16, 7.2f, dark);
            c.Circle(8, 16, 6f, brass);
            c.EraseCircle(8, 16, 3f);
            c.Set(18, 18, light); c.Set(19, 18, light); c.Set(23, 18, light);
        }

        // =====================================================================================
        // UI sprites (white, tinted by Image.color; anti-aliased)
        // =====================================================================================

        private static void GenerateUiSprites()
        {
            Directory.CreateDirectory(PlaceholderDir);

            // 9-slice rounded panel: 64x64, 14 px corner radius, sliced border 20.
            {
                var canvas = new PixelCanvas(64, 64);
                DrawRoundedRectAA(canvas, 0, 0, 63, 63, 14f);
                SaveSprite(canvas, UiPath(UiPanel), 100, false, true, new Vector4(20, 20, 20, 20), FilterMode.Bilinear, false);
            }
            // Filled circle 128x128
            {
                var canvas = new PixelCanvas(128, 128);
                DrawDiscAA(canvas, 64f, 64f, 60f, 1f);
                SaveSprite(canvas, UiPath(UiCircle), 100, false, true, Vector4.zero, FilterMode.Bilinear, false);
            }
            // Ring 128x128
            {
                var canvas = new PixelCanvas(128, 128);
                DrawDiscAA(canvas, 64f, 64f, 60f, 1f);
                DrawDiscAA(canvas, 64f, 64f, 53f, -1f);
                SaveSprite(canvas, UiPath(UiRing), 100, false, true, Vector4.zero, FilterMode.Bilinear, false);
            }
            // Joystick knob 96x96
            {
                var canvas = new PixelCanvas(96, 96);
                DrawDiscAA(canvas, 48f, 48f, 44f, 1f);
                SaveSprite(canvas, UiPath(UiKnob), 100, false, true, Vector4.zero, FilterMode.Bilinear, false);
            }
        }

        private static void DrawDiscAA(PixelCanvas c, float cx, float cy, float r, float sign)
        {
            int minX = Mathf.FloorToInt(cx - r - 1), maxX = Mathf.CeilToInt(cx + r + 1);
            int minY = Mathf.FloorToInt(cy - r - 1), maxY = Mathf.CeilToInt(cy + r + 1);
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    float cov = Mathf.Clamp01(r - d + 0.5f) * sign;
                    if (cov > 0f) c.Blend(x, y, new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(cov) * 255f)));
                }
            }
        }

        private static void DrawRoundedRectAA(PixelCanvas c, int x0, int y0, int x1, int y1, float radius)
        {
            float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
            float hx = (x1 - x0 + 1) * 0.5f, hy = (y1 - y0 + 1) * 0.5f;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float px = Mathf.Abs(x - cx) + 0.5f - (hx - radius);
                    float py = Mathf.Abs(y - cy) + 0.5f - (hy - radius);
                    float qx = Mathf.Max(px, 0f), qy = Mathf.Max(py, 0f);
                    float dist = Mathf.Sqrt(qx * qx + qy * qy) + Mathf.Min(Mathf.Max(px, py), 0f) - radius;
                    float cov = Mathf.Clamp01(0.5f - dist);
                    if (cov > 0f) c.Blend(x, y, new Color32(255, 255, 255, (byte)Mathf.RoundToInt(cov * 255f)));
                }
            }
        }
    }
}
