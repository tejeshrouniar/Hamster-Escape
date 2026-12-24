using UnityEngine;

namespace HamsterEscape.Data
{
    /// <summary>
    /// Tuning constants for Kittu's movement, jump feel and chewing (PRD 6.3-6.4).
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerConfig", menuName = "Hamster Escape/Data/Player Config")]
    public sealed class PlayerConfig : ScriptableObject
    {
        [Header("Locomotion")]
        [SerializeField] private float _runSpeed = 3.2f;
        [SerializeField] private float _groundAcceleration = 28f;
        [SerializeField] private float _groundDeceleration = 32f;
        [SerializeField] private float _airAcceleration = 18f;

        [Header("Jump")]
        [SerializeField] private float _jumpVelocity = 8.2f;
        [SerializeField] private float _gravity = 24f;
        [SerializeField] private float _fallGravityMultiplier = 1.25f;
        [SerializeField] private float _jumpCutMultiplier = 0.5f;
        [SerializeField] private float _maxFallSpeed = 14f;
        [SerializeField] private float _coyoteTime = 0.10f;
        [SerializeField] private float _jumpBufferTime = 0.12f;

        [Header("Chewing")]
        [SerializeField] private float _normalChewSeconds = 0.65f;
        [SerializeField] private float _wetChewSeconds = 0.20f;
        [SerializeField] private float _tapePeelSeconds = 0.90f;
        [SerializeField] private float _chewReleaseDecaySeconds = 0.25f;
        [SerializeField] private float _chewReachDistance = 0.55f;
        [SerializeField] private float _chewOverlapRadius = 0.22f;
        [SerializeField] private float _blockedFeedbackCooldown = 0.35f;

        [Header("Collider")]
        [SerializeField] private Vector2 _colliderSize = new Vector2(0.34f, 0.38f);

        public float RunSpeed => _runSpeed;
        public float GroundAcceleration => _groundAcceleration;
        public float GroundDeceleration => _groundDeceleration;
        public float AirAcceleration => _airAcceleration;

        public float JumpVelocity => _jumpVelocity;
        public float Gravity => _gravity;
        public float FallGravityMultiplier => _fallGravityMultiplier;
        public float JumpCutMultiplier => _jumpCutMultiplier;
        public float MaxFallSpeed => _maxFallSpeed;
        public float CoyoteTime => _coyoteTime;
        public float JumpBufferTime => _jumpBufferTime;

        public float NormalChewSeconds => _normalChewSeconds;
        public float WetChewSeconds => _wetChewSeconds;
        public float TapePeelSeconds => _tapePeelSeconds;
        public float ChewReleaseDecaySeconds => _chewReleaseDecaySeconds;
        public float ChewReachDistance => _chewReachDistance;
        public float ChewOverlapRadius => _chewOverlapRadius;
        public float BlockedFeedbackCooldown => _blockedFeedbackCooldown;

        public Vector2 ColliderSize => _colliderSize;
    }
}
