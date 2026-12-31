using HamsterEscape.Utilities;
using UnityEngine;

namespace HamsterEscape.UI
{
    /// <summary>
    /// Applies Screen.safeArea to a RectTransform on start, enable, and whenever resolution,
    /// cutout safe area, or Landscape Left/Right orientation changes.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private Rect _lastSafeArea;
        private int _lastWidth;
        private int _lastHeight;
        private ScreenOrientation _lastOrientation;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            Apply();
        }

        private void OnEnable()
        {
            Apply();
        }

        private void Update()
        {
            if (Screen.width != _lastWidth
                || Screen.height != _lastHeight
                || Screen.safeArea != _lastSafeArea
                || Screen.orientation != _lastOrientation)
            {
                Apply();
            }
        }

        public void Apply()
        {
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            _lastSafeArea = Screen.safeArea;
            _lastOrientation = Screen.orientation;

            if (_rectTransform == null)
            {
                _rectTransform = GetComponent<RectTransform>();
            }

            SafeAreaMath.ComputeNormalizedAnchors(_lastSafeArea, _lastWidth, _lastHeight, out Vector2 min, out Vector2 max);
            _rectTransform.anchorMin = min;
            _rectTransform.anchorMax = max;
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }
    }
}
