using System.Collections.Generic;
using UnityEngine;

namespace HamsterEscape.Data
{
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Hamster Escape/Data/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [SerializeField] private string _bootstrapSceneName = "Bootstrap";
        [SerializeField] private string _mainMenuSceneName = "MainMenu";
        [SerializeField] private List<LevelDefinition> _levels = new List<LevelDefinition>();
        [SerializeField] private float _respawnFadeOutSeconds = 0.35f;
        [SerializeField] private float _respawnFadeInSeconds = 0.35f;
        [SerializeField] private float _sceneFadeSeconds = 0.25f;

        public string BootstrapSceneName => _bootstrapSceneName;
        public string MainMenuSceneName => _mainMenuSceneName;
        public IReadOnlyList<LevelDefinition> Levels => _levels;
        public float RespawnFadeOutSeconds => _respawnFadeOutSeconds;
        public float RespawnFadeInSeconds => _respawnFadeInSeconds;
        public float SceneFadeSeconds => _sceneFadeSeconds;

        public void SetLevels(List<LevelDefinition> levels)
        {
            _levels = levels ?? new List<LevelDefinition>();
        }

        public int IndexOfLevel(string levelId)
        {
            if (string.IsNullOrEmpty(levelId) || _levels == null)
            {
                return -1;
            }

            for (int i = 0; i < _levels.Count; i++)
            {
                LevelDefinition level = _levels[i];
                if (level != null && level.LevelId == levelId)
                {
                    return i;
                }
            }

            return -1;
        }

        public LevelDefinition GetLevelById(string levelId)
        {
            int index = IndexOfLevel(levelId);
            return index >= 0 ? _levels[index] : null;
        }

        public LevelDefinition GetNextLevel(string levelId)
        {
            int index = IndexOfLevel(levelId);
            if (index < 0 || index + 1 >= _levels.Count)
            {
                return null;
            }

            return _levels[index + 1];
        }

        public bool IsKnownScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return false;
            }

            if (sceneName == _bootstrapSceneName || sceneName == _mainMenuSceneName)
            {
                return true;
            }

            if (_levels == null)
            {
                return false;
            }

            for (int i = 0; i < _levels.Count; i++)
            {
                if (_levels[i] != null && _levels[i].SceneName == sceneName)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
