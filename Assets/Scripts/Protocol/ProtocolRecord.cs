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

        /// <summary>test: a phase started by "Iniciar fase aleatória" or a session of a draft, which are not research data.</summary>
        public ProtocolRecord(ProtocolConfig config, bool test = false)
        {
            _record = (JObject)config.Source.DeepClone();
            _record["sessionId"] = Guid.NewGuid().ToString();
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
