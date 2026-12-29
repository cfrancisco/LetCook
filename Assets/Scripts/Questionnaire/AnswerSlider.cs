using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Undercooked.Questionnaire
{
    /// <summary>
    /// Slider that counts as answered only after the participant clicks or drags it.
    /// Until then its handle is hidden, so no value appears preselected.
    /// </summary>
    public class AnswerSlider : Slider
    {
        public bool Answered { get; private set; }
        public Action onAnswered;

        private float _handleWidth;

        public void SetAnswered(bool answered)
        {
            Answered = answered;
            if (handleRect != null)
            {
                // While hidden the handle has no width. Otherwise a first click near the middle
                // would "grab" the invisible handle and record the middle, not the clicked point.
                if (handleRect.sizeDelta.x > 0f)
                {
                    _handleWidth = handleRect.sizeDelta.x;
                }
                handleRect.sizeDelta = new Vector2(answered ? _handleWidth : 0f, handleRect.sizeDelta.y);

                var image = handleRect.GetComponent<Image>();
                if (image != null)
                {
                    image.enabled = answered;
                }
            }
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            if (eventData.button == PointerEventData.InputButton.Left && interactable && !Answered)
            {
                SetAnswered(true);
                onAnswered?.Invoke();
            }
        }
    }
}
