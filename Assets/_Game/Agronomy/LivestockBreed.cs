using System;

namespace Game.Agronomy
{
    /// <summary>
    /// Data-driven definition for a specialized domestic livestock breed.
    /// Governs biological traits, productivity, feed demand, disease resistance, and draft capability.
    /// Trait improvements enforce authentic physiological tradeoffs: higher meat/draft increases daily feed demand.
    /// </summary>
    public sealed class LivestockBreed
    {
        public uint BreedId { get; init; }
        public LivestockSpecies Species { get; init; }
        public LivestockBreedType BreedType { get; init; }
        public string Identifier { get; init; } // e.g. "breed.cattle.damietta_plow_ox"
        public string DisplayName { get; init; }
        public uint OriginKingdomId { get; init; }
        public int GenerationIndex { get; set; } // Tracks selective breeding pedigree generations

        // Physical Capabilities & Production Metrics
        public float DraftPowerScore { get; set; }           // 1.0 = baseline plow ox; 1.4 = heavy alluvial draft
        public float MilkProductionPerWeekLiters { get; set; } // Dairy yield
        public float MeatYieldKgPerAnimal { get; set; }       // Slaughter carcass weight
        public float FiberWoolQualityScore { get; set; }      // 0.0 to 1.0 (Textile quality and fleece density)
        public float EnduranceAndSpeedScore { get; set; }     // Caravan transit speed and military baggage stamina
        public float DiseaseResistanceScore { get; set; }     // 0.0 to 1.0 (Resistance to rinderpest, anthrax, foot-rot)
        public float DroughtToleranceScore { get; set; }      // 0.0 to 1.0 (Ability to thrive on sparse forage/water)
        public float AnnualFertilityRate { get; set; }        // 0.5 to 1.8 (Offspring per female per year)
        public float DailyFeedRequirementKg { get; set; }     // Tradeoff: larger/more productive animals require more grain/hay
        public float HeatToleranceScore { get; set; }         // 0.0 to 1.0 (Desert heat hardiness)

        // Health & Status
        public bool IsForeignStock { get; set; }
        public bool IsQuarantined { get; set; }
        public float AcclimatizationProgress { get; set; }    // 0.0 to 1.0 (Foreign stock gradually adapts to local climate)
        public string TradeoffSummary { get; init; }

        public LivestockBreed(
            uint breedId,
            LivestockSpecies species,
            LivestockBreedType breedType,
            string identifier,
            string displayName,
            uint originKingdomId = 1,
            int generationIndex = 1,
            float draftPower = 1.0f,
            float milkWeekly = 10.0f,
            float meatYield = 150.0f,
            float woolQuality = 0.5f,
            float endurance = 1.0f,
            float diseaseResist = 0.70f,
            float droughtTol = 0.60f,
            float fertility = 1.0f,
            float dailyFeedKg = 8.0f,
            float heatTol = 0.80f,
            bool isForeign = false,
            bool isQuarantined = false,
            float acclimatization = 1.0f,
            string tradeoffSummary = "Balanced traditional village landrace.")
        {
            BreedId = breedId;
            Species = species;
            BreedType = breedType;
            Identifier = identifier ?? throw new ArgumentNullException(nameof(identifier));
            DisplayName = displayName ?? identifier;
            OriginKingdomId = originKingdomId;
            GenerationIndex = Math.Max(1, generationIndex);

            DraftPowerScore = Math.Max(0.1f, draftPower);
            MilkProductionPerWeekLiters = Math.Max(0.0f, milkWeekly);
            MeatYieldKgPerAnimal = Math.Max(5.0f, meatYield);
            FiberWoolQualityScore = Math.Clamp(woolQuality, 0.0f, 1.0f);
            EnduranceAndSpeedScore = Math.Max(0.1f, endurance);
            DiseaseResistanceScore = Math.Clamp(diseaseResist, 0.05f, 1.0f);
            DroughtToleranceScore = Math.Clamp(droughtTol, 0.05f, 1.0f);
            AnnualFertilityRate = Math.Clamp(fertility, 0.1f, 3.0f);
            DailyFeedRequirementKg = Math.Max(1.0f, dailyFeedKg);
            HeatToleranceScore = Math.Clamp(heatTol, 0.0f, 1.0f);

            IsForeignStock = isForeign;
            IsQuarantined = isQuarantined;
            AcclimatizationProgress = Math.Clamp(acclimatization, 0.0f, 1.0f);
            TradeoffSummary = tradeoffSummary ?? "None";
        }

        /// <summary>
        /// Computes effective draft power under regional heat and feed availability.
        /// Zero allocations.
        /// </summary>
        public float ComputeEffectiveDraftPower(float temperatureC, float feedSatisfactionRatio)
        {
            float power = DraftPowerScore;

            // Feed deficit penalty: underfed animals lose draft power rapidly
            if (feedSatisfactionRatio < 1.0f)
            {
                power *= Math.Max(0.30f, feedSatisfactionRatio);
            }

            // Extreme heat penalty if animal lacks heat tolerance
            if (temperatureC > 35f && HeatToleranceScore < 0.70f)
            {
                float excessHeat = (temperatureC - 35f) / 10f;
                power *= Math.Max(0.50f, 1.0f - (excessHeat * (1.0f - HeatToleranceScore)));
            }

            return (float)Math.Round(power, 3);
        }
    }
}
