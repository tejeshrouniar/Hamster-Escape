using System.Collections;
using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Physically clear #2 Bottle Diversion puzzle controller:
    /// Starts with the hanging Water Bottle dripping directly onto the lethal blue WetDecoyPool.
    /// Chewing the Twine swings the bottle over to drip into the Ceramic Basin, redirects droplets,
    /// disables the lethal LeakyBottleTrap collider, and calms/drains the puddle water ripple!
    /// </summary>
    public sealed class BottleDiversionPuzzle : MonoBehaviour
    {
        [SerializeField] private Transform _bottlePivot;
        [SerializeField] private Vector3 _dangerEuler = new Vector3(0f, 0f, -35f);
        [SerializeField] private Vector3 _safeBasinEuler = new Vector3(0f, 0f, 38f);
        [SerializeField] private Transform _decoyPool;
        [SerializeField] private Renderer _puddleRenderer;
        [SerializeField] private LeakyBottleTrap _leakyTrap;
        [SerializeField] private ParticleSystem _dripParticles;
        [SerializeField] private Transform _basinDripTarget;
        [SerializeField] private AudioClip _dripClip;
        [SerializeField] private float _divertedRippleSpeed = 0.35f;
        [SerializeField] private Color _divertedShallowColor = new Color(0.50f, 0.84f, 0.96f, 0.45f);
        [SerializeField] private Color _divertedDeepColor = new Color(0.18f, 0.50f, 0.72f, 0.55f);

        private MaterialPropertyBlock _mpb;
        private bool _diverted;

        private static readonly int RippleSpeedId = Shader.PropertyToID("_RippleSpeed");
        private static readonly int ShallowColorId = Shader.PropertyToID("_ShallowColor");
        private static readonly int DeepColorId = Shader.PropertyToID("_DeepColor");
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        public bool IsDiverted => _diverted;

        public void Configure(
            Transform bottlePivot, Transform decoyPool, AudioClip dripClip = null,
            LeakyBottleTrap leakyTrap = null, ParticleSystem dripParticles = null,
            Transform basinDripTarget = null, Renderer puddleRenderer = null)
        {
            _bottlePivot = bottlePivot;
            _decoyPool = decoyPool;
            _dripClip = dripClip;
            _leakyTrap = leakyTrap;
            _dripParticles = dripParticles;
            _basinDripTarget = basinDripTarget;
            _puddleRenderer = puddleRenderer;
            if (_puddleRenderer == null && _decoyPool != null)
            {
                _puddleRenderer = _decoyPool.GetComponentInChildren<Renderer>(true);
            }

            if (_leakyTrap == null && _decoyPool != null)
            {
                _decoyPool.TryGetComponent(out _leakyTrap);
            }

            if (_bottlePivot != null) _bottlePivot.localRotation = Quaternion.Euler(_dangerEuler);
        }

        private void Awake()
        {
            if (_puddleRenderer == null && _decoyPool != null)
            {
                _puddleRenderer = _decoyPool.GetComponentInChildren<Renderer>(true);
            }

            if (_leakyTrap == null && _decoyPool != null)
            {
                _decoyPool.TryGetComponent(out _leakyTrap);
            }

            _mpb = new MaterialPropertyBlock();
        }

        public void DivertToBasin()
        {
            if (_diverted) return;
            _diverted = true;

            if (_leakyTrap != null)
            {
                _leakyTrap.SetDiverted(true);
            }
            else if (_decoyPool != null && _decoyPool.TryGetComponent(out Collider poolCol))
            {
                poolCol.enabled = false;
            }

            if (_dripClip != null) AudioSource.PlayClipAtPoint(_dripClip, transform.position, 0.9f);
            StartCoroutine(SwingAndDrain());
        }

        private IEnumerator SwingAndDrain()
        {
            Quaternion a = _bottlePivot != null ? _bottlePivot.localRotation : Quaternion.Euler(_dangerEuler);
            Quaternion b = Quaternion.Euler(_safeBasinEuler);
            Vector3 poolStartScale = _decoyPool != null ? _decoyPool.localScale : Vector3.one;
            Vector3 dripStartPos = _dripParticles != null ? _dripParticles.transform.position : Vector3.zero;
            bool hasDripRedirect = _dripParticles != null && _basinDripTarget != null;

            if (_puddleRenderer != null && _mpb == null) _mpb = new MaterialPropertyBlock();

            float startRipple = 1.8f;
            float startAlpha = 0.72f;
            bool hasWaterShader = _puddleRenderer != null && _puddleRenderer.sharedMaterial != null
                && _puddleRenderer.sharedMaterial.HasProperty(RippleSpeedId);
            if (hasWaterShader)
            {
                startRipple = _puddleRenderer.sharedMaterial.GetFloat(RippleSpeedId);
                if (_puddleRenderer.sharedMaterial.HasProperty(AlphaId))
                {
                    startAlpha = _puddleRenderer.sharedMaterial.GetFloat(AlphaId);
                }
            }

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 1.1f;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                if (_bottlePivot != null) _bottlePivot.localRotation = Quaternion.Slerp(a, b, u);

                if (hasDripRedirect)
                {
                    _dripParticles.transform.position = Vector3.Lerp(dripStartPos, _basinDripTarget.position, u);
                }
                else if (_dripParticles != null && u > 0.65f && _dripParticles.isPlaying)
                {
                    _dripParticles.Stop();
                }

                if (_decoyPool != null)
                {
                    _decoyPool.localScale = new Vector3(
                        Mathf.Lerp(poolStartScale.x, 0.01f, u),
                        poolStartScale.y,
                        Mathf.Lerp(poolStartScale.z, 0.01f, u));
                }

                if (hasWaterShader && _puddleRenderer != null)
                {
                    _puddleRenderer.GetPropertyBlock(_mpb);
                    _mpb.SetFloat(RippleSpeedId, Mathf.Lerp(startRipple, _divertedRippleSpeed, u));
                    _mpb.SetFloat(AlphaId, Mathf.Lerp(startAlpha, 0.0f, u));
                    _mpb.SetColor(ShallowColorId, _divertedShallowColor);
                    _mpb.SetColor(DeepColorId, _divertedDeepColor);
                    _puddleRenderer.SetPropertyBlock(_mpb);
                }

                yield return null;
            }

            if (_decoyPool != null) _decoyPool.gameObject.SetActive(false);
        }
    }
}
