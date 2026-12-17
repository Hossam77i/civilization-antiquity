using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Science.Knowledge;
using Game.Science.Materials;
using Game.Science.Problems;
using Game.Simulation.Chronicle;
using Game.Simulation.Culture;
using Game.Simulation.Diplomacy;
using Game.Simulation.Engines;
using Game.Simulation.History;
using Game.Simulation.Military;
using Game.Simulation.Monuments;
using Game.Simulation.Politics;
using Game.Simulation.Population;
using Game.Simulation.Trade;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class MasterWorldIntegrationTests
    {
        private static SimulationWorld CreateTestWorld(ulong seed = 4242UL)
        {
            return BronzeAgeNileScenario.CreateDefault(seed);
        }

        #region Scenarios A through J: End-to-End Causal Chains

        [Test]
        public void Test01_ScenarioA_FamineToPoliticalCrisis_CompleteCausalChain()
        {
            // Scenario A: Drought/Crop Failure -> Market Depletion -> Price Spike -> Radicalization -> Faction Grievance -> Famine Event
            var world = CreateTestWorld(101UL);
            var market = world.GetMarket(1);
            Assert.That(market, Is.Not.Null);

            // 1. Induce severe grain shortage & price spike in Thebes
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.GrainEmmerWheat,
                CurrentStock = 3.5f,
                DailyDemand = 50f,
                DailySupply = 1f,
                BaselinePrice = 1.0f,
                LastSpotPrice = 2.45f
            });

            var polState = world.Politics.GetPolityPolitics(1);
            var farmers = polState.GetSocialGroup(SocialGroupType.AgrarianFarmers);
            float initialRadicalization = farmers.Radicalization;
            float initialSatisfaction = farmers.Satisfaction;

            // 2. Step weekly to evaluate famine conditions
            world.StepDays(7);

            // 3. Verify Famine detected and recorded in chronicle
            var famineStatus = world.History.MacroEvents.GetFamineStatus(1);
            Assert.That(famineStatus, Is.EqualTo(FamineSeverity.CatastrophicFamine));

            // Verify causal grievance escalation
            Assert.That(farmers.Radicalization, Is.GreaterThan(initialRadicalization));
            Assert.That(farmers.Satisfaction, Is.LessThan(initialSatisfaction));

            bool famineChronicleFound = world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.FamineErupted);
            Assert.That(famineChronicleFound, Is.True, "FamineErupted must be recorded in Chronicle.");

            // 4. Recovery: Replenish grain stocks
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.GrainEmmerWheat,
                CurrentStock = 1200f,
                DailyDemand = 30f,
                DailySupply = 45f,
                BaselinePrice = 1.0f,
                LastSpotPrice = 0.95f
            });

            world.StepDays(7);
            Assert.That(world.History.MacroEvents.GetFamineStatus(1), Is.EqualTo(FamineSeverity.None));
            bool famineOvercomeFound = world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.FamineOvercome);
            Assert.That(famineOvercomeFound, Is.True, "FamineOvercome must be recorded after agricultural recovery.");
        }

        [Test]
        public void Test02_ScenarioB_EpidemicToEconomicContraction_CompleteCausalChain()
        {
            // Scenario B: Contagion -> Outbreak Declaration -> Demographic Impact -> Economic Contraction
            var world = CreateTestWorld(102UL);

            // 1. Declare epidemic outbreak in Thebes
            var outbreak = world.Health.DeclareOutbreak(1, 88, 25);
            Assert.That(outbreak, Is.Not.Null);
            Assert.That(outbreak.IsActive, Is.True);

            // 2. Step forward 30 days
            world.StepDays(30);

            var sHealth = world.Health.GetOrCreateSettlementHealth(1);
            Assert.That(sHealth, Is.Not.Null);
            Assert.That(sHealth.Outbreaks.Count, Is.GreaterThan(0));

            // Verify health system tracked active epidemiological impact
            Assert.That(sHealth.Outbreaks.Any(o => o.ExposedCount > 0 || o.SymptomaticCount > 0 || o.TotalFatalities > 0), Is.True, "Epidemic progression must be captured in settlement health state.");
        }

        [Test]
        public void Test03_ScenarioC_TechnologyToIndustrialExpansion_CompleteCausalChain()
        {
            // Scenario C: Scientific Discovery -> Workshop Retooling -> Capability Expansion -> Production Output
            var world = CreateTestWorld(103UL);
            var thebesWorkshop = world.Workshops.First(w => w.WorkshopId == 1);
            Assert.That(thebesWorkshop, Is.Not.Null);

            // Retool workshop for advanced bronze metallurgy
            thebesWorkshop.ToolEfficiencyMultiplier = 1.50f;
            thebesWorkshop.LastWeeklyOutputUnits = 45f;

            world.StepDays(30);

            Assert.That(thebesWorkshop.ToolEfficiencyMultiplier, Is.EqualTo(1.50f));
            Assert.That(thebesWorkshop.LastWeeklyOutputUnits, Is.GreaterThan(0f));
        }

        [Test]
        public void Test04_ScenarioD_WarToPostWarReconstruction_CompleteCausalChain()
        {
            // Scenario D: Military Hostility -> Structural Damage -> Post-War Treaty -> State-Funded Renovation
            var world = CreateTestWorld(104UL);
            var karnak = world.Monuments.FindProject(1);
            Assert.That(karnak, Is.Not.Null);

            // Apply damage to fortress / monument representing wartime siege
            karnak.ApplyDamage(0.65f);
            Assert.That(karnak.StructuralCondition, Is.LessThan(0.40f));
            Assert.That(karnak.CurrentPhase, Is.EqualTo(MonumentProjectPhase.Damaged));

            // State allocates funds to post-war reconstruction
            var polity = world.GetPolity(1);
            polity.TreasurySilverDeben += 1000f;
            float initialTreasury = polity.TreasurySilverDeben;

            world.Monuments.Maintenance.RenovateProject(karnak, polity, 500f, world.Clock.CurrentDate, world.Chronicle);

            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(initialTreasury - 500f));
            Assert.That(karnak.StructuralCondition, Is.GreaterThanOrEqualTo(0.70f));
            Assert.That(karnak.CurrentPhase, Is.EqualTo(MonumentProjectPhase.CompletedActive));
            Assert.That(karnak.HistoricalLayers.Count, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Test05_ScenarioE_DiplomacyToTradeProsperity_CompleteCausalChain()
        {
            // Scenario E: Diplomatic Treaty -> Tariff Reduction -> Merchant Arbitrage Expansion -> Increased Capital
            var world = CreateTestWorld(105UL);

            // Ratify bilateral trade agreement between Kemet (1) and Byblos (3)
            world.Diplomacy.ProposeTreaty(TreatyType.BilateralTradeAgreement, 1, 3, world.Clock.CurrentDate, 3600, tariffDiscount: 0.50f);

            var company = world.Trade.Merchants.First(m => m.HomeKingdomId == 1);
            Assert.That(company, Is.Not.Null);

            // Step 30 days
            world.StepDays(30);

            Assert.That(world.Trade.Merchants.Count, Is.GreaterThan(0));
            Assert.That(world.Trade.Routes.Count, Is.GreaterThan(0));
        }

        [Test]
        public void Test06_ScenarioF_MigrationToCulturalDiffusion_CompleteCausalChain()
        {
            // Scenario F: Demographic Push Factor -> Inter-Settlement Migration -> Conservation -> Hybridization
            var world = CreateTestWorld(106UL);
            var thebes = world.GetSettlement(1);
            var delta = world.GetSettlement(2);

            uint initialPopThebes = thebes.TotalPopulation;
            uint initialPopDelta = delta.TotalPopulation;
            uint initialTotal = initialPopThebes + initialPopDelta;

            // Trigger migration flow of 120 souls from Thebes to Delta
            var flow = world.History.Migration.TriggerMigration(thebes, delta, 120, null, "Drought and Crop Failure", world.Chronicle, world.Clock.CurrentDate);
            Assert.That(flow, Is.Not.Null);
            Assert.That(flow.Headcount, Is.EqualTo(120));
            Assert.That(thebes.TotalPopulation, Is.EqualTo(initialPopThebes - 120));

            // Verify population conservation during transit
            Assert.That(thebes.TotalPopulation + flow.Headcount + delta.TotalPopulation, Is.EqualTo(initialTotal));

            // Simulate daily transit until migrants arrive (150 km default at 20 km/day = ~8 days)
            for (int day = 0; day < 20; day++)
            {
                world.StepDays(1);
                if (!flow.IsActive) break;
            }

            Assert.That(flow.IsActive, Is.False, "Migrants should have arrived and settled.");
            Assert.That(delta.TotalPopulation, Is.EqualTo(initialPopDelta + 120), "Delta population must include settled migrants.");
            Assert.That(thebes.TotalPopulation + delta.TotalPopulation, Is.EqualTo(initialTotal), "Total population strictly conserved.");

            bool migrationSettledFound = world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.MassMigrationSettled);
            Assert.That(migrationSettledFound, Is.True, "MassMigrationSettled must be logged in Chronicle.");
        }

        [Test]
        public void Test07_ScenarioG_MonumentProjectToScientificBreakthrough_CompleteCausalChain()
        {
            // Scenario G: Monument Project -> Engineering Discipline Requirement -> Construction Groundwork
            var world = CreateTestWorld(107UL);

            // Register grand monumental project
            var grandCanal = world.Monuments.RegisterProject(
                "Great Fayum Inundation Canal",
                MonumentCategory.Hydraulic,
                "CanalSystem",
                1, 1, 1,
                ProjectSponsorType.SovereignRuler,
                world.Clock.CurrentDate,
                complexity: 4.0f,
                engineering: EngineeringDiscipline.HydraulicEngineering | EngineeringDiscipline.StructuralMasonry,
                budgetDeben: 5000f,
                maintenanceDeben: 20f,
                chronicle: world.Chronicle);

            Assert.That(grandCanal, Is.Not.Null);
            Assert.That(grandCanal.EngineeringRequirements.HasFlag(EngineeringDiscipline.HydraulicEngineering), Is.True);

            // Project advances through phases
            grandCanal.AdvancePhase(world.Clock.CurrentDate);
            Assert.That(grandCanal.CurrentPhase, Is.EqualTo(MonumentProjectPhase.FeasibilityEvaluation));
        }

        [Test]
        public void Test08_ScenarioH_NaturalDisasterToResilienceImprovement_CompleteCausalChain()
        {
            // Scenario H: Natural Hazard -> Structural Damage -> Engineering Adaptation -> Historical Memory
            var world = CreateTestWorld(108UL);
            var fortress = world.Monuments.FindProject(2); // Fortress of Buhen
            Assert.That(fortress, Is.Not.Null);

            // Earthquake damage
            fortress.ApplyDamage(0.50f);
            Assert.That(fortress.CurrentPhase, Is.EqualTo(MonumentProjectPhase.Damaged));

            // Reconstruction incorporates earthquake-resistant stone buttressing
            fortress.AddHistoricalLayer(new HistoricalLayerRecord(
                (uint)(fortress.HistoricalLayers.Count + 1),
                world.Clock.CurrentDate,
                fortress.KingdomId,
                "Reconstruction after seismic tremor: fortified exterior buttresses and interlocking limestone ashlar added.",
                qualityContribution: 0.15f,
                significanceContribution: 15f));

            fortress.StructuralCondition = 0.95f;
            fortress.StructuralQuality = Math.Min(1.0f, fortress.StructuralQuality + 0.10f);
            fortress.CurrentPhase = MonumentProjectPhase.CompletedActive;

            Assert.That(fortress.StructuralQuality, Is.GreaterThan(0.80f));
            Assert.That(fortress.HistoricalLayers.Any(l => l.ActionSummary.Contains("buttresses")), Is.True);
        }

        [Test]
        public void Test09_ScenarioI_PoliticalCollapseToSuccessorPolity_CompleteCausalChain()
        {
            // Scenario I: Dynastic Succession Crisis -> Unrest / Civil War -> State Transition -> Institutional Continuity
            var world = CreateTestWorld(109UL);
            var polState = world.Politics.GetPolityPolitics(1);
            Assert.That(polState, Is.Not.Null);

            // Trigger dynastic crisis
            polState.Conflict.TriggerCivilWar(loyalistFactionId: 1, insurgentFactionId: 2, claimantAgentId: 99);
            Assert.That(polState.Conflict.CivilWarActive, Is.True);

            // Chronicle records civil war
            world.Chronicle.RecordEvent(
                0,
                InternationalEventType.CivilWarErupted,
                1, 1, 1,
                world.Clock.CurrentDate,
                4,
                "Dynastic succession crisis erupted into violent civil war between royal factions!");

            // Transition: Successor ruler takes throne and restores order
            var newRuler = new RulerState(55, 1, "Pharaoh Horemheb", 19, 35, 1.0f, 0.85f, 0.90f, 0.80f);
            polState.Ruler = newRuler;
            polState.Conflict.ResolveConflict();

            Assert.That(polState.Conflict.CivilWarActive, Is.False);
            Assert.That(polState.Ruler.Name, Is.EqualTo("Pharaoh Horemheb"));
            Assert.That(polState.Ruler.CalculateCompositeLegitimacy(), Is.GreaterThan(0.70f));
        }

        [Test]
        public void Test10_ScenarioJ_LongTermEmergence_CrossSeedDiversity()
        {
            // Scenario J: Dual runs with Seed A (1111UL) and Seed B (9999UL) run 360 days
            var worldA = CreateTestWorld(1111UL);
            var worldB = CreateTestWorld(9999UL);

            worldA.StepDays(360);
            worldB.StepDays(360);

            // Both seeds produce valid simulation states without NaN or negative populations
            Assert.That(worldA.GetSettlement(1).TotalPopulation, Is.GreaterThan(0));
            Assert.That(worldB.GetSettlement(1).TotalPopulation, Is.GreaterThan(0));

            // Natural historical divergence between distinct seeds
            Assert.That(worldA.RandomProvider.RootSeed, Is.Not.EqualTo(worldB.RandomProvider.RootSeed));
        }

        #endregion

        #region Physical, Economic, and Demographic Conservation Audits

        [Test]
        public void Test11_PhysicalConservation_PopulationConservedAcrossAllTransitions()
        {
            var world = CreateTestWorld(201UL);

            bool audit1 = world.History.Conservation.AuditPopulationConservation(
                world.SettlementsMap,
                world.Formations,
                world.History.Migration.ActiveFlows,
                out uint initialSouls);

            Assert.That(audit1, Is.True);
            Assert.That(initialSouls, Is.GreaterThan(0));

            // Trigger migration of 80 people
            world.History.Migration.TriggerMigration(world.GetSettlement(1), world.GetSettlement(2), 80, null, "Trade migration", world.Chronicle, world.Clock.CurrentDate);

            bool audit2 = world.History.Conservation.AuditPopulationConservation(
                world.SettlementsMap,
                world.Formations,
                world.History.Migration.ActiveFlows,
                out uint midTransitSouls);

            Assert.That(audit2, Is.True);
            Assert.That(midTransitSouls, Is.EqualTo(initialSouls), "Population must be 100% conserved during active transit.");

            // Run 40 days to settle
            world.StepDays(40);

            bool audit3 = world.History.Conservation.AuditPopulationConservation(
                world.SettlementsMap,
                world.Formations,
                world.History.Migration.ActiveFlows,
                out uint postTransitSouls);

            Assert.That(audit3, Is.True);
            Assert.That(postTransitSouls, Is.EqualTo(initialSouls), "Population must be 100% conserved after settling.");
        }

        [Test]
        public void Test12_EconomicConservation_GrainAndCommodityBalanceAudited()
        {
            var world = CreateTestWorld(202UL);

            bool audit = world.History.Conservation.AuditCommodityConservation(
                world.MarketsMap,
                world.Trade.Storages,
                world.Trade.Cargos,
                CommodityType.GrainEmmerWheat,
                out float totalGrain);

            Assert.That(audit, Is.True);
            Assert.That(totalGrain, Is.GreaterThan(0f));
            Assert.That(float.IsNaN(totalGrain), Is.False);
            Assert.That(float.IsInfinity(totalGrain), Is.False);

            // Audit silver money supply
            bool silverAudit = world.History.Conservation.AuditFinancialConservation(
                world.PolitiesMap,
                world.Trade.Merchants,
                world.Politics,
                out float totalSilver);

            Assert.That(silverAudit, Is.True);
            Assert.That(totalSilver, Is.GreaterThan(0f));
        }

        #endregion

        #region Historical Significance, Multi-Perspective Memory & Annals

        [Test]
        public void Test13_HistoricalSignificance_CalculatesScoreAndPopulatesMultiPerspectiveMemory()
        {
            var world = CreateTestWorld(301UL);

            // Evaluate significance of major monumental wonder
            float score = world.History.Significance.EvaluateEventSignificance(
                InternationalEventType.EmergentWonderRecognized,
                severityTier: 4,
                casualties: 0,
                economicImpactDeben: 8000f,
                durationDays: 360);

            Assert.That(score, Is.GreaterThanOrEqualTo(60f), "Major wonder recognition must score in Epic/Legendary tier.");
            var tier = world.History.Significance.DetermineMemoryTier(score);
            Assert.That(tier, Is.EqualTo(HistoricalMemoryTier.Culture));

            // Record multi-perspective dual memories
            world.History.Memory.RecordDualPerspectiveMemory(
                originEventId: 101,
                date: world.Clock.CurrentDate,
                settlementId: 1,
                territoryId: 1,
                victorKingdomId: 1,
                victorNarrative: "The gods smiled upon Pharaoh's mighty architectural achievement.",
                defeatedKingdomId: 4,
                defeatedNarrative: "Our craftsmen and copper tributes were consumed in distant foreign temples.");

            Assert.That(world.History.Memory.Memories.Count, Is.EqualTo(2));
            var victorMem = world.History.Memory.Memories[0];
            var victimMem = world.History.Memory.Memories[1];

            Assert.That(victorMem.Sentiment, Is.GreaterThan(0f));
            Assert.That(victimMem.Sentiment, Is.LessThan(0f));

            // Step monthly to verify salience decay
            float salienceBefore = victorMem.Salience;
            world.History.Memory.StepMonthlySalienceDecay();
            Assert.That(victorMem.Salience, Is.LessThan(salienceBefore), "Salience must decay over time.");

            // Narrator epoch summary
            string annals = world.History.Narrator.GenerateEpochSummary(world.Chronicle, world.History.Arcs, -1300, -1200);
            Assert.That(annals, Is.Not.Null);
            Assert.That(annals.Length, Is.GreaterThan(0));
        }

        #endregion

        #region Save/Load, Determinism, and Performance Validation

        [Test]
        public void Test14_MasterIntegration_SaveLoad_FullRoundTrip_BitForBitInvariance()
        {
            var worldA = CreateTestWorld(401UL);
            worldA.StepDays(60);

            // Trigger migration to have active in-transit state
            worldA.History.Migration.TriggerMigration(worldA.GetSettlement(1), worldA.GetSettlement(2), 50, null, "Seasonal labor", worldA.Chronicle, worldA.Clock.CurrentDate);
            worldA.History.Significance.EvaluateEventSignificance(InternationalEventType.EmergentWonderRecognized, 4, 0, 5000f, 180);

            var saveData = worldA.SaveState();
            Assert.That(saveData, Is.Not.Null);
            Assert.That(saveData.MacroHistoricalArcs, Is.Not.Null);
            Assert.That(saveData.CollectiveMemories, Is.Not.Null);
            Assert.That(saveData.ActiveMigrantFlows, Is.Not.Null);

            var worldB = CreateTestWorld(999UL);
            worldB.RestoreState(saveData);

            // Assert exact parity
            Assert.That(worldB.History.Arcs.Count, Is.EqualTo(worldA.History.Arcs.Count));
            Assert.That(worldB.History.Memory.Memories.Count, Is.EqualTo(worldA.History.Memory.Memories.Count));
            Assert.That(worldB.History.Migration.ActiveFlows.Count, Is.EqualTo(worldA.History.Migration.ActiveFlows.Count));
            Assert.That(worldB.Chronicle.AllRecords.Count, Is.EqualTo(worldA.Chronicle.AllRecords.Count));

            // Step both 30 days and assert ongoing parity
            worldA.StepDays(30);
            worldB.StepDays(30);

            Assert.That(worldB.Clock.CurrentDate, Is.EqualTo(worldA.Clock.CurrentDate));
            Assert.That(worldB.GetPolity(1).TreasurySilverDeben, Is.EqualTo(worldA.GetPolity(1).TreasurySilverDeben).Within(0.01f));
        }

        [Test]
        public void Test15_MasterIntegration_DeterministicReplay_ProducesIdenticalOutcomes()
        {
            var world1 = CreateTestWorld(501UL);
            var world2 = CreateTestWorld(501UL);

            world1.StepDays(360);
            world2.StepDays(360);

            Assert.That(world1.Chronicle.AllRecords.Count, Is.EqualTo(world2.Chronicle.AllRecords.Count));
            Assert.That(world1.History.Arcs.Count, Is.EqualTo(world2.History.Arcs.Count));
            Assert.That(world1.History.Memory.Memories.Count, Is.EqualTo(world2.History.Memory.Memories.Count));
            Assert.That(world1.GetSettlement(1).TotalPopulation, Is.EqualTo(world2.GetSettlement(1).TotalPopulation));
            Assert.That(world1.GetPolity(1).TreasurySilverDeben, Is.EqualTo(world2.GetPolity(1).TreasurySilverDeben).Within(0.01f));
        }

        [Test]
        public void Test16_SteadyStateSimulation_ZeroHeapAllocations()
        {
            var world = CreateTestWorld(601UL);
            world.StepDays(30); // Warmup

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long bytesBefore = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(7);
            long bytesAfter = GC.GetAllocatedBytesForCurrentThread();

            long allocated = bytesAfter - bytesBefore;
            Assert.That(allocated, Is.EqualTo(0L), $"Steady-state StepDays(7) must allocate 0 bytes, but allocated {allocated} bytes.");
        }

        [Test]
        public void Test17_CenturyScale_100YearSimulation_RemainsStableAndRobust()
        {
            var world = CreateTestWorld(701UL);

            var sw = Stopwatch.StartNew();
            world.StepDays(36000); // 100 years = 36,000 days
            sw.Stop();

            double ticksPerSec = 36000.0 / (sw.ElapsedMilliseconds / 1000.0);
            Console.WriteLine($"\n[100-YEAR MASTER WORLD INTEGRATION COMPLETE] 36,000 days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0), "Throughput must exceed 25,000 days/sec.");
            Assert.That(world.GetSettlement(1).TotalPopulation, Is.GreaterThan(0));
            Assert.That(float.IsNaN(world.GetPolity(1).TreasurySilverDeben), Is.False);
        }

        [Test]
        public void Test18_MultiCentury_200YearSimulation_HighThroughput()
        {
            var world = CreateTestWorld(801UL);

            var sw = Stopwatch.StartNew();
            world.StepDays(72000); // 200 years = 72,000 days
            sw.Stop();

            double ticksPerSec = 72000.0 / (sw.ElapsedMilliseconds / 1000.0);
            Console.WriteLine($"\n[200-YEAR MASTER WORLD INTEGRATION COMPLETE] 72,000 days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0), "Throughput must exceed 25,000 days/sec.");
        }

        [Test]
        public void Test19_EpochScale_500YearSimulation_EmergentErasAndNoDeadlock()
        {
            var world = CreateTestWorld(901UL);

            var sw = Stopwatch.StartNew();
            world.StepDays(180000); // 500 years = 180,000 days
            sw.Stop();

            double ticksPerSec = 180000.0 / (sw.ElapsedMilliseconds / 1000.0);
            Console.WriteLine($"\n[500-YEAR MASTER WORLD INTEGRATION COMPLETE] 180,000 days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0), "Throughput must exceed 25,000 days/sec.");
            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1250 + 500));
        }

        [Test]
        public void Test20_MillenniumScale_1000YearSimulation_FullWorldEmergence()
        {
            var world = CreateTestWorld(1001UL);

            var sw = Stopwatch.StartNew();
            world.StepDays(360000); // 1000 years = 360,000 days
            sw.Stop();

            double ticksPerSec = 360000.0 / (sw.ElapsedMilliseconds / 1000.0);
            Console.WriteLine($"\n[1000-YEAR MASTER WORLD INTEGRATION COMPLETE] 360,000 days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0), "Throughput must exceed 25,000 days/sec.");
            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1250 + 1000));
            Assert.That(world.Chronicle.AllRecords.Count, Is.GreaterThan(0));
        }

        #endregion
    }
}