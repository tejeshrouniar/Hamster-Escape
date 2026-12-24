using UnityEngine;

namespace HamsterEscape.Puzzle
{
    /// <summary>
    /// Pure charge/grace/decay/latch model for ExerciseWheel (T-303, PRD 6.5).
    /// Free of scene dependencies for clean EditMode unit testing.
    /// </summary>
    public sealed class WheelChargeModel
    {
        private readonly float _chargeSeconds;
        private readonly float _graceSeconds;
        private readonly float _decayPerSecond;

        private float _charge;
        private float _idleTimer;
        private bool _latched;

        public WheelChargeModel(float chargeSeconds = 4.0f, float graceSeconds = 1.0f, float decayPerSecond = 0.25f)
        {
            _chargeSeconds = Mathf.Max(0.1f, chargeSeconds);
            _graceSeconds = Mathf.Max(0f, graceSeconds);
            _decayPerSecond = Mathf.Max(0f, decayPerSecond);
        }

        public float NormalizedCharge => _charge;
        public bool IsLatched => _latched;

        /// <summary>Advances the wheel charge state. Returns true on the exact step it latches.</summary>
        public bool Tick(float deltaTime, bool isRunning)
        {
            if (_latched || deltaTime <= 0f)
            {
                return false;
            }

            if (isRunning)
            {
                _idleTimer = 0f;
                _charge = Mathf.Clamp01(_charge + (deltaTime / _chargeSeconds));
                if (_charge >= 1f)
                {
                    _latched = true;
                    return true;
                }

                return false;
            }

            if (_charge > 0f)
            {
                _idleTimer += deltaTime;
                if (_idleTimer > _graceSeconds)
                {
                    _charge = Mathf.Max(0f, _charge - deltaTime * _decayPerSecond);
                }
            }

            return false;
        }

        public void Reset()
        {
            _charge = 0f;
            _idleTimer = 0f;
            _latched = false;
        }
    }
}
