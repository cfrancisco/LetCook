using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Undercooked.Tests
{
    /// <summary>
    /// The two settings of MenuPanelUI.prefab that the emojigrid data depends on. They live in the
    /// prefab and not in the code, so a change in the Editor could break them without any error.
    /// </summary>
    public class MenuPanelPrefabTests
    {
        private const string PrefabPath = "Assets/Prefabs/UI/MenuPanelUI.prefab";

        private GameObject _prefab;

        [SetUp]
        public void SetUp()
        {
            _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(_prefab, PrefabPath);
        }

        [Test]
        public void EmojiGridAreaIsTheOneUsedInTheConversionTests()
        {
            // EmojiGridHandler is outside the Undercooked assembly, so it is found by name.
            var handler = _prefab.GetComponentsInChildren<MonoBehaviour>(true)
                .Single(c => c != null && c.GetType().Name == "EmojiGridHandler");

            Assert.AreEqual(new Rect(500f, 175f, 550f, 550f),
                new SerializedObject(handler).FindProperty("bounds").rectValue);
        }

        [Test]
        public void EmojiGridSendButtonOpensTheQuestionnaire()
        {
            var buttons = _prefab.GetComponentsInChildren<Button>(true)
                .Where(b => Enumerable.Range(0, b.onClick.GetPersistentEventCount())
                    .Any(i => b.onClick.GetPersistentMethodName(i) == "HandleGoToRoundQuestions"))
                .Select(b => b.name)
                .ToArray();

            CollectionAssert.AreEqual(new[] { "SendEmojiGridButton" }, buttons);
        }

        [Test]
        public void TestPhaseButtonStartsATestPhase()
        {
            var button = _prefab.GetComponentsInChildren<Button>(true).Single(b => b.name == "StartGameButton");

            Assert.AreEqual("HandleStartTestPhaseButton", button.onClick.GetPersistentMethodName(0));
            Assert.AreEqual("Iniciar fase aleatória", button.GetComponentInChildren<TMPro.TextMeshProUGUI>(true).text);
        }
    }
}
