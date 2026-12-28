using UnityEngine;
using UnityEngine.UI;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Drives Scene 3B (Silent TV Shelf) stealth scare loop:
    /// CRT TV static flash checks horizontal line-of-sight blocked by Spice_Box_Shield;
    /// StealthNoiseZone spikes fear when running on foil bags; 100% triggers Death #9 (Heart Attack)!
    /// </summary>
    public sealed class FearMeter : MonoBehaviour
    {
        [SerializeField] private Transform _tvTransform;
        [SerializeField] private GameObject _staticScreen;
        [SerializeField] private Light _tvGlow;
        [SerializeField] private Light _redLed;
        [SerializeField] private AudioSource _staticAudio;
        [SerializeField] private Text _warningText;
        [SerializeField] private GameObject _fearBarRoot;
        [SerializeField] private Image _fearBarFill;
        [SerializeField] private float _scareRadius = 11.5f;
        [SerializeField] private float _flashInterval = 3.2f;
        [SerializeField] private float _flashDuration = 1.25f;
        [SerializeField] private float _flashFearRate = 0.65f;
        [SerializeField] private float _coolRate = 0.45f;

        private GameSystems.SqueakPlayer _player;
        private DeathRegistry _deaths;
        private float _fear;
        private float _noiseBuffer;
        private bool _disabled;

        public bool IsDisabled => _disabled;
        public float NormalizedFear => _fear;
        public bool IsFlashing => !_disabled && (Time.time % _flashInterval) < _flashDuration;

        public void Configure(
            Transform tvTransform, GameObject staticScreen, Light tvGlow, Light redLed,
            AudioSource staticAudio, AudioClip staticClip, Text warningText,
            GameObject fearBarRoot, Image fearBarFill)
        {
            _tvTransform = tvTransform;
            _staticScreen = staticScreen;
            _tvGlow = tvGlow;
            _redLed = redLed;
            _staticAudio = staticAudio;
            _warningText = warningText;
            _fearBarRoot = fearBarRoot;
            _fearBarFill = fearBarFill;
            if (_staticAudio != null && staticClip != null)
            {
                _staticAudio.clip = staticClip;
                _staticAudio.loop = true;
                _staticAudio.volume = 0f;
                _staticAudio.Play();
            }
        }

        public void AddNoiseFear(float amount)
        {
            if (_disabled) return;
            _noiseBuffer = Mathf.Clamp01(_noiseBuffer + amount);
        }

        public void DisableScare()
        {
            _disabled = true;
            _fear = 0f;
            _noiseBuffer = 0f;
            if (_staticScreen != null) _staticScreen.SetActive(false);
            if (_tvGlow != null) _tvGlow.enabled = false;
            if (_redLed != null) _redLed.color = new Color(0.24f, 0.92f, 0.42f);
            if (_staticAudio != null) _staticAudio.volume = 0f;
            if (_fearBarRoot != null) _fearBarRoot.SetActive(false);
            if (_warningText != null) _warningText.text = string.Empty;
        }

        private void Awake()
        {
            _player = FindAnyObjectByType<GameSystems.SqueakPlayer>();
            _deaths = FindAnyObjectByType<DeathRegistry>();
        }

        private bool HasLos()
        {
            if (_tvTransform == null || _player == null) return false;
            Vector3 from = _tvTransform.position + (_tvTransform.forward * -0.65f) + Vector3.up * 0.7f;
            Vector3 to = _player.transform.position + Vector3.up * 0.35f;
            if (Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            {
                Transform ht = hit.transform;
                if (ht == _player.transform || ht.IsChildOf(_player.transform)) return true;
                if (ht == _tvTransform || ht.IsChildOf(_tvTransform)) return true;
                return false;
            }
            return true;
        }

        private void Update()
        {
            if (_disabled || _player == null || Time.timeScale <= 0f) return;

            bool flashing = IsFlashing;
            if (_staticScreen != null && _staticScreen.activeSelf != flashing) _staticScreen.SetActive(flashing);
            if (_tvGlow != null) _tvGlow.enabled = flashing;
            if (_staticAudio != null) _staticAudio.volume = Mathf.MoveTowards(_staticAudio.volume, flashing ? 0.30f : 0f, Time.deltaTime * 3f);

            float dist = _tvTransform != null ? Vector3.Distance(_player.transform.position, _tvTransform.position) : 999f;
            bool inZone = dist <= _scareRadius;
            bool flashHit = inZone && flashing && HasLos() && !_player.IsSneaking && !SafeCoverZone.IsPlayerSheltered(_player);

            if (flashHit || _noiseBuffer > 0.001f)
            {
                _fear = Mathf.Clamp01(_fear + (flashHit ? _flashFearRate * Time.deltaTime : 0f) + _noiseBuffer);
                _noiseBuffer = 0f;
            }
            else
            {
                _fear = Mathf.Clamp01(_fear - _coolRate * Time.deltaTime);
            }

            if (_fearBarRoot != null) _fearBarRoot.SetActive(inZone && _fear > 0.02f);
            if (_fearBarFill != null)
            {
                _fearBarFill.fillAmount = _fear;
                _fearBarFill.color = Color.Lerp(new Color(0.98f, 0.84f, 0.24f), new Color(0.96f, 0.12f, 0.16f), _fear);
            }

            if (_warningText != null && inZone)
            {
                if (flashHit) _warningText.text = "TV FLASH! HOLD [C] TO SNEAK!";
                else if (_fear > 0.25f && !_player.IsSneaking) _warningText.text = "LOUD FOIL! HOLD [C] TO SNEAK!";
                else if (_warningText.text.Contains("SNEAK")) _warningText.text = string.Empty;
            }

            if (_fear >= 1f)
            {
                _fear = 0f;
                if (_deaths == null) _deaths = FindAnyObjectByType<DeathRegistry>();
                _deaths?.TriggerUniqueDeath(DeathRegistry.StoryDeathId.HeartAttack, _player.transform.position);
            }
        }
    }
}
