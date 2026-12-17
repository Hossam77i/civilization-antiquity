using System;
using System.Collections.Generic;
using Game.Gameplay.Objectives;
using Game.Gameplay.Scenarios;
using Game.Simulation.World;
using Game.Time;

namespace Game.Gameplay.Campaign
{
    /// <summary>
    /// Pure C# container representing the active campaign playthrough session.
    /// Manages player identity, scenario objectives, milestone accomplishments,
    /// victory/defeat outcome state, and multidimensional historical scoring.
    /// Strictly 0 UnityEngine dependencies.
    /// </summary>
    public sealed class PlayerCampaignState
    {
        public string CampaignId { get; set; } = Guid.NewGuid().ToString("N")[..12];
        public string ScenarioId { get; set; } = string.Empty;
        public string ScenarioTitle { get; set; } = string.Empty;
        public uint PlayerKingdomId { get; set; } = 1;
        public string PlayerPolityName { get; set; } = string.Empty;
        public HistoricalDate StartDate { get; set; }
        public HistoricalDate CurrentDate { get; set; }
        public int ElapsedDays { get; set; } = 0;
        public CampaignDifficulty Difficulty { get; set; } = CampaignDifficulty.HistoricalRealistic;
        public CampaignLifecycleStatus Status { get; set; } = CampaignLifecycleStatus.Active;

        public VictoryType Victory { get; set; } = VictoryType.None;
        public DefeatType Defeat { get; set; } = DefeatType.None;
        public string CausalOutcomeExplanation { get; set; } = string.Empty;

        public List<CampaignObjective> Objectives { get; } = new(16);
        public List<string> CompletedMilestones { get; } = new(32);
        public List<string> DecisionsLog { get; } = new(64);

        public Dictionary<CampaignScoreDimension, float> MultidimensionalScore { get; } = new(8);

        public bool IsActive => Status == CampaignLifecycleStatus.Active;
        public bool IsConcluded => Status == CampaignLifecycleStatus.Victory || Status == CampaignLifecycleStatus.Defeat || Status == CampaignLifecycleStatus.Completed;

        public PlayerCampaignState()
        {
            InitializeScoreDimensions();
        }

        public void InitializeFromScenario(ScenarioDefinition scenario, CampaignDifficulty difficulty)
        {
            if (scenario == null) return;

            ScenarioId = scenario.ScenarioId;
            ScenarioTitle = scenario.Title;
            PlayerKingdomId = scenario.PlayerKingdomId;
            PlayerPolityName = scenario.PlayerPolityName;
            StartDate = scenario.StartingDate;
            CurrentDate = scenario.StartingDate;
            ElapsedDays = 0;
            Difficulty = difficulty;
            Status = CampaignLifecycleStatus.Active;
            Victory = VictoryType.None;
            Defeat = DefeatType.None;
            CausalOutcomeExplanation = string.Empty;

            Objectives.Clear();
            CompletedMilestones.Clear();
            DecisionsLog.Clear();

            for (int i = 0; i < scenario.Objectives.Count; i++)
            {
                var proto = scenario.Objectives[i];
                var obj = new CampaignObjective
                {
                    ObjectiveId = proto.ObjectiveId,
                    Title = proto.Title,
                    Description = proto.Description,
                    Category = proto.Category,
                    Class = proto.Class,
                    Status = proto.Status,
                    Metric = proto.Metric,
                    TargetValue = proto.TargetValue,
                    RequiredMonthsDuration = proto.RequiredMonthsDuration,
                    CustomEvaluator = proto.CustomEvaluator
                };
                Objectives.Add(obj);
            }

            InitializeScoreDimensions();
        }

        private void InitializeScoreDimensions()
        {
            MultidimensionalScore.Clear();
            MultidimensionalScore[CampaignScoreDimension.PopulationResilience] = 50f;
            MultidimensionalScore[CampaignScoreDimension.InstitutionalHealth] = 50f;
            MultidimensionalScore[CampaignScoreDimension.EconomicCapacity] = 50f;
            MultidimensionalScore[CampaignScoreDimension.TechnologicalReach] = 50f;
            MultidimensionalScore[CampaignScoreDimension.MilitarySecurity] = 50f;
            MultidimensionalScore[CampaignScoreDimension.DiplomaticPrestige] = 50f;
            MultidimensionalScore[CampaignScoreDimension.InfrastructureScale] = 50f;
            MultidimensionalScore[CampaignScoreDimension.CulturalLegacy] = 50f;
        }

        public void RecordMilestone(string milestoneName)
        {
            if (!string.IsNullOrEmpty(milestoneName) && !CompletedMilestones.Contains(milestoneName))
            {
                CompletedMilestones.Add(milestoneName);
            }
        }

        public void RecordDecision(string decisionSummary)
        {
            if (!string.IsNullOrEmpty(decisionSummary))
            {
                DecisionsLog.Add($"[{CurrentDate}] {decisionSummary}");
            }
        }

        public void UpdateMultidimensionalScore(SimulationWorld world)
        {
            if (world == null) return;
            var polity = world.GetPolity(PlayerKingdomId);
            if (polity == null) return;

            // 1. Population resilience: based on total population & health stability
            uint pop = 0;
            if (world.SettlementsMap != null)
            {
                foreach (var kvp in world.SettlementsMap)
                {
                    if (kvp.Value.KingdomId == PlayerKingdomId)
                    {
                        pop += kvp.Value.TotalPopulation;
                    }
                }
            }
            MultidimensionalScore[CampaignScoreDimension.PopulationResilience] = Math.Clamp(pop / 150f, 10f, 100f);

            // 2. Institutional health: legitimacy & average corruption
            float instHealth = (polity.Legitimacy * 0.7f + (1.0f - polity.AverageCorruption) * 0.3f) * 100f;
            MultidimensionalScore[CampaignScoreDimension.InstitutionalHealth] = Math.Clamp(instHealth, 0f, 100f);

            // 3. Economic capacity: treasury & granary stores
            float ecoCap = ((polity.TreasurySilverDeben / 2000f) * 50f + (polity.GranaryGrainTons / 2000f) * 50f);
            MultidimensionalScore[CampaignScoreDimension.EconomicCapacity] = Math.Clamp(ecoCap, 10f, 100f);

            // 4. Military security: armed troops
            uint troops = 0;
            if (world.SettlementsMap != null)
            {
                foreach (var kvp in world.SettlementsMap)
                {
                    if (kvp.Value.KingdomId == PlayerKingdomId && kvp.Value.Formations != null)
                    {
                        for (int f = 0; f < kvp.Value.Formations.Count; f++)
                        {
                            troops += kvp.Value.Formations[f].TotalHeadcount;
                        }
                    }
                }
            }
            MultidimensionalScore[CampaignScoreDimension.MilitarySecurity] = Math.Clamp(troops / 10f, 10f, 100f);
        }

        public void ContinueInSandbox()
        {
            Status = CampaignLifecycleStatus.Active;
        }
    }
}
