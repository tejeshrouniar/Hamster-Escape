using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Tilting Hamster Wheel Launcher (Scene 1B Seesaw Wheel &amp; Scene 4 Final Window Launch).
    /// Requires tilt counterweight fixed (unless requireTiltFix=false) AND green-zone release
    /// to arc safely onto the Bath Sponge / Birthday Bowl; wrong tilt or red-zone release -> Death #3!
    /// </summary>
    public sealed class WheelLauncherPuzzle : MonoBehaviour
    {
        [SerializeField] private bool _requireTiltFix = true;
        [SerializeField] private bool _tiltFixed;
        [SerializeField] private Transform _wheelDrum;
        [SerializeField] private Transform _seesawPivot;
        [SerializeField] private Vector3 _tiltedBadEuler = new Vector3(0f, 0f, 24f);
        [SerializeField] private Vector3 _fixedGoodEuler = Vector3.zero;
        [SerializeField] private Transform _landingTarget;
        [SerializeField] private Transform _fanImpactTarget;
        [SerializeField] private GameObject _gaugeRoot;
        [SerializeField] private Image _gaugeFill;
        [SerializeField] private RectTransform _gaugeNeedle;
        [SerializeField] private Text _promptText;
        [SerializeField] private AudioClip _spinSfx;
        [SerializeField] private float _useDistance = 2.4f;
        [SerializeField] private float _safeMin = 0.45f;
        [SerializeField] private float _safeMax = 0.78f;
        [SerializeField] private float _arcHeight = 3.2f;

        public UnityEvent OnSafeLaunchLanded = new UnityEvent();

        private GameSystems.SqueakPlayer _player;
        private CharacterController _cc;
        private DeathRegistry _deaths;
        private bool _mounted;
        private bool _launching;
        private float _charge;

        public bool IsTiltFixed => _tiltFixed;

        public void Configure(
            bool requireTiltFix, Transform wheelDrum, Transform seesawPivot,
            Transform landingTarget, Transform fanImpactTarget,
            GameObject gaugeRoot, Image gaugeFill, RectTransform gaugeNeedle, Text promptText,
            AudioClip spinSfx, float arcHeight = 3.2f)
        {
            _requireTiltFix = requireTiltFix;
            _tiltFixed = !requireTiltFix;
            _wheelDrum = wheelDrum;
            _seesawPivot = seesawPivot;
            _landingTarget = landingTarget;
            _fanImpactTarget = fanImpactTarget;
            _gaugeRoot = gaugeRoot;
            _gaugeFill = gaugeFill;
            _gaugeNeedle = gaugeNeedle;
            _promptText = promptText;
            _spinSfx = spinSfx;
            _arcHeight = arcHeight;
            if (_seesawPivot != null)
            {
                _seesawPivot.localRotation = Quaternion.Euler(_tiltFixed ? _fixedGoodEuler : _tiltedBadEuler);
            }
        }

        public void SetTiltFixed(bool isFixed)
        {
            _tiltFixed = isFixed;
        }

        private void Awake()
        {
            _player = FindAnyObjectByType<GameSystems.SqueakPlayer>();
            if (_player != null) _player.TryGetComponent(out _cc);
            _deaths = FindAnyObjectByType<DeathRegistry>();
        }

        private void Update()
        {
            if (_seesawPivot != null)
            {
                Quaternion goal = Quaternion.Euler(_tiltFixed ? _fixedGoodEuler : _tiltedBadEuler);
                _seesawPivot.localRotation = Quaternion.Slerp(_seesawPivot.localRotation, goal, Time.deltaTime * 4.5f);
            }

            if (_player == null || _launching || Time.timeScale <= 0f) return;

            var kb = Keyboard.current;
            bool ePressed = kb != null && kb.eKey.wasPressedThisFrame;
            bool spacePressed = kb != null && kb.spaceKey.wasPressedThisFrame;

            if (!_mounted)
            {
                float d = Vector3.Distance(_player.transform.position, transform.position);
                bool near = d <= _useDistance && !_player.IsLocked;
                if (_promptText != null)
                {
                    if (near)
                    {
                        _promptText.text = (_requireTiltFix && !_tiltFixed)
                            ? "[E] RUN WHEEL (WARNING: TILTED AT BLADES!)"
                            : "[E] RUN WHEEL -> LAUNCH!";
                    }
                    else if (_promptText.text.Contains("WHEEL"))
                    {
                        _promptText.text = string.Empty;
                    }
                }

                if (_gaugeRoot != null && !near && _gaugeRoot.activeSelf) _gaugeRoot.SetActive(false);
                if (near && ePressed)
                {
                    _mounted = true;
                    _charge = 0.06f;
                    _player.SetLocked(true);
                }
                return;
            }

            if (ePressed)
            {
                _mounted = false;
                _charge = 0f;
                if (_gaugeRoot != null) _gaugeRoot.SetActive(false);
                if (_promptText != null) _promptText.text = string.Empty;
                if (_cc != null) _cc.enabled = false;
                _player.transform.position = transform.position + new Vector3(0f, 0.1f, -1.7f);
                if (_cc != null) _cc.enabled = true;
                _player.SetLocked(false);
                return;
            }

            if (_cc != null) _cc.enabled = false;
            _player.transform.position = transform.position + new Vector3(0f, 0.25f, 0f);
            _player.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            if (_cc != null) _cc.enabled = true;

            bool spinning = kb != null && (kb.wKey.isPressed || kb.aKey.isPressed || kb.dKey.isPressed || kb.upArrowKey.isPressed);
            _charge = spinning ? Mathf.Clamp01(_charge + Time.deltaTime * 0.56f) : Mathf.Max(0f, _charge - Time.deltaTime * 0.26f);

            if (_wheelDrum != null) _wheelDrum.Rotate(0f, 0f, Mathf.Lerp(28f, 800f, _charge) * Time.deltaTime, Space.Self);

            if (_gaugeRoot != null) _gaugeRoot.SetActive(true);
            if (_gaugeFill != null)
            {
                _gaugeFill.fillAmount = _charge;
                bool green = _charge >= _safeMin && _charge <= _safeMax;
                bool red = _charge > _safeMax;
                _gaugeFill.color = green
                    ? new Color(0.24f, 0.90f, 0.34f, 0.95f)
                    : (red ? new Color(0.92f, 0.10f, 0.14f, 0.95f) : new Color(0.98f, 0.80f, 0.24f, 0.95f));
            }
            if (_gaugeNeedle != null)
            {
                float halfW = 196f;
                if (_gaugeRoot != null && _gaugeRoot.TryGetComponent(out RectTransform rt)) halfW = rt.sizeDelta.x * 0.5f - 4f;
                _gaugeNeedle.anchoredPosition = new Vector2(Mathf.Lerp(-halfW, halfW, _charge), 0f);
            }
            if (_promptText != null)
            {
                _promptText.text = (_charge >= _safeMin && _charge <= _safeMax)
                    ? "NOW! [SPACE] LAUNCH!"
                    : "Hold [W] -> [SPACE] in GREEN!";
            }

            if (spacePressed)
            {
                if (_spinSfx != null) AudioSource.PlayClipAtPoint(_spinSfx, transform.position, 0.8f);
                if ((_requireTiltFix && !_tiltFixed) || _charge > _safeMax)
                {
                    StartCoroutine(LaunchIntoBlades());
                }
                else if (_charge >= _safeMin)
                {
                    StartCoroutine(LaunchToSponge());
                }
            }
        }

        private IEnumerator LaunchToSponge()
        {
            _launching = true; _mounted = false;
            if (_gaugeRoot != null) _gaugeRoot.SetActive(false);
            if (_promptText != null) _promptText.text = string.Empty;
            Vector3 start = _player.transform.position;
            Vector3 end = _landingTarget != null ? _landingTarget.position : start + transform.forward * 6.5f;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 1.15f;
                Vector3 p = Vector3.Lerp(start, end, t);
                p.y += Mathf.Sin(t * Mathf.PI) * _arcHeight;
                if (_cc != null) _cc.enabled = false;
                _player.transform.position = p;
                if (_cc != null) _cc.enabled = true;
                yield return null;
            }

            _player.SetLocked(false);
            _launching = false;
            OnSafeLaunchLanded?.Invoke();
        }

        private IEnumerator LaunchIntoBlades()
        {
            _launching = true; _mounted = false;
            if (_gaugeRoot != null) _gaugeRoot.SetActive(false);
            if (_promptText != null) _promptText.text = string.Empty;
            Vector3 start = _player.transform.position;
            Vector3 blade = _fanImpactTarget != null ? _fanImpactTarget.position : start + Vector3.up * 3.4f;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 3.0f;
                if (_cc != null) _cc.enabled = false;
                _player.transform.position = Vector3.Lerp(start, blade, t);
                if (_cc != null) _cc.enabled = true;
                yield return null;
            }

            _launching = false;
            if (_deaths == null) _deaths = FindAnyObjectByType<DeathRegistry>();
            _deaths?.TriggerUniqueDeath(DeathRegistry.StoryDeathId.OrbitalSplat, new Vector3(transform.position.x, transform.position.y + 0.05f, transform.position.z));
        }
    }
}
