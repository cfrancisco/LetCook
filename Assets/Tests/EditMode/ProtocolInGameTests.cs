using System.Globalization;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Undercooked.Data;
using Undercooked.Managers;
using Undercooked.Model;
using Undercooked.Protocol;
using UnityEngine;

namespace Undercooked.Tests
{
    /// <summary>What the game does with the configuration.</summary>
    public class ProtocolInGameTests
    {
        private JObject _json;
        private int _previousLevel;
        private LevelManager _previousManager;
        private readonly System.Collections.Generic.List<Object> _created = new System.Collections.Generic.List<Object>();

        [SetUp]
        public void SetUp()
        {
            _json = JObject.Parse(ProtocolReaderTests.EmbeddedText());
            _previousLevel = LevelManager.currentLevelIndex;
            _previousManager = LevelManager._instance;
        }

        [TearDown]
        public void TearDown()
        {
            ProtocolSession.Use(null);
            LevelManager.currentLevelIndex = _previousLevel;
            LevelManager._instance = _previousManager;
            foreach (var item in _created.Where(i => i != null))
            {
                Object.DestroyImmediate(item);
            }
            _created.Clear();
        }

        // ------------------------------------------------------------------
        // The defaults are the values the game had before the file existed
        // ------------------------------------------------------------------

        [TestCase("Ana")]
        [TestCase("Breno")]
        [TestCase("Carlos")]
        [TestCase("Danilo")]
        [TestCase("Eva")]
        public void DefaultAssistantIsTheSameAsItsAsset(string name)
        {
            var asset = Resources.Load<AssistentModel>("Assistant/" + name);
            var config = ProtocolSession.Config.AssistantAt(name, 1);

            Assert.AreEqual(name, asset.Nickname);
            Assert.AreEqual(asset.AssistentIndex, System.Array.IndexOf(ProtocolConfig.AssistantNames, name));
            Assert.AreEqual(2, config.Games);
            Assert.AreEqual(asset.movementSpeed, config.Speed);
            Assert.AreEqual(asset.probalityToSleep, config.SleepChance);
            var face = asset.personality == PersonalityType.Good ? ResponseType.Happy
                : asset.personality == PersonalityType.Neutral ? ResponseType.Confused
                : ResponseType.Angry;
            Assert.AreEqual(face, config.HelpFace);
        }

        [Test]
        public void DefaultChoppingTimeIsTheSameAsTheIngredients()
        {
            foreach (var ingredient in Resources.LoadAll<IngredientData>("").Where(i => i.name.StartsWith("IngredientData_")))
            {
                foreach (var name in ProtocolConfig.AssistantNames)
                {
                    Assert.AreEqual(ingredient.processTime, ProtocolSession.Config.AssistantAt(name, 1).ChopSeconds,
                        ingredient.name + ", " + name);
                }
            }
        }

        [Test]
        public void DefaultPhasesAreTheOnesInTheSpecification()
        {
            var config = ProtocolSession.Config;

            Assert.AreEqual(10, config.Phases.Count);
            for (int level = 0; level <= 10; level++)
            {
                var phase = config.PhaseAt(level);
                var asset = Resources.Load<LevelData>(level == 0 ? "Levels/LevelTreino" : "Levels/Level" + level);
                Assert.AreEqual(asset.durationTime, phase.End.Seconds, "level " + level);
                Assert.AreEqual(4f, phase.ChefSpeed);
                Assert.IsNull(phase.AssistantSpeed);
                Assert.AreEqual(10f, phase.OrderIntervalSeconds);
                Assert.AreEqual(3, phase.MaxConcurrentOrders);
                Assert.AreEqual(20, phase.PointsPerPlate);
                // The two changes of behavior declared in spec.md.
                Assert.IsFalse(phase.SpeedBonus);
                Assert.IsFalse(phase.Expiration.Enabled);
            }
        }

        // ------------------------------------------------------------------
        // Effective values
        // ------------------------------------------------------------------

