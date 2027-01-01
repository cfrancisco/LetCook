using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Undercooked.Model;
using UnityEngine;

namespace Undercooked.Protocol
{
    /// <summary>
    /// What a session plays, already read and validated by ProtocolReader. Read-only: it holds
    /// from the start of the session to its end.
    /// Contract: specs/001-config-geral-pesquisa/contracts/protocol.md.
    /// </summary>
    public sealed class ProtocolConfig
    {
        public const int SupportedSchemaVersion = 1;

        /// <summary>
        /// The helpers of the game, always in the configuration. The position of each name is the
        /// AssistentIndex of its asset. The ones a researcher adds come after them.
        /// </summary>
        public static readonly string[] AssistantNames = { "Ana", "Breno", "Carlos", "Danilo", "Eva" };

        /// <summary>The helpers of the game and the ones added in the configuration.</summary>
        public const int MaxAssistants = 10;

        private readonly Dictionary<string, AssistantConfig> _assistants;

        public string StudyCode { get; }
        public int ConfigVersion { get; }
        /// <summary>In the order of the selection screen. The position of each one is its AssistentIndex.</summary>
        public IReadOnlyList<AssistantConfig> Assistants { get; }

        public PhaseConfig Training { get; }
        public IReadOnlyList<PhaseConfig> Phases { get; }

        /// <summary>How many deliveries the panel of the last deliveries looks at. Null: there is no panel.</summary>
        public int? LastDeliveriesPanel { get; }

        /// <summary>The configuration as it was read, to be stored with the results.</summary>
        public JObject Source { get; }

        public ProtocolConfig(string studyCode, int configVersion, IReadOnlyList<AssistantConfig> assistants,
            PhaseConfig training, IReadOnlyList<PhaseConfig> phases, int? lastDeliveriesPanel, JObject source)
        {
            StudyCode = studyCode;
            ConfigVersion = configVersion;
            Assistants = assistants;
            _assistants = assistants.ToDictionary(a => a.Name);
            Training = training;
            Phases = phases;
            LastDeliveriesPanel = lastDeliveriesPanel;
            Source = source;
        }

        /// <summary>Level 0 is the training, 1 is the first phase. Null when no phase is played.</summary>
        public PhaseConfig PhaseAt(int levelIndex)
        {
            if (levelIndex == 0) return Training;
            return levelIndex >= 1 && levelIndex <= Phases.Count ? Phases[levelIndex - 1] : null;
        }

        /// <summary>False before the training and after the last phase, when no phase is played.</summary>
        public bool HasAssistantAt(int levelIndex)
        {
            var phase = PhaseAt(levelIndex);
            return phase != null && phase.HasAssistant;
        }

        /// <summary>
        /// The assistant with the values used in that level: its own, except the speed when the
        /// phase sets one and what the perfect assistant changes. Null if the configuration doesn't
        /// know the name.
        /// </summary>
        public AssistantConfig AssistantAt(string name, int levelIndex)
        {
            if (string.IsNullOrEmpty(name) || !_assistants.TryGetValue(name, out var assistant)) return null;
            var phase = PhaseAt(levelIndex);
            if (phase == null) return assistant;
            if (phase.PerfectAssistant)
            {
                return assistant.With(phase.AssistantSpeed ?? PhaseConfig.PerfectAssistantSpeed, sleepChance: 0f);
            }
            return phase.AssistantSpeed.HasValue
                ? assistant.With(phase.AssistantSpeed.Value, assistant.SleepChance)
                : assistant;
        }
    }

    public sealed class AssistantConfig
    {
        public string Name { get; }
        public int Games { get; }
        public float Speed { get; }
        public float SleepChance { get; }
        public float ChopSeconds { get; }
        public ResponseType HelpFace { get; }

        /// <summary>Null for the helpers of the game, who have their own.</summary>
        public AssistantOutfit Outfit { get; }

        /// <summary>Whole percentage, as it is drawn and written to the CSV.</summary>
        public int SleepPercent => (int)Math.Round(SleepChance * 100.0);

        private const double GoodFrom = 2.35;
        private const double BadUpTo = 0.5;

        /// <summary>
        /// How much the helper helps, for the personality column of the CSV: speed x chance of staying
        /// awake, plus the face. The page of configurations shows the same (site/profile.js).
        /// </summary>
        public PersonalityType Personality
        {
            get
            {
                int face = HelpFace == ResponseType.Happy ? 1 : HelpFace == ResponseType.Angry ? -1 : 0;
                // Rounded, or 2.35 read from the file as a float would fall just below the limit.
                double score = Math.Round(Speed * (1.0 - SleepChance) + face, 4);
                return score >= GoodFrom ? PersonalityType.Good
                    : score <= BadUpTo ? PersonalityType.Bad
                    : PersonalityType.Neutral;
            }
        }

        public AssistantConfig(string name, int games, float speed, float sleepChance, float chopSeconds,
            ResponseType helpFace, AssistantOutfit outfit = null)
        {
            Name = name;
            Games = games;
            Speed = speed;
            SleepChance = sleepChance;
            ChopSeconds = chopSeconds;
            HelpFace = helpFace;
            Outfit = outfit;
        }

