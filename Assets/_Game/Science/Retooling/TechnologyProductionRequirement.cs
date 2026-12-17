using System;
using System.Collections.Generic;
using Game.International.Labor;
using Game.Science.Experiments;
using Game.Science.Materials;
using Game.Science.Technology;
using Game.Simulation.Population;

namespace Game.Science.Retooling
{
    /// <summary>
    /// Describes the exact physical, human capital, energetic, and capital prerequisites
    /// needed for a physical workshop to retool and produce a validated Technology.
    /// Pure domain model free of UnityEngine dependencies.
    /// </summary>
    public sealed class TechnologyProductionRequirement
    {
        public uint TechnologyId { get; init; }
        public uint StandardProcessId { get; init; }
        public IReadOnlyList<string> RequiredEquipmentTags { get; init; }
        public float MinOperatingTemperatureC { get; init; }
        public float MinBatchCapacityKg { get; init; }
        public bool RequiresForcedDraft { get; init; }
        public IReadOnlyList<string> RequiredTools { get; init; }
        public IReadOnlyList<string> RequiredWorkshopFeatures { get; init; }
        public IReadOnlyList<ExperimentInputRequirement> RequiredConstructionMaterials { get; init; }
        public FuelType RequiredFuelType { get; init; }
        public float RequiredFuelMassPerBatchKg { get; init; }
        public SkillTier RequiredMinSkill { get; init; }
        public int RequiredWorkerCount { get; init; }
        public float RequiredTrainingHours { get; init; }
        public float RequiredCapitalDeben { get; init; }
        public int RequiredConstructionDays { get; init; }
        public int RequiredCalibrationTrials { get; init; }
        public string RequiredQualityControlProtocol { get; init; }
        public string RequiredInfrastructure { get; init; }
        public string EnvironmentalRequirements { get; init; }
        public ProductionScaleTier MinimumWorkshopScale { get; init; }
        public IReadOnlyList<uint> RequiredKnowledgeAccess { get; init; }

        public TechnologyProductionRequirement(
            uint technologyId,
            uint standardProcessId,
            IReadOnlyList<string> equipmentTags,
            float minTempC,
            float minBatchCapacityKg,
            bool requiresForcedDraft,
            IReadOnlyList<string> tools,
            IReadOnlyList<string> workshopFeatures,
            IReadOnlyList<ExperimentInputRequirement> constructionMaterials,
            FuelType fuelType,
            float fuelMassPerBatchKg,
            SkillTier minSkill,
            int workerCount,
            float trainingHours,
            float capitalDeben,
            int constructionDays,
            int calibrationTrials,
            string qcProtocol,
            string infrastructure = "None",
            string envRequirements = "StandardIndoorVentilation",
            ProductionScaleTier minScale = ProductionScaleTier.SmallWorkshop,
            IReadOnlyList<uint> knowledgeAccess = null)
        {
            TechnologyId = technologyId;
            StandardProcessId = standardProcessId;
            RequiredEquipmentTags = equipmentTags ?? Array.Empty<string>();
            MinOperatingTemperatureC = minTempC;
            MinBatchCapacityKg = MathF.Max(1.0f, minBatchCapacityKg);
            RequiresForcedDraft = requiresForcedDraft;
            RequiredTools = tools ?? Array.Empty<string>();
            RequiredWorkshopFeatures = workshopFeatures ?? Array.Empty<string>();
            RequiredConstructionMaterials = constructionMaterials ?? Array.Empty<ExperimentInputRequirement>();
            RequiredFuelType = fuelType;
            RequiredFuelMassPerBatchKg = MathF.Max(0.5f, fuelMassPerBatchKg);
            RequiredMinSkill = minSkill;
            RequiredWorkerCount = Math.Max(1, workerCount);
            RequiredTrainingHours = MathF.Max(10f, trainingHours);
            RequiredCapitalDeben = MathF.Max(1.0f, capitalDeben);
            RequiredConstructionDays = Math.Max(3, constructionDays);
            RequiredCalibrationTrials = Math.Max(1, calibrationTrials);
            RequiredQualityControlProtocol = qcProtocol ?? "VisualInspection";
            RequiredInfrastructure = infrastructure ?? "None";
            EnvironmentalRequirements = envRequirements ?? "StandardIndoorVentilation";
            MinimumWorkshopScale = minScale;
            RequiredKnowledgeAccess = knowledgeAccess ?? Array.Empty<uint>();
        }

        /// <summary>
        /// Procedurally derives physical retooling requirements from a Technology entity and its linked StandardProcess blueprint.
        /// </summary>
        public static TechnologyProductionRequirement FromTechnology(
            Technology.Technology technology,
            StandardProcess standardProcess)
        {
            if (technology == null) throw new ArgumentNullException(nameof(technology));

            float targetTemp = standardProcess?.TargetTemperatureC ?? 950f;
            float fuelMass = standardProcess?.EstimatedFuelMassKg ?? 20f;
            var fuel = standardProcess?.RequiredFuel ?? FuelType.Charcoal;
            bool forcedDraft = standardProcess?.RequiresForcedDraft ?? false;
            var equipTags = standardProcess?.RequiredEquipmentTags ?? technology.RequiredEquipmentTags ?? new[] { "furnace", "crucible" };
            var tools = standardProcess?.RequiredTools ?? technology.RequiredTools ?? new[] { "tongs" };
            var minSkill = standardProcess?.OperatorMinSkill ?? technology.RequiredMinSkill;

            // Construction materials derived from temperature and equipment tier:
            var constructionMats = new List<ExperimentInputRequirement>(3);
            if (targetTemp > 1100f)
            {
                // High thermal metallurgy: requires refractory clay & mortar
                constructionMats.Add(new ExperimentInputRequirement(StandardHistoricalMaterials.RefractoryCrucibleClayId, 150f, 0.70f));
                constructionMats.Add(new ExperimentInputRequirement(StandardHistoricalMaterials.SilicateSlagId, 50f, 0.50f));
            }
            else
            {
                // Moderate pyrotechnics: alluvial clay and timber
                constructionMats.Add(new ExperimentInputRequirement(StandardHistoricalMaterials.RawAlluvialClayId, 200f, 0.60f));
            }

            // Capital scale based on thermal target
            float capitalDeben = targetTemp > 1100f ? 25f : 15f;
            int constructionDays = targetTemp > 1100f ? 14 : 7;
            int calibrationTrials = targetTemp > 1100f ? 3 : 2;
            float trainingHours = (byte)minSkill * 40f;

            return new TechnologyProductionRequirement(
                technologyId: technology.TechnologyId,
                standardProcessId: standardProcess?.StandardProcessId ?? 0,
                equipmentTags: equipTags,
                minTempC: targetTemp,
                minBatchCapacityKg: 50f,
                requiresForcedDraft: forcedDraft,
                tools: tools,
                workshopFeatures: new[] { "chimney", "bellows_mount", "storage_bin" },
                constructionMaterials: constructionMats,
                fuelType: fuel,
                fuelMassPerBatchKg: fuelMass,
                minSkill: minSkill,
                workerCount: 2,
                trainingHours: trainingHours,
                capitalDeben: capitalDeben,
                constructionDays: constructionDays,
                calibrationTrials: calibrationTrials,
                qcProtocol: standardProcess?.QualityControlProtocol ?? "SpecificGravityHardnessTest",
                infrastructure: "UrbanSmithyStreet",
                envRequirements: "FurnaceDraftExhaust",
                minScale: ProductionScaleTier.SmallWorkshop,
                knowledgeAccess: technology.RequiredKnowledgeIds);
        }
    }
}
