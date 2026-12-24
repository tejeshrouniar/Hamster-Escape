using System;
using HamsterEscape.Core;
using HamsterEscape.Data;
using HamsterEscape.Interaction;
using UnityEngine;

namespace HamsterEscape.Player
{
    /// <summary>
    /// 4-way grounded chewing controller (PRD 6.4, Architecture 8.1).
    /// Uses non-alloc OverlapCircle checks so steady-state GC is 0 B/frame.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerChewer : MonoBehaviour
    {
        [SerializeField] private PlayerConfig _config;
        [SerializeField] private ProceduralHamsterAnimator _animator;
        [SerializeField] private LayerMask _chewMask;

        private PlayerController _controller;
        private IGameInput _input;

        private readonly ChewProgress _progress = new ChewProgress();
        private readonly Collider2D[] _hits = new Collider2D[8];
        private ContactFilter2D _filter;

        private Chewable _activeTarget;
        private Chewable _hoveredTarget;
        private float _blockedCooldownTimer;

        private GameObject _highlightRoot;
        private Renderer _highlightRenderer;
        private Material _highlightChewMat;
        private Material _highlightBlockedMat;

        public Chewable ActiveTarget => _activeTarget;
        public float Progress => _progress.Normalized;
        public bool IsChewing => _activeTarget != null && _input != null && _input.ChewHeld && _controller.IsGrounded;

        public event Action<float> ChewProgressChanged;
        public event Action<Chewable> ChewBlocked;
        public event Action<Chewable> ChewCompleted;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            if (_animator == null)
            {
                TryGetComponent(out _animator);
            }

            if (_chewMask.value == 0)
            {
                _chewMask = LayerMask.GetMask("Cardboard", "ChewTarget");
            }

            _filter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = _chewMask,
                useTriggers = true
            };

