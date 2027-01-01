using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using Undercooked.Questionnaire;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Undercooked.Tests.QuestionnaireScreen;

namespace Undercooked.Tests
{
    /// <summary>
    /// The questionnaire screen answered as a participant would: the test reads the text of each
    /// row, clicks its slider and presses the button. What matters is that each answer reaches
    /// the column of the question that was read, whatever order the EAPB items appear in.
    /// </summary>
    public class RoundQuestionnaireFlowTests
    {
        private readonly List<RoundAnswers> _received = new List<RoundAnswers>();
        private Random.State _previousRandom;
        private EventSystem[] _previousEventSystems;

        [SetUp]
        public void SetUp()
        {
            _received.Clear();
            _previousRandom = Random.state;
            _previousEventSystems = Object.FindObjectsOfType<EventSystem>();
        }

        [TearDown]
        public void TearDown()
        {
            Random.state = _previousRandom;
            CloseScreen();
            foreach (var eventSystem in Object.FindObjectsOfType<EventSystem>().Except(_previousEventSystems))
            {
                Object.DestroyImmediate(eventSystem.gameObject);
            }
        }

        [Test]
        public void EachAnswerGoesToTheColumnOfTheQuestionThatWasRead()
        {
            // Several seeds, because the EAPB items are shuffled every time.
            for (int seed = 0; seed < 5; seed++)
            {
                Random.InitState(seed);
                _received.Clear();
                RoundQuestionnaireUI.Open(true, _received.Add);

                // EAPB: the value depends only on the item, not on the row where it appeared.
                foreach (var row in Rows(EapbPage))
                {
                    int item = System.Array.FindIndex(RoundQuestionsConfig.EapbItems, i => i.Text == row.Question);
                    Assert.GreaterOrEqual(item, 0, row.Question);
                    Answer(row.Slider, EapbValue(item, seed));
                }
                Press(EapbPage);

                foreach (var row in Rows(RoundPage))
                {
                    int question = System.Array.FindIndex(RoundQuestionsConfig.RoundQuestions, q => q.Text == row.Question);
                    Assert.GreaterOrEqual(question, 0, row.Question);
                    Answer(row.Slider, RoundValue(question));
                }
                PressAndFinish(RoundPage);

                var answers = _received.Single();
                for (int i = 0; i < RoundQuestionsConfig.EapbItems.Length; i++)
                {
                    AssertAnswer(answers, RoundQuestionsConfig.EapbItems[i].Column, EapbValue(i, seed));
                }
                for (int i = 0; i < RoundQuestionsConfig.RoundQuestions.Length; i++)
                {
                    AssertAnswer(answers, RoundQuestionsConfig.RoundQuestions[i].Column, RoundValue(i));
                }
                CloseScreen();
            }
        }

        [Test]
        public void EapbOrderColumnHasTheItemsInTheOrderTheyWereShown()
        {
            Random.InitState(3);
            RoundQuestionnaireUI.Open(false, _received.Add);

            var shown = Rows(EapbPage)
                .Select(row => RoundQuestionsConfig.EapbItems.Single(i => i.Text == row.Question).Column.Replace("EAPB_", ""))
                .ToArray();
            AnswerAll(EapbPage);
            PressAndFinish(EapbPage);

            CollectionAssert.AreEquivalent(
                RoundQuestionsConfig.EapbItems.Select(i => i.Column.Replace("EAPB_", "")).ToArray(), shown);
            Assert.AreEqual(string.Join(",", shown), _received.Single().EapbOrder);
        }

        [Test]
        public void NothingIsAnsweredBeforeTheParticipantClicks()
        {
            RoundQuestionnaireUI.Open(true, _received.Add);

            foreach (var row in Rows(EapbPage).Concat(Rows(RoundPage)))
            {
                Assert.IsFalse(row.Slider.Answered, row.Question);
                Assert.IsFalse(row.Slider.handleRect.GetComponent<Image>().enabled, "Handle visible: " + row.Question);
            }
        }

