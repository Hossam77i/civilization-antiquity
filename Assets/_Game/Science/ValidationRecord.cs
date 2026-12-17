using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Science
{
    /// <summary>
    /// Empirical validation record establishing independent replicability and defect bounds (Tier 6).
    /// Proves that a prototype and technique reliably function across different researchers and institutions.
    /// </summary>
    public sealed class ValidationRecord
    {
        public uint ValidationId { get; init; }
        public uint PrototypeId { get; init; }
        public uint TechniqueId { get; init; }
        public ushort IndependentReplications { get; private set; }
        public ushort SuccessfulReplications { get; private set; }
        public float SuccessRate => IndependentReplications == 0 ? 0f : (float)SuccessfulReplications / IndependentReplications;
        public float EvidenceQuality { get; private set; }
        public float ValidationConfidence { get; private set; }
        public List<uint> ValidatingAgentIds { get; }
        public List<uint> ValidatingInstitutionIds { get; }
        public HistoricalDate ValidatedDate { get; init; }
        public bool IsFullyValidated { get; private set; }

        public ValidationRecord(
            uint validationId,
            uint prototypeId,
            uint techniqueId,
            HistoricalDate validatedDate)
        {
            ValidationId = validationId;
            PrototypeId = prototypeId;
            TechniqueId = techniqueId;
            IndependentReplications = 0;
            SuccessfulReplications = 0;
            EvidenceQuality = 0.5f;
            ValidationConfidence = 0.20f;
            ValidatingAgentIds = new List<uint>(8);
            ValidatingInstitutionIds = new List<uint>(4);
            ValidatedDate = validatedDate;
            IsFullyValidated = false;
        }

        public void RecordIndependentTest(uint agentId, uint institutionId, bool success, float evidenceQuality)
        {
            IndependentReplications++;
            if (success)
            {
                SuccessfulReplications++;
            }

            if (!ValidatingAgentIds.Contains(agentId)) ValidatingAgentIds.Add(agentId);
            if (!ValidatingInstitutionIds.Contains(institutionId)) ValidatingInstitutionIds.Add(institutionId);

            EvidenceQuality = EvidenceQuality * 0.75f + evidenceQuality * 0.25f;

            // Confidence grows with independent replications and success rate
            float baseConf = SuccessRate * EvidenceQuality;
            float repBonus = MathF.Min(1.0f, IndependentReplications / 5.0f);
            ValidationConfidence = baseConf * repBonus;

            if (IndependentReplications >= 3 && SuccessRate >= 0.75f && EvidenceQuality >= 0.60f)
            {
                IsFullyValidated = true;
            }
        }
    }
}
