using UnityEngine;

namespace HamsterEscape.GameSystems
{
    [RequireComponent(typeof(Collider))]
    public sealed class FallingBookTrap : HazardBase
    {
        [SerializeField] private Transform _bookOrBar;
        [SerializeField] private CardboardChewSystem _sideSupportStrut;
        [SerializeField] private float _fallDropY = 1.56f;
        [SerializeField] private float _fallSpeed = 12f;

        private Vector3 _targetPos;
        private bool _triggered;
        private bool _safeBridge;
        private bool _landed;

        public void Configure(Transform bookOrBar, CardboardChewSystem sideSupportStrut, AudioClip sfx, float fallDropY = 1.56f)
        {
            _bookOrBar = bookOrBar;
            _sideSupportStrut = sideSupportStrut;
            _deathSfx = sfx;
            _fallDropY = fallDropY;
            if (_bookOrBar != null) _targetPos = _bookOrBar.position + Vector3.down * _fallDropY;
        }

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
                if (_bookOrBar != null) _targetPos = _bookOrBar.position + Vector3.down * _fallDropY;
            }

            if (_triggered && _bookOrBar != null && !_landed)
            {
                _bookOrBar.position = Vector3.MoveTowards(_bookOrBar.position, _targetPos, _fallSpeed * Time.deltaTime);
                if (Vector3.Distance(_bookOrBar.position, _targetPos) < 0.01f)
                {
                    _landed = true;
                    _vfxPool?.SpawnCardboardCrumbs(_targetPos + Vector3.up * 0.1f, 14);
                    if (_deathSfx != null && TryGetComponent(out AudioSource src)) src.PlayOneShot(_deathSfx, 0.85f);
                    else if (_deathSfx != null) AudioSource.PlayClipAtPoint(_deathSfx, _targetPos, 0.85f);
                }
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
