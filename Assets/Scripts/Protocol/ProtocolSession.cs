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
        private const string NamePrefix = "configuracao-";

        private static ProtocolReadResult _result;

        /// <summary>The result of reading the configuration; reads it the first time.</summary>
        public static ProtocolReadResult Result => _result ??= ReadFor(Application.absoluteURL, ProtocolLink.TextFromPage);

        /// <summary>The name in the link of the game. Null when the embedded file is used.</summary>
        public static string LinkName { get; private set; }

        /// <summary>The same name without the "configuracao-" every file starts with, to show on the screen.</summary>
        public static string ShortName => LinkName != null && LinkName.StartsWith(NamePrefix, StringComparison.Ordinal)
            ? LinkName.Substring(NamePrefix.Length)
            : LinkName;

        /// <summary>
        /// True when the session plays what a researcher is still editing.
        /// </summary>
        public static bool IsDraft => LinkName == ProtocolLink.Draft;

        /// <summary>
        /// True for a draft and for the links with "teste=1". Everything these sessions record is
        /// marked as test, from the first questionnaire to the end.
        /// </summary>
        public static bool IsTest { get; private set; }

        /// <summary>
        /// False in the link of the participants, so nobody starts a test phase by mistake.
        /// </summary>
        public static bool AllowsTestPhase { get; private set; } = true;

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
            IsTest = IsDraft || ProtocolLink.IsTestIn(address);
            AllowsTestPhase = LinkName == null || IsTest;
            return LinkName == null ? ReadEmbedded() : ProtocolLink.Read(LinkName, textFromPage());
        }

        public static ProtocolReadResult ReadEmbedded()
        {
            var file = Resources.Load<TextAsset>(EmbeddedFile);
            return ProtocolReader.Read(file != null ? file.text : null);
        }

        /// <summary>Replaces the configuration. Only before the session starts: it can't change halfway.</summary>
        public static void Use(ProtocolReadResult result, string linkName = null, bool testLink = false)
        {
            _result = result;
            LinkName = linkName;
            IsTest = IsDraft || testLink;
            AllowsTestPhase = linkName == null || IsTest;
        }

        // Entering Play Mode without a domain reload keeps static fields.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            _result = null;
            LinkName = null;
            IsTest = false;
            AllowsTestPhase = true;
        }
    }
}
