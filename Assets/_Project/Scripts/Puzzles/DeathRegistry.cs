using System;
using UnityEngine;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Thin puzzle-side bridge forwarding unique death triggers to DeathManager (12 shader-backed deaths).
    /// </summary>
    public sealed class DeathRegistry : MonoBehaviour
    {
        public enum StoryDeathId
        {
            Punched = 1,
            Drowned = 2,
            OrbitalSplat = 3,
            IntoTheVoid = 4,
            CrispyNugget = 5,
            ForbiddenSnack = 6,
            PopcornMode = 7,
            StrawberrySmoothie = 8,
            HeartAttack = 9,
            Bookmarked = 10,
            ToxicSpill = 11,
            WindBlasted = 12
        }

        private const string PrefPrefix = "Kittu_Death_Reg_";

        [SerializeField] private GameSystems.DeathManager _existingDeathManager;
        [SerializeField] private AudioClip[] _deathClips = new AudioClip[13];

        public int DiscoveredCount { get; private set; }
        public event Action<StoryDeathId, int> OnStoryDeathRecorded;

        public void Configure(GameSystems.DeathManager existingDeathManager, AudioClip[] clipsById1To12 = null)
        {
            _existingDeathManager = existingDeathManager;
            if (clipsById1To12 != null && clipsById1To12.Length >= 11) _deathClips = clipsById1To12;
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
            for (int i = 1; i <= 12; i++)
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
            StoryDeathId.ToxicSpill => GameSystems.DeathId.ToxicSpill,
            StoryDeathId.WindBlasted => GameSystems.DeathId.WindBlasted,
            _ => GameSystems.DeathId.PancakeProtocol
        };
    }
}