        [Test]
        public void PhaseSpeedReplacesTheAssistantSpeedOnlyInThatPhase()
        {
            _json["phases"][2]["assistantSpeed"] = 3.5;
            UseConfig();
            var breno = Resources.Load<AssistentModel>("Assistant/Breno");

            Assert.AreEqual(1f, breno.EffectiveIn(2).Speed);
            Assert.AreEqual(3.5f, breno.EffectiveIn(3).Speed);
            Assert.AreEqual(1f, breno.EffectiveIn(4).Speed);
            Assert.AreEqual(1f, breno.movementSpeed, "The asset can't change");
        }

        // 4 is the speed in spec.md; a number in the phase replaces it, as for any helper.
        [TestCase(null, 4f)]
        [TestCase(2.5f, 2.5f)]
        public void PerfectAssistantNeverSleepsAndIsFastOnlyInThatPhase(float? phaseSpeed, float expected)
        {
            _json["phases"][2]["perfectAssistant"] = true;
            _json["phases"][2]["assistantSpeed"] = phaseSpeed;
            _json["assistants"]["Breno"]["sleepChance"] = 1;
            UseConfig();
            var breno = Resources.Load<AssistentModel>("Assistant/Breno");

            LevelManager.currentLevelIndex = 3;
            for (int i = 0; i < 50; i++) Assert.IsTrue(breno.nextShouldHelp());
            LevelManager.currentLevelIndex = 4;
            Assert.IsFalse(breno.nextShouldHelp());

            Assert.AreEqual(expected, breno.EffectiveIn(3).Speed);
            Assert.AreEqual(1f, breno.EffectiveIn(4).Speed);
            Assert.AreEqual(3f, breno.EffectiveIn(3).ChopSeconds);
            Assert.AreEqual(ResponseType.Angry, breno.EffectiveIn(3).HelpFace);
        }

        [Test]
        public void SleepChanceAndFaceComeFromTheConfiguration()
        {
            _json["assistants"]["Ana"]["sleepChance"] = 1;
            _json["assistants"]["Ana"]["helpFace"] = "Angry";
            _json["assistants"]["Eva"]["sleepChance"] = 0;
            UseConfig();
            LevelManager.currentLevelIndex = 1;
            var ana = Resources.Load<AssistentModel>("Assistant/Ana");
            var eva = Resources.Load<AssistentModel>("Assistant/Eva");

            for (int i = 0; i < 50; i++)
            {
                Assert.IsFalse(ana.nextShouldHelp());
                Assert.IsTrue(eva.nextShouldHelp());
            }
            Assert.AreEqual(ResponseType.Angry, ana.getFaceBasedPersona());
        }

        [Test]
        public void ModelOutsideTheConfigurationKeepsItsOwnValues()
        {
            var model = Create<AssistentModel>();
            model.movementSpeed = 1f;
            model.probalityToSleep = 0.3f;

            var effective = model.EffectiveIn(-1);

            Assert.AreEqual(1f, effective.Speed);
            Assert.AreEqual(30, effective.SleepPercent);
        }

        [TestCase(120f, 6)]
        [TestCase(90f, 4)]
        [TestCase(60f, 2)]
        [TestCase(30f, 0)]
        public void SpeedBonusDependsOnTheTimeLeft(float remaining, int expected)
        {
            _json["phases"][0]["expiration"]["enabled"] = true;
            _json["phases"][0]["speedBonus"] = true;
            UseConfig();

            Assert.AreEqual(expected, ProtocolSession.Config.PhaseAt(1).BonusFor(remaining, 120f));
            Assert.AreEqual(0, ProtocolSession.Config.PhaseAt(2).BonusFor(remaining, 120f), "Phase without bonus");
        }

        // The time used to grow by 60 s each time the order object was reused.
        [Test]
        public void OrderTimeIsTheSameEveryTime()
        {
            var order = CreateOrder();
            var expiration = new OrderExpiration(false, 40f, 10);

            for (int i = 0; i < 3; i++)
            {
                order.Setup(null, expiration);
                Assert.AreEqual(40f, order.InitialRemainingTime);
                Assert.AreEqual(40f, order.RemainingTime);
            }
        }

