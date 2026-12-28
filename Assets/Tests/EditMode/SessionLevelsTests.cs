using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Undercooked.Data;
using Undercooked.Managers;
using UnityEngine;

namespace Undercooked.Tests
{
    /// <summary>The order of the levels in a session: training (0), then Fase 1 to Fase 10.</summary>
    public class SessionLevelsTests
    {
        private const int LastLevel = 10;

        private LevelManager _previousManager;
        private int _previousIndex;
        private LevelData _previousLevel;
        private int _previousScore;
        private LevelManager _manager;
        private int[] _previousLastScores;

        [SetUp]
        public void SetUp()
        {
            _previousManager = LevelManager._instance;
            _previousIndex = LevelManager.currentLevelIndex;
            _previousLevel = LevelManager.currentLevel;
            _previousScore = GameManager.Score;

            foreach (var existing in Resources.FindObjectsOfTypeAll<LevelManager>())
            {
                Object.DestroyImmediate(existing);
            }
            LevelManager._instance = null;
            LevelManager.currentLevelIndex = 7; // a new manager must go back to the start
            _manager = LevelManager.GetInstance();
            _previousLastScores = _manager.levels.Select(l => l != null ? l.lastScore : 0).ToArray();
        }

        [TearDown]
        public void TearDown()
        {
            // The levels are project assets: leave them as they were.
            for (int i = 0; i < _manager.levels.Length; i++)
            {
                if (_manager.levels[i] != null) _manager.levels[i].lastScore = _previousLastScores[i];
            }
            Object.DestroyImmediate(_manager);
            LevelManager._instance = _previousManager;
            LevelManager.currentLevelIndex = _previousIndex;
            LevelManager.currentLevel = _previousLevel;
            SetScore(_previousScore);
        }

        [Test]
        public void SessionStartsAtTheTraining()
        {
            Assert.AreEqual(0, LevelManager.currentLevelIndex);
            Assert.AreEqual("Treino", _manager.getCurrentLevel().levelName);
        }

        [Test]
        public void EveryLevelIsInItsPlace()
        {
            for (int i = 0; i <= LastLevel; i++)
            {
                Assert.IsNotNull(_manager.levels[i], "level " + i);
                Assert.AreEqual(i, _manager.levels[i].levelIndex);
                Assert.AreEqual(i == 0 ? "Treino" : "Fase " + i, _manager.levels[i].levelName);
                Assert.Greater(_manager.levels[i].durationTime, 0, "duration of level " + i);
            }
        }

        [Test]
        public void SessionEndsRightAfterLevel10AndNotBefore()
        {
            for (int i = 0; i <= LastLevel; i++)
            {
                Assert.AreEqual(i, LevelManager.currentLevelIndex);
                Assert.IsFalse(LevelManager.IsSessionOver(LevelManager.currentLevelIndex), "Ended before level " + i);
                _manager.UpToNextLevel(); // the level's time is over
            }

            Assert.IsTrue(LevelManager.IsSessionOver(LevelManager.currentLevelIndex));
        }

        [Test]
        public void ScoreIsKeptInTheLevelJustPlayed()
        {
            _manager.goToLevelN(4);
            _manager.levels[4].lastScore = 0;
            _manager.levels[5].lastScore = 0;
            SetScore(85);

            _manager.UpToNextLevel();

            Assert.AreEqual(85, _manager.levels[4].lastScore);
            Assert.AreEqual(0, _manager.levels[5].lastScore);
        }

        /// <summary>The score only changes inside GameManager, so the test sets its field directly.</summary>
        private static void SetScore(int score)
        {
            var field = typeof(GameManager).GetField("_score", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(field, "GameManager._score");
            field.SetValue(null, score);
        }
    }
}
