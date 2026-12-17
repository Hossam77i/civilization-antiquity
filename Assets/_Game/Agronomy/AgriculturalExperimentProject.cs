using System;
using Game.Economy.Agriculture;

namespace Game.Agronomy
{
    /// <summary>
    /// Runtime persistent state for an active or completed agricultural experiment or domestication trial.
    /// Consumes real physical seeds, labor, water, and capital.
    /// Manages uncertainty reduction, trait selection, and general knowledge generation on both success and failure.
    /// </summary>
    public sealed class AgriculturalExperimentProject
    {
        public uint ExperimentId { get; init; }
        public uint KingdomId { get; init; }
        public uint SettlementId { get; init; }
        public AgriculturalTrialType TrialType { get; init; }
        public AdaptationPathway Pathway { get; init; }
        public string Title { get; init; }

        // Targets
        public ushort TargetCropId { get; init; }
        public uint TargetVarietyId { get; set; }
        public LivestockSpecies TargetLivestockSpecies { get; init; }
        public uint TargetBreedId { get; set; }

        // Human Capital & Institutional Sponsor
        public uint LeadAgronomistAgentId { get; set; } // LOD 0 IndividualAgentState
        public uint SponsoringInstitutionId { get; set; } // AgriculturalTrialStation or BreedingStation

        // Physical Resource Staging & Consumption
        public float PledgedSeedKg { get; set; }
        public float ExpendedSeedKg { get; set; }
        public float PledgedCapitalSilverDeben { get; set; }
        public float ExpendedCapitalSilverDeben { get; set; }
        public float RequiredLaborHours { get; set; }
        public float CompletedLaborHours { get; set; }

        // Trial Temporal Pacing & Uncertainty Reduction
        public int RequiredSeasons { get; set; }         // Number of harvest cycles needed to complete trial
        public int CompletedSeasons { get; set; }
        public float CurrentUncertainty { get; set; }    // 1.0 down to 0.0 (Uncertainty reduces as observations accrue)
        public float AccumulatedObservations { get; set; } // Accrued empirical field notes
        public float EnvironmentalStressFactor { get; set; } // Artificial or natural drought/salinity stress applied

        // Outcome State
        public TrialOutcome Outcome { get; set; } = TrialOutcome.InProgress;
        public bool IsCompleted => Outcome != TrialOutcome.InProgress;
        public bool IsSuccessful => Outcome == TrialOutcome.SuccessfulAdaptation || Outcome == TrialOutcome.PartialAdaptationWithTradeoff;
        public float ResultingKnowledgeScore { get; set; }
        public uint ProducedVarietyId { get; set; }      // Newly stabilized cultivar or landrace resulting from trial
        public uint ProducedBreedId { get; set; }        // Newly stabilized livestock breed resulting from trial

        // Configurable Calibration Parameters (Failure to Knowledge Conversion)
        public float ObservationToKnowledgeRatio { get; set; } = 0.40f; // Calibrated ratio of accrued notes to knowledge
        public float FailureKnowledgeBaseline { get; set; } = 10.0f;    // Baseline empirical knowledge yielded by failure

        public AgriculturalExperimentProject(
            uint experimentId,
            uint kingdomId,
            uint settlementId,
            AgriculturalTrialType trialType,
            AdaptationPathway pathway,
            string title,
            ushort targetCropId = 0,
            uint targetVarietyId = 0,
            LivestockSpecies targetSpecies = LivestockSpecies.Cattle,
            uint targetBreedId = 0,
            uint leadAgentId = 0,
            uint institutionId = 0,
            float pledgedSeedKg = 50f,
            float pledgedCapital = 25f,
            float requiredLabor = 480f,
            int requiredSeasons = 2,
            float stressFactor = 0.5f)
        {
            ExperimentId = experimentId;
            KingdomId = kingdomId;
            SettlementId = settlementId;
            TrialType = trialType;
            Pathway = pathway;
            Title = title ?? throw new ArgumentNullException(nameof(title));
            TargetCropId = targetCropId;
            TargetVarietyId = targetVarietyId;
            TargetLivestockSpecies = targetSpecies;
            TargetBreedId = targetBreedId;
            LeadAgronomistAgentId = leadAgentId;
            SponsoringInstitutionId = institutionId;

            PledgedSeedKg = Math.Max(1.0f, pledgedSeedKg);
            ExpendedSeedKg = 0f;
            PledgedCapitalSilverDeben = Math.Max(0.0f, pledgedCapital);
            ExpendedCapitalSilverDeben = 0f;
            RequiredLaborHours = Math.Max(50f, requiredLabor);
            CompletedLaborHours = 0f;

            RequiredSeasons = Math.Max(1, requiredSeasons);
            CompletedSeasons = 0;
            CurrentUncertainty = 1.0f;
            AccumulatedObservations = 0f;
            EnvironmentalStressFactor = Math.Clamp(stressFactor, 0.0f, 1.0f);
            Outcome = TrialOutcome.InProgress;
        }

        /// <summary>
        /// Advances seasonal experiment progress. Consumes pledged physical capital and labor.
        /// Reduces uncertainty and generates observations.
        /// Zero allocations.
        /// </summary>
        public void AdvanceSeasonProgress(float agronomistSkillMultiplier, float institutionEfficiency, float weatherFavorability)
        {
            if (IsCompleted) return;

            CompletedSeasons++;
            float seasonalSeedConsumption = PledgedSeedKg / RequiredSeasons;
            ExpendedSeedKg += seasonalSeedConsumption;

            float seasonalCapitalSpend = PledgedCapitalSilverDeben / RequiredSeasons;
            ExpendedCapitalSilverDeben += seasonalCapitalSpend;

            float seasonalLabor = RequiredLaborHours / RequiredSeasons;
            CompletedLaborHours += seasonalLabor;

            // Uncertainty reduction depends on agronomist skill and institution efficiency
            float progressFactor = (agronomistSkillMultiplier * 0.5f) + (institutionEfficiency * 0.5f);
            float uncertaintyReduction = 0.45f * progressFactor * weatherFavorability;
            CurrentUncertainty = Math.Max(0.05f, CurrentUncertainty - uncertaintyReduction);
            AccumulatedObservations += 25f * progressFactor;
        }
    }
}
