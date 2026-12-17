using System;

namespace Game.Simulation.Culture
{
    /// <summary>
    /// Aggregate monthly movement of pilgrims, travelers, and foreign merchants between settlements.
    /// Governed by distance friction, road safety, origin surplus population, and destination attraction strength.
    /// </summary>
    public sealed class TouristFlow
    {
        public uint OriginSettlementId { get; init; }
        public uint DestinationSettlementId { get; init; }
        public uint MonthlyTravelerCount { get; set; }
        public float AverageSpendingPerVisitorDeben { get; set; }
        public float TransitSafetyMultiplier { get; set; } // 0.0 to 1.0 (war/bandits/hazards suppress transit)
        public float DistanceFriction { get; set; }

        public TouristFlow(
            uint originSettlementId,
            uint destinationSettlementId,
            uint monthlyTravelerCount = 0,
            float averageSpendingPerVisitorDeben = 0.50f,
            float transitSafetyMultiplier = 1.0f,
            float distanceFriction = 1.0f)
        {
            OriginSettlementId = originSettlementId;
            DestinationSettlementId = destinationSettlementId;
            MonthlyTravelerCount = monthlyTravelerCount;
            AverageSpendingPerVisitorDeben = averageSpendingPerVisitorDeben;
            TransitSafetyMultiplier = transitSafetyMultiplier;
            DistanceFriction = distanceFriction;
        }

        public float CalculateTotalMonthlyExpenditure()
        {
            return MonthlyTravelerCount * AverageSpendingPerVisitorDeben;
        }
    }
}
