using System;
using System.Collections.Generic;
using Game.International.Labor;
using Game.Time;

namespace Game.Science.Technology
{
    /// <summary>
    /// Clean domain event payload emitted when a technology achieves complete empirical validation and standardization.
    /// Acts as the strict architectural boundary and handoff contract for future Stage 2.1-C-E (Physical Workshop Retooling).
    /// Does NOT perform retooling or mutate workshops.
    /// </summary>
    public readonly struct TechnologyValidatedPayload
    {
        public readonly uint TechnologyId;
        public readonly uint ValidatedProcessId;
        public readonly uint StandardProcessId;
        public readonly uint PolityId;
        public readonly ScientificDomain Domain;
        public readonly string TechnologyName;

        public readonly IReadOnlyList<string> RequiredEquipmentTags;
        public readonly IReadOnlyList<string> RequiredTools;
        public readonly SkillTier RequiredMinSkill;
        public readonly IReadOnlyList<uint> RequiredMaterialIds;

        public readonly TechnologyPerformanceEnvelope PerformanceEnvelope;
        public readonly string OperatingLimits;
        public readonly float EvidenceQuality;
        public readonly HistoricalDate ValidationDate;

        public TechnologyValidatedPayload(
            uint technologyId,
            uint validatedProcessId,
            uint standardProcessId,
            uint polityId,
            ScientificDomain domain,
            string name,
            IReadOnlyList<string> equipmentTags,
            IReadOnlyList<string> tools,
            SkillTier requiredMinSkill,
            IReadOnlyList<uint> materialIds,
            in TechnologyPerformanceEnvelope performanceEnvelope,
            string operatingLimits,
            float evidenceQuality,
            HistoricalDate validationDate)
        {
            TechnologyId = technologyId;
            ValidatedProcessId = validatedProcessId;
            StandardProcessId = standardProcessId;
            PolityId = polityId;
            Domain = domain;
            TechnologyName = name ?? "UnnamedTechnology";

            RequiredEquipmentTags = equipmentTags ?? Array.Empty<string>();
            RequiredTools = tools ?? Array.Empty<string>();
            RequiredMinSkill = requiredMinSkill;
            RequiredMaterialIds = materialIds ?? Array.Empty<uint>();

            PerformanceEnvelope = performanceEnvelope;
            OperatingLimits = operatingLimits ?? string.Empty;
            EvidenceQuality = evidenceQuality;
            ValidationDate = validationDate;
        }
    }
}
