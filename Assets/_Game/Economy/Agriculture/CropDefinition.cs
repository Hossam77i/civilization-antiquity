using System;
using System.Collections.Generic;

namespace Game.Economy.Agriculture
{
    /// <summary>
    /// Configuration for a discrete physiological stage within a crop's lifecycle.
    /// </summary>
    public readonly struct CropStageProfile
    {
        public CropGrowthStage Stage { get; init; }
        public ushort GDDThreshold { get; init; }        // Thermal sum to clear this stage
        public float WaterRequirementPerDayMm { get; init; }
        public float DailyLaborHoursPerHectare { get; init; }
        public float TargetHeightNormalized { get; init; }
        public float TargetDensityNormalized { get; init; }
    }

    /// <summary>
    /// Immutable data-driven definition for an agronomic crop species or cultivar.
    /// Contains historical availability, physiological tolerances, and economic output profiles.
    /// </summary>
    public sealed class CropDefinition
    {
        public ushort CropId { get; init; }
        public string Identifier { get; init; } // e.g. "crop.emmer_wheat"
        public string DisplayName { get; init; }
        public ushort EarliestHistoricalEraYearBce { get; init; }

        // Agronomic Tolerances
        public float OptimalTemperatureC { get; init; }
        public float BaseTemperatureC { get; init; }
        public float DroughtTolerance { get; init; }   // 0.0 to 1.0 (1.0 = highly drought resistant)
        public float FloodTolerance { get; init; }     // 0.0 to 1.0 (1.0 = survives standing water)
        public float SalinityTolerance { get; init; }  // 0.0 to 1.0 (1.0 = highly halophytic)

        // Growing Windows & Thermal Requirements
        public ushort TotalGDDRequired { get; init; }
        public ushort PlantingWindowStartDay { get; init; } // 1..360 calendar day
        public ushort PlantingWindowEndDay { get; init; }
        public IReadOnlyList<CropStageProfile> Stages { get; init; }

        // Economic Inputs & Outputs
        public float BaseYieldKgPerHectare { get; init; }
        public float SeedRequiredKgPerHectare { get; init; }
        public float TotalLaborHoursPerHectare { get; init; }
        public float PerishabilityDailyBase { get; init; } // Base daily decay rate

        public ushort HarvestCommodityId { get; init; }
        public ushort ByproductCommodityId { get; init; }
        public float ByproductYieldRatio { get; init; }

        public CropDefinition(
            ushort cropId,
            string identifier,
            string displayName,
            ushort earliestEraBce,
            float optimalTempC,
            float baseTempC,
            float droughtTolerance,
            float floodTolerance,
            float salinityTolerance,
            ushort totalGdd,
            ushort plantStartDay,
            ushort plantEndDay,
            IReadOnlyList<CropStageProfile> stages,
            float baseYieldKg,
            float seedKg,
            float laborHours,
            float perishability,
            ushort harvestCommodityId,
            ushort byproductCommodityId = 0,
            float byproductRatio = 0f)
        {
            CropId = cropId;
            Identifier = identifier ?? throw new ArgumentNullException(nameof(identifier));
            DisplayName = displayName ?? identifier;
            EarliestHistoricalEraYearBce = earliestEraBce;
            OptimalTemperatureC = optimalTempC;
            BaseTemperatureC = baseTempC;
            DroughtTolerance = droughtTolerance;
            FloodTolerance = floodTolerance;
            SalinityTolerance = salinityTolerance;
            TotalGDDRequired = totalGdd;
            PlantingWindowStartDay = plantStartDay;
            PlantingWindowEndDay = plantEndDay;
            Stages = stages ?? Array.Empty<CropStageProfile>();
            BaseYieldKgPerHectare = baseYieldKg;
            SeedRequiredKgPerHectare = seedKg;
            TotalLaborHoursPerHectare = laborHours;
            PerishabilityDailyBase = perishability;
            HarvestCommodityId = harvestCommodityId;
            ByproductCommodityId = byproductCommodityId;
            ByproductYieldRatio = byproductRatio;
        }
    }
}