        [Test]
        public void OrderAlertsOnceExpiresAndStartsAgain()
        {
            var order = CreateOrder();
            int alerts = 0, expired = 0;
            order.OnAlertTime += _ => alerts++;
            order.OnExpired += _ => expired++;
            order.Setup(null, new OrderExpiration(true, 40f, 10));

            order.Tick(29f);
            Assert.AreEqual(0, alerts, "11 s left");
            order.Tick(1f);
            order.Tick(1f);
            Assert.AreEqual(1, alerts);
            Assert.AreEqual(0, expired);
            order.Tick(9f);
            Assert.AreEqual(1, expired);
            Assert.AreEqual(40f, order.RemainingTime);
            order.Tick(30f);
            Assert.AreEqual(2, alerts, "The alert comes back in the next countdown");
        }

        [Test]
        public void OrderWithoutExpirationNeverCountsDown()
        {
            var order = CreateOrder();
            order.OnExpired += _ => Assert.Fail("It can't expire");
            order.Setup(null, new OrderExpiration(false, 40f, 10));

            order.Tick(1000f);

            Assert.AreEqual(40f, order.RemainingTime);
        }

        [Test]
        public void DeliveredOrderStopsCounting()
        {
            var order = CreateOrder();
            order.OnExpired += _ => Assert.Fail("A delivered order can't expire");
            order.Setup(null, new OrderExpiration(true, 40f, 10));
            order.Tick(5f);

            order.SetOrderDelivered();
            order.Tick(1000f);

            Assert.AreEqual(35f, order.TimeRemainingWhenDelivered);
            Assert.AreEqual(35f, order.RemainingTime);
        }

        // Orders used to go on expiring, and taking points, while the participant answered the
        // questionnaire. The score is only written to the CSV after it.
        [Test]
        public void OrdersDoNotExpireAfterThePhaseEnds()
        {
            _json["phases"][0]["expiration"]["enabled"] = true;
            UseConfig();
            var manager = new GameObject("OrderManager").AddComponent<OrderManager>();
            _created.Add(manager.gameObject);
            SetField(manager, "orderPrefab", CreateOrder());
            SetField(manager, "currentLevel", Resources.Load<LevelData>("Levels/Level1"));
            SetField(manager, "_phase", ProtocolSession.Config.PhaseAt(1));
            manager.TrySpawnFirstOrder();
            var order = manager.GetComponentInChildren<Order>();
            int expired = 0;
            OrderManager.OrderExpired count = _ => expired++;
            OrderManager.OnOrderExpired += count;
            try
            {
                order.Tick(120f);
                Assert.AreEqual(1, expired, "During the phase it does expire");

                manager.StopAndClear();
                order.Tick(120f);
                Assert.AreEqual(1, expired);
            }
            finally
            {
                OrderManager.OnOrderExpired -= count;
            }
        }

        [Test]
        public void PointsAndPenaltyComeFromThePhase()
        {
            _json["phases"][0]["pointsPerPlate"] = 15;
            _json["phases"][0]["expiration"]["penalty"] = 4;
            UseConfig();
            var game = new GameObject("GameManager").AddComponent<GameManager>();
            _created.Add(game.gameObject);
            SetField(game, "_phase", ProtocolSession.Config.PhaseAt(1));
            int before = GameManager.Score;
            try
            {
                var order = CreateOrder();
                order.Setup(Resources.Load<OrderData>("OrderData_TomatoSoup"), ProtocolSession.Config.PhaseAt(1).Expiration);
                Call(game, "HandleOrderDelivered", order, 2);
                Assert.AreEqual(before + 17, GameManager.Score, "15 points and 2 of bonus");
                Call(game, "HandleOrderExpired", new object[] { null });
                Assert.AreEqual(before + 13, GameManager.Score);
            }
            finally
            {
                typeof(GameManager).GetField("_score", Private).SetValue(null, before);
            }
        }

        // ------------------------------------------------------------------
        // Phases of the session
        // ------------------------------------------------------------------

