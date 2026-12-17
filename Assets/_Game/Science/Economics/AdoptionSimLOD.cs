using System;

namespace Game.Science.Economics
{
    /// <summary>
    /// LOD 1 Regional aggregation of technology adoptions across a settlement market basin.
    /// </summary>
    public readonly struct RegionalAdoptionSummary
    {
        public readonly uint SettlementId;
        public readonly int ActiveAdoptionsCount;
        public readonly float TotalInvestedCapitalDeben;
        public readonly float TotalWeeklyOutputKg;
        public readonly float AverageGrossMarginRatio;

        public RegionalAdoptionSummary(
            uint settlementId,
            int activeCount,
            float investedCapital,
            float weeklyOutput,
            float avgMargin)
        {
            SettlementId = settlementId;
            ActiveAdoptionsCount = activeCount;
            TotalInvestedCapitalDeben = investedCapital;
            TotalWeeklyOutputKg = weeklyOutput;
            AverageGrossMarginRatio = avgMargin;
        }
    }

    /// <summary>
    /// LOD 2 Polity aggregation of technology adoption and capital deployment across a kingdom.
    /// </summary>
    public readonly struct PolityAdoptionSummary
    {
        public readonly uint KingdomId;
        public readonly int TotalActiveAdoptions;
        public readonly float TotalCommittedCapitalDeben;
        public readonly float TotalWeeklyOutputKg;

        public PolityAdoptionSummary(
            uint kingdomId,
            int activeCount,
            float committedCapital,
            float weeklyOutput)
        {
            KingdomId = kingdomId;
            TotalActiveAdoptions = activeCount;
            TotalCommittedCapitalDeben = committedCapital;
            TotalWeeklyOutputKg = weeklyOutput;
        }
    }

    /// <summary>
    /// LOD 3 Macro civilization-scale summary of technology prevalence and industrial utilization.
    /// </summary>
    public readonly struct CivilizationAdoptionSummary
    {
        public readonly int TotalAdoptions;
        public readonly int ActiveAdoptions;
        public readonly float TotalGlobalCapitalCommitted;
        public readonly float AverageCapacityUtilization;

        public CivilizationAdoptionSummary(
            int totalAdoptions,
            int activeAdoptions,
            float totalCapital,
            float avgUtilization)
        {
            TotalAdoptions = totalAdoptions;
            ActiveAdoptions = activeAdoptions;
            TotalGlobalCapitalCommitted = totalCapital;
            AverageCapacityUtilization = avgUtilization;
        }
    }
}
