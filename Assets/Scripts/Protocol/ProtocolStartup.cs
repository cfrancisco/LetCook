using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Undercooked.Protocol
{
    /// <summary>
    /// Checks the configuration as soon as the game opens. If it is invalid, the game doesn't
    /// start: the scene is switched off and a screen lists what has to be fixed.
    /// </summary>
    public static class ProtocolStartup
    {
        private const int MaxProblemsOnScreen = 12;

        // After the scene is loaded but before any Start(), so nothing has begun yet.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Check()
        {
            var result = ProtocolSession.Result;
            foreach (var warning in result.Warnings)
            {
                Debug.LogWarning("[Protocol] " + warning);
            }

            if (result.IsValid)
            {
                Debug.Log("[Protocol] Study " + result.Config.StudyCode + ", version " + result.Config.ConfigVersion +
                          " (" + (ProtocolSession.LinkName ?? "embedded") + "), " + result.Config.Phases.Count + " phases.");
                return;
            }

            foreach (var problem in result.Problems)
            {
                Debug.LogError("[Protocol] " + problem);
            }
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                root.SetActive(false);
            }
            ShowProblems(result.Problems);
        }

        public static string BuildMessage(IReadOnlyList<string> problems)
        {
            var text = new StringBuilder("O jogo não vai começar. Avise o pesquisador responsável.\n\n");
            for (int i = 0; i < problems.Count && i < MaxProblemsOnScreen; i++)
            {
                text.Append("• ").Append(problems[i]).Append('\n');
            }
            if (problems.Count > MaxProblemsOnScreen)
            {
                text.Append("• e mais ").Append(problems.Count - MaxProblemsOnScreen).Append(" (a lista completa está no console)");
            }
            return text.ToString().TrimEnd('\n');
        }

        /// <summary>Built from code, like the credits. It has no button: there is nothing to continue to.</summary>
        public static GameObject ShowProblems(IReadOnlyList<string> problems)
        {
            var screen = new GameObject("ProtocolProblems");

            // The cameras of the scene are off, and without a camera the browser would keep the last image.
            var camera = screen.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.13f, 0.10f, 1f);
            camera.cullingMask = 0;

            var canvasObject = new GameObject("Canvas", typeof(RectTransform));
            canvasObject.transform.SetParent(screen.transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 2000;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0f; // same as the game's canvases

            AddText(canvasObject.transform, "Title", "A configuração da sessão tem um problema", 56f, FontStyles.Bold,
                TextAlignmentOptions.Center, new Vector2(0f, 420f), new Vector2(1600f, 100f));
            var body = AddText(canvasObject.transform, "Body", BuildMessage(problems), 34f, FontStyles.Normal,
                TextAlignmentOptions.TopLeft, new Vector2(0f, -60f), new Vector2(1600f, 800f));
            body.enableAutoSizing = true;
            body.fontSizeMin = 18f;
            body.fontSizeMax = 34f;
            return screen;
        }

        private static TextMeshProUGUI AddText(Transform parent, string name, string text, float size, FontStyles style,
            TextAlignmentOptions alignment, Vector2 position, Vector2 boxSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = boxSize;
            rect.anchoredPosition = position;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.richText = false; // the message quotes the file
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.color = new Color(1f, 0.97f, 0.9f, 1f);
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
