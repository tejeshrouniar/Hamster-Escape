using HamsterEscape.Data;
using UnityEngine;

namespace HamsterEscape.Interaction
{
    /// <summary>
    /// High-priority loose tape corner chew target that peels its entire tape group (T-202).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class TapeCorner : Chewable
    {
        [SerializeField] private CardboardGrid _grid;
        [SerializeField] private char _tapeGroup = 'A';

        private bool _peeled;
        private Vector3 _baseScale = Vector3.one;

        public override bool CanChew => !_peeled;
        public override bool IsBlocked => false;
        public override int Priority => 30;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        public void Configure(CardboardGrid grid, char tapeGroup)
        {
            _grid = grid;
            _tapeGroup = tapeGroup;
        }

        public override float GetChewDuration(PlayerConfig config)
        {
            return config != null ? config.TapePeelSeconds : 0.90f;
        }

        public override void OnChewProgress(float normalizedProgress)
        {
            if (_peeled)
            {
                return;
            }

            float curl = 1f + Mathf.Clamp01(normalizedProgress) * 0.25f;
            transform.localScale = new Vector3(_baseScale.x * curl, _baseScale.y, _baseScale.z);
        }

        public override void OnChewCompleted()
        {
            if (_peeled)
            {
                return;
            }

            _peeled = true;
            if (_grid != null)
            {
                _grid.PeelTapeGroup(_tapeGroup);
            }

            gameObject.SetActive(false);
        }
    }
}
