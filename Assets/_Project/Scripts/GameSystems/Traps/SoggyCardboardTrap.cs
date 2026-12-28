using UnityEngine;

namespace HamsterEscape.GameSystems
{
    [RequireComponent(typeof(CardboardChewSystem))]
    public sealed class SoggyCardboardTrap : HazardBase
    {
        private CardboardChewSystem _chew;

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.SplinterChoke;
            _chew = GetComponent<CardboardChewSystem>();
        }

        public void TriggerIfDecoy(SqueakPlayer player)
        {
            if (_chew != null && (_chew.Kind == CardboardChewSystem.WallKind.TapedDecoyTrap ||
                                  _chew.Kind == CardboardChewSystem.WallKind.WetCollapseTrap))
            {
                KillPlayer(player, transform.position + Vector3.up * 0.4f);
            }
        }
    }
}
