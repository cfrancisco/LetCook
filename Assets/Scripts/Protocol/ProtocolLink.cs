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

        /// <summary>Null when the link has no configuration, which means the embedded one.</summary>
        public static string NameIn(string url)
        {
            if (string.IsNullOrEmpty(url)) return null;
            url = url.Split('#')[0];
            int start = url.IndexOf('?');
            if (start < 0) return null;
            foreach (var pair in url.Substring(start + 1).Split('&'))
            {
                var parts = pair.Split(new[] { '=' }, 2);
                if (parts[0] == Parameter) return parts.Length == 2 ? Uri.UnescapeDataString(parts[1]) : "";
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

        public static string TextFromPage() => LetsCook_ConfigFromPage();
#else
        public static string TextFromPage() => null;
#endif
    }
}
