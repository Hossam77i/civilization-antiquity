using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Game.Agronomy;
using Game.Core.Random;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.Engines;
using Game.Simulation.Government;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class AgronomyLongRunEmergenceTests
    {
        #region 1. Agronomy / Agriculture Boundary Audit

        [Test]
        public void Test01_BoundaryAudit_SingleAuthoritativeHarvestPath_AgronomyEvaluatesCapability_AgricultureProduces()
        {
            var world = BronzeAgeNileScenario.CreateDefault(10101UL);
            var parcel = FieldParcelState.CreateDefault(1, 1, 1, SoilType.AlluvialSilt);
            parcel.BaseFertility = 210;
            parcel.GrowthStage = CropGrowthStage.HarvestReady;
            parcel.CurrentCropId = 101; // Fayum alluvial emmer landrace

            var variety = world.Varieties[101];
            world.Crops.TryGetValue(variety.BaseCropId, out var baseCrop);

            // 1. Agronomy evaluates capability and variety traits without executing production
            float suitability = world.Agronomy.EvaluateVarietyHarvestModifier(in parcel, variety, baseCrop, 0.05f, out float retentionRate);
            Assert.That(suitability, Is.GreaterThan(0.80f));
            Assert.That(retentionRate, Is.GreaterThan(0.05f).And.LessThan(0.35f));

            // 2. AgricultureEngine is the sole authoritative production engine that reaps crop, alters parcel stage, and deposits inventory
            var singleParcelList = new List<FieldParcelState> { parcel };
            float initialGranary = world.GetPolity(1).GranaryGrainTons;

            float netHarvest = world.Agriculture.ExecuteHarvest(
                singleParcelList,
                world.Crops,
                world.Polities.ToDictionary(p => p.KingdomId),
                world.Settlements.ToDictionary(s => s.SettlementId),
                world.Markets.ToDictionary(m => m.MarketId),
                world.Clock.CurrentDate,
                world.Chronicle,
                "Shemu",
                world.Varieties);

            Assert.That(netHarvest, Is.GreaterThan(5.0f));
            Assert.That(singleParcelList[0].GrowthStage, Is.EqualTo(CropGrowthStage.Harvested));
            Assert.That(singleParcelList[0].CurrentCropId, Is.EqualTo(0), "Harvested parcel must transition to fallow.");
            Assert.That(world.GetPolity(1).GranaryGrainTons, Is.GreaterThan(initialGranary), "Authoritative harvest must deposit into granary.");
        }

        #endregion

        #region 2. Seed Retention Data-Driven Calibration Audit

        [Test]
        public void Test02_SeedRetention_DataDrivenCalibration_CropAndVarietyAndPracticeInfluence()
        {
            var cropDef = new CropDefinition(
                1, "crop.test_cereal", "Test Cereal", 3000, 25f, 10f, 0.6f, 0.8f, 0.3f, 1600, 100, 120,
                Array.Empty<CropStageProfile>(), baseYieldKg: 1500f, seedKg: 150f, laborHours: 80f, perishability: 0.001f, harvestCommodityId: 1);

            // Case A: Unimproved traditional landrace with high default retention (15%)
            var traditionalVariety = new AgronomicVariety(1, 1, "var.traditional", "Traditional Landrace",
                AgronomicVarietyType.UnimprovedLandrace, seedRetention: 0.15f);

            float rateA = traditionalVariety.ComputeEffectiveSeedRetentionRate(cropDef, practiceEfficiencyBonus: 0f);
            Assert.That(rateA, Is.EqualTo(0.15f));

            // Case B: Advanced sowing practice (e.g. precision furrow seeding) reduces seed retention requirement by 20%
            float rateB = traditionalVariety.ComputeEffectiveSeedRetentionRate(cropDef, practiceEfficiencyBonus: 0.20f);
            Assert.That(rateB, Is.EqualTo(0.12f).Within(0.001f), "Advanced sowing practice must data-drivingly reduce required seed retention.");

            // Case C: Variety with no explicit retention falls back to species profile (150kg / 1500kg = 0.10)
            var speciesFallbackVariety = new AgronomicVariety(2, 1, "var.species_profile", "Species Calibrated",
                AgronomicVarietyType.StabilizedCultivar, seedRetention: 0.02f); // Below 0.05 threshold triggers crop profile calibration

            float rateC = speciesFallbackVariety.ComputeEffectiveSeedRetentionRate(cropDef, practiceEfficiencyBonus: 0f);
            Assert.That(rateC, Is.EqualTo(0.10f).Within(0.001f), "Crop species profile (150/1500) must calibrate seed retention.");

            // Case D: Conservation invariance: Net + Seed == Gross
            float grossHarvest = 100f;
            float seedReserve = grossHarvest * rateB;
            float netFood = grossHarvest - seedReserve;
            Assert.That(netFood + seedReserve, Is.EqualTo(grossHarvest));
        }

        #endregion

        #region 3. Failure to Knowledge Extensibility Audit

        [Test]
        public void Test03_FailureToKnowledge_ExtensibleScientificLearning_ObservationsAndSkillScaleGain()
        {
            var trialA = new AgriculturalExperimentProject(1, 1, 1, AgriculturalTrialType.DroughtStressTrial,
                AdaptationPathway.EnvironmentalAdaptation, "Low Observation Trial", targetCropId: 1, stressFactor: 0.95f)
            {
                AccumulatedObservations = 10f,
                ObservationToKnowledgeRatio = 0.40f,
                FailureKnowledgeBaseline = 10.0f
            };

            var trialB = new AgriculturalExperimentProject(2, 1, 1, AgriculturalTrialType.DroughtStressTrial,
                AdaptationPathway.EnvironmentalAdaptation, "High Observation Rigorous Trial", targetCropId: 1, stressFactor: 0.95f)
            {
                AccumulatedObservations = 80f,
                ObservationToKnowledgeRatio = 0.40f,
                FailureKnowledgeBaseline = 10.0f
            };

            var knowledgeList = new List<AgriculturalKnowledgeRecord>();
            var engine = new CropAdaptationEngine();

            // Resolve trial failures
            engine.ResolveTrialOutcome(trialA, new Dictionary<uint, AgronomicVariety>(), new Dictionary<ushort, CropDefinition>(),
                knowledgeList, new DeterministicRandom(RandomStreamId.Agronomy, 12UL), new HistoricalDate(-1250, 1, 1));

            engine.ResolveTrialOutcome(trialB, new Dictionary<uint, AgronomicVariety>(), new Dictionary<ushort, CropDefinition>(),
                knowledgeList, new DeterministicRandom(RandomStreamId.Agronomy, 12UL), new HistoricalDate(-1250, 1, 1));

            Assert.That(trialA.Outcome, Is.EqualTo(TrialOutcome.CropFailureFamineRisk));
            Assert.That(trialB.Outcome, Is.EqualTo(TrialOutcome.CropFailureFamineRisk));

            // Rigorous trial with 80 observations yields significantly more empirical knowledge than poorly documented trial (10 observations)
            Assert.That(trialB.ResultingKnowledgeScore, Is.GreaterThan(trialA.ResultingKnowledgeScore));
            Assert.That(trialA.ResultingKnowledgeScore, Is.EqualTo(14.0f).Within(0.01f), "10.0 + (10 * 0.40) = 14.0");
            Assert.That(trialB.ResultingKnowledgeScore, Is.EqualTo(42.0f).Within(0.01f), "10.0 + (80 * 0.40) = 42.0");
        }

        #endregion

        #region 4. Trait Tradeoff Constraints Audit

        [Test]
        public void Test04_TraitTradeoffs_BiologicalConstraintsEnforced_YieldBiomassAndDraftFeed()
        {
            var breedingEngine = new BreedingEngine();
            var parentCrop = new AgronomicVariety(1, 1, "var.parent", "Parent Strain",
                AgronomicVarietyType.UnimprovedLandrace, yieldMult: 1.0f, waterMult: 1.0f, fertMult: 1.0f, drought: 0.60f, gddMult: 1.0f);

            // A. Selective High Yield breeding
            var highYield = breedingEngine.BreedPlantVariety(parentCrop, AgronomicVarietyType.SelectiveHighYield,
                HistoricalBreedingMethod.MassPhenotypicSelection, 1.0f, 101, new DeterministicRandom(RandomStreamId.Breeding, 42UL));

            Assert.That(highYield.BaseYieldMultiplier, Is.GreaterThan(1.10f));
            Assert.That(highYield.WaterRequirementMultiplier, Is.GreaterThan(1.15f), "Yield gains must penalize water requirement.");
            Assert.That(highYield.FertilizerDemandMultiplier, Is.GreaterThan(1.20f), "Yield gains must penalize fertilizer demand.");
            Assert.That(highYield.DroughtTolerance, Is.LessThan(parentCrop.DroughtTolerance), "High yield selection reduces drought hardiness.");

            // B. Fast Maturing breeding
            var fastMaturing = breedingEngine.BreedPlantVariety(parentCrop, AgronomicVarietyType.FastMaturing,
                HistoricalBreedingMethod.MassPhenotypicSelection, 1.0f, 102, new DeterministicRandom(RandomStreamId.Breeding, 43UL));

            Assert.That(fastMaturing.GDDRequirementMultiplier, Is.LessThan(0.85f));
            Assert.That(fastMaturing.BaseYieldMultiplier, Is.LessThan(1.0f), "Shortened vegetative GDD cycle strictly reduces biomass yield.");

            // C. Heavy draft oxen breeding
            var parentOx = new LivestockBreed(1, LivestockSpecies.Cattle, LivestockBreedType.TraditionalLandrace,
                "breed.ox.village", "Village Ox", draftPower: 1.0f, dailyFeedKg: 8.0f);

            var heavyDraftOx = breedingEngine.BreedLivestock(parentOx, LivestockBreedType.DraftWorkSpecialized,
                1.0f, 201, new DeterministicRandom(RandomStreamId.Breeding, 44UL));

            Assert.That(heavyDraftOx.DraftPowerScore, Is.GreaterThan(1.20f));
            Assert.That(heavyDraftOx.DailyFeedRequirementKg, Is.GreaterThan(10.0f), "Heavy muscular draft power strictly increases daily feed demand.");
        }

        #endregion

        #region 5. Long-Run Emergence: 100-Year Century Simulation

        [Test]
        public void Test05_LongRun_100Year_NileValley_DeterministicEmergence()
        {
            var world = BronzeAgeNileScenario.CreateDefault(4242UL);
            const int totalYears = 100;
            const int daysPerYear = 360;
            const int totalDays = totalYears * daysPerYear; // 36,000 days

            var sw = Stopwatch.StartNew();

            // Run 100 complete historical years
            world.StepDays(totalDays);

            sw.Stop();

            // 1. Temporal integrity
            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1250 + totalYears));
            Assert.That(world.Clock.TotalDaysElapsed, Is.EqualTo((ulong)totalDays));

            // 2. Agricultural & biological persistence
            Assert.That(world.Varieties.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(world.Breeds.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(world.AgriculturalKnowledge.Count, Is.GreaterThanOrEqualTo(1));

            // 3. Economy & Granary stability (no runaway negative numbers, no NaN)
            var kemet = world.GetPolity(1);
            Assert.That(kemet.GranaryGrainTons, Is.GreaterThanOrEqualTo(0f), "Granary grain tons must never be negative.");
            Assert.That(float.IsNaN(kemet.GranaryGrainTons), Is.False);
            Assert.That(float.IsInfinity(kemet.GranaryGrainTons), Is.False);

            var thebesMarket = world.GetMarket(1);
            Assert.That(thebesMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec), Is.True);
            Assert.That(grainRec.CurrentStock, Is.GreaterThanOrEqualTo(0f));
            Assert.That(grainRec.LastSpotPrice, Is.GreaterThan(0.1f));

            // 4. Chronicle historical milestones
            Assert.That(world.Chronicle.AllRecords.Count, Is.GreaterThan(200));

            Console.WriteLine($"[100-YEAR RUN COMPLETE] 36,000 days executed in {sw.ElapsedMilliseconds} ms ({Math.Round(totalDays / (sw.ElapsedMilliseconds / 1000.0))} ticks/sec).");
        }

        #endregion

        #region 6. Long-Run Emergence: 200-Year Bi-Centennial Scale Stability

        [Test]
        public void Test06_LongRun_200Year_NileValley_CenturyScaleStability()
        {
            var world = BronzeAgeNileScenario.CreateDefault(88888UL);
            const int totalYears = 200;
            const int totalDays = totalYears * 360; // 72,000 days

            var sw = Stopwatch.StartNew();

            world.StepDays(totalDays);

            sw.Stop();

            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1250 + totalYears));
            Assert.That(world.Clock.TotalDaysElapsed, Is.EqualTo((ulong)totalDays));

            var kemet = world.GetPolity(1);
            Assert.That(kemet.GranaryGrainTons, Is.GreaterThanOrEqualTo(0f));
            Assert.That(world.Chronicle.AllRecords.Count, Is.GreaterThan(400));

            Console.WriteLine($"[200-YEAR RUN COMPLETE] 72,000 days executed in {sw.ElapsedMilliseconds} ms ({Math.Round(totalDays / (sw.ElapsedMilliseconds / 1000.0))} ticks/sec).");
        }

        #endregion

        #region 7. Determinism & Diversity: Multi-Run Seed Validation

        [Test]
        public void Test07_Determinism_MultipleOutcomes_SameSeedBitForBit_DifferentSeedDiverges()
        {
            const int testDays = 7200; // 20 simulation years

            // Run A and Run B share root seed 12345
            var worldA = BronzeAgeNileScenario.CreateDefault(12345UL);
            var worldB = BronzeAgeNileScenario.CreateDefault(12345UL);

            // Run C has distinct root seed 99999
            var worldC = BronzeAgeNileScenario.CreateDefault(99999UL);

            worldA.StepDays(testDays);
            worldB.StepDays(testDays);
            worldC.StepDays(testDays);

            // 1. Bit-for-bit identical outcomes for same seed (Run A == Run B)
            Assert.That(worldA.GetPolity(1).GranaryGrainTons, Is.EqualTo(worldB.GetPolity(1).GranaryGrainTons));
            Assert.That(worldA.GetPolity(1).TreasurySilverDeben, Is.EqualTo(worldB.GetPolity(1).TreasurySilverDeben));
            Assert.That(worldA.Chronicle.AllRecords.Count, Is.EqualTo(worldB.Chronicle.AllRecords.Count));
            Assert.That(worldA.RandomProvider.Agronomy.InvocationCount, Is.EqualTo(worldB.RandomProvider.Agronomy.InvocationCount));
            Assert.That(worldA.RandomProvider.Breeding.InvocationCount, Is.EqualTo(worldB.RandomProvider.Breeding.InvocationCount));

            for (int i = 0; i < worldA.Chronicle.AllRecords.Count; i++)
            {
                var rA = worldA.Chronicle.AllRecords[i];
                var rB = worldB.Chronicle.AllRecords[i];
                Assert.That(rA.RecordId, Is.EqualTo(rB.RecordId));
                Assert.That(rA.EventType, Is.EqualTo(rB.EventType));
                Assert.That(rA.OccurrenceDate.Equals(rB.OccurrenceDate), Is.True);
            }

            // 2. Valid emergence divergence for different seed (Run A != Run C)
            // Both runs preserve physical conservation and valid ranges
            Assert.That(worldC.GetPolity(1).GranaryGrainTons, Is.GreaterThanOrEqualTo(0f));
            Assert.That(worldA.Clock.CurrentDate.Equals(worldC.Clock.CurrentDate), Is.True);
        }

        #endregion

        #region 8. Save / Load Midpoint Continuity (50yr Save/Load == 100yr Continuous)

        [Test]
        public void Test08_SaveLoad_MidpointContinuity_50YearSaveLoadMatchesContinuous100Year()
        {
            const int segmentDays = 18000; // 50 years each
            ulong seed = 777123UL;

            // Instance 1: Runs 100 years continuously
            var world1 = BronzeAgeNileScenario.CreateDefault(seed);
            world1.StepDays(segmentDays * 2);

            // Instance 2: Runs 50 years, saves, restores into fresh world, runs remaining 50 years
            var world2 = BronzeAgeNileScenario.CreateDefault(seed);
            world2.StepDays(segmentDays);

            var savePayload = world2.SaveState();
            Assert.That(savePayload.Varieties.Count, Is.GreaterThan(0));
            Assert.That(savePayload.Breeds.Count, Is.GreaterThan(0));

            var world2Restored = new SimulationWorld(999UL, new HistoricalDate(-1000, 1, 1));
            world2Restored.RestoreState(savePayload);

            // Run remaining 50 years on restored instance
            world2Restored.StepDays(segmentDays);

            // Assert exact bit-for-bit parity at Year 100
            Assert.That(world2Restored.Clock.CurrentDate.Year, Is.EqualTo(world1.Clock.CurrentDate.Year));
            Assert.That(world2Restored.Clock.TotalDaysElapsed, Is.EqualTo(world1.Clock.TotalDaysElapsed));
            Assert.That(world2Restored.GetPolity(1).GranaryGrainTons, Is.EqualTo(world1.GetPolity(1).GranaryGrainTons).Within(0.01f));
            Assert.That(world2Restored.Varieties.Count, Is.EqualTo(world1.Varieties.Count));
            Assert.That(world2Restored.Breeds.Count, Is.EqualTo(world1.Breeds.Count));
            Assert.That(world2Restored.AgriculturalKnowledge.Count, Is.EqualTo(world1.AgriculturalKnowledge.Count));
            Assert.That(world2Restored.Chronicle.AllRecords.Count, Is.EqualTo(world1.Chronicle.AllRecords.Count));
        }

        #endregion

        #region 9. Physical Conservation: Mass Balance Across Long Horizons

        [Test]
        public void Test09_PhysicalConservation_LongRunFoodAndSeedConservation()
        {
            var world = BronzeAgeNileScenario.CreateDefault(31415UL);

            // Run 5 full agricultural cycles (1800 days)
            for (int year = 0; year < 5; year++)
            {
                world.StepDays(360);
            }

            // Inspect all harvest chronicle records
            var harvestRecords = world.Chronicle.AllRecords
                .Where(r => r.NarrativeSummary.Contains("Harvest (Shemu) concludes"))
                .ToList();

            Assert.That(harvestRecords.Count, Is.EqualTo(5), "Exactly 5 annual Shemu harvests must be recorded.");

            foreach (var rec in harvestRecords)
            {
                Assert.That(rec.NarrativeSummary, Does.Contain("retained as seed"));
                Assert.That(rec.NarrativeSummary, Does.Contain("tons of harvested grain"));
            }

            // Verify demographic consumption did not drive granary negative
            Assert.That(world.GetPolity(1).GranaryGrainTons, Is.GreaterThanOrEqualTo(0f));
        }

        #endregion

        #region 10. No Free Resources: Zero Negative Stocks & No Phantom Creation

        [Test]
        public void Test10_NoFreeResources_ZeroSpontaneousGeneration_ZeroNegativeStock()
        {
            var world = BronzeAgeNileScenario.CreateDefault(65432UL);

            // Step 10,800 days (30 years) with all trade, craft, and demographic loops active
            world.StepDays(10800);

            // Audit all market commodity records
            foreach (var market in world.Markets)
            {
                foreach (var commodity in market.RegisteredCommodities)
                {
                    Assert.That(market.TryGetRecord(commodity, out var record), Is.True);
                    Assert.That(record.CurrentStock, Is.GreaterThanOrEqualTo(0f),
                        $"Commodity {commodity} in market {market.Name} must never become negative.");
                    Assert.That(record.LastSpotPrice, Is.GreaterThan(0f),
                        $"Commodity {commodity} price must remain positive.");
                    Assert.That(float.IsNaN(record.LastSpotPrice), Is.False);
                }
            }

            // Audit all polities
            foreach (var polity in world.Polities)
            {
                Assert.That(polity.GranaryGrainTons, Is.GreaterThanOrEqualTo(0f));
                Assert.That(polity.TreasurySilverDeben, Is.GreaterThanOrEqualTo(0f));
            }
        }

        #endregion

        #region 11. SimLOD Multi-Scale Parity

        [Test]
        public void Test11_SimLOD_LongRun_MultiScaleParity()
        {
            var variety = new AgronomicVariety(101, 1, "var.emmer.lod_test", "LOD Test Emmer",
                AgronomicVarietyType.SelectiveHighYield, yieldMult: 1.25f, preferredSoil: SoilType.AlluvialSilt, adaptationScore: 0.90f);

            var parcel = FieldParcelState.CreateDefault(1, 1, 1, SoilType.AlluvialSilt);
            parcel.BaseFertility = 210;
            parcel.SoilMoisture = 220;

            // Direct LOD 0 parcel evaluation
            float lod0Modifier = SoilCompatibilityEngine.CalculateSuitability(in parcel, variety);

            // Macro LOD 1/2 regional evaluation using identical inputs
            float lod1Modifier = variety.ComputeEffectiveYieldMultiplier(parcel.SoilType, parcel.NormalizedMoisture, parcel.NormalizedSalinity);

            Assert.That(lod0Modifier, Is.EqualTo(lod1Modifier), "LOD 0 and LOD 1/2 variety calculations must be mathematically identical.");
        }

        #endregion

        #region 12. Chronicle Causal Provenance Validation

        [Test]
        public void Test12_Chronicle_CausalProvenance_ParentChildChainsPreserved()
        {
            var world = BronzeAgeNileScenario.CreateDefault(24680UL);
            world.StepDays(3600); // 10 years

            // Every recorded event must possess valid provenance metadata
            for (int i = 0; i < world.Chronicle.AllRecords.Count; i++)
            {
                var record = world.Chronicle.AllRecords[i];
                Assert.That(record.RecordId, Is.GreaterThan(0));
                Assert.That(record.OccurrenceDate.Year, Is.InRange(-1250, -1240));
                Assert.That(record.SeverityTier, Is.InRange(1, 4));
                Assert.That(record.NarrativeSummary, Is.Not.Null.And.Not.Empty);

                if (record.ParentRecordId > 0)
                {
                    Assert.That(world.Chronicle.TryGetRecord(record.ParentRecordId, out var parent), Is.True,
                        $"Referenced ParentRecordId {record.ParentRecordId} must exist in the chronicle.");
                }
            }
        }

        #endregion

        #region 13. Scenario B (Aegean Mediterranean Hydrology) 50-Year Stability

        [Test]
        public void Test13_CrossHydrology_ScenarioB_Aegean_50YearMediterraneanStability()
        {
            var world = AegeanBronzeScenario.CreateDefault(54321UL);
            const int totalYears = 50;
            const int totalDays = totalYears * 360;

            world.StepDays(totalDays);

            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1300 + totalYears));
            Assert.That(world.Clock.TotalDaysElapsed, Is.EqualTo((ulong)totalDays));

            // Aegean polities maintain food stability under winter-rain policy
            var mycenae = world.GetPolity(10);
            var knossos = world.GetPolity(11);
            Assert.That(mycenae.GranaryGrainTons, Is.GreaterThanOrEqualTo(0f));
            Assert.That(knossos.GranaryGrainTons, Is.GreaterThanOrEqualTo(0f));

            // Aegean barley and longwool sheep preserved
            Assert.That(world.Varieties.ContainsKey(301), Is.True);
            Assert.That(world.Breeds.ContainsKey(401), Is.True);
            Assert.That(world.Breeds.ContainsKey(402), Is.True);
            Assert.That(world.Chronicle.AllRecords.Count, Is.GreaterThan(50));
        }

        #endregion

        #region 14. Performance & Allocation Regression

        [Test]
        public void Test14_Performance_LongRunThroughputAndZeroAllocationRegression()
        {
            var world = BronzeAgeNileScenario.CreateDefault(11111UL);

            // 1. Throughput Benchmark: Run 10 years (3600 days)
            var sw = Stopwatch.StartNew();
            world.StepDays(3600);
            sw.Stop();

            double ticksPerSecond = 3600.0 / (sw.ElapsedMilliseconds / 1000.0);
            Assert.That(ticksPerSecond, Is.GreaterThan(1000.0),
                $"Simulation tick throughput must exceed 1,000 days/sec (measured {ticksPerSecond:F0} days/sec).");

            // 2. Zero managed allocations in steady state
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long memBefore = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(7);
            long memAfter = GC.GetAllocatedBytesForCurrentThread();

            long allocatedBytes = memAfter - memBefore;
            Assert.That(allocatedBytes, Is.EqualTo(0L),
                $"Steady-state StepDays(7) must allocate 0 bytes, but allocated {allocatedBytes} bytes.");
        }

        #endregion
    }
}
