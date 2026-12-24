using UnityEngine;

namespace HamsterEscape.Interaction
{
    /// <summary>
    /// Pure chew progress state machine with forgiving release decay (PRD 6.4).
    /// </summary>
    public sealed class ChewProgress
    {
        private float _normalized;

        public float Normalized => _normalized;
        public bool IsComplete => _normalized >= 1f;

        public bool TickChew(float deltaTime, float durationSeconds)
        {
            if (durationSeconds <= 0.001f)
            {
                _normalized = 1f;
                return true;
            }

            _normalized = Mathf.Clamp01(_normalized + (deltaTime / durationSeconds));
            return _normalized >= 1f;
        }

        public void TickDecay(float deltaTime, float decaySeconds)
        {
            if (_normalized <= 0f)
            {
                return;
            }

            if (decaySeconds <= 0.001f)
            {
                _normalized = 0f;
                return;
            }

            _normalized = Mathf.Clamp01(_normalized - (deltaTime / decaySeconds));
        }

        public void Reset()
        {
            _normalized = 0f;
        }
    }
}
