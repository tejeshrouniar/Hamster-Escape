using HamsterEscape.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HamsterEscape.ThreeD
{
    /// <summary>
    /// Working 3D hamster wheel power puzzle!
    /// Walk near the wheel, press [E] to hop inside, hold [W/A/D] to spin the ribbed drum.
    /// Reaching 100% charge powers open the linked Gate3D!
    /// </summary>
    public sealed class Wheel3D : MonoBehaviour
    {
        [SerializeField] private Transform _wheelDrum;
        [SerializeField] private Gate3D _linkedGate;
        [SerializeField] private float _useDistance = 1.65f;
        [SerializeField] private float _chargeSeconds = 3.2f;
        [SerializeField] private Vector3 _riderSeatOffset = new Vector3(0f, -0.35f, 0f);

        private Hamster3DController _player;
        private Hamster3DCamera _cam;
        private float _charge;
        private bool _mounted;
        private bool _completed;

        public float Charge => _charge;
        public bool IsMounted => _mounted;
        public bool IsCompleted => _completed;

        public void Configure(Transform wheelDrum, Gate3D linkedGate, Hamster3DController player, Hamster3DCamera cam)
        {
            _wheelDrum = wheelDrum;
            _linkedGate = linkedGate;
            _player = player;
            _cam = cam;
        }

        private void Start()
        {
            if (_player == null) _player = FindAnyObjectByType<Hamster3DController>();
            if (_cam == null) _cam = FindAnyObjectByType<Hamster3DCamera>();
        }

        private void Update()
        {
            if (_player == null || Time.timeScale <= 0f) return;

            var kb = Keyboard.current;
            bool interactPressed = (GameManager.Instance != null && GameManager.Instance.Input != null && GameManager.Instance.Input.InteractPressed) ||
                                   (kb != null && kb.eKey.wasPressedThisFrame);

            if (!_mounted)
            {
                if (_completed) return;
                float dist = Vector3.Distance(_player.transform.position, transform.position);
                if (dist <= _useDistance && interactPressed)
                {
                    Mount();
                }
                return;
            }

            // Exit on E or Space.
            bool jumpExit = kb != null && kb.spaceKey.wasPressedThisFrame;
            if (interactPressed || jumpExit)
            {
                Dismount();
                return;
            }

            // Keep Kittu seated inside the spinning wheel drum!
            Vector3 seatWorld = transform.position + _riderSeatOffset;
            CharacterController cc = _player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            _player.transform.position = seatWorld;
            _player.transform.rotation = transform.rotation;
            if (cc != null) cc.enabled = true;

            bool running = kb != null && (kb.wKey.isPressed || kb.aKey.isPressed || kb.dKey.isPressed ||
                                          kb.upArrowKey.isPressed || kb.leftArrowKey.isPressed || kb.rightArrowKey.isPressed);
            if (!running && GameManager.Instance != null && GameManager.Instance.Input != null)
            {
                running = GameManager.Instance.Input.Move.sqrMagnitude > 0.1f;
            }

            if (running)
            {
                if (_wheelDrum != null)
                {
                    _wheelDrum.Rotate(0f, 0f, -340f * Time.deltaTime, Space.Self);
                }

                _charge = Mathf.Clamp01(_charge + Time.deltaTime / Mathf.Max(0.5f, _chargeSeconds));
                _cam?.AddShake(0.015f, 0.08f);

                if (_charge >= 1f)
                {
                    _completed = true;
                    _linkedGate?.OpenGate();
                    Dismount();
                }
            }
            else
            {
                _charge = Mathf.Max(0f, _charge - 0.12f * Time.deltaTime);
            }
        }

        private void Mount()
        {
            _mounted = true;
            _player.SetRooted(true);
            GameManager.Instance?.NotifyCaption("Hold [W/A/D] to spin wheel! [E] to exit");
        }

        private void Dismount()
        {
            _mounted = false;
            _player.SetRooted(false);
            CharacterController cc = _player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            _player.transform.position = transform.position + transform.forward * -1.1f + Vector3.up * 0.15f;
            if (cc != null) cc.enabled = true;
        }
    }
}
