using System;
using System.Collections.Generic;
using Game.Gameplay.Campaign;
using Game.Gameplay.Objectives;
using Game.Time;

namespace Game.Gameplay.Scenarios
{
    /// <summary>
    /// Data-driven scenario specification for campaign initialization.
    /// Completely isolates scenario content from hardcoded simulation logic.
    /// </summary>
    public sealed class ScenarioDefinition
    {
        public string ScenarioId { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string HistoricalEra { get; init; } = "Bronze Age";
        public HistoricalDate StartingDate { get; init; } = new(-1250, 1, 1);
        public uint PlayerKingdomId { get; init; } = 1;
        public string PlayerPolityName { get; init; } = "Kingdom of Kemet (Upper & Lower Egypt)";
        public string CapitalSettlementName { get; init; } = "Thebes (Waset)";
        public string GeographicRegion { get; init; } = "Nile Valley & Delta";
        public int RecommendedDurationYears { get; init; } = 10;
        public string HistoricalContext { get; init; } = string.Empty;

        public List<string> StartingPressures { get; } = new();
        public List<CampaignObjective> Objectives { get; } = new();
        public List<VictoryType> AllowedVictories { get; } = new();
        public List<DefeatType> MonitoredDefeats { get; } = new();
    }

    /// <summary>
    /// Master repository of playable historical campaign scenarios.
    /// </summary>
    public sealed class ScenarioRegistry
    {
        private static ScenarioRegistry _instance;
        public static ScenarioRegistry Instance => _instance ??= new ScenarioRegistry();

        private readonly Dictionary<string, ScenarioDefinition> _scenarios = new(StringComparer.OrdinalIgnoreCase);

        public int ScenarioCount => _scenarios.Count;
        public IEnumerable<ScenarioDefinition> AllScenarios => _scenarios.Values;

        public ScenarioRegistry()
        {
            RegisterDefaultScenarios();
        }

        public void Register(ScenarioDefinition scenario)
        {
            if (scenario == null || string.IsNullOrEmpty(scenario.ScenarioId)) return;
            _scenarios[scenario.ScenarioId] = scenario;
        }

        public bool TryGetScenario(string scenarioId, out ScenarioDefinition scenario)
        {
            return _scenarios.TryGetValue(scenarioId, out scenario);
        }

        public ScenarioDefinition GetScenario(string scenarioId)
        {
            TryGetScenario(scenarioId, out var s);
            return s ?? GetDefaultScenario();
        }

        public ScenarioDefinition GetDefaultScenario()
        {
            return GetScenario("BronzeAgeNile");
        }