        [TestCase(2)]
        [TestCase(12)]
        public void SessionHasThePhasesOfTheConfiguration(int count)
        {
            var phases = (JArray)_json["phases"];
            var model = (JObject)phases[0].DeepClone();
            phases.Clear();
            for (int i = 1; i <= count; i++)
            {
                var phase = (JObject)model.DeepClone();
                phase["index"] = i;
                phase["end"]["seconds"] = 30 + i;
                phases.Add(phase);
            }
            foreach (var name in ProtocolConfig.AssistantNames) _json["gamesPerAssistant"][name] = 0;
            _json["gamesPerAssistant"]["Carlos"] = count;
            UseConfig();
            foreach (var existing in Resources.FindObjectsOfTypeAll<LevelManager>())
            {
                Object.DestroyImmediate(existing);
            }
            LevelManager._instance = null;

            var manager = LevelManager.GetInstance();
            _created.Add(manager);

            Assert.AreEqual(count, LevelManager.LastLevelIndex);
            for (int i = 1; i <= count; i++)
            {
                var level = manager.getLevelN(i);
                Assert.AreEqual(i, level.levelIndex);
                Assert.AreEqual("Fase " + i, level.levelName);
                Assert.AreEqual(30 + i, level.durationTime);
                Assert.AreEqual(2, level.orders.Count);
            }
            Assert.IsFalse(LevelManager.IsSessionOver(count));
            Assert.IsTrue(LevelManager.IsSessionOver(count + 1));
            LevelManager.currentLevelIndex = count + 1;
            Assert.IsNotNull(manager.getCurrentLevel(), "The game still asks for the level after the last phase");
        }

        [Test]
        public void GamesOfEachAssistantComeFromTheConfiguration()
        {
            _json["gamesPerAssistant"]["Ana"] = 4;
            _json["gamesPerAssistant"]["Danilo"] = 0;
            UseConfig();
            MainDatabase.LifeManager.EndSession(); // one left by another test would still be found
            try
            {
                CollectionAssert.AreEqual(new[] { 4, 2, 2, 0, 2 },
                    MainDatabase.LifeManager.GetInstance().dataFromAassistants);
            }
            finally
            {
                MainDatabase.LifeManager.EndSession();
            }
        }

        [Test]
        public void NoPhaseOutsideTheSession()
        {
            var config = ProtocolSession.Config;

            Assert.IsNull(config.PhaseAt(-1));
            Assert.AreSame(config.Training, config.PhaseAt(0));
            Assert.AreSame(config.Phases[9], config.PhaseAt(10));
            Assert.IsNull(config.PhaseAt(11));
        }

        // ------------------------------------------------------------------
        // Invalid configuration
        // ------------------------------------------------------------------

        [Test]
        public void InvalidConfigurationIsNeverReplacedByTheDefault()
        {
            ProtocolSession.Use(ProtocolReader.Read("{}"));

            var error = Assert.Throws<System.InvalidOperationException>(() => _ = ProtocolSession.Config);
            StringAssert.Contains("schemaVersion", error.Message);
        }

        [Test]
        public void ProblemsScreenShowsEveryProblem()
        {
            var screen = ProtocolStartup.ShowProblems(new[] { "Fase 1 > chefSpeed: ruim", "Fase 2 > index: ruim" });
            _created.Add(screen);

            string message = ProtocolStartup.BuildMessage(new[] { "Fase 1 > chefSpeed: ruim", "Fase 2 > index: ruim" });
            StringAssert.Contains("Fase 1 > chefSpeed: ruim", message);
            StringAssert.Contains("Fase 2 > index: ruim", message);
            StringAssert.Contains("não vai começar", message);
            Assert.IsNotNull(screen.GetComponentInChildren<Canvas>());
        }

        [Test]
        public void LongListOfProblemsSaysHowManyAreMissing()
        {
            string message = ProtocolStartup.BuildMessage(Enumerable.Range(1, 15).Select(i => "problema " + i).ToArray());

            StringAssert.Contains("problema 12", message);
            StringAssert.DoesNotContain("problema 13", message);
            StringAssert.Contains("mais 3", message);
        }

