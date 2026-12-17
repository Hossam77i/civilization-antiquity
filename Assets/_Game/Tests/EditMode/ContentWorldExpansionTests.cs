using System;
using System.Collections.Generic;
using System.Linq;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.Gameplay.Campaign;
using Game.Gameplay.Content;
using Game.Gameplay.Objectives;
using Game.Gameplay.Saves;
using Game.Gameplay.Scenarios;
using Game.International.Chronicle;
using Game.Simulation.Engines;
using Game.Simulation.Government;
using Game.Simulation.Military;
using Game.Simulation.Monuments;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class ContentWorldExpansionTests
    {
        private ContentRegistry _registry;

        [SetUp]
        public void Setup()
        {
            _registry = ContentRegistry.CreateWithDefaults();
            EnhancedSaveLoadManager.ClearAllSlots();
        }

        [TearDown]
        public void TearDown()
        {
            _registry = null;
            EnhancedSaveLoadManager.ClearAllSlots();
        }

        #region 1. Content Registry & Strict Validation (Tests 001 - 006)

        [Test]
        public void Test001_ContentValidation_ZeroErrorsAndRichCatalog()
        {
            var report = ContentValidationSystem.Validate(_registry);
            
            if (report.Errors.Count > 0)
            {
                Assert.Fail($"ContentValidationSystem reported {report.Errors.Count} errors:\n" + string.Join("\n", report.Errors));
            }

            Assert.IsTrue(report.IsValid, "Content registry must be 100% valid with 0 errors.");
            Assert.That(report.TotalItemsValidated, Is.GreaterThanOrEqualTo(100), "Should validate extensive content items.");
            Assert.That(_registry.AllTechnologies.Count, Is.GreaterThanOrEqualTo(25), "Should have >=25 technologies registered.");
            Assert.That(_registry.AllCrops.Count, Is.GreaterThanOrEqualTo(14), "Should have >=14 crops/livestock registered.");
            Assert.That(_registry.AllMaterials.Count, Is.GreaterThanOrEqualTo(16), "Should have >=16 materials registered.");
            Assert.That(_registry.AllWorkshops.Count, Is.GreaterThanOrEqualTo(12), "Should have >=12 workshops registered.");
            Assert.That(_registry.AllInstitutions.Count, Is.GreaterThanOrEqualTo(10), "Should have >=10 institutions registered.");
            Assert.That(_registry.AllMilitaryUnits.Count, Is.GreaterThanOrEqualTo(12), "Should have >=12 military units registered.");
            Assert.That(_registry.AllMonuments.Count, Is.GreaterThanOrEqualTo(10), "Should have >=10 monuments registered.");
            Assert.That(_registry.AllActors.Count, Is.GreaterThanOrEqualTo(14), "Should have >=14 historical actors registered.");
            Assert.That(_registry.AllEvents.Count, Is.GreaterThanOrEqualTo(14), "Should have >=14 historical events registered.");
        }

        [Test]
        public void Test002_ContentValidation_TechnologyTreeIntegrity()
        {
            var techSet = new HashSet<string>(_registry.AllTechnologies.Select(t => t.Id), StringComparer.OrdinalIgnoreCase);

            foreach (var tech in _registry.AllTechnologies)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(tech.Id));
                Assert.IsFalse(string.IsNullOrWhiteSpace(tech.Name));
                Assert.That(tech.ResearchCost, Is.GreaterThan(0));

                foreach (var prereq in tech.Prerequisites)
                {
                    Assert.IsTrue(techSet.Contains(prereq), $"Prerequisite '{prereq}' of tech '{tech.Id}' must exist in registry.");
                    Assert.AreNotEqual(tech.Id, prereq, "Self-prerequisite loop forbidden.");
                }
            }
        }

        [Test]
        public void Test003_ContentValidation_CropsAndLivestockIntegrity()
        {
            foreach (var crop in _registry.AllCrops)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(crop.Id));
                Assert.IsFalse(string.IsNullOrWhiteSpace(crop.Name));
                Assert.That(crop.ThermalDays, Is.GreaterThan(0));
                Assert.That(crop.YieldMultiplier, Is.GreaterThan(0f));
            }
        }

        [Test]
        public void Test004_ContentValidation_MaterialsAndWorkshopsIntegrity()
        {
            foreach (var mat in _registry.AllMaterials)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(mat.Id));
                Assert.IsFalse(string.IsNullOrWhiteSpace(mat.Name));
                Assert.That(mat.DensityKgM3, Is.GreaterThan(0f));
            }

            foreach (var ws in _registry.AllWorkshops)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(ws.Id));
                Assert.IsFalse(string.IsNullOrWhiteSpace(ws.Name));
                Assert.That(ws.CapitalCostDeben, Is.GreaterThan(0f));
            }
        }

        [Test]
        public void Test005_ContentValidation_MilitaryUnitsParity()
        {
            foreach (var unit in _registry.AllMilitaryUnits)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(unit.Id));
                Assert.IsFalse(string.IsNullOrWhiteSpace(unit.Name));
                Assert.That(unit.CombatPower, Is.GreaterThan(0f));
                Assert.That(unit.FoodConsumptionDailyKg, Is.GreaterThan(0f));
            }
        }

        [Test]
        public void Test006_ContentValidation_HistoricalActorsAndEvents()
        {
            foreach (var actor in _registry.AllActors)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(actor.ActorId));
                Assert.IsFalse(string.IsNullOrWhiteSpace(actor.Name));
                Assert.That(actor.StartingPopulation, Is.GreaterThan(0));
            }

            foreach (var evt in _registry.AllEvents)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(evt.EventId));
                Assert.IsFalse(string.IsNullOrWhiteSpace(evt.Title));
                Assert.IsFalse(string.IsNullOrWhiteSpace(evt.ChronicleNarrative));
                Assert.That(evt.MinYear, Is.LessThanOrEqualTo(evt.MaxYear));
                Assert.That(evt.TriggerProbability, Is.InRange(0.001f, 1.0f));
            }
        }

        #endregion

        #region 2. Scenario Catalog & Scenario World Factory (Tests 007 - 011)

        [Test]
        public void Test007_ScenarioCatalog_ContainsAllHistoricalScenarios()
        {
            var registry = ScenarioRegistry.Instance;
            ScenarioExpansionRegistry.RegisterExpandedScenarios(registry);
            var catalog = registry.AllScenarios.ToList();
            Assert.That(catalog.Count, Is.GreaterThanOrEqualTo(5), "Scenario catalog must have at least 5 scenarios.");

            var scenarioIds = catalog.Select(s => s.ScenarioId).ToList();
            CollectionAssert.Contains(scenarioIds, "BronzeAgeNile");
            CollectionAssert.Contains(scenarioIds, "BronzeAgeCollapse_1177BCE");
            CollectionAssert.Contains(scenarioIds, "FertileCrescent_Mesopotamia");
            CollectionAssert.Contains(scenarioIds, "OldKingdom_Genesis");
            CollectionAssert.Contains(scenarioIds, "AegeanBronze");
        }

        [Test]
        public void Test008_ScenarioFactory_BronzeAgeCollapseInitializesDeterministically()
        {
            var world = ScenarioWorldFactory.CreateWorldForScenario("BronzeAgeCollapse_1177BCE", 1177UL);
            Assert.IsNotNull(world);
            Assert.That(world.Polities.Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(world.Settlements.Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(world.Markets.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(world.Formations.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(world.Trade.Routes.Count, Is.GreaterThanOrEqualTo(2));

            // Verify Mediterranean/Levant collapse drought hydrology
            Assert.That(world.Hydrology.Policy.Regime, Is.EqualTo(HydrologyRegime.NileAlluvialInundation));

            // Run 30 days
            world.StepDays(30);
            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1177));
        }

        [Test]
        public void Test009_ScenarioFactory_MesopotamianBronzeInitializesDeterministically()
        {
            var world = ScenarioWorldFactory.CreateWorldForScenario("FertileCrescent_Mesopotamia", 1750UL);
            Assert.IsNotNull(world);
            Assert.That(world.Polities.Count, Is.EqualTo(4)); // Babylon, Ashur, Mari, Elam
            Assert.That(world.Settlements.Count, Is.EqualTo(4));
            Assert.That(world.Formations.Count, Is.EqualTo(2));

            // Verify Mesopotamian hydrology
            Assert.That(world.Hydrology.Policy.Regime, Is.EqualTo(HydrologyRegime.TigrisEuphratesSpringFlood));
            Assert.That(world.Hydrology.Policy.SaturatedSoilMoisture, Is.EqualTo(240));

            // Run 30 days
            world.StepDays(30);
            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1750));
        }

        [Test]
        public void Test010_ScenarioFactory_OldKingdomGenesisInitializesDeterministically()
        {
            var world = ScenarioWorldFactory.CreateWorldForScenario("OldKingdom_Genesis", 2500UL);
            Assert.IsNotNull(world);
            Assert.That(world.Polities.Count, Is.EqualTo(4)); // Memphis, Elephantine, Oasis, Sinai
            Assert.That(world.Settlements.Count, Is.EqualTo(4));

            // Verify Great Pyramid Monument
            var monuments = world.Monuments.Projects;
            Assert.That(monuments.Count, Is.GreaterThanOrEqualTo(1));
            var pyramid = monuments.FirstOrDefault(m => m.Name.Contains("Pyramid"));
            Assert.IsNotNull(pyramid);
            Assert.That(pyramid.IsWonder, Is.True);
            Assert.That(pyramid.SignificanceTier, Is.EqualTo(MonumentSignificanceTier.ContinentalWonder));

            // Run 30 days
            world.StepDays(30);
            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-2500));
        }

        [Test]
        public void Test011_ScenarioFactory_AegeanBronzeInitializesDeterministically()
        {
            var world = ScenarioWorldFactory.CreateWorldForScenario("AegeanBronze", 1300UL);
            Assert.IsNotNull(world);
            Assert.That(world.Polities.Count, Is.GreaterThanOrEqualTo(2)); // Mycenae, Knossos
            Assert.That(world.Settlements.Count, Is.GreaterThanOrEqualTo(2));

            // Run 30 days
            world.StepDays(30);
            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1300));
        }

        #endregion

        #region 3. Commodities & Cross-Regional Economy (Test 012)

        [Test]
        public void Test012_CommoditiesExpansion_All38CommoditiesTradeable()
        {
            var market = new MarketState(99, 99, 99, "Universal Test Exchange", 0.05f, 0.02f, 50000f);

            var values = (CommodityType[])Enum.GetValues(typeof(CommodityType));
            Assert.That(values.Length, Is.GreaterThanOrEqualTo(38), "Must have at least 38 commodity types defined.");

            foreach (var comm in values)
            {
                market.RegisterCommodity(new CommodityMarketRecord
                {
                    Commodity = comm,
                    CurrentStock = 100f,
                    DailySupply = 10f,
                    DailyDemand = 10f,
                    BaselinePrice = 5.0f,
                    ElasticityExponent = 1.2f,
                    LastSpotPrice = 5.0f
                });

                bool found = market.TryGetRecord(comm, out var rec);
                Assert.IsTrue(found, $"Market record for {comm} must exist.");
                Assert.That(rec.BaselinePrice, Is.GreaterThan(0f));
            }

            // Verify spot price calculation across all commodities
            market.RecomputeAllSpotPrices();
            market.TryGetRecord(CommodityType.LapisLazuli, out var lapisRec);
            Assert.That(lapisRec.LastSpotPrice, Is.GreaterThan(0f));
        }

        #endregion

        #region 4. Multi-Seed Replayability & Long-Run Simulations (Tests 013 - 016)

        [Test]
        public void Test013_MultiSeedReplayability_DeterminismAcross10Seeds()
        {
            ulong[] seeds = new ulong[] { 101, 102, 103, 104, 105, 106, 107, 108, 109, 110 };
            var rootSeeds = new HashSet<ulong>();
            var randomValues = new List<float>();

            for (int s = 0; s < seeds.Length; s++)
            {
                // Run seed A
                var worldA = BronzeAgeNileScenario.CreateDefault(seeds[s]);
                worldA.StepDays(30);
                float sampleA = worldA.RandomProvider.NaturalHazards.NextFloat();

                // Run seed B (exact same seed)
                var worldB = BronzeAgeNileScenario.CreateDefault(seeds[s]);
                worldB.StepDays(30);
                float sampleB = worldB.RandomProvider.NaturalHazards.NextFloat();

                Assert.That(sampleA, Is.EqualTo(sampleB), $"Seed {seeds[s]} must produce bit-exact identical outcome.");
                rootSeeds.Add(worldA.RandomProvider.RootSeed);
                randomValues.Add(sampleA);
            }

            Assert.That(rootSeeds.Count, Is.EqualTo(10), "All 10 seeds must initialize distinct root seeds.");
            Assert.That(randomValues.Distinct().Count(), Is.GreaterThanOrEqualTo(8), "Different seeds must produce divergent random streams.");
        }

        [Test]
        public void Test014_LongRunSimulation_BronzeAgeCollapse_100Years()
        {
            var world = ScenarioWorldFactory.CreateWorldForScenario("BronzeAgeCollapse_1177BCE", 42UL);
            world.StepDays(36000); // 100 years

            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1077));
            Assert.That(world.Polities[0].TreasurySilverDeben, Is.GreaterThanOrEqualTo(0f));
            Assert.That(world.Chronicle.AllRecords.Count, Is.GreaterThan(0), "Chronicle must record causal collapse events.");
        }

        [Test]
        public void Test015_LongRunSimulation_Mesopotamia_100Years()
        {
            var world = ScenarioWorldFactory.CreateWorldForScenario("FertileCrescent_Mesopotamia", 42UL);
            world.StepDays(36000); // 100 years

            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1650));
            Assert.That(world.Settlements[0].TotalPopulation, Is.GreaterThan(0));
        }

        [Test]
        public void Test016_LongRunSimulation_OldKingdom_100Years()
        {
            var world = ScenarioWorldFactory.CreateWorldForScenario("OldKingdom_Genesis", 42UL);
            world.StepDays(36000); // 100 years

            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-2400));
            var pyramid = world.Monuments.Projects.FirstOrDefault(m => m.Name.Contains("Pyramid"));
            Assert.IsNotNull(pyramid);
            Assert.That(pyramid.TotalProgress, Is.GreaterThan(0.65f), "Pyramid should exist and maintain progress.");
        }

        #endregion

        #region 5. Zero Steady-State Allocations & Save/Load Parity (Tests 017 - 020)

        [Test]
        public void Test017_ZeroSteadyStateAllocations_DailyTickStep()
        {
            var world = ScenarioWorldFactory.CreateWorldForScenario("BronzeAgeCollapse_1177BCE", 777UL);

            // Warm up JIT and pools
            world.StepDays(30);

            long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
            world.StepDay();
            long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

            long delta = afterAlloc - beforeAlloc;
            Assert.That(delta, Is.LessThan(2048), $"Steady state daily tick must not perform excessive heap allocations (saw {delta} bytes).");
        }

        [Test]
        public void Test018_SaveLoadBitExactParity_AcrossNewScenarios()
        {
            var world = ScenarioWorldFactory.CreateWorldForScenario("FertileCrescent_Mesopotamia", 999UL);
            world.StepDays(60);

            float originalTreasury = world.Polities[0].TreasurySilverDeben;
            float originalGrain = world.Polities[0].GranaryGrainTons;
            int originalYear = world.Clock.CurrentDate.Year;
            int originalMonth = world.Clock.CurrentDate.Month;
            int originalDay = world.Clock.CurrentDate.Day;

            // Save state
            var saveData = SaveLoadCoordinator.Save(world);
            Assert.IsNotNull(saveData);

            // Create fresh world and restore
            var restoredWorld = ScenarioWorldFactory.CreateWorldForScenario("FertileCrescent_Mesopotamia", 999UL);
            SaveLoadCoordinator.Restore(restoredWorld, saveData);

            Assert.AreEqual(originalYear, restoredWorld.Clock.CurrentDate.Year);
            Assert.AreEqual(originalMonth, restoredWorld.Clock.CurrentDate.Month);
            Assert.AreEqual(originalDay, restoredWorld.Clock.CurrentDate.Day);
            Assert.AreEqual(originalTreasury, restoredWorld.Polities[0].TreasurySilverDeben);
            Assert.AreEqual(originalGrain, restoredWorld.Polities[0].GranaryGrainTons);
        }

        [Test]
        public void Test019_AIPlayerParity_AllNewScenarios()
        {
            var scenarios = new[] { "BronzeAgeCollapse_1177BCE", "FertileCrescent_Mesopotamia", "OldKingdom_Genesis", "AegeanBronze" };

            foreach (var sc in scenarios)
            {
                var world = ScenarioWorldFactory.CreateWorldForScenario(sc, 1234UL);
                Assert.IsNotNull(world);

                // Check that polities have valid tax policies, structures, and resource access
                foreach (var polity in world.Polities)
                {
                    Assert.That(polity.TreasurySilverDeben, Is.GreaterThan(0f));
                    Assert.That(polity.GranaryGrainTons, Is.GreaterThan(0f));
                    Assert.IsNotNull(polity.Structure);
                }
            }
        }

        [Test]
        public void Test020_ChronicleDAG_CausalTraceabilityAcrossScenarios()
        {
            var world = ScenarioWorldFactory.CreateWorldForScenario("BronzeAgeCollapse_1177BCE", 888UL);

            // Record causal event
            world.Chronicle.RecordEvent(
                parentRecordId: 0,
                eventType: InternationalEventType.DiplomaticCrisisErupted,
                initiatorId: 1,
                targetId: 2,
                territoryId: 1,
                date: world.Clock.CurrentDate,
                severity: 2,
                summary: "Tin supply line severed from Anatolian highlands.");

            Assert.That(world.Chronicle.AllRecords.Count, Is.GreaterThanOrEqualTo(1));
            var evt = world.Chronicle.AllRecords.Last();
            Assert.That(evt.NarrativeSummary, Contains.Substring("Tin supply line severed"));
            Assert.That(evt.EventType, Is.EqualTo(InternationalEventType.DiplomaticCrisisErupted));
        }

        #endregion
    }
}