        private void RegisterDefaultScenarios()
        {
            // 1. Primary Scenario: Bronze Age Nile (1250 BCE)
            var nile = new ScenarioDefinition
            {
                ScenarioId = "BronzeAgeNile",
                Title = "The Black Land: Pharaoh's Inundation",
                HistoricalEra = "Late Bronze Age (New Kingdom)",
                StartingDate = new HistoricalDate(-1250, 1, 1),
                PlayerKingdomId = 1,
                PlayerPolityName = "Kingdom of Kemet (New Kingdom Egypt)",
                CapitalSettlementName = "Thebes (Waset)",
                GeographicRegion = "Nile River Basin & Levant Frontier",
                RecommendedDurationYears = 10,
                HistoricalContext = "Year 1250 BCE: Reigned under the 19th Dynasty. As Pharaoh, you command the sacred Black Land (Kemet). " +
                                    "Civilization depends upon the annual flood of the Nile (Akhet). You must harness the silt, feed the burgeoning population, " +
                                    "manage corvée labor, secure the royal granaries, and project divine legitimacy across Upper and Lower Egypt."
            };

            nile.StartingPressures.Add("Climatic dependency: Nile flood height fluctuates seasonally.");
            nile.StartingPressures.Add("Logistics: Grain storage decay and long-distance river transport.");
            nile.StartingPressures.Add("Geopolitical: Shifting coalitions and border raids along the Sinai-Levant frontier.");
            nile.StartingPressures.Add("Institutional: Royal palace treasury maintenance and corruption.");

            // Primary Objectives (Mandatory for victory)
            nile.Objectives.Add(new CampaignObjective
            {
                ObjectiveId = "OBJ_FOOD_SECURITY",
                Title = "Harness the Silt of Hapi",
                Description = "Accumulate and maintain at least 1,500 tons of emmer wheat and barley in royal granaries for 3 consecutive months.",
                Category = ObjectiveCategory.Survival,
                Class = ObjectiveClass.Primary,
                Status = ObjectiveStatus.Active,
                Metric = ObjectiveEvaluationMetric.FoodSecurityMonths,
                TargetValue = 1500f,
                RequiredMonthsDuration = 3
            });

            nile.Objectives.Add(new CampaignObjective
            {
                ObjectiveId = "OBJ_FISCAL_STABILITY",
                Title = "The Wealth of the White Walls",
                Description = "Maintain royal palace treasury reserves above 1,000 silver deben through sound harvest tithes and trade tariffs.",
                Category = ObjectiveCategory.Economic,
                Class = ObjectiveClass.Primary,
                Status = ObjectiveStatus.Active,
                Metric = ObjectiveEvaluationMetric.TreasuryDebenBalance,
                TargetValue = 1000f,
                RequiredMonthsDuration = 2
            });

            nile.Objectives.Add(new CampaignObjective
            {
                ObjectiveId = "OBJ_POPULATION_PROSPERITY",
                Title = "Prosperity of the Two Lands",
                Description = "Sustain a thriving urban and agrarian population of at least 10,000 citizens across Upper Egypt settlements.",
                Category = ObjectiveCategory.Civilizational,
                Class = ObjectiveClass.Primary,
                Status = ObjectiveStatus.Active,
                Metric = ObjectiveEvaluationMetric.TotalPopulationThreshold,
                TargetValue = 10000f,
                RequiredMonthsDuration = 1
            });

            // Secondary Objectives (Optional prestige/triumph)
            nile.Objectives.Add(new CampaignObjective
            {
                ObjectiveId = "OBJ_MILITARY_GARRISON",
                Title = "Shield of the Two Lands",
                Description = "Drill and equip at least 500 trained infantry and archers to secure the realm.",
                Category = ObjectiveCategory.Military,
                Class = ObjectiveClass.Secondary,
                Status = ObjectiveStatus.Available,
                Metric = ObjectiveEvaluationMetric.DrilledSoldiersCount,
                TargetValue = 500f,
                RequiredMonthsDuration = 1
            });

            nile.Objectives.Add(new CampaignObjective
            {
                ObjectiveId = "OBJ_MONUMENT_DEDICATION",
                Title = "Eternity in Stone",
                Description = "Complete the sacred temple monument complex in Thebes to immortalize the divine dynasty.",
                Category = ObjectiveCategory.Civilizational,
                Class = ObjectiveClass.Secondary,
                Status = ObjectiveStatus.Available,
                Metric = ObjectiveEvaluationMetric.MonumentCompletedCount,
                TargetValue = 1f,
                RequiredMonthsDuration = 1
            });

            nile.AllowedVictories.Add(VictoryType.HistoricalVictory);
            nile.AllowedVictories.Add(VictoryType.DevelopmentVictory);
            nile.AllowedVictories.Add(VictoryType.EconomicDominance);
            nile.AllowedVictories.Add(VictoryType.Sandbox);

            nile.MonitoredDefeats.Add(DefeatType.StateCollapse);
            nile.MonitoredDefeats.Add(DefeatType.ProlongedFamine);
            nile.MonitoredDefeats.Add(DefeatType.FiscalInsolvency);
            nile.MonitoredDefeats.Add(DefeatType.PopulationCollapse);

            Register(nile);

            // Register the 7 additional multi-era historical scenarios
            ScenarioExpansionRegistry.RegisterExpandedScenarios(this);
        }
    }
}
