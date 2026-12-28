using System.IO;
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
            string folder = Path.Combine(Path.GetTempPath(), "letscook-tests-" + System.Guid.NewGuid().ToString("N")) + "/";
            var previousDatabase = DatabaseToCsv._instance;
            var hadEventSystem = Object.FindObjectOfType<EventSystem>() != null;
            DataExport.FolderOverride = folder;
            var database = ScriptableObject.CreateInstance<DatabaseToCsv>();
            DatabaseToCsv._instance = database;
            var manager = ScriptableObject.CreateInstance<LevelManager>();
            try
            {
                database.writeCSV();
                // Outside the browser DataExport only logs the file it would download.
                LogAssert.Expect(LogType.Log, "[DataExport] Download skipped outside WebGL: " + database.fileRecord.FilePath);

                manager.goToEndGame();

                Assert.IsTrue(CreditsUI.IsOpen);
            }
            finally
            {
                foreach (var screen in Object.FindObjectsOfType<CreditsUI>()) Object.DestroyImmediate(screen.gameObject);
                var eventSystem = Object.FindObjectOfType<EventSystem>();
                if (!hadEventSystem && eventSystem != null) Object.DestroyImmediate(eventSystem.gameObject);
                Object.DestroyImmediate(manager);
                Object.DestroyImmediate(database);
                DatabaseToCsv._instance = previousDatabase;
                DataExport.FolderOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }
    }
}
