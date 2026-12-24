using UnityEngine;

namespace HamsterEscape.Utilities
{
    /// <summary>
    /// Pure safe-area anchor conversion with fallback for invalid/zero screen rects.
    /// </summary>
    public static class SafeAreaMath
    {
        public static void ComputeNormalizedAnchors(Rect safeArea, int screenWidth, int screenHeight, out Vector2 anchorMin, out Vector2 anchorMax)
        {
            if (screenWidth <= 0 || screenHeight <= 0 || safeArea.width <= 0f || safeArea.height <= 0f)
            {
                anchorMin = Vector2.zero;
                anchorMax = Vector2.one;
                return;
            }

            float minX = Mathf.Clamp01(safeArea.xMin / screenWidth);
            float minY = Mathf.Clamp01(safeArea.yMin / screenHeight);
            float maxX = Mathf.Clamp01(safeArea.xMax / screenWidth);
            float maxY = Mathf.Clamp01(safeArea.yMax / screenHeight);

            if (maxX <= minX || maxY <= minY)
            {
                anchorMin = Vector2.zero;
                anchorMax = Vector2.one;
                return;
            }

            anchorMin = new Vector2(minX, minY);
            anchorMax = new Vector2(maxX, maxY);
        }
    }
}
