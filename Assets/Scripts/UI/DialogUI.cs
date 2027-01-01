using System;
using TMPro;
using Undercooked.Questionnaire;
using UnityEngine;
using UnityEngine.UI;

namespace Undercooked.UI
{
    /// <summary>
    /// A message over the game with one or two buttons, such as the warning of the "Sair" button.
    /// It works with the game paused (Time.timeScale = 0).
    /// </summary>
    public class DialogUI : MonoBehaviour
    {
        private static readonly Color ShadeColor = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color BoxColor = new Color(0.16f, 0.13f, 0.10f, 1f);
        private static readonly Color ButtonColor = new Color(0.29f, 0.24f, 0.18f, 1f);

        private static DialogUI _open;

        public static bool IsOpen => _open != null;

        /// <summary>
        /// onConfirm runs when the first button is pressed. The second one only closes the message
        /// and exists only with a cancelLabel. buttonModel is a button of the game whose look is
        /// copied. Does nothing if a message is already open.
        /// </summary>
        public static void Open(string title, string message, string confirmLabel, Action onConfirm,
            string cancelLabel = null, Button buttonModel = null)
        {
            if (_open != null) return;

            _open = new GameObject("Dialog").AddComponent<DialogUI>();
            _open.Build(title, message, confirmLabel, onConfirm, cancelLabel, buttonModel);
        }

        private void OnDestroy()
        {
            if (_open == this) _open = null;
        }

        private void Build(string title, string message, string confirmLabel, Action onConfirm,
            string cancelLabel, Button buttonModel)
        {
            OverlayUI.AddCanvas(gameObject, 1200); // above the questionnaire (1000) and the credits (1100)

            var shade = OverlayUI.CreateImage("Shade", transform, ShadeColor);
            OverlayUI.Stretch(shade.rectTransform);
            var box = OverlayUI.CreateImage("Box", shade.transform, BoxColor);
            OverlayUI.Place(box.rectTransform, Vector2.zero, new Vector2(1200f, 620f));

            OverlayUI.CreateText("Title", box.transform, title, 52f, FontStyles.Bold, TextAlignmentOptions.Center,
                new Vector2(0f, 230f), new Vector2(1080f, 80f));
            OverlayUI.CreateText("Message", box.transform, message, 34f, FontStyles.Normal, TextAlignmentOptions.Center,
                new Vector2(0f, 45f), new Vector2(1040f, 270f));

            bool hasCancel = cancelLabel != null;
            AddButton("Confirm", box.transform, confirmLabel, hasCancel ? 270f : 0f, onConfirm, buttonModel);
            if (hasCancel) AddButton("Cancel", box.transform, cancelLabel, -270f, null, buttonModel);
        }

        private void AddButton(string name, Transform parent, string text, float x, Action onPressed, Button model)
        {
            var size = new Vector2(480f, 90f);
            var image = OverlayUI.CreateImage(name, parent, ButtonColor);
            OverlayUI.Place(image.rectTransform, new Vector2(x, -210f), size);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                Destroy(gameObject);
                onPressed?.Invoke();
            });

            var label = OverlayUI.CreateText("Label", image.transform, text, 34f, FontStyles.Bold,
                TextAlignmentOptions.Center, Vector2.zero, size);
            if (model != null) RoundQuestionnaireUI.CopyButtonLook(model, button, label);
            image.gameObject.AddComponent<HandCursor>();
        }
    }
}
