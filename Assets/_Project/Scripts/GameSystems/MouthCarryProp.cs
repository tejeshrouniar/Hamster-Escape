using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Tactile mouse-scale Plug-In Cord puzzle!
    /// Preserves raw Blender -90 deg X FBX rotation on SM_Power_Plug, attaches the sagging cord
    /// directly to the plug's rear rubber boot tip, supports MeshHighlightFX and mobile touch input.
    /// </summary>
    public sealed class MouthCarryProp : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Transform _plugObject;
        [SerializeField] private Transform _cordAnchor;
        [SerializeField] private Transform _socketTarget;
        [SerializeField] private LineRenderer _cordLine;
        [SerializeField] private Renderer _socketLedRenderer;
        [SerializeField] private Material _solvedLedMat;
        [SerializeField] private Material _poweredCordMat;
        [SerializeField] private GameObject _poweredGate;
        [SerializeField] private GameObject _pickupHighlight;
        [SerializeField] private MeshHighlightFX _highlightFx;
        [SerializeField] private AudioClip _grabClip;
        [SerializeField] private AudioClip _plugInClip;

        [Header("Plug Geometry (Unity Y-up local)")]
        [SerializeField] private Vector3 _bootLocalOffset = new Vector3(0f, 0.15f, -0.52f);
        [SerializeField] private Vector3 _plugInsertRotationOffset = Vector3.zero;
        [SerializeField] private float _gateSlideHeight = 2.3f;

        [Header("Tuning")]
        [SerializeField] private float _grabRadius = 1.35f;
        [SerializeField] private float _plugRadius = 1.25f;
        [SerializeField] private float _mouthForwardOffset = 0.48f;
        [SerializeField] private float _mouthHeightOffset = 0.24f;
        [SerializeField] private int _cordSegments = 14;

        public UnityEvent OnPluggedIn = new UnityEvent();

        private SqueakPlayer _player;
        private GoreVfxPool _vfxPool;
        private bool _carrying;
        private bool _pluggedIn;
        private bool _isNearPickup;
        private bool _isNearSocket;
        private bool _prevTouchChewHeld;
        private bool _touchInteractQueued;
        private Vector3 _plugHomePos;
        private Quaternion _plugHomeRot = Quaternion.identity;
        private Quaternion _plugVisualToObjectOffset = Quaternion.identity;
        private float _bobPhase;

        public bool IsCarrying => _carrying;
        public bool IsPluggedIn => _pluggedIn;
        public bool IsNearPickup => _isNearPickup;
        public bool IsNearSocket => _isNearSocket;

        public void Configure(
            Transform plugObject, Transform cordAnchor, Transform socketTarget,
            LineRenderer cordLine, Renderer socketLedRenderer, Material solvedLedMat,
            Material poweredCordMat, GameObject poweredGate, GameObject pickupHighlight = null,
            AudioClip grabClip = null, AudioClip plugInClip = null,
            Vector3? bootLocalOffset = null, Vector3? plugInsertRotationOffset = null,
            float gateSlideHeight = 2.3f, MeshHighlightFX highlightFx = null)
        {
            _plugObject = plugObject;
            _cordAnchor = cordAnchor;
            _socketTarget = socketTarget;
            _cordLine = cordLine;
            _socketLedRenderer = socketLedRenderer;
            _solvedLedMat = solvedLedMat;
            _poweredCordMat = poweredCordMat;
            _poweredGate = poweredGate;
            _pickupHighlight = pickupHighlight;
            _highlightFx = highlightFx;
            if (_highlightFx == null && _pickupHighlight != null)
            {
                _pickupHighlight.TryGetComponent(out _highlightFx);
            }

            if (_highlightFx == null && _plugObject != null)
            {
                _plugObject.TryGetComponent(out _highlightFx);
            }

            _grabClip = grabClip;
            _plugInClip = plugInClip;
            if (bootLocalOffset.HasValue) _bootLocalOffset = bootLocalOffset.Value;
            if (plugInsertRotationOffset.HasValue) _plugInsertRotationOffset = plugInsertRotationOffset.Value;
            _gateSlideHeight = gateSlideHeight;
            CachePlugBasis();
            SetHighlightVisible(false);
            UpdateCordCurve();
        }

        public void TriggerTouchInteract()
        {
            if (_pluggedIn) return;
            _touchInteractQueued = true;
        }

        private void Awake()
        {
            _player = FindAnyObjectByType<SqueakPlayer>();
            _vfxPool = FindAnyObjectByType<GoreVfxPool>();
            if (_highlightFx == null && _pickupHighlight != null)
            {
                _pickupHighlight.TryGetComponent(out _highlightFx);
            }

            if (_highlightFx == null && _plugObject != null)
            {
                _plugObject.TryGetComponent(out _highlightFx);
            }

            CachePlugBasis();
            SetHighlightVisible(false);
        }

        private void CachePlugBasis()
        {
            if (_plugObject == null) return;
            _plugHomePos = _plugObject.position;
            _plugHomeRot = _plugObject.rotation;

            // Single-mesh Blender FBX roots (SM_Power_Plug.fbx) import with unbaked -90 deg X so local +Z points UP.
            bool isRawBlenderZUp = Vector3.Dot(_plugObject.localRotation * Vector3.forward, Vector3.up) > 0.85f;
            _plugVisualToObjectOffset = isRawBlenderZUp ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.identity;
        }

        private void SetHighlightVisible(bool visible)
        {
            if (_highlightFx != null)
            {
                _highlightFx.SetHighlighted(visible);
            }
            else if (_pickupHighlight != null && _pickupHighlight.activeSelf != visible)
            {
                _pickupHighlight.SetActive(visible);
            }
        }

        private void Update()
        {
            if (_plugObject == null || _pluggedIn)
            {
                _isNearPickup = false;
                _isNearSocket = false;
                UpdateCordCurve();
                return;
            }

            if (_player == null || Time.timeScale <= 0f) return;

            Keyboard kb = Keyboard.current;
            bool touchNow = _player.TouchChewHeld;
            bool touchEdge = touchNow && !_prevTouchChewHeld;
            _prevTouchChewHeld = touchNow;

            bool interactPressed = (kb != null && (kb.eKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame))
                || touchEdge
                || _touchInteractQueued;
            _touchInteractQueued = false;

            if (!_carrying)
            {
                float dist = Vector3.Distance(_player.transform.position, _plugObject.position);
                _isNearPickup = dist <= _grabRadius && !_player.IsLocked;
                _isNearSocket = false;
                SetHighlightVisible(_isNearPickup);

                if (_isNearPickup && interactPressed)
                {
                    _carrying = true;
                    _isNearPickup = false;
                    SetHighlightVisible(false);
                    if (_grabClip != null) AudioSource.PlayClipAtPoint(_grabClip, _plugObject.position, 0.85f);
                }
            }
            else
            {
                _isNearPickup = false;
                _bobPhase += Time.deltaTime * 10f;
                Vector3 targetPos = _player.transform.position
                    + _player.transform.forward * _mouthForwardOffset
                    + Vector3.up * (_mouthHeightOffset + Mathf.Sin(_bobPhase) * 0.03f);
                Quaternion desiredRot = _player.transform.rotation * _plugVisualToObjectOffset;

                _plugObject.position = Vector3.Lerp(_plugObject.position, targetPos, Time.deltaTime * 22f);
                _plugObject.rotation = Quaternion.Slerp(_plugObject.rotation, desiredRot, Time.deltaTime * 22f);

                if (_socketTarget != null)
                {
                    float sockDist = Vector3.Distance(_player.transform.position, _socketTarget.position);
                    _isNearSocket = sockDist <= _plugRadius + 0.6f;
                    if (sockDist <= _plugRadius || (_isNearSocket && interactPressed))
                    {
                        CompletePlugIn();
                    }
                }
                else
                {
                    _isNearSocket = false;
                }
            }

            UpdateCordCurve();
        }

        private void CompletePlugIn()
        {
            _carrying = false;
            _pluggedIn = true;
            _isNearPickup = false;
            _isNearSocket = false;
            SetHighlightVisible(false);

            if (_socketTarget != null)
            {
                _plugObject.position = _socketTarget.position;
                _plugObject.rotation = _socketTarget.rotation * Quaternion.Euler(_plugInsertRotationOffset) * _plugVisualToObjectOffset;
            }
            else
            {
                _plugObject.rotation = _plugHomeRot;
            }

            if (_socketLedRenderer != null && _solvedLedMat != null)
            {
                _socketLedRenderer.sharedMaterial = _solvedLedMat;
            }

            if (_cordLine != null && _poweredCordMat != null)
            {
                _cordLine.sharedMaterial = _poweredCordMat;
            }

            if (_plugInClip != null) AudioSource.PlayClipAtPoint(_plugInClip, _plugObject.position, 0.95f);
            if (_vfxPool == null) _vfxPool = FindAnyObjectByType<GoreVfxPool>();
            _vfxPool?.SpawnSparks(_plugObject.position, 14);

            if (_poweredGate != null) StartCoroutine(OpenGateRoutine(_poweredGate.transform, _gateSlideHeight));
            OnPluggedIn?.Invoke();
        }

        private static IEnumerator OpenGateRoutine(Transform gate, float height)
        {
            Vector3 a = gate.localPosition;
            Vector3 b = a + Vector3.up * height;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 1.4f;
                gate.localPosition = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)));
                yield return null;
            }
        }

        private void UpdateCordCurve()
        {
            if (_cordLine == null || _cordAnchor == null || _plugObject == null) return;
            if (_cordLine.positionCount != _cordSegments) _cordLine.positionCount = _cordSegments;

            Vector3 a = _cordAnchor.position;
            Vector3 bootLocalInObj = Quaternion.Inverse(_plugVisualToObjectOffset) * _bootLocalOffset;
            Vector3 b = _plugObject.TransformPoint(bootLocalInObj);
            float sag = _pluggedIn ? 0.14f : 0.28f;

            for (int i = 0; i < _cordSegments; i++)
            {
                float t = i / (float)(_cordSegments - 1);
                Vector3 p = Vector3.Lerp(a, b, t);
                p.y -= Mathf.Sin(t * Mathf.PI) * sag;
                if (i > 0 && i < _cordSegments - 1 && p.y < 0.04f)
                {
                    p.y = 0.04f;
                }

                _cordLine.SetPosition(i, p);
            }
        }
    }
}
