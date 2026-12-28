using System;
using System.Collections;
using UnityEngine;

namespace HamsterEscape.GameSystems
{
    public sealed class DeathManager : MonoBehaviour
    {
        private const string PrefPrefix = "SqueakOut_Death_";

        [SerializeField] private SqueakPlayer _player;
        [SerializeField] private SqueakCameraRig _camera;
        [SerializeField] private GameObject _pancakeVisualPrefab;
        [SerializeField] private GoreVfxPool _vfxPool;
        [SerializeField] private AudioSource _sfxSource;
        [SerializeField] private AudioClip _deathSplatClip;
        [SerializeField] private AudioClip _scaredSqueakClip;
        [SerializeField] private float _deathCameraSeconds = 1.65f;

        private readonly bool[] _discovered = new bool[DeathCatalog.TotalDeaths];
        private GameObject _activePancake;
        private bool _isDead;
        private DeathInfo _lastDeath;

        public bool IsDead => _isDead;
        public DeathInfo LastDeath => _lastDeath;
        public int DiscoveredCount { get; private set; }

        public event Action<DeathInfo, int, int> DeathTriggered;
        public event Action<DeathInfo> DeathOverlayReady;
        public event Action RespawnCompleted;

        public void Configure(
            SqueakPlayer player, SqueakCameraRig cam, GoreVfxPool vfxPool,
            GameObject pancakeVisualPrefab = null, AudioSource sfxSource = null,
            AudioClip deathSplatClip = null, AudioClip scaredSqueakClip = null)
        {
            _player = player;
            _camera = cam;
            _vfxPool = vfxPool;
            _pancakeVisualPrefab = pancakeVisualPrefab;
            _sfxSource = sfxSource;
            _deathSplatClip = deathSplatClip;
            _scaredSqueakClip = scaredSqueakClip;
            LoadDiscovered();
        }

        private void Awake()
        {
            LoadDiscovered();
            if (_player == null) _player = FindAnyObjectByType<SqueakPlayer>();
            if (_camera == null) _camera = FindAnyObjectByType<SqueakCameraRig>();
            if (_vfxPool == null) _vfxPool = FindAnyObjectByType<GoreVfxPool>();
        }

        public bool HasDiscovered(DeathId id)
        {
            int idx = (int)id;
            return idx >= 0 && idx < _discovered.Length && _discovered[idx];
        }

        public void TriggerDeath(DeathId id, Vector3 impactPoint, AudioClip customSfx = null)
        {
            if (_isDead) return;
            _isDead = true;
            _lastDeath = DeathCatalog.Get(id);

            int idx = (int)id;
            if (idx >= 0 && idx < _discovered.Length && !_discovered[idx])
            {
                _discovered[idx] = true;
                DiscoveredCount++;
                PlayerPrefs.SetInt(PrefPrefix + idx, 1);
                PlayerPrefs.Save();
            }

            if (_player != null) _player.SetLocked(true);

            if (_vfxPool != null && _lastDeath.UseBloodBurst)
            {
                _vfxPool.SpawnBloodDeathBurst(impactPoint, _lastDeath.UseSootBurst);
            }

            // Always hide normal Kittu & swap to the splashed hamster model in a crimson blood pool!
            if (_player != null && _pancakeVisualPrefab != null)
            {
                if (_player.VisualRoot != null) _player.VisualRoot.gameObject.SetActive(false);
                if (_activePancake != null) Destroy(_activePancake);
                _activePancake = Instantiate(
                    _pancakeVisualPrefab,
                    new Vector3(_player.transform.position.x, 0.065f, _player.transform.position.z),
                    Quaternion.Euler(0f, _player.transform.eulerAngles.y, 0f));
                _activePancake.SetActive(true);
            }
            else if (_player != null && _player.VisualRoot != null)
            {
                _player.VisualRoot.gameObject.SetActive(false);
            }

            if (_sfxSource != null)
            {
                AudioClip main = customSfx != null ? customSfx : _deathSplatClip;
                if (main != null) _sfxSource.PlayOneShot(main);
                if (_scaredSqueakClip != null) _sfxSource.PlayOneShot(_scaredSqueakClip, 0.7f);
            }

            if (_camera != null && _player != null)
            {
                _camera.AddShake(0.42f, 0.5f);
                Vector3 zoomFrom = _player.transform.position + new Vector3(1.1f, 1.35f, -1.65f);
                _camera.SetCutsceneShot(zoomFrom, _player.transform.position + Vector3.up * 0.25f, 0.35f, true);
            }

            DeathTriggered?.Invoke(_lastDeath, DiscoveredCount, DeathCatalog.TotalDeaths);
            StartCoroutine(DeathVignetteRoutine());
        }

        private IEnumerator DeathVignetteRoutine()
        {
            yield return new WaitForSecondsRealtime(_deathCameraSeconds);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            DeathOverlayReady?.Invoke(_lastDeath);
        }

        public void RetryCheckpoint()
        {
            if (_activePancake != null)
            {
                Destroy(_activePancake);
                _activePancake = null;
            }

            if (_player != null)
            {
                if (_player.VisualRoot != null) _player.VisualRoot.gameObject.SetActive(true);
                _player.Respawn();
            }

            _camera?.ExitCutscene();
            _isDead = false;
            if (!Application.isMobilePlatform)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            RespawnCompleted?.Invoke();
        }

        private void LoadDiscovered()
        {
            DiscoveredCount = 0;
            for (int i = 0; i < _discovered.Length; i++)
            {
                bool found = PlayerPrefs.GetInt(PrefPrefix + i, 0) == 1;
                _discovered[i] = found;
                if (found) DiscoveredCount++;
            }
        }
    }
}
