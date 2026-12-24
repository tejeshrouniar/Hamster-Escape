using HamsterEscape.Data;
using UnityEngine;
using UnityEngine.Events;

namespace HamsterEscape.Interaction
{
    /// <summary>
    /// Reusable chewable trigger for wheel wedges, water bottle cradles, and story props (T-202).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ChewableTrigger : Chewable
    {
        [SerializeField] private float _customDurationSeconds = 0.65f;
        [SerializeField] private bool _useCustomDuration;
        [SerializeField] private bool _disableOnComplete = true;
        [SerializeField] private UnityEvent _onChewCompleted;

        private bool _completed;
        private Vector3 _baseScale = Vector3.one;

        public bool IsCompleted => _completed;

        public override bool CanChew => !_completed;
        public override bool IsBlocked => false;
        public override int Priority => 25;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        public override float GetChewDuration(PlayerConfig config)
        {
            if (_useCustomDuration)
            {
                return Mathf.Max(0.1f, _customDurationSeconds);
            }

            return config != null ? config.NormalChewSeconds : _customDurationSeconds;
        }

        public override void OnChewProgress(float normalizedProgress)
        {
            if (_completed)
            {
                return;
            }

            float shrink = 1f - Mathf.Clamp01(normalizedProgress) * 0.16f;
            transform.localScale = _baseScale * shrink;
        }

        public override void OnChewCompleted()
        {
            if (_completed)
            {
                return;
            }

            _completed = true;
            _onChewCompleted?.Invoke();

            if (_disableOnComplete)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
