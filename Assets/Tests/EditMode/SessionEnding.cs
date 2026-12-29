using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Undercooked.Credits;
using Undercooked.Managers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Undercooked.Tests
{
    /// <summary>Ends a session as the game does: results, credits and the button that closes them.</summary>
    internal static class SessionEnding
    {
        /// <summary>
        /// The button takes the game back to the menu. Unity refuses to load a scene outside Play
        /// Mode, so the test stops right where the menu would open for the next participant.
        /// </summary>
        public static void EndSessionAndCloseCredits()
        {
            var previousEventSystems = Object.FindObjectsOfType<EventSystem>();
            var manager = ScriptableObject.CreateInstance<LevelManager>();
            try
            {
                manager.goToEndGame();
                CloseCredits();
            }
            finally
            {
                foreach (var screen in Object.FindObjectsOfType<CreditsUI>()) Object.DestroyImmediate(screen.gameObject);
                foreach (var eventSystem in Object.FindObjectsOfType<EventSystem>().Except(previousEventSystems))
                {
                    Object.DestroyImmediate(eventSystem.gameObject);
                }
                Object.DestroyImmediate(manager);
            }
        }

        public static void CloseCredits()
        {
            var button = Object.FindObjectOfType<CreditsUI>().GetComponentInChildren<Button>();
            // Destroy outside Play Mode only logs an error.
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            Assert.Throws<System.InvalidOperationException>(() => button.onClick.Invoke());
        }
    }
}
