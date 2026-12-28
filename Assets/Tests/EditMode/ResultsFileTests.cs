using System;
using System.Collections.Generic;
using System.IO;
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
    /// The results file (*_levels.csv) as the researcher receives it. Every test uses the real
    /// DatabaseToCsv and FileManager, writes to a temporary folder and reads the file back.
    /// </summary>
    public class ResultsFileTests
    {
        private const string ExpectedHeader =
            "level;" +
            "nickname;movement Speed;probality To Sleep;games Available;personality;" +
            "totalScore;numberOfDelivery;" +
            "EmojiGrid After Round(X);EmojiGrid After Round(Y);" +
            "EAPB_feliz;EAPB_encantado;EAPB_disposto;EAPB_bravo;EAPB_triste;EAPB_ansioso;" +
            "EAPB_aterrorizado;EAPB_humilhado;EAPB_sozinho;EAPB_Ordem;" +
            "Sentiu_Bem;Sentiu_Mal;Vontade_JogarNovamente;Vontade_PararAgora;Vontade_TrocarAjudante;" +
            "timestamp Start;timestamp End;action Requested;faceShown;Was Realized;";

        // The last 5 columns describe a request to the helper. A round without any request has
        // a single line that stops before them.
        private const int RequestColumns = 5;

        private string _folder;
        private DatabaseToCsv _database;
        private DatabaseToCsv _previousDatabase;
        private AssistentModel _assistant;
        private int _previousScore;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "letscook-tests-" + Guid.NewGuid().ToString("N")) + "/";
            DataExport.FolderOverride = _folder;

            _previousDatabase = DatabaseToCsv._instance;
            _previousScore = GameManager.Score;
            SetScore(0);

            _database = ScriptableObject.CreateInstance<DatabaseToCsv>();
            DatabaseToCsv._instance = _database;

            _assistant = ScriptableObject.CreateInstance<AssistentModel>();
            _assistant.Nickname = "Ajudante";
            _assistant.movementSpeed = 4f;
            _assistant.probalityToSleep = 0.5f;
            _assistant.personality = PersonalityType.Neutral;
            _assistant.AssistentIndex = 0;
        }

        [TearDown]
        public void TearDown()
        {
            DataExport.FolderOverride = null;
            DatabaseToCsv._instance = _previousDatabase;
            SetScore(_previousScore);
            if (_database != null) UnityEngine.Object.DestroyImmediate(_database);
            if (_assistant != null) UnityEngine.Object.DestroyImmediate(_assistant);
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        // ------------------------------------------------------------------
        // Columns
        // ------------------------------------------------------------------

        [Test]
        public void HeaderHasEveryColumnInOrder()
        {
            StartLevel(1);
            _database.writeCSV();

            Assert.AreEqual(ExpectedHeader, FileLines()[0]);
        }

        [Test]
        public void EveryValueIsWrittenUnderItsOwnColumn()
        {
            StartLevel(3);
            SetScore(35);
            _database.HandleOrderDelivered(null, 0);
            _database.HandleOrderDelivered(null, 0);
            _database.setRequestMade(new RequestMade(80, 71, ResponseType.Confused, RequestType.CutTomato));
            FinishRound(new Vector2Int(-25, 40), AllAnswers());

            var row = Rows().Single();

            Assert.AreEqual("3", row["level"]);
            Assert.AreEqual("Ajudante", row["nickname"]);
            Assert.AreEqual("4", row["movement Speed"]);
            Assert.AreEqual("50", row["probality To Sleep"]);
            Assert.AreEqual(_assistant.getGameAvailable().ToString(), row["games Available"]);
            Assert.AreEqual("Neutral", row["personality"]);
            Assert.AreEqual("35", row["totalScore"]);
            Assert.AreEqual("2", row["numberOfDelivery"]);
            Assert.AreEqual("-25", row["EmojiGrid After Round(X)"]);
            Assert.AreEqual("40", row["EmojiGrid After Round(Y)"]);
            Assert.AreEqual("1", row["EAPB_feliz"]);
            Assert.AreEqual("2", row["EAPB_encantado"]);
            Assert.AreEqual("3", row["EAPB_disposto"]);
            Assert.AreEqual("4", row["EAPB_bravo"]);
            Assert.AreEqual("5", row["EAPB_triste"]);
            Assert.AreEqual("1", row["EAPB_ansioso"]);
            Assert.AreEqual("2", row["EAPB_aterrorizado"]);
            Assert.AreEqual("3", row["EAPB_humilhado"]);
            Assert.AreEqual("4", row["EAPB_sozinho"]);
            Assert.AreEqual("triste,feliz", row["EAPB_Ordem"]);
            Assert.AreEqual("11", row["Sentiu_Bem"]);
            Assert.AreEqual("22", row["Sentiu_Mal"]);
            Assert.AreEqual("33", row["Vontade_JogarNovamente"]);
            Assert.AreEqual("44", row["Vontade_PararAgora"]);
            Assert.AreEqual("55", row["Vontade_TrocarAjudante"]);
            Assert.AreEqual("80", row["timestamp Start"]);
            Assert.AreEqual("71", row["timestamp End"]);
            Assert.AreEqual("CutTomato", row["action Requested"]);
            Assert.AreEqual("Confused", row["faceShown"]);
            Assert.AreEqual("yes", row["Was Realized"]);
        }

        [Test]
        public void RoundWithoutRequestsHasOneLineWithEveryColumnUpToTheRequests()
        {
            StartLevel(2);
            FinishRound(new Vector2Int(1, 2), AllAnswers());

            var row = Rows().Single();

            Assert.AreEqual(ExpectedHeader.Count(c => c == ';') - RequestColumns, row.Count);
            Assert.AreEqual("2", row["level"]);
            Assert.AreEqual("55", row["Vontade_TrocarAjudante"]);
            Assert.IsFalse(row.ContainsKey("timestamp Start"));
        }

        [Test]
        public void EachRequestHasItsOwnLineWithTheSameRoundData()
        {
            StartLevel(4);
            _database.setRequestMade(new RequestMade(80, 71, ResponseType.Happy, RequestType.CutTomato));
            _database.setRequestMade(new RequestMade(60, 60, ResponseType.Sleepy, RequestType.CutOnion));
            _database.setRequestMade(new RequestMade(30, 12, ResponseType.Happy, RequestType.DeliverOrder));
            FinishRound(new Vector2Int(5, 6), AllAnswers());

            var rows = Rows();

            CollectionAssert.AreEqual(new[] { "80", "60", "30" }, rows.Select(r => r["timestamp Start"]).ToArray());
            CollectionAssert.AreEqual(new[] { "71", "60", "12" }, rows.Select(r => r["timestamp End"]).ToArray());
            CollectionAssert.AreEqual(new[] { "CutTomato", "CutOnion", "DeliverOrder" },
                rows.Select(r => r["action Requested"]).ToArray());
            Assert.That(rows.Select(r => r["Vontade_TrocarAjudante"]), Is.All.EqualTo("55"));
            Assert.That(rows.Select(r => r["EmojiGrid After Round(X)"]), Is.All.EqualTo("5"));
        }

        [TestCase(ResponseType.Happy, "yes")]
        [TestCase(ResponseType.Confused, "yes")]
        [TestCase(ResponseType.Angry, "yes")]
        [TestCase(ResponseType.Sleepy, "no")]
        public void OnlyASleepyHelperCountsAsNotRealized(ResponseType face, string expected)
        {
            StartLevel(1);
            _database.setRequestMade(new RequestMade(50, 40, face, RequestType.CutOnion));
            _database.writeCSV();

            var row = Rows().Single();

            Assert.AreEqual(face.ToString(), row["faceShown"]);
            Assert.AreEqual(expected, row["Was Realized"]);
        }

        // The five helpers that ship with the game, with the numbers the analysis expects.
        [TestCase("Ana", "4", "10", "Good")]
        [TestCase("Breno", "1", "60", "Bad")]
        [TestCase("Carlos", "2", "20", "Neutral")]
        [TestCase("Danilo", "3", "30", "Good")]
        [TestCase("Eva", "1", "60", "Bad")]
        public void HelperIsRecordedWithRoundNumbers(string helper, string speed, string sleep, string personality)
        {
            var model = Resources.Load<AssistentModel>("Assistant/" + helper);
            Assert.IsNotNull(model, helper);
            _database.setAssistant(model);
            _database.writeCSV();

            var row = Rows().Single();

            Assert.AreEqual(helper, row["nickname"]);
            Assert.AreEqual(speed, row["movement Speed"]);
            Assert.AreEqual(sleep, row["probality To Sleep"]);
            Assert.AreEqual(personality, row["personality"]);
        }

        // ------------------------------------------------------------------
        // Missing answers
        // ------------------------------------------------------------------

        [Test]
        public void RoundWithoutEmojiGridClickIsNaInsteadOfThePreviousValue()
        {
            StartLevel(1);
            FinishRound(new Vector2Int(-25, 40), AllAnswers());
            StartLevel(2);
            FinishRound(null, AllAnswers());

            var rows = Rows();

            Assert.AreEqual("-25", rows[0]["EmojiGrid After Round(X)"]);
            Assert.AreEqual("NA", rows[1]["EmojiGrid After Round(X)"]);
            Assert.AreEqual("NA", rows[1]["EmojiGrid After Round(Y)"]);
        }

        [Test]
        public void ClickOnTheCenterOfTheEmojiGridIsZeroAndNotNa()
        {
            StartLevel(1);
            FinishRound(Vector2Int.zero, AllAnswers());

            var row = Rows().Single();

            Assert.AreEqual("0", row["EmojiGrid After Round(X)"]);
            Assert.AreEqual("0", row["EmojiGrid After Round(Y)"]);
        }

        [Test]
        public void LastEmojiGridClickOfTheRoundIsTheOneRecorded()
        {
            StartLevel(1);
            _database.setLastEmojiGrid(new Vector2Int(10, 10));
            _database.setLastEmojiGrid(new Vector2Int(-7, 33));
            FinishRound(null, AllAnswers());

            var row = Rows().Single();

            Assert.AreEqual("-7", row["EmojiGrid After Round(X)"]);
            Assert.AreEqual("33", row["EmojiGrid After Round(Y)"]);
        }

        [Test]
        public void RoundWithoutQuestionnaireIsNaInsteadOfThePreviousAnswers()
        {
            StartLevel(1);
            FinishRound(new Vector2Int(1, 1), AllAnswers());
            StartLevel(2);
            FinishRound(new Vector2Int(1, 1), null);

            var second = Rows()[1];

            foreach (var column in RoundAnswers.Header().TrimEnd(';').Split(';'))
            {
                Assert.AreEqual("NA", second[column], column);
            }
        }

        [Test]
        public void AnswerZeroIsRecordedAsZeroAndNotNa()
        {
            var answers = new RoundAnswers();
            answers.Set("Vontade_TrocarAjudante", 0);
            StartLevel(1);
            FinishRound(null, answers);

            var row = Rows().Single();

            Assert.AreEqual("0", row["Vontade_TrocarAjudante"]);
            Assert.AreEqual("NA", row["Vontade_PararAgora"]);
        }

        // ------------------------------------------------------------------
        // Several rounds in one session
        // ------------------------------------------------------------------

        [Test]
        public void RecordBeforeTheTutorialIsLevelMinusOne()
        {
            var eapbOnly = new RoundAnswers();
            eapbOnly.Set("EAPB_feliz", 5);
            FinishRound(new Vector2Int(3, 4), eapbOnly);

            var row = Rows().Single();

            Assert.AreEqual("-1", row["level"]);
            Assert.AreEqual("", row["nickname"]);
            Assert.AreEqual("0", row["totalScore"]);
            Assert.AreEqual("0", row["numberOfDelivery"]);
            Assert.AreEqual("3", row["EmojiGrid After Round(X)"]);
            Assert.AreEqual("5", row["EAPB_feliz"]);
            Assert.AreEqual("NA", row["Vontade_TrocarAjudante"]);
        }

        [Test]
        public void WholeSessionStaysInOneFileWithEveryLevel()
        {
            FinishRound(new Vector2Int(0, 0), AllAnswers());
            for (int level = 0; level <= 10; level++)
            {
                StartLevel(level);
                FinishRound(new Vector2Int(level, -level), AllAnswers());
            }

            var expectedLevels = Enumerable.Range(-1, 12).Select(i => i.ToString()).ToArray();
            CollectionAssert.AreEqual(expectedLevels, Rows().Select(r => r["level"]).ToArray());
            Assert.AreEqual(1, Directory.GetFiles(_folder, "*_levels.csv").Length);
        }

        [Test]
        public void NewLevelStartsWithoutTheRequestsAndDeliveriesOfThePreviousOne()
        {
            StartLevel(1);
            _database.HandleOrderDelivered(null, 0);
            _database.setRequestMade(new RequestMade(80, 71, ResponseType.Happy, RequestType.CutTomato));
            FinishRound(null, null);
            StartLevel(2);
            FinishRound(null, null);

            var second = Rows()[1];

            Assert.AreEqual("2", second["level"]);
            Assert.AreEqual("0", second["numberOfDelivery"]);
            Assert.IsFalse(second.ContainsKey("action Requested"), "The request of level 1 was repeated in level 2");
        }

        // After the credits the game goes back to the menu. A second participant in the same browser
        // tab answers the first emojigrid and EAPB there, before any level is loaded.
        [Test]
        [Ignore("Bug conhecido: ao jogar outra sessão sem recarregar a página, o primeiro registro repete a fase, " +
                "a pontuação e os pedidos da última fase jogada. Tirar o Ignore quando for corrigido.")]
        public void SecondSessionInTheSameTabDoesNotRepeatTheLastLevel()
        {
            StartLevel(10);
            _database.HandleOrderDelivered(null, 0);
            _database.setRequestMade(new RequestMade(80, 71, ResponseType.Happy, RequestType.CutTomato));
            FinishRound(new Vector2Int(1, 1), AllAnswers());

            FinishRound(new Vector2Int(2, 2), AllAnswers());

            var secondBaseline = Rows().Last();
            Assert.AreEqual("-1", secondBaseline["level"]);
            Assert.AreEqual("0", secondBaseline["numberOfDelivery"]);
            Assert.IsFalse(secondBaseline.ContainsKey("action Requested"));
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        /// <summary>What LevelManager.LoadGameScene does with the data, without loading the scene.</summary>
        private void StartLevel(int level)
        {
            _database.setAssistant(_assistant);
            _database.CleanLevel();
            _database.setCurrentLevel(level);
        }

        /// <summary>What MenuPanelUI does when the participant presses "Enviar" on the questionnaire.
        /// Without a click or without answers, nothing is told to the database, as in the game.</summary>
        private void FinishRound(Vector2Int? emojiGridClick, RoundAnswers answers)
        {
            if (emojiGridClick.HasValue)
            {
                _database.setLastEmojiGrid(emojiGridClick.Value);
            }
            if (answers != null)
            {
                _database.setRoundAnswers(answers);
            }
            _database.setEmotionFeedback();
            _database.writeCSV();
        }

        /// <summary>Every question answered, with values that are easy to tell apart.</summary>
        private static RoundAnswers AllAnswers()
        {
            var answers = new RoundAnswers { EapbOrder = "triste,feliz" };
            answers.Set("EAPB_feliz", 1);
            answers.Set("EAPB_encantado", 2);
            answers.Set("EAPB_disposto", 3);
            answers.Set("EAPB_bravo", 4);
            answers.Set("EAPB_triste", 5);
            answers.Set("EAPB_ansioso", 1);
            answers.Set("EAPB_aterrorizado", 2);
            answers.Set("EAPB_humilhado", 3);
            answers.Set("EAPB_sozinho", 4);
            answers.Set("Sentiu_Bem", 11);
            answers.Set("Sentiu_Mal", 22);
            answers.Set("Vontade_JogarNovamente", 33);
            answers.Set("Vontade_PararAgora", 44);
            answers.Set("Vontade_TrocarAjudante", 55);
            return answers;
        }

        private string[] FileLines()
        {
            return File.ReadAllLines(_database.fileRecord.FilePath);
        }

        /// <summary>
        /// The data lines of the file as column name -> value. The header is written again
        /// before each round, so header lines are skipped.
        /// </summary>
        private List<Dictionary<string, string>> Rows()
        {
            string[] columns = ExpectedHeader.TrimEnd(';').Split(';');
            var rows = new List<Dictionary<string, string>>();
            foreach (var line in FileLines().Where(l => l != ExpectedHeader))
            {
                Assert.IsTrue(line.EndsWith(";"), line);
                string[] cells = line.Substring(0, line.Length - 1).Split(';');
                Assert.That(cells.Length, Is.EqualTo(columns.Length).Or.EqualTo(columns.Length - RequestColumns), line);
                rows.Add(cells.Select((cell, i) => (Column: columns[i], Cell: cell))
                    .ToDictionary(pair => pair.Column, pair => pair.Cell));
            }
            return rows;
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
