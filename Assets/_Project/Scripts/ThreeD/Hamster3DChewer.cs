using HamsterEscape.Core;
using UnityEngine;

namespace HamsterEscape.ThreeD
{
    /// <summary>
    /// Forward 3D chewing controller for Kittu in third-person horror mode.
    /// Hold [J] or Left Click to chew cardboard walls right in front of Kittu's snout!
    /// </summary>
    [RequireComponent(typeof(Hamster3DController))]
    public sealed class Hamster3DChewer : MonoBehaviour
    {
        [SerializeField] private float _reach = 0.85f;
        [SerializeField] private float _radius = 0.28f;
        [SerializeField] private float _decaySpeed = 2.5f;

        private Hamster3DController _controller;
        private HamsterNeeds3D _needs;
        private InputReader _input;
        private CardboardWall3D _target;
        private float _progress;
        private float _blockedTimer;

        public float Progress => _progress;
        public CardboardWall3D CurrentTarget => _target;

        private void Awake()
        {
            _controller = GetComponent<Hamster3DController>();
            TryGetComponent(out _needs);
        }

        private void Start()
        {
            if (GameManager.Instance != null) _input = GameManager.Instance.Input;
        }

        private void Update()
        {
            if (_input == null && GameManager.Instance != null) _input = GameManager.Instance.Input;
            if (Time.timeScale <= 0f) return;

            if (_blockedTimer > 0f) _blockedTimer -= Time.deltaTime;

            CardboardWall3D found = FindWallAhead();
            bool wantsChew = _input != null && _input.ChewHeld && _controller.IsGrounded;

            if (!wantsChew || found == null)
            {
                _controller.SetRooted(false);
                if (_target != null && _progress > 0f)
                {
                    _progress = Mathf.Max(0f, _progress - _decaySpeed * Time.deltaTime);
                    _target.SetProgress(_progress);
                    if (_progress <= 0f) _target = null;
                }
                return;
            }

            if (found.Unchewable)
            {
                _controller.SetRooted(false);
                if (_blockedTimer <= 0f)
                {
                    _blockedTimer = 0.8f;
                    GameManager.Instance?.NotifyCaption("Too tough to chew...");
                }
                return;
            }

            if (_target != found)
            {
                _target?.SetProgress(0f);
                _target = found;
                _progress = 0f;
            }

            _controller.SetRooted(true);
            float mult = _needs != null ? _needs.ChewSpeedMultiplier : 1f;
            if (_needs != null) _needs.ConsumeChew(Time.deltaTime);
            _progress = Mathf.Clamp01(_progress + (Time.deltaTime * mult) / _target.ChewDuration);
            _target.SetProgress(_progress);

            if (_progress >= 1f)
            {
                _target.BreakOpen();
                _target = null;
                _progress = 0f;
                _controller.SetRooted(false);
                GameManager.Instance?.NotifyCaption("[crunch!]");
            }
        }

        private CardboardWall3D FindWallAhead()
        {
            Vector3 origin = transform.position + Vector3.up * 0.25f;
            if (Physics.SphereCast(origin, _radius, transform.forward, out RaycastHit hit, _reach, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.collider.GetComponentInParent<CardboardWall3D>();
            }

            return null;
        }
    }
}
