using UnityEngine;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Reusable zone trigger for any of the 10 unique story deaths via DeathRegistry.
    /// Can be disarmed dynamically by puzzle UnityEvents (e.g., soda cap diverts drip, seed covers glue, lid caps blender).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class UniqueDeathTrigger : MonoBehaviour
    {
        [SerializeField] private DeathRegistry.StoryDeathId _deathId = DeathRegistry.StoryDeathId.Drowned;
        [SerializeField] private bool _armed = true;
        [SerializeField] private DeathRegistry _registry;

        public void Configure(DeathRegistry.StoryDeathId deathId, DeathRegistry registry = null, bool armed = true)
        {
            _deathId = deathId;
            _registry = registry;
            _armed = armed;
        }

        public void SetArmed(bool armed)
        {
            _armed = armed;
        }

        public void TriggerForPlayer(GameSystems.SqueakPlayer player)
        {
            if (!_armed || player == null) return;
            if (_registry == null) _registry = FindAnyObjectByType<DeathRegistry>();
            _registry?.TriggerUniqueDeath(_deathId, player.transform.position);
        }

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            if (_registry == null) _registry = FindAnyObjectByType<DeathRegistry>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_armed || !other.TryGetComponent(out GameSystems.SqueakPlayer player)) return;
            if (_registry == null) _registry = FindAnyObjectByType<DeathRegistry>();
            _registry?.TriggerUniqueDeath(_deathId, player.transform.position);
        }
    }
}
