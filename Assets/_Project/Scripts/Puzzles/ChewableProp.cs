using UnityEngine;
using UnityEngine.Events;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// 3-state chewable prop (State_100 -> State_50 -> State_0) with transparent mesh-shaped highlight
    /// (MeshHighlightFX), shared-object stage guards, one-bite brittle option, and rejection wobble.
    /// </summary>
    public sealed class ChewableProp : MonoBehaviour
    {
        [Header("Behavior")]
        [SerializeField] private string _label = "Chew";
        [SerializeField] private bool _isReinforcedOrTaped;
        [SerializeField] private bool _oneBiteBrittle;
        [SerializeField] private bool _isLethalWire;
        [SerializeField] private float _chewSeconds = 1.1f;

        [Header("Visual States")]
        [SerializeField] private GameObject _state100;
        [SerializeField] private GameObject _state50;
        [SerializeField] private GameObject _state0;
        [SerializeField] private GameObject _highlightOutline;
        [SerializeField] private GameSystems.MeshHighlightFX _highlightFx;
        [SerializeField] private Collider _blockingCollider;
        [SerializeField] private bool _disableColliderWhenOpen = true;

        [Header("Audio / VFX")]
        [SerializeField] private AudioClip _chewClip;
        [SerializeField] private AudioClip _breakClip;
        [SerializeField] private AudioClip _rejectClip;
        [SerializeField] private GameSystems.GoreVfxPool _vfxPool;
        [SerializeField] private ParticleSystem _crumbBurst;

        [Header("Events")]
        public UnityEvent OnChewedThrough = new UnityEvent();
        public UnityEvent<GameSystems.SqueakPlayer> OnLethalChew = new UnityEvent<GameSystems.SqueakPlayer>();

        private float _progress;
        private int _stage;
        private float _crumbTimer;
        private float _wobbleTimer;
        private float _chompPunch;
        private Vector3 _baseLocalPos;
        private Vector3 _baseLocalScale = Vector3.one;
        private bool _basePosCached;
        private bool _targeted;

        public string Label => _label;
        public float Progress => _progress;
        public bool IsChewedOpen => _stage >= 2;
        public bool IsReinforced => _isReinforcedOrTaped;

        public void Configure(
            string label, GameObject s100, GameObject s50, GameObject s0,
            Collider blockingCol, GameObject highlight = null,
            bool reinforced = false, bool oneBite = false, bool lethalWire = false,
            AudioClip chewClip = null, AudioClip breakClip = null, AudioClip rejectClip = null,
            bool disableColliderWhenOpen = true, float chewSeconds = 1.1f,
            GameSystems.MeshHighlightFX highlightFx = null, ParticleSystem crumbBurst = null)
        {
            _label = label;
            _state100 = s100;
            _state50 = s50;
            _state0 = s0;
            _blockingCollider = blockingCol;
            _highlightOutline = highlight;
            _highlightFx = highlightFx;
            if (_highlightFx == null && _highlightOutline != null)
            {
                _highlightOutline.TryGetComponent(out _highlightFx);
            }

            if (_highlightFx == null)
            {
                TryGetComponent(out _highlightFx);
            }

            _isReinforcedOrTaped = reinforced;
            _oneBiteBrittle = oneBite;
            _isLethalWire = lethalWire;
            _chewClip = chewClip;
            _breakClip = breakClip;
            _rejectClip = rejectClip;
            if (crumbBurst != null) _crumbBurst = crumbBurst;
            _disableColliderWhenOpen = disableColliderWhenOpen;
            _chewSeconds = oneBite ? 0.28f : chewSeconds;
            _baseLocalPos = transform.localPosition;
            _baseLocalScale = transform.localScale;
            _basePosCached = true;
            _progress = 0f;
            _stage = 0;
            _chompPunch = 0f;
            ApplyStage(0);
            SetTargeted(false);
        }

        public void SetHighlightFX(GameSystems.MeshHighlightFX fx)
        {
            _highlightFx = fx;
            if (_highlightFx != null)
            {
                _highlightFx.SetHighlighted(_targeted);
            }
        }

        public void ResetProp()
        {
            _progress = 0f;
            _stage = 0;
            _crumbTimer = 0f;
            _wobbleTimer = 0f;
            _chompPunch = 0f;
            if (_basePosCached)
            {
                transform.localPosition = _baseLocalPos;
                transform.localScale = _baseLocalScale;
            }

            ApplyStage(0);
            if (_blockingCollider != null) _blockingCollider.enabled = true;
            SetTargeted(false);
        }

        public void SetTargeted(bool targeted)
        {
            _targeted = targeted && !IsChewedOpen;
            if (_highlightFx != null)
            {
                _highlightFx.SetHighlighted(_targeted);
            }
            else if (_highlightOutline != null && _highlightOutline.activeSelf != _targeted)
            {
                _highlightOutline.SetActive(_targeted);
            }
        }

        private void Awake()
        {
            if (!_basePosCached)
            {
                _baseLocalPos = transform.localPosition;
                _baseLocalScale = transform.localScale;
                _basePosCached = true;
            }

            if (_vfxPool == null) _vfxPool = FindAnyObjectByType<GameSystems.GoreVfxPool>();
            if (_blockingCollider == null) TryGetComponent(out _blockingCollider);
            if (_highlightFx == null && _highlightOutline != null)
            {
                _highlightOutline.TryGetComponent(out _highlightFx);
            }

            if (_highlightFx == null)
            {
                TryGetComponent(out _highlightFx);
            }

            ApplyStage(0);
            SetTargeted(false);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_wobbleTimer > 0f)
            {
                _wobbleTimer -= dt;
                float shake = Mathf.Sin(Time.time * 48f) * 0.05f * Mathf.Clamp01(_wobbleTimer * 4f);
                transform.localPosition = _baseLocalPos + new Vector3(shake, 0f, 0f);
                if (_wobbleTimer <= 0f) transform.localPosition = _baseLocalPos;
            }

            if (_chompPunch > 0.001f && _basePosCached)
            {
                _chompPunch = Mathf.Lerp(_chompPunch, 0f, 1f - Mathf.Exp(-18f * dt));
                if (_chompPunch <= 0.005f)
                {
                    _chompPunch = 0f;
                    transform.localScale = _baseLocalScale;
                }
                else
                {
                    float sy = 1f - _chompPunch * 0.16f;
                    float sxz = 1f + _chompPunch * 0.10f;
                    transform.localScale = new Vector3(_baseLocalScale.x * sxz, _baseLocalScale.y * sy, _baseLocalScale.z * sxz);
                }
            }
        }

        public void ApplyChew(float dt, Vector3 bitePoint, GameSystems.SqueakPlayer player)
        {
            if (IsChewedOpen || dt <= 0f) return;

            if (_isLethalWire)
            {
                _vfxPool?.SpawnSparks(bitePoint, 14);
                Core.MobilePerformanceBootstrap.TriggerHaptic(true);
                OnLethalChew?.Invoke(player);
                return;
            }

            if (_isReinforcedOrTaped)
            {
                if (_wobbleTimer <= 0.02f)
                {
                    _wobbleTimer = 0.28f;
                    _chompPunch = 0.45f;
                    if (_rejectClip != null) AudioSource.PlayClipAtPoint(_rejectClip, bitePoint, 0.85f);
                    Core.MobilePerformanceBootstrap.TriggerHaptic(false);
                }

                return;
            }

            float speed = _oneBiteBrittle ? 1f / 0.22f : 1f / Mathf.Max(0.25f, _chewSeconds);
            _progress = Mathf.Clamp01(_progress + dt * speed);
            _crumbTimer -= dt;
            if (_crumbTimer <= 0f)
            {
                _crumbTimer = 0.14f;
                _chompPunch = Mathf.Max(_chompPunch, 0.72f);
                EmitCrumbBurst(bitePoint, 6);
                _vfxPool?.SpawnCardboardCrumbs(bitePoint, 6);
                if (_chewClip != null) AudioSource.PlayClipAtPoint(_chewClip, bitePoint, 0.65f);
            }

            if (_progress >= 0.5f && _stage == 0)
            {
                _stage = 1;
                _chompPunch = 1.0f;
                ApplyStage(1);
                EmitCrumbBurst(bitePoint, 10);
                if (_breakClip != null) AudioSource.PlayClipAtPoint(_breakClip, bitePoint, 0.55f);
                Core.MobilePerformanceBootstrap.TriggerHaptic(false);
            }

            if (_progress >= 1f && _stage < 2)
            {
                _stage = 2;
                _chompPunch = 1.15f;
                ApplyStage(2);
                SetTargeted(false);
                if (_disableColliderWhenOpen && _blockingCollider != null) _blockingCollider.enabled = false;
                EmitCrumbBurst(bitePoint, 16);
                _vfxPool?.SpawnCardboardCrumbs(bitePoint, 16);
                if (_breakClip != null) AudioSource.PlayClipAtPoint(_breakClip, bitePoint, 0.90f);
                Core.MobilePerformanceBootstrap.TriggerHaptic(true);
                OnChewedThrough?.Invoke();
            }
        }

        private void EmitCrumbBurst(Vector3 bitePoint, int count)
        {
            if (_crumbBurst == null) return;
            _crumbBurst.transform.position = bitePoint;
            _crumbBurst.Emit(count);
        }

        private void ApplyStage(int st)
        {
            GameObject activeGo = st == 0 ? _state100 : (st == 1 ? _state50 : _state0);
            if (_state50 != null && _state50 != _state100 && _state50 != activeGo)
            {
                _state50.SetActive(false);
            }

            if (_state0 != null && _state0 != _state100 && _state0 != _state50 && _state0 != activeGo)
            {
                _state0.SetActive(false);
            }

            if (_state100 != null && _state100 != activeGo)
            {
                _state100.SetActive(false);
            }

            if (activeGo != null && !activeGo.activeSelf)
            {
                activeGo.SetActive(true);
            }
        }
    }
}
