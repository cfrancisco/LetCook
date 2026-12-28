using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Undercooked.Credits
{
    /// <summary>
    /// End credits, shown once at the end of the session. Built from code on its own overlay
    /// canvas (1920x1080 design, like the rest of the UI), so no scene or prefab had to change.
    /// Texts are in CreditsConfig.
    /// </summary>
    public class CreditsUI : MonoBehaviour
    {
        private static readonly Vector2 DesignResolution = new Vector2(1920f, 1080f);

        private static readonly Color BackgroundColor = new Color(0.16f, 0.13f, 0.10f, 0.97f);
        private static readonly Color TextColor = new Color(1f, 0.97f, 0.9f, 1f);
        private static readonly Color HeadingColor = new Color(1f, 0.8f, 0.55f, 1f);
        private static readonly Color ButtonColor = new Color(0.29f, 0.24f, 0.18f, 1f);

        private static CreditsUI _open;

        private Action _onClosed;

        public static bool IsOpen => _open != null;

        /// <summary>
        /// Shows the credits. onClosed runs when the participant presses the button.
        /// Does nothing if the credits are already open.
        /// </summary>
        public static void Open(Action onClosed)
        {
            if (_open != null)
            {
                return;
            }

            var go = new GameObject("Credits");
            _open = go.AddComponent<CreditsUI>();
            _open.Build(onClosed);
        }

        /// <summary>The credits as TextMeshPro rich text: each heading, then its lines.</summary>
        public static string BuildText()
        {
            string heading = ColorUtility.ToHtmlStringRGB(HeadingColor);
            var text = new StringBuilder();
            foreach (var section in CreditsConfig.Sections)
            {
                if (text.Length > 0)
                {
                    text.Append('\n');
                }
                text.Append("<b><color=#").Append(heading).Append('>').Append(section.Heading).Append("</color></b>\n");
                foreach (var line in section.Lines)
                {
                    text.Append(line).Append('\n');
                }
            }
            return text.ToString().TrimEnd('\n');
        }

        private void OnDestroy()
        {
            if (_open == this)
            {
                _open = null;
            }
        }

        private void Build(Action onClosed)
        {
            _onClosed = onClosed;

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1100; // above the questionnaire (1000)

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = DesignResolution;
            scaler.matchWidthOrHeight = 0f; // same as the game's canvases

            gameObject.AddComponent<GraphicRaycaster>();

            EnsureEventSystem();

            var background = CreateImage("Background", transform, BackgroundColor);
            Stretch(background.rectTransform);

            var title = CreateText("Title", background.transform, CreditsConfig.Title, 56, FontStyles.Bold,
                TextAlignmentOptions.Center, new Vector2(0f, 455f), new Vector2(1600f, 90f));
            title.enableAutoSizing = false;

            // One text box for every credit; auto-size keeps the whole list on screen.
            var body = CreateText("Body", background.transform, BuildText(), 30, FontStyles.Normal,
                TextAlignmentOptions.Top, new Vector2(0f, 0f), new Vector2(1600f, 760f));
            body.enableAutoSizing = true;
            body.fontSizeMin = 16f;
            body.fontSizeMax = 30f;
            body.lineSpacing = 4f;

            var buttonImage = CreateImage("Button", background.transform, ButtonColor);
            Place(buttonImage.rectTransform, new Vector2(0f, -460f), new Vector2(320f, 80f));
            var button = buttonImage.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(Close);

            var label = CreateText("Label", buttonImage.transform, CreditsConfig.CloseButton, 34, FontStyles.Bold,
                TextAlignmentOptions.Center, Vector2.zero, new Vector2(320f, 80f));
            label.enableAutoSizing = false;
        }

        private void Close()
        {
            var callback = _onClosed;
            _onClosed = null;
            Destroy(gameObject);
            callback?.Invoke();
        }

        // ------------------------------------------------------------------
        // Helpers (same layout rules as RoundQuestionnaireUI)
        // ------------------------------------------------------------------

        private static void EnsureEventSystem()
        {
            if (EventSystem.current == null && FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static Image CreateImage(string name, Transform parent, Color color)
        {
            var rect = CreateRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size,
            FontStyles style, TextAlignmentOptions alignment, Vector2 position, Vector2 boxSize)
        {
            var rect = CreateRect(name, parent);
            Place(rect, position, boxSize);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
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
        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
        }
    }
}
