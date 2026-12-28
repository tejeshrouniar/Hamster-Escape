using UnityEngine;
using UnityEngine.Events;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// 3-state chewable prop (State_100 -> State_50 -> State_0) with pulsing accessible highlight,
    /// one-bite brittle option, reinforced/taped rejection wobble + dull crunch, and UnityEvent chaining.
    /// Hooks directly into SqueakPlayer's existing chew ray without rewriting movement!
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
        [SerializeField] private Collider _blockingCollider;
        [SerializeField] private bool _disableColliderWhenOpen = true;

        [Header("Audio / VFX")]
        [SerializeField] private AudioClip _chewClip;
        [SerializeField] private AudioClip _breakClip;
        [SerializeField] private AudioClip _rejectClip;
        [SerializeField] private GameSystems.GoreVfxPool _vfxPool;

        [Header("Events")]
        public UnityEvent OnChewedThrough = new UnityEvent();
        public UnityEvent<GameSystems.SqueakPlayer> OnLethalChew = new UnityEvent<GameSystems.SqueakPlayer>();

        private float _progress;
        private int _stage;
        private float _crumbTimer;
        private float _wobbleTimer;
        private Vector3 _baseLocalPos;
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
            bool disableColliderWhenOpen = true, float chewSeconds = 1.1f)
        {
            _label = label;
            _state100 = s100;
            _state50 = s50;
            _state0 = s0;
            _blockingCollider = blockingCol;
            _highlightOutline = highlight;
            _isReinforcedOrTaped = reinforced;
            _oneBiteBrittle = oneBite;
            _isLethalWire = lethalWire;
            _chewClip = chewClip;
            _breakClip = breakClip;
            _rejectClip = rejectClip;
            _disableColliderWhenOpen = disableColliderWhenOpen;
            _chewSeconds = oneBite ? 0.28f : chewSeconds;
            ApplyStage(0);
            SetTargeted(false);
        }

        public void ResetProp()
        {
            _progress = 0f;
            _stage = 0;
            ApplyStage(0);
            if (_blockingCollider != null) _blockingCollider.enabled = true;
            SetTargeted(false);
        }

        public void SetTargeted(bool targeted)
        {
            _targeted = targeted && !IsChewedOpen;
            if (_highlightOutline != null && _highlightOutline.activeSelf != _targeted)
            {
                _highlightOutline.SetActive(_targeted);
            }
        }

        private void Awake()
        {
            _baseLocalPos = transform.localPosition;
            if (_vfxPool == null) _vfxPool = FindAnyObjectByType<GameSystems.GoreVfxPool>();
            if (_blockingCollider == null) TryGetComponent(out _blockingCollider);
            ApplyStage(0);
            SetTargeted(false);
        }

        private void Update()
        {
            if (_targeted && _highlightOutline != null)
            {
                float s = 1f + Mathf.Sin(Time.time * 9f) * 0.045f;
                _highlightOutline.transform.localScale = Vector3.one * s;
            }

            if (_wobbleTimer > 0f)
            {
                _wobbleTimer -= Time.deltaTime;
                float shake = Mathf.Sin(Time.time * 48f) * 0.05f * Mathf.Clamp01(_wobbleTimer * 4f);
                transform.localPosition = _baseLocalPos + new Vector3(shake, 0f, 0f);
                if (_wobbleTimer <= 0f) transform.localPosition = _baseLocalPos;
            }
        }

        public void ApplyChew(float dt, Vector3 bitePoint, GameSystems.SqueakPlayer player)
        {
            if (IsChewedOpen) return;

            if (_isLethalWire)
            {
                _vfxPool?.SpawnSparks(bitePoint, 14);
                OnLethalChew?.Invoke(player);
                return;
            }

            if (_isReinforcedOrTaped)
            {
                if (_wobbleTimer <= 0.02f)
                {
                    _wobbleTimer = 0.28f;
                    if (_rejectClip != null) AudioSource.PlayClipAtPoint(_rejectClip, bitePoint, 0.85f);
                }

                return;
            }

            float speed = _oneBiteBrittle ? 1f / 0.22f : 1f / Mathf.Max(0.25f, _chewSeconds);
            _progress = Mathf.Clamp01(_progress + dt * speed);
            _crumbTimer -= dt;
            if (_crumbTimer <= 0f)
            {
                _crumbTimer = 0.14f;
                _vfxPool?.SpawnCardboardCrumbs(bitePoint, 6);
                if (_chewClip != null) AudioSource.PlayClipAtPoint(_chewClip, bitePoint, 0.65f);
            }

            if (_progress >= 0.5f && _stage == 0)
            {
                _stage = 1;
                ApplyStage(1);
                if (_breakClip != null) AudioSource.PlayClipAtPoint(_breakClip, bitePoint, 0.55f);
            }

            if (_progress >= 1f && _stage < 2)
            {
                _stage = 2;
                ApplyStage(2);
                SetTargeted(false);
                if (_disableColliderWhenOpen && _blockingCollider != null) _blockingCollider.enabled = false;
                _vfxPool?.SpawnCardboardCrumbs(bitePoint, 16);
                if (_breakClip != null) AudioSource.PlayClipAtPoint(_breakClip, bitePoint, 0.90f);
                OnChewedThrough?.Invoke();
            }
        }

        private void ApplyStage(int st)
        {
            if (_state100 != null) _state100.SetActive(st == 0);
            if (_state50 != null) _state50.SetActive(st == 1);
            if (_state0 != null) _state0.SetActive(st == 2);
        }
    }
}
