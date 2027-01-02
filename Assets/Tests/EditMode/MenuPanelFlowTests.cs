using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Undercooked.Credits;
using Undercooked.Managers;
using Undercooked.Protocol;
using Undercooked.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Undercooked.Tests.QuestionnaireScreen;

namespace Undercooked.Tests
{
    /// <summary>
    /// The real MenuPanelUI.prefab, from the end of a level to the line in the results file.
    /// If anything fails on the way, the round is not recorded.
    /// </summary>
    public class MenuPanelFlowTests
    {
        private GameObject _panel;
        private GameObject _difficultyPanel;
        private LevelManager _manager;
        private LevelManager _previousManager;
        private int _previousIndex;
        private LevelDataScores _scores;
        private TemporaryResults _results;
        private EventSystem[] _previousEventSystems;

        [SetUp]
        public void SetUp()
        {
            _previousEventSystems = Object.FindObjectsOfType<EventSystem>();
            _results = new TemporaryResults();

            _previousManager = LevelManager._instance;
            _previousIndex = LevelManager.currentLevelIndex;
            LevelManager._instance = null;
            _manager = LevelManager.GetInstance();
            _scores = new LevelDataScores(_manager);

            _panel = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/MenuPanelUI.prefab"));
            // LevelTraining.unity fills this field in the scene and not in the prefab.
            _difficultyPanel = new GameObject("Difficulty panel");
            var serialized = new SerializedObject(_panel.GetComponentInChildren<MenuPanelUI>(true));
            serialized.FindProperty("feedbackDificultMenu").objectReferenceValue = _difficultyPanel;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            CloseScreen();
            foreach (var screen in Object.FindObjectsOfType<CreditsUI>()) Object.DestroyImmediate(screen.gameObject);
            foreach (var screen in Object.FindObjectsOfType<DialogUI>()) Object.DestroyImmediate(screen.gameObject);
            ProtocolSession.Use(null);
            Object.DestroyImmediate(_panel);
            Object.DestroyImmediate(_difficultyPanel);
            foreach (var eventSystem in Object.FindObjectsOfType<EventSystem>().Except(_previousEventSystems))
            {
                Object.DestroyImmediate(eventSystem.gameObject);
            }
            _scores.Restore();
            if (_manager != _previousManager) Object.DestroyImmediate(_manager);
            LevelManager._instance = _previousManager;
            LevelManager.currentLevelIndex = _previousIndex;
            _results.Dispose();
        }

        [Test]
        public void EndOfALevelOpensTheEmojiGridAndMovesToTheNextLevel()
        {
            LevelManager.currentLevelIndex = 3;

            MenuPanelUI.HandleGoToFeedbackMenu();

            Assert.AreEqual(4, LevelManager.currentLevelIndex);
        }

        [Test]
        public void SendingTheLastQuestionnaireRecordsTheRoundAndEndsTheSession()
        {
            _results.Database.setCurrentLevel(10);
            LevelManager.currentLevelIndex = 10;
            MenuPanelUI.HandleGoToFeedbackMenu();
            _results.Database.setLastEmojiGrid(new Vector2Int(-25, 40));

            MenuPanelUI.HandleGoToRoundQuestions();
            AnswerAll(EapbPage);
            Press(EapbPage);
            foreach (var row in Rows(RoundPage)) Answer(row.Slider, 64);
            PressAndFinish(RoundPage);

            string[] lines = _results.Lines();
            Assert.AreEqual(2, lines.Length, "Header and one line");
            string[] columns = lines[0].Split(';');
            string[] cells = lines[1].Split(';');
            Assert.AreEqual("10", cells[System.Array.IndexOf(columns, "level")]);
            Assert.AreEqual("-25", cells[System.Array.IndexOf(columns, "EmojiGrid After Round(X)")]);
            Assert.AreEqual("40", cells[System.Array.IndexOf(columns, "EmojiGrid After Round(Y)")]);
            Assert.AreEqual("64", cells[System.Array.IndexOf(columns, "Vontade_TrocarAjudante")]);
            Assert.IsTrue(CreditsUI.IsOpen, "The session did not end after level 10");
        }

        [Test]
        public void QuestionnaireButtonLooksLikeTheEmojiGridSendButton()
        {
            var model = _panel.GetComponentsInChildren<Button>(true).Single(b =>
                b.name == "SendEmojiGridButton" && b.transform.parent.name == "EmojiGridLayer");
            LevelManager.currentLevelIndex = 3;
            MenuPanelUI.HandleGoToFeedbackMenu();
            _results.Database.setLastEmojiGrid(Vector2Int.zero);

            MenuPanelUI.HandleGoToRoundQuestions();

            foreach (var button in new[] { ButtonOf(EapbPage), ButtonOf(RoundPage) })
            {
                Assert.IsNotNull(button.image.sprite);
                Assert.AreSame(model.image.sprite, button.image.sprite);
                Assert.AreEqual(model.image.color, button.image.color);
                Assert.AreEqual(model.colors.normalColor, button.colors.normalColor);
                Assert.AreEqual(model.colors.highlightedColor, button.colors.highlightedColor);
                Assert.AreEqual(model.GetComponent<Outline>().effectColor, button.GetComponent<Outline>().effectColor);
                Assert.Less(button.colors.disabledColor.a * button.colors.colorMultiplier, 0.5f,
                    "The disabled button must look disabled");
            }
        }

