using System.Collections.Generic;
using UnityEngine;

#pragma warning disable UAL0010, UAL0013

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Marks a Ceramic_Mug_Cover or Cardboard_Arch_Reinforced interior as safe shelter.
    /// Players inside are tagged IsSheltered = true and immune to Vacuum sweeps and TV flashes.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class SafeCoverZone : MonoBehaviour
    {
        private static readonly HashSet<GameSystems.SqueakPlayer> ShelteredPlayers = new HashSet<GameSystems.SqueakPlayer>();

        public static bool IsPlayerSheltered(GameSystems.SqueakPlayer player)
        {
            return player != null && ShelteredPlayers.Contains(player);
        }

        public static void ClearAll()
        {
            ShelteredPlayers.Clear();
        }

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            ShelteredPlayers.Clear();
        }

        private void OnDisable()
        {
            ShelteredPlayers.Clear();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out GameSystems.SqueakPlayer p)) ShelteredPlayers.Add(p);
        }

        private void OnTriggerStay(Collider other)
        {
            if (other.TryGetComponent(out GameSystems.SqueakPlayer p)) ShelteredPlayers.Add(p);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent(out GameSystems.SqueakPlayer p)) ShelteredPlayers.Remove(p);
        }
    }
}
