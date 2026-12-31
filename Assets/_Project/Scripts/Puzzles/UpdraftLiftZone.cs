using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Scene 2C Hair Dryer Air-Lift!
    /// Starts glowing RED (HIGH -> Death #7 Popcorn Mode).
    /// Chewing the Cardboard_Switch_Pin shifts coils to AMBER (WARM) -> rides gentle updraft up to landing target!
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class UpdraftLiftZone : MonoBehaviour
    {
        [SerializeField] private bool _isRedHotDanger = true;
        [SerializeField] private Transform _topLandingTarget;
        [SerializeField] private Renderer _coilRenderer;
        [SerializeField] private Light _glowLight;
        [SerializeField] private Material _amberWarmMat;
        [SerializeField] private AudioClip _switchClickClip;
        [SerializeField] private float _liftSeconds = 1.6f;

        public UnityEvent OnCooledToWarm = new UnityEvent();
        private bool _lifting;
        private DeathRegistry _deaths;

        public bool IsSafeWarm => !_isRedHotDanger;

        public void Configure(
            Transform topLandingTarget, Renderer coilRenderer, Light glowLight,
            Material amberWarmMat, AudioClip switchClickClip)
        {
            _topLandingTarget = topLandingTarget;
            _coilRenderer = coilRenderer;
            _glowLight = glowLight;
            _amberWarmMat = amberWarmMat;
            _switchClickClip = switchClickClip;
        }

        public void SetSafeWarm()
        {
            _isRedHotDanger = false;
            if (_coilRenderer != null && _amberWarmMat != null) _coilRenderer.sharedMaterial = _amberWarmMat;
            if (_glowLight != null) _glowLight.color = new Color(1.0f, 0.78f, 0.28f);
            if (_switchClickClip != null) AudioSource.PlayClipAtPoint(_switchClickClip, transform.position, 0.85f);
            OnCooledToWarm?.Invoke();
        }

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            _deaths = FindAnyObjectByType<DeathRegistry>();
        }

        private void OnTriggerEnter(Collider other) => HandlePlayer(other);
        private void OnTriggerStay(Collider other) => HandlePlayer(other);

        private void HandlePlayer(Collider other)
        {
            if (_lifting || Time.timeScale <= 0f) return;
            if (!other.TryGetComponent(out GameSystems.SqueakPlayer player) || player.IsLocked) return;

            if (_isRedHotDanger)
            {
                if (_deaths == null) _deaths = FindAnyObjectByType<DeathRegistry>();
                _deaths?.TriggerUniqueDeath(DeathRegistry.StoryDeathId.PopcornMode, player.transform.position + Vector3.up * 0.25f);
                return;
            }

            if (_topLandingTarget != null) StartCoroutine(LiftPlayer(player));
        }

        private IEnumerator LiftPlayer(GameSystems.SqueakPlayer player)
        {
            _lifting = true;
            player.SetLocked(true);
            player.TryGetComponent(out CharacterController cc);
            Vector3 start = player.transform.position;
            Vector3 end = _topLandingTarget.position;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(0.4f, _liftSeconds);
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                Vector3 p = Vector3.Lerp(start, end, u);
                if (cc != null) cc.enabled = false;
                player.transform.position = p;
                if (cc != null) cc.enabled = true;
                yield return null;
            }

            player.SetLocked(false);
            _lifting = false;
        }
    }
}
