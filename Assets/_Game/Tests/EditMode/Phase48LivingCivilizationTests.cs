using System;
using System.Collections.Generic;
using Game.Content;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.Presentation.Commands;
using Game.Presentation.UI;
using Game.Presentation.World;
using Game.Simulation.Crafts;
using Game.Simulation.Engines;
using Game.Simulation.Governance;
using Game.Simulation.Industry;
using Game.Simulation.Monuments;
using Game.Simulation.Population;
using Game.Simulation.Trade;
using Game.Simulation.World;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase48LivingCivilizationTests
    {
        private static Workshop FindWorkshop(SimulationWorld world, uint workshopId)
        {
            for (int i = 0; i < world.Workshops.Count; i++)
                if (world.Workshops[i].WorkshopId == workshopId) return world.Workshops[i];
            return null;
        }

        private static CraftDefinition FindCraft(SimulationWorld world, ushort craftId)
        {
            foreach (var c in world.Crafts)
                if (c.CraftId == craftId) return c;
            return null;
        }

        private static SimulationWorld CreateRichWorld(ulong seed = 4242UL)
        {
            var world = BronzeAgeNileScenario.CreateDefault(seed);
            BronzeAgeNileContent.LoadIntoWorld(world);
            return world;
        }

        [Test]
        public void Test126_ProductionChains_GrainToFlourToBread_FlaxToLinen_ClayToPottery_OperateAndConsumeInputs()
        {
            var world = CreateRichWorld();
            var mktThebes = world.GetMarket(1);
            var mktDelta = world.GetMarket(2);

            mktThebes.TryGetRecord(CommodityType.GrainEmmerWheat, out var wheat0);
            mktThebes.TryGetRecord(CommodityType.WheatFlour, out var flour0);
            mktThebes.TryGetRecord(CommodityType.BreadLoaves, out var bread0);
            mktThebes.TryGetRecord(CommodityType.LinenTextiles, out var linen0);
            mktDelta.TryGetRecord(CommodityType.ClayRaw, out var clay0);
            mktDelta.TryGetRecord(CommodityType.Pottery, out var pot0);

            world.StepDays(14); // 2 weekly production cycles

            mktThebes.TryGetRecord(CommodityType.BreadLoaves, out var bread1);
            mktThebes.TryGetRecord(CommodityType.LinenTextiles, out var linen1);
            mktDelta.TryGetRecord(CommodityType.ClayRaw, out var clay1);
            mktDelta.TryGetRecord(CommodityType.Pottery, out var pot1);

            Assert.That(bread1.CurrentStock, Is.GreaterThan(bread0.CurrentStock), "Bakery chain should bake bread from milled flour.");
            Assert.That(linen1.CurrentStock, Is.GreaterThan(linen0.CurrentStock), "Loom should weave linen from flax fiber.");
            Assert.That(clay1.CurrentStock, Is.LessThan(clay0.CurrentStock), "Kiln should consume raw clay.");
            Assert.That(pot1.CurrentStock, Is.GreaterThan(pot0.CurrentStock), "Kiln should fire finished pottery.");

            for (int i = 0; i < world.Workshops.Count; i++)
            {
                var ws = world.Workshops[i];
                if (ws.SettlementId <= 2)
                    Assert.That(ws.OperationalStatus, Is.EqualTo(WorkshopOperationalStatus.Operating), $"Workshop {ws.Name} failed: {ws.BlockedReason}");
            }
        }

        [Test]
        public void Test127_WorkshopBottlenecks_ReportExactReasonAndEnforceStorageAndFunds()
        {
            var world = CreateRichWorld();
            var mkt = world.GetMarket(1);
            var polity = world.GetPolity(1);

            var mill = FindWorkshop(world, 102);
            Assert.That(mill, Is.Not.Null);
            var craft = FindCraft(world, mill.CraftId);
            var storage = world.Trade.Storages[0];

            // 1. Missing inputs
            mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var wheatRec);
            wheatRec.CurrentStock = 0f;
            mkt.UpdateRecord(wheatRec);
            mill.ExecuteWeeklyProduction(craft, mkt, null, null, null, polity, storage);
            Assert.That(mill.OperationalStatus, Is.EqualTo(WorkshopOperationalStatus.MissingRawMaterials));
            Assert.That(mill.ConstrainingInputCommodity, Is.EqualTo(CommodityType.GrainEmmerWheat));

            // 2. Insufficient treasury operating funds
            wheatRec.CurrentStock = 400f;
            mkt.UpdateRecord(wheatRec);
            polity.TreasurySilverDeben = 0.5f;
            mill.OperatingCostDebenPerWeek = 50f;
            mill.ExecuteWeeklyProduction(craft, mkt, null, null, null, polity, storage);
            Assert.That(mill.OperationalStatus, Is.EqualTo(WorkshopOperationalStatus.InsufficientFunds));

            // 3. Storage full cap enforced
            polity.TreasurySilverDeben = 5000f;
            storage.AddStock(CommodityType.CopperOre, storage.CapacityTons - storage.TotalStoredTons);
            mill.ExecuteWeeklyProduction(craft, mkt, null, null, null, polity, storage);
            Assert.That(mill.OperationalStatus, Is.EqualTo(WorkshopOperationalStatus.StorageFull));

            // 4. Aggregated bottleneck collector reports stalled workshops accurately
            var bottlenecks = new List<ProductionBottleneckSnapshot>(8);
            SupplyChainAndBottleneckSystem.CollectLiveBottlenecks(world, 1, bottlenecks);
            Assert.That(bottlenecks.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(bottlenecks[0].Status, Is.EqualTo(WorkshopOperationalStatus.StorageFull));

            // 5. Missing workers check
            storage.TryWithdrawStock(CommodityType.CopperOre, 1000f, out _);
            var unstaffed = new Workshop(999, 1, 1, craft.CraftId, "Unstaffed Kiln");
            unstaffed.ExecuteWeeklyProduction(craft, mkt, null, null, null, polity, storage);
            Assert.That(unstaffed.OperationalStatus, Is.EqualTo(WorkshopOperationalStatus.MissingWorkers));
        }

        [Test]
        public void Test128_UnifiedWorkforce_StrictlyConservesTotalPopulationAcrossAllFocusModes()
        {
            var world = CreateRichWorld();
            var thebes = world.GetSettlement(1);
            var cmds = new CommandProcessor();

            foreach (WorkforceFocusMode mode in Enum.GetValues(typeof(WorkforceFocusMode)))
            {
                var res = cmds.ExecuteCommand(
                    world, new SetWorkforceFocusCommand(10, 1, 1, world.Clock.CurrentDate, 1, (byte)mode));
                Assert.That(res.IsSuccess, Is.True);

                var wf = thebes.Workforce;
                uint summed = wf.Farmers + wf.Laborers + wf.Artisans + wf.Merchants +
                              wf.Soldiers + wf.Officials + wf.Specialists + wf.Priests + wf.Scribes + wf.Unassigned;

                Assert.That(wf.FocusMode, Is.EqualTo(mode));
                Assert.That(wf.TotalWorkforce, Is.EqualTo(thebes.TotalPopulation));
                Assert.That(summed, Is.EqualTo(thebes.TotalPopulation), $"Double-counting or leak detected in mode {mode}");
            }
        }

        [Test]
        public void Test129_PopulationConsequences_MilitaryRecruitmentAndFoodAvailabilityWorkDeterministically()
        {
            var world = CreateRichWorld();
            var cmds = new CommandProcessor();
            var thebes = world.GetSettlement(1);
            var polity = world.GetPolity(1);

            uint initialSoldiers = thebes.Workforce.Soldiers;
            var okRecruit = cmds.ExecuteCommand(
                world, new RecruitSoldiersCommand(11, 1, 1, world.Clock.CurrentDate, 1, 50));
            Assert.That(okRecruit.IsSuccess, Is.True);
            Assert.That(thebes.Workforce.Soldiers, Is.EqualTo(initialSoldiers + 50));

            // Over-levy exceeding settlement population must fail validation cleanly
            var overRecruit = cmds.ExecuteCommand(
                world, new RecruitSoldiersCommand(12, 1, 1, world.Clock.CurrentDate, 1, 10000));
            Assert.That(overRecruit.IsSuccess, Is.False);

            // Annual food surplus with spare housing grows cohort population cleanly
            uint popSurplusStart = thebes.TotalPopulation;
            polity.GranaryGrainTons = 5000f;
            world.Population.ExecuteAnnualDemographicGrowth(world);
            Assert.That(thebes.TotalPopulation, Is.GreaterThan(popSurplusStart), "Abundant grain and housing must grow settlement population.");

            // Extreme famine shrinks cohort population on monthly evaluation
            polity.GranaryGrainTons = 0f;
            var mkt = world.GetMarket(1);
            if (mkt.TryGetRecord(CommodityType.BreadLoaves, out var br)) { br.CurrentStock = 0f; mkt.UpdateRecord(br); }
            uint popBefore = thebes.TotalPopulation;
            world.Population.ExecuteDemographicConsequences(world);
            Assert.That(thebes.TotalPopulation, Is.LessThan(popBefore), "Famine shortage must reduce settlement population.");
        }

        [Test]
        public void Test130_GuidedCargoTrade_DeductsAtDepartureNoTeleportSilverAndPaysOnArrival()
        {
            var world = CreateRichWorld();
            var cmds = new CommandProcessor();
            var polity = world.GetPolity(1);
            var deltaMarket = world.GetMarket(2);

            deltaMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var deltaWheatBefore);
            float treasuryStart = polity.TreasurySilverDeben;
            float granaryStart = polity.GranaryGrainTons;

            var cmd = new DispatchGuidedCargoCommand(
                20, 1, 1, world.Clock.CurrentDate,
                OriginSettlementId: 1, DestinationSettlementId: 2,
                Commodity: CommodityType.GrainEmmerWheat, QuantityTons: 200f,
                Mode: TransportMode.NileRiverBarge, TransitCostDeben: 20f,
                ExpectedSilverRevenueDeben: 490f, RouteRisk01: 0.02f);

            var res = cmds.ExecuteCommand(world, cmd);
            Assert.That(res.IsSuccess, Is.True);
            Assert.That(world.ActiveShipments.Count, Is.EqualTo(1));
            Assert.That(polity.GranaryGrainTons, Is.EqualTo(granaryStart - 200f).Within(0.01f), "Cargo must be deducted immediately.");
            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(treasuryStart - 20f).Within(0.01f), "Silver must NOT be credited before shipment arrives.");

            // Capacity enforcement
            var overweight = cmds.ExecuteCommand(
                world, new DispatchGuidedCargoCommand(21, 1, 1, world.Clock.CurrentDate, 1, 4, CommodityType.GrainEmmerWheat, 200f, TransportMode.PackDonkey, 10f, 300f, 0.05f));
            Assert.That(overweight.IsSuccess, Is.False);

            // Step days until delivery completes (distance 300km at 40km/day = 8 days)
            float silverBeforeTransit = polity.TreasurySilverDeben;
            world.Logistics.ExecuteDailyTransit(world.ActiveShipments, world.MarketsMap, world.Clock.CurrentDate, world.Chronicle, LogisticsEngine.DefaultDailySpeedKm, world.PolitiesMap, world.Trade.Storages);
            Assert.That(world.ActiveShipments.Count, Is.EqualTo(1), "Shipment must still be in transit after Day 1.");

            for (int d = 0; d < 9; d++)
            {
                world.Logistics.ExecuteDailyTransit(world.ActiveShipments, world.MarketsMap, world.Clock.CurrentDate, world.Chronicle, LogisticsEngine.DefaultDailySpeedKm, world.PolitiesMap, world.Trade.Storages);
            }

            Assert.That(world.ActiveShipments.Count, Is.EqualTo(0));
            deltaMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var deltaWheatAfter);
            Assert.That(deltaWheatAfter.CurrentStock, Is.GreaterThan(deltaWheatBefore.CurrentStock), "Cargo must arrive in destination market once.");
            Assert.That(polity.TreasurySilverDeben, Is.GreaterThan(silverBeforeTransit + 400f), "Silver settles on actual delivery.");
        }

        [Test]
        public void Test131_DynamicNileHydrology_AltersMoistureAndRegionalHarvestDeterministically()
        {
            var wDrought = CreateRichWorld(777UL);
            var wFlood = CreateRichWorld(777UL);

            // Verify Year-2 seasonal drought vs high surge via RNG seed/policy contrast
            wDrought.Hydrology.Policy = new HydrologyPolicy(HydrologyRegime.NileAlluvialInundation, 8, 120);
            wFlood.Hydrology.Policy = new HydrologyPolicy(HydrologyRegime.NileAlluvialInundation, 35, 250);

            wDrought.ExecuteSeasonalHydrologyStep(new Game.Time.HistoricalDate(-1249, 1, 1));
            wFlood.ExecuteSeasonalHydrologyStep(new Game.Time.HistoricalDate(-1249, 1, 1));

            wDrought.ExecuteSeasonalHydrologyStep(new Game.Time.HistoricalDate(-1249, 5, 1));
            wFlood.ExecuteSeasonalHydrologyStep(new Game.Time.HistoricalDate(-1249, 5, 1));

            for (int i = 0; i < 6; i++)
            {
                var pD = wDrought.Parcels[i]; pD.GrowthStage = CropGrowthStage.HarvestReady; wDrought.Parcels[i] = pD;
                var pF = wFlood.Parcels[i]; pF.GrowthStage = CropGrowthStage.HarvestReady; wFlood.Parcels[i] = pF;
            }

            float yieldDrought = wDrought.Agriculture.ExecuteHarvest(wDrought.Parcels, wDrought.Crops, wDrought.PolitiesMap, wDrought.SettlementsMap, wDrought.MarketsMap, wDrought.Clock.CurrentDate, null, "Shemu", wDrought.Varieties);
            float yieldFlood = wFlood.Agriculture.ExecuteHarvest(wFlood.Parcels, wFlood.Crops, wFlood.PolitiesMap, wFlood.SettlementsMap, wFlood.MarketsMap, wFlood.Clock.CurrentDate, null, "Shemu", wFlood.Varieties);

            Assert.That(yieldFlood, Is.GreaterThan(yieldDrought), "Abundant Nile moisture & silt must out-yield poor drought flood.");

            // Regional Delta parcels exist in Per-Ramses
            int deltaParcels = 0;
            for (int i = 0; i < wFlood.Parcels.Count; i++)
                if (wFlood.Parcels[i].SettlementId == 2) deltaParcels++;
            Assert.That(deltaParcels, Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void Test132_Construction_ReportsBlockedReasonsConsumesMaterialsAndExpandsStorageOnCompletion()
        {
            var world = CreateRichWorld();
            var proj = world.Monuments.RegisterProject(
                "East Granary Annex", MonumentCategory.Urban, "Municipal Expansion",
                1, 1, 1, ProjectSponsorType.SovereignRuler, world.Clock.CurrentDate,
                complexity: 1.5f, EngineeringDiscipline.StructuralMasonry, 200f, 5f, world.Chronicle);
            proj.CurrentPhase = MonumentProjectPhase.SitePreparation;

            // Missing workers sets MissingWorkers
            world.Monuments.Construction.StepConstruction(proj, world.Monuments.Significance, world.Chronicle, world.Clock.CurrentDate);
            Assert.That(proj.BlockedDelayReason, Is.EqualTo("MissingWorkers"));

            // With workers but zero delivered material -> MissingMaterial
            proj.AssignLabor(LaborCohortType.CorveeFarmer, 100);
            world.Monuments.Construction.StepConstruction(proj, world.Monuments.Significance, world.Chronicle, world.Clock.CurrentDate);
            Assert.That(proj.BlockedDelayReason, Does.StartWith("MissingMaterial:"));

            // Deliver required materials and run to completion -> Granary storage capacity increases (+400t)
            float storageCapBefore = world.Trade.Storages[0].CapacityTons;
            foreach (var kvp in proj.RequiredMaterials)
                proj.DeliverMaterial(kvp.Key, kvp.Value);

            proj.CurrentPhase = MonumentProjectPhase.FinalInspection;
            proj.PhaseProgress = 0.99f;
            proj.TotalProgress = 0.99f;
            world.Monuments.Construction.StepConstruction(proj, world.Monuments.Significance, world.Chronicle, world.Clock.CurrentDate);
            world.Monuments.StepWeekly(world.Clock.CurrentDate, world.SettlementsMap, world.MarketsMap, world.PolitiesMap, world.Health, world.Politics, world.Culture, world.Chronicle, world.Trade);

            Assert.That(proj.CurrentPhase, Is.EqualTo(MonumentProjectPhase.CompletedActive));
            Assert.That(world.Trade.Storages[0].CapacityTons, Is.EqualTo(storageCapBefore + 400f).Within(0.01f));
        }

        [Test]
        public void Test133_SituationScannerAndAdvisor_ReflectProductionBottlenecksAndFloodAnomalies()
        {
            var world = CreateRichWorld();
            var presentation = new CivilizationPresentationRoot();
            presentation.Initialize(world, 1);

            var foundry = FindWorkshop(world, 101);
            foundry.OperationalStatus = WorkshopOperationalStatus.MissingRawMaterials;
            foundry.BlockedReason = "MissingInput:CopperOre";
            world.Hydrology.CurrentFloodSeverity = NileFloodSeverity.LowDrought;
            world.Hydrology.CurrentFloodLevelMeters = 5.7f;

            var situations = new List<EmergentSituation>();
            uint nextId = 1;
            SituationScanner.ScanWorld(world, 1, situations, ref nextId);

            Assert.That(situations.Exists(s => s.Category == SituationCategory.CommercialOpportunity), Is.True);
            Assert.That(situations.Exists(s => s.Category == SituationCategory.NaturalDisasterRecovery), Is.True);

            var briefings = new List<AdvisorBriefing>();
            RoyalAdvisorEvaluator.CollectBriefings(world, presentation, briefings, isRtl: true);
            Assert.That(briefings.Exists(b => b.DedupKey.StartsWith("ws_block_")), Is.True);
            Assert.That(briefings.Exists(b => b.DedupKey.StartsWith("flood_")), Is.True);
        }

        [Test]
        public void Test134_SaveLoadSchemaV3_RoundTripsAndMigratesLegacyV2Cleanly()
        {
            var world = CreateRichWorld();
            var cmds = new CommandProcessor();

            cmds.ExecuteCommand(world, new SetWorkforceFocusCommand(30, 1, 1, world.Clock.CurrentDate, 1, (byte)WorkforceFocusMode.IndustrialProduction));
            cmds.ExecuteCommand(world, new DispatchGuidedCargoCommand(31, 1, 1, world.Clock.CurrentDate, 1, 2, CommodityType.GrainEmmerWheat, 120f, TransportMode.NileRiverBarge, 15f, 300f, 0.03f));
            world.Hydrology.CurrentFloodSeverity = NileFloodSeverity.HighFloodSurge;
            world.Hydrology.CurrentFloodLevelMeters = 9.3f;

            var saveV3 = SaveLoadCoordinator.Save(world);
            Assert.That(saveV3.Version, Is.EqualTo(5));

            var restoredV3 = new SimulationWorld(1UL, world.Clock.CurrentDate);
            SaveLoadCoordinator.Restore(restoredV3, saveV3);

            Assert.That(restoredV3.GetSettlement(1).Workforce.FocusMode, Is.EqualTo(WorkforceFocusMode.IndustrialProduction));
            Assert.That(restoredV3.Hydrology.CurrentFloodSeverity, Is.EqualTo(NileFloodSeverity.HighFloodSurge));
            Assert.That(restoredV3.Hydrology.CurrentFloodLevelMeters, Is.EqualTo(9.3f).Within(0.01f));
            Assert.That(restoredV3.ActiveShipments.Count, Is.EqualTo(1));
            Assert.That(restoredV3.ActiveShipments[0].ExpectedSilverRevenueDeben, Is.EqualTo(300f).Within(0.01f));
            Assert.That(FindWorkshop(restoredV3, 102).AssignedWorkersCount, Is.GreaterThan(0), "Cohort->Workshop link must survive Save/Load.");

            // Explicit backwards-compatible v2 migration check
            saveV3.Version = 2;
            var migratedFromV2 = new SimulationWorld(1UL, world.Clock.CurrentDate);
            SaveLoadCoordinator.Restore(migratedFromV2, saveV3);
            Assert.That(migratedFromV2.Hydrology.CurrentFloodSeverity, Is.EqualTo(NileFloodSeverity.OptimalInundation));
            Assert.That(migratedFromV2.GetSettlement(1).Workforce.FocusMode, Is.EqualTo(WorkforceFocusMode.Balanced));
            Assert.That(migratedFromV2.GetSettlement(1).Workforce.TotalWorkforce, Is.EqualTo(migratedFromV2.GetSettlement(1).TotalPopulation));
        }

        [Test]
        public void Test135_Determinism_DeepSimulationProducesBitIdenticalResultsAcrossSeeds()
        {
            var worldA = CreateRichWorld(9001UL);
            var worldB = CreateRichWorld(9001UL);

            worldA.StepDays(45);
            worldB.StepDays(45);

            Assert.That(worldA.GetPolity(1).TreasurySilverDeben, Is.EqualTo(worldB.GetPolity(1).TreasurySilverDeben).Within(0.0001f));
            Assert.That(worldA.GetPolity(1).GranaryGrainTons, Is.EqualTo(worldB.GetPolity(1).GranaryGrainTons).Within(0.0001f));
            Assert.That(worldA.GetSettlement(1).Workforce.Farmers, Is.EqualTo(worldB.GetSettlement(1).Workforce.Farmers));
            Assert.That(worldA.Workshops[0].LastWeeklyOutputUnits, Is.EqualTo(worldB.Workshops[0].LastWeeklyOutputUnits));
        }
    }
}
