using System;
using UnityEngine;

namespace Undercooked.Protocol
{
    /// <summary>
    /// The configuration of the session being played: the one named in the link (ProtocolLink) or,
    /// without a name, the file embedded in the build (Assets/Resources/protocol-default.json).
    /// </summary>
    public static class ProtocolSession
    {
        public const string EmbeddedFile = "protocol-default";

        private static ProtocolReadResult _result;

        /// <summary>The result of reading the configuration; reads it the first time.</summary>
        public static ProtocolReadResult Result => _result ??= ReadFor(Application.absoluteURL, ProtocolLink.TextFromPage);

        /// <summary>The name in the link of the game. Null when the embedded file is used.</summary>
        public static string LinkName { get; private set; }

        /// <summary>
        /// Throws if the configuration is invalid: the game doesn't start then (ProtocolStartup),
        /// and no code may go on with made up values.
        /// </summary>
        public static ProtocolConfig Config =>
            Result.Config ?? throw new InvalidOperationException(
                "Configuração inválida: " + string.Join(" | ", Result.Problems));

        /// <summary>The address is empty in the Editor, which plays the embedded file.</summary>
        public static ProtocolReadResult ReadFor(string address, Func<string> textFromPage)
        {
            LinkName = ProtocolLink.NameIn(address);
            return LinkName == null ? ReadEmbedded() : ProtocolLink.Read(LinkName, textFromPage());
        }

        public static ProtocolReadResult ReadEmbedded()
        {
            var file = Resources.Load<TextAsset>(EmbeddedFile);
            return ProtocolReader.Read(file != null ? file.text : null);
        }

        /// <summary>Replaces the configuration. Only before the session starts: it can't change halfway.</summary>
        public static void Use(ProtocolReadResult result, string linkName = null)
        {
            _result = result;
            LinkName = linkName;
        }

        // Entering Play Mode without a domain reload keeps static fields.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            _result = null;
            LinkName = null;
        }
    }
}
