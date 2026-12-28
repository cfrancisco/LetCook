using System.Linq;
using NUnit.Framework;
using Undercooked.Questionnaire;

namespace Undercooked.Tests
{
    /// <summary>
    /// The questionnaire's columns in the results file (*_levels.csv): names, order, and NA for
    /// what was not answered. Nothing here writes a file.
    /// </summary>
    public class RoundAnswersTests
    {
        private const string ExpectedHeader =
            "EAPB_feliz;EAPB_encantado;EAPB_disposto;EAPB_bravo;EAPB_triste;EAPB_ansioso;" +
            "EAPB_aterrorizado;EAPB_humilhado;EAPB_sozinho;EAPB_Ordem;" +
            "Sentiu_Bem;Sentiu_Mal;Vontade_JogarNovamente;Vontade_PararAgora;Vontade_TrocarAjudante;";

        private static string[] Cells(string line)
        {
            // Every value ends with ";", so the last split piece is empty.
            var cells = line.Split(';');
            Assert.AreEqual("", cells[cells.Length - 1], "Line must end with ';'");
            return cells.Take(cells.Length - 1).ToArray();
        }

        [Test]
        public void HeaderHasTheColumnsInOrder()
        {
            Assert.AreEqual(ExpectedHeader, RoundAnswers.Header());
        }

        [Test]
        public void EmptyValuesAreAllNaWithOneCellPerColumn()
        {
            var cells = Cells(RoundAnswers.EmptyValues());

            Assert.AreEqual(Cells(RoundAnswers.Header()).Length, cells.Length);
            Assert.That(cells, Is.All.EqualTo("NA"));
        }

        [Test]
        public void AnsweredValuesGoInTheirColumnsAndTheRestIsNa()
        {
            var answers = new RoundAnswers { EapbOrder = "triste,feliz" };
            answers.Set("EAPB_feliz", 4);
            answers.Set("EAPB_sozinho", 1);
            answers.Set("Sentiu_Bem", 73);
            answers.Set("Vontade_PararAgora", 0);
            answers.Set("Vontade_TrocarAjudante", 100);

            Assert.AreEqual("4;NA;NA;NA;NA;NA;NA;NA;1;triste,feliz;73;NA;NA;0;100;", answers.Values());
        }

        [Test]
        public void ValuesHaveOneCellPerHeaderColumnWhenEverythingIsAnswered()
        {
            var answers = new RoundAnswers { EapbOrder = "feliz" };
            foreach (var item in RoundQuestionsConfig.EapbItems) answers.Set(item.Column, 3);
            foreach (var question in RoundQuestionsConfig.RoundQuestions) answers.Set(question.Column, 50);

            var cells = Cells(answers.Values());

            Assert.AreEqual(Cells(RoundAnswers.Header()).Length, cells.Length);
            Assert.That(cells, Has.None.EqualTo("NA"));
        }

        [Test]
        public void MissingEapbOrderIsNa()
        {
            var cells = Cells(new RoundAnswers().Values());
            int orderIndex = System.Array.IndexOf(Cells(RoundAnswers.Header()), RoundAnswers.EapbOrderColumn);

            Assert.AreEqual("NA", cells[orderIndex]);
        }

        [Test]
        public void UnknownColumnIsNotWritten()
        {
            var answers = new RoundAnswers();
            answers.Set("Arousal", 5);

            Assert.AreEqual(RoundAnswers.EmptyValues(), answers.Values());
        }

        [Test]
        public void SettingTheSameColumnAgainKeepsTheLastValue()
        {
            var answers = new RoundAnswers();
            answers.Set("Sentiu_Mal", 10);
            answers.Set("Sentiu_Mal", 90);

            Assert.IsTrue(answers.TryGet("Sentiu_Mal", out int value));
            Assert.AreEqual(90, value);
        }
    }
}
