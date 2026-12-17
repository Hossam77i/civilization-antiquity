using System;
using Game.Gameplay.Campaign;
using Game.Simulation.Monuments;
using Game.Simulation.World;

namespace Game.Gameplay.Objectives
{
    public enum ObjectiveEvaluationMetric : byte
    {
        Custom = 0,
        FoodSecurityMonths = 1,
        TreasuryDebenBalance = 2,
        TotalPopulationThreshold = 3,
        DrilledSoldiersCount = 4,
        ActiveTradeRoutesCount = 5,
        MonumentCompletedCount = 6,
        IrrigatedParcelsCount = 7,
        StateCapacityScore = 8,
        SurviveYearsDuration = 9
    }

    /// <summary>
    /// Causally evaluated campaign objective.
    /// Progress directly reflects physical and institutional simulation state.
    /// Strictly eliminates artificial/gamified progress modifiers.
    /// </summary>
    public sealed class CampaignObjective
    {
        public string ObjectiveId { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public ObjectiveCategory Category { get; init; } = ObjectiveCategory.Survival;
        public ObjectiveClass Class { get; init; } = ObjectiveClass.Primary;
        public ObjectiveStatus Status { get; set; } = ObjectiveStatus.Available;
        public ObjectiveEvaluationMetric Metric { get; init; } = ObjectiveEvaluationMetric.Custom;

        public float TargetValue { get; init; } = 1.0f;
        public float CurrentValue { get; private set; } = 0.0f;
        public float Progress { get; private set; } = 0.0f; // 0.0 to 1.0
        public string FailureReason { get; private set; } = string.Empty;
        public string ProgressSummary => Status == ObjectiveStatus.Failed && !string.IsNullOrEmpty(FailureReason) 
            ? $"Failed: {FailureReason}" 
            : $"{CurrentValue:F0} / {TargetValue:F0} ({Progress * 100f:F0}%)";

        public int ConsecutiveMonthsSatisfied { get; set; } = 0;
        public int RequiredMonthsDuration { get; init; } = 1;

        public Func<SimulationWorld, uint, float> CustomEvaluator { get; init; }

        public void Activate()
        {
            if (Status == ObjectiveStatus.Available || Status == ObjectiveStatus.Locked)
            {
                Status = ObjectiveStatus.Active;
            }
        }

        public void Evaluate(SimulationWorld world, uint playerKingdomId)
        {
            if (Status == ObjectiveStatus.Completed || Status == ObjectiveStatus.Failed || Status == ObjectiveStatus.Abandoned)
            {
                return;
            }

            if (world == null) return;

            float val = 0f;

            if (CustomEvaluator != null)
            {
                val = CustomEvaluator(world, playerKingdomId);
            }
            else
            {
                val = EvaluateBuiltInMetric(world, playerKingdomId);
            }

            CurrentValue = val;

            if (TargetValue > 0.0001f)
            {
                Progress = Math.Clamp(CurrentValue / TargetValue, 0.0f, 1.0f);
            }
            else
            {
                Progress = CurrentValue >= TargetValue ? 1.0f : 0.0f;
            }

            // Duration requirement logic (e.g. maintain for 12 months)
            if (CurrentValue >= TargetValue)
            {
                ConsecutiveMonthsSatisfied++;
                if (ConsecutiveMonthsSatisfied >= RequiredMonthsDuration)
                {
                    Status = ObjectiveStatus.Completed;
                    Progress = 1.0f;
                    return;
                }
            }
            else
            {
                ConsecutiveMonthsSatisfied = 0;
            }

            if (Status == ObjectiveStatus.Active && Progress > 0.01f)
            {
                Status = ObjectiveStatus.Progressing;
            }
        }

        public void Fail(string reason)
        {
            FailureReason = reason ?? "Failed";
            Status = ObjectiveStatus.Failed;
        }

        private float EvaluateBuiltInMetric(SimulationWorld world, uint playerKingdomId)
        {
            var polity = world.GetPolity(playerKingdomId);

            switch (Metric)
            {
                case ObjectiveEvaluationMetric.TreasuryDebenBalance:
                    return polity?.TreasurySilverDeben ?? 0f;

                case ObjectiveEvaluationMetric.FoodSecurityMonths:
                    return polity?.GranaryGrainTons ?? 0f;

                case ObjectiveEvaluationMetric.TotalPopulationThreshold:
                    uint totalPop = 0;
                    if (world.SettlementsMap != null)
                    {
                        foreach (var kvp in world.SettlementsMap)
                        {
                            if (kvp.Value.KingdomId == playerKingdomId)
                            {
                                totalPop += kvp.Value.TotalPopulation;
                            }
                        }
                    }
                    return totalPop;

                case ObjectiveEvaluationMetric.DrilledSoldiersCount:
                    uint troops = 0;
                    if (world.SettlementsMap != null)
                    {
                        foreach (var kvp in world.SettlementsMap)
                        {
                            if (kvp.Value.KingdomId == playerKingdomId && kvp.Value.Formations != null)
                            {
                                for (int f = 0; f < kvp.Value.Formations.Count; f++)
                                {
                                    troops += kvp.Value.Formations[f].TotalHeadcount;
                                }
                            }
                        }
                    }
                    return troops;

                case ObjectiveEvaluationMetric.ActiveTradeRoutesCount:
                    return world.SettlementsMap?.Count ?? 0;

                case ObjectiveEvaluationMetric.MonumentCompletedCount:
                    int completed = 0;
                    if (world.Monuments?.Projects != null)
                    {
                        for (int i = 0; i < world.Monuments.Projects.Count; i++)
                        {
                            var p = world.Monuments.Projects[i];
                            if (p.KingdomId == playerKingdomId && p.CurrentPhase == MonumentProjectPhase.CompletedActive)
                            {
                                completed++;
                            }
                        }
                    }
                    return completed;

                case ObjectiveEvaluationMetric.IrrigatedParcelsCount:
                    return world.Parcels?.Count ?? 0;

                case ObjectiveEvaluationMetric.StateCapacityScore:
                    return polity != null ? polity.Capacity.FiscalCapacity : 0.5f;

                default:
                    return 0f;
            }
        }
    }
}
