namespace Undercooked.Credits
{
    /// <summary>
    /// Texts of the end credits screen. To add, remove or reword a credit, edit only this file.
    /// Keep it in step with CREDITS.md at the repository root, which also lists the licenses.
    /// </summary>
    public static class CreditsConfig
    {
        public const string Title = "Créditos";

        public const string CloseButton = "Concluir";

        /// <summary>Sections in the order they are shown.</summary>
        public static readonly CreditsSection[] Sections =
        {
            new CreditsSection("Let's Cook",
                "Francisco Angelo Cabelo"),
            new CreditsSection("Jogo base",
                "Undercooked, de Dalton Lima (licença MIT)"),
            new CreditsSection("Música",
                "PlayOnLoop.com (CC BY 4.0)"),
            new CreditsSection("Efeitos sonoros",
                "Dalton Lima",
                "Casual Game Sounds, de Dustyroom (CC0)"),
            new CreditsSection("Emojis 3D",
                "Emoji Party, de Game of Neutrinos (Unity Asset Store)"),
            new CreditsSection("Interface",
                "Lean GUI e Lean Transition (Unity Asset Store)"),
            new CreditsSection("Fontes",
                "Boogaloo, Montserrat e Liberation Sans (SIL Open Font License 1.1)",
                "Roboto (Apache License 2.0)"),
            new CreditsSection("Escalas",
                "EmojiGrid: Toet et al. (2018), Frontiers in Psychology",
                "SAM: Bradley e Lang (1994), J. Behav. Ther. Exp. Psychiatry",
                "EAPB: Escala de Afeto do Português-Brasileiro, versão curta",
                "PANAS"),
        };
    }

    /// <summary>A heading and its lines on the credits screen.</summary>
    public sealed class CreditsSection
    {
        public CreditsSection(string heading, params string[] lines)
        {
            Heading = heading;
            Lines = lines;
        }

        public string Heading { get; }

        public string[] Lines { get; }
    }
}
