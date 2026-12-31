using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Transparent mesh-shaped Fresnel/outline highlighter driven by Kittu/MeshHighlightURP.
    /// Clones lightweight HighlightShell child renderers sharing the exact source meshes so
    /// original materials are never mutated and toggling has zero GC allocations.
    /// </summary>
    public sealed class MeshHighlightFX : MonoBehaviour
    {
        private const string ShellPrefix = "HighlightShell_";

        [SerializeField] private Material _highlightMaterial;
        [SerializeField] private GameObject _targetRoot;
        [SerializeField] private Color _rimColor = new Color(1.0f, 0.78f, 0.18f, 1.0f);
        [SerializeField] private bool _startHighlighted;

        private readonly List<GameObject> _shells = new List<GameObject>();
        private readonly List<Renderer> _shellRenderers = new List<Renderer>();
        private MaterialPropertyBlock _mpb;
        private bool _shellsBuilt;
        private bool _isHighlighted;
        private bool _hasColorOverride;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int HighlightColorId = Shader.PropertyToID("_HighlightColor");

        public bool IsHighlighted => _isHighlighted;

        public void Configure(Material highlightMat, GameObject targetRoot = null, Color? rimColor = null)
        {
            _highlightMaterial = highlightMat;
            _targetRoot = targetRoot != null ? targetRoot : gameObject;
            if (rimColor.HasValue)
            {
                _rimColor = rimColor.Value;
                _hasColorOverride = true;
            }

            ClearShells();
            RebuildShells();
            if (_hasColorOverride)
            {
                ApplyColorToShells(_rimColor);
            }

            SetHighlighted(_isHighlighted || _startHighlighted);
        }

        public void SetHighlighted(bool on)
        {
            _isHighlighted = on;
            if (on && !_shellsBuilt && _highlightMaterial != null)
            {
                RebuildShells();
                if (_hasColorOverride)
                {
                    ApplyColorToShells(_rimColor);
                }
            }

            for (int i = 0; i < _shells.Count; i++)
            {
                GameObject shell = _shells[i];
                if (shell != null && shell.activeSelf != on)
                {
                    shell.SetActive(on);
                }
            }
        }

        public void SetColor(Color c)
        {
            _rimColor = c;
            _hasColorOverride = true;
            if (!_shellsBuilt && _highlightMaterial != null)
            {
                RebuildShells();
            }

            ApplyColorToShells(c);
        }

        public void RebuildShells()
        {
            ClearShells();
            if (_highlightMaterial == null)
            {
                _shellsBuilt = false;
                return;
            }

            GameObject root = _targetRoot != null ? _targetRoot : gameObject;
            int index = 0;

            MeshFilter[] meshFilters = root.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < meshFilters.Length; i++)
            {
                MeshFilter mf = meshFilters[i];
                if (mf == null || mf.sharedMesh == null) continue;
                if (mf.gameObject.name.StartsWith(ShellPrefix)) continue;
                if (!mf.TryGetComponent(out MeshRenderer sourceMr) || !sourceMr.enabled) continue;

                GameObject shell = new GameObject($"{ShellPrefix}{index++}");
                shell.layer = mf.gameObject.layer;
                Transform st = shell.transform;
                st.SetParent(mf.transform, false);
                st.localPosition = Vector3.zero;
                st.localRotation = Quaternion.identity;
                st.localScale = Vector3.one;

                MeshFilter shellMf = shell.AddComponent<MeshFilter>();
                shellMf.sharedMesh = mf.sharedMesh;

                MeshRenderer shellMr = shell.AddComponent<MeshRenderer>();
                shellMr.sharedMaterial = _highlightMaterial;
                shellMr.shadowCastingMode = ShadowCastingMode.Off;
                shellMr.receiveShadows = false;
                shellMr.lightProbeUsage = LightProbeUsage.Off;
                shellMr.reflectionProbeUsage = ReflectionProbeUsage.Off;

                shell.SetActive(_isHighlighted);
                _shells.Add(shell);
                _shellRenderers.Add(shellMr);
            }

            SkinnedMeshRenderer[] skinnedRenderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < skinnedRenderers.Length; i++)
            {
                SkinnedMeshRenderer smr = skinnedRenderers[i];
                if (smr == null || smr.sharedMesh == null || !smr.enabled) continue;
                if (smr.gameObject.name.StartsWith(ShellPrefix)) continue;

                GameObject shell = new GameObject($"{ShellPrefix}{index++}");
                shell.layer = smr.gameObject.layer;
                Transform st = shell.transform;
                st.SetParent(smr.transform, false);
                st.localPosition = Vector3.zero;
                st.localRotation = Quaternion.identity;
                st.localScale = Vector3.one;

                SkinnedMeshRenderer shellSmr = shell.AddComponent<SkinnedMeshRenderer>();
                shellSmr.sharedMesh = smr.sharedMesh;
                shellSmr.bones = smr.bones;
                shellSmr.rootBone = smr.rootBone;
                shellSmr.localBounds = smr.localBounds;
                shellSmr.sharedMaterial = _highlightMaterial;
                shellSmr.shadowCastingMode = ShadowCastingMode.Off;
                shellSmr.receiveShadows = false;
                shellSmr.lightProbeUsage = LightProbeUsage.Off;
                shellSmr.reflectionProbeUsage = ReflectionProbeUsage.Off;

                shell.SetActive(_isHighlighted);
                _shells.Add(shell);
                _shellRenderers.Add(shellSmr);
            }

            _shellsBuilt = true;
            if (_hasColorOverride)
            {
                ApplyColorToShells(_rimColor);
            }
        }

        private void Awake()
        {
            if (_targetRoot == null) _targetRoot = gameObject;
            if (_highlightMaterial != null && !_shellsBuilt)
            {
                RebuildShells();
            }

            SetHighlighted(_startHighlighted);
        }

        private void OnDestroy()
        {
            ClearShells();
        }

        private void ClearShells()
        {
            for (int i = 0; i < _shells.Count; i++)
            {
                if (_shells[i] != null)
                {
                    if (Application.isPlaying) Destroy(_shells[i]);
                    else DestroyImmediate(_shells[i]);
                }
            }

            _shells.Clear();
            _shellRenderers.Clear();
            _shellsBuilt = false;
        }

        private void ApplyColorToShells(Color c)
        {
            if (_shellRenderers.Count == 0) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            Color baseCol = new Color(c.r, c.g, c.b, Mathf.Clamp01(c.a * 0.22f));
            for (int i = 0; i < _shellRenderers.Count; i++)
            {
                Renderer r = _shellRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, baseCol);
                _mpb.SetColor(HighlightColorId, c);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
