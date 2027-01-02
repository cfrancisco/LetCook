using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Undercooked.Model;
using UnityEngine;

namespace Undercooked.Protocol
{
    /// <summary>
    /// Config is null when there is any problem: the game must show the problems and not start.
    /// Warnings are combinations that are allowed but may surprise the researcher.
    /// </summary>
    public sealed class ProtocolReadResult
    {
        public ProtocolConfig Config { get; }
        public IReadOnlyList<string> Problems { get; }
        public IReadOnlyList<string> Warnings { get; }
        public bool IsValid => Config != null;

        public ProtocolReadResult(ProtocolConfig config, IReadOnlyList<string> problems, IReadOnlyList<string> warnings)
        {
            Config = config;
            Problems = problems;
            Warnings = warnings;
        }
    }

    /// <summary>
    /// Reads and validates a resolved configuration. Nothing is filled in or corrected in
    /// silence: a missing, unknown or out of range field is a problem, and all the problems are
    /// listed at once. The messages are shown to the researcher, so they are in Portuguese.
    /// </summary>
    public static class ProtocolReader
    {
        /// <summary>How many orders fit side by side in the orders panel.</summary>
        public const int MaxOrdersOnScreen = 5;

        // Only letters that the fonts of the game have.
        private const string Letter = "[A-Za-záàâãçéêíóôõúüÁÀÂÃÇÉÊÍÓÔÕÚÜ]";
        private static readonly Regex NewName = new Regex("^(?=.{1,12}$)" + Letter + "+([ -]" + Letter + "+)*$");

        private static readonly Regex QuestionnaireUrl = new Regex(@"^https://docs\.google\.com/forms/[^\s#]+\z");

        private static readonly ResponseType[] HelpFaces =
            { ResponseType.Happy, ResponseType.Confused, ResponseType.Angry };

        public static ProtocolReadResult Read(string json)
        {
            var problems = new List<string>();
            var warnings = new List<string>();
            ProtocolConfig config = null;

            var source = Parse(json, problems);
            if (source != null && HasSupportedVersion(source, problems))
            {
                config = ReadConfig(source, problems, warnings);
            }

            return new ProtocolReadResult(problems.Count == 0 ? config : null, problems, warnings);
        }

        private static JObject Parse(string json, List<string> problems)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                problems.Add("O arquivo de configuração está vazio ou não foi encontrado.");
                return null;
            }

