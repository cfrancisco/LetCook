using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;

namespace Undercooked.UI
{
    public class NotificationUI : MonoBehaviour
    {
        private static TextMeshProUGUI _text;
        
        private void Awake()
        {
            _text = GetComponentInChildren<TextMeshProUGUI>();
            
            #if UNITY_EDITOR
                Assert.IsNotNull(_text);
            #endif
        }

        public static async Task DisplayCenterNotificationAsync(
            string textToDisplay, Color outlineColor, float timeToDisplayInSeconds = 2f)
        {

            // The static reference can point to a destroyed text from a previous scene.
            if (_text == null)
            {
                Debug.LogWarning("[NotificationUI] Text reference was destroyed; looking it up again.");
                _text = FindAnyObjectByType<NotificationUI>()?.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            // The player left the phase: the other scene has nowhere to show the message. In the
            // browser, using the missing text would stop the whole game.
            if (_text == null) return;

            var text = _text;
            text.text = textToDisplay;
            text.outlineColor = outlineColor;
            await Awaitable.WaitForSecondsAsync(timeToDisplayInSeconds);
            if (text != null) text.text = string.Empty;
        }
    }
    
}
