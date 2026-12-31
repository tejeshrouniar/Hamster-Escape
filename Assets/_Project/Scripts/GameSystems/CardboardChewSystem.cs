using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// 3-stage destructible cardboard door (100% -> 50% -> passable hole) with accessible
    /// transparent mesh-shaped highlight (MeshHighlightFX) when targeted by Kittu's chew ray.
    /// </summary>
    public sealed class CardboardChewSystem : MonoBehaviour
    {
        public enum WallKind
        {
            DryChewable = 0,
            ReinforcedCover = 1,
            TapedDecoyTrap = 2,
            WetCollapseTrap = 3
        }

        [SerializeField] private WallKind _wallKind = WallKind.DryChewable;
        [SerializeField] private float _totalChewSeconds = 1.2f;
        [SerializeField] private GameObject _stageFull;
        [SerializeField] private GameObject _stageHalf;
        [SerializeField] private GameObject _stageHole;
        [SerializeField] private Collider _blockingCollider;
        [SerializeField] private GameObject _highlightFrame;
        [SerializeField] private MeshHighlightFX _highlightFx;
        [SerializeField] private GoreVfxPool _vfxPool;
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _chewClip;
        [SerializeField] private AudioClip _breakClip;
        [SerializeField] private AudioClip _blockedClip;
        [SerializeField] private ParticleSystem _crumbBurst;

        private float _progress;
        private int _stage;
        private float _crumbTimer;
        private float _chompPunch;
        private Vector3 _baseLocalScale = Vector3.one;
        private bool _baseScaleCached;
        private bool _isTargeted;

        public WallKind Kind => _wallKind;
        public float Progress => _progress;
        public bool IsChewedOpen => _stage >= 2;
        public bool IsChewable => _wallKind != WallKind.ReinforcedCover;

        public void Configure(
            WallKind kind, GameObject stageFull, GameObject stageHalf, GameObject stageHole,
            Collider blockingCollider, GameObject highlightFrame = null,
            AudioSource audioSource = null, AudioClip chewClip = null,
            AudioClip breakClip = null, AudioClip blockedClip = null,
            MeshHighlightFX highlightFx = null, ParticleSystem crumbBurst = null)
        {
            _wallKind = kind;
            _stageFull = stageFull;
            _stageHalf = stageHalf;
            _stageHole = stageHole;
            _blockingCollider = blockingCollider;
            _highlightFrame = highlightFrame;
            _highlightFx = highlightFx;
            if (_highlightFx == null && _highlightFrame != null)
            {
                _highlightFrame.TryGetComponent(out _highlightFx);
            }

            if (_highlightFx == null)
            {
                TryGetComponent(out _highlightFx);
            }

            _audioSource = audioSource;
            _chewClip = chewClip;
            _breakClip = breakClip;
            _blockedClip = blockedClip;
            if (crumbBurst != null) _crumbBurst = crumbBurst;
            CacheBaseScale();
            _progress = 0f;
            _stage = 0;
            _chompPunch = 0f;
            ApplyStageVisual(0);
            SetTargeted(false);
        }

        public void SetHighlightFX(MeshHighlightFX fx)
        {
            _highlightFx = fx;
            if (_highlightFx != null)
            {
                _highlightFx.SetHighlighted(_isTargeted);
            }
        }

        public void ResetWall()
        {
            _progress = 0f;
            _stage = 0;
            _crumbTimer = 0f;
            _chompPunch = 0f;
            if (_baseScaleCached) transform.localScale = _baseLocalScale;
            ApplyStageVisual(0);
            if (_blockingCollider != null) _blockingCollider.enabled = true;
            SetTargeted(false);
        }

        public void SetTargeted(bool targeted)
        {
            _isTargeted = targeted && !IsChewedOpen && IsChewable;
            if (_highlightFx != null)
            {
                _highlightFx.SetHighlighted(_isTargeted);
            }
            else if (_highlightFrame != null && _highlightFrame.activeSelf != _isTargeted)
            {
                _highlightFrame.SetActive(_isTargeted);
            }
        }

        private void Awake()
        {
            CacheBaseScale();
            if (_vfxPool == null) _vfxPool = FindAnyObjectByType<GoreVfxPool>();
            if (_blockingCollider == null) TryGetComponent(out _blockingCollider);
            if (_highlightFx == null && _highlightFrame != null)
            {
                _highlightFrame.TryGetComponent(out _highlightFx);
            }

            if (_highlightFx == null)
            {
                TryGetComponent(out _highlightFx);
            }

            ApplyStageVisual(0);
            SetTargeted(false);
        }

        private void CacheBaseScale()
        {
            if (_baseScaleCached) return;
            _baseLocalScale = transform.localScale;
            _baseScaleCached = true;
        }

        private void Update()
        {
            if (_chompPunch <= 0.001f || !_baseScaleCached) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _chompPunch = Mathf.Lerp(_chompPunch, 0f, 1f - Mathf.Exp(-18f * dt));
            if (_chompPunch <= 0.005f)
            {
                _chompPunch = 0f;
                transform.localScale = _baseLocalScale;
                return;
            }

            float sy = 1f - _chompPunch * 0.14f;
            float sxz = 1f + _chompPunch * 0.09f;
            transform.localScale = new Vector3(_baseLocalScale.x * sxz, _baseLocalScale.y * sy, _baseLocalScale.z * sxz);
        }

        public bool ApplyChew(float deltaTime, Vector3 bitePoint)
        {
            if (IsChewedOpen || deltaTime <= 0f) return false;

            if (_wallKind == WallKind.ReinforcedCover)
            {
                if (_audioSource != null && _blockedClip != null && !_audioSource.isPlaying)
                {
                    _audioSource.PlayOneShot(_blockedClip);
                }

                return false;
            }

            _progress = Mathf.Clamp01(_progress + deltaTime / Mathf.Max(0.25f, _totalChewSeconds));
            _crumbTimer -= deltaTime;
            if (_crumbTimer <= 0f)
            {
                _crumbTimer = 0.14f;
                _chompPunch = Mathf.Max(_chompPunch, 0.72f);
                EmitCrumbBurst(bitePoint, 6);
                _vfxPool?.SpawnCardboardCrumbs(bitePoint, 6);
                if (_audioSource != null && _chewClip != null) _audioSource.PlayOneShot(_chewClip, 0.72f);
            }

            if (_progress >= 0.5f && _stage == 0)
            {
                _stage = 1;
                _chompPunch = 1.0f;
                ApplyStageVisual(1);
                EmitCrumbBurst(bitePoint, 10);
                if (_audioSource != null && _breakClip != null) _audioSource.PlayOneShot(_breakClip, 0.55f);
                Core.MobilePerformanceBootstrap.TriggerHaptic(false);
            }

            if (_progress >= 1.0f && _stage < 2)
            {
                _stage = 2;
                _chompPunch = 1.15f;
                ApplyStageVisual(2);
                SetTargeted(false);
                if (_blockingCollider != null) _blockingCollider.enabled = false;
                EmitCrumbBurst(bitePoint, 18);
                _vfxPool?.SpawnCardboardCrumbs(bitePoint, 16);
                if (_audioSource != null && _breakClip != null) _audioSource.PlayOneShot(_breakClip, 0.9f);
                Core.MobilePerformanceBootstrap.TriggerHaptic(true);
                return _wallKind == WallKind.TapedDecoyTrap || _wallKind == WallKind.WetCollapseTrap;
            }

            return false;
        }

        private void EmitCrumbBurst(Vector3 bitePoint, int count)
        {
            if (_crumbBurst == null) return;
            _crumbBurst.transform.position = bitePoint;
            _crumbBurst.Emit(count);
        }

        private void ApplyStageVisual(int stage)
        {
            GameObject activeGo = stage == 0 ? _stageFull : (stage == 1 ? _stageHalf : _stageHole);
            if (_stageHalf != null && _stageHalf != _stageFull && _stageHalf != activeGo)
            {
                _stageHalf.SetActive(false);
            }

            if (_stageHole != null && _stageHole != _stageFull && _stageHole != _stageHalf && _stageHole != activeGo)
            {
                _stageHole.SetActive(false);
            }

            if (_stageFull != null && _stageFull != activeGo)
            {
                _stageFull.SetActive(false);
            }

            if (activeGo != null && !activeGo.activeSelf)
            {
                activeGo.SetActive(true);
            }
        }
    }
}
