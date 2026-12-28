using UnityEngine;

namespace HamsterEscape.GameSystems
{
    [RequireComponent(typeof(Collider))]
    public sealed class GlueTrap : HazardBase
    {
        [SerializeField] private bool _isBridged;

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.ForbiddenSnack;
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isBridged) return;
            if (other.TryGetComponent(out SqueakPlayer player))
            {
                KillPlayer(player, player.transform.position);
            }
        }
    }
}
