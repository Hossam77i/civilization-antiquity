using System;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Core.Random;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Science.Problems;
using Game.Science.Serialization;
using Game.Simulation.Chronicle;
using Game.Simulation.Engines;
using Game.Simulation.World;
using Game.Time;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class ResearchProblemTests
    {
        private MarketState CreateTestMarket(uint marketId = 1, ushort settlementId = 10, ushort territoryId = 1)
        {
            var market = new MarketState(marketId, settlementId, territoryId, "Thebes Market", 0.05f, 0.10f, 1000f);
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CopperOre,
                CurrentStock = 100f,
                DailyDemand = 20f,
                DailySupply = 20f,
                BaselinePrice = 10f,
                LastSpotPrice = 10f,
                ElasticityExponent = 1.2f
            });
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.TinOre,
                CurrentStock = 50f,
                DailyDemand = 10f,
                DailySupply = 10f,
                BaselinePrice = 25f,
                LastSpotPrice = 25f,
                ElasticityExponent = 1.5f
            });
            return market;
        }

        #region 1. Problem Creation by Category

        [Test]
        public void Test01_ResourceScarcity_GeneratesResearchProblem_WhenStockDepletedAndPriceSpikes()
        {
            var engine = new ProblemGenerationEngine(initialProblemId: 101);
            var queue = new ProblemQueue();
            var market = CreateTestMarket();
            var chronicle = new SimulationChronicle(1);
            var date = new HistoricalDate(-1400, 1, 10);

            // Induce acute tin scarcity: stock drops to 2 units (vs 10 daily demand), price spikes to 55 Deben (vs 25 baseline)
            market.UpdateRecord(new CommodityMarketRecord
            {
                Commodity = CommodityType.TinOre,
                CurrentStock = 2f,
                DailyDemand = 10f,
                DailySupply = 1f,
                BaselinePrice = 25f,
                LastSpotPrice = 55f,
                ElasticityExponent = 1.5f
            });

            engine.EvaluateMarketConditions(market, queue, date, chronicle, parentRecordId: 50);

            Assert.That(queue.Count, Is.EqualTo(1));
            Assert.That(queue.TryGet(101, out var problem), Is.True);
            Assert.That(problem.Category, Is.EqualTo(ProblemCategory.ResourceScarcity));
            Assert.That(problem.Domains.HasFlag(ProblemDomain.Materials), Is.True);
            Assert.That(problem.Domains.HasFlag(ProblemDomain.Economy), Is.True);
            Assert.That(problem.Context.TargetCommodityId, Is.EqualTo((uint)CommodityType.TinOre));
            Assert.That(problem.Context.OriginSettlementId, Is.EqualTo(10));
            Assert.That(problem.IsActive, Is.True);
            Assert.That(problem.Urgency, Is.GreaterThan(0.40f));
            Assert.That(problem.SeverityScore, Is.GreaterThan(0.50f));
            Assert.That(problem.ParentRecordId, Is.EqualTo(50));
            Assert.That(problem.ChronicleRecordId, Is.GreaterThan(0));
        }

        [Test]
        public void Test02_ResourceSurplus_GeneratesStrategicOpportunity_WhenStockAbundantAndPriceDepressed()
        {
            var engine = new ProblemGenerationEngine(initialProblemId: 201);
            var queue = new ProblemQueue();
            var market = CreateTestMarket();
            var date = new HistoricalDate(-1400, 2, 5);

            // Induce copper glut: stock surges to 800 units (vs 20 daily demand), price drops to 4 Deben (vs 10 baseline)
            market.UpdateRecord(new CommodityMarketRecord
            {
                Commodity = CommodityType.CopperOre,
                CurrentStock = 800f,
                DailyDemand = 20f,
                DailySupply = 50f,
                BaselinePrice = 10f,
                LastSpotPrice = 4f,
                ElasticityExponent = 1.2f
            });

            engine.EvaluateMarketConditions(market, queue, date);

            Assert.That(queue.Count, Is.EqualTo(1));
            Assert.That(queue.TryGet(201, out var problem), Is.True);
            Assert.That(problem.Category, Is.EqualTo(ProblemCategory.ResourceSurplus));
            Assert.That(problem.IsActive, Is.True);
            Assert.That(problem.Evidence.ObservedStock, Is.EqualTo(800f));
        }

        [Test]
        public void Test03_ProductionBottleneck_GeneratesProblem_WhenCapacityLagsOrDefectsHigh()
        {
            var engine = new ProblemGenerationEngine(initialProblemId: 301);
            var queue = new ProblemQueue();
            var date = new HistoricalDate(-1400, 3, 15);

            var telemetries = new List<CraftTelemetry>
            {
                new CraftTelemetry(
                    workshopId: 5,
                    settlementId: 10,
                    kingdomId: 1,
                    craftId: 2,
                    primaryOutputCommodityId: (uint)CommodityType.BronzeIngot,
                    capacityUnits: 15f,
                    demandUnits: 60f, // 75% capacity deficit
                    defectRate: 0.28f, // 28% defect rate
                    unitOperatingCostDeben: 45f,
                    toolWearRate: 0.12f)
            };

            engine.EvaluateCraftConditions(telemetries, queue, date);

            Assert.That(queue.Count, Is.EqualTo(1));
            Assert.That(queue.TryGet(301, out var problem), Is.True);
            Assert.That(problem.Category, Is.EqualTo(ProblemCategory.ProductionBottleneck));
            Assert.That(problem.Ownership.Scope, Is.EqualTo(ProblemOwnershipScope.Workshop));
            Assert.That(problem.Ownership.PrimaryEntityId, Is.EqualTo(5));
            Assert.That(problem.Evidence.ObservedFailureRate, Is.EqualTo(0.28f));
        }

        [Test]
        public void Test04_MilitaryShortfall_GeneratesProblem_WhenEquipmentDeficitOrBreakageHigh()
        {
            var engine = new ProblemGenerationEngine(initialProblemId: 401);
            var queue = new ProblemQueue();
            var date = new HistoricalDate(-1400, 4, 1);

            var telemetries = new List<MilitaryTelemetry>
            {
                new MilitaryTelemetry(
                    formationId: 12,
                    settlementId: 10,
                    kingdomId: 1,
                    requiredWeaponCommodityId: (uint)CommodityType.BronzeIngot,
                    requiredEquipmentUnits: 200f,
                    availableEquipmentUnits: 80f, // 60% shortfall
                    weaponBreakageRate: 0.22f, // 22% breakage rate
                    armorPenetrationDeficit: 0.45f)
            };

            engine.EvaluateMilitaryConditions(telemetries, queue, date);

            Assert.That(queue.Count, Is.EqualTo(1));
            Assert.That(queue.TryGet(401, out var problem), Is.True);
            Assert.That(problem.Category, Is.EqualTo(ProblemCategory.MilitaryRequirement));
            Assert.That(problem.Domains.HasFlag(ProblemDomain.Military), Is.True);
            Assert.That(problem.Evidence.StrategicRisk, Is.GreaterThanOrEqualTo(0.70f));
        }

        [Test]
        public void Test05_AgriculturalStress_GeneratesProblem_WhenYieldFailsOrSalinitySpikes()
        {
            var engine = new ProblemGenerationEngine(initialProblemId: 501);
            var queue = new ProblemQueue();
            var date = new HistoricalDate(-1400, 5, 20);

            var telemetries = new List<AgriculturalTelemetry>
            {
                new AgriculturalTelemetry(
                    settlementId: 10,
                    kingdomId: 1,
                    cropCommodityId: (uint)CommodityType.GrainBarley,
                    expectedYieldUnits: 1500f,
                    actualYieldUnits: 800f, // 46% deficit
                    soilSalinityRatio: 0.32f,
                    droughtLossRatio: 0.15f)
            };

            engine.EvaluateAgriculturalConditions(telemetries, queue, date);

            Assert.That(queue.Count, Is.EqualTo(1));
            Assert.That(queue.TryGet(501, out var problem), Is.True);
            Assert.That(problem.Category, Is.EqualTo(ProblemCategory.AgriculturalConstraint));
            Assert.That(problem.Domains.HasFlag(ProblemDomain.Agronomy), Is.True);
            Assert.That(problem.Evidence.ObservedFailureRate, Is.GreaterThan(0.40f));
        }

        [Test]
        public void Test06_InfrastructureBottleneck_GeneratesProblem_WhenCongestionOrDelaysOccur()
        {
            var engine = new ProblemGenerationEngine(initialProblemId: 601);
            var queue = new ProblemQueue();
            var date = new HistoricalDate(-1400, 6, 12);

            var telemetries = new List<InfrastructureTelemetry>
            {
                new InfrastructureTelemetry(
                    corridorId: 3,
                    settlementId: 10,
                    kingdomId: 1,
                    transportCapacityUnits: 80f,
                    activeVolumeUnits: 110f, // 137% congestion
                    averageDelayDays: 14,
                    lossRate: 0.08f)
            };

            engine.EvaluateInfrastructureConditions(telemetries, queue, date);

            Assert.That(queue.Count, Is.EqualTo(1));
            Assert.That(queue.TryGet(601, out var problem), Is.True);
            Assert.That(problem.Category, Is.EqualTo(ProblemCategory.InfrastructureConstraint));
            Assert.That(problem.Domains.HasFlag(ProblemDomain.Infrastructure), Is.True);
            Assert.That(problem.Context.TargetEntityId, Is.EqualTo(3));
        }

        #endregion

        #region 2. Deduplication, Escalation & Reactivation

        [Test]
        public void Test07_Deduplication_RepeatedTriggerDoesNotCreateDuplicate_UpdatesEvidence()
        {
            var engine = new ProblemGenerationEngine(initialProblemId: 701);
            var queue = new ProblemQueue();
            var market = CreateTestMarket();
            var date1 = new HistoricalDate(-1400, 1, 5);
            var date2 = new HistoricalDate(-1400, 1, 19); // 14 days later

            market.UpdateRecord(new CommodityMarketRecord
            {
                Commodity = CommodityType.TinOre,
                CurrentStock = 1f,
                DailyDemand = 10f,
                DailySupply = 1f,
                BaselinePrice = 25f,
                LastSpotPrice = 50f,
                ElasticityExponent = 1.5f
            });

            // First evaluation
            engine.EvaluateMarketConditions(market, queue, date1);
            Assert.That(queue.Count, Is.EqualTo(1));
            queue.TryGet(701, out var p1);
            Assert.That(p1.Evidence.DurationDays, Is.EqualTo(7));

            // Second evaluation 14 days later with even higher price
            market.UpdateRecord(new CommodityMarketRecord
            {
                Commodity = CommodityType.TinOre,
                CurrentStock = 0f,
                DailyDemand = 10f,
                DailySupply = 0f,
                BaselinePrice = 25f,
                LastSpotPrice = 75f,
                ElasticityExponent = 1.5f
            });

            engine.EvaluateMarketConditions(market, queue, date2);

            Assert.That(queue.Count, Is.EqualTo(1), "Duplicate problem must NOT be created.");
            Assert.That(p1.Evidence.DurationDays, Is.GreaterThanOrEqualTo(21));
            Assert.That(p1.Evidence.ObservedPrice, Is.EqualTo(75f));
            Assert.That(p1.LastUpdatedDate.Day, Is.EqualTo(date2.Day));
        }

        [Test]
        public void Test08_Deduplication_EscalatesProblemLifecycle_WhenSeveritySpikes()
        {
            var engine = new ProblemGenerationEngine(initialProblemId: 801);
            var queue = new ProblemQueue();
            var market = CreateTestMarket();
            var date1 = new HistoricalDate(-1400, 2, 1);
            var date2 = new HistoricalDate(-1400, 2, 20);

            // Moderate scarcity
            market.UpdateRecord(new CommodityMarketRecord
            {
                Commodity = CommodityType.TinOre,
                CurrentStock = 4f,
                DailyDemand = 10f,
                DailySupply = 2f,
                BaselinePrice = 25f,
                LastSpotPrice = 40f,
                ElasticityExponent = 1.5f
            });
            engine.EvaluateMarketConditions(market, queue, date1);
            queue.TryGet(801, out var prob);
            Assert.That(prob.Lifecycle, Is.EqualTo(ProblemLifecycleState.Detected).Or.EqualTo(ProblemLifecycleState.Active));

            // Severe acute scarcity: complete stockout, 4x price spike
            market.UpdateRecord(new CommodityMarketRecord
            {
                Commodity = CommodityType.TinOre,
                CurrentStock = 0f,
                DailyDemand = 25f,
                DailySupply = 0f,
                BaselinePrice = 25f,
                LastSpotPrice = 110f,
                ElasticityExponent = 1.5f
            });
            engine.EvaluateMarketConditions(market, queue, date2);

            Assert.That(prob.SeverityTier, Is.GreaterThanOrEqualTo(ProblemSeverityTier.Acute));
            Assert.That(prob.Lifecycle, Is.EqualTo(ProblemLifecycleState.Escalating));
        }

        [Test]
        public void Test09_Reactivation_ReopensResolvedProblem_PreservesProblemIdAndContinuity()
        {
            var engine = new ProblemGenerationEngine(initialProblemId: 901);
            var queue = new ProblemQueue();
            var market = CreateTestMarket();
            var date1 = new HistoricalDate(-1400, 1, 10);
            var date2 = new HistoricalDate(-1400, 2, 15);
            var date3 = new HistoricalDate(-1400, 4, 1);

            // 1. Initial crisis
            market.UpdateRecord(new CommodityMarketRecord
            {
                Commodity = CommodityType.TinOre,
                CurrentStock = 1f,
                DailyDemand = 10f,
                BaselinePrice = 25f,
                LastSpotPrice = 60f
            });
            engine.EvaluateMarketConditions(market, queue, date1);
            queue.TryGet(901, out var prob);
            Assert.That(prob.IsActive, Is.True);

            // 2. Supply normalized through trade -> Resolved
            market.UpdateRecord(new CommodityMarketRecord
            {
                Commodity = CommodityType.TinOre,
                CurrentStock = 85f,
                DailyDemand = 10f,
                BaselinePrice = 25f,
                LastSpotPrice = 26f
            });
            engine.EvaluateMarketConditions(market, queue, date2);
            Assert.That(prob.Lifecycle, Is.EqualTo(ProblemLifecycleState.Resolved));
            Assert.That(prob.IsActive, Is.False);

            // 3. New trade disruption months later -> Same problem reactivated
            market.UpdateRecord(new CommodityMarketRecord
            {
                Commodity = CommodityType.TinOre,
                CurrentStock = 0f,
                DailyDemand = 12f,
                BaselinePrice = 25f,
                LastSpotPrice = 65f
            });
            engine.EvaluateMarketConditions(market, queue, date3);

            Assert.That(queue.Count, Is.EqualTo(1));
            Assert.That(prob.ProblemId, Is.EqualTo(901), "Reactivated problem must preserve original ProblemId.");
            Assert.That(prob.IsActive, Is.True);
            Assert.That(prob.Lifecycle, Is.EqualTo(ProblemLifecycleState.Active).Or.EqualTo(ProblemLifecycleState.Escalating));
            Assert.That(prob.Resolution.IsResolved, Is.False);
        }

        #endregion

        #region 3. Severity, Priority & Deterministic Tie-Breaking

        [Test]
        public void Test10_Priority_GreaterEconomicImpact_IncreasesPriorityScore()
        {
            var probLow = new ResearchProblem(
                1, "Key_Low", "Minor Grain Waste", ProblemCategory.AgriculturalConstraint, ProblemDomain.Agronomy,
                new ProblemContext(),
                new ProblemEvidence(100f, 100f, 10f, 10f, 90f, 100f, 0.10f, 100f, 10f, 7, 50, economicImpactDeben: 15f, strategicRisk: 0.10f),
                new ProblemOwnership(), new HistoricalDate(-1400, 1, 1));

            var probHigh = new ResearchProblem(
                2, "Key_High", "Catastrophic Copper Famine", ProblemCategory.ResourceScarcity, ProblemDomain.Materials,
                new ProblemContext(),
                new ProblemEvidence(0f, 200f, 80f, 10f, 0f, 200f, 0.90f, 0f, 200f, 45, 1200, economicImpactDeben: 4500f, strategicRisk: 0.85f),
                new ProblemOwnership(), new HistoricalDate(-1400, 1, 1));

            Assert.That(probHigh.PriorityScore, Is.GreaterThan(probLow.PriorityScore));
        }

        [Test]
        public void Test11_Priority_GreaterStrategicRisk_IncreasesPriorityScore()
        {
            var probCivilian = new ResearchProblem(
                1, "Key_Civ", "Pottery Glaze Flaking", ProblemCategory.QualityDeficiency, ProblemDomain.Craft,
                new ProblemContext(),
                new ProblemEvidence(50f, 50f, 5f, 5f, 45f, 50f, 0.10f, 50f, 5f, 14, 80, economicImpactDeben: 100f, strategicRisk: 0.05f),
                new ProblemOwnership(), new HistoricalDate(-1400, 1, 1));

            var probMilitary = new ResearchProblem(
                2, "Key_Mil", "Shield Buckling Under Hittite Arrows", ProblemCategory.MilitaryRequirement, ProblemDomain.Military,
                new ProblemContext(),
                new ProblemEvidence(50f, 50f, 5f, 5f, 45f, 50f, 0.10f, 50f, 5f, 14, 80, economicImpactDeben: 100f, strategicRisk: 0.95f),
                new ProblemOwnership(), new HistoricalDate(-1400, 1, 1));

            Assert.That(probMilitary.PriorityScore, Is.GreaterThan(probCivilian.PriorityScore));
        }

        [Test]
        public void Test12_Priority_DeterministicTieBreaking_OrdersByProblemIdAscending()
        {
            var date = new HistoricalDate(-1400, 1, 1);
            var queue = new ProblemQueue();

            // Create two distinct problems with identical priority, urgency, and date, differing only by ProblemId
            var p2 = new ResearchProblem(
                200, "Key_B", "Problem B", ProblemCategory.ResourceScarcity, ProblemDomain.Materials,
                new ProblemContext(originSettlementId: 20, 1, 1, 9, 0, default),
                new ProblemEvidence(10f, 50f, 20f, 10f, 0f, 0f, 0.5f, 0f, 40f, 14, 100, 200f, 0.5f),
                new ProblemOwnership(), date);

            var p1 = new ResearchProblem(
                100, "Key_A", "Problem A", ProblemCategory.ResourceScarcity, ProblemDomain.Materials,
                new ProblemContext(originSettlementId: 10, 1, 1, 9, 0, default),
                new ProblemEvidence(10f, 50f, 20f, 10f, 0f, 0f, 0.5f, 0f, 40f, 14, 100, 200f, 0.5f),
                new ProblemOwnership(), date);

            // Enqueue in reverse order
            queue.EnqueueOrUpdate(p2);
            queue.EnqueueOrUpdate(p1);

            var active = new List<ResearchProblem>();
            queue.PopulateActiveProblems(active);

            Assert.That(active.Count, Is.EqualTo(2));
            Assert.That(active[0].ProblemId, Is.EqualTo(100), "Lower ProblemId must strictly win tie-breaks.");
            Assert.That(active[1].ProblemId, Is.EqualTo(200));
        }

        #endregion

        #region 4. Causal Provenance & Chronicle Integration

        [Test]
        public void Test13_Provenance_ChronicleEventsGeneratedWithParentRecord()
        {
            var engine = new ProblemGenerationEngine(initialProblemId: 1001);
            var queue = new ProblemQueue();
            var market = CreateTestMarket();
            var chronicle = new SimulationChronicle(100);
            var date = new HistoricalDate(-1400, 3, 1);

            market.UpdateRecord(new CommodityMarketRecord
            {
                Commodity = CommodityType.TinOre,
                CurrentStock = 1f,
                DailyDemand = 15f,
                BaselinePrice = 25f,
                LastSpotPrice = 65f
            });

            engine.EvaluateMarketConditions(market, queue, date, chronicle, parentRecordId: 444);

            Assert.That(chronicle.AllRecords.Count, Is.GreaterThan(0));
            var rec = chronicle.AllRecords[0];
            Assert.That(rec.ParentRecordId, Is.EqualTo(444), "Causal parent record ID must be preserved.");
            Assert.That(rec.EventType, Is.EqualTo(InternationalEventType.ResearchProblemDetected));
            Assert.That(rec.SeverityTier, Is.InRange(1, 4), "Chronicle severity must be in [1, 4].");
        }

        #endregion

        #region 5. Determinism & Multi-Stream PRNG Isolation

        [Test]
        public void Test14_Determinism_SameSimulationStateProducesIdenticalProblems()
        {
            var marketA = CreateTestMarket(1, 10, 1);
            var marketB = CreateTestMarket(1, 10, 1);

            marketA.UpdateRecord(new CommodityMarketRecord { Commodity = CommodityType.CopperOre, CurrentStock = 2f, DailyDemand = 30f, BaselinePrice = 10f, LastSpotPrice = 35f });
            marketB.UpdateRecord(new CommodityMarketRecord { Commodity = CommodityType.CopperOre, CurrentStock = 2f, DailyDemand = 30f, BaselinePrice = 10f, LastSpotPrice = 35f });

            var engineA = new ProblemGenerationEngine(1);
            var engineB = new ProblemGenerationEngine(1);
            var queueA = new ProblemQueue();
            var queueB = new ProblemQueue();
            var date = new HistoricalDate(-1400, 1, 1);

            engineA.EvaluateMarketConditions(marketA, queueA, date);
            engineB.EvaluateMarketConditions(marketB, queueB, date);

            queueA.TryGet(1, out var pA);
            queueB.TryGet(1, out var pB);

            Assert.That(pA.ProblemId, Is.EqualTo(pB.ProblemId));
            Assert.That(pA.DeduplicationKey, Is.EqualTo(pB.DeduplicationKey));
            Assert.That(pA.SeverityScore, Is.EqualTo(pB.SeverityScore));
            Assert.That(pA.PriorityScore, Is.EqualTo(pB.PriorityScore));
        }

        [Test]
        public void Test15_Determinism_PRNGStream11_ScienceDiscoveryIsIndependent()
        {
            var providerA = new RandomStreamProvider(12345UL);
            var providerB = new RandomStreamProvider(12345UL);

            // Consume numbers on ScienceDiscovery stream on Provider A
            var streamA = providerA.ScienceDiscovery;
            for (int i = 0; i < 50; i++) streamA.NextDouble();

            // Verify Agriculture, Economy, and Warfare streams on Provider A and Provider B remain completely identical
            Assert.That(providerA.Agronomy.NextDouble(), Is.EqualTo(providerB.Agronomy.NextDouble()));
            Assert.That(providerA.Economy.NextDouble(), Is.EqualTo(providerB.Economy.NextDouble()));
            Assert.That(providerA.Warfare.NextDouble(), Is.EqualTo(providerB.Warfare.NextDouble()));
        }

        #endregion

        #region 6. Save / Load & Midpoint Continuation

        [Test]
        public void Test16_SaveLoad_FullProblemStatePreservedBitForBit()
        {
            var world = BronzeAgeNileScenario.CreateDefault(55555UL);
            var date = new HistoricalDate(-1400, 1, 10);

            // Induce scarcity in world market
            var market = world.MarketsList[0];
            market.UpdateRecord(new CommodityMarketRecord
            {
                Commodity = CommodityType.TinOre,
                CurrentStock = 1f,
                DailyDemand = 10f,
                BaselinePrice = 25f,
                LastSpotPrice = 60f
            });

            world.Science.ProblemGeneration.EvaluateMarketConditions(market, world.Problems, date, world.Chronicle, parentRecordId: 10);
            Assert.That(world.Problems.Count, Is.GreaterThan(0));

            // Export to DTO
            var saveData = SaveLoadCoordinator.Save(world);

            // Import into fresh world
            var freshWorld = BronzeAgeNileScenario.CreateDefault(55555UL);
            freshWorld.ClearAll();
            SaveLoadCoordinator.Restore(freshWorld, saveData);

            Assert.That(freshWorld.Problems.Count, Is.EqualTo(world.Problems.Count));
            var activeOriginal = new List<ResearchProblem>();
            var activeRestored = new List<ResearchProblem>();
            world.Problems.PopulateActiveProblems(activeOriginal);
            freshWorld.Problems.PopulateActiveProblems(activeRestored);

            Assert.That(activeRestored.Count, Is.EqualTo(activeOriginal.Count));
            var orig = activeOriginal[0];
            var rest = activeRestored[0];

            Assert.That(rest.ProblemId, Is.EqualTo(orig.ProblemId));
            Assert.That(rest.DeduplicationKey, Is.EqualTo(orig.DeduplicationKey));
            Assert.That(rest.Category, Is.EqualTo(orig.Category));
            Assert.That(rest.Domains, Is.EqualTo(orig.Domains));
            Assert.That(rest.SeverityScore, Is.EqualTo(orig.SeverityScore));
            Assert.That(rest.Urgency, Is.EqualTo(orig.Urgency));
            Assert.That(rest.PriorityScore, Is.EqualTo(orig.PriorityScore));
            Assert.That(rest.Evidence.ObservedPrice, Is.EqualTo(orig.Evidence.ObservedPrice));
            Assert.That(rest.Context.TargetCommodityId, Is.EqualTo(orig.Context.TargetCommodityId));
            Assert.That(rest.ParentRecordId, Is.EqualTo(orig.ParentRecordId));
        }

        [Test]
        public void Test17_SaveLoad_MidpointContinuation_ProducesIdenticalRunToContinuous()
        {
            const ulong seed = 88888UL;

            // Branch A: Continuous run for 60 days
            var worldA = BronzeAgeNileScenario.CreateDefault(seed);
            worldA.StepDays(60);

            // Branch B: Run 30 days, save, load, run 30 days
            var worldB = BronzeAgeNileScenario.CreateDefault(seed);
            worldB.StepDays(30);

            var saveB = SaveLoadCoordinator.Save(worldB);
            var worldC = BronzeAgeNileScenario.CreateDefault(seed);
            worldC.ClearAll();
            SaveLoadCoordinator.Restore(worldC, saveB);
            worldC.StepDays(30);

            // Assert problem state identity between Branch A and Branch B
            Assert.That(worldC.Problems.Count, Is.EqualTo(worldA.Problems.Count));

            var activeA = new List<ResearchProblem>();
            var activeC = new List<ResearchProblem>();
            worldA.Problems.PopulateActiveProblems(activeA);
            worldC.Problems.PopulateActiveProblems(activeC);

            Assert.That(activeC.Count, Is.EqualTo(activeA.Count));
            for (int i = 0; i < activeA.Count; i++)
            {
                Assert.That(activeC[i].ProblemId, Is.EqualTo(activeA[i].ProblemId));
                Assert.That(activeC[i].PriorityScore, Is.EqualTo(activeA[i].PriorityScore));
                Assert.That(activeC[i].SeverityScore, Is.EqualTo(activeA[i].SeverityScore));
                Assert.That(activeC[i].Urgency, Is.EqualTo(activeA[i].Urgency));
            }
        }

        #endregion

        #region 7. Steady-State Performance & Long-Run Stability

        [Test]
        public void Test18_SteadyState_ZeroManagedHeapAllocations_DuringWeeklyTicks()
        {
            var world = new SimulationWorld(99999UL, new HistoricalDate(-1400, 1, 1));
            var market = CreateTestMarket();
            world.AddMarket(market);

            // Induce scarcity
            market.UpdateRecord(new CommodityMarketRecord
            {
                Commodity = CommodityType.TinOre,
                CurrentStock = 1f,
                DailyDemand = 10f,
                BaselinePrice = 25f,
                LastSpotPrice = 60f
            });

            // Initial evaluation generates problem
            world.Science.ProblemGeneration.EvaluateMarketConditions(market, world.Problems, new HistoricalDate(-1400, 1, 5));

            // Warm up JIT and buffers
            world.StepDays(14);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long bytesBefore = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(7);
            long bytesAfter = GC.GetAllocatedBytesForCurrentThread();

            long delta = bytesAfter - bytesBefore;
            Assert.That(delta, Is.EqualTo(0), $"Steady-state simulation weekly tick must allocate 0 bytes, but allocated {delta} bytes.");
        }

        [Test]
        public void Test19_LongRun_100YearSimulation_RemainsStableAndDeterministic()
        {
            var world = BronzeAgeNileScenario.CreateDefault(777123UL);
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            world.StepDays(36000); // 100 years
            stopwatch.Stop();

            Assert.That(world.Problems.Count, Is.LessThanOrEqualTo(world.Science.ProblemGeneration.MaxActiveProblemsPerKingdom));
            for (int i = 0; i < world.Problems.AllProblems.Count; i++)
            {
                var p = world.Problems.AllProblems[i];
                Assert.That(float.IsNaN(p.PriorityScore), Is.False);
                Assert.That(float.IsInfinity(p.PriorityScore), Is.False);
                Assert.That(p.PriorityScore, Is.GreaterThan(0f));
            }

            Console.WriteLine($"[100-YEAR PROBLEM RUN COMPLETE] 36,000 days in {stopwatch.ElapsedMilliseconds} ms ({36000000 / Math.Max(1, stopwatch.ElapsedMilliseconds)} ticks/sec).");
        }

        [Test]
        public void Test20_Invariants_NoNegativeSeverity_NoInvalidTiers_NoNaN()
        {
            var evidence = new ProblemEvidence(
                observedStock: 0f,
                observedDemand: 0f,
                observedPrice: 0f,
                baselinePrice: 0f,
                observedYield: 0f,
                expectedYield: 0f,
                observedFailureRate: 0f,
                observedCapacity: 0f,
                observedShortfall: 0f,
                durationDays: 0,
                affectedPopulation: 0,
                economicImpactDeben: 0f,
                strategicRisk: 0f);

            float sev = evidence.CalculateSeverityScore();
            float urg = evidence.CalculateUrgency();

            Assert.That(sev, Is.GreaterThan(0f));
            Assert.That(float.IsNaN(sev), Is.False);
            Assert.That(float.IsInfinity(sev), Is.False);

            Assert.That(urg, Is.InRange(0.05f, 1.0f));
            Assert.That(float.IsNaN(urg), Is.False);
            Assert.That(float.IsInfinity(urg), Is.False);

            var prob = new ResearchProblem(
                1, "TestKey", "Title", ProblemCategory.ResourceScarcity, ProblemDomain.Materials,
                new ProblemContext(), evidence, new ProblemOwnership(), new HistoricalDate(-1400, 1, 1));

            Assert.That(prob.PriorityScore, Is.GreaterThan(0f));
            Assert.That(float.IsNaN(prob.PriorityScore), Is.False);
        }

        #endregion
    }
}
