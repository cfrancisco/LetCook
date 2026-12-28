using UnityEngine;

namespace Undercooked
{
    /// <summary>
    /// Converts the mouse position into "design space": the 1920x1080 screen on which the
    /// emojigrid and SAM clickable areas were measured (origin at the bottom-left corner,
    /// like Input.mousePosition).
    ///
    /// Those areas used to be compared directly against Input.mousePosition, in screen pixels.
    /// That only worked at 1920x1080: at any other resolution the UI is scaled by the
    /// CanvasScaler but the fixed pixel areas are not, so the clickable area no longer matched
    /// the drawn grid. Going through the root Canvas makes the same point on the grid give the
    /// same value at 1280x720, 1920x1080 or 3840x2160.
    /// </summary>
    public static class DesignSpaceInput
    {
        /// <summary>Reference resolution of the game's CanvasScalers and of the old measurements.</summary>
        public static readonly Vector2 DesignResolution = new Vector2(1920f, 1080f);

        /// <summary>
        /// Converts a screen point into design space using the root Canvas of
        /// <paramref name="insideCanvas"/>. Returns false if the component is not under a Canvas.
        /// </summary>
        public static bool TryScreenToDesign(Component insideCanvas, Vector2 screenPoint, out Vector2 designPoint)
        {
            designPoint = Vector2.zero;

            var canvas = insideCanvas.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                return false;
            }

            canvas = canvas.rootCanvas;
            var canvasRect = (RectTransform)canvas.transform;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRect, screenPoint, CameraFor(canvas), out Vector2 local))
            {
                return false;
            }

            // "local" is in canvas units with its origin at the canvas pivot. Move the origin to
            // the canvas center, then to the bottom-left corner of the design screen.
            // With the game locked to 16:9 the canvas is always 1920x1080 units.
            designPoint = local - canvasRect.rect.center + DesignResolution * 0.5f;
            return true;
        }

        /// <summary>Moves a UI element under a screen point, at any resolution.</summary>
        public static void MoveToScreenPoint(Transform target, Vector2 screenPoint)
        {
            var canvas = target.GetComponentInParent<Canvas>();
            var parentRect = target.parent as RectTransform;

            if (canvas != null && parentRect != null &&
                RectTransformUtility.ScreenPointToWorldPointInRectangle(
                    parentRect, screenPoint, CameraFor(canvas.rootCanvas), out Vector3 world))
            {
                target.SetPositionAndRotation(world, Quaternion.identity);
                return;
            }

            // Previous behaviour (Screen Space - Overlay canvas).
            target.SetPositionAndRotation(screenPoint, Quaternion.identity);
        }

        private static Camera CameraFor(Canvas canvas)
        {
            return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        }
    }
}
