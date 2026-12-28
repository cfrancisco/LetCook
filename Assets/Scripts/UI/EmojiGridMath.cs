using UnityEngine;

namespace Undercooked
{
    /// <summary>
    /// Pure emojigrid math, kept apart from EmojiGridHandler so it can be unit tested without a scene.
    /// All points are in design space (1920x1080, origin bottom-left), see DesignSpaceInput.
    /// </summary>
    public static class EmojiGridMath
    {
        /// <summary>
        /// True when the point is on the grid's clickable area. Uses Rect.Contains, so the left and
        /// bottom edges count as inside and the right and top edges as outside.
        /// </summary>
        public static bool IsOnGrid(Rect gridBounds, Vector2 designPoint)
        {
            return gridBounds.Contains(designPoint);
        }

        /// <summary>
        /// Emojigrid answer from -50 to 50 on each axis, relative to the grid's own area:
        /// 0 is the center, -50 the left/bottom edge, 50 the right/top edge.
        /// It does not depend on the screen resolution.
        /// </summary>
        public static Vector2Int ToGridValue(Rect gridBounds, Vector2 designPoint)
        {
            return new Vector2Int(ToAxisValue(designPoint.x, gridBounds.xMin, gridBounds.width),
                                  ToAxisValue(designPoint.y, gridBounds.yMin, gridBounds.height));
        }

        /// <summary>
        /// The two CSV cells for a round: "x;y;" when the participant clicked the grid,
        /// "NA;NA;" when they did not.
        /// </summary>
        public static string ToCsvCells(bool hasAnswer, float x, float y)
        {
            if (!hasAnswer)
            {
                return NoAnswer + ";" + NoAnswer + ";";
            }
            return x.ToString("0") + ";" + y.ToString("0") + ";";
        }

        /// <summary>Recorded instead of numbers when a round ends without a click on the grid.</summary>
        public const string NoAnswer = "NA";

        private static int ToAxisValue(float value, float min, float size)
        {
            float percent = Mathf.Clamp01((value - min) / size) * 100f;
            return System.Convert.ToInt32(percent) - 50;
        }
    }
}
