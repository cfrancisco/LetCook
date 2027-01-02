using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Undercooked.Model;
using Undercooked.Protocol;
using UnityEngine;

namespace Undercooked.Tests
{
    /// <summary>Reading and validating the configuration. Every test starts from the embedded file.</summary>
    public class ProtocolReaderTests
    {
        private JObject _json;

        [SetUp]
        public void SetUp()
        {
            _json = JObject.Parse(EmbeddedText());
        }

        internal static string EmbeddedText()
        {
            var file = Resources.Load<TextAsset>(ProtocolSession.EmbeddedFile);
            Assert.IsNotNull(file, ProtocolSession.EmbeddedFile);
            return file.text;
        }

        // If this one fails, the game doesn't start: the message says what to fix in the file.
        [Test]
        public void EmbeddedFileIsValid()
        {
            var result = ProtocolReader.Read(EmbeddedText());

            CollectionAssert.IsEmpty(result.Problems);
            CollectionAssert.IsEmpty(result.Warnings);
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void EveryValueReachesTheConfiguration()
        {
            _json["studyCode"] = "piloto";
            _json["configVersion"] = 7;
            _json["assistants"]["Ana"]["speed"] = 2.5;
            _json["assistants"]["Ana"]["sleepChance"] = 0.25;
            _json["assistants"]["Ana"]["chopSeconds"] = 4.5;
            _json["assistants"]["Ana"]["helpFace"] = "Angry";
            var phase = Phase(3);
            phase["end"] = new JObject { ["type"] = "time", ["seconds"] = 45 };
            phase["chefSpeed"] = 5.5;
            phase["orders"] = new JObject { ["intervalSeconds"] = 7.5, ["maxConcurrent"] = 4 };
            phase["expiration"] = new JObject { ["enabled"] = true, ["seconds"] = 30, ["penalty"] = 5 };
            phase["pointsPerPlate"] = 15;
            phase["speedBonus"] = true;

            var config = ReadValid();

            Assert.AreEqual("piloto", config.StudyCode);
            Assert.AreEqual(7, config.ConfigVersion);
            var ana = config.AssistantAt("Ana", 3);
            Assert.AreEqual(2, ana.Games);
            Assert.AreEqual(2.5f, ana.Speed);
            Assert.AreEqual(25, ana.SleepPercent);
            Assert.AreEqual(4.5f, ana.ChopSeconds);
            Assert.AreEqual(ResponseType.Angry, ana.HelpFace);
            var read = config.PhaseAt(3);
            Assert.AreEqual(45, read.End.Seconds);
            Assert.IsFalse(read.End.IsByScore);
            Assert.AreEqual(5.5f, read.ChefSpeed);
            Assert.AreEqual(7.5f, read.OrderIntervalSeconds);
            Assert.AreEqual(4, read.MaxConcurrentOrders);
            Assert.IsTrue(read.Expiration.Enabled);
            Assert.AreEqual(30f, read.Expiration.Seconds);
            Assert.AreEqual(5, read.Expiration.Penalty);
            Assert.AreEqual(15, read.PointsPerPlate);
            Assert.IsTrue(read.SpeedBonus);
            Assert.AreEqual(90, config.PhaseAt(2).End.Seconds, "The other phases keep their values");
        }

        [Test]
        public void PhaseCanEndByScore()
        {
            Phase(1)["end"] = new JObject { ["type"] = "score", ["targetScore"] = 60 };

            var end = ReadValid().PhaseAt(1).End;

            Assert.IsTrue(end.IsByScore);
            Assert.IsNull(end.Seconds);
            Assert.IsFalse(end.IsReachedBy(40));
            Assert.IsTrue(end.IsReachedBy(60));
            Assert.IsTrue(end.IsReachedBy(66));
        }

        [Test]
        public void PhaseThatEndsByTimeIgnoresTheScore()
        {
            Assert.IsFalse(ReadValid().PhaseAt(1).End.IsReachedBy(100000));
        }

        // ------------------------------------------------------------------
        // Refused, with a message that names the field
        // ------------------------------------------------------------------

        [TestCase(null, "vazio")]
        [TestCase("", "vazio")]
        [TestCase("{ \"schemaVersion\": 1, ", "JSON válido")]
        [TestCase("[]", "objeto JSON")]
        [TestCase("{ \"schemaVersion\": 1, \"schemaVersion\": 1 }", "JSON válido")]
        [TestCase("{ \"schemaVersion\": 1 } {}", "JSON válido")]
        [TestCase("{}", "schemaVersion")]
        [TestCase("{ \"schemaVersion\": 2 }", "schemaVersion")]
        [TestCase("{ \"schemaVersion\": \"1\" }", "schemaVersion")]
        public void FileThatCannotBeReadIsRefused(string json, string expected)
        {
            var result = ProtocolReader.Read(json);

            Assert.IsFalse(result.IsValid);
            Assert.AreEqual(1, result.Problems.Count, string.Join("\n", result.Problems));
            StringAssert.Contains(expected, result.Problems[0]);
        }

        [TestCase("phases[2].end.seconds", "0", "Fase 3 > end.seconds")]
        [TestCase("phases[2].end.seconds", "-5", "Fase 3 > end.seconds")]
        [TestCase("phases[2].end.seconds", "90.5", "Fase 3 > end.seconds")]
        [TestCase("phases[2].end.seconds", "\"90\"", "Fase 3 > end.seconds")]
        [TestCase("phases[2].end.seconds", "99999999999999999999", "Fase 3 > end.seconds")]
        [TestCase("phases[0].end.type", "\"ambos\"", "Fase 1 > end.type")]
        [TestCase("phases[0].end.targetScore", "60", "Fase 1 > end.targetScore")]
        [TestCase("phases[0].chefSpeed", "0", "Fase 1 > chefSpeed")]
        [TestCase("phases[0].chefSpeed", "null", "Fase 1 > chefSpeed")]
        [TestCase("phases[0].assistantSpeed", "-1", "Fase 1 > assistantSpeed")]
        [TestCase("phases[0].orders.intervalSeconds", "0", "Fase 1 > orders.intervalSeconds")]
        [TestCase("phases[0].orders.maxConcurrent", "0", "Fase 1 > orders.maxConcurrent")]
        [TestCase("phases[0].orders.maxConcurrent", "6", "Fase 1 > orders.maxConcurrent")]
        [TestCase("phases[0].expiration.enabled", "\"sim\"", "Fase 1 > expiration.enabled")]
        [TestCase("phases[0].expiration.seconds", "0", "Fase 1 > expiration.seconds")]
        [TestCase("phases[0].expiration.penalty", "-10", "Fase 1 > expiration.penalty")]
        [TestCase("phases[0].pointsPerPlate", "0", "Fase 1 > pointsPerPlate")]
        [TestCase("phases[0].speedBonus", "true", "Fase 1 > speedBonus")]
        [TestCase("phases[0].hasAssistant", "\"sim\"", "Fase 1 > hasAssistant")]
        [TestCase("phases[0].perfectAssistant", "null", "Fase 1 > perfectAssistant")]
        [TestCase("phases[0].openPassage", "1", "Fase 1 > openPassage")]
        [TestCase("phases[1].index", "5", "Fase 2 > index")]
        [TestCase("phases[1]", "3", "Fase 2")]
        [TestCase("phases", "{}", "phases")]
        [TestCase("phases", "[]", "phases")]
        [TestCase("training.end.seconds", "0", "training.end.seconds")]
        [TestCase("assistants.Eva.speed", "0", "assistants.Eva.speed")]
        [TestCase("assistants.Eva.sleepChance", "1.5", "assistants.Eva.sleepChance")]
        [TestCase("assistants.Eva.sleepChance", "0.125", "assistants.Eva.sleepChance")]
        [TestCase("assistants.Eva.chopSeconds", "0", "assistants.Eva.chopSeconds")]
        [TestCase("assistants.Eva.helpFace", "\"Sleepy\"", "assistants.Eva.helpFace")]
        [TestCase("gamesPerAssistant.Ana", "-1", "gamesPerAssistant.Ana")]
        [TestCase("gamesPerAssistant.Ana", "3", "gamesPerAssistant")]
        [TestCase("lastDeliveriesPanel.size", "0", "lastDeliveriesPanel.size")]
        [TestCase("studyCode", "\"\"", "studyCode")]
        public void InvalidValueIsRefused(string path, string value, string expectedField)
        {
            Set(path, JToken.Parse(value));

            AssertRefused(expectedField + ": ");
        }

        [Test]
        public void QuestionnaireLinkIsOptionalAndStaysInTheRecord()
        {
            const string link = "https://docs.google.com/forms/d/e/abc/viewform?usp=pp_url&entry.1=CODIGO&entry.2=INICIO";
            _json["questionnaireUrl"] = link;

            Assert.AreEqual(link, (string)ReadValid().Source["questionnaireUrl"]);
        }

        [TestCase("https://docs.google.com/forms/d/e/abc/viewform?entry.1=CODIGO")]
        [TestCase("https://docs.google.com/forms/d/e/abc/viewform?entry.1=CODIGO&entry.2=INICIOS")]
        [TestCase("https://forms.gle/abc?entry.1=CODIGO&entry.2=INICIO")]
        [TestCase("http://docs.google.com/forms/d/e/abc/viewform?entry.1=CODIGO&entry.2=INICIO")]
        [TestCase("")]
        [TestCase(null)]
        public void AnyOtherQuestionnaireLinkIsRefused(string link)
        {
            _json["questionnaireUrl"] = new JValue(link);

            AssertRefused("questionnaireUrl: ");
        }

        [Test]
        public void LettuceComesWithItsPoints()
        {
            Set("phases[4].lettuce", true);
            Set("phases[4].lettucePoints", 15);

            var config = ReadValid();

            Assert.AreEqual(15, config.PhaseAt(5).LettucePoints);
            Assert.AreEqual(15, config.PhaseAt(5).PointsFor(IngredientType.Lettuce));
            Assert.AreEqual(20, config.PhaseAt(5).PointsFor(IngredientType.Tomato));
            Assert.IsFalse(config.PhaseAt(4).HasLettuce);
        }

        [Test]
        public void LettuceWithoutPointsIsRefused()
        {
            Set("phases[4].lettuce", true);
            AssertRefused("Fase 5 > lettucePoints: campo faltando");

            Set("phases[4].lettucePoints", 0);
            AssertRefused("Fase 5 > lettucePoints: ");
        }

        [Test]
        public void PointsOfALettuceThatIsOffAreRefused()
        {
            Set("training.lettucePoints", 15);

            AssertRefused("training.lettucePoints: só existe com a alface ligada");
        }

        [Test]
        public void EveryFieldIsRequired()
        {
            var fields = _json.Descendants().OfType<JProperty>()
                .Where(p => !p.Path.StartsWith("phases[") || p.Path.StartsWith("phases[9]"))
                .Where(p => p.Name != "chefDelivery") // newer than files already in use
                .Select(p => p.Path).ToArray();
            Assert.Greater(fields.Length, 50);

            foreach (var path in fields)
            {
                var json = (JObject)_json.DeepClone();
                json.SelectToken(path).Parent.Remove();

                var result = ProtocolReader.Read(json.ToString());

                Assert.IsFalse(result.IsValid, path);
                StringAssert.Contains(path.Split('.').Last() + ": ", string.Join("\n", result.Problems), path);
            }
        }

        [TestCase("", "chefsSpeed")]
        [TestCase("phases[0]", "chefsSpeed")]
        [TestCase("phases[0].end", "minutes")]
        [TestCase("training.orders", "max")]
        [TestCase("assistants.Ana", "mood")]
        [TestCase("gamesPerAssistant", "Fabio")]
        public void UnknownFieldIsRefused(string parent, string field)
        {
            var target = (JObject)(parent == "" ? _json : _json.SelectToken(parent));
            target[field] = 1;

            AssertRefused(field + ": campo desconhecido");
        }

        [Test]
        public void ScoreTargetMustBeAMultipleOfThePointsPerPlate()
        {
            Phase(1)["end"] = new JObject { ["type"] = "score", ["targetScore"] = 50 };

            AssertRefused("Fase 1 > end.targetScore: ");
        }

        [Test]
        public void PhaseCannotEndByScoreAndTime()
        {
            Phase(1)["end"] = new JObject { ["type"] = "score", ["targetScore"] = 60, ["seconds"] = 90 };

            AssertRefused("Fase 1 > end.seconds: ");
        }

        [Test]
        public void AllTheProblemsAreListedAtOnce()
        {
            Set("phases[0].chefSpeed", 0);
            Set("phases[7].pointsPerPlate", -1);
            Set("assistants.Ana.sleepChance", 2);

            Assert.AreEqual(3, Read().Problems.Count, string.Join("\n", Read().Problems));
        }

        // ------------------------------------------------------------------
        // Allowed, with a warning
        // ------------------------------------------------------------------

        [Test]
        public void ExpirationLongerThanThePhaseIsAllowedWithAWarning()
        {
            Set("phases[0].expiration.enabled", true); // 120 s in a phase of 90 s

            var result = Read();

            Assert.IsTrue(result.IsValid);
            StringAssert.StartsWith("Fase 1: ", result.Warnings.Single());
        }

        [Test]
        public void ScoreTargetWithExpirationIsAllowedWithAWarning()
        {
            Phase(2)["end"] = new JObject { ["type"] = "score", ["targetScore"] = 60 };
            Set("phases[1].expiration.enabled", true);

            var result = Read();

            Assert.IsTrue(result.IsValid);
            StringAssert.StartsWith("Fase 2: ", result.Warnings.Single());
        }

        [TestCase(15, 1)]
        [TestCase(20, 0)]
        public void ScoreTargetWithLettuceIsAllowedWithAWarningWhenItsPointsAreOther(int points, int warnings)
        {
            Phase(2)["end"] = new JObject { ["type"] = "score", ["targetScore"] = 60 };
            Set("phases[1].lettuce", true);
            Set("phases[1].lettucePoints", points);

            var result = Read();

            Assert.IsTrue(result.IsValid);
            Assert.AreEqual(warnings, result.Warnings.Count);
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private JToken Phase(int number)
        {
            return _json["phases"][number - 1];
        }

        private void Set(string path, JToken value)
        {
            var existing = _json.SelectToken(path);
            if (existing != null)
            {
                existing.Replace(value);
                return;
            }
            int dot = path.LastIndexOf('.');
            _json.SelectToken(path.Substring(0, dot))[path.Substring(dot + 1)] = value;
        }

        private ProtocolReadResult Read()
        {
            return ProtocolReader.Read(_json.ToString());
        }

        private ProtocolConfig ReadValid()
        {
            var result = Read();
            CollectionAssert.IsEmpty(result.Problems);
            return result.Config;
        }

        private void AssertRefused(string expected)
        {
            var result = Read();
            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(result.Problems.Any(p => p.Contains(expected)),
                "Expected \"" + expected + "\" in:\n" + string.Join("\n", result.Problems));
        }
    }
}
