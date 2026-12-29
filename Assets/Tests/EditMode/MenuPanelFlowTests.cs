using System.Linq;
using NUnit.Framework;
using Undercooked.Credits;
using Undercooked.Managers;
using Undercooked.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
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
