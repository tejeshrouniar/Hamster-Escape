using UnityEngine;

namespace HamsterEscape.GameSystems
{
    public abstract class HazardBase : MonoBehaviour
    {
        [SerializeField] protected DeathId _deathId = DeathId.PancakeProtocol;
        [SerializeField] protected AudioClip _deathSfx;
        [SerializeField] protected bool _respectOverheadCover;
        [SerializeField] protected DeathManager _deathManager;
        [SerializeField] protected GoreVfxPool _vfxPool;

        public DeathId DeathId => _deathId;

        public void ConfigureAudio(AudioClip sfx)
        {
            _deathSfx = sfx;
        }

        protected virtual void Awake()
        {
            if (_deathManager == null) _deathManager = FindAnyObjectByType<DeathManager>();
            if (_vfxPool == null) _vfxPool = FindAnyObjectByType<GoreVfxPool>();
        }

        protected bool IsPlayerUnderCover(Transform playerTransform)
        {
            if (playerTransform == null) return false;
            if (playerTransform.TryGetComponent(out SqueakPlayer sp) && Puzzles.SafeCoverZone.IsPlayerSheltered(sp)) return true;
            Vector3 origin = playerTransform.position + Vector3.up * 0.35f;
            return Physics.Raycast(origin, Vector3.up, 2.5f, ~0, QueryTriggerInteraction.Ignore);
        }

        protected void KillPlayer(SqueakPlayer player, Vector3 impactPoint)
        {
            if (player == null) return;
            if (_respectOverheadCover && IsPlayerUnderCover(player.transform)) return;
            if (_deathManager == null) _deathManager = FindAnyObjectByType<DeathManager>();
            if (_deathManager != null)
            {
                _deathManager.TriggerDeath(_deathId, impactPoint, _deathSfx);
            }
            else
            {
                player.Respawn();
            }
        }
    }
}