        [Test]
        public void SlidersHaveTheRangeOfTheirScale()
        {
            RoundQuestionnaireUI.Open(true, _received.Add);

            foreach (var row in Rows(EapbPage))
            {
                Assert.AreEqual(0f, row.Slider.minValue, row.Question);
                Assert.AreEqual(100f, row.Slider.maxValue, row.Question);
                Assert.IsTrue(row.Slider.wholeNumbers, row.Question);
            }
            foreach (var row in Rows(RoundPage))
            {
                Assert.AreEqual(0f, row.Slider.minValue, row.Question);
                Assert.AreEqual(100f, row.Slider.maxValue, row.Question);
                Assert.IsTrue(row.Slider.wholeNumbers, row.Question);
            }
        }

        /// <summary>
        /// A hidden handle with its normal width would catch a first click near the middle and
        /// record 50 instead of the point that was clicked.
        /// </summary>
        [Test]
        public void HandleHasNoWidthUntilTheFirstClick()
        {
            RoundQuestionnaireUI.Open(true, _received.Add);

            foreach (var row in Rows(EapbPage).Concat(Rows(RoundPage)))
            {
                Assert.AreEqual(0f, row.Slider.handleRect.rect.width, row.Question);
                Answer(row.Slider, 47);
                Assert.Greater(row.Slider.handleRect.rect.width, 10f, row.Question);
                Assert.IsTrue(row.Slider.handleRect.GetComponent<Image>().enabled, row.Question);
            }
        }

        [Test]
        public void EapbLeadInAndAnchorsAppearOnce()
        {
            RoundQuestionnaireUI.Open(true, _received.Add);

            var texts = Page(EapbPage).GetComponentsInChildren<TextMeshProUGUI>(true).Select(t => t.text).ToList();

            Assert.AreEqual(1, texts.Count(t => t.Contains("Em relação a este momento")));
            foreach (string anchor in RoundQuestionsConfig.EapbAnchors)
            {
                Assert.AreEqual(1, texts.Count(t => t == anchor), anchor);
            }
        }

        [Test]
        public void EapbTextsFitInOneLine()
        {
            RoundQuestionnaireUI.Open(true, _received.Add);

            foreach (var text in Page(EapbPage).GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                float needed = text.GetPreferredValues(text.text, float.PositiveInfinity, float.PositiveInfinity).x;
                Assert.LessOrEqual(needed, text.rectTransform.sizeDelta.x, text.text);
            }
        }

        [Test]
        public void NothingBehindTheQuestionnaireShowsThrough()
        {
            RoundQuestionnaireUI.Open(true, _received.Add);

            var background = Screen().transform.Find("Background");
            Assert.AreEqual(1f, background.GetComponent<Image>().color.a);
            Assert.AreEqual(Vector2.zero, ((RectTransform)background).anchorMin);
            Assert.AreEqual(Vector2.one, ((RectTransform)background).anchorMax);
        }

        [Test]
        public void HandCursorShowsOverSlidersAndOnlyOverAnEnabledButton()
        {
            RoundQuestionnaireUI.Open(true, _received.Add);
            var pointer = new PointerEventData(EventSystem.current);

            foreach (var row in Rows(EapbPage))
            {
                var slider = row.Slider.GetComponent<HandCursor>();
                slider.OnPointerEnter(pointer);
                Assert.IsTrue(PointerCursor.IsPointerShown, row.Question);
                slider.OnPointerDown(pointer);
                slider.OnPointerExit(pointer);
                Assert.IsTrue(PointerCursor.IsPointerShown, "Lost while dragging: " + row.Question);
                slider.OnPointerUp(pointer);
                Assert.IsFalse(PointerCursor.IsPointerShown, row.Question);
            }

            var button = ButtonOf(EapbPage).GetComponent<HandCursor>();
            button.OnPointerEnter(pointer);
            Assert.IsFalse(PointerCursor.IsPointerShown, "Hand over a disabled button");
            button.OnPointerExit(pointer);

            AnswerAll(EapbPage);
            button.OnPointerEnter(pointer);
            Assert.IsTrue(PointerCursor.IsPointerShown, "No hand over the enabled button");
            button.OnPointerExit(pointer);
            Assert.IsFalse(PointerCursor.IsPointerShown);
        }

