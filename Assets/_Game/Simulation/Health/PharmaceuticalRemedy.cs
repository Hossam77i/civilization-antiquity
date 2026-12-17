using System;
using System.Collections.Generic;
using Game.Economy.Commerce;

namespace Game.Simulation.Health
{
    /// <summary>
    /// Data-driven specification of a physical medicinal remedy or pharmaceutical preparation.
    /// Connects to real physical raw materials, craft compounding, and market inventories.
    /// Free of magic instant-healing stats.
    /// </summary>
    public sealed class RemedyDefinition
    {
        public uint RemedyId { get; init; }
        public string Name { get; init; }
        public RemedyType Type { get; init; }
        public uint TargetDiseaseId { get; init; }

        // Empirical Clinical Efficacy
        public float MortalityReductionRate { get; init; }      // 0.0 to 1.0 (proportionate cut in fatality)
        public ushort RecoveryAccelerationDays { get; init; }  // Days reduced from infectious/symptomatic phase
        public float SymptomReliefScore { get; init; }          // 0.0 to 1.0 (restores partial labor capacity)

        // Physical Production & Conservation Constraints
        public CommodityType PrimaryCommodityInput { get; init; }
        public float CommodityUnitsPerDose { get; init; }       // Quantity of physical commodity consumed
        public ushort BaseShelfLifeDays { get; init; }          // Days before active organic ingredients spoil
        public float ToxicityRisk { get; init; }                // Risk of adverse reaction without trained physician

        public RemedyDefinition(
            uint remedyId,
            string name,
            RemedyType type,
            uint targetDiseaseId,
            float mortalityReductionRate,
            ushort recoveryAccelerationDays,
            float symptomReliefScore,
            CommodityType inputCommodity,
            float commodityUnitsPerDose,
            ushort shelfLifeDays,
            float toxicityRisk = 0.01f)
        {
            RemedyId = remedyId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Type = type;
            TargetDiseaseId = targetDiseaseId;
            MortalityReductionRate = Math.Clamp(mortalityReductionRate, 0.0f, 0.95f);
            RecoveryAccelerationDays = recoveryAccelerationDays;
            SymptomReliefScore = Math.Clamp(symptomReliefScore, 0.0f, 1.0f);
            PrimaryCommodityInput = inputCommodity;
            CommodityUnitsPerDose = Math.Max(0.001f, commodityUnitsPerDose);
            BaseShelfLifeDays = Math.Max((ushort)7, shelfLifeDays);
            ToxicityRisk = Math.Clamp(toxicityRisk, 0.0f, 0.50f);
        }

        #region Historical Remedy Presets

        public const uint WillowBarkInfusionId = 1;
        public const uint HerbalFeverTinctureId = 2;
        public const uint AntisepticHoneyMyrrhWashId = 3;
        public const uint GarlicOnionExtractId = 4;
        public const uint MineralSulfurSalveId = 5;

        public static RemedyDefinition CreateWillowBarkInfusion()
        {
            return new RemedyDefinition(
                WillowBarkInfusionId,
                "Salicin Willow Bark Infusion & Decoction",
                RemedyType.HerbalInfusion,
                targetDiseaseId: DiseaseDefinition.DysenteryId,
                mortalityReductionRate: 0.65f,
                recoveryAccelerationDays: 5,
                symptomReliefScore: 0.70f,
                inputCommodity: CommodityType.CedarTimber,
                commodityUnitsPerDose: 0.02f,
                shelfLifeDays: 180,
                toxicityRisk: 0.02f
            );
        }

        public static RemedyDefinition CreateHerbalFeverTincture()
        {
            return new RemedyDefinition(
                HerbalFeverTinctureId,
                "Wormwood & Mallow Fever Tincture",
                RemedyType.FeverTincture,
                targetDiseaseId: DiseaseDefinition.MalariaCampFeverId,
                mortalityReductionRate: 0.70f,
                recoveryAccelerationDays: 8,
                symptomReliefScore: 0.65f,
                inputCommodity: CommodityType.Wine,
                commodityUnitsPerDose: 0.03f,
                shelfLifeDays: 360,
                toxicityRisk: 0.03f
            );
        }

        public static RemedyDefinition CreateAntisepticHoneyMyrrhWash()
        {
            return new RemedyDefinition(
                AntisepticHoneyMyrrhWashId,
                "Antiseptic Honey & Myrrh Wound Wash",
                RemedyType.AntisepticPoultice,
                targetDiseaseId: DiseaseDefinition.BattlefieldWoundSepsisId,
                mortalityReductionRate: 0.80f,
                recoveryAccelerationDays: 6,
                symptomReliefScore: 0.85f,
                inputCommodity: CommodityType.IncenseMyrrh,
                commodityUnitsPerDose: 0.025f,
                shelfLifeDays: 270,
                toxicityRisk: 0.01f
            );
        }

        public static RemedyDefinition CreateGarlicOnionExtract()
        {
            return new RemedyDefinition(
                GarlicOnionExtractId,
                "Allium & Dietary Antiscorbutic Extract",
                RemedyType.NutritionalExtract,
                targetDiseaseId: DiseaseDefinition.ScurvyMalnutritionId,
                mortalityReductionRate: 0.75f,
                recoveryAccelerationDays: 10,
                symptomReliefScore: 0.80f,
                inputCommodity: CommodityType.Dates,
                commodityUnitsPerDose: 0.05f,
                shelfLifeDays: 90,
                toxicityRisk: 0.0f
            );
        }

        public static RemedyDefinition CreateMineralSulfurSalve()
        {
            return new RemedyDefinition(
                MineralSulfurSalveId,
                "Natron & Mineral Sulfur Salve",
                RemedyType.MineralSalve,
                targetDiseaseId: DiseaseDefinition.OphthalmiaTrachomaId,
                mortalityReductionRate: 0.60f,
                recoveryAccelerationDays: 12,
                symptomReliefScore: 0.75f,
                inputCommodity: CommodityType.OliveOil,
                commodityUnitsPerDose: 0.04f,
                shelfLifeDays: 360,
                toxicityRisk: 0.04f
            );
        }

        public static List<RemedyDefinition> GetStandardDefinitions()
        {
            return new List<RemedyDefinition>(5)
            {
                CreateWillowBarkInfusion(),
                CreateHerbalFeverTincture(),
                CreateAntisepticHoneyMyrrhWash(),
                CreateGarlicOnionExtract(),
                CreateMineralSulfurSalve()
            };
        }

        #endregion
    }

    /// <summary>
    /// Physical stock batch of compounded medicine stored in an infirmary, dispensary, or depot.
    /// Tracks discrete quantity in doses and degradation towards expiry.
    /// </summary>
    public sealed class RemedyStockBatch
    {
        public uint RemedyId { get; init; }
        public float DosesAvailable { get; set; }
        public ushort DaysUntilSpoiled { get; set; }

        public bool IsSpoiled => DaysUntilSpoiled == 0;

        public RemedyStockBatch(uint remedyId, float doses, ushort shelfLifeDays)
        {
            RemedyId = remedyId;
            DosesAvailable = Math.Max(0f, doses);
            DaysUntilSpoiled = shelfLifeDays;
        }

        public void AgeDays(ushort days)
        {
            if (days >= DaysUntilSpoiled)
            {
                DaysUntilSpoiled = 0;
            }
            else
            {
                DaysUntilSpoiled -= days;
            }
        }
    }
}