        // ------------------------------------------------------------------
        // Record stored with the results
        // ------------------------------------------------------------------

        [Test]
        public void RecordHasTheConfigurationAndTheValuesUsedInEachPhase()
        {
            _json["studyCode"] = "piloto";
            _json["phases"][1]["assistantSpeed"] = 3.5;
            UseConfig();
            var config = ProtocolSession.Config;
            var record = new ProtocolRecord(config);

            var deliveries = new[] { (IngredientType.Tomato, true), (IngredientType.Lettuce, false) };
            record.AddPlayed(config, -1, null, deliveries); // before the training: no phase was played
            record.AddPlayed(config, 0, "Ana", deliveries);
            record.AddPlayed(config, 2, "Breno", new (IngredientType, bool)[0]);

            var json = JObject.Parse(record.ToJson());
            Assert.AreEqual("piloto", (string)json["studyCode"]);
            Assert.AreEqual(10, ((JArray)json["phases"]).Count);
            Assert.IsNotEmpty((string)json["sessionId"]);
            Assert.IsNotNull(json["gameVersion"]);
            var played = (JArray)json["played"];
            CollectionAssert.AreEqual(new[] { 0, 2 }, played.Select(p => (int)p["level"]).ToArray());
            Assert.AreEqual("Ana", (string)played[0]["assistant"]["name"]);
            Assert.AreEqual(120, (int)played[0]["end"]["seconds"]);
            Assert.AreEqual(3.5f, (float)played[1]["assistant"]["speed"]);
            Assert.AreEqual(0.6f, (float)played[1]["assistant"]["sleepChance"]);
            Assert.AreEqual(3f, (float)played[1]["assistant"]["chopSeconds"]);
            Assert.AreEqual(4f, (float)played[1]["chefSpeed"]);
            Assert.AreEqual("[{\"dish\":\"Tomato\",\"by\":\"assistant\"},{\"dish\":\"Lettuce\",\"by\":\"chef\"}]",
                played[0]["deliveries"].ToString(Newtonsoft.Json.Formatting.None));
            Assert.AreEqual(0, played[1]["deliveries"].Count());
        }

        [Test]
        public void RecordTellsWhoDeliveredEachPlateOfThePhase()
        {
            UseConfig();
            using (var results = new TemporaryResults())
            {
                PlayPhase(results.Database, 1, "Ana", () =>
                {
                    Deliver(results.Database, "OrderData_TomatoSoup", byAssistant: true);
                    Deliver(results.Database, "OrderData_OnionSoup", byAssistant: false);
                });
                PlayPhase(results.Database, 2, "Ana", () => Deliver(results.Database, "OrderData_TomatoSoup", byAssistant: false));

                var played = ReadRecord(results.Database)["played"];
                CollectionAssert.AreEqual(new[] { "Tomato assistant", "Onion chef" }, DeliveriesOf(played[0]));
                CollectionAssert.AreEqual(new[] { "Tomato chef" }, DeliveriesOf(played[1]));
                string[] columns = results.Lines()[0].Split(';');
                Assert.AreEqual("2", results.Lines()[1].Split(';')[System.Array.IndexOf(columns, "numberOfDelivery")]);
            }
        }

        private void Deliver(DatabaseToCsv database, string dish, bool byAssistant)
        {
            var order = new GameObject("Order").AddComponent<Order>();
            _created.Add(order.gameObject);
            order.Setup(Resources.Load<OrderData>(dish), new OrderExpiration(false, 40f, 10));
            order.DeliveredByAssistant = byAssistant;
            database.HandleOrderDelivered(order, 0);
        }

        private static string[] DeliveriesOf(JToken played)
        {
            return played["deliveries"].Select(d => (string)d["dish"] + " " + (string)d["by"]).ToArray();
        }

