namespace Undercooked.Questionnaire
{
    /// <summary>
    /// All texts, scales and options of the questions asked after the emojigrid.
    /// To change a question's wording, an anchor or a range, edit only this file.
    ///
    /// The EAPB (Escala de Afeto do Português-Brasileiro, short version) is copied from
    /// https://heeho23.github.io/projeto-escalas-eapb-panas/eapb/questionario-curto.html
    /// (source: eapb/js/questionario-curto.js and eapb/questionario-curto.html in the
    /// heeho23/projeto-escalas-eapb-panas repository, commit 7a68c25).
    /// </summary>
    public static class RoundQuestionsConfig
    {
        // ------------------------------------------------------------------
        // EAPB (9 items)
        // ------------------------------------------------------------------

        /// <summary>
        /// Instruction shown above the EAPB items. The page says "Indique o quanto você sentiu de
        /// cada emoção listada abaixo"; here it is in the present tense, like the items (decided
        /// Dec 29, 2026).
        /// </summary>
        public const string EapbInstruction = "Indique o quanto você sente cada emoção listada abaixo";

        /// <summary>
        /// Beginning of every EAPB item, shown once above the list; each item continues it.
        /// The page says "Durante a última semana, o quanto você se sentiu ...?"; after a round it
        /// asks about this moment, in the present tense (decided Dec 28, 2026).
        /// </summary>
        public const string EapbLeadIn = "Em relação a este momento...";

        /// <summary>Rest of each EAPB item, after EapbLeadIn; {0} is replaced by the emotion word.</summary>
        public const string EapbItemTemplate = "o quanto você se sente {0}?";

        /// <summary>
        /// EAPB items in the page's order. Column is the name of the results column.
        /// Factor is only informative (the page sums the items by factor).
        /// </summary>
        public static readonly EapbItem[] EapbItems =
        {
            // Afeto Positivo
            new EapbItem("EAPB_feliz",        "feliz",           "afeto-positivo"),
            new EapbItem("EAPB_encantado",    "encantado(a)",    "afeto-positivo"),
            new EapbItem("EAPB_disposto",     "disposto(a)",     "afeto-positivo"),
            // Afeto Negativo
            new EapbItem("EAPB_bravo",        "bravo(a)",        "afeto-negativo"),
            new EapbItem("EAPB_triste",       "triste",          "afeto-negativo"),
            new EapbItem("EAPB_ansioso",      "ansioso(a)",      "afeto-negativo"),
            new EapbItem("EAPB_aterrorizado", "aterrorizado(a)", "afeto-negativo"),
            new EapbItem("EAPB_humilhado",    "humilhado(a)",    "afeto-negativo"),
            new EapbItem("EAPB_sozinho",      "sozinho(a)",      "afeto-negativo"),
        };

        /// <summary>
        /// true: the EAPB sliders move freely and record 0 to 100, with the five anchors as
        /// reference marks at 0, 25, 50, 75 and 100 (decided Dec 29, 2026).
        /// false: they stop only at the five anchors and record 1 to 5, as on the page and as
        /// every results file recorded before this change. To convert: 1 + value / 25.
        /// </summary>
        public const bool EapbContinuous = true;

        /// <summary>Slider range of the EAPB; it follows EapbContinuous.</summary>
        public const int EapbMin = EapbContinuous ? 0 : 1;
        public const int EapbMax = EapbContinuous ? 100 : 5;

        /// <summary>The five anchors, evenly spaced from EapbMin to EapbMax (same labels as the page).</summary>
        public static readonly string[] EapbAnchors =
        {
            "Muito pouco ou nada",
            "Um pouco",
            "Moderadamente",
            "Bastante",
            "Extremamente",
        };

        /// <summary>EAPB anchors as labels at their values.</summary>
        public static ScaleLabel[] EapbLabels()
        {
            var labels = new ScaleLabel[EapbAnchors.Length];
            for (int i = 0; i < EapbAnchors.Length; i++)
            {
                int value = EapbMin + i * (EapbMax - EapbMin) / (EapbAnchors.Length - 1);
                labels[i] = new ScaleLabel(value, EapbAnchors[i]);
            }
            return labels;
        }

