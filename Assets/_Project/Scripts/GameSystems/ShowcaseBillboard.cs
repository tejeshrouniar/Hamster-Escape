using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Rotates floating showcase labels smoothly around the Y axis to face the active camera,
    /// with distance culling and lightweight throttling for steady Android frame times.
    /// </summary>
    public sealed class ShowcaseBillboard : MonoBehaviour
    {
        private const float MaxDistSqr = 38f * 38f;
        private const float ThrottleDistSqr = 15f * 15f;

        private Camera _cam;
        private int _frameStagger;

        private void Awake()
        {
            _cam = Camera.main;
            Vector3 p = transform.position;
            _frameStagger = Mathf.Abs(Mathf.RoundToInt(p.x * 7f + p.z * 13f)) % 3;
        }

        private void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            Vector3 toCam = transform.position - _cam.transform.position;
            float distSqr = toCam.sqrMagnitude;
            if (distSqr > MaxDistSqr) return;
            if (distSqr > ThrottleDistSqr && (Time.frameCount + _frameStagger) % 3 != 0) return;

            toCam.y = 0f;
            if (toCam.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(toCam, Vector3.up);
            }
        }
    }
}
