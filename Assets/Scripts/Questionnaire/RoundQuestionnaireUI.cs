using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Undercooked.Questionnaire
{
    /// <summary>
    /// Questionnaire shown after the emojigrid, in place of the old SAM: page 1 is the EAPB,
    /// page 2 the round questions (feeling and motivation). Everything is built from code
    /// on its own overlay canvas (1920x1080 design, like the rest of the UI), so no scene or
    /// prefab had to change. Texts and options are in RoundQuestionsConfig.
    /// </summary>
    public class RoundQuestionnaireUI : MonoBehaviour
    {
        private static readonly Vector2 DesignResolution = new Vector2(1920f, 1080f);

        // Opaque: the emojigrid's panel and title and the kitchen are still drawn behind it.
        private static readonly Color BackgroundColor = new Color(0.16f, 0.13f, 0.10f, 1f);
        private static readonly Color BandColor = new Color(1f, 1f, 1f, 0.025f);
        private static readonly Color GuideColor = new Color(1f, 1f, 1f, 0.08f);
        private static readonly Color TextColor = new Color(1f, 0.97f, 0.9f, 1f);
        private static readonly Color HintColor = new Color(1f, 0.8f, 0.55f, 1f);
        private static readonly Color TrackColor = new Color(1f, 1f, 1f, 0.35f);
        private static readonly Color TickColor = new Color(1f, 1f, 1f, 0.6f);
        private static readonly Color HandleColor = new Color(1f, 0.62f, 0.2f, 1f);
        private static readonly Color ButtonColor = new Color(0.29f, 0.24f, 0.18f, 1f);
        private const float DisabledButtonAlpha = 0.35f;

        private const float RowTextWidth = 760f;
        private const float SliderAreaWidth = 960f;
        private const float SliderPadding = 110f; // room for the end anchor labels

        private static RoundQuestionnaireUI _open;

        private readonly List<Page> _pages = new List<Page>();
        private int _currentPage;
        private Action<RoundAnswers> _onFinished;
        private string _eapbOrder = "";
        private Button _buttonModel;

        private class Page
        {
            public GameObject Root;
            public readonly List<(string Column, AnswerSlider Slider)> Sliders = new List<(string, AnswerSlider)>();
            public Button Button;
            public TextMeshProUGUI Hint;
        }

        public static bool IsOpen => _open != null;

        /// <summary>
        /// Opens the questionnaire. onFinished receives the answers after the last page.
        /// includeRoundQuestions = false shows only the EAPB (used before the tutorial).
        /// hadAssistant = false leaves out the questions about the helper (phase without one).
        /// buttonModel is a button of the game whose look is copied; without it the button is plain.
        /// Does nothing if a questionnaire is already open.
        /// </summary>
        public static void Open(bool includeRoundQuestions, Action<RoundAnswers> onFinished,
            Button buttonModel = null, bool hadAssistant = true)
        {
            if (_open != null)
            {
                return;
            }

            var go = new GameObject("RoundQuestionnaire");
            _open = go.AddComponent<RoundQuestionnaireUI>();
            _open._buttonModel = buttonModel;
            _open.Build(includeRoundQuestions, hadAssistant, onFinished);
        }

        private void OnDestroy()
        {
            if (_open == this)
            {
                _open = null;
            }
        }

        // ------------------------------------------------------------------
        // Building
        // ------------------------------------------------------------------

        private void Build(bool includeRoundQuestions, bool hadAssistant, Action<RoundAnswers> onFinished)
        {
            _onFinished = onFinished;

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = DesignResolution;
            scaler.matchWidthOrHeight = 0f; // same as the game's canvases

            gameObject.AddComponent<GraphicRaycaster>();

            EnsureEventSystem();

            var background = CreateImage("Background", transform, BackgroundColor);
            Stretch(background.rectTransform);

            _pages.Add(BuildEapbPage(background.transform));
            if (includeRoundQuestions)
            {
                _pages.Add(BuildRoundPage(background.transform, hadAssistant));
            }

            for (int i = 0; i < _pages.Count; i++)
            {
                bool last = i == _pages.Count - 1;
                SetButtonLabel(_pages[i].Button,
                    last ? RoundQuestionsConfig.SendButton : RoundQuestionsConfig.NextButton);
                _pages[i].Root.SetActive(i == 0);
            }

            _currentPage = 0;
            RefreshButton();
        }

        /// <summary>
        /// EAPB page: the lead-in and the five anchors appear once, as the header of a table with
        /// one item per row. Vertical guides take each anchor down to the last slider.
        /// </summary>
        private Page BuildEapbPage(Transform parent)
        {
            var page = new Page { Root = CreateRect("EapbPage", parent).gameObject };
            Transform root = page.Root.transform;
            Stretch((RectTransform)root);

            CreateText("Instruction", root, RoundQuestionsConfig.EapbInstruction, 38,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(0f, 455f), new Vector2(1600f, 60f));

            var items = RoundQuestionsConfig.EapbItems.ToList();
            if (RoundQuestionsConfig.ShuffleEapbItems)
            {
                Shuffle(items);
            }
            _eapbOrder = string.Join(",", items.Select(i => i.Column.Replace("EAPB_", "")));

            const float headerY = 360f;
            const float firstRowY = 282f;
            const float rowHeight = 74f;
            const float textLeft = -780f;
            const float textWidth = 580f;
            const float trackLeft = -70f;
            const float trackWidth = 760f;
            const float trackCenterX = trackLeft + trackWidth / 2f;

            // Bands and guides first, so everything else is drawn over them.
            for (int i = 0; i < items.Count; i += 2)
            {
                var band = CreateImage("Band", root, BandColor);
                band.raycastTarget = false;
                Place(band.rectTransform, new Vector2(0f, firstRowY - i * rowHeight), new Vector2(1640f, rowHeight));
            }

            CreateText("LeadIn", root, RoundQuestionsConfig.EapbLeadIn, 34, FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft, new Vector2(textLeft + textWidth / 2f, headerY),
                new Vector2(textWidth, 60f));

            const int min = RoundQuestionsConfig.EapbMin;
            const int max = RoundQuestionsConfig.EapbMax;
            float guideTop = headerY - 26f;
            float guideBottom = firstRowY - (items.Count - 0.5f) * rowHeight;
            foreach (var anchor in RoundQuestionsConfig.EapbLabels())
            {
                float x = trackLeft + trackWidth * (anchor.Value - min) / (max - min);
                CreateText("Anchor", root, anchor.Text, 24, FontStyles.Normal, TextAlignmentOptions.Center,
                    new Vector2(x, headerY), new Vector2(240f, 40f));

                var guide = CreateImage("Guide", root, GuideColor);
                guide.raycastTarget = false;
                Place(guide.rectTransform, new Vector2(x, (guideTop + guideBottom) / 2f),
                    new Vector2(3f, guideTop - guideBottom));

                for (int i = 0; i < items.Count; i++)
                {
                    CreateTick(root, new Vector2(x, firstRowY - i * rowHeight));
                }
            }

            for (int i = 0; i < items.Count; i++)
            {
                float y = firstRowY - i * rowHeight;
                CreateText("Question", root, items[i].Text, 30, FontStyles.Normal, TextAlignmentOptions.MidlineLeft,
                    new Vector2(textLeft + textWidth / 2f, y), new Vector2(textWidth, rowHeight));
                var slider = CreateSlider(root, new Vector2(trackCenterX, y), trackWidth, min, max);
                slider.onAnswered = RefreshButton;
                page.Sliders.Add((items[i].Column, slider));
            }

            AddFooter(page, -452f);
            return page;
        }

        private Page BuildRoundPage(Transform parent, bool hadAssistant)
        {
            var page = new Page { Root = CreateRect("RoundPage", parent).gameObject };
            Stretch((RectTransform)page.Root.transform);

            CreateText("Title", page.Root.transform, RoundQuestionsConfig.RoundPageTitle, 44,
                FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(0f, 400f), new Vector2(1700f, 80f));

            // Rows share the space between the title and the button, up to 170 units apart,
            // so adding or removing a question in the config keeps the page readable.
            const float firstRowY = 290f;
            const float lastRowMinY = -310f;
            var questions = RoundQuestionsConfig.RoundQuestions.Where(q => hadAssistant || !q.AboutAssistant).ToArray();
            float rowHeight = questions.Length > 1
                ? Mathf.Min(170f, (firstRowY - lastRowMinY) / (questions.Length - 1))
                : 0f;
            float top = firstRowY;
            for (int i = 0; i < questions.Length; i++)
            {
                var slider = CreateRow(page.Root.transform, questions[i].Text, top - i * rowHeight, 32,
                    RoundQuestionsConfig.RoundMin, RoundQuestionsConfig.RoundMax, RoundQuestionsConfig.RoundLabels);
                page.Sliders.Add((questions[i].Column, slider));
            }

            AddFooter(page, -450f);
            return page;
        }

        /// <summary>
        /// One question: text on the left, slider on the right with a tick and a label under it
        /// at each label's value.
        /// </summary>
        private AnswerSlider CreateRow(Transform parent, string text, float y, float fontSize,
            int min, int max, IReadOnlyList<ScaleLabel> labels)
        {
            const float totalWidth = RowTextWidth + SliderAreaWidth;
            float left = -totalWidth / 2f;

            CreateText("Question", parent, text, fontSize, FontStyles.Normal, TextAlignmentOptions.MidlineLeft,
                new Vector2(left + RowTextWidth / 2f, y), new Vector2(RowTextWidth - 20f, 80f));

            float trackWidth = SliderAreaWidth - 2f * SliderPadding;
            float trackCenterX = left + RowTextWidth + SliderAreaWidth / 2f;

            // Ticks and labels first, so the slider handle is drawn over them.
            float labelWidth = labels.Count > 1 ? Mathf.Min(220f, trackWidth / (labels.Count - 1)) : 220f;
            for (int i = 0; i < labels.Count; i++)
            {
                float t = max > min ? Mathf.Clamp01((labels[i].Value - min) / (float)(max - min)) : 0.5f;
                float x = trackCenterX - trackWidth / 2f + t * trackWidth;

                CreateTick(parent, new Vector2(x, y + 12f));

                CreateText("Label", parent, labels[i].Text, 20, FontStyles.Normal, TextAlignmentOptions.Top,
                    new Vector2(x, y - 26f), new Vector2(labelWidth, 50f));
            }

            var slider = CreateSlider(parent, new Vector2(trackCenterX, y + 12f), trackWidth, min, max);
            slider.onAnswered = RefreshButton;
            return slider;
        }

        private static void CreateTick(Transform parent, Vector2 position)
        {
            var tick = CreateImage("Tick", parent, TickColor);
            tick.raycastTarget = false;
            Place(tick.rectTransform, position, new Vector2(3f, 26f));
        }

        private AnswerSlider CreateSlider(Transform parent, Vector2 position, float width, int min, int max)
        {
            // Root: an invisible, taller area so the slider is easy to click.
            var rootImage = CreateImage("Slider", parent, new Color(0f, 0f, 0f, 0f));
            Place(rootImage.rectTransform, position, new Vector2(width + 40f, 50f));

            var track = CreateImage("Track", rootImage.transform, TrackColor);
            track.raycastTarget = false;
            var trackRect = track.rectTransform;
            trackRect.anchorMin = new Vector2(0f, 0.5f);
            trackRect.anchorMax = new Vector2(1f, 0.5f);
            trackRect.sizeDelta = new Vector2(-40f, 8f);
            trackRect.anchoredPosition = Vector2.zero;

            var handleArea = CreateRect("Handle Slide Area", rootImage.transform);
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.sizeDelta = new Vector2(-40f, 0f);
            handleArea.anchoredPosition = Vector2.zero;

            var handle = CreateImage("Handle", handleArea, HandleColor);
            handle.raycastTarget = false;
            // Shorter than the clickable area, so it does not cover the labels under the track.
            handle.rectTransform.sizeDelta = new Vector2(24f, -16f);

            var slider = rootImage.gameObject.AddComponent<AnswerSlider>();
            slider.targetGraphic = handle;
            slider.handleRect = handle.rectTransform;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = true;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.SetValueWithoutNotify((min + max) / 2f);
            slider.SetAnswered(false);
            rootImage.gameObject.AddComponent<HandCursor>();
            return slider;
        }

        private void AddFooter(Page page, float y)
        {
            var buttonImage = CreateImage("Button", page.Root.transform, ButtonColor);
            Place(buttonImage.rectTransform, new Vector2(0f, y), new Vector2(320f, 76f));
            var button = buttonImage.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(OnButton);

            var label = CreateText("Label", buttonImage.transform, "", 34, FontStyles.Bold,
                TextAlignmentOptions.Center, Vector2.zero, new Vector2(320f, 80f));
            label.raycastTarget = false;
            if (_buttonModel != null)
            {
                CopyButtonLook(_buttonModel, button, label);
            }
            buttonImage.gameObject.AddComponent<HandCursor>();

            page.Button = button;
            page.Hint = CreateText("Hint", page.Root.transform, RoundQuestionsConfig.MissingAnswersHint, 24,
                FontStyles.Italic, TextAlignmentOptions.Center, new Vector2(0f, y + 74f), new Vector2(1200f, 40f));
            page.Hint.color = HintColor;
        }

        /// <summary>
        /// Gives target the shape, colors and outline of one of the game's own buttons. The label
        /// keeps the questionnaire's font, because the game's button font has no accents ("Próxima").
        /// </summary>
        internal static void CopyButtonLook(Button model, Button target, TextMeshProUGUI label)
        {
            var image = target.GetComponent<Image>();
            var modelImage = model.GetComponent<Image>();
            if (modelImage != null)
            {
                image.sprite = modelImage.sprite;
                image.type = modelImage.type;
                image.pixelsPerUnitMultiplier = modelImage.pixelsPerUnitMultiplier;
                image.color = modelImage.color;
            }

            target.colors = WithFadedDisabledColor(model.colors);

            var modelOutline = model.GetComponent<Outline>();
            if (modelOutline != null)
            {
                // The outline keeps its proportion to the button's height.
                float scale = image.rectTransform.sizeDelta.y / ((RectTransform)model.transform).sizeDelta.y;
                var outline = target.gameObject.AddComponent<Outline>();
                outline.effectColor = modelOutline.effectColor;
                outline.effectDistance = modelOutline.effectDistance * scale;
                outline.useGraphicAlpha = modelOutline.useGraphicAlpha;
            }

            var modelLabel = model.GetComponentInChildren<TextMeshProUGUI>(true);
            if (modelLabel != null)
            {
                label.color = modelLabel.color;
            }
        }

        /// <summary>
        /// The game's disabled color looks like an enabled button. For the buttons that start
        /// disabled, this makes it the normal color, faded.
        /// </summary>
        internal static ColorBlock WithFadedDisabledColor(ColorBlock colors)
        {
            var disabled = colors.normalColor;
            disabled.a = DisabledButtonAlpha / colors.colorMultiplier;
            colors.disabledColor = disabled;
            return colors;
        }

        // ------------------------------------------------------------------
        // Flow
        // ------------------------------------------------------------------

        private void RefreshButton()
        {
            if (_pages.Count == 0)
            {
                return;
            }
            var page = _pages[_currentPage];
            bool complete = !RoundQuestionsConfig.RequireAllAnswers || page.Sliders.All(s => s.Slider.Answered);
            page.Button.interactable = complete;
            page.Hint.gameObject.SetActive(!complete);
        }

        private void OnButton()
        {
            var page = _pages[_currentPage];
            if (RoundQuestionsConfig.RequireAllAnswers && !page.Sliders.All(s => s.Slider.Answered))
            {
                return;
            }

            if (_currentPage < _pages.Count - 1)
            {
                page.Root.SetActive(false);
                _currentPage++;
                _pages[_currentPage].Root.SetActive(true);
                RefreshButton();
                return;
            }

            var answers = CollectAnswers();
            var callback = _onFinished;
            _onFinished = null;
            Destroy(gameObject);
            callback?.Invoke(answers);
        }

        private RoundAnswers CollectAnswers()
        {
            var answers = new RoundAnswers { EapbOrder = _eapbOrder };
            foreach (var page in _pages)
            {
                foreach (var (column, slider) in page.Sliders)
                {
                    if (slider.Answered)
                    {
                        answers.Set(column, Mathf.RoundToInt(slider.value));
                    }
                }
            }
            return answers;
        }

        // ------------------------------------------------------------------
        // Helpers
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

        private static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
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

        private static void SetButtonLabel(Button button, string text)
        {
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
            {
                label.text = text;
            }
        }

        /// <summary>Centers a rect on the screen center plus position (design units).</summary>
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