        [Test]
        public void EmojiGridIsOnlySentAfterAClick()
        {
            // An answer that was never sent doesn't count for this round.
            _results.Database.setLastEmojiGrid(new Vector2Int(9, 9));
            LevelManager.currentLevelIndex = 3;
            MenuPanelUI.HandleGoToFeedbackMenu();
            var send = EmojiGridButton();
            var hint = send.transform.parent.Find("MissingAnswerHint").gameObject;

            Assert.IsFalse(send.interactable);
            Assert.IsTrue(hint.activeSelf);
            MenuPanelUI.HandleGoToRoundQuestions();
            Assert.IsNull(QuestionnaireScreen.Screen(), "The questionnaire opened without an answer in the emojigrid");

            // What EmojiGridHandler does on the first click.
            _results.Database.setLastEmojiGrid(new Vector2Int(-25, 40));
            MenuPanelUI.RefreshEmojiGridSendButton();

            Assert.IsTrue(send.interactable);
            Assert.IsFalse(hint.activeSelf);
            MenuPanelUI.HandleGoToRoundQuestions();
            Assert.IsNotNull(QuestionnaireScreen.Screen());
        }

        // ------------------------------------------------------------------
        // Leaving before the end
        // ------------------------------------------------------------------

        [Test]
        public void LeavingDownloadsWhatWasRecordedMarkedAsIncomplete()
        {
            _results.Database.setCurrentLevel(3);
            _results.Database.writeCSV();
            string csv = _results.Database.fileRecord.FilePath;
            LevelManager.currentLevelIndex = 4;

            MenuPanelUI.HandleQuitButton();

            Assert.IsTrue(DialogUI.IsOpen, "The person must be warned first");
            Assert.IsTrue(DatabaseToCsv.IsSessionOpen);
            PressInDialogAndLoadScene("Confirm", "[DataExport] Download skipped outside WebGL: " + csv +
                " as incompleta_" + System.IO.Path.GetFileName(csv));

            Assert.IsFalse(DatabaseToCsv.IsSessionOpen, "The next person would continue this session");
            Assert.AreEqual(0, LevelManager.currentLevelIndex);
            StringAssert.Contains("\"complete\": false", System.IO.File.ReadAllText(csv.Replace("_levels.csv", "_config.json")));
        }

        [Test]
        public void GivingUpOnLeavingKeepsTheSession()
        {
            _results.Database.writeCSV();
            LevelManager.currentLevelIndex = 4;

            MenuPanelUI.HandleQuitButton();
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            DialogButton("Cancel").onClick.Invoke();

            Assert.IsTrue(DatabaseToCsv.HasRecords);
            Assert.AreEqual(4, LevelManager.currentLevelIndex);
        }

        [Test]
        public void LeavingWithoutASessionOnlyShowsAMessage()
        {
            DatabaseToCsv.EndSession();

            MenuPanelUI.HandleQuitButton();

            Assert.IsNotNull(DialogButton("Confirm"));
            Assert.IsNull(DialogButton("Cancel"), "There is nothing to decide");
        }

        [Test]
        public void TestPhaseDoesNotThrowAwayASessionInProgress()
        {
            _results.Database.writeCSV();

            MenuPanelUI.HandleStartTestPhaseButton();

            Assert.IsTrue(DialogUI.IsOpen);
            Assert.IsTrue(DatabaseToCsv.HasRecords);
            Assert.IsFalse(LevelManager.IsTestPhase);
        }

        // ------------------------------------------------------------------
        // Start screen
        // ------------------------------------------------------------------

        [TestCase(null, false, true, null)]
        [TestCase("configuracao-adriana-1", false, false, "Configuração: adriana-1")]
        [TestCase("configuracao-adriana-1", true, true, "Configuração: adriana-1 (link de teste)")]
        [TestCase("rascunho", false, true, "Rascunho não publicado: padrao-0")]
        public void StartScreenShowsTheConfigurationOfTheLink(string linkName, bool testLink, bool testButton, string label)
        {
            ProtocolSession.Use(ProtocolReader.Read(ProtocolReaderTests.EmbeddedText()), linkName, testLink);
            var menu = _panel.GetComponentInChildren<MenuPanelUI>(true);

            menu.SetUpStartScreen();

            var screen = _panel.GetComponentsInChildren<Transform>(true).Single(t => t.name == "InitialMenu");
            Assert.AreEqual(testButton, screen.Find("StartGameButton").gameObject.activeSelf);
            var name = screen.Find("ConfigName");
            Assert.AreEqual(label, name != null ? name.GetComponent<TMPro.TextMeshProUGUI>().text : null);
        }

        private Button EmojiGridButton()
        {
            return _panel.GetComponentsInChildren<Button>(true).Single(b =>
                b.name == "SendEmojiGridButton" && b.transform.parent.name == "EmojiGridLayer");
        }

        private static Button DialogButton(string name)
        {
            var button = Object.FindObjectOfType<DialogUI>().transform.Find("Shade/Box/" + name);
            return button != null ? button.GetComponent<Button>() : null;
        }

        /// <summary>The button closes the message (Destroy) and opens another scene; outside Play Mode Unity refuses both.</summary>
        private static void PressInDialogAndLoadScene(string name, string expectedLog)
        {
            // In the order they are written.
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            LogAssert.Expect(LogType.Log, expectedLog);
            Assert.Throws<System.InvalidOperationException>(() => DialogButton(name).onClick.Invoke());
        }

        /// <summary>UpToNextLevel writes the score in the level assets; this puts them back.</summary>
        private sealed class LevelDataScores
        {
            private readonly LevelManager _levels;
            private readonly int[] _lastScores;

            public LevelDataScores(LevelManager levels)
            {
                _levels = levels;
                _lastScores = levels.levels.Select(l => l != null ? l.lastScore : 0).ToArray();
            }

            public void Restore()
            {
                for (int i = 0; i < _lastScores.Length; i++)
                {
                    if (_levels.levels[i] != null) _levels.levels[i].lastScore = _lastScores[i];
                }
            }
        }
    }
}
