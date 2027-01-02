using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Undercooked.Protocol;

namespace Undercooked.Tests
{
    /// <summary>
    /// What the game hands to the page to be sent to the results server. The sending itself is
    /// tested in tests/webgl-template/results-upload.test.mjs.
    /// </summary>
    public class ResultsUploadTests
    {
        private const string CodePattern = "^[B-DF-HJ-NP-TV-Z][2-9B-DF-HJ-NP-TV-Z]{5}$";
        private const string TimePattern = @"^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d[+-]\d\d:\d\d$";

        private TemporaryResults _results;
        private FakePage _page;

        private sealed class FakePage : ResultsUpload.IPage
        {
            public readonly List<(string Levels, string Config)> Sent = new List<(string, string)>();
            public readonly List<string> Codes = new List<string>();
            public readonly List<(string Config, bool Finished)> Ends = new List<(string, bool)>();

            public void Send(string levels, string config) => Sent.Add((levels, config));
            public void ShowCode(string code) => Codes.Add(code);
            public void ShowEnd(string config, bool finished) => Ends.Add((config, finished));
        }

        [SetUp]
        public void SetUp()
        {
            _page = new FakePage();
            ResultsUpload.PageOverride = _page;
            _results = new TemporaryResults();
        }

        [TearDown]
        public void TearDown()
        {
            _results.Dispose();
            ResultsUpload.PageOverride = null;
        }

        [Test]
        public void EachWriteSendsBothFilesWhole()
        {
            _results.Database.writeCSV();
            _results.Database.writeCSV();

            Assert.AreEqual(2, _page.Sent.Count);
            StringAssert.StartsWith("level;nickname;", _page.Sent[0].Levels);
            StringAssert.StartsWith(_page.Sent[0].Levels, _page.Sent[1].Levels);
            Assert.AreEqual(File.ReadAllText(_results.Database.fileRecord.FilePath), _page.Sent[1].Levels);
            Assert.AreEqual(ConfigFile(), _page.Sent[1].Config);
        }

        [Test]
        public void EndOfTheSessionSendsTheCompleteRecord()
        {
            _results.Database.writeCSV();
            _results.Database.DownloadResults();
            _results.Database.ShowEndPanel(finished: true);

            Assert.AreEqual(2, _page.Sent.Count);
            Assert.AreEqual(_page.Sent[0].Levels, _page.Sent[1].Levels);
            var before = Parse(_page.Sent[0].Config);
            var after = Parse(_page.Sent[1].Config);
            Assert.AreEqual(JTokenType.Null, before["endedAt"].Type);
            Assert.IsFalse((bool)before["complete"]);
            StringAssert.IsMatch(TimePattern, (string)after["endedAt"]);
            Assert.IsTrue((bool)after["complete"]);
            foreach (var field in new[] { "sessionId", "participantCode", "startedAt" })
            {
                Assert.AreEqual((string)before[field], (string)after[field], field);
            }
            // What the participant sees is what was sent and what is in the file.
            Assert.AreEqual(_page.Sent[1].Config, ConfigFile());
            CollectionAssert.AreEqual(new[] { (ConfigFile(), true) }, _page.Ends);
        }

        [Test]
        public void LeavingBeforeTheEndSendsNothingNew()
        {
            _results.Database.writeCSV();
            _results.Database.DownloadResults(complete: false);

            Assert.AreEqual(1, _page.Sent.Count);
            Assert.IsFalse((bool)Parse(ConfigFile())["complete"]);
        }

        [Test]
        public void CodeShownIsTheOneInTheRecord()
        {
            _results.Database.ShowParticipantCode();
            _results.Database.writeCSV();

            Assert.AreEqual(_page.Codes.Single(), (string)Parse(ConfigFile())["participantCode"]);
        }

        [Test]
        public void CodesNeverLookLikeNumbersOrDates()
        {
            var codes = Enumerable.Range(0, 2000)
                .Select(_ => new ProtocolRecord(ProtocolSession.Config).ParticipantCode).ToArray();

            foreach (var code in codes) StringAssert.IsMatch(CodePattern, code);
            Assert.Greater(codes.Distinct().Count(), 1990);
        }

        [Test]
        public void StartHasSecondsAndTimeZoneInAnyLanguage()
        {
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("ar-SA");
                StringAssert.IsMatch(TimePattern, (string)Parse(new ProtocolRecord(ProtocolSession.Config).ToJson())["startedAt"]);
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        private string ConfigFile()
        {
            return File.ReadAllText(Directory.GetFiles(_results.Folder, "*_config.json").Single());
        }

        // The times stay as the text in the file.
        private static JObject Parse(string json)
        {
            return JsonConvert.DeserializeObject<JObject>(json,
                new JsonSerializerSettings { DateParseHandling = DateParseHandling.None });
        }
    }
}
