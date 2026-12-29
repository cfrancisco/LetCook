using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Undercooked.Questionnaire;

namespace Undercooked.Tests
{
    /// <summary>
    /// Checks on RoundQuestionsConfig: the EAPB as copied from the page, the slider ranges and
    /// labels, and the results column names. These guard the config file against typos when
    /// the wording changes.
    /// </summary>
    public class RoundQuestionsConfigTests
    {
        [Test]
        public void EapbHasTheNineItemsOfThePageInOrder()
        {
            var expected = new[]
            {
                "feliz", "encantado(a)", "disposto(a)",
                "bravo(a)", "triste", "ansioso(a)", "aterrorizado(a)", "humilhado(a)", "sozinho(a)",
            };

            CollectionAssert.AreEqual(expected, RoundQuestionsConfig.EapbItems.Select(i => i.Word).ToArray());
        }

        [Test]
        public void EapbFactorsAreThreePositiveAndSixNegative()
        {
            Assert.AreEqual(3, RoundQuestionsConfig.EapbItems.Count(i => i.Factor == "afeto-positivo"));
            Assert.AreEqual(6, RoundQuestionsConfig.EapbItems.Count(i => i.Factor == "afeto-negativo"));
        }

        [Test]
        public void EapbInstructionIsInThePresentTense()
        {
            Assert.AreEqual("Indique o quanto você sente cada emoção listada abaixo",
                RoundQuestionsConfig.EapbInstruction);
        }

        [Test]
        public void EapbLeadInAppearsOnceAndEachItemContinuesIt()
        {
            Assert.AreEqual("Em relação a este momento...", RoundQuestionsConfig.EapbLeadIn);
            CollectionAssert.AreEqual(
                new[]
                {
                    "o quanto você se sente feliz?",
                    "o quanto você se sente encantado(a)?",
                    "o quanto você se sente disposto(a)?",
                    "o quanto você se sente bravo(a)?",
                    "o quanto você se sente triste?",
                    "o quanto você se sente ansioso(a)?",
                    "o quanto você se sente aterrorizado(a)?",
                    "o quanto você se sente humilhado(a)?",
                    "o quanto você se sente sozinho(a)?",
                },
                RoundQuestionsConfig.EapbItems.Select(i => i.Text).ToArray());
        }

        [Test]
        public void EapbScaleIsZeroToHundredWithTheFiveAnchorsOfThePage()
        {
            Assert.AreEqual(0, RoundQuestionsConfig.EapbMin);
            Assert.AreEqual(100, RoundQuestionsConfig.EapbMax);
            CollectionAssert.AreEqual(
                new[] { "Muito pouco ou nada", "Um pouco", "Moderadamente", "Bastante", "Extremamente" },
                RoundQuestionsConfig.EapbAnchors);
        }

        [Test]
        public void EapbLabelsAreEvenlySpacedMarks()
        {
            var labels = RoundQuestionsConfig.EapbLabels();

            CollectionAssert.AreEqual(new[] { 0, 25, 50, 75, 100 }, labels.Select(l => l.Value).ToArray());
            CollectionAssert.AreEqual(RoundQuestionsConfig.EapbAnchors, labels.Select(l => l.Text).ToArray());
        }

        [Test]
        public void RoundScaleIsZeroToHundred()
        {
            Assert.AreEqual(0, RoundQuestionsConfig.RoundMin);
            Assert.AreEqual(100, RoundQuestionsConfig.RoundMax);
        }

        [Test]
        public void RoundLabelsAreInsideTheRangeAndCoverBothEnds()
        {
            var values = RoundQuestionsConfig.RoundLabels.Select(l => l.Value).ToArray();

            Assert.That(values, Is.All.InRange(RoundQuestionsConfig.RoundMin, RoundQuestionsConfig.RoundMax));
            Assert.That(values, Is.Ordered);
            Assert.AreEqual(RoundQuestionsConfig.RoundMin, values.First());
            Assert.AreEqual(RoundQuestionsConfig.RoundMax, values.Last());
        }

        [Test]
        public void RoundQuestionsAreTheFiveOfTheList()
        {
            CollectionAssert.AreEqual(
                new[]
                {
                    "O quão bem você se sentiu?",
                    "O quão mal você se sentiu?",
                    "Quanto de vontade você tem de jogar essa rodada novamente?",
                    "Quanto de vontade você tem de parar de jogar agora, nessa rodada?",
                    "Quanto de vontade você tem de trocar de ajudante?",
                },
                RoundQuestionsConfig.RoundQuestions.Select(q => q.Text).ToArray());
        }

        [Test]
        public void ColumnNamesAreUniqueAndSafeForTheCsv()
        {
            var columns = new List<string>();
            columns.AddRange(RoundQuestionsConfig.EapbItems.Select(i => i.Column));
            columns.Add(RoundAnswers.EapbOrderColumn);
            columns.AddRange(RoundQuestionsConfig.RoundQuestions.Select(q => q.Column));

            CollectionAssert.AllItemsAreUnique(columns);
            foreach (var column in columns)
            {
                Assert.That(column, Is.Not.Empty);
                // ";" separates the columns and "," separates the words in EAPB_Ordem.
                Assert.That(column, Does.Not.Contain(";").And.Not.Contain(",").And.Not.Contain(" "), column);
            }
        }
    }
}
