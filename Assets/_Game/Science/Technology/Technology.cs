using System;
using System.Collections.Generic;
using Game.International.Labor;
using Game.Time;

namespace Game.Science.Technology
{
    /// <summary>
    /// Explicit domain entity representing an emergent technological capability discovered by a civilization (Tier 7).
    /// Derived from rigorous empirical evidence and standardized engineering blueprints.
    /// 
    /// CRITICAL INVARIANT:
    /// Technology != ProductionCapability.
    /// Possessing this technology definition does NOT grant workshop manufacturing capability,
    /// which requires physical retooling, apparatus installation, and artisan retraining (Stage 2.1-C-E).
    /// </summary>
    public sealed class Technology
    {
        public uint TechnologyId { get; init; }
        public uint SourceValidatedProcessId { get; init; }
        public uint OriginatingCandidateId { get; init; }
        public uint OriginatingProblemId { get; init; }

        public string Name { get; init; }
        public string CanonicalSignature { get; init; }
        public ScientificDomain Domain { get; init; }
        public string ScientificBasis { get; init; }

        public IReadOnlyList<uint> RequiredKnowledgeIds { get; init; }
        public IReadOnlyList<uint> RequiredMaterials { get; init; }
        public IReadOnlyList<string> RequiredEquipmentTags { get; init; }
        public IReadOnlyList<string> RequiredTools { get; init; }
        public SkillTier RequiredMinSkill { get; init; }

        public uint StandardProcessId { get; init; }
        public TechnologyPerformanceEnvelope PerformanceEnvelope { get; private set; }
        public string OperatingLimits { get; init; }

        public float EvidenceQuality { get; private set; }
        public float Reproducibility { get; private set; }
        public float Confidence { get; private set; }

        public HistoricalDate DiscoveryDate { get; init; }
        public uint DiscoveringInstitutionId { get; init; }
        public IReadOnlyList<uint> DiscoveringResearcherIds { get; init; }
        public uint PolityId { get; init; }

        public TechnologyAvailability Availability { get; private set; }
        public uint ParentRecordId { get; init; }

        public Technology(
            uint technologyId,
            uint sourceValidatedProcessId,
            uint candidateId,
            uint problemId,
            string name,
            string canonicalSignature,
            ScientificDomain domain,
            string scientificBasis,
            IReadOnlyList<uint> knowledgeIds,
            IReadOnlyList<uint> materials,
            IReadOnlyList<string> equipmentTags,
            IReadOnlyList<string> tools,
            SkillTier requiredMinSkill,
            uint standardProcessId,
            in TechnologyPerformanceEnvelope performanceEnvelope,
            string operatingLimits,
            float evidenceQuality,
            float reproducibility,
            float confidence,
            HistoricalDate discoveryDate,
            uint institutionId,
            IReadOnlyList<uint> researchers,
            uint polityId,
            TechnologyAvailability availability,
            uint parentRecordId)
        {
            TechnologyId = technologyId;
            SourceValidatedProcessId = sourceValidatedProcessId;
            OriginatingCandidateId = candidateId;
            OriginatingProblemId = problemId;

            Name = name ?? "UnnamedTechnology";
            CanonicalSignature = canonicalSignature ?? string.Empty;
            Domain = domain;
            ScientificBasis = scientificBasis ?? string.Empty;

            RequiredKnowledgeIds = knowledgeIds ?? Array.Empty<uint>();
            RequiredMaterials = materials ?? Array.Empty<uint>();
            RequiredEquipmentTags = equipmentTags ?? Array.Empty<string>();
            RequiredTools = tools ?? Array.Empty<string>();
            RequiredMinSkill = requiredMinSkill;

            StandardProcessId = standardProcessId;
            PerformanceEnvelope = performanceEnvelope;
            OperatingLimits = operatingLimits ?? string.Empty;

            EvidenceQuality = Math.Clamp(evidenceQuality, 0.05f, 0.99f);
            Reproducibility = Math.Clamp(reproducibility, 0.05f, 0.99f);
            Confidence = Math.Clamp(confidence, 0.05f, 1.0f);

            DiscoveryDate = discoveryDate;
            DiscoveringInstitutionId = institutionId;
            DiscoveringResearcherIds = researchers ?? Array.Empty<uint>();
            PolityId = polityId;

            Availability = availability;
            ParentRecordId = parentRecordId;
        }

        public void TransitionAvailability(TechnologyAvailability newAvailability)
        {
            if (newAvailability > Availability)
            {
                Availability = newAvailability;
            }
        }

        public void ReinforceEvidence(float newEvidenceQuality, float newReproducibility, float newConfidence, in TechnologyPerformanceEnvelope newEnvelope)
        {
            EvidenceQuality = MathF.Max(EvidenceQuality, newEvidenceQuality);
            Reproducibility = MathF.Max(Reproducibility, newReproducibility);
            Confidence = Math.Clamp(Confidence * 0.70f + newConfidence * 0.30f + 0.05f, 0.10f, 1.0f);
            PerformanceEnvelope = newEnvelope;
        }
    }
}