        [Test]
        public void PageDoesNotAdvanceWithOneQuestionMissing()
        {
            RoundQuestionnaireUI.Open(true, _received.Add);
            var rows = Rows(EapbPage);
            foreach (var row in rows.Skip(1)) Answer(row.Slider, 3);

            Assert.IsFalse(ButtonOf(EapbPage).interactable);
            Press(EapbPage);
            Assert.IsTrue(Page(EapbPage).gameObject.activeSelf, "Left the EAPB with a question missing");

            Answer(rows[0].Slider, 3);
            Assert.IsTrue(ButtonOf(EapbPage).interactable);
            Press(EapbPage);
            Assert.IsFalse(Page(EapbPage).gameObject.activeSelf);
            Assert.IsTrue(Page(RoundPage).gameObject.activeSelf);
            Assert.IsEmpty(_received, "The answers are sent only after the last page");
        }

        [Test]
        public void AnswersAreNotSentWithTheHelperQuestionMissing()
        {
            RoundQuestionnaireUI.Open(true, _received.Add);
            AnswerAll(EapbPage);
            Press(EapbPage);
            foreach (var row in Rows(RoundPage).Where(r => r.Question != "Quanto de vontade você tem de trocar de ajudante?"))
            {
                Answer(row.Slider, 50);
            }

            Press(RoundPage);

            Assert.IsEmpty(_received);
        }

        [Test]
        public void BeforeTheTutorialOnlyTheEapbIsAskedAndTheRestIsNa()
        {
            RoundQuestionnaireUI.Open(false, _received.Add);

            Assert.IsNull(Page(RoundPage));
            Assert.AreEqual(RoundQuestionsConfig.SendButton, ButtonOf(EapbPage).GetComponentInChildren<TextMeshProUGUI>().text);

            AnswerAll(EapbPage);
            PressAndFinish(EapbPage);

            var answers = _received.Single();
            foreach (var question in RoundQuestionsConfig.RoundQuestions)
            {
                Assert.IsFalse(answers.TryGet(question.Column, out _), question.Column);
            }
            StringAssert.EndsWith(";NA;NA;NA;NA;NA;", answers.Values());
        }

        [Test]
        public void PressingSendTwiceSendsTheAnswersOnce()
        {
            RoundQuestionnaireUI.Open(false, _received.Add);
            AnswerAll(EapbPage);

            PressAndFinish(EapbPage);
            PressAndFinish(EapbPage);

            Assert.AreEqual(1, _received.Count);
        }

        [Test]
        public void OpeningAgainWhileOpenKeepsTheFirstScreen()
        {
            RoundQuestionnaireUI.Open(true, _received.Add);
            var first = Screen();

            RoundQuestionnaireUI.Open(false, _ => Assert.Fail("The second screen should not exist"));

            Assert.AreEqual(1, Object.FindObjectsOfType<RoundQuestionnaireUI>().Length);
            Assert.AreSame(first, Screen());
        }

        /// <summary>From the click on the slider to the line in the file, as MenuPanelUI connects them.</summary>
        [Test]
        public void AnswersGivenOnTheScreenAreTheOnesInTheResultsFile()
        {
            using (var results = new TemporaryResults())
            {
                RoundQuestionnaireUI.Open(true, answers =>
                {
                    results.Database.setRoundAnswers(answers);
                    results.Database.setEmotionFeedback();
                    results.Database.writeCSV();
                });
                AnswerAll(EapbPage);
                Press(EapbPage);
                foreach (var row in Rows(RoundPage))
                {
                    Answer(row.Slider, row.Question.Contains("trocar de ajudante") ? 87 : 12);
                }
                PressAndFinish(RoundPage);

                string[] lines = results.Lines();
                Assert.AreEqual(2, lines.Length);
                string[] columns = lines[0].Split(';');
                string[] cells = lines[1].Split(';');
                Assert.AreEqual("87", cells[System.Array.IndexOf(columns, "Vontade_TrocarAjudante")]);
                Assert.AreEqual("12", cells[System.Array.IndexOf(columns, "Vontade_PararAgora")]);
                Assert.AreEqual("3", cells[System.Array.IndexOf(columns, "EAPB_sozinho")]);
            }
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        /// <summary>
        /// A different value for each item, so any swap shows. Almost all fall between two
        /// reference marks (0, 25, 50, 75, 100), so rounding to a mark would show too.
        /// </summary>
        private static int EapbValue(int item, int seed) => 3 + item * 11 + seed;

        private static int RoundValue(int question) => 7 + question * 19;

        private static void AssertAnswer(RoundAnswers answers, string column, int expected)
        {
            Assert.IsTrue(answers.TryGet(column, out int value), column);
            Assert.AreEqual(expected, value, column);
        }
    }
}
