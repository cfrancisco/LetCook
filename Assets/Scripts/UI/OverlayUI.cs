using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Undercooked.UI
{
    /// <summary>
    /// Pieces for the texts and screens built from code, in the 1920x1080 design of the rest of the UI.
    /// </summary>
    internal static class OverlayUI
    {
        public static readonly Color TextColor = new Color(1f, 0.97f, 0.9f, 1f);
        public static readonly Color HintColor = new Color(1f, 0.8f, 0.55f, 1f);

        public static void AddCanvas(GameObject screen, int sortingOrder)
        {
            var canvas = screen.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = screen.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0f; // same as the game's canvases

            screen.AddComponent<GraphicRaycaster>();

            if (EventSystem.current == null && Object.FindObjectOfType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem");
                events.AddComponent<EventSystem>();
                events.AddComponent<StandaloneInputModule>();
            }
        }

        public static Image CreateImage(string name, Transform parent, Color color)
        {
            var image = CreateRect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        /// <summary>The text uses TextMeshPro's default font and never reads rich text tags.</summary>
        public static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size,
            FontStyles style, TextAlignmentOptions alignment, Vector2 position, Vector2 boxSize)
        {
            var rect = CreateRect(name, parent);
            Place(rect, position, boxSize);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.richText = false;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.color = TextColor;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        /// <summary>Centers a rect on the parent's center plus position (design units).</summary>
        public static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }
    }
}
