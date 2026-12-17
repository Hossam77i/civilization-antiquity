using System;

namespace Game.Simulation.Diplomacy
{
    /// <summary>
    /// Represents a displaced demographic wave fleeing warfare, famine, or catastrophe.
    /// Moves along logistics corridors, carrying population numbers, technical skills,
    /// cultural traditions, and potential epidemic risks into host settlements.
    /// </summary>
    public sealed class RefugeeFlow
    {
        public uint FlowId { get; set; }
        public ushort OriginTerritoryId { get; set; }
        public uint DestinationSettlementId { get; set; }
        public int DisplacedHeadcount { get; set; }
        public float AverageSkillLevel { get; set; } // 0.0f to 1.0f
        public byte CraftSpecialization { get; set; } // CraftType (e.g. BronzeWorking, Pottery, etc.)
        public string CulturalTradition { get; set; }
        public int DaysInTransit { get; set; }
        public int TotalTransitDays { get; set; }
        public bool HasArrived { get; set; }
        public bool CarriesEpidemic { get; set; }

        public RefugeeFlow() { }

        public RefugeeFlow(
            uint flowId,
            ushort originTerritoryId,
            uint destinationSettlementId,
            int headcount,
            float skillLevel,
            byte craftSpec,
            string culturalTradition,
            int transitDays,
            bool carriesEpidemic = false)
        {
            FlowId = flowId;
            OriginTerritoryId = originTerritoryId;
            DestinationSettlementId = destinationSettlementId;
            DisplacedHeadcount = Math.Max(1, headcount);
            AverageSkillLevel = Math.Clamp(skillLevel, 0.0f, 1.0f);
            CraftSpecialization = craftSpec;
            CulturalTradition = culturalTradition ?? "Foreign Craftsmen";
            DaysInTransit = 0;
            TotalTransitDays = Math.Max(1, transitDays);
            HasArrived = false;
            CarriesEpidemic = carriesEpidemic;
        }

        /// <summary>
        /// Daily transit progress. Returns true upon arrival.
        /// Zero allocations.
        /// </summary>
        public bool StepDaily()
        {
            if (HasArrived) return false;
            DaysInTransit++;
            if (DaysInTransit >= TotalTransitDays)
            {
                HasArrived = true;
                return true;
            }
            return false;
        }
    }
}
