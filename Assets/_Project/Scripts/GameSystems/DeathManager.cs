using System;
using System.Collections;
using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Plays the exact matching PF_Death_XX prefab (URP DeathFX shader + 4-phase animation),
    /// selective VFX burst (bones+skull on #3/#8/#9/#10, non-blood puffs/sparks on #2/#4/#5/#6/#7/#11/#12),
    /// comedic occlusion-safe death camera framing, and zero-reload checkpoint respawn.
    /// </summary>
    public sealed class DeathManager : MonoBehaviour
    {
        private const string PrefPrefix = "Kittu_Death_";

        [SerializeField] private SqueakPlayer _player;
        [SerializeField] private SqueakCameraRig _camera;
        [SerializeField] private GameObject[] _deathPrefabs = new GameObject[DeathCatalog.TotalDeaths];
        [SerializeField] private GameObject _fallbackSplashedPrefab;
        [SerializeField] private GoreVfxPool _vfxPool;
        [SerializeField] private AudioSource _sfxSource;
        [SerializeField] private AudioClip _deathSplatClip;
        [SerializeField] private AudioClip _scaredSqueakClip;
        [SerializeField] private AudioClip[] _perDeathSfx = new AudioClip[DeathCatalog.TotalDeaths];

        private readonly bool[] _discovered = new bool[DeathCatalog.TotalDeaths];
        private GameObject _activeDeathInstance;
        private bool _isDead;
        private int _deathToken;
        private DeathInfo _lastDeath;
        private Coroutine _hitstopRoutine;

        public bool IsDead => _isDead;
        public DeathInfo LastDeath => _lastDeath;
        public int DiscoveredCount { get; private set; }

        public event Action<DeathInfo, int, int> DeathTriggered;
        public event Action<DeathInfo> DeathOverlayReady;
        public event Action RespawnCompleted;

        public void Configure(
            SqueakPlayer player, SqueakCameraRig cam, GoreVfxPool vfxPool,
            GameObject[] deathPrefabs, GameObject fallbackSplashedPrefab = null,
            AudioSource sfxSource = null, AudioClip deathSplatClip = null,
            AudioClip scaredSqueakClip = null, AudioClip[] perDeathSfx = null)
        {
            _player = player;
            _camera = cam;
            _vfxPool = vfxPool;
            _deathPrefabs = deathPrefabs ?? new GameObject[DeathCatalog.TotalDeaths];
            _fallbackSplashedPrefab = fallbackSplashedPrefab;
            _sfxSource = sfxSource;
            _deathSplatClip = deathSplatClip;
            _scaredSqueakClip = scaredSqueakClip;
            if (perDeathSfx != null && perDeathSfx.Length == DeathCatalog.TotalDeaths)
            {
                _perDeathSfx = perDeathSfx;
            }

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
            _deathToken++;
            int myToken = _deathToken;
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

            float groundY = ResolveSurfaceY(_player != null ? _player.transform.position : impactPoint);
            EmitVfx(_lastDeath.Id, impactPoint, groundY, myToken);
            Core.MobilePerformanceBootstrap.TriggerHaptic(true);

            if (_hitstopRoutine != null)
            {
                StopCoroutine(_hitstopRoutine);
                _hitstopRoutine = null;
            }

            _hitstopRoutine = StartCoroutine(HitstopPunchRoutine(myToken));

            GameObject prefabToSpawn = (idx >= 0 && _deathPrefabs != null && idx < _deathPrefabs.Length && _deathPrefabs[idx] != null)
                ? _deathPrefabs[idx]
                : _fallbackSplashedPrefab;

            float waitSeconds = _lastDeath.TotalSeconds;
            if (_player != null && _player.VisualRoot != null) _player.VisualRoot.gameObject.SetActive(false);

            if (_activeDeathInstance != null)
            {
                Destroy(_activeDeathInstance);
                _activeDeathInstance = null;
            }

            if (_player != null && prefabToSpawn != null)
            {
                Vector3 spawnPos = new Vector3(_player.transform.position.x, groundY + 0.005f, _player.transform.position.z);
                _activeDeathInstance = Instantiate(prefabToSpawn, spawnPos, Quaternion.Euler(0f, _player.transform.eulerAngles.y, 0f));
                _activeDeathInstance.SetActive(true);
                if (_activeDeathInstance.TryGetComponent(out DeathAnimationPlayer animPlayer))
                {
                    waitSeconds = animPlayer.TotalDuration;
                    animPlayer.PlayOnce();
                }
            }

            if (_sfxSource != null)
            {
                AudioClip slotClip = (idx >= 0 && _perDeathSfx != null && idx < _perDeathSfx.Length) ? _perDeathSfx[idx] : null;
                AudioClip main = customSfx != null ? customSfx : (slotClip != null ? slotClip : _deathSplatClip);
                if (main != null) _sfxSource.PlayOneShot(main);
                if (_scaredSqueakClip != null) _sfxSource.PlayOneShot(_scaredSqueakClip, 0.7f);
            }

            if (_camera != null && _player != null)
            {
                float shake = (_lastDeath.VfxKind == DeathVfxKind.WaterSplash || _lastDeath.VfxKind == DeathVfxKind.VoidFade) ? 0.18f : 0.36f;
                _camera.AddShake(shake, 0.4f);

                Vector3 focus = new Vector3(_player.transform.position.x, groundY + 0.28f, _player.transform.position.z);
                Vector3 desiredCam = focus + GetDeathCamOffset(_lastDeath.Id);
                if (Physics.Linecast(focus, desiredCam, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
                {
                    Transform ht = hit.transform;
                    bool ignore = (_player != null && (ht == _player.transform || ht.IsChildOf(_player.transform)))
                        || (_activeDeathInstance != null && (ht == _activeDeathInstance.transform || ht.IsChildOf(_activeDeathInstance.transform)));
                    if (!ignore)
                    {
                        float safeDist = Mathf.Max(0.75f, hit.distance - 0.22f);
                        desiredCam = focus + (desiredCam - focus).normalized * safeDist;
                    }
                }

                _camera.SetCutsceneShot(desiredCam, focus, 0.32f, true);
            }

            DeathTriggered?.Invoke(_lastDeath, DiscoveredCount, DeathCatalog.TotalDeaths);
            StartCoroutine(ShowOverlayAfter(waitSeconds, myToken));
        }

        private float ResolveSurfaceY(Vector3 pos)
        {
            Vector3 origin = pos + Vector3.up * 0.55f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 3.0f, ~0, QueryTriggerInteraction.Ignore))
            {
                Transform ht = hit.transform;
                if (ht != null && ht.GetComponentInParent<SqueakPlayer>() == null && ht.GetComponentInParent<DeathAnimationPlayer>() == null)
                {
                    return hit.point.y;
                }
            }

            return pos.y;
        }

        private static Vector3 GetDeathCamOffset(DeathId id)
        {
            switch (id)
            {
                case DeathId.IntoTheVoid:
                    return new Vector3(1.1f, 1.55f, -1.85f);
                case DeathId.CrispyNugget:
                    return new Vector3(0.95f, 0.88f, -1.55f);
                case DeathId.ForbiddenSnack:
                    return new Vector3(0.72f, 0.72f, -1.35f);
                case DeathId.StrawberrySmoothie:
                    return new Vector3(1.25f, 1.15f, -1.75f);
                case DeathId.HeartAttack:
                    return new Vector3(0.92f, 0.84f, -1.62f);
                case DeathId.Bookmark:
                    return new Vector3(1.05f, 1.48f, -1.52f);
                default:
                    return new Vector3(1.15f, 1.25f, -1.65f);
            }
        }

        private void EmitVfx(DeathId id, Vector3 pos, float groundY, int token)
        {
            if (_vfxPool == null) return;
            switch (id)
            {
                case DeathId.PancakeProtocol:
                    _vfxPool.SpawnBloodDeathBurst(pos, false, groundY);
                    break;
                case DeathId.SoggyCollapse:
                    _vfxPool.SpawnWaterSplash(pos + Vector3.up * 0.14f, 22, groundY);
                    break;
                case DeathId.OrbitalSplat:
                    _vfxPool.SpawnSkullAndBonesBurst(pos, groundY, 6, true, true);
                    break;
                case DeathId.IntoTheVoid:
                    _vfxPool.SpawnDustPuffBurst(pos, 16, groundY);
                    break;
                case DeathId.CrispyNugget:
                    _vfxPool.SpawnCrispySparksAndSoot(pos, groundY);
                    break;
                case DeathId.ForbiddenSnack:
                    _vfxPool.SpawnDustPuffBurst(pos, 12, groundY);
                    _vfxPool.SpawnCardboardCrumbs(pos + Vector3.up * 0.14f, 10, groundY);
                    break;
                case DeathId.PopcornMode:
                    _vfxPool.SpawnPopcornSmokeBurst(pos, groundY);
                    break;
                case DeathId.StrawberrySmoothie:
                    _vfxPool.SpawnRedSmoothieBurst(pos, groundY);
                    _vfxPool.SpawnSkullAndBonesBurst(pos, groundY, 8, true, false);
                    break;
                case DeathId.HeartAttack:
                    // #9 Heart Attack: shock freeze + red pulse -> BOOM blood, bones & skull!
                    StartCoroutine(DelayedBoneBoom(pos, groundY, 0.96f, token));
                    break;
                case DeathId.Bookmark:
                    _vfxPool.SpawnSkullAndBonesBurst(pos, groundY, 6, true, true);
                    break;
                case DeathId.ToxicSpill:
                    _vfxPool.SpawnToxicPuffBurst(pos, groundY);
                    break;
                case DeathId.WindBlasted:
                    _vfxPool.SpawnDustPuffBurst(pos, 18, groundY);
                    break;
            }
        }

        private IEnumerator DelayedBoneBoom(Vector3 pos, float groundY, float delay, int token)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (!_isDead || _deathToken != token) yield break;
            _camera?.AddShake(0.55f, 0.45f);
            _vfxPool?.SpawnSkullAndBonesBurst(pos, groundY, 12, true, true);
            if (_sfxSource != null && _deathSplatClip != null) _sfxSource.PlayOneShot(_deathSplatClip, 1.0f);
            Core.MobilePerformanceBootstrap.TriggerHaptic(true);
        }

        private IEnumerator HitstopPunchRoutine(int token)
        {
            if (Time.timeScale <= 0f) yield break;
            Time.timeScale = 0.14f;
            yield return new WaitForSecondsRealtime(0.075f);
            float t = 0f;
            while (t < 1f)
            {
                if (_deathToken != token || Time.timeScale <= 0f)
                {
                    _hitstopRoutine = null;
                    yield break;
                }

                t += Time.unscaledDeltaTime / 0.18f;
                Time.timeScale = Mathf.Lerp(0.14f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)));
                yield return null;
            }

            if (Time.timeScale > 0f) Time.timeScale = 1f;
            _hitstopRoutine = null;
        }

        private void OnDisable()
        {
            if (_hitstopRoutine != null)
            {
                StopCoroutine(_hitstopRoutine);
                _hitstopRoutine = null;
                if (Time.timeScale > 0f && Time.timeScale < 1f) Time.timeScale = 1f;
            }
        }

        private void OnDestroy()
        {
            if (_hitstopRoutine != null && Time.timeScale > 0f && Time.timeScale < 1f)
            {
                Time.timeScale = 1f;
            }
        }

        private IEnumerator ShowOverlayAfter(float seconds, int token)
        {
            yield return new WaitForSecondsRealtime(Mathf.Clamp(seconds, 1.0f, 3.2f));
            if (!_isDead || _deathToken != token) yield break;
            if (!Application.isMobilePlatform)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            DeathOverlayReady?.Invoke(_lastDeath);
        }

        public void RetryCheckpoint()
        {
            _deathToken++;
            if (_hitstopRoutine != null)
            {
                StopCoroutine(_hitstopRoutine);
                _hitstopRoutine = null;
            }

            Time.timeScale = 1f;
            if (_activeDeathInstance != null)
            {
                Destroy(_activeDeathInstance);
                _activeDeathInstance = null;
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
