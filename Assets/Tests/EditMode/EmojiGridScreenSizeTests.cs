using NUnit.Framework;
using UnityEngine;

namespace Undercooked.Tests
{
    /// <summary>
    /// The same point of the grid must give the same recorded value at any screen size.
    ///
    /// In the game, the CanvasScaler keeps the UI canvas at 1920x1080 units whatever the screen
    /// (the game is locked to 16:9). These tests rebuild that situation without a scene: a canvas of
    /// 1920x1080 units seen by a camera that renders at the screen size under test. The mouse
    /// position then goes through the real DesignSpaceInput.TryScreenToDesign (and Unity's
    /// RectTransformUtility) and the real EmojiGridMath, as EmojiGridHandler.Update does.
    /// The CanvasScaler itself is not part of the test.
    /// </summary>
    public class EmojiGridScreenSizeTests
    {
        // MenuPanelUI.prefab > EmojiGridHandler.bounds
        private static readonly Rect Grid = new Rect(500f, 175f, 550f, 550f);

        private static readonly Vector2 Design = new Vector2(1920f, 1080f);

        // Positions inside the grid as a fraction of its size, and the value each one must give.
        private static readonly float[] Fractions = { 0.1f, 0.25f, 0.5f, 0.75f, 0.9f };
        private static readonly int[] Expected = { -40, -25, 0, 25, 40 };

        private GameObject _cameraObject;
        private GameObject _canvasObject;
        private RenderTexture _screen;
        private Component _gridInsideCanvas;

        [TearDown]
        public void TearDown()
        {
            if (_canvasObject != null) Object.DestroyImmediate(_canvasObject);
            if (_cameraObject != null) Object.DestroyImmediate(_cameraObject);
            if (_screen != null)
            {
                _screen.Release();
                Object.DestroyImmediate(_screen);
            }
        }

        [TestCase(960, 540)]
        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        [TestCase(3840, 2160)]
        public void SameGridPointGivesSameValueAtAnyScreenSize(int width, int height)
        {
            BuildScreen(width, height);

            for (int i = 0; i < Fractions.Length; i++)
            {
                for (int j = 0; j < Fractions.Length; j++)
                {
                    var designPoint = new Vector2(Grid.xMin + Fractions[i] * Grid.width,
                                                  Grid.yMin + Fractions[j] * Grid.height);
                    Vector2 screenPoint = DesignToScreen(designPoint, width, height);

                    Assert.IsTrue(DesignSpaceInput.TryScreenToDesign(_gridInsideCanvas, screenPoint, out Vector2 converted),
                        $"{width}x{height}: screen point {screenPoint} was not converted");
                    Assert.AreEqual(designPoint.x, converted.x, 0.01f, $"{width}x{height}: design X");
                    Assert.AreEqual(designPoint.y, converted.y, 0.01f, $"{width}x{height}: design Y");
                    Assert.IsTrue(EmojiGridMath.IsOnGrid(Grid, converted), $"{width}x{height}: {designPoint} should be on the grid");
                    Assert.AreEqual(new Vector2Int(Expected[i], Expected[j]), EmojiGridMath.ToGridValue(Grid, converted),
                        $"{width}x{height}: value at {designPoint}");
                }
            }
        }

        [TestCase(960, 540)]
        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        [TestCase(3840, 2160)]
        public void PointsOutsideTheGridAreRejectedAtAnyScreenSize(int width, int height)
        {
            BuildScreen(width, height);

            Vector2[] outside =
            {
                new Vector2(Grid.xMin - 2f, Grid.center.y),
                new Vector2(Grid.xMax + 2f, Grid.center.y),
                new Vector2(Grid.center.x, Grid.yMin - 2f),
                new Vector2(Grid.center.x, Grid.yMax + 2f),
            };

            foreach (var designPoint in outside)
            {
                Vector2 screenPoint = DesignToScreen(designPoint, width, height);

                Assert.IsTrue(DesignSpaceInput.TryScreenToDesign(_gridInsideCanvas, screenPoint, out Vector2 converted));
                Assert.IsFalse(EmojiGridMath.IsOnGrid(Grid, converted), $"{width}x{height}: {designPoint} should be rejected");
            }
        }

        private static Vector2 DesignToScreen(Vector2 designPoint, int width, int height)
        {
            return new Vector2(designPoint.x * width / Design.x, designPoint.y * height / Design.y);
        }

        /// <summary>A 1920x1080-unit canvas filling a camera that renders at width x height pixels.</summary>
        private void BuildScreen(int width, int height)
        {
            _screen = new RenderTexture(width, height, 0);

            _cameraObject = new GameObject("Test Camera");
            _cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = _cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = Design.y * 0.5f;
            camera.targetTexture = _screen;
            camera.aspect = (float)width / height;

            _canvasObject = new GameObject("Test Canvas", typeof(RectTransform));
            var canvas = _canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;

            var canvasRect = (RectTransform)_canvasObject.transform;
            canvasRect.pivot = new Vector2(0.5f, 0.5f);
            canvasRect.sizeDelta = Design;
            canvasRect.position = Vector3.zero;
            canvasRect.rotation = Quaternion.identity;
            canvasRect.localScale = Vector3.one;

            var grid = new GameObject("Test EmojiGrid", typeof(RectTransform));
            grid.transform.SetParent(canvasRect, false);
            _gridInsideCanvas = grid.transform;

            Assert.AreEqual(width, camera.pixelWidth, "camera width");
            Assert.AreEqual(height, camera.pixelHeight, "camera height");
        }
    }
}
