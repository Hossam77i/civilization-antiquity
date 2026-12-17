using System;
using System.Collections.Generic;
using Game.International.Labor;
using Game.Science.Candidates;
using Game.Science.Experiments;
using Game.Science.Materials;
using Game.Time;

namespace Game.Science.Validation
{
    /// <summary>
    /// Explicit domain model of a scientifically and operationally verified process (Tier 6).
    /// Describes how the process actually works, its physical operating envelope, required skills,
    /// known failure limits, and epistemic evidence matrix.
    /// Free of UnityEngine dependencies; strictly deterministic.
    /// </summary>
    public sealed class ValidatedProcess
    {
        public uint ValidatedProcessId { get; init; }
        public uint CandidateId { get; init; }
        public uint ProblemId { get; init; }
        public uint OriginatingExperimentId { get; init; }
        public string Title { get; init; }
        public ScientificDomain Domain { get; init; }

        public IReadOnlyList<uint> SupportingObservationIds { get; init; }
        public IReadOnlyList<uint> SupportingKnowledgeIds { get; init; }
        public IReadOnlyList<uint> ReplicationIds { get; init; }

        public IReadOnlyList<ExperimentInputRequirement> InputMaterials { get; init; }
        public IReadOnlyList<CandidateOutput> OutputMaterials { get; init; }

        public IReadOnlyList<string> RequiredEquipmentTags { get; init; }
        public IReadOnlyList<string> RequiredTools { get; init; }

        // Physical Process Conditions & Operating Envelope
        public float OperatingTemperatureMinC { get; init; }
        public float OperatingTemperatureMaxC { get; init; }
        public float OperatingDurationMinHours { get; init; }
        public float OperatingDurationMaxHours { get; init; }
        public FuelType Fuel { get; init; }
        public AtmosphereType Atmosphere { get; init; }
        public bool RequiresForcedDraft { get; init; }
        public string CoolingRequirement { get; init; }

        public SkillTier RequiredMinSkill { get; init; }
        public ScientificDomain RequiredResearchCapability { get; init; }

        public float ExpectedYieldRatio { get; init; }
        public float ExpectedQuality { get; init; }
        public float ExpectedDefectRate { get; init; }

        public ValidationEvidenceMatrix EvidenceMatrix { get; private set; }
        public ValidationStatus Status { get; private set; }

        public IReadOnlyList<ExperimentFailureMode> KnownFailureModes { get; init; }
        public string OperatingLimits { get; init; }
        public string EnvironmentalConstraints { get; init; }

        public HistoricalDate ValidationDate { get; init; }
        public IReadOnlyList<uint> ValidatingResearcherIds { get; init; }
        public uint InstitutionId { get; init; }
        public uint PolityId { get; init; }
        public uint ParentRecordId { get; init; }

        public ValidatedProcess(
            uint validatedProcessId,
            uint candidateId,
            uint problemId,
            uint originatingExperimentId,
            string title,
            ScientificDomain domain,
            IReadOnlyList<uint> observationIds,
            IReadOnlyList<uint> knowledgeIds,
            IReadOnlyList<uint> replicationIds,
            IReadOnlyList<ExperimentInputRequirement> inputs,
            IReadOnlyList<CandidateOutput> outputs,
            IReadOnlyList<string> equipmentTags,
            IReadOnlyList<string> tools,
            float tempMinC,
            float tempMaxC,
            float durationMinHours,
            float durationMaxHours,
            FuelType fuel,
            AtmosphereType atmosphere,
            bool requiresForcedDraft,
            string coolingRequirement,
            SkillTier requiredMinSkill,
            ScientificDomain requiredCapability,
            float expectedYield,
            float expectedQuality,
            float expectedDefectRate,
            in ValidationEvidenceMatrix evidenceMatrix,
            ValidationStatus status,
            IReadOnlyList<ExperimentFailureMode> knownFailures,
            string operatingLimits,
            string environmentalConstraints,
            HistoricalDate validationDate,
            IReadOnlyList<uint> validatingResearchers,
            uint institutionId,
            uint polityId,
            uint parentRecordId)
        {
            ValidatedProcessId = validatedProcessId;
            CandidateId = candidateId;
            ProblemId = problemId;
            OriginatingExperimentId = originatingExperimentId;
            Title = title ?? "UntitledValidatedProcess";
            Domain = domain;

            SupportingObservationIds = observationIds ?? Array.Empty<uint>();
            SupportingKnowledgeIds = knowledgeIds ?? Array.Empty<uint>();
            ReplicationIds = replicationIds ?? Array.Empty<uint>();

            InputMaterials = inputs ?? Array.Empty<ExperimentInputRequirement>();
            OutputMaterials = outputs ?? Array.Empty<CandidateOutput>();

            RequiredEquipmentTags = equipmentTags ?? Array.Empty<string>();
            RequiredTools = tools ?? Array.Empty<string>();

            OperatingTemperatureMinC = tempMinC;
            OperatingTemperatureMaxC = MathF.Max(tempMinC, tempMaxC);
            OperatingDurationMinHours = durationMinHours;
            OperatingDurationMaxHours = MathF.Max(durationMinHours, durationMaxHours);
            Fuel = fuel;
            Atmosphere = atmosphere;
            RequiresForcedDraft = requiresForcedDraft;
            CoolingRequirement = coolingRequirement ?? "AmbientAirCooling";

            RequiredMinSkill = requiredMinSkill;
            RequiredResearchCapability = requiredCapability;

            ExpectedYieldRatio = Math.Clamp(expectedYield, 0.05f, 0.99f);
            ExpectedQuality = Math.Clamp(expectedQuality, 0.05f, 0.99f);
            ExpectedDefectRate = Math.Clamp(expectedDefectRate, 0.01f, 0.95f);

            EvidenceMatrix = evidenceMatrix;
            Status = status;

            KnownFailureModes = knownFailures ?? Array.Empty<ExperimentFailureMode>();
            OperatingLimits = operatingLimits ?? string.Empty;
            EnvironmentalConstraints = environmentalConstraints ?? string.Empty;

            ValidationDate = validationDate;
            ValidatingResearcherIds = validatingResearchers ?? Array.Empty<uint>();
            InstitutionId = institutionId;
            PolityId = polityId;
            ParentRecordId = parentRecordId;
        }

        public void UpdateEvidence(in ValidationEvidenceMatrix matrix, ValidationStatus newStatus)
        {
            EvidenceMatrix = matrix;
            Status = newStatus;
        }
    }
}