            CreateTargetHighlight();
        }

        private void OnDestroy()
        {
            if (_highlightRoot != null)
            {
                Destroy(_highlightRoot);
            }
        }

        private void CreateTargetHighlight()
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (unlit == null)
            {
                return;
            }

            _highlightChewMat = new Material(unlit) { color = new Color(1.0f, 0.85f, 0.25f, 0.45f) };
            _highlightBlockedMat = new Material(unlit) { color = new Color(0.95f, 0.28f, 0.22f, 0.45f) };

            _highlightRoot = new GameObject("ChewTargetOutline");
            // Build a crisp 4-edge frame slightly larger than a 0.5x0.5 tile, hovering on the camera-facing side (-Z).
            const float half = 0.27f;
            const float thick = 0.045f;
            const float depth = 0.72f;
            CreateEdge(_highlightRoot.transform, new Vector3(0f, half, 0f), new Vector3(half * 2f + thick, thick, depth));
            CreateEdge(_highlightRoot.transform, new Vector3(0f, -half, 0f), new Vector3(half * 2f + thick, thick, depth));
            CreateEdge(_highlightRoot.transform, new Vector3(-half, 0f, 0f), new Vector3(thick, half * 2f + thick, depth));
            CreateEdge(_highlightRoot.transform, new Vector3(half, 0f, 0f), new Vector3(thick, half * 2f + thick, depth));

            _highlightRenderer = _highlightRoot.GetComponentInChildren<Renderer>();
            _highlightRoot.SetActive(false);
        }

        private void CreateEdge(Transform parent, Vector3 localPos, Vector3 localScale)
        {
            GameObject edge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            edge.transform.SetParent(parent, false);
            edge.transform.localPosition = localPos;
            edge.transform.localScale = localScale;
            Collider col = edge.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            Renderer r = edge.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = _highlightChewMat;
                r.sortingLayerName = "UIWorld";
                r.sortingOrder = 100;
            }
        }

        private void UpdateHighlight(Chewable target)
        {
            if (_highlightRoot == null)
            {
                return;
            }

            _hoveredTarget = target;
            if (target == null)
            {
                if (_highlightRoot.activeSelf)
                {
                    _highlightRoot.SetActive(false);
                }

                return;
            }

            if (!_highlightRoot.activeSelf)
            {
                _highlightRoot.SetActive(true);
            }

            Vector3 pos = target.transform.position;
            pos.z = -0.18f;
            _highlightRoot.transform.position = pos;

            Material mat = target.IsBlocked ? _highlightBlockedMat : _highlightChewMat;
            Renderer[] edges = _highlightRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < edges.Length; i++)
            {
                edges[i].sharedMaterial = mat;
            }
        }

        private void Start()
        {
            if (_input == null && GameManager.Instance != null)
            {
                _input = GameManager.Instance.Input;
            }
        }

        public void SetInput(IGameInput input)
        {
            _input = input;
        }

        public void SetConfig(PlayerConfig config)
        {
            _config = config;
        }

        private void Update()
        {
            if (_input == null && GameManager.Instance != null)
            {
                _input = GameManager.Instance.Input;
            }

            if (_config == null || _input == null)
            {
                return;
            }

            if (_blockedCooldownTimer > 0f)
            {
                _blockedCooldownTimer -= Time.deltaTime;
            }

            Vector2 aimDir = _controller.IsTopDown
                ? ResolveTopDownAim(_input.Move, _controller.FacingDirection)
                : ResolveAimDirection(_input.Move, _controller.Facing);
            Vector2 probeOrigin = (Vector2)transform.position + (!_controller.IsTopDown && Mathf.Abs(aimDir.x) > 0.5f ? new Vector2(0f, 0.08f) : Vector2.zero);
            Vector2 probeCenter = probeOrigin + aimDir * _config.ChewReachDistance;

            Chewable best = FindBestTarget(probeCenter, _config.ChewOverlapRadius);
            UpdateHighlight(best);

            bool wantsChew = _input.ChewHeld && _controller.IsGrounded && !_controller.IsMounted;
            if (!wantsChew)
            {
                ReleaseChew();
                return;
            }

            if (best == null)
            {
                ReleaseChew();
                return;
            }

            if (best.IsBlocked)
            {
                _controller.SetRooted(true);
                _animator?.SetChewing(false);
                if (_blockedCooldownTimer <= 0f)
                {
                    _blockedCooldownTimer = _config.BlockedFeedbackCooldown;
                    ChewBlocked?.Invoke(best);
                    GameManager.Instance?.NotifyCaption("Too tough to chew!");
                }

                return;
            }

            if (_activeTarget != best)
            {
                _activeTarget?.OnChewProgress(0f);
                _activeTarget = best;
                _progress.Reset();
            }

            _controller.SetRooted(true);
            Vector2 towardTile = (Vector2)best.transform.position - (Vector2)transform.position;
            _animator?.SetChewing(true, towardTile);

            float duration = best.GetChewDuration(_config);
            bool done = _progress.TickChew(Time.deltaTime, duration);
            best.OnChewProgress(_progress.Normalized);
            ChewProgressChanged?.Invoke(_progress.Normalized);

            if (done)
            {
                best.OnChewCompleted();
                ChewCompleted?.Invoke(best);
                _activeTarget = null;
                _progress.Reset();
                ChewProgressChanged?.Invoke(0f);
            }
        }

        private void ReleaseChew()
        {
            _controller.SetRooted(false);
            _animator?.SetChewing(false);

            if (_progress.Normalized > 0f)
            {
                _progress.TickDecay(Time.deltaTime, _config.ChewReleaseDecaySeconds);
                if (_activeTarget != null)
                {
                    _activeTarget.OnChewProgress(_progress.Normalized);
                }

                ChewProgressChanged?.Invoke(_progress.Normalized);

                if (_progress.Normalized <= 0f)
                {
                    _activeTarget = null;
                }
            }
            else
            {
                _activeTarget = null;
            }
        }

        private static Vector2 ResolveTopDownAim(Vector2 move, Vector2 facingDir)
        {
            Vector2 source = move.sqrMagnitude >= 0.04f ? move : facingDir;
            if (source.sqrMagnitude < 0.001f)
            {
                return Vector2.right;
            }

            if (Mathf.Abs(source.y) > Mathf.Abs(source.x))
            {
                return new Vector2(0f, Mathf.Sign(source.y));
            }

            return new Vector2(Mathf.Sign(source.x), 0f);
        }

        private static Vector2 ResolveAimDirection(Vector2 move, int facing)
        {
            if (move.sqrMagnitude < 0.04f)
            {
                return new Vector2(facing >= 0 ? 1f : -1f, 0f);
            }

            if (Mathf.Abs(move.y) > Mathf.Abs(move.x))
            {
                return new Vector2(0f, Mathf.Sign(move.y));
            }

            return new Vector2(Mathf.Sign(move.x), 0f);
        }

        private Chewable FindBestTarget(Vector2 center, float radius)
        {
            int count = Physics2D.OverlapCircle(center, radius, _filter, _hits);
            Chewable best = null;
            int bestPriority = int.MinValue;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hits[i];
                if (col == null)
                {
                    continue;
                }

                if (!col.TryGetComponent(out Chewable candidate))
                {
                    continue;
                }

                if (!candidate.CanChew && !candidate.IsBlocked)
                {
                    continue;
                }

                float distSq = ((Vector2)col.transform.position - center).sqrMagnitude;
                if (candidate.Priority > bestPriority || (candidate.Priority == bestPriority && distSq < bestDistSq))
                {
                    best = candidate;
                    bestPriority = candidate.Priority;
                    bestDistSq = distSq;
                }
            }

            return best;
        }
    }
}
