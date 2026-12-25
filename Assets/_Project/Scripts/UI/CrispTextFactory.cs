using UnityEngine;
using UnityEngine.UI;

namespace HamsterEscape.UI
{
    /// <summary>
    /// Creates razor-sharp UGUI Text by supersampling the font atlas at 2x resolution
    /// and scaling the RectTransform back down to 0.5x. Eliminates blurry LegacyRuntime.ttf
    /// rendering caused by CanvasScaler down/upscaling on desktop and Android displays.
    /// Also applies a crisp cocoa ink outline/shadow when requested.
    /// </summary>
    public static class CrispTextFactory
    {
        public const int Supersample = 2;

        public static void ApplyCrispFormatting(
            Text text,
            Font font,
            string content,
            int logicalFontSize,
            TextAnchor alignment,
            Color color,
            Vector2 logicalSize,
            bool addOutline = true,
            Color? outlineColor = null)
        {
            if (text == null)
            {
                return;
            }

            if (font != null)
            {
                text.font = font;
            }

            text.text = content;
            text.fontSize = Mathf.Clamp(logicalFontSize * Supersample, 16, 180);
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.resizeTextForBestFit = false;
            text.supportRichText = true;
            text.raycastTarget = false;

            RectTransform rt = text.rectTransform;
            rt.sizeDelta = logicalSize * Supersample;
            rt.localScale = Vector3.one * (1f / Supersample);

            if (addOutline)
            {
                Outline outline = text.GetComponent<Outline>();
                if (outline == null)
                {
                    outline = text.gameObject.AddComponent<Outline>();
                }

                outline.effectColor = outlineColor ?? new Color32(0x2E, 0x21, 0x18, 0xD8);
                outline.effectDistance = new Vector2(2f, -2f);
                outline.useGraphicAlpha = true;
            }
        }
    }
}
