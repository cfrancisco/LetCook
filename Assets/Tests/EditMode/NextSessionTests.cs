using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Undercooked.Managers;
using Undercooked.Model;
using Undercooked.Questionnaire;
using Undercooked.Requests;
using UnityEngine;

namespace Undercooked.Tests
{
    /// <summary>
    /// A second participant plays in the same browser tab, after the first one closes the credits
    /// and without reloading the page. Nothing of the first session may reach the second.
    /// </summary>
    public class NextSessionTests
    {
        private const int Helpers = 5;

        private TemporaryResults _results;
        private int _previousIndex;
        private int _previousScore;
        private bool _previousOrderShown;

        [SetUp]
        public void SetUp()
        {
            _results = new TemporaryResults();
            _previousIndex = LevelManager.currentLevelIndex;
            _previousScore = GameManager.Score;
            _previousOrderShown = TutorialManager.isOrderShown;
        }

        [TearDown]
        public void TearDown()
        {
            LevelManager.currentLevelIndex = _previousIndex;
            SetScore(_previousScore);
            TutorialManager.isOrderShown = _previousOrderShown;
            for (int i = 0; i < Helpers; i++) MainDatabase.LifeManager.GetInstance().SetLives(i, 2);
            _results.Dispose();
        }

        [Test]
        public void FirstRecordOfTheSecondParticipantHasNothingOfTheFirst()
        {
            PlayLevel10();

            SessionEnding.EndSessionAndCloseCredits();
            var second = DatabaseToCsv.GetInstance();
            second.setLastEmojiGrid(new Vector2Int(2, 2));
            second.setRoundAnswers(new RoundAnswers());
            second.setEmotionFeedback();
            second.writeCSV();

            string[] lines = System.IO.File.ReadAllLines(second.fileRecord.FilePath);
            string[] columns = lines.First().Split(';');
            string[] cells = lines.Last().Split(';');
            string Cell(string column) => cells[System.Array.IndexOf(columns, column)];
            Assert.AreEqual("-1", Cell("level"));
            Assert.AreEqual("", Cell("nickname"));
            Assert.AreEqual("0", Cell("totalScore"));
            Assert.AreEqual("0", Cell("numberOfDelivery"));
            Assert.AreEqual("2", Cell("EmojiGrid After Round(X)"));
            Assert.AreEqual(columns.Length - 5, cells.Length, "A request of the first participant was repeated");
        }

        [Test]
        public void SecondParticipantWithoutAnswersIsNaAndNotTheFirstOnes()
        {
            PlayLevel10();
            // Clicked and answered, but not recorded yet.
            _results.Database.setLastEmojiGrid(new Vector2Int(30, 30));
            _results.Database.setRoundAnswers(Answers());

            SessionEnding.EndSessionAndCloseCredits();
            var second = DatabaseToCsv.GetInstance();
            second.setEmotionFeedback();

            Assert.AreEqual("NA;NA;", second.getEmotion());
            Assert.AreEqual(RoundAnswers.EmptyValues(), second.getRoundQuestions());
        }

        [Test]
        public void SecondParticipantHasEveryGameOfEveryHelper()
        {
            var lives = MainDatabase.LifeManager.GetInstance();
            for (int i = 0; i < Helpers; i++) lives.SetLives(i, 0); // the first participant played all 10

            SessionEnding.EndSessionAndCloseCredits();

            for (int i = 0; i < Helpers; i++)
            {
                Assert.AreEqual(2, MainDatabase.LifeManager.GetInstance().GetLives(i), "helper " + i);
            }
        }

        [Test]
        public void SecondParticipantStartsAtTheTrainingWithTheTutorialFromTheBeginning()
        {
            LevelManager.currentLevelIndex = 11;
            TutorialManager.isOrderShown = true;

            SessionEnding.EndSessionAndCloseCredits();

            Assert.AreEqual(0, LevelManager.currentLevelIndex);
            Assert.IsFalse(TutorialManager.isOrderShown);
        }

        private void PlayLevel10()
        {
            var database = _results.Database;
            database._assistant.Nickname = "Ajudante";
            database.CleanLevel();
            database.setCurrentLevel(10);
            database.HandleOrderDelivered(null, 0);
            database.setRequestMade(new RequestMade(80, 71, ResponseType.Happy, RequestType.CutTomato));
            SetScore(35);
            database.setLastEmojiGrid(new Vector2Int(1, 1));
            database.setRoundAnswers(Answers());
            database.setEmotionFeedback();
            database.writeCSV();
        }

        private static RoundAnswers Answers()
        {
            var answers = new RoundAnswers();
            answers.Set("Vontade_TrocarAjudante", 99);
            return answers;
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
