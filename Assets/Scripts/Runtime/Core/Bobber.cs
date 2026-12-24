using UnityEngine;

namespace HamsterEscape
{
    /// <summary>Gentle vertical bob for collectibles. Purely cosmetic.</summary>
    public class Bobber : MonoBehaviour
    {
        [SerializeField] private float amplitude = 0.07f;
        [SerializeField] private float speed = 2.2f;
        [SerializeField] private float phaseOffset = 0f;

        private Vector3 _basePosition;

        private void Awake()
        {
            _basePosition = transform.localPosition;
        }

        private void Update()
        {
            float y = _basePosition.y + Mathf.Sin(Time.time * speed + phaseOffset) * amplitude;
            transform.localPosition = new Vector3(_basePosition.x, y, _basePosition.z);
        }
    }
}
