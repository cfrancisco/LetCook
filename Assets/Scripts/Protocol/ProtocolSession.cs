using System;
using UnityEngine;

namespace Undercooked.Protocol
{
    /// <summary>
    /// The configuration of the session being played. For now it always comes from the file
    /// embedded in the build (Assets/Resources/protocol-default.json).
    /// </summary>
    public static class ProtocolSession
    {
        public const string EmbeddedFile = "protocol-default";

        private static ProtocolReadResult _result;

        /// <summary>The result of reading the configuration; reads the embedded file the first time.</summary>
        public static ProtocolReadResult Result => _result ??= ReadEmbedded();

        /// <summary>
        /// Throws if the configuration is invalid: the game doesn't start then (ProtocolStartup),
        /// and no code may go on with made up values.
        /// </summary>
        public static ProtocolConfig Config =>
            Result.Config ?? ReadEmbedded().Config ?? throw new InvalidOperationException(
                "Configuração inválida: " + string.Join(" | ", Result.Problems));

        public static ProtocolReadResult ReadEmbedded()
        {
            var file = Resources.Load<TextAsset>(EmbeddedFile);
            return ProtocolReader.Read(file != null ? file.text : null);
        }

        /// <summary>Replaces the configuration. Only before the session starts: it can't change halfway.</summary>
        public static void Use(ProtocolReadResult result)
        {
            _result = result;
        }

        // Entering Play Mode without a domain reload keeps static fields.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            _result = null;
        }
    }
}
