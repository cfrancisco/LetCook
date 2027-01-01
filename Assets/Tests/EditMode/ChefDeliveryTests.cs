using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Undercooked.Appliances;
using Undercooked.Managers;
using Undercooked.Protocol;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Undercooked.Tests
{
    /// <summary>The second delivery counter, on the chef's side. It is off unless the configuration turns it on.</summary>
    public class ChefDeliveryTests
    {
        private JObject _json;
        private Scene _scene;
        private int _previousLevel;

        [SetUp]
        public void SetUp()
        {
            _previousLevel = LevelManager.currentLevelIndex;
            _json = JObject.Parse(ProtocolReaderTests.EmbeddedText());
        }

        [TearDown]
        public void TearDown()
        {
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
            ProtocolSession.Use(null);
            LevelManager.currentLevelIndex = _previousLevel;
        }

        [Test]
        public void FileMadeBeforeTheOptionStaysValidWithoutIt()
        {
            foreach (var phase in _json["phases"].Append(_json["training"])) ((JObject)phase).Remove("chefDelivery");

            var result = ProtocolReader.Read(_json.ToString());

            Assert.IsTrue(result.IsValid, string.Join("\n", result.Problems));
            Assert.IsFalse(result.Config.PhaseAt(0).ChefDelivery);
            Assert.IsFalse(result.Config.PhaseAt(1).ChefDelivery);
        }

        [Test]
        public void OnlyTrueOrFalseIsAccepted()
        {
            _json["phases"][0]["chefDelivery"] = "sim";

            var result = ProtocolReader.Read(_json.ToString());

            StringAssert.Contains("chefDelivery", result.Problems.Single());
        }

        [TestCase(1, false)]
        [TestCase(2, true)]
        public void SecondCounterIsInTheKitchenOnlyInThePhasesWithIt(int level, bool expected)
        {
            _json["phases"][1]["chefDelivery"] = true;
            var result = ProtocolReader.Read(_json.ToString());
            Assert.IsTrue(result.IsValid, string.Join("\n", result.Problems));
            ProtocolSession.Use(result);
            LevelManager.currentLevelIndex = level;
            _scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/LevelTraining.unity");

            // Unity only calls it in Play Mode.
            typeof(ChefDeliveryStation).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(InScene<ChefDeliveryStation>().Single(), null);

            var places = InScene<DeliverCountertop>().Select(c => c.transform.position).OrderByDescending(p => p.z).ToArray();
            Assert.AreEqual(expected ? 2 : 1, places.Length);
            Assert.Less(Vector3.Distance(new Vector3(-6f, 0f, 1.5f), places[0]), 0.01f, "The helper's stays");
            if (expected) Assert.Less(Vector3.Distance(new Vector3(-6f, 0f, -2.5f), places[1]), 0.01f);
            var counters = InScene<Countertop>().Where(c => c.gameObject.activeInHierarchy && c.transform.position.x < -5.5f)
                .Select(c => Mathf.RoundToInt(c.transform.position.z)).ToArray();
            Assert.AreEqual(!expected, counters.Contains(-2));
            Assert.AreEqual(!expected, counters.Contains(-3));
        }

        private IEnumerable<T> InScene<T>() where T : Component
        {
            return _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
        }
    }
}
