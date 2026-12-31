using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Updates live rising particle effects, glowing coils, cable tint, and Kittu/AirVentStreamURP
    /// stream material colors on the Heat Vent Updraft puzzle: fiery red-orange when lethal HIGH,
    /// gentle warm golden-amber breeze when cooled to SAFE.
    /// </summary>
    public sealed class HeatVentUpdraftVisual : MonoBehaviour
    {
        [SerializeField] private ParticleSystem _heatParticles;
        [SerializeField] private Renderer _cableRenderer;
        [SerializeField] private Renderer _coilRenderer;
        [SerializeField] private Renderer _streamRenderer;
        [SerializeField] private Material _amberSafeMat;
        [SerializeField] private Material _coilAmberMat;
        [SerializeField] private Material _hotCableMat;
        [SerializeField] private Material _coilHotMat;

        private MaterialPropertyBlock _mpb;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int TipColorId = Shader.PropertyToID("_TipColor");
        private static readonly int ScrollSpeedId = Shader.PropertyToID("_ScrollSpeed");
        private static readonly int WaveAmpId = Shader.PropertyToID("_WaveAmp");
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        private static readonly Color HotStreamBase = new Color(1.0f, 0.30f, 0.08f, 0.90f);
        private static readonly Color HotStreamTip = new Color(1.0f, 0.72f, 0.20f, 0.65f);
        private static readonly Color WarmStreamBase = new Color(1.0f, 0.74f, 0.18f, 0.78f);
        private static readonly Color WarmStreamTip = new Color(1.0f, 0.94f, 0.52f, 0.52f);

        public void Configure(
            ParticleSystem heatParticles, Renderer cableRenderer, Material amberSafeMat,
            Renderer streamRenderer = null, Renderer coilRenderer = null, Material coilAmberMat = null)
        {
            _heatParticles = heatParticles;
            _cableRenderer = cableRenderer;
            _amberSafeMat = amberSafeMat;
            if (streamRenderer != null) _streamRenderer = streamRenderer;
            if (coilRenderer != null) _coilRenderer = coilRenderer;
            if (coilAmberMat != null) _coilAmberMat = coilAmberMat;
            if (_hotCableMat == null && _cableRenderer != null) _hotCableMat = _cableRenderer.sharedMaterial;
            if (_coilHotMat == null && _coilRenderer != null) _coilHotMat = _coilRenderer.sharedMaterial;
        }

        public void ConfigureStream(Renderer streamRenderer, Renderer coilRenderer = null, Material coilAmberMat = null)
        {
            _streamRenderer = streamRenderer;
            if (coilRenderer != null) _coilRenderer = coilRenderer;
            if (coilAmberMat != null) _coilAmberMat = coilAmberMat;
            if (_coilHotMat == null && _coilRenderer != null) _coilHotMat = _coilRenderer.sharedMaterial;
        }

        public void SetSafeWarm()
        {
            if (_cableRenderer != null && _amberSafeMat != null)
            {
                _cableRenderer.sharedMaterial = _amberSafeMat;
            }

            if (_coilRenderer != null && (_coilAmberMat != null || _amberSafeMat != null))
            {
                _coilRenderer.sharedMaterial = _coilAmberMat != null ? _coilAmberMat : _amberSafeMat;
            }

            ApplyStreamProperties(WarmStreamBase, WarmStreamTip, 1.55f, 0.05f, 0.36f);

            if (_heatParticles != null)
            {
                ParticleSystem.MainModule main = _heatParticles.main;
                main.startColor = new Color(1.0f, 0.88f, 0.45f, 0.72f);
                main.startSpeed = 1.6f;
                ParticleSystem.EmissionModule em = _heatParticles.emission;
                em.rateOverTime = 14f;
            }
        }

        public void SetHotDanger()
        {
            if (_cableRenderer != null && _hotCableMat != null)
            {
                _cableRenderer.sharedMaterial = _hotCableMat;
            }

            if (_coilRenderer != null && _coilHotMat != null)
            {
                _coilRenderer.sharedMaterial = _coilHotMat;
            }

            ApplyStreamProperties(HotStreamBase, HotStreamTip, 2.8f, 0.09f, 0.52f);

            if (_heatParticles != null)
            {
                ParticleSystem.MainModule main = _heatParticles.main;
                main.startColor = new Color(1.0f, 0.32f, 0.08f, 0.88f);
                main.startSpeed = 3.2f;
                ParticleSystem.EmissionModule em = _heatParticles.emission;
                em.rateOverTime = 26f;
            }
        }

        private void Awake()
        {
            if (_hotCableMat == null && _cableRenderer != null) _hotCableMat = _cableRenderer.sharedMaterial;
            if (_coilHotMat == null && _coilRenderer != null) _coilHotMat = _coilRenderer.sharedMaterial;
            _mpb = new MaterialPropertyBlock();
        }

        private void ApplyStreamProperties(Color baseCol, Color tipCol, float scrollSpeed, float waveAmp, float alpha)
        {
            if (_streamRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _streamRenderer.GetPropertyBlock(_mpb);
            if (_streamRenderer.sharedMaterial == null || _streamRenderer.sharedMaterial.HasProperty(BaseColorId))
            {
                _mpb.SetColor(BaseColorId, baseCol);
            }

            if (_streamRenderer.sharedMaterial == null || _streamRenderer.sharedMaterial.HasProperty(TipColorId))
            {
                _mpb.SetColor(TipColorId, tipCol);
            }

            if (_streamRenderer.sharedMaterial == null || _streamRenderer.sharedMaterial.HasProperty(ScrollSpeedId))
            {
                _mpb.SetFloat(ScrollSpeedId, scrollSpeed);
            }

            if (_streamRenderer.sharedMaterial == null || _streamRenderer.sharedMaterial.HasProperty(WaveAmpId))
            {
                _mpb.SetFloat(WaveAmpId, waveAmp);
            }

            if (_streamRenderer.sharedMaterial == null || _streamRenderer.sharedMaterial.HasProperty(AlphaId))
            {
                _mpb.SetFloat(AlphaId, alpha);
            }

            _streamRenderer.SetPropertyBlock(_mpb);
        }
    }
}
