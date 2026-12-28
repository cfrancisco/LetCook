using System.Collections.Generic;
using System.Text;

namespace Undercooked.Questionnaire
{
    /// <summary>
    /// Answers of one questionnaire (EAPB + round questions) and their columns in the
    /// results file (*_levels.csv). Columns and texts come from RoundQuestionsConfig.
    /// An unanswered question is written as RoundQuestionsConfig.NoAnswer ("NA").
    /// </summary>
    public class RoundAnswers
    {
        public const string EapbOrderColumn = "EAPB_Ordem";

        private readonly Dictionary<string, int> _values = new Dictionary<string, int>();

        /// <summary>Order in which the EAPB items were shown, as words separated by commas.</summary>
        public string EapbOrder { get; set; } = "";

        public void Set(string column, int value)
        {
            _values[column] = value;
        }

        public bool TryGet(string column, out int value)
        {
            return _values.TryGetValue(column, out value);
        }

        /// <summary>
        /// Column names in a fixed order: the 9 EAPB items, the EAPB display order,
        /// then the round questions. Each name ends with ";" like the rest of the file.
        /// </summary>
        public static string Header()
        {
            var sb = new StringBuilder();
            foreach (var item in RoundQuestionsConfig.EapbItems)
            {
                sb.Append(item.Column).Append(';');
            }
            sb.Append(EapbOrderColumn).Append(';');
            foreach (var question in RoundQuestionsConfig.RoundQuestions)
            {
                sb.Append(question.Column).Append(';');
            }
            return sb.ToString();
        }

        /// <summary>Values in the same order as Header().</summary>
        public string Values()
        {
            var sb = new StringBuilder();
            foreach (var item in RoundQuestionsConfig.EapbItems)
            {
                AppendValue(sb, item.Column);
            }
            sb.Append(string.IsNullOrEmpty(EapbOrder) ? RoundQuestionsConfig.NoAnswer : EapbOrder).Append(';');
            foreach (var question in RoundQuestionsConfig.RoundQuestions)
            {
                AppendValue(sb, question.Column);
            }
            return sb.ToString();
        }

        /// <summary>Line of values for when the questionnaire did not run: everything NA.</summary>
        public static string EmptyValues()
        {
            return new RoundAnswers().Values();
        }

        private void AppendValue(StringBuilder sb, string column)
        {
            sb.Append(_values.TryGetValue(column, out int value)
                ? value.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : RoundQuestionsConfig.NoAnswer);
            sb.Append(';');
        }
    }
}
