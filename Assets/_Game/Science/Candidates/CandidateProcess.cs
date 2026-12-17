using System;
using System.Collections.Generic;
using Game.International.Labor;
using Game.Science.Materials;

namespace Game.Science.Candidates
{
    /// <summary>
    /// Proposed transformation, thermal, or operational protocol for a CapabilityCandidate.
    /// Specifies temperature, fuel, atmosphere, draft, duration, and required tools.
    /// Represents a proposal/hypothesis; does not execute physical changes or alter workshops.
    /// </summary>
    public sealed class CandidateProcess
    {
        public uint BaseProcessId { get; init; }
        public string CanonicalTag { get; init; }
        public float ProposedTemperatureC { get; init; }
        public float ProposedDurationHours { get; init; }
        public FuelType ProposedFuel { get; init; }
        public float ProposedFuelMassKg { get; init; }
        public AtmosphereType ProposedAtmosphere { get; init; }
        public bool RequiresForcedDraft { get; init; }
        public IReadOnlyList<string> RequiredEquipmentTags { get; init; }
        public SkillTier RequiredMinSkill { get; init; }
        public MaterialPropertyVector EstimatedProperties { get; init; }

        public CandidateProcess(
            uint baseProcessId,
            string canonicalTag,
            float proposedTemperatureC,
            float proposedDurationHours,
            FuelType proposedFuel,
            float proposedFuelMassKg,
            AtmosphereType proposedAtmosphere,
            bool requiresForcedDraft,
            IReadOnlyList<string> requiredEquipmentTags = null,
            SkillTier requiredMinSkill = SkillTier.TierI_Apprentice,
            MaterialPropertyVector estimatedProperties = default)
        {
            BaseProcessId = baseProcessId;
            CanonicalTag = canonicalTag ?? "GenericCandidateProcess";
            ProposedTemperatureC = proposedTemperatureC;
            ProposedDurationHours = MathF.Max(0.1f, proposedDurationHours);
            ProposedFuel = proposedFuel;
            ProposedFuelMassKg = MathF.Max(0f, proposedFuelMassKg);
            ProposedAtmosphere = proposedAtmosphere;
            RequiresForcedDraft = requiresForcedDraft;
            RequiredEquipmentTags = requiredEquipmentTags ?? Array.Empty<string>();
            RequiredMinSkill = requiredMinSkill;
            EstimatedProperties = estimatedProperties;
        }
    }
}
