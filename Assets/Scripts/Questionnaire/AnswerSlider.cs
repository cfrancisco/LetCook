using System;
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

        public void SetAnswered(bool answered)
        {
            Answered = answered;
            if (handleRect != null)
            {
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
