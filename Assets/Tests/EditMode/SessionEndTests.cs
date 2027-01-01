using NUnit.Framework;
using Undercooked.Credits;
using Undercooked.Managers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace Undercooked.Tests
{
    /// <summary>Checks on when the session ends (after Level10) and what happens then.</summary>
    public class SessionEndTests
    {
        [Test]
        public void SessionIsNotOverDuringTrainingOrLevels()
        {
            for (int i = 0; i <= LevelManager.LastLevelIndex; i++)
            {
                Assert.IsFalse(LevelManager.IsSessionOver(i), "level " + i);
            }
        }

        [Test]
        public void SessionIsOverAfterLevel10()
        {
            Assert.AreEqual(10, LevelManager.LastLevelIndex);
            Assert.IsTrue(LevelManager.IsSessionOver(11));
        }

        [Test]
        public void EndOfTheSessionDownloadsTheResultsAndOpensTheCredits()
        {
            var hadEventSystem = Object.FindObjectOfType<EventSystem>() != null;
            var manager = ScriptableObject.CreateInstance<LevelManager>();
            var results = new TemporaryResults();
            try
            {
                results.Database.writeCSV();
                // Outside the browser DataExport only logs the file it would download.
                LogAssert.Expect(LogType.Log, "[DataExport] Download skipped outside WebGL: " + results.Database.fileRecord.FilePath);

                manager.goToEndGame();

                Assert.IsTrue(CreditsUI.IsOpen);
            }
            finally
            {
                foreach (var screen in Object.FindObjectsOfType<CreditsUI>()) Object.DestroyImmediate(screen.gameObject);
                var eventSystem = Object.FindObjectOfType<EventSystem>();
                if (!hadEventSystem && eventSystem != null) Object.DestroyImmediate(eventSystem.gameObject);
                Object.DestroyImmediate(manager);
                results.Dispose();
            }
        }
    }
}
