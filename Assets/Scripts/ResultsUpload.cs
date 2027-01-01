using System;
using System.Globalization;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Undercooked
{
    /// <summary>
    /// The results server, reached through the page (TemplateData/results-upload.js), which also
    /// keeps what could not be sent and tries again. Outside the browser nothing is ever sent.
    /// Contract: specs/001-config-geral-pesquisa/contracts/servidor.md.
    /// </summary>
    public static class ResultsUpload
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void LetsCook_SendResults(string levels, string config);

        [DllImport("__Internal")]
        private static extern void LetsCook_ShowCode(string code);

        [DllImport("__Internal")]
        private static extern void LetsCook_ShowEnd(string config, int finished);

        [DllImport("__Internal")]
        private static extern string LetsCook_LocalTime();

        private static readonly IPage Page = new BrowserPage();

        private sealed class BrowserPage : IPage
        {
            public void Send(string levels, string config) => LetsCook_SendResults(levels, config);
            public void ShowCode(string code) => LetsCook_ShowCode(code);
            public void ShowEnd(string config, bool finished) => LetsCook_ShowEnd(config, finished ? 1 : 0);
        }

        // The page knows the time zone of the computer for sure.
        public static string Now() => LetsCook_LocalTime();
#else
        private static readonly IPage Page = null;

        public static string Now() =>
            DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture);
#endif

        internal interface IPage
        {
            void Send(string levels, string config);
            void ShowCode(string code);
            void ShowEnd(string config, bool finished);
        }

        /// <summary>Set only by the automated tests.</summary>
        internal static IPage PageOverride;

        /// <summary>The two files of the session, whole, as the researcher downloads them.</summary>
        public static void Send(string levels, string config) => (PageOverride ?? Page)?.Send(levels, config);

        /// <summary>The code of the participant, before the first questionnaire.</summary>
        public static void ShowCode(string code) => (PageOverride ?? Page)?.ShowCode(code);

        /// <summary>
        /// Whether the answers arrived, the code and, if the session finished, the button of the
        /// questionnaire.
        /// </summary>
        public static void ShowEnd(string config, bool finished) => (PageOverride ?? Page)?.ShowEnd(config, finished);
    }
}
