using UnityEngine;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Directional vacuum suction corridor cycle (Scene 2B). Players inside a SafeCoverZone
    /// (Ceramic_Mug_Cover) are immune; exposed players are pulled toward the nozzle -> Death #4.
    /// </summary>
    public sealed class VacuumCycleZone : MonoBehaviour
    {
        [SerializeField] private Transform _hoseNozzle;
        [SerializeField] private GameObject _suctionVisual;
        [SerializeField] private Light _statusLight;
        [SerializeField] private AudioSource _roarSource;
        [SerializeField] private float _pullStrength = 4.6f;
        [SerializeField] private float _cycleDuration = 7.5f; // 3.0s Pull / 4.5s Pause (exact blueprint spec)
        [SerializeField] private float _activeWindow = 3.0f;
        [SerializeField] private float _killDist = 0.95f;
        [SerializeField] private Vector3 _halfBounds = new Vector3(4.2f, 1.5f, 3.6f);

        private GameSystems.SqueakPlayer _player;
        private DeathRegistry _deaths;

        public bool IsActive => (Time.time % _cycleDuration) < _activeWindow;

        public void Configure(
            Transform hoseNozzle, GameObject suctionVisual, Light statusLight,
            AudioSource roarSource, AudioClip roarClip, Vector3 halfBounds)
        {
            _hoseNozzle = hoseNozzle;
            _suctionVisual = suctionVisual;
            _statusLight = statusLight;
            _roarSource = roarSource;
            _halfBounds = halfBounds;
            if (_roarSource != null && roarClip != null)
            {
                _roarSource.clip = roarClip;
                _roarSource.loop = true;
                _roarSource.volume = 0f;
                _roarSource.Play();
            }
        }

        private void Awake()
        {
            _player = FindAnyObjectByType<GameSystems.SqueakPlayer>();
            _deaths = FindAnyObjectByType<DeathRegistry>();
        }

        private void Update()
        {
            bool active = IsActive;
            if (_suctionVisual != null)
            {
                _suctionVisual.SetActive(active);
                if (active)
                {
                    Vector3 s = _suctionVisual.transform.localScale;
                    _suctionVisual.transform.localScale = new Vector3(s.x, 0.88f + Mathf.Sin(Time.time * 18f) * 0.12f, s.z);
                }
            }

            if (_statusLight != null)
            {
                _statusLight.color = active ? new Color(1.0f, 0.14f, 0.14f) : new Color(0.24f, 0.82f, 1.0f);
                _statusLight.intensity = active ? 18f : 7f;
            }

            if (_roarSource != null)
            {
                _roarSource.volume = Mathf.MoveTowards(_roarSource.volume, active && Time.timeScale > 0f ? 0.42f : 0f, Time.deltaTime * 2.4f);
            }

            if (!active || _player == null || _player.IsLocked || _hoseNozzle == null || Time.timeScale <= 0f) return;
            if (SafeCoverZone.IsPlayerSheltered(_player)) return;

            Vector3 rel = _player.transform.position - transform.position;
            if (Mathf.Abs(rel.x) > _halfBounds.x || Mathf.Abs(rel.y) > _halfBounds.y || Mathf.Abs(rel.z) > _halfBounds.z) return;

            Vector3 toNozzle = _hoseNozzle.position - _player.transform.position;
            toNozzle.y = 0f;
            if (toNozzle.magnitude <= _killDist)
            {
                if (_deaths == null) _deaths = FindAnyObjectByType<DeathRegistry>();
                _deaths?.TriggerUniqueDeath(DeathRegistry.StoryDeathId.IntoTheVoid, _hoseNozzle.position);
                return;
            }

            if (_player.TryGetComponent(out CharacterController cc))
            {
                cc.Move(toNozzle.normalized * (_pullStrength * Time.deltaTime));
            }
        }
    }
}
