using UnityEngine;
using UnityEngine.UI;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Drives Scene 3B (Silent TV Shelf) stealth scare loop:
    /// CRT TV static flash checks horizontal XZ line-of-sight blocked by Spice_Box_Shield
    /// (immune to PP_VintageTV.fbx unbaked -90 deg X import rotation!);
    /// StealthNoiseZone spikes fear when running on foil bags; 100% triggers Death #9 (Heart Attack)!
    /// </summary>
    public sealed class FearMeter : MonoBehaviour
    {
        [SerializeField] private Transform _tvTransform;
        [SerializeField] private Vector3 _tvForwardLocal = Vector3.zero;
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
        private bool _isPlayerInDanger;

        public bool IsDisabled => _disabled;
        public float NormalizedFear => _fear;
        public bool IsFlashing => !_disabled && (Time.time % Mathf.Max(0.5f, _flashInterval)) < _flashDuration;
        public bool IsPlayerInDanger => _isPlayerInDanger;

        public void Configure(
            Transform tvTransform, GameObject staticScreen, Light tvGlow, Light redLed,
            AudioSource staticAudio, AudioClip staticClip, Text warningText,
            GameObject fearBarRoot, Image fearBarFill, Vector3? tvForwardLocal = null)
        {
            _tvTransform = tvTransform;
            if (tvForwardLocal.HasValue) _tvForwardLocal = tvForwardLocal.Value;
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
            _isPlayerInDanger = false;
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

            Vector3 tvCenter = _tvTransform.position + Vector3.up * 0.7f;
            Vector3 playerChest = _player.transform.position + Vector3.up * 0.35f;
            Vector3 flatToPlayer = playerChest - tvCenter;
            flatToPlayer.y = 0f;

            float horizDist = flatToPlayer.magnitude;
            if (horizDist <= 0.72f) return true;
            Vector3 flatDir = flatToPlayer / horizDist;

            // Optional facing-cone guard if explicitly configured in Inspector / Wave 3.
            if (_tvForwardLocal.sqrMagnitude > 0.01f)
            {
                Vector3 tvFwd = _tvTransform.TransformDirection(_tvForwardLocal);
                tvFwd.y = 0f;
                if (tvFwd.sqrMagnitude > 0.001f && Vector3.Dot(tvFwd.normalized, flatDir) < 0.05f)
                {
                    return false;
                }
            }

            // Step outward horizontally along XZ toward the player so the ray never dives into the floor.
            Vector3 from = tvCenter + flatDir * 0.65f;
            if (Physics.Linecast(from, playerChest, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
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
            if (_disabled || _player == null || Time.timeScale <= 0f)
            {
                _isPlayerInDanger = false;
                return;
            }

            bool flashing = IsFlashing;
            if (_staticScreen != null && _staticScreen.activeSelf != flashing) _staticScreen.SetActive(flashing);
            if (_tvGlow != null) _tvGlow.enabled = flashing;
            if (_staticAudio != null) _staticAudio.volume = Mathf.MoveTowards(_staticAudio.volume, flashing ? 0.30f : 0f, Time.deltaTime * 3f);

            float dist = _tvTransform != null ? Vector3.Distance(_player.transform.position, _tvTransform.position) : 999f;
            bool inZone = dist <= _scareRadius;
            bool flashHit = inZone && flashing && HasLos() && !_player.IsSneaking && !SafeCoverZone.IsPlayerSheltered(_player);
            _isPlayerInDanger = flashHit;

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
                if (flashHit)
                {
                    _warningText.text = Application.isMobilePlatform
                        ? "TV FLASH! HOLD DUCK TO SNEAK!"
                        : "TV FLASH! HOLD [C] TO SNEAK!";
                }
                else if (_fear > 0.25f && !_player.IsSneaking)
                {
                    _warningText.text = Application.isMobilePlatform
                        ? "LOUD FOIL! HOLD DUCK TO SNEAK!"
                        : "LOUD FOIL! HOLD [C] TO SNEAK!";
                }
                else if (_warningText.text.Contains("SNEAK"))
                {
                    _warningText.text = string.Empty;
                }
            }

            if (_fear >= 1f)
            {
                _fear = 0f;
                _isPlayerInDanger = false;
                if (_deaths == null) _deaths = FindAnyObjectByType<DeathRegistry>();
                _deaths?.TriggerUniqueDeath(DeathRegistry.StoryDeathId.HeartAttack, _player.transform.position);
            }
        }
    }
}
