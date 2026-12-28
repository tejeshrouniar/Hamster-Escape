using System;
using UnityEngine;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Wraps our EXISTING DeathManager (preserving Death #1 Punched &amp; Death #2 Drowned untouched!)
    /// and exposes the exact 10 unique story deaths tracked persistently as X/10 in PlayerPrefs!
    /// </summary>
    public sealed class DeathRegistry : MonoBehaviour
    {
        public enum StoryDeathId
        {
            Punched = 1,            // Existing Hand flatten
            Drowned = 2,            // Existing DrownRoutine()
            OrbitalSplat = 3,       // Ceiling blades / wheel mis-aim
            IntoTheVoid = 4,        // Vacuum hose suction
            CrispyNugget = 5,       // Exposed black wire chew
            ForbiddenSnack = 6,     // Glue card / chocolate bait
            PopcornMode = 7,        // Red-coil hair dryer blast
            StrawberrySmoothie = 8, // Uncapped blender / ON button
            HeartAttack = 9,        // Fear meter 100%
            Bookmarked = 10         // Mouse trap / unbraced dictionary
        }

        private const string PrefPrefix = "Kittu_StoryDeath_";

        [SerializeField] private GameSystems.DeathManager _existingDeathManager;
        [SerializeField] private AudioClip[] _deathClips = new AudioClip[11];

        public int DiscoveredCount { get; private set; }
        public event Action<StoryDeathId, int> OnStoryDeathRecorded;

        public void Configure(GameSystems.DeathManager existingDeathManager, AudioClip[] clipsById1To10 = null)
        {
            _existingDeathManager = existingDeathManager;
            if (clipsById1To10 != null && clipsById1To10.Length == 11) _deathClips = clipsById1To10;
            CountSaved();
        }

        private void Awake()
        {
            if (_existingDeathManager == null) _existingDeathManager = FindAnyObjectByType<GameSystems.DeathManager>();
            CountSaved();
        }

        public bool HasDiscovered(StoryDeathId id) => PlayerPrefs.GetInt(PrefPrefix + (int)id, 0) == 1;

        public void TriggerUniqueDeath(StoryDeathId id, Vector3 impactPoint)
        {
            if (_existingDeathManager == null) _existingDeathManager = FindAnyObjectByType<GameSystems.DeathManager>();
            if (_existingDeathManager == null || _existingDeathManager.IsDead) return;

            int idx = (int)id;
            if (PlayerPrefs.GetInt(PrefPrefix + idx, 0) == 0)
            {
                PlayerPrefs.SetInt(PrefPrefix + idx, 1);
                PlayerPrefs.Save();
                CountSaved();
            }

            OnStoryDeathRecorded?.Invoke(id, DiscoveredCount);
            AudioClip clip = (idx >= 0 && idx < _deathClips.Length) ? _deathClips[idx] : null;
            _existingDeathManager.TriggerDeath(MapToExisting(id), impactPoint, clip);
        }

        private void CountSaved()
        {
            DiscoveredCount = 0;
            for (int i = 1; i <= 10; i++)
            {
                if (PlayerPrefs.GetInt(PrefPrefix + i, 0) == 1) DiscoveredCount++;
            }
        }

        private static GameSystems.DeathId MapToExisting(StoryDeathId id) => id switch
        {
            StoryDeathId.Punched => GameSystems.DeathId.PancakeProtocol,
            StoryDeathId.Drowned => GameSystems.DeathId.SoggyCollapse,
            StoryDeathId.OrbitalSplat => GameSystems.DeathId.OrbitalSplat,
            StoryDeathId.IntoTheVoid => GameSystems.DeathId.IntoTheVoid,
            StoryDeathId.CrispyNugget => GameSystems.DeathId.CrispyNugget,
            StoryDeathId.ForbiddenSnack => GameSystems.DeathId.ForbiddenSnack,
            StoryDeathId.PopcornMode => GameSystems.DeathId.PopcornMode,
            StoryDeathId.StrawberrySmoothie => GameSystems.DeathId.StrawberrySmoothie,
            StoryDeathId.HeartAttack => GameSystems.DeathId.HeartAttack,
            StoryDeathId.Bookmarked => GameSystems.DeathId.Bookmark,
            _ => GameSystems.DeathId.PancakeProtocol
        };
    }
}
