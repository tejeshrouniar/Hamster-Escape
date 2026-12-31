using System.Collections;
using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Armed wooden snap mousetrap! Preserves MouseTrap_SnapBar's cached baseLocalRotation
    /// (safe for both Quaternion.identity and -90 deg X FBX imports) and slams +165 deg around X
    /// UP OVER the springs onto the cheese bait (+Z). Resets smoothly after respawn/disable!
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class MouseTrapHazard : HazardBase
    {
        [SerializeField] private Transform _snapBar;
        [SerializeField] private float _slamAngleDeg = 165f;
        [SerializeField] private float _resetSeconds = 1.6f;
        [SerializeField] private ParticleSystem _snapVfx;

        private Quaternion _snapBarBaseLocalRot = Quaternion.identity;
        private bool _baseCached;
        private bool _snapped;
        private SqueakCameraRig _cam;
        private Coroutine _snapRoutine;

        public void Configure(Transform snapBar, AudioClip snapClip = null, float slamAngleDeg = 165f, ParticleSystem snapVfx = null)
        {
            _snapBar = snapBar;
            _deathSfx = snapClip;
            _slamAngleDeg = slamAngleDeg;
            if (snapVfx != null) _snapVfx = snapVfx;
            CacheSnapBarBase();
            if (_snapBar != null) _snapBar.localRotation = _snapBarBaseLocalRot;
        }

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.Bookmark;
            GetComponent<Collider>().isTrigger = true;
            _cam = FindAnyObjectByType<SqueakCameraRig>();
            CacheSnapBarBase();
            if (_snapBar != null) _snapBar.localRotation = _snapBarBaseLocalRot;
        }

        private void OnDisable()
        {
            if (_snapRoutine != null)
            {
                StopCoroutine(_snapRoutine);
                _snapRoutine = null;
            }

            _snapped = false;
            if (_snapBar != null && _baseCached)
            {
                _snapBar.localRotation = _snapBarBaseLocalRot;
            }
        }

        private void CacheSnapBarBase()
        {
            if (_snapBar == null) return;
            _snapBarBaseLocalRot = _snapBar.localRotation;
            _baseCached = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_snapped || Time.timeScale <= 0f) return;
            if (!other.TryGetComponent(out SqueakPlayer player) || player.IsLocked) return;
            _snapRoutine = StartCoroutine(SnapSequence(player));
        }

        private IEnumerator SnapSequence(SqueakPlayer player)
        {
            _snapped = true;
            if (_deathSfx != null) AudioSource.PlayClipAtPoint(_deathSfx, transform.position, 0.95f);
            _cam?.AddShake(0.38f, 0.34f);
            Core.MobilePerformanceBootstrap.TriggerHaptic(true);

            Vector3 burstPos = transform.position + Vector3.up * 0.22f;
            if (_snapVfx != null) _snapVfx.Emit(16);
            _vfxPool?.SpawnSparks(burstPos, 10);
            _vfxPool?.SpawnCardboardCrumbs(burstPos, 8);

            Quaternion armed = _snapBarBaseLocalRot;
            // Pre-multiply around local X axle so both identity and -90 deg X FBX bars slam UP OVER springs onto +Z cheese.
            Quaternion overshoot = Quaternion.AngleAxis(_slamAngleDeg + 8f, Vector3.right) * _snapBarBaseLocalRot;
            Quaternion slammed = Quaternion.AngleAxis(_slamAngleDeg, Vector3.right) * _snapBarBaseLocalRot;

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.055f;
                if (_snapBar != null) _snapBar.localRotation = Quaternion.Slerp(armed, overshoot, Mathf.Clamp01(t));
                yield return null;
            }

            t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.06f;
                if (_snapBar != null) _snapBar.localRotation = Quaternion.Slerp(overshoot, slammed, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)));
                yield return null;
            }

            KillPlayer(player, transform.position + Vector3.up * 0.2f);
            yield return new WaitForSeconds(_resetSeconds);

            t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.45f;
                if (_snapBar != null) _snapBar.localRotation = Quaternion.Slerp(slammed, armed, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)));
                yield return null;
            }

            if (_snapBar != null) _snapBar.localRotation = armed;
            _snapped = false;
            _snapRoutine = null;
        }
    }
}
