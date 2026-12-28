using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// 3-stage destructible cardboard door (100% -> 50% -> passable hole) with accessible
    /// pulsing amber HIGHLIGHT outline when targeted by Kittu's chew ray!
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
        [SerializeField] private GoreVfxPool _vfxPool;
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _chewClip;
        [SerializeField] private AudioClip _breakClip;
        [SerializeField] private AudioClip _blockedClip;

        private float _progress;
        private int _stage;
        private float _crumbTimer;
        private bool _isTargeted;

        public WallKind Kind => _wallKind;
        public float Progress => _progress;
        public bool IsChewedOpen => _stage >= 2;
        public bool IsChewable => _wallKind != WallKind.ReinforcedCover;

        public void Configure(
            WallKind kind, GameObject stageFull, GameObject stageHalf, GameObject stageHole,
            Collider blockingCollider, GameObject highlightFrame = null,
            AudioSource audioSource = null, AudioClip chewClip = null,
            AudioClip breakClip = null, AudioClip blockedClip = null)
        {
            _wallKind = kind;
            _stageFull = stageFull;
            _stageHalf = stageHalf;
            _stageHole = stageHole;
            _blockingCollider = blockingCollider;
            _highlightFrame = highlightFrame;
            _audioSource = audioSource;
            _chewClip = chewClip;
            _breakClip = breakClip;
            _blockedClip = blockedClip;
            ApplyStageVisual(0);
            SetTargeted(false);
        }

        public void SetTargeted(bool targeted)
        {
            _isTargeted = targeted && !IsChewedOpen && IsChewable;
            if (_highlightFrame != null && _highlightFrame.activeSelf != _isTargeted)
            {
                _highlightFrame.SetActive(_isTargeted);
            }
        }

        private void Awake()
        {
            if (_vfxPool == null) _vfxPool = FindAnyObjectByType<GoreVfxPool>();
            if (_blockingCollider == null) TryGetComponent(out _blockingCollider);
            ApplyStageVisual(0);
            SetTargeted(false);
        }

        private void Update()
        {
            if (_isTargeted && _highlightFrame != null)
            {
                float s = 1f + Mathf.Sin(Time.time * 9f) * 0.03f;
                _highlightFrame.transform.localScale = new Vector3(s, s, 1f);
            }
        }

        public bool ApplyChew(float deltaTime, Vector3 bitePoint)
        {
            if (IsChewedOpen) return false;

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
                _vfxPool?.SpawnCardboardCrumbs(bitePoint, 6);
                if (_audioSource != null && _chewClip != null) _audioSource.PlayOneShot(_chewClip, 0.72f);
            }

            if (_progress >= 0.5f && _stage == 0)
            {
                _stage = 1;
                ApplyStageVisual(1);
                if (_audioSource != null && _breakClip != null) _audioSource.PlayOneShot(_breakClip, 0.55f);
            }

            if (_progress >= 1.0f && _stage < 2)
            {
                _stage = 2;
                ApplyStageVisual(2);
                SetTargeted(false);
                if (_blockingCollider != null) _blockingCollider.enabled = false;
                _vfxPool?.SpawnCardboardCrumbs(bitePoint, 16);
                if (_audioSource != null && _breakClip != null) _audioSource.PlayOneShot(_breakClip, 0.9f);
                return _wallKind == WallKind.TapedDecoyTrap || _wallKind == WallKind.WetCollapseTrap;
            }

            return false;
        }

        private void ApplyStageVisual(int stage)
        {
            if (_stageFull != null) _stageFull.SetActive(stage == 0);
            if (_stageHalf != null) _stageHalf.SetActive(stage == 1);
            if (_stageHole != null) _stageHole.SetActive(stage == 2);
        }
    }
}
