using System;
using System.Collections.Generic;
using Game.International.Labor;
using Game.Science.Materials;

namespace Game.Science.Experiments
{
    /// <summary>
    /// Explicit experimental protocol and design derived from a CapabilityCandidate.
    /// Specifies inputs, target process conditions, apparatus requirements, measurements, and controls.
    /// </summary>
    public sealed class ExperimentDesign
    {
        public uint CandidateId { get; init; }
        public uint ProblemId { get; init; }
        public ExperimentType Type { get; init; }
        public string Title { get; init; }
        public IReadOnlyList<ExperimentInputRequirement> Inputs { get; init; }
        public IReadOnlyList<string> RequiredEquipmentTags { get; init; }
        public float TargetTemperatureC { get; init; }
        public float DurationHours { get; init; }
        public FuelType Fuel { get; init; }
        public float EstimatedFuelMassKg { get; init; }
        public AtmosphereType Atmosphere { get; init; }
        public bool RequiresForcedDraft { get; init; }
        public SkillTier RequiredMinSkill { get; init; }
        public bool HasControl { get; init; }
        public uint ControlProcessId { get; init; }
        public IReadOnlyList<string> PlannedMeasurementTypes { get; init; }
        public uint PrimaryOutputMaterialId { get; init; }

        public ExperimentDesign(
            uint candidateId,
            uint problemId,
            ExperimentType type,
            string title,
            IReadOnlyList<ExperimentInputRequirement> inputs,
            IReadOnlyList<string> equipmentTags,
            float targetTempC,
            float durationHours,
            FuelType fuel,
            float estimatedFuelKg,
            AtmosphereType atmosphere,
            bool requiresForcedDraft,
            SkillTier requiredMinSkill,
            bool hasControl = false,
            uint controlProcessId = 0,
            IReadOnlyList<string> measurementTypes = null,
            uint primaryOutputMaterialId = 0)
        {
            CandidateId = candidateId;
            ProblemId = problemId;
            Type = type;
            Title = title ?? "UntitledExperimentDesign";
            Inputs = inputs ?? Array.Empty<ExperimentInputRequirement>();
            RequiredEquipmentTags = equipmentTags ?? Array.Empty<string>();
            TargetTemperatureC = targetTempC;
            DurationHours = MathF.Max(0.5f, durationHours);
            Fuel = fuel;
            EstimatedFuelMassKg = MathF.Max(0f, estimatedFuelKg);
            Atmosphere = atmosphere;
            RequiresForcedDraft = requiresForcedDraft;
            RequiredMinSkill = requiredMinSkill;
            HasControl = hasControl;
            ControlProcessId = controlProcessId;
            PlannedMeasurementTypes = measurementTypes ?? new[] { "Yield", "Purity", "Temperature" };
            PrimaryOutputMaterialId = primaryOutputMaterialId;
        }
    }
}
