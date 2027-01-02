using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Undercooked.Model;
using UnityEngine;

namespace Undercooked.Protocol
{
    /// <summary>
    /// The record stored next to the results (*_config.json): the whole configuration of the
    /// session plus one entry in "played" for each phase played, with the values it used.
    /// </summary>
    public sealed class ProtocolRecord
    {
        private readonly JObject _record;
        private readonly JArray _played = new JArray();

        // Without what is easily confused (0 and O, 1 and I) and without vowels: a spreadsheet would
        // read 2E5678 as a number and 3MAR26 as a date. Starting with a letter, it is never a number.
        private const string CodeLetters = "BCDFGHJKLMNPQRSTVWXYZ";
        private const string CodeCharacters = "23456789" + CodeLetters;

        /// <summary>Ties the questionnaire answered after the game to this session, without a name.</summary>
        public string ParticipantCode { get; }

        /// <summary>test: a phase started by "Iniciar fase aleatória" or a session of a test link or a draft, which are not research data.</summary>
        public ProtocolRecord(ProtocolConfig config, bool test = false)
        {
            _record = (JObject)config.Source.DeepClone();
            _record["sessionId"] = Guid.NewGuid().ToString();
            ParticipantCode = NewCode();
            _record["participantCode"] = ParticipantCode;
            _record["startedAt"] = ResultsUpload.Now();
            _record["endedAt"] = null; // stays so if the session doesn't reach the end
            _record["gameVersion"] = Application.version;
            _record["linkConfig"] = ProtocolSession.LinkName; // null: the embedded configuration
            _record["test"] = test;
            _record["complete"] = false;
            _record["played"] = _played;
        }

        /// <summary>The participant reached the end. Without this call the session is recorded as incomplete.</summary>
        public void MarkComplete()
        {
            _record["complete"] = true;
            _record["endedAt"] = ResultsUpload.Now();
        }

        private static string NewCode()
        {
            var random = Guid.NewGuid().ToByteArray(); // the first 6 bytes of a version 4 are all random
            var code = new char[6];
            code[0] = CodeLetters[random[0] % CodeLetters.Length];
            for (int i = 1; i < code.Length; i++) code[i] = CodeCharacters[random[i] % CodeCharacters.Length];
            return new string(code);
        }

        /// <summary>Level is the one in the CSV: 0 is the training. Does nothing when no phase was played.</summary>
        public void AddPlayed(ProtocolConfig config, int level, string assistantName,
            IEnumerable<(IngredientType Dish, bool ByAssistant)> deliveries)
        {
            var phase = config.PhaseAt(level);
            if (phase == null) return;

            var entry = (JObject)phase.Source.DeepClone();
            entry.Remove("index");
            entry.AddFirst(new JProperty("level", level));
            // In the contract assistantSpeed may be null; here it is always the speed used.
            entry.Remove("assistantSpeed");
            var assistant = config.AssistantAt(assistantName, level);
            entry["assistant"] = assistant == null
                ? JValue.CreateNull()
                : (JToken)new JObject
                {
                    ["name"] = assistant.Name,
                    ["speed"] = assistant.Speed,
                    ["sleepChance"] = assistant.SleepChance,
                    ["chopSeconds"] = assistant.ChopSeconds,
                    ["helpFace"] = assistant.HelpFace.ToString()
                };
            entry["deliveries"] = new JArray(deliveries.Select(d => new JObject
            {
                ["dish"] = d.Dish.ToString(),
                ["by"] = d.ByAssistant ? "assistant" : "chef"
            }));
            _played.Add(entry);
        }

        public string ToJson()
        {
            return _record.ToString(Formatting.Indented);
        }
    }
}
