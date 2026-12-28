using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using Undercooked.Questionnaire;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Undercooked.Tests
{
    /// <summary>
    /// The questionnaire screen answered as a participant would: the test reads the text of each
    /// row, clicks its slider and presses the button. What matters is that each answer reaches
    /// the column of the question that was read, whatever order the EAPB items appear in.
    /// </summary>
    public class RoundQuestionnaireFlowTests
    {
        private const string EapbPage = "EapbPage";
        private const string RoundPage = "RoundPage";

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
                    Answer(row.Slider, EapbValue(item));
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
                    AssertAnswer(answers, RoundQuestionsConfig.EapbItems[i].Column, EapbValue(i));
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
                Assert.AreEqual(1f, row.Slider.minValue, row.Question);
                Assert.AreEqual(5f, row.Slider.maxValue, row.Question);
                Assert.IsTrue(row.Slider.wholeNumbers, row.Question);
            }
            foreach (var row in Rows(RoundPage))
            {
                Assert.AreEqual(0f, row.Slider.minValue, row.Question);
                Assert.AreEqual(100f, row.Slider.maxValue, row.Question);
                Assert.IsTrue(row.Slider.wholeNumbers, row.Question);
            }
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
            string folder = Path.Combine(Path.GetTempPath(), "letscook-tests-" + System.Guid.NewGuid().ToString("N")) + "/";
            DataExport.FolderOverride = folder;
            var database = ScriptableObject.CreateInstance<DatabaseToCsv>();
            try
            {
                RoundQuestionnaireUI.Open(true, answers =>
                {
                    database.setRoundAnswers(answers);
                    database.setEmotionFeedback();
                    database.writeCSV();
                });
                AnswerAll(EapbPage);
                Press(EapbPage);
                foreach (var row in Rows(RoundPage))
                {
                    Answer(row.Slider, row.Question.Contains("trocar de ajudante") ? 87 : 12);
                }
                PressAndFinish(RoundPage);

                string[] lines = File.ReadAllLines(database.fileRecord.FilePath);
                Assert.AreEqual(2, lines.Length);
                string[] columns = lines[0].Split(';');
                string[] cells = lines[1].Split(';');
                Assert.AreEqual("87", cells[System.Array.IndexOf(columns, "Vontade_TrocarAjudante")]);
                Assert.AreEqual("12", cells[System.Array.IndexOf(columns, "Vontade_PararAgora")]);
                Assert.AreEqual("3", cells[System.Array.IndexOf(columns, "EAPB_sozinho")]);
            }
            finally
            {
                DataExport.FolderOverride = null;
                Object.DestroyImmediate(database);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private static int EapbValue(int item) => 1 + item % 5;

        private static int RoundValue(int question) => 7 + question * 19;

        private static void AssertAnswer(RoundAnswers answers, string column, int expected)
        {
            Assert.IsTrue(answers.TryGet(column, out int value), column);
            Assert.AreEqual(expected, value, column);
        }

        private static RoundQuestionnaireUI Screen()
        {
            return Object.FindObjectOfType<RoundQuestionnaireUI>();
        }

        private static void CloseScreen()
        {
            foreach (var screen in Object.FindObjectsOfType<RoundQuestionnaireUI>())
            {
                Object.DestroyImmediate(screen.gameObject);
            }
        }

        private static Transform Page(string name)
        {
            return Screen().transform.Find("Background/" + name);
        }

        private static Button ButtonOf(string page)
        {
            return Page(page).Find("Button").GetComponent<Button>();
        }

        /// <summary>Each question's text with its slider, from top to bottom.</summary>
        private static List<(string Question, AnswerSlider Slider)> Rows(string page)
        {
            var children = Page(page).Cast<Transform>().ToList();
            var questions = children.Where(c => c.name == "Question").ToList();
            var sliders = children.Where(c => c.name == "Slider").ToList();
            Assert.AreEqual(questions.Count, sliders.Count, page);

            var rows = new List<(string, AnswerSlider)>();
            foreach (var question in questions)
            {
                // The slider of a question is the one drawn at the same height.
                float y = ((RectTransform)question).anchoredPosition.y;
                var slider = sliders.OrderBy(s => Mathf.Abs(((RectTransform)s).anchoredPosition.y - y)).First();
                rows.Add((question.GetComponent<TextMeshProUGUI>().text, slider.GetComponent<AnswerSlider>()));
            }
            Assert.AreEqual(rows.Count, rows.Select(r => r.Item2).Distinct().Count(), "Two questions share a slider");
            return rows;
        }

        /// <summary>A left click on the slider, then the value where the participant let go.</summary>
        private static void Answer(AnswerSlider slider, int value)
        {
            slider.OnPointerDown(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
            slider.value = value;
        }

        private static void AnswerAll(string page)
        {
            foreach (var row in Rows(page)) Answer(row.Slider, 3);
        }

        private static void Press(string page)
        {
            ButtonOf(page).onClick.Invoke();
        }

        /// <summary>
        /// The last button closes the screen with Destroy, which outside Play Mode only logs an
        /// error; the test expects that message and removes the screen itself.
        /// </summary>
        private static void PressAndFinish(string page)
        {
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            Press(page);
        }
    }
}
