using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Fully working interactive Hamster Wheel Launcher (Map 3: SpinZone)!
    /// Walk near -> [E] to mount -> hold [W/A/D] to spin -> press [SPACE] in GREEN zone
    /// to launch safely onto the exit tunnel platform! Overshoot into RED -> Ceiling Fan splat!
    /// </summary>
    public sealed class SqueakWheel : HazardBase
    {
        [SerializeField] private Transform _wheelDrum;
        [SerializeField] private Transform _landingTarget;
        [SerializeField] private Transform _fanImpactTarget;
        [SerializeField] private SqueakPlayer _player;
        [SerializeField] private GameObject _gaugeRoot;
        [SerializeField] private Image _gaugeFill;
        [SerializeField] private RectTransform _gaugeNeedle;
        [SerializeField] private Text _promptText;
        [SerializeField] private float _useDistance = 2.1f;
        [SerializeField] private float _safeMin = 0.45f;
        [SerializeField] private float _safeMax = 0.78f;

        private bool _mounted;
        private bool _launching;
        private float _charge;
        private CharacterController _playerCc;

        public void Configure(
            Transform wheelDrum, Transform landingTarget, Transform fanImpactTarget,
            SqueakPlayer player, GameObject gaugeRoot, Image gaugeFill, Text promptText, AudioClip spinSfx,
            RectTransform gaugeNeedle = null)
        {
            _wheelDrum = wheelDrum;
            _landingTarget = landingTarget;
            _fanImpactTarget = fanImpactTarget;
            _player = player;
            _gaugeRoot = gaugeRoot;
            _gaugeFill = gaugeFill;
            _gaugeNeedle = gaugeNeedle;
            _promptText = promptText;
            _deathSfx = spinSfx;
        }

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.OrbitalSplat;
            if (_player == null) _player = FindAnyObjectByType<SqueakPlayer>();
            if (_player != null) _player.TryGetComponent(out _playerCc);
        }

        private void Update()
        {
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
                    if (near) _promptText.text = "[E] RUN WHEEL";
                    else if (_promptText.text == "[E] RUN WHEEL") _promptText.text = string.Empty;
                }

                if (_gaugeRoot != null) _gaugeRoot.SetActive(false);
                if (near && ePressed) Mount();
                return;
            }

            if (ePressed) { Dismount(); return; }

            // Hold player neatly inside the spinning drum bottom!
            if (_playerCc != null) _playerCc.enabled = false;
            _player.transform.position = transform.position + new Vector3(0f, 0.24f, 0f);
            _player.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            if (_playerCc != null) _playerCc.enabled = true;

            bool spinning = kb != null && (kb.wKey.isPressed || kb.aKey.isPressed || kb.dKey.isPressed ||
                                           kb.upArrowKey.isPressed || kb.leftArrowKey.isPressed || kb.rightArrowKey.isPressed);
            if (spinning) _charge = Mathf.Clamp01(_charge + Time.deltaTime * 0.58f);
            else _charge = Mathf.Max(0f, _charge - Time.deltaTime * 0.28f);

            if (_wheelDrum != null)
            {
                // SM_ExerciseWheel axle is local Z; rotated (0,90,0) aligns axle along world X -> rolls bottom track toward -Z as Kittu runs +Z!
                float speed = Mathf.Lerp(25f, 780f, _charge);
                _wheelDrum.Rotate(0f, 0f, speed * Time.deltaTime, Space.Self);
            }

            if (_gaugeRoot != null) _gaugeRoot.SetActive(true);
            if (_gaugeFill != null)
            {
                _gaugeFill.fillAmount = _charge;
                bool green = _charge >= _safeMin && _charge <= _safeMax;
                bool red = _charge > _safeMax;
                _gaugeFill.color = green
                    ? new Color(0.28f, 0.90f, 0.36f, 0.95f)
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
                _promptText.text = _charge >= _safeMin && _charge <= _safeMax
                    ? "NOW! [SPACE] LAUNCH!"
                    : "Hold [W] -> [SPACE] in GREEN!";
            }

            if (spacePressed)
            {
                if (_charge > _safeMax) StartCoroutine(LaunchToFan());
                else if (_charge >= _safeMin) StartCoroutine(LaunchSafe());
            }
        }

        private void Mount()
        {
            _mounted = true;
            _charge = 0.05f;
            _player.SetLocked(true);
        }

        private void Dismount()
        {
            _mounted = false;
            _charge = 0f;
            if (_gaugeRoot != null) _gaugeRoot.SetActive(false);
            if (_promptText != null) _promptText.text = string.Empty;
            if (_playerCc != null) _playerCc.enabled = false;
            _player.transform.position = transform.position + new Vector3(0f, 0.08f, -1.6f);
            if (_playerCc != null) _playerCc.enabled = true;
            _player.SetLocked(false);
        }

        private IEnumerator LaunchSafe()
        {
            _launching = true; _mounted = false;
            if (_gaugeRoot != null) _gaugeRoot.SetActive(false);
            if (_promptText != null) _promptText.text = string.Empty;
            Vector3 start = _player.transform.position;
            Vector3 end = _landingTarget != null ? _landingTarget.position : start + new Vector3(0f, 0.4f, 6.2f);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 1.35f;
                Vector3 p = Vector3.Lerp(start, end, t);
                p.y += Mathf.Sin(t * Mathf.PI) * 2.4f;
                if (_playerCc != null) _playerCc.enabled = false;
                _player.transform.position = p;
                if (_playerCc != null) _playerCc.enabled = true;
                yield return null;
            }

            _player.SetLocked(false);
            _launching = false;
        }

        private IEnumerator LaunchToFan()
        {
            _launching = true; _mounted = false;
            if (_gaugeRoot != null) _gaugeRoot.SetActive(false);
            if (_promptText != null) _promptText.text = string.Empty;
            Vector3 start = _player.transform.position;
            Vector3 fanPos = _fanImpactTarget != null ? _fanImpactTarget.position : start + Vector3.up * 3.0f;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * 3.2f;
                if (_playerCc != null) _playerCc.enabled = false;
                _player.transform.position = Vector3.Lerp(start, fanPos, t);
                if (_playerCc != null) _playerCc.enabled = true;
                yield return null;
            }

            _launching = false;
            KillPlayer(_player, new Vector3(transform.position.x, 0.05f, transform.position.z));
        }
    }
}