        /// <summary>
        /// true: the items appear in a new random order each time (the page does this).
        /// The order shown is saved in the EAPB_Ordem column.
        /// </summary>
        public const bool ShuffleEapbItems = true;

        // ------------------------------------------------------------------
        // Round questions (feeling and motivation)
        // ------------------------------------------------------------------

        /// <summary>Title of the page with the round questions.</summary>
        public const string RoundPageTitle = "Sobre esta rodada";

        public static readonly RoundQuestion[] RoundQuestions =
        {
            new RoundQuestion("Sentiu_Bem",            "O quão bem você se sentiu?"),
            new RoundQuestion("Sentiu_Mal",            "O quão mal você se sentiu?"),
            // Motivation
            new RoundQuestion("Vontade_JogarNovamente", "Quanto de vontade você tem de jogar essa rodada novamente?"),
            new RoundQuestion("Vontade_PararAgora",     "Quanto de vontade você tem de parar de jogar agora, nessa rodada?"),
            new RoundQuestion("Vontade_TrocarAjudante", "Quanto de vontade você tem de trocar de ajudante?",
                aboutAssistant: true),
        };

        /// <summary>Range of the round question sliders (0 to 100, decided Dec 28, 2026).</summary>
        public const int RoundMin = 0;
        public const int RoundMax = 100;

        /// <summary>
        /// Labels under the round sliders, each at its own value, so the participant sees
        /// roughly where each point is. Values must be between RoundMin and RoundMax.
        /// </summary>
        public static readonly ScaleLabel[] RoundLabels =
        {
            new ScaleLabel(0,   "0"),
            new ScaleLabel(25,  "25"),
            new ScaleLabel(50,  "50"),
            new ScaleLabel(75,  "75"),
            new ScaleLabel(100, "100"),
        };

        /// <summary>
        /// The questionnaire also runs before the tutorial (Menu scene), after the first
        /// emojigrid. There no round has been played yet, so by default only the EAPB is asked
        /// and the round columns are saved as NA. Set to true to ask everything there too.
        /// </summary>
        public const bool AskRoundQuestionsBeforeTutorial = false;

        // ------------------------------------------------------------------
        // Behaviour and buttons
        // ------------------------------------------------------------------

        /// <summary>
        /// true: the button only works after every slider on the page was clicked.
        /// The slider handle only appears after the first click, so nothing is preselected.
        /// </summary>
        public const bool RequireAllAnswers = true;

        public const string NextButton = "Próxima";
        public const string SendButton = "Enviar";
        public const string MissingAnswersHint = "Responda todas as perguntas para continuar.";

        /// <summary>Value written in the results file for a question that was not answered.</summary>
        public const string NoAnswer = "NA";
    }

    public readonly struct EapbItem
    {
        public readonly string Column;
        public readonly string Word;
        public readonly string Factor;

        public EapbItem(string column, string word, string factor)
        {
            Column = column;
            Word = word;
            Factor = factor;
        }

        public string Text => string.Format(RoundQuestionsConfig.EapbItemTemplate, Word);
    }

    /// <summary>A label shown under a slider at a given value.</summary>
    public readonly struct ScaleLabel
    {
        public readonly int Value;
        public readonly string Text;

        public ScaleLabel(int value, string text)
        {
            Value = value;
            Text = text;
        }
    }

    public readonly struct RoundQuestion
    {
        public readonly string Column;
        public readonly string Text;

        /// <summary>Not asked after a phase without a helper; the column gets NoAnswer.</summary>
        public readonly bool AboutAssistant;

        public RoundQuestion(string column, string text, bool aboutAssistant = false)
        {
            Column = column;
            Text = text;
            AboutAssistant = aboutAssistant;
        }
    }
}
