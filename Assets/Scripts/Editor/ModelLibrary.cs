using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HamsterEscape.EditorTools
{
    /// <summary>
    /// Access layer for the user-supplied low-poly FBX models under Assets/_Project/Art.
    /// Creates URP-2D-renderer-compatible materials (Assets/Art/Models/Materials/MAT_*.mat, shader
    /// "HamsterEscape/Model2D"), remaps each FBX's imported materials to those shared materials by
    /// material name, and instantiates FBX prefabs for the scene builder.
    /// </summary>
    public static class ModelLibrary
    {
        public const string Hamster = "SM_Hamster_Pip";
        public const string BoxSingleRectangle = "SM_CardboardBox_SingleRectangle";
        public const string BoxSingle = "SM_CardboardBox_Single";
        public const string BoxOpen = "SM_CardboardBox_Open";
        public const string BoxStackA = "SM_CardboardBox_Stack_A";
        public const string BoxStackB = "SM_CardboardBox_Stack_B";
        public const string Carrot = "SM_Carrot";
        public const string Cucumber = "SM_Cucumber";
        public const string Grapes = "SM_Grapes";
        public const string HaySheaf = "SM_Hay_Sheaf";

        public const string MaterialDir = "Assets/Art/Models/Materials";
        public const string ShaderAssetPath = "Assets/Shaders/HamsterModel2D.shader";
        public const string ShaderName = "HamsterEscape/Model2D";

        private const string HamsterDir = "Assets/_Project/Art/Characters/Hamster/Models/";
        private const string CardboardDir = "Assets/_Project/Art/Environment/Cardboard/Models/";
        private const string PropsDir = "Assets/_Project/Art/Environment/Props/Models/";
        private const string HamsterTexturePath = "Assets/_Project/Art/Characters/Hamster/Textures/TEX_Hamster_Pip.png";

        public static readonly string[] AllModelKeys =
        {
            Hamster, BoxSingleRectangle, BoxSingle, BoxOpen, BoxStackA, BoxStackB, Carrot, Cucumber, Grapes, HaySheaf
        };

        /// <summary>Materials used by each model (names from the Blender export; see Tools/ModelPipeline/model_report.json).</summary>
        private static readonly Dictionary<string, string[]> ModelMaterials = new Dictionary<string, string[]>
        {
            { Hamster, new[] { "MAT_Hamster_Pip" } },
            { Carrot, new[] { "MAT_Carrot_Leaf", "MAT_Carrot_Root" } },
            { Cucumber, new[] { "MAT_Cucumber_Skin", "MAT_Cucumber_Flesh", "MAT_Cucumber_Seeds" } },
            { Grapes, new[] { "MAT_Grapes_Skin", "MAT_Grapes_Stem" } },
            { HaySheaf, new[] { "MAT_Hay" } },
            { BoxSingleRectangle, new[] { "MAT_Cardboard", "MAT_Cardboard_Tape" } },
            { BoxSingle, new[] { "MAT_Cardboard", "MAT_Cardboard_Tape" } },
            { BoxStackA, new[] { "MAT_Cardboard", "MAT_Cardboard_Tape" } },
            { BoxStackB, new[] { "MAT_Cardboard", "MAT_Cardboard_Tape" } },
            { BoxOpen, new[] { "MAT_Cardboard", "MAT_Cardboard_Inside" } },
        };

        private sealed class MaterialSpec
        {
            public string Name;
            public Color BaseColor; // linear (Blender Principled base colours)
            public string TexturePath;
            public float ShadeContrast;
            public Color? ShadeColor;

            public MaterialSpec(string name, float r, float g, float b, float contrast = 1.2f, string texturePath = null)
            {
                Name = name;
                BaseColor = new Color(r, g, b, 1f);
                TexturePath = texturePath;
                ShadeContrast = contrast;
            }
        }

        // Linear base colours measured from the supplied models (identical to the Blender MAT_* values).
        // Slight contrast bumps keep the flat-shaded facets readable in the side-on diorama view.
        private static readonly MaterialSpec[] MaterialSpecs =
        {
            new MaterialSpec("MAT_Hamster_Pip", 1f, 1f, 1f, 1.12f, HamsterTexturePath),
            new MaterialSpec("MAT_Cardboard", 0.46f, 0.229f, 0.094f, 1.25f),
            new MaterialSpec("MAT_Cardboard_Tape", 0.50f, 0.452f, 0.335f, 1.15f),
            new MaterialSpec("MAT_Cardboard_Inside", 0.30f, 0.14f, 0.055f, 1.3f),
            new MaterialSpec("MAT_Hay", 0.62f, 0.452f, 0.139f, 1.35f),
            new MaterialSpec("MAT_Carrot_Leaf", 0.105f, 0.46f, 0.03f, 1.3f),
            new MaterialSpec("MAT_Carrot_Root", 0.90f, 0.19f, 0.035f, 1.3f),
            new MaterialSpec("MAT_Cucumber_Skin", 0.07f, 0.30f, 0.13f, 1.3f),
            new MaterialSpec("MAT_Cucumber_Flesh", 0.60f, 0.80f, 0.34f, 1.15f),
            new MaterialSpec("MAT_Cucumber_Seeds", 0.95f, 0.93f, 0.80f, 1.1f),
            new MaterialSpec("MAT_Grapes_Skin", 0.36f, 0.045f, 0.46f, 1.3f),
            new MaterialSpec("MAT_Grapes_Stem", 0.22f, 0.11f, 0.07f, 1.25f),
        };

        public static string PathFor(string key)
        {
            switch (key)
            {
                case Hamster: return HamsterDir + Hamster + ".fbx";
                case BoxSingleRectangle:
                case BoxSingle:
                case BoxOpen:
                case BoxStackA:
                case BoxStackB: return CardboardDir + key + ".fbx";
                default: return PropsDir + key + ".fbx";
            }
        }

        public static bool Exists(string key)
        {
            return File.Exists(PathFor(key));
        }

        // =====================================================================================
        // Materials
        // =====================================================================================

        public static Shader FindModelShader()
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
                shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderAssetPath);
            return shader;
        }

        private static void ConfigurePaletteTextureImporter(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 256;
            importer.alphaIsTransparency = false;
            importer.isReadable = false;
            importer.SaveAndReimport();
        }

        /// <summary>Creates/updates every MAT_* material asset with the Model2D shader.</summary>
        public static Dictionary<string, Material> EnsureMaterials()
        {
            var result = new Dictionary<string, Material>(StringComparer.Ordinal);
            Shader shader = FindModelShader();
            if (shader == null)
            {
                Debug.LogError("[ModelLibrary] Shader '" + ShaderName + "' not found (expected at " + ShaderAssetPath + ").");
                return result;
            }

            Directory.CreateDirectory(MaterialDir);
            ConfigurePaletteTextureImporter(HamsterTexturePath);

            foreach (var spec in MaterialSpecs)
            {
                string path = MaterialDir + "/" + spec.Name + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader) { name = spec.Name };
                    AssetDatabase.CreateAsset(material, path);
                }
                if (material.shader != shader)
                    material.shader = shader;

                material.SetColor("_BaseColor", spec.BaseColor);
                material.SetColor("_Tint", Color.white);
                material.SetFloat("_ShadeContrast", spec.ShadeContrast);
                material.SetFloat("_ShadeBias", 0f);
                material.SetVector("_LightDir", new Vector4(-0.28f, 0.56f, -0.78f, 0f));
                material.SetColor("_ShadeColor", new Color(0.56f, 0.52f, 0.68f, 1f));
                if (!string.IsNullOrEmpty(spec.TexturePath))
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(spec.TexturePath);
                    if (tex == null) Debug.LogWarning("[ModelLibrary] Missing texture " + spec.TexturePath);
                    material.SetTexture("_BaseMap", tex);
                    material.SetTextureScale("_BaseMap", Vector2.one);
                    material.SetTextureOffset("_BaseMap", Vector2.zero);
                }
                else
                {
                    material.SetTexture("_BaseMap", null);
                }
                material.renderQueue = -1;
                material.enableInstancing = false;
                EditorUtility.SetDirty(material);
                result[spec.Name] = material;
            }

            AssetDatabase.SaveAssets();
            return result;
        }

        // =====================================================================================
        // FBX import settings + material remap
        // =====================================================================================

        /// <summary>Configures importer settings and remaps embedded materials to the shared MAT_* assets.</summary>
        public static void ConfigureModelImporters(Dictionary<string, Material> materials)
        {
            foreach (string key in AllModelKeys)
            {
                string path = PathFor(key);
                if (!File.Exists(path)) continue;
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    importer = AssetImporter.GetAtPath(path) as ModelImporter;
                }
                if (importer == null)
                {
                    Debug.LogWarning("[ModelLibrary] No ModelImporter for " + path);
                    continue;
                }

                bool changed = false;
                if (importer.importAnimation) { importer.importAnimation = false; changed = true; }
                if (importer.animationType != ModelImporterAnimationType.None) { importer.animationType = ModelImporterAnimationType.None; changed = true; }
                if (importer.importCameras) { importer.importCameras = false; changed = true; }
                if (importer.importLights) { importer.importLights = false; changed = true; }
                if (importer.importBlendShapes) { importer.importBlendShapes = false; changed = true; }
                if (importer.importNormals != ModelImporterNormals.Import) { importer.importNormals = ModelImporterNormals.Import; changed = true; }
                if (importer.importTangents != ModelImporterTangents.None) { importer.importTangents = ModelImporterTangents.None; changed = true; }
                if (importer.meshCompression != ModelImporterMeshCompression.Off) { importer.meshCompression = ModelImporterMeshCompression.Off; changed = true; }
                if (importer.isReadable) { importer.isReadable = false; changed = true; }
                if (importer.generateSecondaryUV) { importer.generateSecondaryUV = false; changed = true; }

                if (ModelMaterials.TryGetValue(key, out string[] names))
                {
                    var map = importer.GetExternalObjectMap();
                    foreach (string matName in names)
                    {
                        if (!materials.TryGetValue(matName, out Material mat) || mat == null) continue;
                        var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), matName);
                        if (map.TryGetValue(id, out UnityEngine.Object current) && current == mat) continue;
                        importer.AddRemap(id, mat);
                        changed = true;
                    }
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                    Debug.Log("[ModelLibrary] Updated import settings / material remap for " + key);
                }
            }
        }

        /// <summary>One-shot preparation: materials first, then importer remaps. Returns material lookup.</summary>
        public static Dictionary<string, Material> PrepareAll()
        {
            var materials = EnsureMaterials();
            ConfigureModelImporters(materials);
            return materials;
        }

        // =====================================================================================
        // Instantiation
        // =====================================================================================

        /// <summary>
        /// Instantiates the FBX prefab under parent (local zero/identity) with shared materials applied
        /// by material name and non-visual components stripped. Returns null when the model is missing.
        /// </summary>
        public static GameObject InstantiateModel(string key, Transform parent, Dictionary<string, Material> materials)
        {
            string path = PathFor(key);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogWarning("[ModelLibrary] Model not found: " + path);
                return null;
            }

            var instance = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (instance == null)
            {
                instance = UnityEngine.Object.Instantiate(prefab, parent);
                instance.name = prefab.name;
            }
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            // Strip anything that is not geometry/transform (cameras, lights, animators, rigidbodies, colliders...).
            foreach (var component in instance.GetComponentsInChildren<Component>(true))
            {
                if (component == null) continue;
                if (component is Transform || component is MeshFilter || component is MeshRenderer) continue;
                UnityEngine.Object.DestroyImmediate(component);
            }

            foreach (var filter in instance.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                    Debug.LogWarning("[ModelLibrary] " + key + " has a MeshFilter without a mesh on '" + filter.name + "'.");
            }

            foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] sources = renderer.sharedMaterials;
                var resolved = new Material[sources.Length];
                for (int i = 0; i < sources.Length; i++)
                {
                    string matName = sources[i] != null ? sources[i].name : null;
                    if (matName != null && materials != null && materials.TryGetValue(matName, out Material mapped))
                        resolved[i] = mapped;
                    else
                    {
                        resolved[i] = sources[i];
                        Debug.LogWarning("[ModelLibrary] " + key + ": material '" + matName + "' on '" + renderer.name +
                                         "' has no MAT_* mapping; it may render pink under URP 2D.");
                    }
                }
                renderer.sharedMaterials = resolved;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.allowOcclusionWhenDynamic = false;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                renderer.scaleInLightmap = 0f;
            }

            return instance;
        }

        /// <summary>Combined world-space bounds of every renderer under root (valid right after instantiation at identity).</summary>
        public static Bounds MeasureBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            bool has = false;
            Bounds result = new Bounds(root.transform.position, Vector3.zero);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                if (!has) { result = renderers[i].bounds; has = true; }
                else result.Encapsulate(renderers[i].bounds);
            }
            return result;
        }

        public static void SetSorting(GameObject root, int sortingOrder, int layer)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sortingOrder = sortingOrder;
                renderer.sortingLayerName = "Default";
                renderer.gameObject.layer = layer;
            }
        }

        // =====================================================================================
        // Diagnostics
        // =====================================================================================

        [MenuItem("Hamster Escape/Diagnostics/Probe Models")]
        public static void ProbeFromMenu() => Probe();

        public static void ProbeFromCommandLine() => Probe();

        /// <summary>Batch-mode friendly probe: material/shader state + each FBX's hierarchy, bounds and materials.</summary>
        public static void Probe()
        {
            var sb = new StringBuilder();
            sb.AppendLine("[ModelProbe] ===== Hamster Escape model probe =====");
            Shader shader = FindModelShader();
            sb.AppendLine("[ModelProbe] Shader: " + (shader != null ? shader.name + " (supported=" + shader.isSupported + ")" : "NOT FOUND"));

            var materials = PrepareAll();
            sb.AppendLine("[ModelProbe] Materials: " + string.Join(", ", materials.Keys));

            foreach (string key in AllModelKeys)
            {
                string path = PathFor(key);
                if (!File.Exists(path))
                {
                    sb.AppendLine("[ModelProbe] MISSING " + key + " at " + path);
                    continue;
                }
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    sb.AppendLine("[ModelProbe] FAILED TO LOAD " + key);
                    continue;
                }

                var temp = new GameObject("__probe");
                var inst = InstantiateModel(key, temp.transform, materials);
                if (inst == null) { sb.AppendLine("[ModelProbe] instantiate failed " + key); UnityEngine.Object.DestroyImmediate(temp); continue; }

                Bounds b = MeasureBounds(inst);
                sb.AppendLine(string.Format(
                    "[ModelProbe] {0}: rootRot={1} rootScale={2} boundsSize=({3:F3}, {4:F3}, {5:F3}) boundsMin=({6:F3}, {7:F3}, {8:F3}) boundsMax=({9:F3}, {10:F3}, {11:F3})",
                    key, inst.transform.localEulerAngles.ToString("F1"), inst.transform.localScale.ToString("F2"),
                    b.size.x, b.size.y, b.size.z, b.min.x, b.min.y, b.min.z, b.max.x, b.max.y, b.max.z));

                foreach (var t in inst.GetComponentsInChildren<Transform>(true))
                {
                    var mf = t.GetComponent<MeshFilter>();
                    var mr = t.GetComponent<MeshRenderer>();
                    string mats = mr != null
                        ? string.Join("|", Array.ConvertAll(mr.sharedMaterials, m => m != null ? m.name + "@" + m.shader.name : "<null>"))
                        : "-";
                    int verts = mf != null && mf.sharedMesh != null ? mf.sharedMesh.vertexCount : 0;
                    sb.AppendLine(string.Format("    node '{0}' localPos={1} localRot={2} localScale={3} verts={4} mats={5}",
                        t.name, t.localPosition.ToString("F3"), t.localEulerAngles.ToString("F1"), t.localScale.ToString("F3"), verts, mats));
                }
                UnityEngine.Object.DestroyImmediate(temp);
            }

            // Asset-level sub-asset listing for the hamster FBX (materials/textures baked in the file).
            foreach (string key in new[] { Hamster, BoxSingle })
            {
                var subs = AssetDatabase.LoadAllAssetsAtPath(PathFor(key));
                var names = new List<string>();
                foreach (var o in subs) if (o != null) names.Add(o.GetType().Name + ":" + o.name);
                sb.AppendLine("[ModelProbe] subassets " + key + " -> " + string.Join(", ", names));
            }

            sb.AppendLine("[ModelProbe] ===== end probe =====");
            Debug.Log(sb.ToString());
        }
    }
}
