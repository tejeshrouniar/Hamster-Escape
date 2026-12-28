using UnityEngine;
using UnityEngine.UI;

namespace HamsterEscape.GameSystems
{
    public sealed class ScareTvTrap : HazardBase
    {
        [SerializeField] private float _scareRadius = 11.5f;
        [SerializeField] private float _fearFillRate = 0.72f;
        [SerializeField] private float _fearCoolRate = 0.55f;
        [SerializeField] private float _flashInterval = 3.2f;
        [SerializeField] private float _flashDuration = 1.25f;
        [SerializeField] private Light _tvGlow;
        [SerializeField] private GameObject _staticScreen;
        [SerializeField] private Text _warningText;
        [SerializeField] private AudioSource _staticSource;

        private SqueakPlayer _player;
        private float _fear;

        public float NormalizedFear => _fear;
        public bool IsFlashing => (Time.time % _flashInterval) < _flashDuration;

        public void ConfigureVisual(Light tvGlow, GameObject staticScreen, Text warningText = null, AudioSource staticSource = null, AudioClip staticClip = null)
        {
            _tvGlow = tvGlow;
            _staticScreen = staticScreen;
            _warningText = warningText;
            _staticSource = staticSource;
            _deathSfx = staticClip;
            if (_staticSource != null && staticClip != null)
            {
                _staticSource.clip = staticClip;
                _staticSource.loop = true;
                _staticSource.volume = 0f;
                _staticSource.Play();
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.HeartAttack;
            _respectOverheadCover = true;
            _player = FindAnyObjectByType<SqueakPlayer>();
        }

        private bool HasLineOfSightToPlayer()
        {
            if (_player == null) return false;
            Vector3 from = transform.position + new Vector3(0.4f, 0.7f, 0f);
            Vector3 to = _player.transform.position + Vector3.up * 0.35f;
            if (Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            {
                Transform ht = hit.transform;
                if (ht == _player.transform || ht.IsChildOf(_player.transform)) return true;
                if (ht == transform || ht.IsChildOf(transform)) return true;
                return false; // Stealth wall cleanly blocks TV flash sightline!
            }
            return true;
        }

        private void Update()
        {
            if (_player == null || _player.IsLocked || Time.timeScale <= 0f) return;

            bool flashing = IsFlashing;
            if (_tvGlow != null) _tvGlow.enabled = flashing;
            if (_staticScreen != null && _staticScreen.activeSelf != flashing) _staticScreen.SetActive(flashing);
            if (_staticSource != null) _staticSource.volume = Mathf.MoveTowards(_staticSource.volume, flashing ? 0.34f : 0f, Time.deltaTime * 3.0f);

            float dist = Vector3.Distance(_player.transform.position, transform.position);
            bool inSight = flashing && dist <= _scareRadius && HasLineOfSightToPlayer();
            bool threatened = inSight && !_player.IsSneaking && !IsPlayerUnderCover(_player.transform);

            _fear = Mathf.Clamp01(_fear + (threatened ? _fearFillRate : -_fearCoolRate) * Time.deltaTime);

            if (_warningText != null)
            {
                if (threatened) _warningText.text = "TV FLASH! HOLD [C] TO SNEAK!";
                else if (inSight && _player.IsSneaking) _warningText.text = "SAFE (SNEAKING...)";
                else if (_warningText.text == "TV FLASH! HOLD [C] TO SNEAK!" || _warningText.text == "SAFE (SNEAKING...)") _warningText.text = string.Empty;
            }

            if (_fear >= 1f)
            {
                _fear = 0f;
                KillPlayer(_player, _player.transform.position);
            }
        }
    }
}
