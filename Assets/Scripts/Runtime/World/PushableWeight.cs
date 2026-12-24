using UnityEngine;

namespace HamsterEscape
{
    /// <summary>Dynamic pushable cheese block used to hold the pressure plate down.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PushableWeight : MonoBehaviour
    {
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private float resetBelowY = -2f;

        private Vector3 _startPosition;
        private Quaternion _startRotation;

        public Rigidbody2D Body => body;

        public void Configure(Rigidbody2D rb)
        {
            body = rb;
        }

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            _startPosition = transform.position;
            _startRotation = transform.rotation;
        }

        private void FixedUpdate()
        {
            if (transform.position.y < resetBelowY)
                ResetToStart();
        }

        /// <summary>Returns the cheese to its initial spot (used on fall-out and manual checkpoint restarts).</summary>
        public void ResetToStart()
        {
            if (body == null) return;
            body.simulated = false;
            transform.position = _startPosition;
            transform.rotation = _startRotation;
            body.position = _startPosition;
            body.rotation = 0f;
            body.simulated = true;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.WakeUp();
        }
    }
}
