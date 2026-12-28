using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Map 9 (KitchenBlender) escape mechanism:
    /// Chewing open the cardboard plug latch cuts power to the spinning Blender,
    /// switches alarm lighting Red -> Green, and lowers the reinforced exit gate!
    /// </summary>
    public sealed class SqueakPowerLatch : MonoBehaviour
    {
        [SerializeField] private CardboardChewSystem _plugLatch;
        [SerializeField] private BlenderTrap _blender;
        [SerializeField] private Transform _exitGate;
        [SerializeField] private Light _alarmLight;
        [SerializeField] private AudioClip _powerDownClip;
        [SerializeField] private float _gateDropY = 2.4f;
        [SerializeField] private float _gateSpeed = 3.2f;

        private Vector3 _gateTargetPos;
        private bool _poweredDown;

        public void Configure(
            CardboardChewSystem plugLatch, BlenderTrap blender, Transform exitGate,
            Light alarmLight, AudioClip powerDownClip, float gateDropY = 2.4f)
        {
            _plugLatch = plugLatch;
            _blender = blender;
            _exitGate = exitGate;
            _alarmLight = alarmLight;
            _powerDownClip = powerDownClip;
            _gateDropY = gateDropY;
            if (_exitGate != null) _gateTargetPos = _exitGate.position + Vector3.down * _gateDropY;
        }

        private void Awake()
        {
            if (_exitGate != null) _gateTargetPos = _exitGate.position + Vector3.down * _gateDropY;
        }

        private void Update()
        {
            if (!_poweredDown && _plugLatch != null && _plugLatch.IsChewedOpen)
            {
                _poweredDown = true;
                if (_blender != null) _blender.SetPowered(false);
                if (_alarmLight != null) _alarmLight.color = new Color(0.24f, 0.96f, 0.42f);
                if (_powerDownClip != null) AudioSource.PlayClipAtPoint(_powerDownClip, transform.position, 0.9f);
            }

            if (_poweredDown && _exitGate != null)
            {
                _exitGate.position = Vector3.MoveTowards(_exitGate.position, _gateTargetPos, _gateSpeed * Time.deltaTime);
            }
        }
    }
}
