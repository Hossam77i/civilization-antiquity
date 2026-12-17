using System;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Local adaptation process calibrating foreign knowledge to domestic materials, climates, and tools.
    /// Stage 2.1-C-G-H: Local Assimilation.
    /// Foreign Knowledge -> Exposure -> Partial Understanding -> Local Experimentation -> Local Adaptation -> Local Practice -> Local Mastery.
    /// Pure domain model free of UnityEngine dependencies.
    /// </summary>
    public sealed class LocalAssimilationProject
    {
        public uint AssimilationId { get; init; }
        public uint KnowledgeId { get; init; }
        public uint WorkshopId { get; init; }
        public uint SettlementId { get; init; }
        public AssimilationStatus Status { get; private set; }
        public float Progress { get; private set; } // 0.0 to 1.0
        public float LocalMaterialSuitability { get; init; } // e.g. local clay or ore differences
        public float ClimateCompatibility { get; init; }       // e.g. humidity, seasonal rainfall
        public float InstitutionalReadiness { get; init; }    // guild support, apprentice base
        public int TrialsConducted { get; private set; }
        public int RequiredTrials { get; init; }
        public HistoricalDate StartDate { get; init; }
        public HistoricalDate CompletedDate { get; private set; }

        public LocalAssimilationProject(
            uint assimilationId,
            uint knowledgeId,
            uint workshopId,
            uint settlementId,
            float localMaterialSuitability = 0.75f,
            float climateCompatibility = 0.80f,
            float institutionalReadiness = 0.70f,
            int requiredTrials = 10,
            HistoricalDate startDate = default)
        {
            AssimilationId = assimilationId;
            KnowledgeId = knowledgeId;
            WorkshopId = workshopId;
            SettlementId = settlementId;
            LocalMaterialSuitability = Math.Clamp(localMaterialSuitability, 0.1f, 1.0f);
            ClimateCompatibility = Math.Clamp(climateCompatibility, 0.1f, 1.0f);
            InstitutionalReadiness = Math.Clamp(institutionalReadiness, 0.1f, 1.0f);
            RequiredTrials = Math.Max(1, requiredTrials);
            TrialsConducted = 0;
            Progress = 0.0f;
            Status = AssimilationStatus.InitialExposure;
            StartDate = startDate;
        }

        /// <summary>
        /// Executes an empirical trial calibrating foreign craft instructions to local resources.
        /// </summary>
        public bool StepTrial(
            KnowledgeHolding localHolding,
            HistoricalDate currentDate,
            float artisanAptitude = 0.70f)
        {
            if (Status == AssimilationStatus.FullyAssimilated || Status == AssimilationStatus.Failed)
                return false;

            TrialsConducted++;

            // Environmental and material friction factors
            float compatibilityFactor = LocalMaterialSuitability * 0.40f +
                                        ClimateCompatibility * 0.30f +
                                        InstitutionalReadiness * 0.30f;

            float trialEfficiency = compatibilityFactor * artisanAptitude;
            float progressDelta = (1.0f / RequiredTrials) * trialEfficiency;

            Progress = Math.Clamp(Progress + progressDelta, 0.0f, 1.0f);

            // Phase transitions
            if (Progress >= 0.75f)
            {
                Status = AssimilationStatus.EmpiricalCalibration;
            }
            else if (Progress >= 0.30f)
            {
                Status = AssimilationStatus.MaterialAdaptation;
            }

            // Practical holding gains from real adaptation trials
            if (localHolding != null)
            {
                localHolding.AdvancePracticalExperience(0.10f * trialEfficiency, trials: 1);
            }

            if (Progress >= 1.0f || TrialsConducted >= RequiredTrials * 2)
            {
                Status = AssimilationStatus.FullyAssimilated;
                CompletedDate = currentDate;

                if (localHolding != null)
                {
                    localHolding.SetAccessLevel(KnowledgeAccessLevel.PracticallyUsable);
                    localHolding.UpdateConfidence(Math.Min(1.0f, localHolding.Confidence + 0.15f));
                }
                return true; // Completed this step
            }

            return false;
        }

        public void Fail()
        {
            Status = AssimilationStatus.Failed;
        }
    }
}
