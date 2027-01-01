using System.Linq;
using NUnit.Framework;
using TMPro;
using Undercooked.UI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Undercooked.Tests
{
    /// <summary>
    /// The version in the corner of the start screen. The position is checked in the Menu scene,
    /// because the scene moves some of the prefab's buttons.
    /// </summary>
    public class VersionInfoTests
    {
        private const string MenuScenePath = "Assets/Scenes/Menu.unity";

        // Longer than any version the CD workflow should produce for years.
        private const string LongLabel = "v10.10.10.99999-teste";

        private Scene _scene;

        [TearDown]
        public void TearDown()
        {
            if (_scene.IsValid())
            {
                EditorSceneManager.ClosePreviewScene(_scene);
            }
        }

        [Test]
        public void VersionInTheProjectIsMarkedAsDevelopment()
        {
            // The CD workflow swaps "-dev" for the build number. Without it, a build made on
            // someone's computer would look like a published one.
            StringAssert.IsMatch(@"^\d+(\.\d+)*-dev$", Application.version);
            Assert.AreEqual("v" + Application.version, VersionInfo.Label);
        }

        [Test]
        public void VersionIsOnTheStartScreenWithoutCoveringAnything()
        {
            _scene = EditorSceneManager.OpenPreviewScene(MenuScenePath);

            var version = _scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<VersionInfo>(false))
                .Single();
            var text = version.GetComponent<TextMeshProUGUI>();
            var canvas = version.GetComponentInParent<Canvas>().rootCanvas;

            // The 1920x1080 design size the CanvasScaler gives the canvas in the game (16:9).
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            var canvasRect = (RectTransform)canvas.transform;
            canvasRect.localScale = Vector3.one;
            canvasRect.sizeDelta = new Vector2(1920f, 1080f);

            var label = RectInCanvas(canvasRect, text.rectTransform);
            Assert.IsTrue(canvasRect.rect.Contains(label.min) && canvasRect.rect.Contains(label.max),
                $"{label} is outside the screen {canvasRect.rect}");

            text.text = LongLabel;
            Assert.LessOrEqual(text.GetPreferredValues(LongLabel).x, label.width, "long version does not fit");
            Assert.IsTrue(text.font.HasCharacters(LongLabel + "dev"), "characters missing from the font");
            Assert.IsFalse(text.raycastTarget, "the text must not take clicks");

            var buttons = version.transform.parent.GetComponentsInChildren<Button>(false);
            Assert.IsNotEmpty(buttons);
            foreach (var button in buttons)
            {
                var area = RectInCanvas(canvasRect, (RectTransform)button.transform);
                Assert.IsFalse(label.Overlaps(area), $"{label} covers {button.name} {area}");
            }
        }

        private static Rect RectInCanvas(RectTransform canvas, RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 min = canvas.InverseTransformPoint(corners[0]);
            Vector2 max = canvas.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
