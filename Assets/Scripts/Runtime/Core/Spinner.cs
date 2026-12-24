using UnityEngine;

namespace HamsterEscape
{
    /// <summary>Slow deterministic spin for 3D collectible visuals (fruit, key). Purely cosmetic.</summary>
    public class Spinner : MonoBehaviour
    {
        [SerializeField] private Vector3 axis = Vector3.up;
        [SerializeField] private float degreesPerSecond = 75f;

        public void Configure(Vector3 spinAxis, float speed)
        {
            axis = spinAxis;
            degreesPerSecond = speed;
        }

        private void Update()
        {
            if (Mathf.Approximately(degreesPerSecond, 0f)) return;
            transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}
