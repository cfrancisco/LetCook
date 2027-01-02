using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Undercooked.Protocol;

namespace Undercooked.Tests
{
    /// <summary>
    /// The configuration named in the link of the game. The part that downloads the file is in the
    /// page: tests/webgl-template/config-link.test.mjs.
    /// </summary>
    public class ProtocolLinkTests
    {
        private const string Game = "https://cfrancisco.github.io/LetCook/";

        [TearDown]
        public void TearDown()
        {
            ProtocolSession.Use(null);
        }

        [TestCase(null, null)]
        [TestCase("", null)]
        [TestCase(Game, null)]
        [TestCase(Game + "index.html?", null)]
        [TestCase(Game + "?outra=1", null)]
        [TestCase(Game + "?myconfig=x", null)]
        [TestCase(Game + "#?config=x", null)]
        [TestCase(Game + "?config=configuracao-adriana-1", "configuracao-adriana-1")]
        [TestCase(Game + "?a=1&config=configuracao-adriana-1&b=2#topo", "configuracao-adriana-1")]
        [TestCase(Game + "?config=configuracao%2Dadriana-1", "configuracao-adriana-1")]
        [TestCase(Game + "?config=", "")]
        [TestCase(Game + "?config", "")]
        public void NameComesFromTheLink(string url, string expected)
        {
            Assert.AreEqual(expected, ProtocolLink.NameIn(url));
        }

        [TestCase("", true, false)]
        [TestCase("?teste=1", true, true)]
        [TestCase("?config=configuracao-adriana-1&teste=1", true, true)]
        [TestCase("?teste=1&config=configuracao-adriana-1", true, true)]
        [TestCase("?config=rascunho", true, true)]
        [TestCase("?config=configuracao-adriana-1", false, false)]
        [TestCase("?config=configuracao-adriana-1&teste=0", false, false)]
        [TestCase("?config=configuracao-adriana-1&teste", false, false)]
        public void OnlyTheTestLinkOfAConfigurationHasTheTestPhaseAndIsATest(string query, bool testPhase, bool test)
        {
            ProtocolSession.ReadFor(Game + query, ProtocolReaderTests.EmbeddedText);

            Assert.AreEqual(testPhase, ProtocolSession.AllowsTestPhase);
            Assert.AreEqual(test, ProtocolSession.IsTest);
        }

        [Test]
        public void LinkWithoutANameUsesTheEmbeddedFile()
        {
            var result = ProtocolSession.ReadFor(Game, () =>
            {
                Assert.Fail("Nothing to ask the page for");
                return null;
            });

            Assert.AreEqual("padrao", result.Config.StudyCode);
            Assert.IsNull(ProtocolSession.LinkName);
        }

        [Test]
        public void LinkWithANameUsesTheTextFromThePage()
        {
            var json = JObject.Parse(ProtocolReaderTests.EmbeddedText());
            json["studyCode"] = "adriana";
            json["configVersion"] = 1;
            json["phases"][0]["chefSpeed"] = 6;

            var result = ProtocolSession.ReadFor(Game + "?config=configuracao-adriana-1", () => json.ToString());

            Assert.AreEqual("adriana", result.Config.StudyCode);
            Assert.AreEqual(6f, result.Config.PhaseAt(1).ChefSpeed);
            Assert.AreEqual("configuracao-adriana-1", ProtocolSession.LinkName);
        }

        // Playing the default instead would mix up the conditions of the study.
        [TestCase("?config=configuracao-adriana-1", null)]
        [TestCase("?config=configuracao-adriana-1", "")]
        [TestCase("?config=configuracao-adriana-1", "{}")]
        [TestCase("?config=", null)]
        [TestCase("?config=rascunho", "")]
        [TestCase("?config=rascunho", "{}")]
        public void LinkThatFailsIsNeverReplacedByTheDefault(string query, string text)
        {
            var result = ProtocolSession.ReadFor(Game + query, () => text);

            Assert.IsFalse(result.IsValid);
            Assert.AreEqual(1, result.Problems.Count, string.Join("\n", result.Problems));
        }

        [TestCase("configuracao-adriana-1")]
        [TestCase(null)]
        public void RecordHasTheNameInTheLink(string linkName)
        {
            ProtocolSession.Use(ProtocolReader.Read(ProtocolReaderTests.EmbeddedText()), linkName);

            var record = JObject.Parse(new ProtocolRecord(ProtocolSession.Config).ToJson());

            Assert.IsTrue(record.ContainsKey("linkConfig"));
            Assert.AreEqual(linkName, (string)record["linkConfig"]);
        }

        [Test]
        public void TooManyGamesAreRefusedInsteadOfStoppingTheReader()
        {
            var json = JObject.Parse(ProtocolReaderTests.EmbeddedText());
            json["gamesPerAssistant"]["Ana"] = int.MaxValue;

            var result = ProtocolReader.Read(json.ToString());

            StringAssert.StartsWith("gamesPerAssistant: ", result.Problems.Single());
        }
    }
}
