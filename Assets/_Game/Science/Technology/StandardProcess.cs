using System;
using System.Collections.Generic;
using Game.International.Labor;
using Game.Science.Experiments;
using Game.Science.Materials;

namespace Game.Science.Technology
{
    /// <summary>
    /// Codified, standardized engineering blueprint derived from a ValidatedProcess (Tier 7).
    /// Provides the explicit physical recipe, material purity requirements, furnace tolerances,
    /// and tooling specifications required for future workshop retooling.
    /// Not a magical production buff; an operational engineering document.
    /// </summary>
    public sealed class StandardProcess
    {
        public uint StandardProcessId { get; init; }
        public uint ValidatedProcessId { get; init; }
        public string CanonicalTag { get; init; }
        public string Description { get; init; }

        public IReadOnlyList<ExperimentInputRequirement> InputRequirements { get; init; }
        public float MaterialPurityThreshold { get; init; }
        public uint PrimaryOutputMaterialId { get; init; }

        public float TargetTemperatureC { get; init; }
        public float ToleranceTemperatureC { get; init; }
        public float TargetDurationHours { get; init; }
        public float ToleranceDurationHours { get; init; }

        public FuelType RequiredFuel { get; init; }
        public float EstimatedFuelMassKg { get; init; }
        public AtmosphereType Atmosphere { get; init; }
        public bool RequiresForcedDraft { get; init; }

        public IReadOnlyList<string> RequiredEquipmentTags { get; init; }
        public IReadOnlyList<string> RequiredTools { get; init; }
        public SkillTier OperatorMinSkill { get; init; }

        public string QualityControlProtocol { get; init; }
        public float ExpectedOutputYieldRatio { get; init; }
        public float DefectToleranceRatio { get; init; }
        public string SafetyProtocol { get; init; }
        public string EnvironmentalOperatingEnvelope { get; init; }

        public StandardProcess(
            uint standardProcessId,
            uint validatedProcessId,
            string canonicalTag,
            string description,
            IReadOnlyList<ExperimentInputRequirement> inputs,
            float minPurity,
            uint primaryOutputId,
            float targetTempC,
            float tolTempC,
            float targetDurationHours,
            float tolDurationHours,
            FuelType fuel,
            float fuelMassKg,
            AtmosphereType atmosphere,
            bool requiresForcedDraft,
            IReadOnlyList<string> equipmentTags,
            IReadOnlyList<string> tools,
            SkillTier operatorMinSkill,
            string qualityProtocol,
            float expectedYield,
            float defectTolerance,
            string safetyProtocol,
            string environmentalEnvelope)
        {
            StandardProcessId = standardProcessId;
            ValidatedProcessId = validatedProcessId;
            CanonicalTag = canonicalTag ?? "StandardProcess.Generic";
            Description = description ?? string.Empty;

            InputRequirements = inputs ?? Array.Empty<ExperimentInputRequirement>();
            MaterialPurityThreshold = Math.Clamp(minPurity, 0.10f, 0.99f);
            PrimaryOutputMaterialId = primaryOutputId;

            TargetTemperatureC = targetTempC;
            ToleranceTemperatureC = MathF.Max(5f, tolTempC);
            TargetDurationHours = MathF.Max(0.5f, targetDurationHours);
            ToleranceDurationHours = MathF.Max(0.2f, tolDurationHours);

            RequiredFuel = fuel;
            EstimatedFuelMassKg = MathF.Max(0f, fuelMassKg);
            Atmosphere = atmosphere;
            RequiresForcedDraft = requiresForcedDraft;

            RequiredEquipmentTags = equipmentTags ?? Array.Empty<string>();
            RequiredTools = tools ?? Array.Empty<string>();
            OperatorMinSkill = operatorMinSkill;

            QualityControlProtocol = qualityProtocol ?? "VisualInspectionAndSlagAssay";
            ExpectedOutputYieldRatio = Math.Clamp(expectedYield, 0.05f, 0.99f);
            DefectToleranceRatio = Math.Clamp(defectTolerance, 0.01f, 0.50f);
            SafetyProtocol = safetyProtocol ?? "CrucibleShieldingAndForcedVentilation";
            EnvironmentalOperatingEnvelope = environmentalEnvelope ?? "StandardWorkshopConditions";
        }
    }
}
