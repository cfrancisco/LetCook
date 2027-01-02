using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Undercooked.Credits;
using Undercooked.Managers;
using Undercooked.Protocol;
using Undercooked.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

namespace Undercooked.Tests
{
    /// <summary>
    /// Button "Iniciar fase aleatória": one phase of the configuration in use, straight away, in
    /// files that nobody can take for research data.
    /// </summary>
    public class TestPhaseTests
    {
        private const string SelectedHelper = "selectedCharacter";

        private TemporaryResults _results;
        private LevelManager _manager;
        private LevelManager _previousManager;
        private EventSystem[] _previousEventSystems;
        private int _previousIndex;
        private int _previousHelper;

        [SetUp]
        public void SetUp()
        {
            _previousEventSystems = Object.FindObjectsOfType<EventSystem>();
            _previousIndex = LevelManager.currentLevelIndex;
            _previousHelper = PlayerPrefs.GetInt(SelectedHelper);
            _previousManager = LevelManager._instance;
            _results = new TemporaryResults();

            // A configuration with 4 phases, as a researcher could make.
            var json = JObject.Parse(ProtocolReaderTests.EmbeddedText());
            json["phases"] = new JArray(((JArray)json["phases"]).Take(4));
            json["gamesPerAssistant"] = new JObject { ["Ana"] = 0, ["Breno"] = 4, ["Carlos"] = 0, ["Danilo"] = 0, ["Eva"] = 0 };
            ProtocolSession.Use(ProtocolReader.Read(json.ToString()), "configuracao-adriana-1", testLink: true);
            Assert.IsTrue(ProtocolSession.Result.IsValid, string.Join("\n", ProtocolSession.Result.Problems));

            LevelManager._instance = null;
            _manager = LevelManager.GetInstance();
        }

        [TearDown]
        public void TearDown()
        {
            ProtocolSession.Use(null);
            OpensAnotherScene(_manager.GoBackToMenu); // also ends the test phase
            foreach (var screen in Object.FindObjectsOfType<DialogUI>()) Object.DestroyImmediate(screen.gameObject);
            foreach (var screen in Object.FindObjectsOfType<CreditsUI>()) Object.DestroyImmediate(screen.gameObject);
            foreach (var eventSystem in Object.FindObjectsOfType<EventSystem>().Except(_previousEventSystems))
            {
                Object.DestroyImmediate(eventSystem.gameObject);
            }
            Object.DestroyImmediate(_manager);
            LevelManager._instance = _previousManager;
            LevelManager.currentLevelIndex = _previousIndex;
            PlayerPrefs.SetInt(SelectedHelper, _previousHelper);
            _results.Dispose();
        }

        [Test]
        public void GoesStraightToAPhaseOfTheConfiguration()
        {
            for (int i = 0; i < 20; i++)
            {
                OpensAnotherScene(_manager.StartTestPhase);

                Assert.IsTrue(LevelManager.IsTestPhase);
                Assert.That(LevelManager.currentLevelIndex, Is.InRange(1, 4), "0 is the training");
                Assert.AreEqual(LevelManager.currentLevelIndex, DatabaseToCsv.GetInstance()._level);
                Assert.AreEqual("Breno", DatabaseToCsv.GetInstance()._assistant.Nickname, "The only helper with games");
                Assert.AreEqual(1, PlayerPrefs.GetInt(SelectedHelper), "The helper that appears in the kitchen");
            }
        }

        [Test]
        public void EndsAfterOnePhaseWithTheFilesMarkedAsTest()
        {
            OpensAnotherScene(_manager.StartTestPhase);
            var database = DatabaseToCsv.GetInstance();
            string csv = database.fileRecord.FilePath;

            Assert.IsTrue(LevelManager.IsSessionOver(LevelManager.currentLevelIndex));
            database.writeCSV();
            _manager.goToEndGame();

            StringAssert.StartsWith("teste_", Path.GetFileName(csv));
            var record = JObject.Parse(File.ReadAllText(csv.Replace("_levels.csv", "_config.json")));
            Assert.IsTrue((bool)record["test"]);
            Assert.IsTrue((bool)record["complete"]);
            Assert.AreEqual("configuracao-adriana-1", (string)record["linkConfig"]);
            Assert.AreEqual(1, record["played"].Count());
            Assert.IsTrue(DialogUI.IsOpen);
            Assert.IsFalse(CreditsUI.IsOpen, "The credits are for the participants");
        }

        [TestCase("rascunho", false)]
        [TestCase("configuracao-adriana-1", true)]
        [TestCase(null, true)]
        public void WholeSessionOfADraftOrATestLinkIsMarkedAsTest(string linkName, bool testLink)
        {
            ProtocolSession.Use(ProtocolReader.Read(ProtocolReaderTests.EmbeddedText()), linkName, testLink);
            DatabaseToCsv.EndSession();

            // Not only the first participant in the same tab.
            for (int i = 0; i < 2; i++)
            {
                var database = DatabaseToCsv.GetInstance();
                string csv = database.fileRecord.FilePath;
                database.writeCSV();

                Assert.IsFalse(LevelManager.IsTestPhase, "All the phases are played");
                StringAssert.StartsWith("teste_", Path.GetFileName(csv));
                var record = JObject.Parse(File.ReadAllText(csv.Replace("_levels.csv", "_config.json")));
                Assert.IsTrue((bool)record["test"]);
                Assert.AreEqual(linkName, (string)record["linkConfig"]);
                OpensAnotherScene(_manager.GoBackToMenu);
            }
        }

        [Test]
        public void NextSessionIsNotATest()
        {
            // The game without a configuration: it has the button, and its whole session is research data.
            ProtocolSession.Use(ProtocolReader.Read(ProtocolReaderTests.EmbeddedText()));
            OpensAnotherScene(_manager.StartTestPhase);
            OpensAnotherScene(_manager.GoBackToMenu);

            Assert.IsFalse(LevelManager.IsTestPhase);
            Assert.IsFalse(DatabaseToCsv.IsSessionOpen);
            Assert.AreEqual(0, LevelManager.currentLevelIndex);
            StringAssert.DoesNotStartWith("teste_", Path.GetFileName(DatabaseToCsv.GetInstance().fileRecord.FilePath));
        }

        /// <summary>Unity refuses to load a scene outside Play Mode, so the test stops right there.</summary>
        private static void OpensAnotherScene(TestDelegate action)
        {
            Assert.Throws<InvalidOperationException>(action);
        }
    }
}
