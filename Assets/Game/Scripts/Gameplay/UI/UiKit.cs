using UnityEngine;
using UnityEngine.UI;

namespace IronPerimeter.Gameplay
{
    /// <summary>Tiny helpers to build uGUI from code with the built-in font (no prefabs or TextMeshPro needed).</summary>
    public static class UiKit
    {
        public static readonly Color PanelColor = new Color(0.08f, 0.1f, 0.08f, 0.96f);
        public static readonly Color ButtonColor = new Color(0.2f, 0.26f, 0.19f, 1f);
        public static readonly Color PrimaryColor = new Color(0.22f, 0.5f, 0.26f, 1f);
        public static readonly Color DangerColor = new Color(0.55f, 0.2f, 0.18f, 1f);
        public static readonly Color SelectedColor = new Color(0.4f, 0.55f, 0.3f, 1f);
        public static readonly Color TextColor = new Color(0.95f, 0.97f, 0.92f, 1f);
        public static readonly Color DimTextColor = new Color(0.65f, 0.7f, 0.62f, 1f);

        private static Font _font;

        public static Font Font => _font != null ? _font : _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Box(string name, Transform parent, Color color, bool raycast)
        {
            var rect = Rect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return rect;
        }

        public static Text Label(string name, Transform parent, int size, TextAnchor anchor, Color color, bool bestFit = false)
        {
            var rect = Rect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = Font;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            if (bestFit)
            {
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = Mathf.Max(14, size / 2);
                text.resizeTextMaxSize = size;
            }

            return text;
        }

        public static Button MakeButton(string name, Transform parent, Color color, int fontSize, out Text label)
        {
            var rect = Box(name, parent, color, true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.8f);
            button.colors = colors;

            label = Label("Label", rect, fontSize, TextAnchor.MiddleCenter, TextColor, true);
            Stretch(label.rectTransform, 8f, 4f);
            return button;
        }

        public static void Stretch(RectTransform rect, float insetX = 0f, float insetY = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(insetX, insetY);
            rect.offsetMax = new Vector2(-insetX, -insetY);
        }

        /// <summary>Bottom-left anchored absolute placement in the parent's canvas units.</summary>
        public static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        public static void SetText(Text text, string value)
        {
            if (text.text != value)
            {
                text.text = value;
            }
        }
    }
}
