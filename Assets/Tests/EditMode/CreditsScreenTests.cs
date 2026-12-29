using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using Undercooked.Credits;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Undercooked.Tests
{
    /// <summary>The credits screen: what it shows and what happens when it is closed.</summary>
    public class CreditsScreenTests
    {
        private EventSystem[] _previousEventSystems;

        [SetUp]
        public void SetUp()
        {
            _previousEventSystems = Object.FindObjectsOfType<EventSystem>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var screen in Object.FindObjectsOfType<CreditsUI>())
            {
                Object.DestroyImmediate(screen.gameObject);
            }
            foreach (var eventSystem in Object.FindObjectsOfType<EventSystem>().Except(_previousEventSystems))
            {
                Object.DestroyImmediate(eventSystem.gameObject);
            }
        }

        [Test]
        public void ScreenShowsTheTitleTheCreditsAndTheButton()
        {
            CreditsUI.Open(null);

            Assert.IsTrue(CreditsUI.IsOpen);
            var texts = Object.FindObjectOfType<CreditsUI>().GetComponentsInChildren<TextMeshProUGUI>().Select(t => t.text).ToArray();
            CollectionAssert.Contains(texts, CreditsConfig.Title);
            CollectionAssert.Contains(texts, CreditsUI.BuildText());
            CollectionAssert.Contains(texts, CreditsConfig.CloseButton);
        }

        [Test]
        public void ClosingContinuesTheGameOnlyOnce()
        {
            int closed = 0;
            CreditsUI.Open(() => closed++);
            var button = Object.FindObjectOfType<CreditsUI>().GetComponentInChildren<Button>();
            Assert.AreEqual(0, closed, "Continued before the button was pressed");

            // Destroy outside Play Mode only logs an error, once per press.
            var destroyError = new Regex("Destroy may not be called from edit mode");
            LogAssert.Expect(LogType.Error, destroyError);
            LogAssert.Expect(LogType.Error, destroyError);
            button.onClick.Invoke();
            button.onClick.Invoke();

            Assert.AreEqual(1, closed);
        }

        [Test]
        public void OpeningAgainWhileOpenKeepsOneScreen()
        {
            CreditsUI.Open(null);
            CreditsUI.Open(null);

            Assert.AreEqual(1, Object.FindObjectsOfType<CreditsUI>().Length);
        }
    }
}
