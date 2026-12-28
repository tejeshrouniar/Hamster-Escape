using UnityEngine;

namespace HamsterEscape.GameSystems
{
    [RequireComponent(typeof(Collider))]
    public sealed class FallingBookTrap : HazardBase
    {
        [SerializeField] private Transform _bookOrBar;
        [SerializeField] private CardboardChewSystem _sideSupportStrut;
        [SerializeField] private float _fallDropY = 1.65f;
        [SerializeField] private float _fallSpeed = 12f;

        private Vector3 _targetPos;
        private bool _triggered;
        private bool _safeBridge;

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.Bookmark;
            GetComponent<Collider>().isTrigger = true;
            if (_bookOrBar != null) _targetPos = _bookOrBar.position + Vector3.down * _fallDropY;
        }

        private void Update()
        {
            if (!_triggered && _sideSupportStrut != null && _sideSupportStrut.IsChewedOpen)
            {
                _triggered = true;
                _safeBridge = true;
            }

            if (_triggered && _bookOrBar != null)
            {
                _bookOrBar.position = Vector3.MoveTowards(_bookOrBar.position, _targetPos, _fallSpeed * Time.deltaTime);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_safeBridge) return;
            if (other.TryGetComponent(out SqueakPlayer player))
            {
                _triggered = true;
                KillPlayer(player, player.transform.position);
            }
        }
    }
}
