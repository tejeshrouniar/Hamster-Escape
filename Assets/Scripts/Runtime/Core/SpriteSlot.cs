using System.Collections.Generic;
using UnityEngine;

namespace HamsterEscape
{
    /// <summary>
    /// Binds a SpriteRenderer to an asset-library slot. Supplied art in the library overrides the
    /// serialized placeholder fallback; if the library or slot is missing, the placeholder stays visible.
    /// Supports simple frame animation and runtime slot swaps (checkpoint off/on, plate up/down, door closed/open).
    /// </summary>
    public class SpriteSlot : MonoBehaviour
    {
        [SerializeField] private string slotKey;
        [SerializeField] private SpriteRenderer target;
        [SerializeField] private Sprite[] fallbackFrames;
        [SerializeField] private float framesPerSecond = 6f;
        [SerializeField] private bool loop = true;
        [SerializeField] private bool randomStartFrame = false;
        [SerializeField] private bool useUnscaledTime = false;

        private Sprite[] _frames;
        private int _frameIndex;
        private float _timer;
        private bool _initialized;

        public string CurrentKey { get; private set; }
        public int FrameCount => _frames != null ? _frames.Length : 0;
        public int FrameIndex => _frameIndex;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            if (_initialized && _frames != null && _frames.Length > 0 && target != null)
                ApplyFrame();
        }

        /// <summary>Editor/builder configuration. Call after AddComponent and before saving the scene.</summary>
        public void Configure(string key, SpriteRenderer renderer, Sprite[] fallbacks, float fps = 6f, bool loopFrames = true, bool randomStart = false, bool unscaled = false)
        {
            slotKey = key;
            target = renderer;
            fallbackFrames = fallbacks ?? new Sprite[0];
            framesPerSecond = fps;
            loop = loopFrames;
            randomStartFrame = randomStart;
            useUnscaledTime = unscaled;
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            if (target == null) target = GetComponent<SpriteRenderer>();
            if (target == null) target = GetComponentInChildren<SpriteRenderer>();
            Resolve(slotKey, fallbackFrames);
            if (randomStartFrame && _frames != null && _frames.Length > 1)
                _frameIndex = Random.Range(0, _frames.Length);
            else
                _frameIndex = 0;
            _timer = 0f;
            ApplyFrame();
        }

        /// <summary>Swaps to another library slot, using fallbackOverride when the library has no entry for the key.</summary>
        public void SetSlot(string key, Sprite[] fallbackOverride = null)
        {
            EnsureInitialized();
            Resolve(key, fallbackOverride ?? fallbackFrames);
            _frameIndex = 0;
            _timer = 0f;
            ApplyFrame();
        }

        private void Resolve(string key, Sprite[] fallbacks)
        {
            CurrentKey = key;
            var library = GameAssetLibrary.Load();
            var libraryFrames = library != null ? library.GetFrames(key) : null;
            if (libraryFrames != null && libraryFrames.Length > 0)
            {
                _frames = FilterValid(libraryFrames);
                if (_frames.Length > 0)
                {
                    _frameIndex = Mathf.Clamp(_frameIndex, 0, _frames.Length - 1);
                    return;
                }
            }
            _frames = FilterValid(fallbacks);
            _frameIndex = 0;
        }

        private static Sprite[] FilterValid(Sprite[] source)
        {
            if (source == null || source.Length == 0) return new Sprite[0];
            var list = new List<Sprite>(source.Length);
            for (int i = 0; i < source.Length; i++)
                if (source[i] != null) list.Add(source[i]);
            return list.ToArray();
        }

        private void ApplyFrame()
        {
            if (target == null || _frames == null || _frames.Length == 0) return;
            _frameIndex = Mathf.Clamp(_frameIndex, 0, _frames.Length - 1);
            var sprite = _frames[_frameIndex];
            if (sprite != null && target.sprite != sprite)
                target.sprite = sprite;
        }

        private void Update()
        {
            if (!_initialized) EnsureInitialized();
            if (_frames == null || _frames.Length <= 1 || framesPerSecond <= 0f || target == null) return;

            _timer += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            float step = 1f / framesPerSecond;
            bool changed = false;
            while (_timer >= step)
            {
                _timer -= step;
                if (loop)
                {
                    _frameIndex = (_frameIndex + 1) % _frames.Length;
                }
                else if (_frameIndex < _frames.Length - 1)
                {
                    _frameIndex++;
                }
                else
                {
                    _timer = 0f;
                    break;
                }
                changed = true;
            }
            if (changed) ApplyFrame();
        }
    }
}
