using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace HamsterEscape.EditorTools
{
    /// <summary>
    /// Applies user-supplied art and audio to GameAssetLibrary. Drop files in
    /// Assets/Art/Supplied (PNG, named &lt;key&gt;.png or &lt;key&gt;_00.png, &lt;key&gt;_01.png, ...)
    /// and Assets/Audio/Supplied (WAV/OGG/MP3, named &lt;sfx_key&gt;.ext), then run the sync command.
    /// Slots without supplied files keep their generated placeholders.
    /// </summary>
    public static class ContentSyncTool
    {
        public const string SuppliedArtDir = "Assets/Art/Supplied";
        public const string SuppliedAudioDir = "Assets/Audio/Supplied";
        public const string LibraryAssetPath = "Assets/Resources/GameAssetLibrary.asset";

        private static readonly string[] AudioExtensions = { ".wav", ".ogg", ".mp3", ".aiff", ".aif" };

        public class SyncReport
        {
            public readonly List<string> updatedSprites = new List<string>();
            public readonly List<string> updatedAudio = new List<string>();
            public readonly List<string> skipped = new List<string>();
            public readonly List<int> usedFrameFiles = new List<int>();

            public int TotalUpdated => updatedSprites.Count + updatedAudio.Count;

            public override string ToString()
            {
                var sb = new StringBuilder();
                sb.Append("[ContentSync] Sprites updated: ").Append(updatedSprites.Count);
                if (updatedSprites.Count > 0) sb.Append(" (").Append(string.Join(", ", updatedSprites)).Append(")");
                sb.Append("\n[ContentSync] Audio updated: ").Append(updatedAudio.Count);
                if (updatedAudio.Count > 0) sb.Append(" (").Append(string.Join(", ", updatedAudio)).Append(")");
                sb.Append("\n[ContentSync] Frame files consumed: ").Append(usedFrameFiles.Count);
                sb.Append("\n[ContentSync] Skipped files: ").Append(skipped.Count);
                for (int i = 0; i < skipped.Count; i++)
                    sb.Append("\n  - ").Append(skipped[i]);
                return sb.ToString();
            }
        }

        /// <summary>
        /// Pure filename parser: "hamster_run_02.png" -> key "hamster_run", frame 2;
        /// "cage_open.png" -> key "cage_open", frame -1 (single image slot).
        /// Returns false for non-PNG files.
        /// </summary>
        public static bool ParseSuppliedFileName(string fileName, out string key, out int frameIndex)
        {
            key = null;
            frameIndex = -1;
            if (string.IsNullOrEmpty(fileName)) return false;
            if (!string.Equals(Path.GetExtension(fileName), ".png", StringComparison.OrdinalIgnoreCase)) return false;

            string baseName = Path.GetFileNameWithoutExtension(fileName);
            Match match = Regex.Match(baseName, @"^(?<key>.+?)_(?<frame>\d+)$");
            if (match.Success && int.TryParse(match.Groups["frame"].Value, out int frame))
            {
                key = match.Groups["key"].Value;
                frameIndex = frame;
                return key.Length > 0;
            }
            key = baseName;
            frameIndex = -1;
            return !string.IsNullOrEmpty(key);
        }

        [MenuItem("Hamster Escape/Content/Sync Supplied Art & Audio")]
        public static void SyncMenu()
        {
            AssetDatabase.Refresh();
            SyncReport report = SyncAll();
            Debug.Log(report.ToString());
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "Hamster Escape - Content Sync",
                    $"Sprites updated: {report.updatedSprites.Count}\nAudio updated: {report.updatedAudio.Count}\nSkipped: {report.skipped.Count}\n\nSee Console for details.",
                    "OK");
            }
        }

        /// <summary>Re-imports supplied folders and applies any supplied assets to the library.</summary>
        public static SyncReport SyncAll()
        {
            var report = new SyncReport();
            var library = AssetDatabase.LoadAssetAtPath<GameAssetLibrary>(LibraryAssetPath);
            if (library == null)
            {
                report.skipped.Add("GameAssetLibrary.asset is missing at " + LibraryAssetPath);
                return report;
            }

            SyncSprites(library, report);
            SyncAudio(library, report);
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            return report;
        }

        private static void SyncSprites(GameAssetLibrary library, SyncReport report)
        {
            if (!Directory.Exists(SuppliedArtDir)) return;

            string[] files = Directory.GetFiles(SuppliedArtDir, "*.png", SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            var groups = new Dictionary<string, SortedDictionary<int, string>>(StringComparer.Ordinal);
            for (int i = 0; i < files.Length; i++)
            {
                string file = files[i];
                string unityPath = file.Replace('\\', '/');
                string fileName = Path.GetFileName(file);
                if (!ParseSuppliedFileName(fileName, out string key, out int frameIndex))
                {
                    report.skipped.Add(fileName + " (not a PNG)");
                    continue;
                }
                if (!PlaceholderArtGenerator.FrameCounts.ContainsKey(key))
                {
                    report.skipped.Add(fileName + " (unknown slot key '" + key + "')");
                    continue;
                }

                int index = frameIndex < 0 ? 0 : frameIndex;
                if (!groups.TryGetValue(key, out var frames))
                {
                    frames = new SortedDictionary<int, string>();
                    groups[key] = frames;
                }
                frames[index] = unityPath;
            }

            foreach (var pair in groups)
            {
                string key = pair.Key;
                var frames = pair.Value;
                bool repeat = key == AssetKeys.TilePlatform || key == AssetKeys.HazardStrip;

                var loaded = new List<Sprite>();
                foreach (var framePair in frames)
                {
                    string path = framePair.Value;
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null)
                    {
                        report.skipped.Add(Path.GetFileName(path) + " (no TextureImporter)");
                        continue;
                    }

                    // Point filtering is used across gameplay sprites so supplied art authored at 64 px/unit
                    // stays as crisp as the placeholders. Change the importer afterwards if you prefer soft art.
                    PlaceholderArtGenerator.ConfigureSpriteImporter(
                        importer,
                        PlaceholderArtGenerator.PixelsPerUnit,
                        repeat,
                        true,
                        Vector4.zero,
                        FilterMode.Point,
                        false);

                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sprite == null)
                    {
                        report.skipped.Add(Path.GetFileName(path) + " (not imported as a Sprite)");
                        continue;
                    }
                    loaded.Add(sprite);
                    report.usedFrameFiles.Add(1);
                }

                if (loaded.Count > 0)
                {
                    library.SetFrames(key, loaded.ToArray());
                    report.updatedSprites.Add(key);
                }
            }
        }

        private static void SyncAudio(GameAssetLibrary library, SyncReport report)
        {
            if (!Directory.Exists(SuppliedAudioDir)) return;

            var knownKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in AssetKeys.AllSfx)
                knownKeys.Add(AssetKeys.Sfx(id));

            string[] files = Directory.GetFiles(SuppliedAudioDir, "*.*", SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < files.Length; i++)
            {
                string file = files[i];
                string fileName = Path.GetFileName(file);
                string ext = Path.GetExtension(file);
                if (Array.FindIndex(AudioExtensions, e => string.Equals(e, ext, StringComparison.OrdinalIgnoreCase)) < 0)
                {
                    if (!fileName.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) && !fileName.StartsWith("README", StringComparison.OrdinalIgnoreCase))
                        report.skipped.Add(fileName + " (unsupported audio extension)");
                    continue;
                }

                string key = Path.GetFileNameWithoutExtension(file);
                if (!knownKeys.Contains(key))
                {
                    report.skipped.Add(fileName + " (unknown audio key '" + key + "')");
                    continue;
                }

                string unityPath = file.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(unityPath) as AudioImporter;
                if (importer != null)
                {
                    var settings = importer.defaultSampleSettings;
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }

                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(unityPath);
                if (clip == null)
                {
                    report.skipped.Add(fileName + " (could not load AudioClip)");
                    continue;
                }

                library.SetClip(key, clip);
                report.updatedAudio.Add(key);
            }
        }
    }
}
