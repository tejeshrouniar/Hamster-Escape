using System.Collections;
using HamsterEscape.Core;
using UnityEngine;

namespace HamsterEscape.Puzzle
{
    /// <summary>
    /// Hanging or perched water bottle that tips once when its ChewableTrigger cradle is chewed.
    /// After the tip tween, triggers its WaterSoaker (T-304, PRD 6.5).
    /// </summary>
    public sealed class WaterBottle : MonoBehaviour
    {
        [SerializeField] private WaterSoaker _soaker;
        [SerializeField] private float _tipAngleDegrees = -75f;
        [SerializeField] private float _tipDurationSeconds = 0.45f;

        private bool _hasTipped;

        public bool HasTipped => _hasTipped;

        public void Configure(WaterSoaker soaker, float tipAngleDegrees = -75f, float tipDurationSeconds = 0.45f)
        {
            _soaker = soaker;
            _tipAngleDegrees = tipAngleDegrees;
            _tipDurationSeconds = Mathf.Max(0.05f, tipDurationSeconds);
        }

        public void Tip()
        {
            if (_hasTipped)
            {
                return;
            }

            _hasTipped = true;
            GameManager.Instance?.NotifyCaption("[bottle tips]");

            if (isActiveAndEnabled)
            {
                StartCoroutine(TipRoutine());
            }
            else
            {
                transform.localRotation = Quaternion.Euler(0f, 0f, _tipAngleDegrees);
                _soaker?.Soak();
            }
        }

        private IEnumerator TipRoutine()
        {
            Quaternion from = transform.localRotation;
            Quaternion to = from * Quaternion.Euler(0f, 0f, _tipAngleDegrees);
            float elapsed = 0f;

            while (elapsed < _tipDurationSeconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / _tipDurationSeconds);
                float eased = t * t;
                transform.localRotation = Quaternion.Slerp(from, to, eased);
                yield return null;
            }

            transform.localRotation = to;
            _soaker?.Soak();
        }
    }
}
