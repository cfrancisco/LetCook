using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Undercooked.Appliances;
using Undercooked.Data;
using Undercooked.Managers;
using Undercooked.Model;
using Undercooked.Protocol;
using Undercooked.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Undercooked.Tests
{
    /// <summary>The lettuce, from the box to the order. It is off unless the configuration turns it on.</summary>
    public class LettuceTests
    {
        private const string Kitchen = "Assets/Scenes/LevelTraining.unity";
        private const string PlatePath = "Assets/Prefabs/Appliances/Plate.prefab";

        private readonly List<Object> _created = new List<Object>();
        private int _previousLevel;
        private Scene _scene;

        [SetUp]
        public void SetUp()
        {
            _previousLevel = LevelManager.currentLevelIndex;
        }

        [TearDown]
        public void TearDown()
        {
            ProtocolSession.Use(null);
            LevelManager.currentLevelIndex = _previousLevel;
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
            foreach (var item in _created.Where(i => i != null)) Object.DestroyImmediate(item);
            _created.Clear();
        }

        // ------------------------------------------------------------------
        // Kitchen
        // ------------------------------------------------------------------

        [TestCase(1, false)]
        [TestCase(2, true)]
        public void BoxReplacesTheCounterToTheRightOfTheRedPotOnlyInThePhasesWithLettuce(int level, bool expected)
        {
            UseLettuceIn(phase: 2);
            LevelManager.currentLevelIndex = level;
            _scene = EditorSceneManager.OpenPreviewScene(Kitchen);
            var station = InScene<LettuceStation>().Single();

            Call(station, "Awake"); // Unity only calls it in Play Mode

            var here = InScene<Interactable>().Where(i => i.gameObject.activeInHierarchy &&
                Vector3.Distance(i.transform.position, new Vector3(4f, 0f, -4f)) < 0.1f).ToArray();
            Assert.AreEqual(1, here.Length, string.Join(", ", here.Select(i => i.name)));
            Assert.AreEqual(expected, here[0] is IngredientCrate);
            var redPot = InScene<CookingPot>().OrderByDescending(p => p.transform.position.x).First();
            Assert.AreEqual(3f, redPot.transform.position.x, 0.1f, "The pot is right beside it");
        }

        [Test]
        public void BoxGivesLettuceAlreadyCut()
        {
            var crate = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefabs/Appliances/IngredientCrate_Lettuce Variant.prefab").GetComponent<IngredientCrate>();
            var prefab = new SerializedObject(crate).FindProperty("ingredientPrefab").objectReferenceValue as Ingredient;
            Assert.IsNotNull(prefab);

            var lettuce = Create(prefab);

            Assert.AreEqual(IngredientType.Lettuce, lettuce.Type);
            Assert.AreEqual(IngredientStatus.Processed, lettuce.Status);
            Assert.AreEqual("IconLettuce", lettuce.SpriteUI.name);
        }

        /// <summary>The mesh is written by scripts/alface/gerar_modelo.py and not by Unity.</summary>
        [Test]
        public void ModelHasTheSizeOfTheOtherCutIngredients()
        {
            var lettuce = Resources.Load<IngredientData>("IngredientData_Lettuce").processedMesh;
            var tomato = Resources.Load<IngredientData>("IngredientData_Tomato").processedMesh;

            Assert.Greater(lettuce.vertexCount, 0);
            Assert.AreEqual(lettuce.vertexCount, lettuce.normals.Length);
            Assert.AreEqual(lettuce.vertexCount, lettuce.uv.Length);
            for (int axis = 0; axis < 3; axis++)
            {
                Assert.AreEqual(tomato.bounds.size[axis], lettuce.bounds.size[axis], 0.12f);
            }
        }

        // ------------------------------------------------------------------
        // Plate
        // ------------------------------------------------------------------

        [Test]
        public void PlateTakesTwoLettucesAndNoMore()
        {
            var plate = CreatePlate();

            Assert.IsTrue(plate.TryToDropIntoSlot(CreateLettuce()));
            Assert.IsTrue(plate.TryToDropIntoSlot(CreateLettuce()));
            Assert.IsFalse(plate.TryToDropIntoSlot(CreateLettuce()));

            Assert.AreEqual(2, plate.Ingredients.Count);
            Assert.AreNotEqual(plate.Ingredients[0].transform.position, plate.Ingredients[1].transform.position);
        }

        [Test]
        public void EmptyPlateStartsWithoutIconsEvenIfTheSceneHasThemOn()
        {
            var plate = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PlatePath)).GetComponent<Plate>();
            _created.Add(plate.gameObject);
            var icons = (List<Image>)typeof(Plate).GetField("ingredientUISlots", Private).GetValue(plate);
            foreach (var icon in icons) icon.enabled = true;

            ExpectCopyOfTheSoupMaterial();
            Call(plate, "Awake");

            Assert.IsNotEmpty(icons);
            Assert.IsFalse(icons.Any(icon => icon.enabled));
        }

        [Test]
        public void PlateStillRefusesAnyOtherLooseIngredient()
        {
            var plate = CreatePlate();
            var tomato = CreateIngredient("Tomato");
            Assert.IsFalse(plate.TryToDropIntoSlot(tomato));
            tomato.ChangeToProcessed();
            Assert.IsFalse(plate.TryToDropIntoSlot(tomato));
        }

        [Test]
        public void LettuceDoesNotMixWithSoup()
        {
            var plate = CreatePlate();
            plate.AddIngredients(new List<Ingredient> { CreateIngredient("Tomato"), CreateIngredient("Tomato") });

            Assert.IsFalse(plate.TryToDropIntoSlot(CreateLettuce()));
            Assert.AreEqual(2, plate.Ingredients.Count);
        }

        [Test]
        public void LettuceMovesToAnotherPlateAndIsGoneOnceThePlateIsEmptied()
        {
            var first = CreatePlate();
            var second = CreatePlate();
            first.TryToDropIntoSlot(CreateLettuce());
            var lettuce = first.Ingredients[0];

            second.TryToDropIntoSlot(first);

            Assert.IsTrue(first.IsEmpty());
            Assert.AreSame(second.Slot, lettuce.transform.parent);
            // Destroy outside Play Mode only logs an error. It has to be asked for once, here.
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            second.RemoveAllIngredients();
            Assert.IsTrue(second.IsEmpty());
        }

        [Test]
        public void PotRefusesLettuce()
        {
            var pot = Create(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Appliances/CookingPot.prefab"))
                .GetComponent<CookingPot>();

            Assert.IsFalse(pot.TryToDropIntoSlot(CreateLettuce()));
            Assert.IsTrue(pot.IsEmpty());
        }

        // ------------------------------------------------------------------
        // Orders
        // ------------------------------------------------------------------

        [Test]
        public void OrdersHaveLettuceOnlyInThePhasesWithIt()
        {
            UseLettuceIn(phase: 2);

            CollectionAssert.AreEquivalent(new[] { IngredientType.Onion, IngredientType.Tomato }, DishesOrderedIn(1));
            CollectionAssert.AreEquivalent(new[] { IngredientType.Onion, IngredientType.Tomato, IngredientType.Lettuce },
                DishesOrderedIn(2));
        }

        [Test]
        public void LettuceOrderAsksForTwoAndNoPot()
        {
            var order = Resources.Load<OrderData>("OrderData_LettuceSalad");

            CollectionAssert.AreEqual(new[] { IngredientType.Lettuce, IngredientType.Lettuce },
                order.ingredients.Select(i => i.type).ToArray());
            Assert.IsNotNull(order.sprite);
            Assert.IsFalse(order.needsPot);
            Assert.IsTrue(Resources.Load<OrderData>("OrderData_TomatoSoup").needsPot);
            var card = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/OrderUI.prefab").GetComponent<OrderUI>();
            Assert.AreEqual("PanImage", new SerializedObject(card).FindProperty("panImage").objectReferenceValue.name);
        }

        [Test]
        public void DeliveryGivesThePointsOfTheLettuce()
        {
            UseLettuceIn(phase: 2);
            var game = new GameObject("GameManager").AddComponent<GameManager>();
            _created.Add(game.gameObject);
            SetField(game, "_phase", ProtocolSession.Config.PhaseAt(2));
            var order = new GameObject("Order").AddComponent<Order>();
            _created.Add(order.gameObject);
            order.Setup(Resources.Load<OrderData>("OrderData_LettuceSalad"), new OrderExpiration(false, 40f, 10));
            int before = GameManager.Score;
            try
            {
                Call(game, "HandleOrderDelivered", order, 0);
                Assert.AreEqual(before + 15, GameManager.Score);
            }
            finally
            {
                typeof(GameManager).GetField("_score", Private).SetValue(null, before);
            }
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        private static void UseLettuceIn(int phase)
        {
            var json = JObject.Parse(ProtocolReaderTests.EmbeddedText());
            json["phases"][phase - 1]["lettuce"] = true;
            json["phases"][phase - 1]["lettucePoints"] = 15;
            var result = ProtocolReader.Read(json.ToString());
            CollectionAssert.IsEmpty(result.Problems);
            ProtocolSession.Use(result);
        }

        private IngredientType[] DishesOrderedIn(int level)
        {
            var manager = new GameObject("OrderManager").AddComponent<OrderManager>();
            _created.Add(manager.gameObject);
            // Unity doesn't run the coroutine that Init starts outside Play Mode beyond its first step,
            // which already needs the prefab of the order.
            var order = new GameObject("Order").AddComponent<Order>();
            _created.Add(order.gameObject);
            SetField(manager, "orderPrefab", order);
            manager.Init(Resources.Load<LevelData>("Levels/Level1"), ProtocolSession.Config.PhaseAt(level));
            var pick = typeof(OrderManager).GetMethod("GetRandomOrderData", Private);
            var dishes = Enumerable.Range(0, 200).Select(_ =>
            {
                var data = (OrderData)pick.Invoke(manager, null);
                _created.Add(data);
                return data.ingredients[0].type;
            }).Distinct().ToArray();
            manager.StopAndClear();
            return dishes;
        }

        private Plate CreatePlate()
        {
            ExpectCopyOfTheSoupMaterial();
            return Create(AssetDatabase.LoadAssetAtPath<GameObject>(PlatePath)).GetComponent<Plate>();
        }

        /// <summary>The plate asks for its own copy of it, which Unity complains about outside Play Mode.</summary>
        private static void ExpectCopyOfTheSoupMaterial()
        {
            LogAssert.Expect(LogType.Error, new Regex("Instantiating material due to calling renderer.material"));
        }

        private Ingredient CreateLettuce()
        {
            return CreateIngredient("Lettuce");
        }

        private Ingredient CreateIngredient(string name)
        {
            return Create(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Ingredients/{name}.prefab"))
                .GetComponent<Ingredient>();
        }

        /// <summary>Instantiated as in the game. Unity doesn't call Awake outside Play Mode, so the test does.</summary>
        private GameObject Create(GameObject prefab)
        {
            var item = Object.Instantiate(prefab);
            _created.Add(item);
            foreach (var part in item.GetComponentsInChildren<Interactable>(true)) Call(part, "Awake");
            return item;
        }

        private Ingredient Create(Ingredient prefab)
        {
            return Create(prefab.gameObject).GetComponent<Ingredient>();
        }

        private IEnumerable<T> InScene<T>() where T : Component
        {
            return _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
        }

        private static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, Private).SetValue(target, value);
        }

        private static void Call(object target, string name, params object[] arguments)
        {
            target.GetType().GetMethod(name, Private).Invoke(target, arguments);
        }
    }
}
