using HamsterEscape.Interaction;
using UnityEngine;

namespace HamsterEscape.Puzzle
{
    /// <summary>
    /// Soaks a rectangular world area on a target CardboardGrid:
    /// Normal -> Wet, Taped -> Wet + auto-peel, Reinforced unchanged (T-304, PRD 6.4).
    /// </summary>
    public sealed class WaterSoaker : MonoBehaviour
    {
        [SerializeField] private CardboardGrid _targetGrid;
        [SerializeField] private Vector2 _soakSize = new Vector2(2f, 2f);
        [SerializeField] private Vector2 _soakOffset;

        public Rect WorldSoakRect
        {
            get
            {
                Vector2 center = (Vector2)transform.position + _soakOffset;
                return new Rect(center - _soakSize * 0.5f, _soakSize);
            }
        }

        public void Configure(CardboardGrid targetGrid, Vector2 size, Vector2 offset)
        {
            _targetGrid = targetGrid;
            _soakSize = size;
            _soakOffset = offset;
        }

        public void Soak()
        {
            if (_targetGrid != null)
            {
                _targetGrid.SoakWorldRect(WorldSoakRect);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.35f, 0.65f, 0.95f, 0.45f);
            Rect r = WorldSoakRect;
            Gizmos.DrawWireCube(r.center, r.size);
        }
    }
}
