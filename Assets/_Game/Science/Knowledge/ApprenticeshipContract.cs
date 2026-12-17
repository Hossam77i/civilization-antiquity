using System;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Explicit human-to-human craft transmission contract.
    /// Stage 2.1-C-G-G: Apprenticeship & Tacit Knowledge Transfer.
    /// Pure domain model free of UnityEngine dependencies.
    /// </summary>
    public sealed class ApprenticeshipContract
    {
        public uint ContractId { get; init; }
        public uint KnowledgeId { get; init; }
        public KnowledgeHolderRef Master { get; init; }
        public KnowledgeHolderRef Apprentice { get; init; }
        public HistoricalDate StartDate { get; init; }
        public int RequiredTrials { get; init; }
        public int CompletedTrials { get; private set; }
        public float TransferFidelity { get; private set; }
        public bool IsCompleted { get; private set; }
        public bool IsTerminated { get; private set; }

        public ApprenticeshipContract(
            uint contractId,
            uint knowledgeId,
            KnowledgeHolderRef master,
            KnowledgeHolderRef apprentice,
            HistoricalDate startDate,
            int requiredTrials = 12,
            float initialFidelity = 0.50f)
        {
            ContractId = contractId;
            KnowledgeId = knowledgeId;
            Master = master;
            Apprentice = apprentice;
            StartDate = startDate;
            RequiredTrials = Math.Max(1, requiredTrials);
            CompletedTrials = 0;
            TransferFidelity = Math.Clamp(initialFidelity, 0.1f, 1.0f);
            IsCompleted = false;
            IsTerminated = false;
        }

        /// <summary>
        /// Executes a single practical training trial between master and apprentice.
        /// Advances apprentice practical mastery asymptotically.
        /// </summary>
        public bool StepTrial(
            KnowledgeHolding masterHolding,
            KnowledgeHolding apprenticeHolding,
            float languageCompatibility = 1.0f,
            float apprenticeAptitude = 0.60f)
        {
            if (IsCompleted || IsTerminated || masterHolding == null || apprenticeHolding == null)
                return false;

            CompletedTrials++;

            // Transfer efficiency modulated by master's teaching ability, language, and apprentice aptitude
            float masterTeaching = masterHolding.ComputeExplanationQuality();
            float trialFidelity = Math.Clamp(masterTeaching * 0.45f + apprenticeAptitude * 0.35f + languageCompatibility * 0.20f, 0.10f, 0.98f);
            TransferFidelity = TransferFidelity * 0.85f + trialFidelity * 0.15f;

            // Apprentice receives bounded tacit gains
            float gainAmount = 0.25f * TransferFidelity;
            apprenticeHolding.AdvancePracticalExperience(gainAmount, trials: 1);

            // Theoretical depth transfer
            if (masterHolding.ExplicitDepth > apprenticeHolding.ExplicitDepth)
            {
                float explicitGain = (masterHolding.ExplicitDepth - apprenticeHolding.ExplicitDepth) * 0.10f * TransferFidelity;
                apprenticeHolding.AdvanceTheoreticalStudy(explicitGain);
            }

            if (CompletedTrials >= RequiredTrials)
            {
                IsCompleted = true;
                if (apprenticeHolding.AccessLevel < KnowledgeAccessLevel.PracticallyUsable)
                {
                    apprenticeHolding.SetAccessLevel(KnowledgeAccessLevel.PracticallyUsable);
                }
            }

            return true;
        }

        public void Terminate()
        {
            IsTerminated = true;
        }
    }
}
