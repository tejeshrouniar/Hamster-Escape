using System.Collections.Generic;
using UnityEngine;

namespace HamsterEscape
{
    /// <summary>
    /// Code-driven hamster presentation. Two modes:
    ///  - Model mode (preferred when the supplied SM_Hamster_Pip FBX is wired in): the low-poly 3D model
    ///    is flipped, squashed/stretched, pitched and tinted procedurally from the player state.
    ///  - Sprite mode (fallback when no model is present): state frame sequences from the asset library
    ///    (or serialized placeholder fallbacks).
    /// </summary>
    public class PlayerVisuals : MonoBehaviour
    {
        [Header("3D model (optional, preferred)")]
        [SerializeField] private Transform modelRoot;
        [SerializeField] private Renderer[] modelRenderers;
        [SerializeField] private float modelScale = 1.15f;

        [Header("2D sprite fallback")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private float visualScale = 1.08f;

        [Header("Placeholder fallbacks")]
        [SerializeField] private Sprite[] fallbackIdle;
        [SerializeField] private Sprite[] fallbackRun;
        [SerializeField] private Sprite[] fallbackJump;
        [SerializeField] private Sprite[] fallbackFall;
        [SerializeField] private Sprite[] fallbackHurt;

        [Header("Animation")]
        [SerializeField] private float idleFps = 3f;
        [SerializeField] private float runFps = 10f;
        [SerializeField] private float jumpFps = 6f;
        [SerializeField] private float fallFps = 6f;
        [SerializeField] private float hurtDuration = 0.55f;

        private static readonly int TintProperty = Shader.PropertyToID("_Tint");

        private PlayerController _controller;
        private Rigidbody2D _body;
        private Sprite[] _idle, _run, _jump, _fall, _hurt;
        private string _state = "";
        private int _frame;
        private float _timer;
        private int _facing = 1;
        private float _squashX = 1f, _squashY = 1f;
        private float _hurtTimer;
        private Vector3 _baseLocalPosition;
        private bool _useModel;
        private MaterialPropertyBlock _tintBlock;
        private Color _appliedTint = Color.white;

        public int CurrentFrameIndex => _frame;
        public string CurrentState => _state;
        public bool UsesModel => _useModel;

        private void Awake()
        {
            _useModel = modelRoot != null;
            if (visualRoot == null) visualRoot = transform;
            if (!_useModel && spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (!_useModel && spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            _controller = GetComponentInParent<PlayerController>();
            _body = GetComponentInParent<Rigidbody2D>();
            _baseLocalPosition = visualRoot.localPosition;
            _facing = _controller != null ? _controller.Facing : 1;

            if (_useModel)
            {
                if (modelRenderers == null || modelRenderers.Length == 0)
                    modelRenderers = modelRoot.GetComponentsInChildren<Renderer>(true);
                _tintBlock = new MaterialPropertyBlock();
            }
            else
            {
                var library = GameAssetLibrary.Load();
                _idle = Resolve(library, AssetKeys.HamsterIdle, fallbackIdle);
                _run = Resolve(library, AssetKeys.HamsterRun, fallbackRun);
                _jump = Resolve(library, AssetKeys.HamsterJump, fallbackJump);
                _fall = Resolve(library, AssetKeys.HamsterFall, fallbackFall);
                _hurt = Resolve(library, AssetKeys.HamsterHurt, fallbackHurt);
            }

            ApplyPose(0f);
            ApplyState("idle", true);
        }

        private void OnDestroy()
        {
            if (_useModel && modelRenderers != null)
                ResetTint();
        }

        /// <summary>Editor/builder configuration for the sprite fallback path.</summary>
        public void Configure(SpriteRenderer renderer, Transform root, float scale, Sprite[] idle, Sprite[] run, Sprite[] jump, Sprite[] fall, Sprite[] hurt)
        {
            spriteRenderer = renderer;
            visualRoot = root;
            visualScale = scale;
            fallbackIdle = idle;
            fallbackRun = run;
            fallbackJump = jump;
            fallbackFall = fall;
            fallbackHurt = hurt;
        }

        /// <summary>Editor/builder configuration for the 3D model path.</summary>
        public void ConfigureModel(Transform root, Renderer[] renderers, float scale)
        {
            modelRoot = root;
            modelRenderers = renderers;
            modelScale = scale;
            visualRoot = root;
        }

        private static Sprite[] Resolve(GameAssetLibrary library, string key, Sprite[] fallback)
        {
            var frames = library != null ? library.GetFrames(key) : null;
            var list = new List<Sprite>();
            if (frames != null && frames.Length > 0)
            {
                for (int i = 0; i < frames.Length; i++)
                    if (frames[i] != null) list.Add(frames[i]);
            }
            if (list.Count == 0 && fallback != null)
            {
                for (int i = 0; i < fallback.Length; i++)
                    if (fallback[i] != null) list.Add(fallback[i]);
            }
            return list.ToArray();
        }

        public void SetFacing(int facing)
        {
            _facing = facing >= 0 ? 1 : -1;
        }

        public void NotifyJump()
        {
            _squashX = 0.82f;
            _squashY = 1.2f;
            _hurtTimer = 0f;
            ApplyState("jump", true);
        }

        public void NotifyLand(float impactVelocityY)
        {
            float amount = Mathf.Clamp(Mathf.Abs(impactVelocityY) * 0.012f, 0.06f, 0.22f);
            _squashX = 1f + amount;
            _squashY = 1f - amount;
        }

        public void NotifyHurt()
        {
            _hurtTimer = hurtDuration;
            _squashX = 0.9f;
            _squashY = 1.12f;
            ApplyState("hurt", true);
        }

        public void NotifyRespawn()
        {
            _hurtTimer = 0f;
            _squashX = 1f;
            _squashY = 1f;
            _facing = 1;
            _frame = 0;
            _timer = 0f;
            ApplyState("idle", true);
            ApplyPose(0f);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            _squashX = Mathf.MoveTowards(_squashX, 1f, dt * 6f);
            _squashY = Mathf.MoveTowards(_squashY, 1f, dt * 6f);
            if (_hurtTimer > 0f) _hurtTimer -= dt;

            Vector2 velocity = _body != null ? _body.linearVelocity : Vector2.zero;
            bool grounded = _controller != null && _controller.IsGrounded;

            string desired;
            if (_hurtTimer > 0f) desired = "hurt";
            else if (!grounded) desired = velocity.y > 0.4f ? "jump" : "fall";
            else if (Mathf.Abs(velocity.x) > 0.5f) desired = "run";
            else desired = "idle";

            ApplyState(desired, false);
            if (!_useModel) AdvanceFrames(desired, dt);
            ApplyPose(dt);
        }

        private void ApplyState(string state, bool force)
        {
            if (!force && _state == state) return;
            _state = state;
            _frame = 0;
            _timer = 0f;
            if (!_useModel) ApplyFrame();
        }

        private void AdvanceFrames(string state, float dt)
        {
            Sprite[] frames = FramesFor(state);
            if (frames == null || frames.Length <= 1) return;
            float fps = state == "run" ? runFps : state == "idle" ? idleFps : state == "hurt" ? 8f : 6f;
            _timer += dt;
            float step = 1f / Mathf.Max(0.01f, fps);
            while (_timer >= step)
            {
                _timer -= step;
                _frame = (_frame + 1) % frames.Length;
            }
            ApplyFrame();
        }

        private Sprite[] FramesFor(string state)
        {
            switch (state)
            {
                case "run": return _run;
                case "jump": return _jump;
                case "fall": return _fall;
                case "hurt": return _hurt;
                default: return _idle;
            }
        }

        private void ApplyFrame()
        {
            if (spriteRenderer == null) return;
            var frames = FramesFor(_state);
            if (frames == null || frames.Length == 0) return;
            _frame = Mathf.Clamp(_frame, 0, frames.Length - 1);
            var sprite = frames[_frame];
            if (sprite != null && spriteRenderer.sprite != sprite)
                spriteRenderer.sprite = sprite;
        }

        private void ApplyPose(float dt)
        {
            if (_useModel && modelRoot != null)
            {
                ApplyModelPose(dt);
                return;
            }
            if (visualRoot == null) return;

            string state = _state;
            float bob = 0f;
            float tilt = 0f;
            if (state == "run") bob = Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.045f;
            else if (state == "idle") bob = Mathf.Sin(Time.time * 2.6f) * 0.018f;
            else if (state == "jump") tilt = -7f;
            else if (state == "hurt") tilt = -12f;

            if (_hurtTimer > 0f)
            {
                tilt += Mathf.Sin(Time.unscaledTime * 45f) * 6f;
            }

            float scaleX = visualScale * _squashX;
            float scaleY = visualScale * _squashY;
            visualRoot.localScale = new Vector3(_facing * scaleX, scaleY, 1f);
            visualRoot.localPosition = new Vector3(_baseLocalPosition.x, _baseLocalPosition.y + bob, _baseLocalPosition.z);
            visualRoot.localRotation = Quaternion.Euler(0f, 0f, tilt);

            if (spriteRenderer != null)
            {
                Color target = _hurtTimer > 0f ? new Color(1f, 0.62f, 0.58f, 1f) : Color.white;
                float blend = 1f - Mathf.Exp(-18f * Mathf.Max(dt, 0f));
                spriteRenderer.color = Color.Lerp(spriteRenderer.color, target, blend);
            }
        }

        /// <summary>
        /// Procedural "static model" motion for the supplied low-poly hamster: run hop + waddle,
        /// nose-up jump, nose-down fall, tuck stretch on jump, squash on landing, hurt tilt + red flash.
        /// </summary>
        private void ApplyModelPose(float dt)
        {
            string state = _state;
            float t = Time.time;
            float bob = 0f;
            float pitchLocal = 0f; // positive = nose up relative to facing
            float breath = 0f;

            switch (state)
            {
                case "run":
                {
                    float cycle = t * 13f;
                    bob = Mathf.Abs(Mathf.Sin(cycle)) * 0.06f;
                    pitchLocal = 5f + Mathf.Sin(cycle) * 3.5f;
                    break;
                }
                case "idle":
                    bob = Mathf.Sin(t * 2.6f) * 0.012f;
                    breath = Mathf.Sin(t * 2.6f) * 0.02f;
                    break;
                case "jump":
                    pitchLocal = 11f;
                    break;
                case "fall":
                    pitchLocal = -13f;
                    break;
                case "hurt":
                    pitchLocal = -14f;
                    break;
            }

            if (_hurtTimer > 0f)
                pitchLocal += Mathf.Sin(Time.unscaledTime * 42f) * 7f;

            float worldPitch = _facing * pitchLocal;
            float scaleX = modelScale * _squashX * (1f + breath * 0.4f);
            float scaleY = modelScale * _squashY * (1f - breath);
            float scaleZ = modelScale * (1f + (1f - _squashY) * 0.45f);

            modelRoot.localScale = new Vector3(_facing * scaleX, scaleY, scaleZ);
            modelRoot.localPosition = new Vector3(_baseLocalPosition.x, _baseLocalPosition.y + bob, _baseLocalPosition.z);
            modelRoot.localRotation = Quaternion.Euler(0f, 0f, worldPitch);

            if (modelRenderers != null && modelRenderers.Length > 0)
            {
                Color target = _hurtTimer > 0f ? new Color(1f, 0.42f, 0.36f, 1f) : Color.white;
                float blend = 1f - Mathf.Exp(-18f * Mathf.Max(dt, 0f));
                Color tint = dt > 0f ? Color.Lerp(_appliedTint, target, blend) : target;
                ApplyTint(tint);
            }
        }

        private void ApplyTint(Color tint)
        {
            if (_tintBlock == null) _tintBlock = new MaterialPropertyBlock();
            if (ColorApproximately(tint, _appliedTint)) return;
            _appliedTint = tint;
            for (int i = 0; i < modelRenderers.Length; i++)
            {
                var r = modelRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_tintBlock);
                _tintBlock.SetColor(TintProperty, tint);
                r.SetPropertyBlock(_tintBlock);
            }
        }

        private void ResetTint()
        {
            if (_tintBlock == null) return;
            for (int i = 0; i < modelRenderers.Length; i++)
            {
                var r = modelRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_tintBlock);
                _tintBlock.SetColor(TintProperty, Color.white);
                r.SetPropertyBlock(_tintBlock);
            }
            _appliedTint = Color.white;
        }

        private static bool ColorApproximately(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.004f && Mathf.Abs(a.g - b.g) < 0.004f &&
                   Mathf.Abs(a.b - b.b) < 0.004f && Mathf.Abs(a.a - b.a) < 0.004f;
        }
    }
}
