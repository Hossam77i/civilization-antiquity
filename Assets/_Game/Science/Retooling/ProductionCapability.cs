using System;
using System.Collections.Generic;
using Game.International.Labor;
using Game.Simulation.Population;
using Game.Time;

namespace Game.Science.Retooling
{
    /// <summary>
    /// Tangible physical capability held by a specific workshop to produce a validated Technology.
    /// Created ONLY after capital equipment is installed, workers are trained, calibration passes,
    /// and empirical trial production confirms defect rates below threshold.
    /// Strictly local to WorkshopId; does NOT unlock global or regional production.
    /// Pure domain entity; zero UnityEngine dependencies.
    /// </summary>
    public sealed class ProductionCapability
    {
        public uint CapabilityId { get; init; }
        public uint WorkshopId { get; init; }
        public uint TechnologyId { get; init; }
        public uint StandardProcessId { get; init; }

        public float MaximumBatchSizeKg { get; init; }
        public float ExpectedYieldRatio { get; private set; }
        public float ExpectedQuality { get; init; }
        public float DefectRate { get; private set; }

        public int RequiredWorkers { get; init; }
        public SkillTier RequiredMinSkill { get; init; }
        public IReadOnlyList<string> RequiredEquipmentTags { get; init; }

        public string OperatingConditions { get; init; }
        public float ThroughputKgPerDay { get; init; }
        public float BatchesPerDay { get; init; }
        public float FuelConsumptionKgPerDay { get; init; }
        public ProductionScaleTier ScaleTier { get; init; }

        public HistoricalDate CapabilityStartDate { get; init; }
        public string CapabilityEvidence { get; init; }
        public uint ParentRecordId { get; init; }
        public bool IsOperational { get; set; } = true;

        public ProductionCapability(
            uint capabilityId,
            uint workshopId,
            uint technologyId,
            uint standardProcessId,
            float maxBatchSizeKg,
            float expectedYieldRatio,
            float expectedQuality,
            float defectRate,
            int requiredWorkers,
            SkillTier requiredMinSkill,
            IReadOnlyList<string> requiredEquipmentTags,
            string operatingConditions,
            float throughputKgPerDay,
            float batchesPerDay,
            float fuelConsumptionKgPerDay,
            ProductionScaleTier scaleTier,
            HistoricalDate startDate,
            string capabilityEvidence,
            uint parentRecordId)
        {
            CapabilityId = capabilityId;
            WorkshopId = workshopId;
            TechnologyId = technologyId;
            StandardProcessId = standardProcessId;
            MaximumBatchSizeKg = MathF.Max(0.1f, maxBatchSizeKg);
            ExpectedYieldRatio = Math.Clamp(expectedYieldRatio, 0.05f, 1.0f);
            ExpectedQuality = Math.Clamp(expectedQuality, 0.01f, 1.0f);
            DefectRate = Math.Clamp(defectRate, 0.0f, 0.90f);
            RequiredWorkers = Math.Max(1, requiredWorkers);
            RequiredMinSkill = requiredMinSkill;
            RequiredEquipmentTags = requiredEquipmentTags ?? Array.Empty<string>();
            OperatingConditions = operatingConditions ?? "StandardWorkshopConditions";
            ThroughputKgPerDay = MathF.Max(0.1f, throughputKgPerDay);
            BatchesPerDay = MathF.Max(0.01f, batchesPerDay);
            FuelConsumptionKgPerDay = MathF.Max(0.1f, fuelConsumptionKgPerDay);
            ScaleTier = scaleTier;
            CapabilityStartDate = startDate;
            CapabilityEvidence = capabilityEvidence ?? string.Empty;
            ParentRecordId = parentRecordId;
            IsOperational = true;
        }

        public void DegradeCapability(float defectIncrease)
        {
            DefectRate = Math.Clamp(DefectRate + defectIncrease, 0f, 0.50f);
            ExpectedYieldRatio = Math.Clamp(ExpectedYieldRatio - (defectIncrease * 0.5f), 0.30f, 1.0f);
        }

        public void RestoreCapability(float defectReduction)
        {
            DefectRate = Math.Clamp(DefectRate - defectReduction, 0.02f, 0.50f);
            ExpectedYieldRatio = Math.Clamp(ExpectedYieldRatio + (defectReduction * 0.5f), 0.30f, 0.98f);
        }
    }
}
