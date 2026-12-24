using UnityEngine;

namespace HamsterEscape
{
    /// <summary>
    /// Keeps a stretch-anchored RectTransform inside Screen.safeArea (notches / rounded corners in landscape).
    /// Falls back to the full screen when no safe-area inset is present.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rect;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreen;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            Apply();
        }

        private void OnEnable()
        {
            if (_rect == null) _rect = (RectTransform)transform;
            Apply();
        }

        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea || Screen.width != _lastScreen.x || Screen.height != _lastScreen.y)
                Apply();
        }

        public void Apply()
        {
            if (_rect == null) _rect = (RectTransform)transform;
            if (Screen.width <= 0 || Screen.height <= 0) return;

            Vector2 screen = new Vector2(Screen.width, Screen.height);
            Rect safe = Screen.safeArea;
            Rect anchors = CalculateAnchors(safe, screen);
            _rect.anchorMin = anchors.min;
            _rect.anchorMax = anchors.max;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
            _lastSafeArea = safe;
            _lastScreen = new Vector2Int(Screen.width, Screen.height);
        }

        /// <summary>Returns normalized anchorMin/anchorMax (as a Rect: xMin/yMin/xMax/yMax) for a pixel safe area.</summary>
        public static Rect CalculateAnchors(Rect safeAreaPixels, Vector2 screenSize)
        {
            if (screenSize.x <= 0f || screenSize.y <= 0f)
                return Rect.MinMaxRect(0f, 0f, 1f, 1f);

            float xMin = Mathf.Clamp01(safeAreaPixels.xMin / screenSize.x);
            float yMin = Mathf.Clamp01(safeAreaPixels.yMin / screenSize.y);
            float xMax = Mathf.Clamp01(safeAreaPixels.xMax / screenSize.x);
            float yMax = Mathf.Clamp01(safeAreaPixels.yMax / screenSize.y);
            if (xMax <= xMin || yMax <= yMin)
                return Rect.MinMaxRect(0f, 0f, 1f, 1f);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }
    }
}
