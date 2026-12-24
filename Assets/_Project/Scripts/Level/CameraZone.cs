using HamsterEscape.Player;
using UnityEngine;

namespace HamsterEscape.Level
{
    /// <summary>
    /// Updates CameraFollow2D world bounds when Kittu enters this room zone (T-201).
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class CameraZone : MonoBehaviour
    {
        [SerializeField] private CameraFollow2D _cameraFollow;

        private BoxCollider2D _box;

        private void Awake()
        {
            _box = GetComponent<BoxCollider2D>();
            _box.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_cameraFollow == null || _box == null)
            {
                return;
            }

            if (other.GetComponent<PlayerController>() != null)
            {
                Bounds b = _box.bounds;
                _cameraFollow.SetBounds(new Rect(b.min.x, b.min.y, b.size.x, b.size.y));
            }
        }
    }
}
