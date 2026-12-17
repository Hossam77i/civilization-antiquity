using Game.Time;

namespace Game.Simulation.Hazards
{
    /// <summary>
    /// Realized natural disaster state actively impacting or recovering a settlement.
    /// Tracks casualties, structural destruction, response phases, and reconstruction status.
    /// </summary>
    public sealed class ActiveDisasterEvent
    {
        public uint DisasterId { get; init; }
        public HazardType Type { get; init; }
        public HazardMagnitudeTier Magnitude { get; init; }
        public uint SettlementId { get; init; }
        public ushort TerritoryId { get; init; }
        public HistoricalDate OccurrenceDate { get; init; }

        public DisasterResponsePhase CurrentPhase { get; set; }
        public byte PhaseDaysRemaining { get; set; }

        public uint TotalFatalitiesSustained { get; set; }
        public uint TotalInjuriesSustained { get; set; }
        public uint DisplacedPopulation { get; set; }

        public float InfrastructureDamagePercentage { get; set; } // 0.0 to 1.0
        public float AgriculturalDamagePercentage { get; set; }   // 0.0 to 1.0
        public float MarketStockDamagePercentage { get; set; }     // 0.0 to 1.0

        public uint AssociatedChronicleRecordId { get; set; }
        public bool IsResolved { get; set; }

        public ActiveDisasterEvent(
            uint disasterId,
            HazardType type,
            HazardMagnitudeTier magnitude,
            uint settlementId,
            ushort territoryId,
            HistoricalDate occurrenceDate,
            uint associatedChronicleRecordId = 0)
        {
            DisasterId = disasterId;
            Type = type;
            Magnitude = magnitude;
            SettlementId = settlementId;
            TerritoryId = territoryId;
            OccurrenceDate = occurrenceDate;
            AssociatedChronicleRecordId = associatedChronicleRecordId;

            CurrentPhase = DisasterResponsePhase.AcuteImpactAndRescue;
            PhaseDaysRemaining = (byte)(3 * (byte)magnitude);
            IsResolved = false;
        }

        public void StepDaily()
        {
            if (IsResolved) return;

            if (PhaseDaysRemaining > 0)
            {
                PhaseDaysRemaining--;
                return;
            }

            // Transition to next phase
            switch (CurrentPhase)
            {
                case DisasterResponsePhase.AcuteImpactAndRescue:
                    CurrentPhase = DisasterResponsePhase.EmergencyReliefDistribution;
                    PhaseDaysRemaining = 7;
                    break;

                case DisasterResponsePhase.EmergencyReliefDistribution:
                    CurrentPhase = DisasterResponsePhase.SanitationAndTriage;
                    PhaseDaysRemaining = 14;
                    break;

                case DisasterResponsePhase.SanitationAndTriage:
                    CurrentPhase = DisasterResponsePhase.ReconstructionAndRepair;
                    PhaseDaysRemaining = 30;
                    break;

                case DisasterResponsePhase.ReconstructionAndRepair:
                    CurrentPhase = DisasterResponsePhase.RecoveryAndMemorial;
                    PhaseDaysRemaining = 10;
                    break;

                case DisasterResponsePhase.RecoveryAndMemorial:
                    IsResolved = true;
                    break;
            }
        }
    }
}