            try
            {
                using (var reader = new JsonTextReader(new StringReader(json)))
                {
                    reader.DateParseHandling = DateParseHandling.None;
                    var settings = new JsonLoadSettings
                    {
                        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
                    };
                    var root = JToken.ReadFrom(reader, settings);
                    while (reader.Read())
                    {
                        // Reading to the end makes text left after the configuration an error.
                    }
                    if (root is JObject source) return source;
                    problems.Add("A configuração precisa ser um objeto JSON, entre { e }.");
                    return null;
                }
            }
            catch (JsonException e)
            {
                problems.Add("O arquivo não é um JSON válido: " + e.Message);
                return null;
            }
        }

        // Checked before everything else: in another version the other fields may mean something else.
        private static bool HasSupportedVersion(JObject source, List<string> problems)
        {
            var version = source["schemaVersion"];
            if (version != null && version.Type == JTokenType.Integer &&
                JToken.DeepEquals(version, new JValue(ProtocolConfig.SupportedSchemaVersion)))
            {
                return true;
            }
            problems.Add("schemaVersion: esta versão do jogo só lê a versão " + ProtocolConfig.SupportedSchemaVersion +
                         (version == null ? "; o campo está faltando" : "; veio " + Section.Show(version)));
            return false;
        }

        private static ProtocolConfig ReadConfig(JObject source, List<string> problems, List<string> warnings)
        {
            var root = new Section(source, "", problems);
            root.Skip("schemaVersion");
            var studyCode = root.Text("studyCode");
            var configVersion = root.Integer("configVersion", 0);

            var assistants = ReadAssistants(root);
            int? lastDeliveriesPanel = ReadLastDeliveriesPanel(root);
            CheckQuestionnaireUrl(root);

            var trainingSection = root.Object("training");
            var training = ReadPhase(trainingSection, "Treino", warnings);
            var phases = ReadPhases(root, problems, warnings);
            root.Finish();

            long games = assistants.Sum(a => (long)a.Games);
            int phasesWithAssistant = phases.Count(p => p.HasAssistant);
            if (problems.Count == 0 && games != phasesWithAssistant)
            {
                problems.Add("gamesPerAssistant: a soma dos jogos (" + games + ") precisa ser igual ao número de fases " +
                             "com ajudante (" + phasesWithAssistant + ")");
            }
            if (problems.Count == 0 && training.HasAssistant && phasesWithAssistant == 0)
            {
                problems.Add("training.hasAssistant: nenhuma fase tem ajudante, então o treino também precisa ser sem " +
                             "ajudante (false)");
            }

            return problems.Count == 0
                ? new ProtocolConfig(studyCode, configVersion, assistants, training, phases, lastDeliveriesPanel,
                    source)
                : null;
        }

        private static List<AssistantConfig> ReadAssistants(Section root)
        {
            var games = root.Object("gamesPerAssistant");
            var values = root.Object("assistants");
            var assistants = new List<AssistantConfig>();
            foreach (var name in ProtocolConfig.AssistantNames)
            {
                assistants.Add(ReadAssistant(name, games, values, isNew: false));
            }
            foreach (var name in values.FieldNames.Except(ProtocolConfig.AssistantNames).ToArray())
            {
                CheckNewName(name, assistants, values);
                assistants.Add(ReadAssistant(name, games, values, isNew: true));
            }
            if (assistants.Count > ProtocolConfig.MaxAssistants)
            {
                root.Problem("assistants", "o máximo é " + ProtocolConfig.MaxAssistants + " ajudantes, contando os " +
                                           ProtocolConfig.AssistantNames.Length + " do jogo; aqui são " + assistants.Count);
            }
            games.Finish();
            values.Finish();
            return assistants;
        }

        private static AssistantConfig ReadAssistant(string name, Section games, Section values, bool isNew)
        {
            int count = games.Integer(name, 0);
            var section = values.Object(name);
            float speed = section.Positive("speed");
            float sleepChance = section.Chance("sleepChance");
            float chopSeconds = section.Positive("chopSeconds");
            var face = section.Choice("helpFace", HelpFaces);
            AssistantOutfit outfit = null;
            if (isNew)
            {
                var colors = section.Object("outfit");
                outfit = new AssistantOutfit(colors.HexColor("hat"), colors.HexColor("clothes"));
                colors.Finish();
            }
            section.Finish();
            return new AssistantConfig(name, count, speed, sleepChance, chopSeconds, face, outfit);
        }

        /// <summary>The name goes to the screen and to the CSV, which is separated by ";".</summary>
        private static void CheckNewName(string name, List<AssistantConfig> others, Section values)
        {
            if (!NewName.IsMatch(name))
            {
                values.Problem(name, "o nome precisa ter de 1 a 12 letras, com espaço ou hífen só no meio");
            }
            else if (others.Any(o => string.Equals(o.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                values.Problem(name, "já existe um ajudante com este nome");
            }
        }

        // Optional. The page reads it from the record of the session (results-upload.js), so here it
        // is only checked: without the two words the answers could not be tied to the session.
        private static void CheckQuestionnaireUrl(Section root)
        {
            if (!root.FieldNames.Contains("questionnaireUrl"))
            {
                return;
            }
            string url = root.Text("questionnaireUrl");
            if (url == null) return;
            if (!QuestionnaireUrl.IsMatch(url) || !Regex.IsMatch(url, @"=CODIGO(&|\z)") || !Regex.IsMatch(url, @"=INICIO(&|\z)"))
            {
                root.Problem("questionnaireUrl", "precisa ser o link preenchido do Google Forms, que começa com " +
                                                 "https://docs.google.com/forms/, com CODIGO e INICIO nas duas respostas");
            }
        }

        private static int? ReadLastDeliveriesPanel(Section root)
        {
            var panel = root.Object("lastDeliveriesPanel");
            bool enabled = panel.Boolean("enabled");
            int size = panel.Integer("size", 1);
            panel.Finish();
            return enabled ? size : (int?)null;
        }

        private static List<PhaseConfig> ReadPhases(Section root, List<string> problems, List<string> warnings)
        {
            var phases = new List<PhaseConfig>();
            var items = root.Array("phases");
            if (items == null) return phases;
            if (items.Count == 0)
            {
                problems.Add("phases: precisa ter pelo menos uma fase");
            }

            for (int i = 0; i < items.Count; i++)
            {
                int number = i + 1;
                string label = "Fase " + number;
                var section = Section.From(items[i], label + " > ", label, problems);
                int index = section.Integer("index", 1);
                if (index > 0 && index != number)
                {
                    section.Problem("index", "as fases precisam estar em ordem; aqui o esperado é " + number + " e veio " + index);
                }
                phases.Add(ReadPhase(section, label, warnings));
            }
            return phases;
        }

        private static PhaseConfig ReadPhase(Section phase, string label, List<string> warnings)
        {
            bool hasAssistant = phase.Boolean("hasAssistant", whenInvalid: true);
            bool perfectAssistant = phase.Boolean("perfectAssistant");
            bool openPassage = phase.Boolean("openPassage", whenInvalid: true);
            bool chefDelivery = phase.OptionalBoolean("chefDelivery");
            float chefSpeed = phase.Positive("chefSpeed");
            float? assistantSpeed = phase.PositiveOrNull("assistantSpeed");
            if (!hasAssistant)
            {
                if (!openPassage)
                {
                    phase.Problem("openPassage", "na fase sem ajudante, use true: o chef precisa chegar à tábua de corte e " +
                                                 "ao balcão de entrega");
                }
                if (assistantSpeed.HasValue)
                {
                    phase.Problem("assistantSpeed", "a fase não tem ajudante; use null");
                }
                if (perfectAssistant)
                {
                    phase.Problem("perfectAssistant", "a fase não tem ajudante; use false");
                }
            }
            int points = phase.Integer("pointsPerPlate", 1);
            bool speedBonus = phase.Boolean("speedBonus");

            int? lettucePoints = null;
            if (phase.Boolean("lettuce")) lettucePoints = phase.Integer("lettucePoints", 1);
            else phase.Refuse("lettucePoints", "só existe com a alface ligada (lettuce); tire o campo");

            var orders = phase.Object("orders");
            float interval = orders.Positive("intervalSeconds");
            int maxConcurrent = orders.Integer("maxConcurrent", 1);
            if (maxConcurrent > MaxOrdersOnScreen)
            {
                orders.Problem("maxConcurrent", "o máximo é " + MaxOrdersOnScreen + "; veio " + maxConcurrent);
            }
            orders.Finish();

            var expirationSection = phase.Object("expiration");
            var expiration = new OrderExpiration(expirationSection.Boolean("enabled"),
                expirationSection.Positive("seconds"), expirationSection.Integer("penalty", 0));
            expirationSection.Finish();

            if (speedBonus && !expiration.Enabled)
            {
                phase.Problem("speedBonus", "o bônus de rapidez exige a expiração de pedidos ligada (expiration.enabled)");
            }

            var end = ReadEnd(phase, points);
            phase.Finish();

            if (end.IsByScore && (speedBonus || expiration.Enabled))
            {
                warnings.Add(label + ": termina por pontuação com bônus ou expiração ligados; o total pode passar da meta " +
                             "sem ser igual a ela.");
            }
            if (end.IsByScore && lettucePoints.HasValue && lettucePoints != points)
            {
                warnings.Add(label + ": termina por pontuação e a alface vale outra quantidade de pontos; o total pode " +
                             "passar da meta sem ser igual a ela.");
            }
            if (!end.IsByScore && expiration.Enabled && expiration.Seconds >= end.Seconds)
            {
                warnings.Add(label + ": nenhum pedido chega a expirar, porque o prazo do pedido (" + expiration.Seconds +
                             " s) não é menor que a fase (" + end.Seconds + " s).");
            }

            return new PhaseConfig(hasAssistant, perfectAssistant, openPassage, chefDelivery, end, chefSpeed, assistantSpeed,
                interval, maxConcurrent, expiration, points, speedBonus, lettucePoints, phase.Source);
        }

        private static PhaseEnd ReadEnd(Section phase, int pointsPerPlate)
        {
            var section = phase.Object("end");
            var type = section.Text("type");
            PhaseEnd end = PhaseEnd.ByTime(0);
            switch (type)
            {
                case "time":
                    end = PhaseEnd.ByTime(section.Integer("seconds", 1));
                    section.Refuse("targetScore", "a fase termina por tempo; tire a meta ou use type \"score\"");
                    break;
                case "score":
                    int target = section.Integer("targetScore", 1);
                    end = PhaseEnd.ByScore(target);
                    section.Refuse("seconds", "a fase termina por pontuação; tire o tempo ou use type \"time\"");
                    if (target > 0 && pointsPerPlate > 0 && target % pointsPerPlate != 0)
                    {
                        section.Problem("targetScore", "a meta (" + target + ") precisa ser múltipla dos pontos por prato (" +
                                                       pointsPerPlate + ")");
                    }
                    break;
                case null:
                    section.Skip("seconds");
                    section.Skip("targetScore");
                    break;
                default:
                    section.Problem("type", "use \"time\" (tempo) ou \"score\" (pontuação); veio \"" + type + "\"");
                    section.Skip("seconds");
                    section.Skip("targetScore");
                    break;
            }
            section.Finish();
            return end;
        }

        /// <summary>
        /// One object of the file. Every read reports its own problem and returns a harmless
        /// value, so that a single pass finds all the problems. A section that is missing
        /// (Source null) was already reported and stays quiet.
        /// </summary>
        private sealed class Section
        {
            private readonly string _prefix;
            private readonly List<string> _problems;
            private readonly HashSet<string> _known = new HashSet<string>();

            public JObject Source { get; }

            public Section(JObject source, string prefix, List<string> problems)
            {
                Source = source;
                _prefix = prefix;
                _problems = problems;
            }

            /// <summary>Empty when the section is missing.</summary>
            public IEnumerable<string> FieldNames =>
                Source == null ? Enumerable.Empty<string>() : Source.Properties().Select(p => p.Name);

            public static Section From(JToken token, string prefix, string name, List<string> problems)
            {
                var source = token as JObject;
                if (source == null)
                {
                    problems.Add(name + ": precisa ser um objeto, entre { e }; veio " + Show(token));
                }
                return new Section(source, prefix, problems);
            }

            public static string Show(JToken token)
            {
                return token.ToString(Formatting.None);
            }

            public void Problem(string field, string message)
            {
                _problems.Add(_prefix + field + ": " + message);
            }

            /// <summary>Known field, read or reported somewhere else.</summary>
            public void Skip(string field)
            {
                _known.Add(field);
            }

            public void Refuse(string field, string message)
            {
                _known.Add(field);
                if (Source != null && Source.ContainsKey(field)) Problem(field, message);
            }

            /// <summary>A field nobody reads is usually a typing mistake, so it is a problem.</summary>
            public void Finish()
            {
                if (Source == null) return;
                foreach (var property in Source.Properties().Where(p => !_known.Contains(p.Name)))
                {
                    Problem(property.Name, "campo desconhecido");
                }
            }

            public Section Object(string field)
            {
                var token = Take(field);
                return token == null
                    ? new Section(null, _prefix + field + ".", _problems)
                    : From(token, _prefix + field + ".", _prefix + field, _problems);
            }

            public JArray Array(string field)
            {
                var token = Take(field);
                if (token == null) return null;
                if (token is JArray array) return array;
                Problem(field, "precisa ser uma lista, entre [ e ]; veio " + Show(token));
                return null;
            }

            public string Text(string field)
            {
                var token = Take(field);
                if (token == null) return null;
                if (token.Type == JTokenType.String && !string.IsNullOrWhiteSpace((string)token)) return (string)token;
                Problem(field, "precisa ser um texto; veio " + Show(token));
                return null;
            }

            /// <summary>whenInvalid: what the checks that depend on this field see when it can't be read.</summary>
            public bool Boolean(string field, bool whenInvalid = false)
            {
                var token = Take(field);
                if (token == null) return whenInvalid;
                if (token.Type == JTokenType.Boolean) return (bool)token;
                Problem(field, "precisa ser true ou false; veio " + Show(token));
                return whenInvalid;
            }

            /// <summary>For a field newer than files already in use: without it, false.</summary>
            public bool OptionalBoolean(string field)
            {
                return Source != null && Source.ContainsKey(field) && Boolean(field);
            }

            public int Integer(string field, int minimum)
            {
                var token = Take(field);
                if (token == null) return 0;
                if (token.Type == JTokenType.Integer && double.TryParse(Show(token),
                        System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var value)
                    && value >= minimum && value <= int.MaxValue)
                {
                    return (int)value;
                }
                Problem(field, "precisa ser um número inteiro, no mínimo " + minimum + "; veio " + Show(token));
                return 0;
            }

            public float Positive(string field)
            {
                var token = Take(field);
                return token == null ? 0f : Positive(field, token);
            }

            /// <summary>The field must be there; null means "not set in this phase".</summary>
            public float? PositiveOrNull(string field)
            {
                _known.Add(field);
                if (Source != null && Source.TryGetValue(field, out var token))
                {
                    return token.Type == JTokenType.Null ? (float?)null : Positive(field, token);
                }
                if (Source != null) Problem(field, "campo faltando (use null para não definir)");
                return null;
            }

            private float Positive(string field, JToken token)
            {
                if (TryNumber(token, out float value) && value > 0f) return value;
                Problem(field, "precisa ser um número maior que zero; veio " + Show(token));
                return 0f;
            }

            /// <summary>From 0 to 1 in steps of 0.01, because the game draws whole percentages.</summary>
            public float Chance(string field)
            {
                var token = Take(field);
                if (token == null) return 0f;
                if (TryNumber(token, out float value) && value >= 0f && value <= 1f &&
                    Math.Abs(value * 100.0 - Math.Round(value * 100.0)) < 1e-4)
                {
                    return value;
                }
                Problem(field, "precisa ser um número de 0 a 1, com até duas casas (0.25 é 25%); veio " + Show(token));
                return 0f;
            }

            /// <summary>As "#7B3FE4".</summary>
            public Color HexColor(string field)
            {
                var token = Take(field);
                if (token == null) return default;
                if (token.Type == JTokenType.String && Regex.IsMatch((string)token, "^#[0-9A-Fa-f]{6}$") &&
                    ColorUtility.TryParseHtmlString((string)token, out var color))
                {
                    return color;
                }
                Problem(field, "precisa ser uma cor como \"#7B3FE4\"; veio " + Show(token));
                return default;
            }

            public T Choice<T>(string field, T[] options) where T : struct
            {
                var token = Take(field);
                if (token == null) return default;
                foreach (var option in options)
                {
                    if (token.Type == JTokenType.String && (string)token == option.ToString()) return option;
                }
                Problem(field, "use " + string.Join(", ", options) + "; veio " + Show(token));
                return default;
            }

            private JToken Take(string field)
            {
                _known.Add(field);
                if (Source == null) return null;
                if (Source.TryGetValue(field, out var token)) return token;
                Problem(field, "campo faltando");
                return null;
            }

            private static bool TryNumber(JToken token, out float value)
            {
                value = 0f;
                if (token.Type != JTokenType.Integer && token.Type != JTokenType.Float) return false;
                if (!double.TryParse(Show(token), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out var number)) return false;
                value = (float)number;
                return !float.IsNaN(value) && !float.IsInfinity(value);
            }
        }
    }
}
