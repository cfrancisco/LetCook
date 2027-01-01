using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Undercooked.Managers;
using Undercooked.Model;
using Undercooked.Protocol;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Undercooked.Tests
{
    /// <summary>Helpers that a researcher adds in the configuration, with a name and two colors.</summary>
    public class AddedAssistantsTests
    {
        private JObject _json;
        private Scene _scene;
        private int _previousLevel;
        private int _previousHelper;

        [SetUp]
        public void SetUp()
        {
            _previousLevel = LevelManager.currentLevelIndex;
            _previousHelper = PlayerPrefs.GetInt("selectedCharacter");
            _json = JObject.Parse(ProtocolReaderTests.EmbeddedText());
            Add("Fábio", 1);
            _json["gamesPerAssistant"]["Ana"] = 1;
            MainDatabase.LifeManager.EndSession();
        }

        [TearDown]
        public void TearDown()
        {
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
            ProtocolSession.Use(null);
            MainDatabase.LifeManager.EndSession();
            LevelManager.currentLevelIndex = _previousLevel;
            PlayerPrefs.SetInt("selectedCharacter", _previousHelper);
        }

        // ------------------------------------------------------------------
        // Configuration
        // ------------------------------------------------------------------

        [Test]
        public void AddedHelperComesAfterTheOnesOfTheGame()
        {
            var config = UseConfig();

            CollectionAssert.AreEqual(new[] { "Ana", "Breno", "Carlos", "Danilo", "Eva", "Fábio" },
                config.Assistants.Select(a => a.Name));
            var fabio = config.AssistantAt("Fábio", 1);
            Assert.AreEqual(1, fabio.Games);
            Assert.AreEqual(2.5f, fabio.Speed);
            Assert.AreEqual(ResponseType.Confused, fabio.HelpFace);
            Assert.AreEqual("7B3FE4", ColorUtility.ToHtmlStringRGB(fabio.Outfit.Hat));
            Assert.AreEqual("F2F2F2", ColorUtility.ToHtmlStringRGB(fabio.Outfit.Clothes));
            Assert.IsNull(config.AssistantAt("Ana", 1).Outfit);
        }

        [TestCase("Maria Clara")]
        [TestCase("Ana-Júlia")]
        [TestCase("Zé")]
        public void NameIsAccepted(string name)
        {
            Add(name, 0);

            Assert.IsTrue(Read().IsValid, string.Join("\n", Read().Problems));
        }

        [TestCase("")]
        [TestCase("Ana;2")]
        [TestCase(" Zé")]
        [TestCase("Zé ")]
        [TestCase("Robô3")]
        [TestCase("Maximiliano Jr")]
        [TestCase("Zoë")]
        [TestCase("ana")]
        [TestCase("FÁBIO")]
        public void NameIsRefused(string name)
        {
            Add(name, 0);

            AssertRefused("assistants." + name + ": ");
        }

        [TestCase("outfit.hat", "\"roxo\"", "outfit.hat")]
        [TestCase("outfit.hat", "\"#7B3\"", "outfit.hat")]
        [TestCase("outfit.clothes", "7", "outfit.clothes")]
        [TestCase("outfit", "null", "outfit")]
        [TestCase("speed", "0", "speed")]
        public void InvalidValueIsRefused(string field, string value, string expected)
        {
            _json["assistants"]["Fábio"].SelectToken(field).Replace(JToken.Parse(value));

            AssertRefused("assistants.Fábio." + expected + ": ");
        }

        [Test]
        public void HelpersOfTheGameKeepTheirOutfit()
        {
            _json["assistants"]["Ana"]["outfit"] = _json["assistants"]["Fábio"]["outfit"].DeepClone();

            AssertRefused("assistants.Ana.outfit: campo desconhecido");
        }

        [Test]
        public void AddedHelperNeedsTheNumberOfGames()
        {
            ((JObject)_json["gamesPerAssistant"]).Remove("Fábio");

            AssertRefused("gamesPerAssistant.Fábio: campo faltando");
        }

        [Test]
        public void TenHelpersAreTheMaximum()
        {
            foreach (var name in new[] { "Gabi", "Hugo", "Iara", "João" }) Add(name, 0);
            Assert.IsTrue(Read().IsValid, string.Join("\n", Read().Problems));

            Add("Lia", 0);

            AssertRefused("assistants: o máximo é 10 ajudantes");
        }

        // ------------------------------------------------------------------
        // Game
        // ------------------------------------------------------------------

        [Test]
        public void KitchenHasTheAddedHelperWithTheDrawnColors()
        {
            UseConfig();
            LevelManager.currentLevelIndex = 1;
            PlayerPrefs.SetInt("selectedCharacter", 5);
            _scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/LevelTraining.unity");
            var loader = InScene<LoadCharacter>().Single();

            Call(loader, "Awake");

            Assert.AreEqual("Fábio", loader.label.text);
            Assert.AreEqual(6, loader.characterPrefabs.Length);
            var here = InScene<AssistantController>().Single(a => a.gameObject.activeInHierarchy);
            Assert.AreEqual("Fábio", here.model.Nickname);
            Assert.AreEqual("7B3FE4", ColorOf(here.gameObject, "Hat", 0));
            Assert.AreEqual("F2F2F2", ColorOf(here.gameObject, "Body", 1));
            Assert.AreEqual("3594E7", ColorOf(loader.characterPrefabs[1], "Hat", 0), "Breno keeps his");
            Assert.AreEqual("3594E7", ColorOf(loader.characterPrefabs[1], "Body", 1));
        }

        [Test]
        public void AddedHelperHasGamesAndValuesLikeAnyOther()
        {
            _json["assistants"]["Fábio"]["sleepChance"] = 1;
            UseConfig();
            LevelManager.currentLevelIndex = 1;
            var fabio = AddedAssistants.AllModels().Last();

            Assert.AreEqual(6, AddedAssistants.AllModels().Count());
            Assert.AreEqual(5, fabio.AssistentIndex);
            Assert.AreEqual(1, fabio.getGameAvailable());
            fabio.reduceOneGame();
            Assert.AreEqual(0, AddedAssistants.AllModels().Last().getGameAvailable());
            Assert.AreEqual(2.5f, fabio.EffectiveIn(1).Speed);
            Assert.IsFalse(fabio.nextShouldHelp());
            Assert.AreEqual(ResponseType.Confused, fabio.getFaceBasedPersona());
        }

        // The same examples of tests/profile.test.mjs, in the repository of the page.
        [TestCase(3f, 0.2f, "Confused", PersonalityType.Good)]
        [TestCase(2.35f, 0f, "Confused", PersonalityType.Good)]
        [TestCase(2.34f, 0f, "Confused", PersonalityType.Neutral)]
        [TestCase(0.51f, 0f, "Confused", PersonalityType.Neutral)]
        [TestCase(0.5f, 0f, "Confused", PersonalityType.Bad)]
        [TestCase(6f, 0f, "Happy", PersonalityType.Good)]
        [TestCase(1f, 1f, "Angry", PersonalityType.Bad)]
        [TestCase(4f, 0.1f, "Happy", PersonalityType.Good)]
        [TestCase(3f, 0.3f, "Happy", PersonalityType.Good)]
        [TestCase(2f, 0.2f, "Confused", PersonalityType.Neutral)]
        [TestCase(1f, 0.6f, "Angry", PersonalityType.Bad)]
        public void PersonalityInTheResultsIsTheOneOfThePage(float speed, float sleepChance, string face, PersonalityType expected)
        {
            SetFabio(speed, sleepChance, face);

            Assert.AreEqual(expected, AddedAssistants.AllModels().Last().personality);
        }

        [Test]
        public void PersonalityDoesNotChangeWithThePhase()
        {
            _json["phases"][0]["assistantSpeed"] = 0.5;
            _json["phases"][1]["perfectAssistant"] = true;
            SetFabio(2f, 0.2f, "Confused");
            var fabio = AddedAssistants.AllModels().Last();

            foreach (int level in new[] { 1, 2, 3 }) StringAssert.EndsWith(";Neutral;", ResultsOf(fabio, level));
            StringAssert.StartsWith("Fábio;0.5;20;", ResultsOf(fabio, 1));
            StringAssert.StartsWith("Fábio;4;0;", ResultsOf(fabio, 2));
        }

        private void SetFabio(float speed, float sleepChance, string face)
        {
            var fabio = _json["assistants"]["Fábio"];
            fabio["speed"] = speed;
            fabio["sleepChance"] = sleepChance;
            fabio["helpFace"] = face;
            UseConfig();
        }

        private static string ResultsOf(AssistentModel helper, int level)
        {
            using (var results = new TemporaryResults())
            {
                results.Database.setAssistant(helper);
                results.Database.setCurrentLevel(level);
                return results.Database.getAssistantModel();
            }
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private void Add(string name, int games)
        {
            _json["gamesPerAssistant"][name] = games;
            _json["assistants"][name] = new JObject
            {
                ["speed"] = 2.5,
                ["sleepChance"] = 0.2,
                ["chopSeconds"] = 2,
                ["helpFace"] = "Confused",
                ["outfit"] = new JObject { ["hat"] = "#7B3FE4", ["clothes"] = "#f2f2f2" }
            };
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
            StringAssert.StartsWith(expected, result.Problems[0]);
        }

        private ProtocolConfig UseConfig()
        {
            var result = Read();
            Assert.IsTrue(result.IsValid, string.Join("\n", result.Problems));
            ProtocolSession.Use(result);
            return result.Config;
        }

        private IEnumerable<T> InScene<T>() where T : Component
        {
            return _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
        }

        private static string ColorOf(GameObject character, string part, int slot)
        {
            var renderer = character.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.name == part);
            return ColorUtility.ToHtmlStringRGB(renderer.sharedMaterials[slot].GetColor("_BaseColor"));
        }

        // Unity only calls them in Play Mode.
        private static void Call(object target, string name)
        {
            target.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, null);
        }
    }
}
