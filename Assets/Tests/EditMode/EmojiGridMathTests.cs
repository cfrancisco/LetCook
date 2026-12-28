using NUnit.Framework;
using UnityEngine;

namespace Undercooked.Tests
{
    /// <summary>
    /// Emojigrid conversion from a design-space point (1920x1080) to the recorded -50..50 value.
    /// The grid area is the one serialized on EmojiGridHandler in MenuPanelUI.prefab.
    /// </summary>
    public class EmojiGridMathTests
    {
        // MenuPanelUI.prefab > EmojiGridHandler.bounds
        private static readonly Rect Grid = new Rect(500f, 175f, 550f, 550f);

        [TestCase(500f, 175f, -50, -50, TestName = "Bottom-left corner is (-50, -50)")]
        [TestCase(1050f, 175f, 50, -50, TestName = "Bottom-right corner is (50, -50)")]
        [TestCase(500f, 725f, -50, 50, TestName = "Top-left corner is (-50, 50)")]
        [TestCase(1050f, 725f, 50, 50, TestName = "Top-right corner is (50, 50)")]
        [TestCase(775f, 450f, 0, 0, TestName = "Center is (0, 0)")]
        public void CornersAndCenter(float x, float y, int expectedX, int expectedY)
        {
            Assert.AreEqual(new Vector2Int(expectedX, expectedY), EmojiGridMath.ToGridValue(Grid, new Vector2(x, y)));
        }

        // Y must use the whole height of the grid, the same way X uses the whole width.
        [TestCase(0.1f, -40)]
        [TestCase(0.25f, -25)]
        [TestCase(0.5f, 0)]
        [TestCase(0.75f, 25)]
        [TestCase(0.9f, 40)]
        public void BothAxesSpanTheWholeGrid(float fraction, int expected)
        {
            var point = new Vector2(Grid.xMin + fraction * Grid.width, Grid.yMin + fraction * Grid.height);

            Assert.AreEqual(new Vector2Int(expected, expected), EmojiGridMath.ToGridValue(Grid, point));
        }

        [TestCase(775f, 450f, TestName = "Center is on the grid")]
        [TestCase(500f, 175f, TestName = "Bottom-left corner is on the grid")]
        [TestCase(1049f, 724f, TestName = "Point just inside the top-right corner is on the grid")]
        public void PointsOnTheGridAreAccepted(float x, float y)
        {
            Assert.IsTrue(EmojiGridMath.IsOnGrid(Grid, new Vector2(x, y)));
        }

        [TestCase(499f, 450f, TestName = "Left of the grid is rejected")]
        [TestCase(1051f, 450f, TestName = "Right of the grid is rejected")]
        [TestCase(775f, 174f, TestName = "Below the grid is rejected")]
        [TestCase(775f, 726f, TestName = "Above the grid is rejected")]
        [TestCase(0f, 0f, TestName = "Screen corner is rejected")]
        public void PointsOutsideTheGridAreRejected(float x, float y)
        {
            Assert.IsFalse(EmojiGridMath.IsOnGrid(Grid, new Vector2(x, y)));
        }

        [Test]
        public void RoundWithoutClickIsRecordedAsNA()
        {
            Assert.AreEqual("NA;NA;", EmojiGridMath.ToCsvCells(false, 12f, -30f));
        }

        [Test]
        public void RoundWithClickIsRecordedAsNumbers()
        {
            Assert.AreEqual("-25;40;", EmojiGridMath.ToCsvCells(true, -25f, 40f));
            Assert.AreEqual("0;0;", EmojiGridMath.ToCsvCells(true, 0f, 0f));
        }

        [Test]
        public void DatabaseUsesTheSameNoAnswerValue()
        {
            Assert.AreEqual("NA", DatabaseToCsv.EmojiGridNoAnswer);
        }
    }
}
