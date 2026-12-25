using UnityEngine;

namespace HamsterEscape.ThreeD
{
    /// <summary>
    /// Food / Energy / Cheek-Stamina system for 3D Hamster Horror.
    /// Sprinting and chewing drain energy; eating snacks (seeds, carrots, cucumbers, grapes)
    /// refills energy and grants a short fast-chew adrenaline boost!
    /// </summary>
    public sealed class HamsterNeeds3D : MonoBehaviour
    {
        [SerializeField] private float _maxEnergy = 100f;
        [SerializeField] private float _passiveDrainPerSec = 0.6f;
        [SerializeField] private float _sprintDrainPerSec = 9.0f;
        [SerializeField] private float _chewDrainPerSec = 6.0f;

        private float _energy = 100f;
        private float _chewBoostTimer;
        private int _snacksEaten;

        public float Energy => _energy;
        public float NormalizedEnergy => _maxEnergy > 0f ? _energy / _maxEnergy : 0f;
        public bool HasSprintEnergy => _energy > 8f;
        public bool IsChewBoosted => _chewBoostTimer > 0f;
        public float ChewSpeedMultiplier => _chewBoostTimer > 0f ? 1.75f : (_energy < 15f ? 0.55f : 1.0f);
        public int SnacksEaten => _snacksEaten;

        public void ConsumeSprint(float dt)
        {
            _energy = Mathf.Max(0f, _energy - _sprintDrainPerSec * dt);
        }

        public void ConsumeChew(float dt)
        {
            _energy = Mathf.Max(0f, _energy - _chewDrainPerSec * dt);
        }

        public void Feed(float amount, float boostSeconds = 4.0f)
        {
            _energy = Mathf.Clamp(_energy + amount, 0f, _maxEnergy);
            _chewBoostTimer = Mathf.Max(_chewBoostTimer, boostSeconds);
            _snacksEaten++;
        }

        public void ResetFull()
        {
            _energy = _maxEnergy;
            _chewBoostTimer = 0f;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;

            _energy = Mathf.Max(0f, _energy - _passiveDrainPerSec * Time.deltaTime);
            if (_chewBoostTimer > 0f)
            {
                _chewBoostTimer = Mathf.Max(0f, _chewBoostTimer - Time.deltaTime);
            }
        }
    }
}
