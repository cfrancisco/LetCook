using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Undercooked.Tests
{
    /// <summary>
    /// Things that live only in the scenes and in the font files, where a change in the Editor
    /// could break them without any error.
    /// </summary>
    public class SceneContentTests
    {
        private const string Kitchen = "Assets/Scenes/LevelTraining.unity";
        private const string PortugueseLetters = "áàâãçéêíóôõúüÁÀÂÃÇÉÊÍÓÔÕÚÜ";

        private Scene _scene;

        [TearDown]
        public void TearDown()
        {
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
        }

        [Test]
        public void ChefCannotCrossAnyPartOfTheMiddleCounter()
        {
            var collider = InScene<BoxCollider>(Kitchen).Single(c => c.name == "Middle (OneCollider)");

            Assert.IsTrue(collider.enabled && !collider.isTrigger);
            float left = collider.center.x - collider.size.x / 2f;
            float right = collider.center.x + collider.size.x / 2f;
            foreach (Transform piece in collider.transform)
            {
                Assert.That(piece.localPosition.x, Is.InRange(left + 0.5f, right - 0.5f), piece.name);
            }
        }

        [Test]
        public void TrainingDoesNotTellToWaitForAHelperWhoMayHaveRefused()
        {
            var tutorial = InScene<TutorialManager>(Kitchen).Single();

            // TutorialManager.Update has one step for each tip, in this order.
            Assert.AreEqual(11, tutorial.popUps.Length);
            var tips = tutorial.popUps.Select(tip => tip.GetComponent<TextMeshProUGUI>().text).ToArray();
            StringAssert.Contains("cortar o tomate", tips[3]);
            StringAssert.Contains("tomates cortados na panela", tips[4]);
        }

        /// <summary>
        /// A 3D model keeps the link to its material in the .meta file, which a search in scenes
        /// and prefabs does not see. Without the material the model shows up pink.
        /// </summary>
        [Test]
        public void EveryModelInTheBuildHasItsMaterials()
        {
            foreach (string model in BuildDependencies().Where(path => AssetImporter.GetAtPath(path) is ModelImporter))
            {
                string meta = File.ReadAllText(model + ".meta");
                foreach (Match link in Regex.Matches(meta, @"second: \{fileID: \d+, guid: (\w{32})"))
                {
                    string material = AssetDatabase.GUIDToAssetPath(link.Groups[1].Value);
                    Assert.IsTrue(File.Exists(material), $"{model} lost a material ({link.Groups[1].Value})");
                }
            }
        }

        /// <summary>
        /// Every scene uses the lighting baked for the TestScene, in a binary file.
        /// </summary>
        [TestCase("_comp_light.exr")]
        [TestCase("_comp_dir.png")]
        [TestCase("ReflectionProbe-0.exr")]
        public void BakedLightingIsInTheBuild(string file)
        {
            Assert.IsTrue(BuildDependencies().Any(path => path.EndsWith(file)), file);
        }

        private static string[] BuildDependencies()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            return AssetDatabase.GetDependencies(scenes, true);
        }

        [TestCase("Assets/Art/Fonts/Boogaloo/Boogaloo-Regular SDF.asset")]
        [TestCase("Assets/Fonts/MontSerrat-Black SDF.asset")]
        [TestCase("Assets/Fonts/Roboto/Roboto-Regular SDF.asset")]
        public void FontHasEveryPortugueseLetter(string path)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);

            Assert.IsTrue(font.HasCharacters(PortugueseLetters));
            Assert.AreEqual(font.atlasWidth, font.atlasTexture.width);
            Assert.AreEqual(font.atlasHeight, font.atlasTexture.height);
            foreach (char letter in PortugueseLetters)
            {
                var area = font.characterLookupTable[letter].glyph.glyphRect;
                Assert.Greater(area.width, 0, letter.ToString());
                Assert.LessOrEqual(area.x + area.width, font.atlasWidth, letter.ToString());
                Assert.LessOrEqual(area.y + area.height, font.atlasHeight, letter.ToString());
            }
        }

        [TestCase(Kitchen)]
        [TestCase("Assets/Scenes/SelectAssistant.unity")]
        [TestCase("Assets/Scenes/Menu.unity")]
        public void TextsOnlyUseLettersTheirFontHas(string scene)
        {
            foreach (var text in InScene<TextMeshProUGUI>(scene).Where(t => t.font != null))
            {
                if (text.font.atlasPopulationMode != AtlasPopulationMode.Static) continue;
                string letters = new string(text.text.Where(c => !char.IsControl(c)).ToArray());
                Assert.IsTrue(text.font.HasCharacters(letters), $"{text.name}: {text.text}");
            }
        }

        private IEnumerable<T> InScene<T>(string path) where T : Component
        {
            _scene = EditorSceneManager.OpenPreviewScene(path);
            return _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
        }
    }
}
