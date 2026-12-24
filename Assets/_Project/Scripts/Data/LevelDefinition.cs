using UnityEngine;

namespace HamsterEscape.Data
{
    [CreateAssetMenu(fileName = "LevelDefinition", menuName = "Hamster Escape/Data/Level Definition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        [SerializeField] private string _levelId;
        [SerializeField] private string _sceneName;
        [SerializeField] private string _displayTitle;
        [SerializeField] private string _subtitle;
        [SerializeField] private int _seedCount = 3;
        [SerializeField] private MusicId _musicId = MusicId.Level01Box;
        [SerializeField] private bool _isFinalLevel;

        public string LevelId => _levelId;
        public string SceneName => _sceneName;
        public string DisplayTitle => _displayTitle;
        public string Subtitle => _subtitle;
        public int SeedCount => _seedCount;
        public MusicId MusicId => _musicId;
        public bool IsFinalLevel => _isFinalLevel;

        public void Configure(
            string levelId,
            string sceneName,
            string displayTitle,
            string subtitle,
            int seedCount,
            MusicId musicId,
            bool isFinalLevel)
        {
            _levelId = levelId;
            _sceneName = sceneName;
            _displayTitle = displayTitle;
            _subtitle = subtitle;
            _seedCount = Mathf.Max(0, seedCount);
            _musicId = musicId;
            _isFinalLevel = isFinalLevel;
        }

        private void OnValidate()
        {
            _seedCount = Mathf.Clamp(_seedCount, 0, 10);
        }
    }
}