        [Test]
        public void FilesHaveTheValuesOfThePhaseJustPlayed()
        {
            _json["assistants"]["Ana"]["sleepChance"] = 0.25;
            _json["phases"][2]["assistantSpeed"] = 2.5;
            UseConfig();
            var previousCulture = CultureInfo.CurrentCulture;
            using (var results = new TemporaryResults())
            {
                try
                {
                    CultureInfo.CurrentCulture = new CultureInfo("pt-BR"); // decimal comma
                    PlayPhase(results.Database, 3, "Ana");
                }
                finally
                {
                    CultureInfo.CurrentCulture = previousCulture;
                }

                string[] columns = results.Lines()[0].Split(';');
                string[] cells = results.Lines()[1].Split(';');
                Assert.AreEqual("2.5", cells[System.Array.IndexOf(columns, "movement Speed")]);
                Assert.AreEqual("25", cells[System.Array.IndexOf(columns, "probality To Sleep")]);
                var played = ReadRecord(results.Database)["played"].Single();
                Assert.AreEqual(3, (int)played["level"]);
                Assert.AreEqual(2.5f, (float)played["assistant"]["speed"]);
            }
        }

        // A second participant in the same browser tab, without reloading the page.
        [Test]
        public void NextSessionStartsAnotherRecordWithTheSameConfiguration()
        {
            _json["studyCode"] = "piloto";
            _json["gamesPerAssistant"]["Ana"] = 3;
            _json["gamesPerAssistant"]["Eva"] = 1;
            UseConfig();
            using (var results = new TemporaryResults())
            {
                MainDatabase.LifeManager.EndSession(); // games as in this configuration
                try
                {
                    PlayPhase(results.Database, 10, "Ana");
                    var first = ReadRecord(results.Database);
                    for (int i = 0; i < 5; i++) MainDatabase.LifeManager.GetInstance().SetLives(i, 0);

                    SessionEnding.EndSessionAndCloseCredits();
                    var database = DatabaseToCsv.GetInstance();
                    PlayPhase(database, 0, "Eva");

                    var second = ReadRecord(database);
                    Assert.AreNotEqual((string)first["sessionId"], (string)second["sessionId"]);
                    CollectionAssert.AreEqual(new[] { 0 }, second["played"].Select(p => (int)p["level"]).ToArray());
                    Assert.AreEqual("Eva", (string)second["played"][0]["assistant"]["name"]);
                    Assert.AreEqual("piloto", (string)second["studyCode"]);
                    CollectionAssert.AreEqual(new[] { 3, 2, 2, 2, 1 },
                        MainDatabase.LifeManager.GetInstance().dataFromAassistants);
                }
                finally
                {
                    MainDatabase.LifeManager.EndSession();
                }
            }
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        /// <summary>As in the game, the next level is already the current one when the round is recorded.</summary>
        private static void PlayPhase(DatabaseToCsv database, int level, string assistant, System.Action deliver = null)
        {
            database.setAssistant(Resources.Load<AssistentModel>("Assistant/" + assistant));
            database.CleanLevel();
            database.setCurrentLevel(level);
            deliver?.Invoke();
            LevelManager.currentLevelIndex = level + 1;
            database.writeCSV();
        }

        private static JObject ReadRecord(DatabaseToCsv database)
        {
            return JObject.Parse(System.IO.File.ReadAllText(
                database.fileRecord.FilePath.Replace("_levels.csv", "_config.json")));
        }

        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        private Order CreateOrder()
        {
            var order = new GameObject("Order").AddComponent<Order>();
            _created.Add(order.gameObject);
            return order;
        }

        /// <summary>Fields that the scene fills in, or that only change while playing.</summary>
        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, Private);
            Assert.IsNotNull(field, name);
            field.SetValue(target, value);
        }

        private static void Call(object target, string name, params object[] arguments)
        {
            var method = target.GetType().GetMethod(name, Private);
            Assert.IsNotNull(method, name);
            method.Invoke(target, arguments);
        }

        private void UseConfig()
        {
            var result = ProtocolReader.Read(_json.ToString());
            CollectionAssert.IsEmpty(result.Problems);
            ProtocolSession.Use(result);
        }

        private T Create<T>() where T : ScriptableObject
        {
            var item = ScriptableObject.CreateInstance<T>();
            _created.Add(item);
            return item;
        }
    }
}