        public AssistantConfig With(float speed, float sleepChance)
        {
            return new AssistantConfig(Name, Games, speed, sleepChance, ChopSeconds, HelpFace, Outfit);
        }
    }

    /// <summary>Colors drawn by the page of configurations when the researcher adds a helper.</summary>
    public sealed class AssistantOutfit
    {
        public Color Hat { get; }
        public Color Clothes { get; }

        public AssistantOutfit(Color hat, Color clothes)
        {
            Hat = hat;
            Clothes = clothes;
        }
    }

    public sealed class PhaseConfig
    {
        /// <summary>Speed of the perfect assistant when the phase doesn't set another.</summary>
        public const float PerfectAssistantSpeed = 4f;

        /// <summary>
        /// False: the chef works alone. Nobody is chosen, no game is used and the passage is open.
        /// </summary>
        public bool HasAssistant { get; }

        /// <summary>
        /// Whoever the participant chooses never sleeps and walks fast in this phase, and still acts
        /// only when asked.
        /// </summary>
        public bool PerfectAssistant { get; }

        /// <summary>Without the two purple counters on the left, the chef reaches the other side of the kitchen.</summary>
        public bool OpenPassage { get; }

        /// <summary>A second delivery counter, on the chef's side of the kitchen.</summary>
        public bool ChefDelivery { get; }

        public PhaseEnd End { get; }
        public float ChefSpeed { get; }

        /// <summary>Null: each assistant uses its own speed.</summary>
        public float? AssistantSpeed { get; }

        public float OrderIntervalSeconds { get; }
        public int MaxConcurrentOrders { get; }
        public OrderExpiration Expiration { get; }
        public int PointsPerPlate { get; }
        public bool SpeedBonus { get; }

        /// <summary>Points of the lettuce dish. Null when the phase doesn't have lettuce.</summary>
        public int? LettucePoints { get; }

        public bool HasLettuce => LettucePoints.HasValue;

        /// <summary>The phase as it was read, to be stored with the results.</summary>
        public JObject Source { get; }

        public PhaseConfig(bool hasAssistant, bool perfectAssistant, bool openPassage, bool chefDelivery, PhaseEnd end,
            float chefSpeed, float? assistantSpeed, float orderIntervalSeconds, int maxConcurrentOrders, OrderExpiration expiration,
            int pointsPerPlate, bool speedBonus, int? lettucePoints, JObject source)
        {
            HasAssistant = hasAssistant;
            PerfectAssistant = perfectAssistant;
            OpenPassage = openPassage;
            ChefDelivery = chefDelivery;
            End = end;
            ChefSpeed = chefSpeed;
            AssistantSpeed = assistantSpeed;
            OrderIntervalSeconds = orderIntervalSeconds;
            MaxConcurrentOrders = maxConcurrentOrders;
            Expiration = expiration;
            PointsPerPlate = pointsPerPlate;
            SpeedBonus = speedBonus;
            LettucePoints = lettucePoints;
            Source = source;
        }

        /// <summary>Points for delivering this dish, without the bonus.</summary>
        public int PointsFor(IngredientType dish)
        {
            return dish == IngredientType.Lettuce && LettucePoints.HasValue ? LettucePoints.Value : PointsPerPlate;
        }

        /// <summary>Extra points for a fast delivery: 0, 2, 4 or 6, by how much of the order's time is left.</summary>
        public int BonusFor(float remainingSeconds, float totalSeconds)
        {
            if (!SpeedBonus) return 0;
            float ratio = remainingSeconds / totalSeconds;
            if (ratio > 0.75f) return 6;
            if (ratio > 0.5f) return 4;
            return ratio > 0.25f ? 2 : 0;
        }
    }

    /// <summary>A phase ends by time or by score, never by both.</summary>
    public sealed class PhaseEnd
    {
        /// <summary>Null when the phase ends by score.</summary>
        public int? Seconds { get; }

        /// <summary>Null when the phase ends by time.</summary>
        public int? TargetScore { get; }

        public bool IsByScore => TargetScore.HasValue;

        private PhaseEnd(int? seconds, int? targetScore)
        {
            Seconds = seconds;
            TargetScore = targetScore;
        }

        public static PhaseEnd ByTime(int seconds) => new PhaseEnd(seconds, null);
        public static PhaseEnd ByScore(int targetScore) => new PhaseEnd(null, targetScore);

        /// <summary>Always false in a phase that ends by time.</summary>
        public bool IsReachedBy(int score) => TargetScore.HasValue && score >= TargetScore.Value;
    }

    public sealed class OrderExpiration
    {
        public bool Enabled { get; }
        public float Seconds { get; }

        /// <summary>Points lost each time an order expires (positive number).</summary>
        public int Penalty { get; }

        public OrderExpiration(bool enabled, float seconds, int penalty)
        {
            Enabled = enabled;
            Seconds = seconds;
            Penalty = penalty;
        }
    }
}
