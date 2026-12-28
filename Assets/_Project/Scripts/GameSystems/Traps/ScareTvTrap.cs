using UnityEngine;

namespace HamsterEscape.GameSystems
{
    public sealed class ScareTvTrap : HazardBase
    {
        [SerializeField] private float _scareRadius = 4.8f;
        [SerializeField] private float _fearFillRate = 0.6f;
        [SerializeField] private float _fearCoolRate = 0.4f;
        [SerializeField] private float _flashInterval = 3.2f;
        [SerializeField] private float _flashDuration = 1.1f;
        [SerializeField] private Light _tvGlow;
        [SerializeField] private GameObject _staticScreen;

        private SqueakPlayer _player;
        private float _fear;

        public float NormalizedFear => _fear;
        public bool IsFlashing => (Time.time % _flashInterval) < _flashDuration;

        public void ConfigureVisual(Light tvGlow, GameObject staticScreen)
        {
            _tvGlow = tvGlow;
            _staticScreen = staticScreen;
        }

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.HeartAttack;
            _respectOverheadCover = true;
            _player = FindAnyObjectByType<SqueakPlayer>();
        }

        private void Update()
        {
            if (_player == null || _player.IsLocked || Time.timeScale <= 0f) return;

            bool flashing = IsFlashing;
            if (_tvGlow != null) _tvGlow.enabled = flashing;
            if (_staticScreen != null && _staticScreen.activeSelf != flashing) _staticScreen.SetActive(flashing);

            float dist = Vector3.Distance(_player.transform.position, transform.position);
            bool threatened = flashing && dist <= _scareRadius && !_player.IsSneaking && !IsPlayerUnderCover(_player.transform);

            _fear = Mathf.Clamp01(_fear + (threatened ? _fearFillRate : -_fearCoolRate) * Time.deltaTime);
            if (_fear >= 1f)
            {
                _fear = 0f;
                KillPlayer(_player, _player.transform.position);
            }
        }
    }
}
