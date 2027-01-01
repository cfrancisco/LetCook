using UnityEngine;
using UnityEngine.Assertions;


namespace Undercooked
{
    public class EmojiGridHandler : MonoBehaviour
    {
        [Header("Mood")]
        [SerializeField] private GameObject _joystickMood;

        // Clickable area of the emojigrid in design space (1920x1080, origin bottom-left).
        // These values were measured on a 1920x1080 screen. The mouse is converted to the same
        // space by DesignSpaceInput, so the area follows the drawn grid at any resolution.
        [SerializeField] private Rect bounds;

        void Awake()
        {
            Assert.IsNotNull(_joystickMood);
        }
        // Start is called before the first frame update

        private void Start()
        {
            Debug.Log("[EmojiGridHandler] Open EmojiGrid Box.");
            Time.timeScale = 1;
        }

        // Update is called once per frame
        private void Update()
        {
            Vector2 screenPoint = Input.mousePosition;
            bool overGrid = DesignSpaceInput.TryScreenToDesign(this, screenPoint, out Vector2 designPoint)
                            && EmojiGridMath.IsOnGrid(bounds, designPoint);

            PointerCursor.SetHover(this, overGrid);

            if (overGrid && Input.GetMouseButton(0))
            {
                DesignSpaceInput.MoveToScreenPoint(this._joystickMood.transform, screenPoint);
                bool firstClick = !DatabaseToCsv.GetInstance().hasEmojiGridAnswer;
                DatabaseToCsv.GetInstance().setLastEmojiGrid(ToGridValue(designPoint));
                if (firstClick) UI.MenuPanelUI.RefreshEmojiGridSendButton();
            }
        }

        private void OnDisable()
        {
            PointerCursor.SetHover(this, false);
        }

        /// <summary>
        /// Emojigrid answer from -50 to 50 on each axis, relative to the grid's own area.
        /// The math lives in EmojiGridMath so it can be unit tested.
        /// </summary>
        public Vector2Int ToGridValue(Vector2 designPoint)
        {
            return EmojiGridMath.ToGridValue(bounds, designPoint);
        }
    }
}
