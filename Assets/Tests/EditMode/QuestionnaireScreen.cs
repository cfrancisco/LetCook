using System.Collections.Generic;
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
    /// <summary>Reads and answers the questionnaire on the screen, as a participant would.</summary>
    internal static class QuestionnaireScreen
    {
        public const string EapbPage = "EapbPage";
        public const string RoundPage = "RoundPage";

        public static RoundQuestionnaireUI Screen()
        {
            return Object.FindObjectOfType<RoundQuestionnaireUI>();
        }

        public static void CloseScreen()
        {
            foreach (var screen in Object.FindObjectsOfType<RoundQuestionnaireUI>())
            {
                Object.DestroyImmediate(screen.gameObject);
            }
        }

        public static Transform Page(string name)
        {
            return Screen().transform.Find("Background/" + name);
        }

        public static Button ButtonOf(string page)
        {
            return Page(page).Find("Button").GetComponent<Button>();
        }

        /// <summary>Each question's text with its slider, from top to bottom.</summary>
        public static List<(string Question, AnswerSlider Slider)> Rows(string page)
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
        public static void Answer(AnswerSlider slider, int value)
        {
            slider.OnPointerDown(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
            slider.value = value;
        }

        public static void AnswerAll(string page)
        {
            foreach (var row in Rows(page)) Answer(row.Slider, 3);
        }

        public static void Press(string page)
        {
            ButtonOf(page).onClick.Invoke();
        }

        /// <summary>
        /// The last button closes the screen with Destroy, which outside Play Mode only logs an
        /// error; the test expects that message and removes the screen itself.
        /// </summary>
        public static void PressAndFinish(string page)
        {
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            Press(page);
        }
    }
}
