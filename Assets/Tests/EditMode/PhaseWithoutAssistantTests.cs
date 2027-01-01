using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using TMPro;
using Undercooked.Appliances;
using Undercooked.Managers;
using Undercooked.Model;
using Undercooked.Player;
using Undercooked.Protocol;
using Undercooked.Questionnaire;
using Undercooked.Requests;
using Undercooked.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Undercooked.Tests
{
    /// <summary>A phase without a helper, and the passage that lets the chef do the helper's work.</summary>
    public class PhaseWithoutAssistantTests
    {
        private const string Kitchen = "Assets/Scenes/LevelTraining.unity";
        private const int Alone = 3;

        private readonly List<Object> _created = new List<Object>();
        private EventSystem[] _previousEventSystems;
        private LevelManager _previousManager;
        private int _previousLevel;
        private JObject _json;
        private Scene _scene;

        [SetUp]
        public void SetUp()
        {
            _previousEventSystems = Object.FindObjectsOfType<EventSystem>();
            _previousManager = LevelManager._instance;
            _previousLevel = LevelManager.currentLevelIndex;
            _json = JObject.Parse(ProtocolReaderTests.EmbeddedText());
            RemoveAssistant(_json["phases"][Alone - 1]);
            _json["gamesPerAssistant"]["Eva"] = 1;
        }

        [TearDown]
        public void TearDown()
        {
            QuestionnaireScreen.CloseScreen();
            foreach (var screen in Object.FindObjectsOfType<DialogUI>()) Object.DestroyImmediate(screen.gameObject);
            foreach (var eventSystem in Object.FindObjectsOfType<EventSystem>().Except(_previousEventSystems))
            {
                Object.DestroyImmediate(eventSystem.gameObject);
            }
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
            foreach (var item in _created.Where(i => i != null)) Object.DestroyImmediate(item);
            _created.Clear();
            ProtocolSession.Use(null);
            LevelManager._instance = _previousManager;
            LevelManager.currentLevelIndex = _previousLevel;
        }

        // ------------------------------------------------------------------
        // Configuration
        // ------------------------------------------------------------------

        [Test]
        public void GamesOfTheHelpersAddUpToThePhasesWithOne()
        {
            var config = Read().Config;

            Assert.IsNotNull(config, string.Join("\n", Read().Problems));
            Assert.AreEqual(10, config.Phases.Count);
            Assert.IsFalse(config.HasAssistantAt(Alone));
            Assert.IsTrue(config.HasAssistantAt(Alone + 1));
            Assert.IsFalse(config.HasAssistantAt(-1));
            Assert.IsFalse(config.HasAssistantAt(11));

            _json["gamesPerAssistant"]["Eva"] = 2;
            AssertRefused("gamesPerAssistant: a soma dos jogos (10) precisa ser igual ao número de fases com ajudante (9)");
        }

        [Test]
        public void ThePassageHasToBeOpen()
        {
            _json["phases"][Alone - 1]["openPassage"] = false;

            AssertRefused("Fase 3 > openPassage: ");
        }

        [Test]
        public void ThereIsNoSpeedForAHelperWhoIsNotThere()
        {
            _json["phases"][Alone - 1]["assistantSpeed"] = 4;

            AssertRefused("Fase 3 > assistantSpeed: ");
        }

        [Test]
        public void AHelperWhoIsNotThereCannotBePerfect()
        {
            _json["phases"][Alone - 1]["perfectAssistant"] = true;

            AssertRefused("Fase 3 > perfectAssistant: ");
        }

        // In the training, only a helper who has games can be chosen.
        [Test]
        public void TrainingHasNoHelperWhenNoPhaseHasOne()
        {
            foreach (var phase in _json["phases"]) RemoveAssistant(phase);
            foreach (var name in ProtocolConfig.AssistantNames) _json["gamesPerAssistant"][name] = 0;
            AssertRefused("training.hasAssistant: ");

            RemoveAssistant(_json["training"]);

            Assert.IsTrue(Read().IsValid, string.Join("\n", Read().Problems));
        }

        // ------------------------------------------------------------------
        // Before the phase
        // ------------------------------------------------------------------

        [Test]
        public void NobodyIsChosenAndNoGameIsUsed()
        {
            UseConfigAt(Alone);
            var manager = NewLevelManager();
            MainDatabase.LifeManager.EndSession();
            using (var results = new TemporaryResults())
            {
                try
                {
                    results.Database.setAssistant(Resources.Load<AssistentModel>("Assistant/Ana"));

                    manager.LoadAssistantScene(); // does not try to open the selection scene

                    Assert.IsTrue(DialogUI.IsOpen, "The message that takes the place of the selection");
                    Assert.That(results.Database._assistant.Nickname, Is.Null.Or.Empty);
                    CollectionAssert.AreEqual(new[] { 2, 2, 2, 2, 1 },
                        MainDatabase.LifeManager.GetInstance().dataFromAassistants);
                }
                finally
                {
                    MainDatabase.LifeManager.EndSession();
                }
            }
        }

        [Test]
        public void TheOtherPhasesStillOpenTheSelection()
        {
            UseConfigAt(Alone + 1);
            var manager = NewLevelManager();

            // Unity refuses to load a scene outside Play Mode.
            Assert.Throws<InvalidOperationException>(manager.LoadAssistantScene);
            Assert.IsFalse(DialogUI.IsOpen);
        }

        // ------------------------------------------------------------------
        // Kitchen
        // ------------------------------------------------------------------

        [TestCase(Alone, 6, -3.5f)]
        [TestCase(Alone + 1, 8, -5.5f)]
        public void PassageIsOpenOnTheLeft(int level, int purpleCounters, float startOfTheRow)
        {
            UseConfigAt(level);
            OpenKitchen();
            var passage = InScene<OpenPassage>().Single();

            Call(passage, "Awake");

            var purple = InScene<Countertop>().Where(c => c.isMiddle && c.gameObject.activeInHierarchy).ToArray();
            Assert.AreEqual(purpleCounters, purple.Length);
            Assert.AreEqual(startOfTheRow + 0.5f, purple.Min(c => c.transform.position.x), 0.01f);
            var row = passage.GetComponent<BoxCollider>();
            Assert.AreEqual(startOfTheRow, row.center.x - row.size.x / 2f, 0.01f);
            Assert.AreEqual(5.5f, row.center.x + row.size.x / 2f, 0.01f, "The other end stays closed");
        }

        [Test]
        public void ThereCanBeAPassageInAPhaseWithAHelper()
        {
            _json["phases"][0]["openPassage"] = true;
            UseConfigAt(1);
            OpenKitchen();

            Call(InScene<OpenPassage>().Single(), "Awake");

            Assert.AreEqual(6, InScene<Countertop>().Count(c => c.isMiddle && c.gameObject.activeInHierarchy));
            Assert.IsTrue(ProtocolSession.Config.HasAssistantAt(1));
        }

        [TestCase(Alone, 0, "Nenhum")]
        [TestCase(Alone + 1, 1, "Ana")]
        public void HelperIsNotInTheKitchen(int level, int helpers, string label)
        {
            int previous = PlayerPrefs.GetInt("selectedCharacter");
            PlayerPrefs.SetInt("selectedCharacter", 0); // Ana, left by the phase before
            try
            {
                UseConfigAt(level);
                OpenKitchen();
                var loader = InScene<LoadCharacter>().Single();

                Call(loader, "Awake");

                Assert.AreEqual(helpers, InScene<AssistantController>().Count(a => a.gameObject.activeInHierarchy));
                Assert.AreEqual(label, loader.label.text);
                Assert.AreEqual(helpers == 1, loader.GetComponent<FollowAssistent>().enabled);
                Assert.AreEqual(helpers == 1, loader.GetComponent<RequestController>().enabled);
            }
            finally
            {
                PlayerPrefs.SetInt("selectedCharacter", previous);
            }
        }

        [Test]
        public void TrainingTipsDoNotSendTheParticipantToAHelper()
        {
            OpenKitchen();
            var tutorial = InScene<TutorialManager>().Single();

            tutorial.UseTipsWithoutAssistant();

            // The tips 8 and 9 (ask for the delivery and wait for it) are skipped.
            foreach (int i in Enumerable.Range(0, 8))
            {
                var tip = tutorial.popUps[i].GetComponent<TextMeshProUGUI>();
                StringAssert.DoesNotContain("assistente", tip.text);
                Assert.IsTrue(tip.font.HasCharacters(tip.text), tip.text);
            }
        }

        // ------------------------------------------------------------------
        // Board
        // ------------------------------------------------------------------

        [Test]
        public void ChefWhoWalksAwayStopsCuttingButTheHelperDoesNot()
        {
            OpenKitchen();
            var board = InScene<ChoppingBoard>().First();
            Call(board, "Awake");
            var chef = InScene<PlayerController>().Single();
            int stops = 0;
            ChoppingBoard.ChoppingStatus count = _ => stops++;
            ChoppingBoard.OnChoppingStop += count;
            try
            {
                SetLastPlayer(board, chef);
                board.ToggleHighlightOff();
                Assert.AreEqual(1, stops);

                SetLastPlayer(board, null); // what the helper leaves
                board.ToggleHighlightOff();
                Assert.AreEqual(1, stops);
            }
            finally
            {
                ChoppingBoard.OnChoppingStop -= count;
            }
        }

        // ------------------------------------------------------------------
        // Results
        // ------------------------------------------------------------------

        [TestCase(Alone, 4)]
        [TestCase(Alone + 1, 5)]
        public void QuestionAboutTheHelperIsNotAskedWithoutOne(int level, int questions)
        {
            UseConfigAt(level);
            RoundAnswers sent = null;

            RoundQuestionnaireUI.Open(true, answers => sent = answers, null, ProtocolSession.Config.HasAssistantAt(level));
            QuestionnaireScreen.AnswerAll(QuestionnaireScreen.EapbPage);
            QuestionnaireScreen.Press(QuestionnaireScreen.EapbPage);
            Assert.AreEqual(questions, QuestionnaireScreen.Rows(QuestionnaireScreen.RoundPage).Count);
            QuestionnaireScreen.AnswerAll(QuestionnaireScreen.RoundPage);
            QuestionnaireScreen.PressAndFinish(QuestionnaireScreen.RoundPage);

            Assert.IsNotNull(sent);
            StringAssert.EndsWith(questions == 4 ? "3;3;3;3;NA;" : "3;3;3;3;3;", sent.Values());
        }

        [Test]
        public void FilesHaveNoHelperInThatPhase()
        {
            UseConfigAt(Alone);
            using (var results = new TemporaryResults())
            {
                results.Database.setAssistant(Resources.Load<AssistentModel>("Assistant/Ana"));
                results.Database.setNoAssistant();
                results.Database.CleanLevel();
                results.Database.setCurrentLevel(Alone);
                results.Database.writeCSV();

                string[] columns = results.Lines()[0].Split(';');
                string[] cells = results.Lines()[1].Split(';');
                foreach (var column in new[] { "nickname", "movement Speed", "probality To Sleep", "games Available", "personality" })
                {
                    Assert.AreEqual("", cells[Array.IndexOf(columns, column)], column);
                }
                Assert.AreEqual(columns.Length - 1 - 5, cells.Length - 1, "All the columns but the ones of the requests");
                var record = JObject.Parse(System.IO.File.ReadAllText(
                    results.Database.fileRecord.FilePath.Replace("_levels.csv", "_config.json")));
                var played = record["played"].Single();
                Assert.AreEqual(Alone, (int)played["level"]);
                Assert.IsFalse((bool)played["hasAssistant"]);
                Assert.AreEqual(JTokenType.Null, played["assistant"].Type);
            }
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private static void RemoveAssistant(JToken phase)
        {
            phase["hasAssistant"] = false;
            phase["openPassage"] = true;
        }

        private ProtocolReadResult Read()
        {
            return ProtocolReader.Read(_json.ToString());
        }

        private void AssertRefused(string expected)
        {
            var result = Read();
            Assert.IsFalse(result.IsValid);
            Assert.AreEqual(1, result.Problems.Count, string.Join("\n", result.Problems));
            StringAssert.Contains(expected, result.Problems[0]);
        }

        private void UseConfigAt(int level)
        {
            var result = Read();
            Assert.IsTrue(result.IsValid, string.Join("\n", result.Problems));
            ProtocolSession.Use(result);
            LevelManager.currentLevelIndex = level;
        }

        private LevelManager NewLevelManager()
        {
            foreach (var existing in Resources.FindObjectsOfTypeAll<LevelManager>()) Object.DestroyImmediate(existing);
            LevelManager._instance = null;
            int level = LevelManager.currentLevelIndex;
            var manager = LevelManager.GetInstance();
            LevelManager.currentLevelIndex = level;
            _created.Add(manager);
            return manager;
        }

        private void OpenKitchen()
        {
            _scene = EditorSceneManager.OpenPreviewScene(Kitchen);
        }

        private IEnumerable<T> InScene<T>() where T : Component
        {
            return _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
        }

        private static void SetLastPlayer(ChoppingBoard board, PlayerController chef)
        {
            typeof(Interactable).GetField("LastPlayerControllerInteracting", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(board, chef);
        }

        // Unity only calls them in Play Mode.
        private static void Call(object target, string name)
        {
            target.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, null);
        }
    }
}
