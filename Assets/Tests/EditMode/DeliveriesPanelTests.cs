using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using TMPro;
using Undercooked.Data;
using Undercooked.Managers;
using Undercooked.Model;
using Undercooked.Protocol;
using Undercooked.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Undercooked.Tests
{
    /// <summary>The panel of the last deliveries, from the delivery to the numbers on the screen.</summary>
    public class DeliveriesPanelTests
    {
        private readonly List<Object> _created = new List<Object>();
        private TextMeshProUGUI _phaseName;

        [SetUp]
        public void SetUp()
        {
            RecentDeliveries.Clear();
            var hud = new GameObject("HUD", typeof(RectTransform));
            _created.Add(hud);
            _phaseName = new GameObject("PhaseName", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            _phaseName.transform.SetParent(hud.transform, false);
            new GameObject("Menu", typeof(RectTransform)).transform.SetParent(hud.transform, false);
        }

        [TearDown]
        public void TearDown()
        {
            RecentDeliveries.Clear();
            foreach (var item in _created.Where(i => i != null)) Object.DestroyImmediate(item);
            _created.Clear();
        }

        [Test]
        public void CountsOnlyTheLastDeliveries()
        {
            Deliver(IngredientType.Tomato, 3);
            Deliver(IngredientType.Onion, 2);
            Deliver(IngredientType.Tomato, 1);

            Assert.AreEqual(4, RecentDeliveries.CountOf(IngredientType.Tomato, 30), "Fewer than 30: all of them");
            Assert.AreEqual(2, RecentDeliveries.CountOf(IngredientType.Onion, 30));
            Assert.AreEqual(2, RecentDeliveries.CountOf(IngredientType.Tomato, 4), "The first two are already out");
            Assert.AreEqual(2, RecentDeliveries.CountOf(IngredientType.Onion, 4));
            Assert.AreEqual(1, RecentDeliveries.CountOf(IngredientType.Tomato, 1));
            Assert.AreEqual(0, RecentDeliveries.CountOf(IngredientType.Onion, 1));
        }

        [Test]
        public void NumbersFollowTheDeliveries()
        {
            Deliver(IngredientType.Onion, 1); // in a phase before this one
            var panel = DeliveriesPanelUI.Show(_phaseName, _phaseName.font, 3, false);
            Call(panel, "OnEnable"); // Unity only calls it in Play Mode
            AssertNumbers(panel, tomato: 0, onion: 1);

            Deliver(IngredientType.Tomato, 2);
            AssertNumbers(panel, tomato: 2, onion: 1);

            Deliver(IngredientType.Tomato, 1);
            AssertNumbers(panel, tomato: 3, onion: 0);

            Call(panel, "OnDisable");
            Deliver(IngredientType.Tomato, 1); // the panel of a closed kitchen is not touched
        }

        [Test]
        public void ADeliveredOrderIsCountedByItsDish()
        {
            using (var results = new TemporaryResults())
            {
                results.Database.HandleOrderDelivered(OrderOf("OrderData_TomatoSoup"), 0);
                results.Database.HandleOrderDelivered(OrderOf("OrderData_OnionSoup"), 0);
                results.Database.HandleOrderDelivered(OrderOf("OrderData_OnionSoup"), 0);
            }

            Assert.AreEqual(1, RecentDeliveries.CountOf(IngredientType.Tomato, 30));
            Assert.AreEqual(2, RecentDeliveries.CountOf(IngredientType.Onion, 30));
        }

        [Test]
        public void NextParticipantStartsFromZero()
        {
            using (new TemporaryResults())
            {
                Deliver(IngredientType.Tomato, 5);

                SessionEnding.EndSessionAndCloseCredits();

                Assert.AreEqual(0, RecentDeliveries.CountOf(IngredientType.Tomato, 30));
            }
        }

        [Test]
        public void HasOnlyTheTitleTheIconsAndTheNumbers()
        {
            var panel = DeliveriesPanelUI.Show(_phaseName, _phaseName.font, 30, false);

            CollectionAssert.AreEquivalent(new[] { "Últimas 30 entregas", "0", "0" },
                panel.GetComponentsInChildren<TextMeshProUGUI>().Select(t => t.text).ToArray());
            CollectionAssert.AreEqual(new[] { "IconTomato", "IconOnion" },
                panel.GetComponentsInChildren<Image>().Where(i => i.sprite != null).Select(i => i.sprite.name).ToArray());
            Assert.AreEqual(1, panel.transform.GetSiblingIndex(), "Over the phase name, under the menus");
        }

        [Test]
        public void LettuceHasItsOwnNumber()
        {
            var panel = DeliveriesPanelUI.Show(_phaseName, _phaseName.font, 30, true);

            Assert.AreEqual("0", panel.TextOf(IngredientType.Lettuce));
            CollectionAssert.AreEqual(new[] { "IconTomato", "IconOnion", "IconLettuce" },
                panel.GetComponentsInChildren<Image>().Where(i => i.sprite != null).Select(i => i.sprite.name).ToArray());
        }

        [Test]
        public void LettuceStaysInAPhaseWithoutItWhileItIsAmongTheLastDeliveries()
        {
            Deliver(IngredientType.Lettuce, 1);
            Assert.AreEqual("1", DeliveriesPanelUI.Show(_phaseName, _phaseName.font, 2, false).TextOf(IngredientType.Lettuce));

            Deliver(IngredientType.Tomato, 2);
            Assert.AreEqual(2, DeliveriesPanelUI.Show(_phaseName, _phaseName.font, 2, false).GetComponentsInChildren<Image>()
                .Count(i => i.sprite != null), "Only tomato and onion");
        }

        [Test]
        public void PanelIsInTheCornerAndThePhaseNameRightUnderIt()
        {
            ((RectTransform)_phaseName.transform.parent).sizeDelta = new Vector2(1920f, 1080f);

            var panel = (RectTransform)DeliveriesPanelUI.Show(_phaseName, _phaseName.font, 30, true).transform;

            var corners = new Vector3[4]; // from the bottom left one, clockwise
            panel.GetWorldCorners(corners);
            Assert.Less(Vector2.Distance(new Vector2(960f - 16f, 540f - 16f), corners[2]), 0.1f);
            Assert.Greater(corners[0].x, -960f + 5 * 190f, "Five order cards fit on the left");
            float left = corners[0].x, bottom = corners[0].y;
            _phaseName.rectTransform.GetWorldCorners(corners);
            Assert.AreEqual(left, corners[0].x, 0.1f);
            Assert.That(corners[1].y - bottom, Is.InRange(0f, 10f));
        }

        [Test]
        public void PanelIsOffByDefaultAndReadFromTheConfiguration()
        {
            var json = JObject.Parse(ProtocolReaderTests.EmbeddedText());
            Assert.IsNull(ProtocolReader.Read(json.ToString()).Config.LastDeliveriesPanel);

            json["lastDeliveriesPanel"]["enabled"] = true;
            json["lastDeliveriesPanel"]["size"] = 12;
            Assert.AreEqual(12, ProtocolReader.Read(json.ToString()).Config.LastDeliveriesPanel);
        }

        private static void Deliver(IngredientType dish, int times)
        {
            for (int i = 0; i < times; i++) RecentDeliveries.Add(dish);
        }

        private static void AssertNumbers(DeliveriesPanelUI panel, int tomato, int onion)
        {
            Assert.AreEqual(tomato.ToString(), panel.TextOf(IngredientType.Tomato));
            Assert.AreEqual(onion.ToString(), panel.TextOf(IngredientType.Onion));
        }

        private static void Call(DeliveriesPanelUI panel, string name)
        {
            typeof(DeliveriesPanelUI).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(panel, null);
        }

        private Order OrderOf(string data)
        {
            var order = new GameObject("Order").AddComponent<Order>();
            _created.Add(order.gameObject);
            order.Setup(Resources.Load<OrderData>(data), new OrderExpiration(false, 40f, 10));
            return order;
        }
    }
}
