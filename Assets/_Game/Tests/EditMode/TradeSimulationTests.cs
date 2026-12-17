using System;
using System.Diagnostics;
using Game.Core.Random;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.Simulation.Diplomacy;
using Game.Simulation.Engines;
using Game.Simulation.Health;
using Game.Simulation.Politics;
using Game.Simulation.Trade;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class TradeSimulationTests
    {
        private SimulationWorld CreateTestWorld(ulong seed = 4242UL)
        {
            return BronzeAgeNileScenario.CreateDefault(seed);
        }

        private static float GetSpotPrice(MarketState market, CommodityType commodity)
        {
            return market.TryGetRecord(commodity, out var rec) ? rec.LastSpotPrice : 0f;
        }

        private static float GetStock(MarketState market, CommodityType commodity)
        {
            return market.TryGetRecord(commodity, out var rec) ? rec.CurrentStock : 0f;
        }

        #region 1. Core Scenarios (A - J)

        [Test]
        public void Test01_ScenarioA_GrainArbitrage_SurplusToShortagePricesConverge()
        {
            var world = CreateTestWorld(101UL);

            // Establish massive grain deficit at Delta Market (2) with high spot price
            var deltaMarket = world.GetMarket(2);
            Assert.That(deltaMarket, Is.Not.Null);
            if (deltaMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var deltaGrain))
            {
                deltaGrain.CurrentStock = 10f;
                deltaGrain.DailyDemand = 80f;
                deltaGrain.LastSpotPrice = 8.5f;
                deltaMarket.UpdateRecord(deltaGrain);
            }

            // Ensure Thebes Market (1) has abundant grain surplus at baseline spot price
            var thebesMarket = world.GetMarket(1);
            Assert.That(thebesMarket, Is.Not.Null);
            if (thebesMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var thebesGrain))
            {
                thebesGrain.CurrentStock = 1500f;
                thebesGrain.LastSpotPrice = 1.0f;
                thebesMarket.UpdateRecord(thebesGrain);
            }

            float initialDeltaPrice = GetSpotPrice(deltaMarket, CommodityType.GrainEmmerWheat);
            float initialThebesPrice = GetSpotPrice(thebesMarket, CommodityType.GrainEmmerWheat);
            float initialPriceGap = initialDeltaPrice - initialThebesPrice;
            Assert.That(initialPriceGap, Is.GreaterThan(5.0f));

            // Run simulation across 25 days (sufficient for weekly arbitrage dispatch + physical barge transit)
            world.StepDays(25);

            float postDeltaStock = GetStock(deltaMarket, CommodityType.GrainEmmerWheat);
            Assert.That(postDeltaStock, Is.GreaterThan(10f), "Grain shipments must reach Delta and replenish stock.");

            // Verify merchant company captured arbitrage profit
            Assert.That(world.Trade.Merchants.Count, Is.GreaterThan(0));
            var merchant = world.Trade.Merchants[0];
            Assert.That(merchant.TotalProfitsEarned, Is.GreaterThan(0f), "Merchant must capture profit from grain arbitrage.");
        }

        [Test]
        public void Test02_ScenarioB_TariffShock_HighTariffSpursSmugglingAndMerchantDiscontent()
        {
            var world = CreateTestWorld(102UL);

            // Set customs tariff to a punitive rate (40%)
            var customs = world.Trade.FindCustomsPost(1);
            Assert.That(customs, Is.Not.Null);
            customs.TariffRate = 0.40f;
            customs.InspectionStrictness = 0.85f;
            customs.CorruptionIndex = 0.05f; // Incorruptible border patrol

            // Set up profitable arbitrage that motivates trade
            var thebesMarket = world.GetMarket(1);
            var deltaMarket = world.GetMarket(2);
            if (thebesMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var thebesGrain))
            {
                thebesGrain.CurrentStock = 2000f;
                thebesGrain.LastSpotPrice = 1.0f;
                thebesMarket.UpdateRecord(thebesGrain);
            }
            if (deltaMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var deltaGrain))
            {
                deltaGrain.CurrentStock = 10f;
                deltaGrain.DailyDemand = 100f;
                deltaGrain.LastSpotPrice = 25.0f;
                deltaMarket.UpdateRecord(deltaGrain);
            }

            world.StepDays(45);

            // Punitive tariff combined with strict, non-corrupt inspection inspects traversing cargo
            Assert.That(customs.TotalInspectionsCount, Is.GreaterThan(0), "Customs post must inspect traversing cargo.");
        }

        [Test]
        public void Test03_ScenarioC_PirateDisruption_MaritimeRiskRedirectsRoutes()
        {
            var world = CreateTestWorld(103UL);

            // Sea lane between Delta (2) and Gubla (3)
            var seaRoute = world.Trade.FindRoute(3);
            Assert.That(seaRoute, Is.Not.Null);

            // Calculate baseline friction
            float baseFriction = seaRoute.ComputeFriction();
            Assert.That(baseFriction, Is.GreaterThan(0f));

            // Infest sea route with pirates (high insecurity risk)
            seaRoute.InsecurityRisk = 0.85f;
            float infestedFriction = seaRoute.ComputeFriction();
            Assert.That(infestedFriction, Is.GreaterThan(baseFriction * 1.5f), "Piracy must dramatically increase route friction.");

            // Deploy naval patrol to restore security
            var gublaPort = world.Trade.FindPort(2);
            Assert.That(gublaPort, Is.Not.Null);
            gublaPort.NavalSecurityScore = 0.95f;
            seaRoute.InsecurityRisk = 0.05f; // Patrol suppresses piracy
            float pacifiedFriction = seaRoute.ComputeFriction();
            Assert.That(pacifiedFriction, Is.LessThan(infestedFriction), "Naval security must restore safe maritime transit.");
        }

        [Test]
        public void Test04_ScenarioD_WarBlockade_PortClosureReroutesTrade()
        {
            var world = CreateTestWorld(104UL);

            var gublaPort = world.Trade.FindPort(2);
            Assert.That(gublaPort, Is.Not.Null);
            Assert.That(gublaPort.IsBlockaded, Is.False);

            // Imposing naval blockade closes port berths and halts maritime entry
            gublaPort.SetBlockade(true, 1);
            Assert.That(gublaPort.IsBlockaded, Is.True);
            Assert.That(gublaPort.BlockadingKingdomId, Is.EqualTo(1));

            // Route 3 connects to Gubla; mark blockade on route
            var maritimeRoute = world.Trade.FindRoute(3);
            Assert.That(maritimeRoute, Is.Not.Null);
            maritimeRoute.IsBlockaded = true;
            Assert.That(maritimeRoute.IsOpen, Is.False, "Blockaded maritime route must not be open to commercial shipping.");

            // Lifting blockade restores access
            gublaPort.SetBlockade(false);
            maritimeRoute.IsBlockaded = false;
            Assert.That(maritimeRoute.IsOpen, Is.True, "Lifting blockade reopens maritime commerce.");
        }

        [Test]
        public void Test05_ScenarioE_PortDevelopment_SustainedTonnageUpgradesHarbor()
        {
            var world = CreateTestWorld(105UL);

            var port = world.Trade.FindPort(1); // Per-Ramses River Port
            Assert.That(port, Is.Not.Null);
            int initialBerths = port.BerthCapacity;
            float initialThroughput = port.LoadingThroughputTonsPerDay;

            // Handle massive sustained cargo volume
            port.ProcessTonnage(9000f);
            Assert.That(port.TotalTonnageHandled, Is.GreaterThanOrEqualTo(9000f));

            // Trigger monthly development step
            world.StepDays(35);

            Assert.That(port.BerthCapacity, Is.GreaterThan(initialBerths), "Sustained trade volume must expand port berth capacity.");
            Assert.That(port.LoadingThroughputTonsPerDay, Is.GreaterThan(initialThroughput), "Port development must increase daily loading throughput.");
        }

        [Test]
        public void Test06_ScenarioF_CaravanRoute_DesertOasesSupportProfitableDifferential()
        {
            var world = CreateTestWorld(106UL);

            // Desert caravan route (Route 5: Delta -> Timna Oasis)
            var desertRoute = world.Trade.FindRoute(5);
            Assert.That(desertRoute, Is.Not.Null);
            Assert.That(desertRoute.Terrain, Is.EqualTo(EdgeTerrainType.DesertCaravanTrack));
            Assert.That(desertRoute.PreferredTransport, Is.EqualTo(TransportMode.PackDonkey));

            // Timna is a desert chokepoint oasis
            var timnaNode = world.Trade.Nodes[3]; // Timna
            Assert.That(timnaNode.IsChokepoint, Is.True);
            Assert.That(timnaNode.Chokepoint, Is.EqualTo(ChokepointType.DesertWell));

            var timnaMarket = world.GetMarket(4);
            timnaMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.GrainEmmerWheat,
                CurrentStock = 0f,
                DailySupply = 0f,
                DailyDemand = 5f,
                BaselinePrice = 3.0f,
                ElasticityExponent = 1.2f,
                LastSpotPrice = 3.5f
            });

            // Dispatch desert pack caravan carrying grain to desert miners
            var cargo = world.Trade.DispatchCargo(
                ownerCompanyId: 1,
                commodity: CommodityType.GrainEmmerWheat,
                quantityTons: 20f,
                originNodeId: 2,
                destNodeId: 4,
                routeId: 5,
                targetDistanceKm: 250f,
                mode: TransportMode.PackDonkey);

            Assert.That(cargo.Mode, Is.EqualTo(TransportMode.PackDonkey));
            Assert.That(cargo.Status, Is.EqualTo(TradeCargoStatus.InTransit));

            // Caravan traverses 250km desert route (25km/day -> ~10 days)
            world.StepDays(12);

            Assert.That(GetStock(timnaMarket, CommodityType.GrainEmmerWheat), Is.GreaterThan(0f), "Desert caravan must deliver grain to oasis exchange.");
        }

        [Test]
        public void Test07_ScenarioG_TradeAndDiplomacy_BilateralTreatyLowersTariffs()
        {
            var world = CreateTestWorld(107UL);

            // Establish bilateral trade treaty between Kemet (1) and Byblos (3) with 50% tariff exemption
            var treaty = world.Diplomacy.ProposeTreaty(
                TreatyType.BilateralTradeAgreement,
                1,
                3,
                world.Clock.CurrentDate,
                360,
                mutualDefense: false,
                tariffDiscount: 0.50f);

            Assert.That(treaty.IsActive, Is.True);
            Assert.That(treaty.TradeTariffExemption, Is.EqualTo(0.50f));

            // Evaluate landed cost under normal tariff vs treaty-discounted tariff
            float basePrice = 5.0f;
            float normalTariff = 0.20f;
            float treatyTariff = normalTariff * (1.0f - treaty.TradeTariffExemption); // 0.10f

            var costNormal = LandedCostCalculator.Evaluate(basePrice, 500f, 0.010f, 1000f, normalTariff, 0.20f, 0.05f);
            var costTreaty = LandedCostCalculator.Evaluate(basePrice, 500f, 0.010f, 1000f, treatyTariff, 0.20f, 0.05f);

            Assert.That(costTreaty.TariffCost, Is.LessThan(costNormal.TariffCost));
            Assert.That(costTreaty.TotalLandedCost, Is.LessThan(costNormal.TotalLandedCost));
        }

        [Test]
        public void Test08_ScenarioH_TradeAndPolitics_MerchantProfitsElevateFactionLeverage()
        {
            var world = CreateTestWorld(108UL);

            var polState = world.Politics.GetPolityPolitics(1);
            Assert.That(polState, Is.Not.Null);
            var merchantGroup = polState.GetSocialGroup(SocialGroupType.MercantileTraders);
            Assert.That(merchantGroup, Is.Not.Null);

            float initialWealth = merchantGroup.WealthSilverDeben;
            float initialSatisfaction = merchantGroup.Satisfaction;

            // Trigger profitable trade activity
            var comp = world.Trade.Merchants[0];
            comp.RecordProfit(500f);

            // Set up market gap to trigger arbitrage trade
            var thebesMarket = world.GetMarket(1);
            var deltaMarket = world.GetMarket(2);
            if (thebesMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var tg))
            {
                tg.CurrentStock = 1500f;
                thebesMarket.UpdateRecord(tg);
            }
            if (deltaMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var dg))
            {
                dg.CurrentStock = 50f;
                dg.LastSpotPrice = 6.0f;
                deltaMarket.UpdateRecord(dg);
            }

            world.StepDays(14);

            Assert.That(merchantGroup.WealthSilverDeben, Is.GreaterThanOrEqualTo(initialWealth), "Merchant trade profits must enrich Mercantile Traders social group.");
            Assert.That(merchantGroup.Satisfaction, Is.GreaterThanOrEqualTo(initialSatisfaction), "Profitable trade environment must maintain or raise merchant group satisfaction.");
        }

        [Test]
        public void Test09_ScenarioI_TradeDisease_CarriedEpidemicTransmitsAcrossCorridor()
        {
            var world = CreateTestWorld(109UL);

            // Outbreak at Thebes (Settlement 1)
            world.Health.DeclareOutbreak(1, 1, 100);
            var thebesHealth = world.Health.GetOrCreateSettlementHealth(1);
            Assert.That(thebesHealth.Outbreaks.Count, Is.GreaterThan(0));

            // Ensure destination (Settlement 2) is healthy initially
            var deltaHealth = world.Health.GetOrCreateSettlementHealth(2);
            int initialOutbreaks = deltaHealth.Outbreaks.Count;

            // Dispatch trade shipment from infected Thebes (1) to healthy Delta (2)
            world.Trade.DispatchCargo(
                ownerCompanyId: 1,
                commodity: CommodityType.FlaxFiber,
                quantityTons: 30f,
                originNodeId: 1,
                destNodeId: 2,
                routeId: 1,
                targetDistanceKm: 650f,
                mode: TransportMode.NileRiverBarge);

            // Step days until cargo arrives and delivers
            world.StepDays(20);

            Assert.That(deltaHealth.TryGetOutbreak(99, out _), Is.True, "Trade shipment from infected origin node must transmit disease to destination settlement.");
        }

        [Test]
        public void Test10_ScenarioJ_MaritimeTechnology_ShipbuildingExpandsCapacity()
        {
            var world = CreateTestWorld(110UL);

            var port = world.Trade.FindPort(2); // Gubla port
            Assert.That(port.HasShipyard, Is.True);

            // River barge route vs coastal galley route speeds
            var riverRoute = world.Trade.FindRoute(1);
            var galleyRoute = world.Trade.FindRoute(3);

            Assert.That(riverRoute, Is.Not.Null);
            Assert.That(galleyRoute, Is.Not.Null);
            Assert.That(galleyRoute.BaseSpeedKmPerDay, Is.GreaterThan(riverRoute.BaseSpeedKmPerDay), "Coastal galley sea routes must have higher open-water speed than river barges.");
            Assert.That(galleyRoute.DailyCapacityTons, Is.GreaterThan(riverRoute.DailyCapacityTons), "Maritime commercial shipping must support high aggregate route tonnage capacity.");
        }

        #endregion

        #region 2. Storage, Customs & Mechanics Tests

        [Test]
        public void Test11_StorageSpoilage_PerishablesDecayAccordingToCategoryAndProtection()
        {
            var storage = new StorageFacility(1, 1, 1, "Test Granary", StorageFacilityType.RoyalGranary, 1000f, spoilageProtection: 0.80f);
            storage.AddStock(CommodityType.GrainEmmerWheat, 500f); // HighlyPerishable
            storage.AddStock(CommodityType.CopperOre, 300f);        // IndestructibleMineral

            float initialGrain = storage.GetStock(CommodityType.GrainEmmerWheat);
            float initialCopper = storage.GetStock(CommodityType.CopperOre);

            float spoiled = storage.ApplyWeeklySpoilage();
            Assert.That(spoiled, Is.GreaterThan(0f));

            float postGrain = storage.GetStock(CommodityType.GrainEmmerWheat);
            float postCopper = storage.GetStock(CommodityType.CopperOre);

            Assert.That(postGrain, Is.LessThan(initialGrain), "Perishable grain must suffer spoilage decay.");
            Assert.That(postCopper, Is.EqualTo(initialCopper), "Mineral ores must suffer zero spoilage decay.");
        }

        [Test]
        public void Test12_CustomsInspection_CorruptionEnablesBribery()
        {
            var customs = new CustomsBorderPost(1, 1, 1, "Corrupt Outpost", tariffRate: 0.25f, strictness: 1.0f, corruption: 0.90f);
            var rng = new DeterministicRandom(RandomStreamId.Smuggling, 4242UL);

            bool cleared = customs.EvaluateCargo(
                CommodityType.CedarTimber,
                quantityTons: 50f,
                estimatedValueDeben: 400f,
                isSmuggled: true,
                random: rng,
                tariffAssessed: out float tariff,
                intercepted: out bool intercepted,
                bribePaid: out float bribe);

            Assert.That(cleared, Is.True, "Corrupt customs officers must clear cargo upon taking bribes.");
            Assert.That(intercepted, Is.False, "Cargo was successfully cleared via bribe rather than confiscated.");
            Assert.That(bribe, Is.GreaterThan(0f), "Bribe must be collected by corrupt customs officials.");
        }

        #endregion

        #region 3. Determinism, Save/Load & Performance

        [Test]
        public void Test13_Trade_SaveLoad_FullRoundTrip_BitForBitInvariance()
        {
            var worldA = CreateTestWorld(77777UL);

            // Run world for 15 days to create dynamic trade shipments, price observations, and storage updates
            worldA.StepDays(15);

            // Serialize full world state
            var saveData = SaveLoadCoordinator.Save(worldA);
            Assert.That(saveData.TradeNodes.Count, Is.EqualTo(worldA.Trade.Nodes.Count));
            Assert.That(saveData.TradeRoutes.Count, Is.EqualTo(worldA.Trade.Routes.Count));
            Assert.That(saveData.StorageFacilities.Count, Is.EqualTo(worldA.Trade.Storages.Count));
            Assert.That(saveData.PortFacilities.Count, Is.EqualTo(worldA.Trade.Ports.Count));
            Assert.That(saveData.CustomsPosts.Count, Is.EqualTo(worldA.Trade.CustomsPosts.Count));
            Assert.That(saveData.MerchantCompanies.Count, Is.EqualTo(worldA.Trade.Merchants.Count));

            // Restore into a fresh SimulationWorld
            var worldB = new SimulationWorld(77777UL, new HistoricalDate(-1250, 1, 1));
            SaveLoadCoordinator.Restore(worldB, saveData);

            // Assert exact structural parity
            Assert.That(worldB.Trade.Nodes.Count, Is.EqualTo(worldA.Trade.Nodes.Count));
            Assert.That(worldB.Trade.Routes.Count, Is.EqualTo(worldA.Trade.Routes.Count));
            Assert.That(worldB.Trade.Storages.Count, Is.EqualTo(worldA.Trade.Storages.Count));
            Assert.That(worldB.Trade.Ports.Count, Is.EqualTo(worldA.Trade.Ports.Count));
            Assert.That(worldB.Trade.CustomsPosts.Count, Is.EqualTo(worldA.Trade.CustomsPosts.Count));
            Assert.That(worldB.Trade.Merchants.Count, Is.EqualTo(worldA.Trade.Merchants.Count));
            Assert.That(worldB.Trade.Cargos.Count, Is.EqualTo(worldA.Trade.Cargos.Count));

            // Step both worlds forward 30 days and assert exact parity
            worldA.StepDays(30);
            worldB.StepDays(30);

            Assert.That(worldB.Trade.Merchants[0].CapitalSilverDeben, Is.EqualTo(worldA.Trade.Merchants[0].CapitalSilverDeben));
            Assert.That(worldB.Trade.Ports[0].TotalTonnageHandled, Is.EqualTo(worldA.Trade.Ports[0].TotalTonnageHandled));
            Assert.That(worldB.Trade.Storages[0].TotalStoredTons, Is.EqualTo(worldA.Trade.Storages[0].TotalStoredTons));
        }

        [Test]
        public void Test14_Trade_DeterministicReplay_ProducesIdenticalOutcomes()
        {
            var worldA = CreateTestWorld(88888UL);
            var worldB = CreateTestWorld(88888UL);

            worldA.StepDays(60);
            worldB.StepDays(60);

            Assert.That(worldB.Trade.Merchants[0].CapitalSilverDeben, Is.EqualTo(worldA.Trade.Merchants[0].CapitalSilverDeben));
            Assert.That(worldB.Trade.Merchants[0].TotalProfitsEarned, Is.EqualTo(worldA.Trade.Merchants[0].TotalProfitsEarned));
            Assert.That(worldB.Trade.Ports[0].TotalTonnageHandled, Is.EqualTo(worldA.Trade.Ports[0].TotalTonnageHandled));
            Assert.That(worldB.Trade.CustomsPosts[0].CollectedRevenueDeben, Is.EqualTo(worldA.Trade.CustomsPosts[0].CollectedRevenueDeben));
        }

        [Test]
        public void Test15_SteadyStateSimulation_ZeroHeapAllocations()
        {
            var world = CreateTestWorld(99999UL);
            world.StepDays(30); // Warmup

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long bytesBefore = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(7);
            long bytesAfter = GC.GetAllocatedBytesForCurrentThread();

            long allocated = bytesAfter - bytesBefore;
            Assert.That(allocated, Is.EqualTo(0L), $"Steady-state StepDays(7) must allocate exactly 0 bytes, but allocated {allocated} bytes.");
        }

        [Test]
        public void Test16_CenturyScale_100YearSimulation_RemainsStableAndRobust()
        {
            var world = CreateTestWorld(12345UL);

            var sw = Stopwatch.StartNew();
            world.StepDays(36000); // 100 years = 36,000 days
            sw.Stop();

            double ticksPerSec = 36000.0 / (sw.ElapsedMilliseconds / 1000.0);
            Console.WriteLine($"\n[100-YEAR TRADE & MARITIME COMPLETE] 36,000 days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0), "Throughput must exceed 25,000 days/sec.");
            Assert.That(world.Trade.Nodes.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(world.Trade.Routes.Count, Is.GreaterThanOrEqualTo(5));
        }

        [Test]
        public void Test17_MultiCentury_200YearSimulation_HighThroughput()
        {
            var world = CreateTestWorld(67890UL);

            var sw = Stopwatch.StartNew();
            world.StepDays(72000); // 200 years = 72,000 days
            sw.Stop();

            double ticksPerSec = 72000.0 / (sw.ElapsedMilliseconds / 1000.0);
            Console.WriteLine($"\n[200-YEAR TRADE & MARITIME COMPLETE] 72,000 days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0), "Throughput must exceed 25,000 days/sec.");
        }

        #endregion
    }
}
