using System;

namespace Undercooked.Protocol
{
    /// <summary>
    /// The configuration named in the link of the game, as in "?config=configuracao-adriana-1".
    /// The page downloads the file before the game opens (config-link.js in the WebGL template),
    /// so here it is only read.
    /// </summary>
    public static class ProtocolLink
    {
        private const string Parameter = "config";
        private const string TestParameter = "teste";

        /// <summary>
        /// The name, in the link, of what a researcher is editing in the configuration page and has
        /// not published. Published names start with "configuracao-", so none can be this one.
        /// </summary>
        public const string Draft = "rascunho";

        /// <summary>Null when the link has no configuration, which means the embedded one.</summary>
        public static string NameIn(string url) => ValueIn(url, Parameter);

        /// <summary>
        /// True in the link a researcher uses to try a configuration, as in
        /// "?config=configuracao-adriana-1&amp;teste=1". Only there, or without any configuration,
        /// the start screen has the button "Iniciar fase aleatória".
        /// </summary>
        public static bool IsTestIn(string url) => ValueIn(url, TestParameter) == "1";

        /// <summary>Null when the link doesn't have the parameter, "" when it has no value.</summary>
        private static string ValueIn(string url, string parameter)
        {
            if (string.IsNullOrEmpty(url)) return null;
            url = url.Split('#')[0];
            int start = url.IndexOf('?');
            if (start < 0) return null;
            foreach (var pair in url.Substring(start + 1).Split('&'))
            {
                var parts = pair.Split(new[] { '=' }, 2);
                if (parts[0] == parameter) return parts.Length == 2 ? Uri.UnescapeDataString(parts[1]) : "";
            }
            return null;
        }

        /// <summary>
        /// The configuration of a link with a name. Without the text it is invalid: playing the
        /// default instead would mix up the conditions of the study.
        /// </summary>
        public static ProtocolReadResult Read(string name, string text)
        {
            if (!string.IsNullOrWhiteSpace(text)) return ProtocolReader.Read(text);
            return new ProtocolReadResult(null,
                new[] { "A configuração do link (" + name + ") não chegou ao jogo. Recarregue a página." }, new string[0]);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern string LetsCook_ConfigFromPage();

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern string LetsCook_DraftTimeFromPage();

        public static string TextFromPage() => LetsCook_ConfigFromPage();

        /// <summary>When the draft was left by the page, as in "01/01 às 21:32".</summary>
        public static string DraftTimeFromPage() => LetsCook_DraftTimeFromPage();
#else
        public static string TextFromPage() => null;
        public static string DraftTimeFromPage() => null;
#endif
    }
}
