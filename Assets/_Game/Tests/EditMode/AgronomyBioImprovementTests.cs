using System;
using System.Collections.Generic;
using System.Linq;
using Game.Agronomy;
using Game.Core.Random;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Projects;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Simulation.Engines;
using Game.Simulation.Government;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class AgronomyBioImprovementTests
    {
        #region 1. Multi-Path Adaptation Pathways (Paths A - F)

        [Test]
        public void Test01_MultiPathAdaptation_PathA_ForeignIntroduction_QuarantineAndAcclimatization()
        {
            var world = BronzeAgeNileScenario.CreateDefault(1001UL);

            // Introduce foreign Syrian legume trial under observation
            var trial = new AgriculturalExperimentProject(
                experimentId: 501,
                kingdomId: 1,
                settlementId: 1,
                trialType: AgriculturalTrialType.CropAcclimatization,
                pathway: AdaptationPathway.ForeignIntroduction,
                title: "Levantine Chickpea Acclimatization Trial",
                targetCropId: 1,
                pledgedSeedKg: 80f,
                pledgedCapital: 50f,
                requiredLabor: 200f,
                requiredSeasons: 2,
                stressFactor: 0.20f);

            trial.AdvanceSeasonProgress(1.2f, 0.9f, 1.0f);
            trial.AdvanceSeasonProgress(1.2f, 0.9f, 1.0f);

            world.Agronomy.AdaptationEngine.ResolveTrialOutcome(
                trial,
                world.Varieties,
                world.Crops,
                world.AgriculturalKnowledge,
                new DeterministicRandom(RandomStreamId.Agronomy, 777UL),
                world.Clock.CurrentDate,
                world.Chronicle);

            Assert.That(trial.IsCompleted, Is.True);
            Assert.That(trial.ProducedVarietyId, Is.GreaterThan(0));
            Assert.That(world.Varieties.ContainsKey(trial.ProducedVarietyId), Is.True);
            var result = world.Varieties[trial.ProducedVarietyId];
            Assert.That(result.IsLocallyAdapted, Is.True);
            Assert.That(result.IsCommercialized, Is.True);
        }

        [Test]
        public void Test02_MultiPathAdaptation_PathB_NativeDomestication_WildProgenitorToLandrace()
        {
            var world = BronzeAgeNileScenario.CreateDefault(1002UL);

            // Wild Nile delta reed-grain domestication
            var trial = new AgriculturalExperimentProject(
                experimentId: 502,
                kingdomId: 1,
                settlementId: 2,
                trialType: AgriculturalTrialType.CropAcclimatization,
                pathway: AdaptationPathway.NativeDomestication,
                title: "Delta Wild Papyrus Seed Domestication",
                targetCropId: 1,
                pledgedSeedKg: 60f,
                pledgedCapital: 30f,
                requiredLabor: 300f,
                requiredSeasons: 2,
                stressFactor: 0.15f);

            trial.AdvanceSeasonProgress(1.0f, 0.85f, 1.0f);
            trial.AdvanceSeasonProgress(1.0f, 0.85f, 1.0f);

            world.Agronomy.AdaptationEngine.ResolveTrialOutcome(
                trial,
                world.Varieties,
                world.Crops,
                world.AgriculturalKnowledge,
                new DeterministicRandom(RandomStreamId.Agronomy, 888UL),
                world.Clock.CurrentDate,
                world.Chronicle);

            Assert.That(trial.IsCompleted, Is.True);
            Assert.That(world.Varieties.ContainsKey(trial.ProducedVarietyId), Is.True);
            var variety = world.Varieties[trial.ProducedVarietyId];
            Assert.That(variety.SeedRetentionRate, Is.GreaterThanOrEqualTo(0.10f));
            Assert.That(variety.YieldStabilityFactor, Is.GreaterThanOrEqualTo(0.65f));
        }

        [Test]
        public void Test03_MultiPathAdaptation_PathC_CropImprovement_LandraceToHighYieldCultivar()
        {
            var world = BronzeAgeNileScenario.CreateDefault(1003UL);

            var trial = new AgriculturalExperimentProject(
                experimentId: 503,
                kingdomId: 1,
                settlementId: 1,
                trialType: AgriculturalTrialType.SelectivePlantBreedingTrial,
                pathway: AdaptationPathway.ExistingCropImprovement,
                title: "Upper Egyptian High-Density Emmer Selection",
                targetCropId: 1,
                targetVarietyId: 101,
                pledgedSeedKg: 100f,
                pledgedCapital: 75f,
                requiredLabor: 250f,
                requiredSeasons: 2,
                stressFactor: 0.20f);

            trial.AdvanceSeasonProgress(1.3f, 0.95f, 1.0f);
            trial.AdvanceSeasonProgress(1.3f, 0.95f, 1.0f);

            world.Agronomy.AdaptationEngine.ResolveTrialOutcome(
                trial,
                world.Varieties,
                world.Crops,
                world.AgriculturalKnowledge,
                new DeterministicRandom(RandomStreamId.Agronomy, 999UL),
                world.Clock.CurrentDate,
                world.Chronicle);

            Assert.That(trial.IsCompleted, Is.True);
            Assert.That(world.Varieties.ContainsKey(trial.ProducedVarietyId), Is.True);
            var improved = world.Varieties[trial.ProducedVarietyId];
            Assert.That(improved.BaseYieldMultiplier, Is.GreaterThan(1.0f));
            Assert.That(improved.WaterRequirementMultiplier, Is.GreaterThan(1.0f));
        }

        [Test]
        public void Test04_MultiPathAdaptation_PathD_ForeignExpertKnowledgeTransfer_TrainsDomesticApprentices()
        {
            var world = BronzeAgeNileScenario.CreateDefault(1004UL);

            // Create domestic apprentice agronomist
            var apprentice = new IndividualAgentState(
                agentId: 701,
                kingdomId: 1,
                settlementId: 1,
                territoryId: 1,
                name: "Ptahhotep the Younger",
                age: AgeBracket.Adult,
                profession: ProfessionCategory.SpecialistAgronomistBotanist,
                skill: SkillTier.TierI_Apprentice);
            apprentice.EducationProgress = 0.50f;
            world.AddIndividualAgent(apprentice);

            // Foreign expert contract with Byblos master agronomist
            var contract = new ExpertContract
            {
                ContractId = 801,
                ExpertPersonId = 999,
                OriginKingdomId = 3,
                EmployerKingdomId = 1,
                Profession = ProfessionCategory.SpecialistAgronomistBotanist,
                SkillTier = SkillTier.TierV_MasterExpert,
                ContractType = ExpertContractType.ApprenticeshipAndTeachingMission,
                MonthlySalaryDeben = 15f,
                DurationMonths = 24,
                ElapsedMonths = 0,
                StartDate = world.Clock.CurrentDate,
                ExpirationDate = new HistoricalDate(world.Clock.CurrentDate.Year + 2, world.Clock.CurrentDate.Month, world.Clock.CurrentDate.Day),
                RequiredApprenticeTrainees = 1,
                TrainedApprenticesCount = 0,
                IsActive = true
            };
            world.AddExpertContract(contract);

            // Step weekly for several months to accumulate apprenticeship mentoring
            for (int w = 0; w < 75; w++)
            {
                world.StepDays(7);
                if (contract.TrainedApprenticesCount > 0) break;
            }

            Assert.That(apprentice.SkillTier, Is.GreaterThan(SkillTier.TierI_Apprentice));
            Assert.That(contract.TrainedApprenticesCount, Is.GreaterThanOrEqualTo((ushort)1));
        }

        [Test]
        public void Test05_MultiPathAdaptation_PathE_EnvironmentalAdaptation_CalibratesSalinityAndSoil()
        {
            var world = BronzeAgeNileScenario.CreateDefault(1005UL);

            var trial = new AgriculturalExperimentProject(
                experimentId: 505,
                kingdomId: 1,
                settlementId: 2,
                trialType: AgriculturalTrialType.DroughtStressTrial,
                pathway: AdaptationPathway.EnvironmentalAdaptation,
                title: "Delta Saline Marsh Stress Trial",
                targetCropId: 1,
                targetVarietyId: 101,
                stressFactor: 0.25f);

            trial.AdvanceSeasonProgress(1.3f, 0.95f, 1.0f);
            trial.AdvanceSeasonProgress(1.3f, 0.95f, 1.0f);

            world.Agronomy.AdaptationEngine.ResolveTrialOutcome(
                trial,
                world.Varieties,
                world.Crops,
                world.AgriculturalKnowledge,
                new DeterministicRandom(RandomStreamId.Agronomy, 777UL),
                world.Clock.CurrentDate,
                world.Chronicle);

            Assert.That(trial.IsCompleted, Is.True);
            Assert.That(world.Varieties.ContainsKey(trial.ProducedVarietyId), Is.True);
            var adapted = world.Varieties[trial.ProducedVarietyId];
            Assert.That(adapted.DroughtTolerance, Is.GreaterThanOrEqualTo(0.40f));
        }

        [Test]
        public void Test06_MultiPathAdaptation_PathF_ScientificExperiment_HypothesisToControlledTrial()
        {
            var world = BronzeAgeNileScenario.CreateDefault(1006UL);

            var trial = new AgriculturalExperimentProject(
                experimentId: 506,
                kingdomId: 1,
                settlementId: 1,
                trialType: AgriculturalTrialType.SoilNutrientFertilizerTrial,
                pathway: AdaptationPathway.ScientificExperiment,
                title: "Controlled Alluvial Silt Application Response Trial",
                targetCropId: 1,
                stressFactor: 0.15f);

            trial.AdvanceSeasonProgress(1.4f, 0.95f, 1.0f);

            world.Agronomy.AdaptationEngine.ResolveTrialOutcome(
                trial,
                world.Varieties,
                world.Crops,
                world.AgriculturalKnowledge,
                new DeterministicRandom(RandomStreamId.Agronomy, 222UL),
                world.Clock.CurrentDate,
                world.Chronicle);

            Assert.That(trial.IsCompleted, Is.True);
            Assert.That(world.Varieties.ContainsKey(trial.ProducedVarietyId), Is.True);
            var cultivar = world.Varieties[trial.ProducedVarietyId];
            Assert.That(cultivar.IsLocallyAdapted, Is.True);
            Assert.That(cultivar.YieldStabilityFactor, Is.GreaterThanOrEqualTo(0.70f));
        }

        #endregion

        #region 2. Soil & Environmental Compatibility

        [Test]
        public void Test07_SoilCompatibility_AlluvialSiltVsCalcareousVsSandyLoam()
        {
            var alluvialVariety = new AgronomicVariety(1, 1, "test.alluvial", "Test Alluvial",
                AgronomicVarietyType.StabilizedCultivar, preferredSoil: SoilType.AlluvialSilt);

            var calcareousParcel = FieldParcelState.CreateDefault(1, 1, 1, SoilType.Calcareous);
            var alluvialParcel = FieldParcelState.CreateDefault(2, 1, 1, SoilType.AlluvialSilt);
            var sandyParcel = FieldParcelState.CreateDefault(3, 1, 1, SoilType.SandyLoam);

            float alluvialScore = SoilCompatibilityEngine.CalculateSuitability(in alluvialParcel, alluvialVariety);
            float calcareousScore = SoilCompatibilityEngine.CalculateSuitability(in calcareousParcel, alluvialVariety);
            float sandyScore = SoilCompatibilityEngine.CalculateSuitability(in sandyParcel, alluvialVariety);

            Assert.That(alluvialScore, Is.GreaterThan(calcareousScore));
            Assert.That(alluvialScore, Is.GreaterThan(sandyScore));
        }

        [Test]
        public void Test08_SoilCompatibility_SalinityStressPenalty_HalophyteVsSensitive()
        {
            var sensitiveVariety = new AgronomicVariety(1, 1, "test.sensitive", "Sensitive Emmer",
                AgronomicVarietyType.SelectiveHighYield, salinity: 0.10f);
            var halophyticVariety = new AgronomicVariety(2, 1, "test.halophyte", "Halophytic Barley",
                AgronomicVarietyType.SalinityTolerant, salinity: 0.85f);

            var saltyParcel = FieldParcelState.CreateDefault(1, 1, 1, SoilType.SandyLoam);
            saltyParcel.Salinity = 160; // Elevated brackish salinity

            float sensitivePenalty = SoilCompatibilityEngine.ComputeSalinityPenalty(in saltyParcel, sensitiveVariety);
            float halophyticPenalty = SoilCompatibilityEngine.ComputeSalinityPenalty(in saltyParcel, halophyticVariety);

            Assert.That(sensitivePenalty, Is.GreaterThan(halophyticPenalty));
            Assert.That(halophyticPenalty, Is.LessThan(0.15f));
        }

        [Test]
        public void Test09_SoilCompatibility_DroughtRisk_IrrigatedCanalEliminatesPenalty()
        {
            var dryParcel = FieldParcelState.CreateDefault(1, 1, 1, SoilType.SandyLoam);
            dryParcel.SoilMoisture = 40; // Very dry soil
            dryParcel.IrrigationAccess = IrrigationAccessLevel.None;

            var irrigatedParcel = FieldParcelState.CreateDefault(2, 1, 1, SoilType.SandyLoam);
            irrigatedParcel.SoilMoisture = 220; // High moisture through canal network
            irrigatedParcel.IrrigationAccess = IrrigationAccessLevel.CanalDitchNetwork;

            var variety = new AgronomicVariety(1, 1, "test.crop", "Test Crop",
                AgronomicVarietyType.StabilizedCultivar, drought: 0.50f);

            float dryRisk = SoilCompatibilityEngine.ComputeDroughtRisk(in dryParcel, variety);
            float irrigatedRisk = SoilCompatibilityEngine.ComputeDroughtRisk(in irrigatedParcel, variety);

            Assert.That(dryRisk, Is.GreaterThan(0.40f));
            Assert.That(irrigatedRisk, Is.EqualTo(0.0f), "Canal network irrigation eliminates drought risk.");
        }

        #endregion

        #region 3. Plant Breeding Progression & Physiological Tradeoffs

        [Test]
        public void Test10_PlantBreeding_GenerationProgression_AccumulatesTraitModifications()
        {
            var world = BronzeAgeNileScenario.CreateDefault(5555UL);
            var baseVariety = new AgronomicVariety(1, 1, "test.base", "Base Strain",
                AgronomicVarietyType.UnimprovedLandrace, yieldMult: 1.0f, waterMult: 1.0f, fertMult: 1.0f);

            var nextGen = world.Agronomy.BreedingEngine.BreedPlantVariety(
                baseVariety,
                AgronomicVarietyType.SelectiveHighYield,
                HistoricalBreedingMethod.MassPhenotypicSelection,
                1.2f,
                555,
                world.RandomProvider.Breeding);

            Assert.That(nextGen.BaseYieldMultiplier, Is.GreaterThan(baseVariety.BaseYieldMultiplier));
            Assert.That(nextGen.WaterRequirementMultiplier, Is.GreaterThan(baseVariety.WaterRequirementMultiplier));
            Assert.That(nextGen.FertilizerDemandMultiplier, Is.GreaterThan(baseVariety.FertilizerDemandMultiplier));
        }

        [Test]
        public void Test11_PlantBreeding_TraitTradeoffs_HighYieldStrictlyPenalizesWaterAndFertilizer()
        {
            var variety = new AgronomicVariety(1, 1, "test.high_yield", "High Yield Emmer",
                AgronomicVarietyType.SelectiveHighYield, yieldMult: 1.35f, waterMult: 1.30f, fertMult: 1.35f);

            // Yield increase of +35% requires at least +25% water and fertilizer
            float yieldExcess = variety.BaseYieldMultiplier - 1.0f;
            float waterExcess = variety.WaterRequirementMultiplier - 1.0f;
            float fertExcess = variety.FertilizerDemandMultiplier - 1.0f;

            Assert.That(waterExcess, Is.GreaterThanOrEqualTo(yieldExcess * 0.70f));
            Assert.That(fertExcess, Is.GreaterThanOrEqualTo(yieldExcess * 0.80f));
        }

        [Test]
        public void Test12_PlantBreeding_FastMaturingTradeoff_ReducesGDDAtCostOfBiomass()
        {
            var fastVariety = new AgronomicVariety(1, 1, "test.fast", "Fast Maturing Barley",
                AgronomicVarietyType.FastMaturing, yieldMult: 0.82f, gddMult: 0.78f);

            Assert.That(fastVariety.GDDRequirementMultiplier, Is.LessThan(1.0f));
            Assert.That(fastVariety.BaseYieldMultiplier, Is.LessThan(1.0f),
                "Faster vegetative development strictly reduces accumulated photosynthetic biomass yield.");
        }

        #endregion

        #region 4. Livestock Breeding Progression & Physiological Tradeoffs

        [Test]
        public void Test13_LivestockBreeding_DraftPowerImprovement_IncreasesDailyFeedDemand()
        {
            var world = BronzeAgeNileScenario.CreateDefault(6666UL);
            var baselineOx = new LivestockBreed(1, LivestockSpecies.Cattle, LivestockBreedType.TraditionalLandrace,
                "breed.test.base_ox", "Base Ox", draftPower: 1.0f, dailyFeedKg: 8.0f);

            var improvedDraft = world.Agronomy.BreedingEngine.BreedLivestock(
                baselineOx,
                LivestockBreedType.DraftWorkSpecialized,
                1.25f,
                667,
                world.RandomProvider.Breeding);

            Assert.That(improvedDraft.DraftPowerScore, Is.GreaterThan(baselineOx.DraftPowerScore));
            Assert.That(improvedDraft.DailyFeedRequirementKg, Is.GreaterThan(baselineOx.DailyFeedRequirementKg),
                "Elevated muscular draft capability requires higher daily caloric feed intake.");
            Assert.That(improvedDraft.GenerationIndex, Is.EqualTo(baselineOx.GenerationIndex + 1));
        }

        [Test]
        public void Test14_LivestockBreeding_WoolFiberSpecialization_IncreasesTextileQuality()
        {
            var sheep = new LivestockBreed(2, LivestockSpecies.Sheep, LivestockBreedType.WoolFiberSpecialized,
                "breed.test.wool_sheep", "Fine Wool Sheep", woolQuality: 0.88f, dailyFeedKg: 2.2f);

            Assert.That(sheep.FiberWoolQualityScore, Is.GreaterThan(0.75f));
            Assert.That(sheep.Species, Is.EqualTo(LivestockSpecies.Sheep));
        }

        [Test]
        public void Test15_LivestockBreeding_DairySpecialization_IncreasesLactationYield()
        {
            var dairyCow = new LivestockBreed(3, LivestockSpecies.Cattle, LivestockBreedType.DairySpecialized,
                "breed.test.dairy_cow", "Delta Dairy Cow", milkWeekly: 25.0f, dailyFeedKg: 11.0f);

            Assert.That(dairyCow.MilkProductionPerWeekLiters, Is.GreaterThan(20.0f));
            Assert.That(dairyCow.DailyFeedRequirementKg, Is.GreaterThan(9.0f));
        }

        #endregion

        #region 5. Experimental Trial Mechanics & The Value of Failure

        [Test]
        public void Test16_AgriculturalTrial_PhysicalResourceConsumption_SeedAndCapitalExpended()
        {
            var trial = new AgriculturalExperimentProject(
                experimentId: 901,
                kingdomId: 1,
                settlementId: 1,
                trialType: AgriculturalTrialType.SoilNutrientFertilizerTrial,
                pathway: AdaptationPathway.ExistingCropImprovement,
                title: "Fertilizer Micro-Plot Trial",
                targetCropId: 1,
                pledgedSeedKg: 100f,
                pledgedCapital: 40f,
                requiredLabor: 200f);

            trial.AdvanceSeasonProgress(1.0f, 1.0f, 1.0f);

            Assert.That(trial.ExpendedSeedKg, Is.GreaterThan(0f));
            Assert.That(trial.ExpendedCapitalSilverDeben, Is.GreaterThan(0f));
            Assert.That(trial.AccumulatedObservations, Is.GreaterThan(0f));
            Assert.That(trial.CurrentUncertainty, Is.LessThan(1.0f));
        }

        [Test]
        public void Test17_AgriculturalTrial_ValueOfFailure_FailedTrialGeneratesKnowledgeAndReducesUncertainty()
        {
            var world = BronzeAgeNileScenario.CreateDefault(7777UL);

            // Severe stress trial with high stress factor
            var trial = new AgriculturalExperimentProject(
                experimentId: 902,
                kingdomId: 1,
                settlementId: 1,
                trialType: AgriculturalTrialType.DroughtStressTrial,
                pathway: AdaptationPathway.EnvironmentalAdaptation,
                title: "Extreme Desert Heat Stress Trial",
                targetCropId: 1,
                stressFactor: 0.95f);

            world.Agronomy.AdaptationEngine.ResolveTrialOutcome(
                trial,
                world.Varieties,
                world.Crops,
                world.AgriculturalKnowledge,
                new DeterministicRandom(RandomStreamId.Agronomy, 12UL),
                world.Clock.CurrentDate,
                world.Chronicle);

            Assert.That(trial.IsCompleted, Is.True);
            // Crucial: Value of Failure generates general knowledge
            Assert.That(trial.ResultingKnowledgeScore, Is.GreaterThan(0.0f));
            Assert.That(world.AgriculturalKnowledge.Any(k => k.Identifier.Contains("failure")), Is.True);
        }

        [Test]
        public void Test18_AgriculturalTrial_PartialAdaptationOutcome_AppliesTradeoffSummary()
        {
            var world = BronzeAgeNileScenario.CreateDefault(8888UL);

            var trial = new AgriculturalExperimentProject(
                experimentId: 903,
                kingdomId: 1,
                settlementId: 1,
                trialType: AgriculturalTrialType.CropAcclimatization,
                pathway: AdaptationPathway.EnvironmentalAdaptation,
                title: "Moderate Flood Basin Stress Trial",
                targetCropId: 1,
                stressFactor: 0.45f);

            world.Agronomy.AdaptationEngine.ResolveTrialOutcome(
                trial,
                world.Varieties,
                world.Crops,
                world.AgriculturalKnowledge,
                new DeterministicRandom(RandomStreamId.Agronomy, 333UL),
                world.Clock.CurrentDate,
                world.Chronicle);

            Assert.That(trial.IsCompleted, Is.True);
            if (trial.ProducedVarietyId > 0 && world.Varieties.TryGetValue(trial.ProducedVarietyId, out var result))
            {
                Assert.That(result.TradeoffSummary, Is.Not.Empty);
            }
        }

        #endregion

        #region 6. Physical Resource Conservation (Gross vs Net Harvest & Retained Seed)

        [Test]
        public void Test19_PhysicalResourceConservation_GrossHarvestSplitsIntoNetAndRetainedSeed()
        {
            var world = BronzeAgeNileScenario.CreateDefault(2001UL);
            var kemet = world.GetPolity(1);

            // Step to Peret (sowing) then to Shemu (harvest)
            world.StepDays(245);

            // Verify harvest occurred and granary surplus exists
            Assert.That(kemet.GranaryGrainTons, Is.GreaterThan(0f));

            // Verify Chronicle recorded gross yield and retained seed
            var harvestRecord = world.Chronicle.AllRecords.FirstOrDefault(r => r.NarrativeSummary.Contains("Shemu"));
            Assert.That(harvestRecord.RecordId, Is.GreaterThan(0));
            Assert.That(harvestRecord.NarrativeSummary, Does.Contain("retained as seed"));
        }

        [Test]
        public void Test20_PhysicalResourceConservation_RetainedSeedNotAvailableForRations()
        {
            var variety = new AgronomicVariety(1, 1, "test.retention", "Retention Test Emmer",
                AgronomicVarietyType.StabilizedCultivar, seedRetention: 0.15f);

            float grossHarvestKg = 1000f;
            float netFoodKg = grossHarvestKg * (1.0f - variety.SeedRetentionRate);
            float seedKg = grossHarvestKg * variety.SeedRetentionRate;

            Assert.That(netFoodKg, Is.EqualTo(850f));
            Assert.That(seedKg, Is.EqualTo(150f));
            Assert.That(netFoodKg + seedKg, Is.EqualTo(grossHarvestKg), "Physical mass conservation must hold strictly.");
        }

        #endregion

        #region 7. Agricultural Knowledge Ontology (7 Tiers)

        [Test]
        public void Test21_KnowledgeOntology_7TierProgression_PromotesWhenCompetenceMet()
        {
            var record = new AgriculturalKnowledgeRecord(
                knowledgeId: 1,
                kingdomId: 1,
                identifier: "agriknow.test_irrigation",
                title: "Controlled Furrow Silt Management",
                tier: AgriculturalKnowledgeTier.Observation,
                competence: 0.40f);

            Assert.That(record.TryPromoteTier(), Is.False, "Promotion requires competence >= 0.70");

            record.CompetenceScore = 0.85f;
            Assert.That(record.TryPromoteTier(), Is.True);
            Assert.That(record.Tier, Is.EqualTo(AgriculturalKnowledgeTier.AgriculturalHypothesis));
        }

        [Test]
        public void Test22_KnowledgeOntology_PublicPractice_ProvidesSystemicYieldAndWaterBonuses()
        {
            var record = new AgriculturalKnowledgeRecord(
                knowledgeId: 2,
                kingdomId: 1,
                identifier: "agriknow.basin_water_retention",
                title: "Alluvial Basin Water Retention Dykes",
                tier: AgriculturalKnowledgeTier.ProductionCapability,
                competence: 0.90f,
                isPublicPractice: true,
                yieldBonus: 0.08f,
                waterBonus: 0.12f);

            Assert.That(record.IsPublicPractice, Is.True);
            Assert.That(record.GeneralKnowledgeYieldBonus, Is.EqualTo(0.08f));
            Assert.That(record.WaterEfficiencyBonus, Is.EqualTo(0.12f));
        }

        #endregion

        #region 8. Capability Network Integration (Economy, Government, Infrastructure)

        [Test]
        public void Test23_EconomicIntegration_HighYieldVarietyIncreasesMarketSupplyAndDepressesSpotPrice()
        {
            var world = BronzeAgeNileScenario.CreateDefault(3001UL);
            var thebesMarket = world.GetMarket(1);
            Assert.That(thebesMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var initialRecord), Is.True);
            float initialPrice = initialRecord.LastSpotPrice;

            // Step through harvest
            world.StepDays(245);

            Assert.That(thebesMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var postHarvestRecord), Is.True);
            float postHarvestPrice = postHarvestRecord.LastSpotPrice;
            // Market supply increase shifts spot price downward
            Assert.That(postHarvestPrice, Is.LessThanOrEqualTo(initialPrice));
        }

        [Test]
        public void Test24_GovernmentFiscalIntegration_HighYieldIncreasesHarvestTitheCollection()
        {
            var world = BronzeAgeNileScenario.CreateDefault(3002UL);
            var kemet = world.GetPolity(1);

            world.StepDays(245);

            var harvestTithe = kemet.RecentTaxAssessments.FirstOrDefault(a => a.ObligationType == TaxObligationType.AgriculturalHarvestTithes);
            Assert.That(harvestTithe, Is.Not.Null);
            Assert.That(harvestTithe.AssessableTaxBase, Is.GreaterThan(80f));
            Assert.That(harvestTithe.ActualCollectedAmount, Is.GreaterThan(10f));
        }

        #endregion

        #region 9. Crisis / Failure Scenarios

        [Test]
        public void Test25_CrisisScenario_SevereDrought_UnadaptedVarietyCollapsesWhileHardySurvives()
        {
            var hardyVariety = new AgronomicVariety(1, 1, "test.hardy", "Hardy Landrace",
                AgronomicVarietyType.DroughtResistant, yieldMult: 0.85f, drought: 0.85f);
            var sensitiveHighYield = new AgronomicVariety(2, 1, "test.fragile", "High Yield Fragile",
                AgronomicVarietyType.SelectiveHighYield, yieldMult: 1.40f, drought: 0.20f);

            var parchedParcel = FieldParcelState.CreateDefault(1, 1, 1, SoilType.SandyLoam);
            parchedParcel.SoilMoisture = 30; // Severe drought conditions
            parchedParcel.IrrigationAccess = IrrigationAccessLevel.None;

            float hardyDroughtRisk = SoilCompatibilityEngine.ComputeDroughtRisk(in parchedParcel, hardyVariety);
            float fragileDroughtRisk = SoilCompatibilityEngine.ComputeDroughtRisk(in parchedParcel, sensitiveHighYield);

            Assert.That(fragileDroughtRisk, Is.GreaterThan(0.70f));
            Assert.That(hardyDroughtRisk, Is.LessThan(0.35f));
            Assert.That(fragileDroughtRisk, Is.GreaterThan(hardyDroughtRisk * 2.0f),
                "Fragile high-yield cultivar suffers more than double the drought risk under severe moisture deficit.");
        }

        [Test]
        public void Test26_CrisisScenario_SalinityBuildup_HalophyticVarietyProtectsProduction()
        {
            var regularVariety = new AgronomicVariety(1, 1, "test.regular", "Regular Emmer",
                AgronomicVarietyType.StabilizedCultivar, salinity: 0.20f);
            var halophyticVariety = new AgronomicVariety(2, 1, "test.halophytic", "Halophytic Barley",
                AgronomicVarietyType.SalinityTolerant, salinity: 0.80f);

            var degradedParcel = FieldParcelState.CreateDefault(1, 1, 1, SoilType.SandyLoam);
            degradedParcel.Salinity = 180; // High salt buildup

            float regularPenalty = SoilCompatibilityEngine.ComputeSalinityPenalty(in degradedParcel, regularVariety);
            float halophyticPenalty = SoilCompatibilityEngine.ComputeSalinityPenalty(in degradedParcel, halophyticVariety);

            Assert.That(regularPenalty, Is.GreaterThan(0.60f));
            Assert.That(halophyticPenalty, Is.LessThan(0.10f));
        }

        #endregion

        #region 10. SimLOD Consistency

        [Test]
        public void Test27_SimLOD_Consistency_LOD0FieldTrialsToLOD3AggregateYieldModifiers()
        {
            var variety = new AgronomicVariety(1, 1, "test.variety", "Test Cultivar",
                AgronomicVarietyType.StabilizedCultivar, yieldMult: 1.20f, preferredSoil: SoilType.AlluvialSilt, adaptationScore: 1.0f);

            var parcel = FieldParcelState.CreateDefault(1, 1, 1, SoilType.AlluvialSilt);
            parcel.SoilMoisture = 220; // Optimal post-flood moisture
            float suitability = SoilCompatibilityEngine.CalculateSuitability(in parcel, variety);

            // Combined effective yield modifier must be consistent across scales
            Assert.That(suitability, Is.EqualTo(1.20f).Within(0.001f));
        }

        #endregion

        #region 11. Deterministic PRNG & Replay

        [Test]
        public void Test28_DeterministicPRNG_AgronomyAndBreedingStreamsAreIsolated()
        {
            var provider1 = new RandomStreamProvider(12345UL);
            var provider2 = new RandomStreamProvider(12345UL);

            // Perturb Warfare and Population on provider2 with 5000 random calls
            for (int i = 0; i < 5000; i++)
            {
                provider2.Warfare.NextUInt64();
                provider2.Population.NextUInt64();
            }

            // Verify Agronomy and Breeding streams produce identical outputs
            for (int i = 0; i < 50; i++)
            {
                Assert.That(provider1.Agronomy.NextUInt64(), Is.EqualTo(provider2.Agronomy.NextUInt64()));
                Assert.That(provider1.Breeding.NextUInt64(), Is.EqualTo(provider2.Breeding.NextUInt64()));
            }
        }

        [Test]
        public void Test29_DeterministicReplay_IdenticalSeedProducesIdenticalAgronomicHistory()
        {
            var world1 = BronzeAgeNileScenario.CreateDefault(7777UL);
            var world2 = BronzeAgeNileScenario.CreateDefault(7777UL);

            world1.StepDays(360);
            world2.StepDays(360);

            Assert.That(world1.Varieties.Count, Is.EqualTo(world2.Varieties.Count));
            Assert.That(world1.Breeds.Count, Is.EqualTo(world2.Breeds.Count));
            Assert.That(world1.Chronicle.AllRecords.Count, Is.EqualTo(world2.Chronicle.AllRecords.Count));

            for (int i = 0; i < world1.Chronicle.AllRecords.Count; i++)
            {
                var r1 = world1.Chronicle.AllRecords[i];
                var r2 = world2.Chronicle.AllRecords[i];
                Assert.That(r1.EventType, Is.EqualTo(r2.EventType));
                Assert.That(r1.OccurrenceDate.Equals(r2.OccurrenceDate), Is.True);
            }
        }

        #endregion

        #region 12. Save / Load Lossless Restoration

        [Test]
        public void Test30_SaveLoad_LosslessRestoration_OfAllAgronomicState()
        {
            var world = BronzeAgeNileScenario.CreateDefault(8888UL);

            // Add experimental project and knowledge
            var exp = new AgriculturalExperimentProject(
                experimentId: 777,
                kingdomId: 1,
                settlementId: 1,
                trialType: AgriculturalTrialType.SelectivePlantBreedingTrial,
                pathway: AdaptationPathway.ExistingCropImprovement,
                title: "Special Royal Selection Plot",
                targetCropId: 1,
                targetVarietyId: 101,
                pledgedSeedKg: 75f,
                pledgedCapital: 35f);
            world.AddExperimentProject(exp);

            var kn = new AgriculturalKnowledgeRecord(
                knowledgeId: 99,
                kingdomId: 1,
                identifier: "agriknow.restoration_test",
                title: "Restoration Test Knowledge",
                tier: AgriculturalKnowledgeTier.ValidatedPractice,
                competence: 0.72f,
                isPublicPractice: true,
                yieldBonus: 0.06f,
                waterBonus: 0.09f);
            world.AddAgriculturalKnowledge(kn);

            // Step forward 60 days
            world.StepDays(60);

            // Save
            var saveData = world.SaveState();
            Assert.That(saveData.Varieties.Count, Is.GreaterThan(0));
            Assert.That(saveData.Breeds.Count, Is.GreaterThan(0));
            Assert.That(saveData.AgronomicTrials.Count, Is.GreaterThan(0));
            Assert.That(saveData.AgriculturalKnowledge.Count, Is.GreaterThan(0));

            // Create blank world and restore
            var restoredWorld = new SimulationWorld(99999UL, new HistoricalDate(-1000, 1, 1));
            restoredWorld.RestoreState(saveData);

            Assert.That(restoredWorld.Varieties.Count, Is.EqualTo(world.Varieties.Count));
            Assert.That(restoredWorld.Breeds.Count, Is.EqualTo(world.Breeds.Count));
            Assert.That(restoredWorld.ExperimentProjects.Count, Is.EqualTo(world.ExperimentProjects.Count));
            Assert.That(restoredWorld.AgriculturalKnowledge.Count, Is.EqualTo(world.AgriculturalKnowledge.Count));

            var restoredExp = restoredWorld.ExperimentProjects.FirstOrDefault(e => e.ExperimentId == 777);
            Assert.That(restoredExp, Is.Not.Null);
            Assert.That(restoredExp.Title, Is.EqualTo("Special Royal Selection Plot"));
            Assert.That(restoredExp.PledgedSeedKg, Is.EqualTo(75f));

            var restoredKn = restoredWorld.AgriculturalKnowledge.FirstOrDefault(k => k.KnowledgeId == 99);
            Assert.That(restoredKn, Is.Not.Null);
            Assert.That(restoredKn.Title, Is.EqualTo("Restoration Test Knowledge"));
            Assert.That(restoredKn.Tier, Is.EqualTo(kn.Tier));
        }

        #endregion

        #region 13. Zero-Allocation Steady-State Performance Benchmark

        [Test]
        public void Test31_Performance_ZeroManagedAllocation_InSteadyStateStepDays7()
        {
            var world = BronzeAgeNileScenario.CreateDefault(66666UL);

            // Warm up JIT, internal collections, and calendar state
            world.StepDays(14);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long memoryBefore = GC.GetAllocatedBytesForCurrentThread();

            // Run steady-state weekly step with Agronomy, Breeding, Trials, and Knowledge active
            world.StepDays(7);

            long memoryAfter = GC.GetAllocatedBytesForCurrentThread();
            long allocatedBytes = memoryAfter - memoryBefore;

            Assert.That(allocatedBytes, Is.EqualTo(0L),
                $"Steady-state StepDays(7) with Agronomy & Bio-Improvement active must allocate 0 bytes, but allocated {allocatedBytes} bytes.");
        }

        #endregion

        #region 14. Scenarios A and B Multi-Year Execution

        [Test]
        public void Test32_ScenarioA_BronzeAgeNile_MultiYearAgronomyExecution()
        {
            var world = BronzeAgeNileScenario.CreateDefault(1250UL);

            // Execute 2 complete Nile agricultural cycles (720 days)
            world.StepDays(720);

            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1248));
            Assert.That(world.Varieties.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(world.Breeds.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(world.AgriculturalKnowledge.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(world.Chronicle.AllRecords.Count, Is.GreaterThan(10));
        }

        [Test]
        public void Test33_ScenarioB_AegeanBronze_MediterraneanHydrologyAgronomyExecution()
        {
            var world = AegeanBronzeScenario.CreateDefault(1300UL);

            // Execute 2 complete Aegean agricultural cycles (720 days)
            world.StepDays(720);

            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1298));
            Assert.That(world.Varieties.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(world.Breeds.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(world.AgriculturalKnowledge.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(world.Chronicle.AllRecords.Count, Is.GreaterThan(5));
        }

        #endregion
    }
}
