using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Undercooked
{
    /// <summary>
    /// Shows the hand cursor (see PointerCursor) while the mouse is over this button or slider.
    /// While it is disabled the normal cursor stays, because a click would do nothing. During a
    /// drag the hand stays even if the mouse leaves the slider.
    /// </summary>
    [DisallowMultipleComponent]
    public class HandCursor : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        private Selectable _selectable;
        private bool _inside;
        private bool _pressed;

        public void OnPointerEnter(PointerEventData eventData)
        {
            _inside = true;
            Refresh();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _inside = false;
            Refresh();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pressed = true;
            Refresh();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
            Refresh();
        }

        // The button can be enabled or disabled with the mouse already over it.
        private void Update()
        {
            if (_inside || _pressed)
            {
                Refresh();
            }
        }

        private void OnDisable()
        {
            _inside = false;
            _pressed = false;
            PointerCursor.SetHover(this, false);
        }

        private void Refresh()
        {
            if (_selectable == null)
            {
                _selectable = GetComponent<Selectable>();
            }
            bool clickable = _selectable == null || _selectable.IsInteractable();
            PointerCursor.SetHover(this, clickable && (_inside || _pressed));
        }
    }
}
