using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HamsterEscape.EditorTools
{
    /// <summary>uGUI construction helpers used by VerticalSliceBuilder. All sizes are in 1920x1080 reference pixels.</summary>
    public static class UiFactory
    {
        public static readonly Color PanelNavy = new Color(0.085f, 0.095f, 0.17f, 0.88f);
        public static readonly Color PanelNavySolid = new Color(0.10f, 0.115f, 0.20f, 0.985f);
        public static readonly Color AccentGold = new Color(1f, 0.82f, 0.36f, 1f);
        public static readonly Color TextCream = new Color(0.98f, 0.96f, 0.90f, 1f);
        public static readonly Color TextSoft = new Color(0.82f, 0.85f, 0.92f, 1f);
        public static readonly Color ButtonNormal = new Color(0.23f, 0.27f, 0.43f, 1f);
        public static readonly Color ButtonHighlight = new Color(0.34f, 0.40f, 0.62f, 1f);
        public static readonly Color ButtonPressed = new Color(0.17f, 0.20f, 0.33f, 1f);
        public static readonly Color ButtonDisabled = new Color(0.20f, 0.22f, 0.30f, 0.65f);
        public static readonly Color DimColor = new Color(0.02f, 0.025f, 0.05f, 0.66f);
        public static readonly Color FlashRed = new Color(0.82f, 0.12f, 0.08f, 0f);

        private static Font _font;

        public static Font DefaultFont
        {
            get
            {
                if (_font == null)
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        public static Sprite LoadUiSprite(string spriteName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderArtGenerator.UiPath(spriteName));
        }

        public static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = sizeDelta;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            var rt = CreateRect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image CreateImage(RectTransform rt, Sprite sprite, Color color, bool raycastTarget, bool sliced)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycastTarget;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = 1f;
            return image;
        }

        public static Image CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta, Color color, bool raycastTarget, bool sliced = true)
        {
            var rt = CreateRect(name, parent, anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta);
            return CreateImage(rt, LoadUiSprite(PlaceholderArtGenerator.UiPanel), color, raycastTarget, sliced);
        }

        public static Image CreateCircle(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta, string spriteName, Color color, bool raycastTarget)
        {
            var rt = CreateRect(name, parent, anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta);
            return CreateImage(rt, LoadUiSprite(spriteName), color, raycastTarget, false);
        }

        public static Text CreateText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta,
            string content, int fontSize, Color color, TextAnchor alignment, FontStyle style = FontStyle.Normal, bool wrap = false, float lineSpacing = 1.05f)
        {
            var rt = CreateRect(name, parent, anchorMin, anchorMax, pivot, anchoredPosition, sizeDelta);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = DefaultFont;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.text = content;
            text.raycastTarget = false;
            text.supportRichText = false;
            text.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = lineSpacing;
            return text;
        }

        public static Text CreateStretchText(Transform parent, string name, float paddingLeft, float paddingRight, float paddingTop, float paddingBottom,
            string content, int fontSize, Color color, TextAnchor alignment, FontStyle style = FontStyle.Normal, bool wrap = false, float lineSpacing = 1.05f)
        {
            var rt = CreateRect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = new Vector2(paddingLeft, paddingBottom);
            rt.offsetMax = new Vector2(-paddingRight, -paddingTop);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = DefaultFont;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.text = content;
            text.raycastTarget = false;
            text.supportRichText = false;
            text.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = lineSpacing;
            return text;
        }

        /// <summary>Creates a sliced-panel button with a centred bold label. Image color stays white; the ColorBlock carries the tint.</summary>
        public static Button CreateButton(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 anchoredPosition, Vector2 size,
            string label, int fontSize, out Text labelText, Color? normal = null, Color? labelColor = null)
        {
            Color normalColor = normal ?? ButtonNormal;
            Color textColor = labelColor ?? TextCream;

            var image = CreatePanel(name, parent, anchor, anchor, pivot, anchoredPosition, size, Color.white, true, true);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ApplyButtonColors(button, normalColor);

            labelText = CreateStretchText(image.transform, "Label", 18f, 18f, 6f, 8f, label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            return button;
        }

        /// <summary>Sets the button's target graphic to white and pushes the palette into the ColorBlock tint.</summary>
        public static void ApplyButtonColors(Button button, Color normalColor)
        {
            if (button == null) return;
            if (button.targetGraphic != null) button.targetGraphic.color = Color.white;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = Color.Lerp(normalColor, new Color(0.48f, 0.54f, 0.78f, 1f), 0.55f);
            colors.selectedColor = Color.Lerp(normalColor, new Color(0.48f, 0.54f, 0.78f, 1f), 0.55f);
            colors.pressedColor = ButtonPressed;
            colors.disabledColor = ButtonDisabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
        }
    }
}
