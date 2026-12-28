using UnityEngine;

namespace HamsterEscape.GameSystems
{
    [RequireComponent(typeof(Collider))]
    public sealed class FallingBookTrap : HazardBase
    {
        [SerializeField] private Transform _bookOrBar;
        [SerializeField] private CardboardChewSystem _sideSupportStrut;
        [SerializeField] private GameObject[] _hazardsToDisable;
        [SerializeField] private float _fallDropY = 1.56f;
        [SerializeField] private float _fallSpeed = 12f;

        private Vector3 _targetPos;
        private Quaternion _targetRot;
        private bool _triggered;
        private bool _safeBridge;
        private bool _landed;

        public void Configure(
            Transform bookOrBar, CardboardChewSystem sideSupportStrut, AudioClip sfx,
            float fallDropY = 1.56f, GameObject[] hazardsToDisable = null)
        {
            _bookOrBar = bookOrBar;
            _sideSupportStrut = sideSupportStrut;
            _deathSfx = sfx;
            _fallDropY = fallDropY;
            _hazardsToDisable = hazardsToDisable;
            if (_bookOrBar != null)
            {
                _targetPos = _bookOrBar.position + Vector3.down * _fallDropY;
                _targetRot = Quaternion.Euler(90f, 0f, 90f);
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.Bookmark;
            GetComponent<Collider>().isTrigger = true;
            if (_bookOrBar != null)
            {
                _targetPos = _bookOrBar.position + Vector3.down * _fallDropY;
                _targetRot = Quaternion.Euler(90f, 0f, 90f);
            }
        }

        private void Update()
        {
            if (!_triggered && _sideSupportStrut != null && _sideSupportStrut.IsChewedOpen)
            {
                _triggered = true;
                _safeBridge = true;
                if (_bookOrBar != null)
                {
                    _targetPos = new Vector3(_bookOrBar.position.x, 0.14f, _bookOrBar.position.z);
                    _targetRot = Quaternion.Euler(90f, 0f, 90f);
                }
            }

            if (_triggered && _bookOrBar != null && !_landed)
            {
                _bookOrBar.position = Vector3.MoveTowards(_bookOrBar.position, _targetPos, _fallSpeed * Time.deltaTime);
                _bookOrBar.rotation = Quaternion.RotateTowards(_bookOrBar.rotation, _targetRot, 240f * Time.deltaTime);
                if (Vector3.Distance(_bookOrBar.position, _targetPos) < 0.02f)
                {
                    _bookOrBar.position = _targetPos;
                    _bookOrBar.rotation = _targetRot;
                    _landed = true;
                    if (_hazardsToDisable != null)
                    {
                        for (int i = 0; i < _hazardsToDisable.Length; i++)
                        {
                            if (_hazardsToDisable[i] != null) _hazardsToDisable[i].SetActive(false);
                        }
                    }

                    _vfxPool?.SpawnCardboardCrumbs(_targetPos + Vector3.up * 0.1f, 18);
                    if (_deathSfx != null && TryGetComponent(out AudioSource src)) src.PlayOneShot(_deathSfx, 0.90f);
                    else if (_deathSfx != null) AudioSource.PlayClipAtPoint(_deathSfx, _targetPos, 0.90f);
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
