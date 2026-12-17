using System;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Represents the holding or possession of a specific scientific/technical knowledge definition
    /// by a single concrete holder (individual agent, institution, workshop, or archive).
    /// Maintains strict separation between canonical knowledge definition and holder-specific state.
    /// </summary>
    public sealed class KnowledgeHolding
    {
        public uint HoldingId { get; init; }
        public uint KnowledgeId { get; init; }
        public KnowledgeHolderRef Holder { get; init; }
        public HistoricalDate AcquisitionDate { get; init; }

        public KnowledgeAccessLevel AccessLevel { get; private set; }
        public float Confidence { get; private set; }
        public float PracticalMastery { get; private set; }
        public float TheoreticalUnderstanding { get; private set; }
        public float CodificationLevel { get; private set; }
        public float TacitDepth { get; private set; }
        public float ExplicitDepth { get; private set; }
        public float TeachingReadiness { get; private set; }
        public int ExperienceEvidenceCount { get; private set; }

        // State fields prepared for future decay/obsolescence systems (C-G-H / C-H)
        public HistoricalDate LastPracticedDate { get; private set; }
        public HistoricalDate LastVerifiedDate { get; private set; }
        public HistoricalDate LastAccessDate { get; private set; }
        public KnowledgeCondition Condition { get; private set; }
        public bool IsActive { get; private set; }

        public KnowledgeHolding(
            uint holdingId,
            uint knowledgeId,
            KnowledgeHolderRef holder,
            HistoricalDate acquisitionDate,
            KnowledgeAccessLevel accessLevel = KnowledgeAccessLevel.Understood,
            float confidence = 0.50f,
            float practicalMastery = 0.0f,
            float theoreticalUnderstanding = 0.50f,
            float codificationLevel = 0.20f,
            float tacitDepth = 0.30f,
            float explicitDepth = 0.20f,
            HistoricalDate lastPracticedDate = default,
            HistoricalDate lastVerifiedDate = default,
            HistoricalDate lastAccessDate = default,
            KnowledgeCondition condition = KnowledgeCondition.Good,
            bool isActive = true,
            float teachingReadiness = 0.0f,
            int experienceEvidenceCount = 0)
        {
            HoldingId = holdingId;
            KnowledgeId = knowledgeId;
            Holder = holder;
            AcquisitionDate = acquisitionDate;
            AccessLevel = accessLevel;
            Confidence = Math.Clamp(confidence, 0.0f, 1.0f);
            PracticalMastery = Math.Clamp(practicalMastery, 0.0f, 1.0f);
            TheoreticalUnderstanding = Math.Clamp(theoreticalUnderstanding, 0.0f, 1.0f);
            CodificationLevel = Math.Clamp(codificationLevel, 0.0f, 1.0f);
            TacitDepth = Math.Clamp(tacitDepth, 0.0f, 1.0f);
            ExplicitDepth = Math.Clamp(explicitDepth, 0.0f, 1.0f);
            TeachingReadiness = teachingReadiness > 0.0f ? Math.Clamp(teachingReadiness, 0.0f, 1.0f) : Math.Clamp(practicalMastery * 0.5f + theoreticalUnderstanding * 0.3f + tacitDepth * 0.2f, 0.0f, 1.0f);
            ExperienceEvidenceCount = Math.Max(0, experienceEvidenceCount);

            LastPracticedDate = lastPracticedDate != default ? lastPracticedDate : acquisitionDate;
            LastVerifiedDate = lastVerifiedDate != default ? lastVerifiedDate : acquisitionDate;
            LastAccessDate = lastAccessDate != default ? lastAccessDate : acquisitionDate;
            Condition = condition;
            IsActive = isActive;
        }

        public void SetAccessLevel(KnowledgeAccessLevel newLevel)
        {
            AccessLevel = newLevel;
        }

        public void UpdateMastery(float practical, float theoretical)
        {
            PracticalMastery = Math.Clamp(practical, 0.0f, 1.0f);
            TheoreticalUnderstanding = Math.Clamp(theoretical, 0.0f, 1.0f);
        }

        public void UpdateDepths(float tacit, float explicitDepth, float codification)
        {
            TacitDepth = Math.Clamp(tacit, 0.0f, 1.0f);
            ExplicitDepth = Math.Clamp(explicitDepth, 0.0f, 1.0f);
            CodificationLevel = Math.Clamp(codification, 0.0f, 1.0f);
        }

        public void UpdateConfidence(float confidence)
        {
            Confidence = Math.Clamp(confidence, 0.0f, 1.0f);
        }

        public void RecordPractice(HistoricalDate date)
        {
            LastPracticedDate = date;
            LastAccessDate = date;
        }

        public void RecordAccess(HistoricalDate date)
        {
            LastAccessDate = date;
        }

        public void RecordVerification(HistoricalDate date)
        {
            LastVerifiedDate = date;
            LastAccessDate = date;
        }

        public void SetCondition(KnowledgeCondition condition)
        {
            Condition = condition;
        }

        public void SetActive(bool active)
        {
            IsActive = active;
        }

        public void UpdateTeachingReadiness(float readiness)
        {
            TeachingReadiness = Math.Clamp(readiness, 0.0f, 1.0f);
        }

        public void UpdateTeachingReadiness()
        {
            TeachingReadiness = Math.Clamp(PracticalMastery * 0.45f + TheoreticalUnderstanding * 0.35f + TacitDepth * 0.20f, 0.0f, 1.0f);
        }

        public void RecordExperience(int trialCount = 1)
        {
            ExperienceEvidenceCount += Math.Max(0, trialCount);
            UpdateTeachingReadiness();
        }

        /// <summary>
        /// Incremental expertise acquisition from practical execution and trial production.
        /// Bounded with diminishing returns; does NOT use RPG XP.
        /// </summary>
        public void AdvancePracticalExperience(float amount, int trials = 1)
        {
            if (amount <= 0f) return;
            float gain = amount * (1.0f - PracticalMastery) * 0.5f;
            PracticalMastery = Math.Clamp(PracticalMastery + gain, 0.0f, 1.0f);

            float tacitGain = amount * (1.0f - TacitDepth) * 0.35f;
            TacitDepth = Math.Clamp(TacitDepth + tacitGain, 0.0f, 1.0f);

            ExperienceEvidenceCount += Math.Max(1, trials);

            TeachingReadiness = Math.Clamp(PracticalMastery * 0.5f + TheoreticalUnderstanding * 0.3f + TacitDepth * 0.2f, 0.0f, 1.0f);
        }

        /// <summary>
        /// Incremental expertise acquisition from theoretical study, research, and documentation inspection.
        /// Bounded with diminishing returns.
        /// </summary>
        public void AdvanceTheoreticalStudy(float amount)
        {
            if (amount <= 0f) return;
            float gain = amount * (1.0f - TheoreticalUnderstanding) * 0.5f;
            TheoreticalUnderstanding = Math.Clamp(TheoreticalUnderstanding + gain, 0.0f, 1.0f);

            float expGain = amount * (1.0f - ExplicitDepth) * 0.4f;
            ExplicitDepth = Math.Clamp(ExplicitDepth + expGain, 0.0f, 1.0f);

            TeachingReadiness = Math.Clamp(PracticalMastery * 0.5f + TheoreticalUnderstanding * 0.3f + TacitDepth * 0.2f, 0.0f, 1.0f);
        }

        // Causal system impact functions:
        public float ComputeProcessVariabilityModifier() => Math.Clamp(1.0f - (PracticalMastery * 0.45f + TacitDepth * 0.35f), 0.15f, 1.0f);
        public float ComputeDefectProbabilityModifier() => Math.Clamp(1.0f - (PracticalMastery * 0.65f + TacitDepth * 0.20f), 0.10f, 1.0f);
        public float ComputeExecutionReliability() => Math.Clamp(0.25f + TacitDepth * 0.45f + PracticalMastery * 0.30f, 0.10f, 1.0f);
        public float ComputeDocumentationFidelity() => Math.Clamp(ExplicitDepth * 0.65f + TheoreticalUnderstanding * 0.35f, 0.05f, 1.0f);
        public float ComputeExplanationQuality() => Math.Clamp(TeachingReadiness * 0.55f + ExplicitDepth * 0.45f, 0.05f, 1.0f);
    }
}
