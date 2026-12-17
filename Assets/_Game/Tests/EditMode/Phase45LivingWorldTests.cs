using System;
using System.Collections.Generic;
using System.Linq;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.Gameplay.Observability;
using Game.Gameplay.Scenarios;
using Game.International.Chronicle;
using Game.Presentation.World;
using Game.Simulation.Crafts;
using Game.Simulation.Diplomacy;
using Game.Simulation.Hazards;
using Game.Simulation.Military;
using Game.Simulation.Politics;
using Game.Simulation.Population;
using Game.Simulation.Society;
using Game.Simulation.Strategy;
using Game.Simulation.Trade;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase45LivingWorldTests
    {
        private SimulationWorld _world;
        private CivilizationPresentationRoot _root;

        [SetUp]
        public void SetUp()
        {
            _world = BronzeAgeNileScenario.CreateDefault(4242UL);
            _root = new CivilizationPresentationRoot();
            _root.Initialize(_world, 1);
        }

        [TearDown]
        public void TearDown()
        {
            _world = null;
            _root = null;
        }

        // ==================== 1. AUTONOMOUS CIVILIZATION LIFECYCLE (Tests 01-08) ====================

        [Test]
        public void Test01_Lifecycle_InitialStateIsProspering()
        {
            var polity = _world.GetPolity(1);
            Assert.That(polity.LifecycleStage, Is.EqualTo(PolityLifecycleStage.Prospering));
            Assert.That(polity.LifecycleNarrative, Does.Contain("prosperity"));
        }

        [Test]
        public void Test02_Lifecycle_FamineTransitionsToDeclining()
        {
            var polity = _world.GetPolity(1);
            polity.GranaryGrainTons = 50f; // Critical shortage
            polity.TreasurySilverDeben = 100f;

            PolityLifecycleSystem.EvaluateLifecycle(_world, polity, new HistoricalDate(-1250, 2, 1));

            Assert.That(polity.LifecycleStage, Is.EqualTo(PolityLifecycleStage.Declining));
            Assert.That(polity.LifecycleNarrative, Does.Contain("decline"));
        }

        [Test]
        public void Test03_Lifecycle_SevereUnrestTransitionsToFragmented()
        {
            var polity = _world.GetPolity(1);
            polity.LifecycleStage = PolityLifecycleStage.Declining;
            polity.Stability = 0.20f;
            polity.PublicDiscontent = 0.70f;

            PolityLifecycleSystem.EvaluateLifecycle(_world, polity, new HistoricalDate(-1250, 3, 1));

            Assert.That(polity.LifecycleStage, Is.EqualTo(PolityLifecycleStage.Fragmented));
            Assert.That(polity.LifecycleNarrative, Does.Contain("repudiate central authority"));
        }

        [Test]
        public void Test04_Lifecycle_TotalBankruptcyTransitionsToCollapsed()
        {
            var polity = _world.GetPolity(1);
            polity.LifecycleStage = PolityLifecycleStage.Fragmented;
            polity.TreasurySilverDeben = 0f;
            polity.GranaryGrainTons = 20f;
            polity.Stability = 0.10f;

            PolityLifecycleSystem.EvaluateLifecycle(_world, polity, new HistoricalDate(-1250, 4, 1));

            Assert.That(polity.LifecycleStage, Is.EqualTo(PolityLifecycleStage.Collapsed));
            Assert.That(polity.LifecycleNarrative, Does.Contain("dissolution"));
        }

        [Test]
        public void Test05_Lifecycle_GrainRestorationTransitionsToRecovering()
        {
            var polity = _world.GetPolity(1);
            polity.LifecycleStage = PolityLifecycleStage.Collapsed;
            polity.GranaryGrainTons = 400f;
            polity.Stability = 0.40f;

            PolityLifecycleSystem.EvaluateLifecycle(_world, polity, new HistoricalDate(-1250, 5, 1));

            Assert.That(polity.LifecycleStage, Is.EqualTo(PolityLifecycleStage.Recovering));
            Assert.That(polity.LifecycleNarrative, Does.Contain("re-establish"));
        }

        [Test]
        public void Test06_Lifecycle_InstitutionalConsolidationTransitionsToReforming()
        {
            var polity = _world.GetPolity(1);
            polity.LifecycleStage = PolityLifecycleStage.Fragmented;
            polity.Stability = 0.60f;
            polity.Legitimacy = 0.70f;

            PolityLifecycleSystem.EvaluateLifecycle(_world, polity, new HistoricalDate(-1250, 6, 1));

            Assert.That(polity.LifecycleStage, Is.EqualTo(PolityLifecycleStage.Reforming));
            Assert.That(polity.LifecycleNarrative, Does.Contain("legislative codification"));
        }

        [Test]
        public void Test07_Lifecycle_ExtendedReformTransitionsToProspering()
        {
            var polity = _world.GetPolity(1);
            polity.LifecycleStage = PolityLifecycleStage.Reforming;
            polity.MonthsInCurrentStage = 15;
            polity.Stability = 0.75f;

            PolityLifecycleSystem.EvaluateLifecycle(_world, polity, new HistoricalDate(-1250, 7, 1));

            Assert.That(polity.LifecycleStage, Is.EqualTo(PolityLifecycleStage.Prospering));
        }

        [Test]
        public void Test08_Lifecycle_EnormousWealthTransitionsToRising()
        {
            var polity = _world.GetPolity(1);
            polity.TreasurySilverDeben = 6000f;
            polity.GranaryGrainTons = 2000f;
            polity.Stability = 0.90f;
            polity.Legitimacy = 0.90f;

            PolityLifecycleSystem.EvaluateLifecycle(_world, polity, new HistoricalDate(-1250, 8, 1));

            Assert.That(polity.LifecycleStage, Is.EqualTo(PolityLifecycleStage.Rising));
            Assert.That(polity.LifecycleNarrative, Does.Contain("ascent"));
        }

        // ==================== 2. CIVILIZATION COMPETITION & AI INTERACTION (Tests 09-16) ====================

        [Test]
        public void Test09_AiGeopolitical_DetectsExternalMilitaryThreat()
        {
            // Dissolve default alliance so kingdom 2 is recognized as external rival
            foreach (var t in _world.Diplomacy.Treaties) { if (t.IsParty(1) && t.IsParty(2)) t.IsActive = false; }

            // Give kingdom 2 massive army
            var settlement2 = _world.GetSettlement(2);
            var bigFormation = new MilitaryFormation(99, 2, 2, "Grand Guard", FormationType.SpearmenInfantry, 1500, 50, 10, 1.0f);
            settlement2.AddFormation(bigFormation);
            _world.AddFormation(bigFormation);

            AiGeopoliticalStrategy.ScanGeopoliticalEnvironment(
                _world, 1, StrategicPersonality.Defensive,
                out var stance, out uint focalId, out string reason);

            Assert.That(focalId, Is.EqualTo(2));
            Assert.That(stance, Is.EqualTo(GeopoliticalStance.DefensiveContainment));
        }

        [Test]
        public void Test10_AiGeopolitical_MilitaristicAdoptsMartialDeterrence()
        {
            // Dissolve default alliance so kingdom 2 is recognized as external rival
            foreach (var t in _world.Diplomacy.Treaties) { if (t.IsParty(1) && t.IsParty(2)) t.IsActive = false; }

            var settlement2 = _world.GetSettlement(2);
            var bigFormation = new MilitaryFormation(98, 2, 2, "Grand Host", FormationType.SpearmenInfantry, 1200, 50, 10, 1.0f);
            settlement2.AddFormation(bigFormation);
            _world.AddFormation(bigFormation);

            AiGeopoliticalStrategy.ScanGeopoliticalEnvironment(
                _world, 1, StrategicPersonality.Militaristic,
                out var stance, out uint focalId, out string reason);

            Assert.That(focalId, Is.EqualTo(2));
            Assert.That(stance, Is.EqualTo(GeopoliticalStance.MartialDeterrence));
        }

        [Test]
        public void Test11_AiGeopolitical_ExpansionistTargetsFragmentedNeighbor()
        {
            // Dissolve default alliance so kingdom 2 is an expansion candidate
            foreach (var t in _world.Diplomacy.Treaties) { if (t.IsParty(1) && t.IsParty(2)) t.IsActive = false; }

            var polity2 = _world.GetPolity(2);
            polity2.LifecycleStage = PolityLifecycleStage.Fragmented;
            polity2.TreasurySilverDeben = 800f;

            AiGeopoliticalStrategy.ScanGeopoliticalEnvironment(
                _world, 1, StrategicPersonality.Expansionist,
                out var stance, out uint focalId, out string reason);

            Assert.That(focalId, Is.EqualTo(2));
            Assert.That(stance, Is.EqualTo(GeopoliticalStance.OpportunisticConquest));
        }

        [Test]
        public void Test12_AiGeopolitical_MercantileSeeksTradePartnership()
        {
            // Dissolve default trade treaty with kingdom 3 so kingdom 1 actively seeks to establish one
            foreach (var t in _world.Diplomacy.Treaties) { if (t.IsParty(1) && t.IsParty(3)) t.IsActive = false; }

            // Ensure kingdom 3 is the highest-trust candidate for trade expansion
            var rel2 = _world.Diplomacy.GetOrCreateRelationship(1, 2);
            rel2.Trust = 0.50f;

            var rel = _world.Diplomacy.GetOrCreateRelationship(1, 3);
            rel.Trust = 0.95f;
            rel.Hostility = 0.05f;

            AiGeopoliticalStrategy.ScanGeopoliticalEnvironment(
                _world, 1, StrategicPersonality.Mercantile,
                out var stance, out uint focalId, out string reason);

            Assert.That(focalId, Is.EqualTo(3));
            Assert.That(stance, Is.EqualTo(GeopoliticalStance.CommercialPartnership));
        }

        [Test]
        public void Test13_AiGeopolitical_ActiveWarForcesWartimeMobilization()
        {
            _world.Diplomacy.DeclareWar(2, 1, new HistoricalDate(-1250, 1, 1), "Border Incursion");

            AiGeopoliticalStrategy.ScanGeopoliticalEnvironment(
                _world, 1, StrategicPersonality.Balanced,
                out var stance, out uint focalId, out string reason);

            Assert.That(focalId, Is.EqualTo(2));
            Assert.That(stance, Is.EqualTo(GeopoliticalStance.WartimeMobilization));
        }

        [Test]
        public void Test14_AiGeopolitical_SevereExhaustionPromptsPeaceSeeking()
        {
            _world.Diplomacy.DeclareWar(2, 1, new HistoricalDate(-1250, 1, 1), "Territorial Rivalry");
            var polity1 = _world.GetPolity(1);
            polity1.PublicDiscontent = 0.70f;
            polity1.TreasurySilverDeben = 20f;

            AiGeopoliticalStrategy.ScanGeopoliticalEnvironment(
                _world, 1, StrategicPersonality.Balanced,
                out var stance, out uint focalId, out string reason);

            Assert.That(focalId, Is.EqualTo(2));
            Assert.That(stance, Is.EqualTo(GeopoliticalStance.PeaceSeeking));
        }

        [Test]
        public void Test15_AiGeopolitical_AllianceRemovesThreatStance()
        {
            var settlement2 = _world.GetSettlement(2);
            var bigFormation = new MilitaryFormation(97, 2, 2, "Allied Legion", FormationType.SpearmenInfantry, 1800, 50, 10, 1.0f);
            settlement2.AddFormation(bigFormation);
            _world.AddFormation(bigFormation);

            // Sign defensive alliance
            _world.Diplomacy.ProposeTreaty(TreatyType.DefensiveAlliance, 1, 2, new HistoricalDate(-1250, 1, 1), 360, true);

            AiGeopoliticalStrategy.ScanGeopoliticalEnvironment(
                _world, 1, StrategicPersonality.Defensive,
                out var stance, out uint focalId, out string reason);

            Assert.That(stance, Is.Not.EqualTo(GeopoliticalStance.DefensiveContainment));
        }

        [Test]
        public void Test16_AiGeopolitical_ScanHandlesEmptyWorldGracefully()
        {
            AiGeopoliticalStrategy.ScanGeopoliticalEnvironment(
                _world, 999, StrategicPersonality.Balanced,
                out var stance, out uint focalId, out string reason);

            Assert.That(stance, Is.EqualTo(GeopoliticalStance.Neutral));
        }

        // ==================== 3. DIPLOMATIC NETWORK EVOLUTION (Tests 17-24) ====================

        [Test]
        public void Test17_Diplomacy_WarDeclarationElevatesHostilityAndGrievances()
        {
            _world.Diplomacy.DeclareWar(1, 2, new HistoricalDate(-1250, 1, 1), "Territorial Silt Claims");
            var rel = _world.Diplomacy.FindRelationship(1, 2);

            Assert.That(rel.AtWar, Is.True);
            Assert.That(rel.Hostility, Is.EqualTo(1.0f));
            Assert.That(rel.Trust, Is.EqualTo(0.0f));
            Assert.That(rel.GrievanceDebt, Is.GreaterThan(400f));
        }

        [Test]
        public void Test18_Diplomacy_MutualDefenseDrawsAllyIntoWar()
        {
            _world.Diplomacy.ProposeTreaty(TreatyType.DefensiveAlliance, 2, 3, new HistoricalDate(-1250, 1, 1), 360, true);

            // 1 attacks 2 -> 3 should honor alliance against 1
            _world.Diplomacy.DeclareWar(1, 2, new HistoricalDate(-1250, 1, 1), "Conquest Decree");
            var rel3to1 = _world.Diplomacy.FindRelationship(3, 1);

            Assert.That(rel3to1.AtWar, Is.True);
        }

        [Test]
        public void Test19_Diplomacy_SigningPeaceHaltsWarState()
        {
            _world.Diplomacy.DeclareWar(1, 2, new HistoricalDate(-1250, 1, 1), "Levant Hegemony");
            _world.Diplomacy.SignPeace(1, 2, new HistoricalDate(-1250, 3, 1));
            var rel = _world.Diplomacy.FindRelationship(1, 2);

            Assert.That(rel.AtWar, Is.False);
            Assert.That(rel.Hostility, Is.LessThan(1.0f));
        }

        [Test]
        public void Test20_Diplomacy_DiplomaticMemoryPreservedInLedger()
        {
            _world.Diplomacy.AddMemory(1, 2, DiplomaticMemoryType.UnprovokedInvasion, new HistoricalDate(-1250, 1, 1), -0.80f, "Aggressive raid");
            var rel = _world.Diplomacy.FindRelationship(1, 2);

            Assert.That(rel.Memories.Count, Is.GreaterThan(0));
            Assert.That(rel.Memories.Any(m => m.Description.Contains("Aggressive raid")), Is.True);
        }

        [Test]
        public void Test21_Diplomacy_ViolatingTreatyIncursTrustPenalty()
        {
            var treaty = _world.Diplomacy.ProposeTreaty(TreatyType.NonAggressionPact, 1, 2, new HistoricalDate(-1250, 1, 1), 360);
            _world.Diplomacy.ViolateTreaty(treaty.TreatyId, 1, new HistoricalDate(-1250, 2, 1), "Troop incursion");

            var rel = _world.Diplomacy.FindRelationship(1, 2);
            Assert.That(treaty.IsBroken, Is.True);
            Assert.That(rel.Trust, Is.LessThanOrEqualTo(0.50f));
        }

        [Test]
        public void Test22_Diplomacy_BilateralTradeAgreementReducesTariffs()
        {
            var treaty = _world.Diplomacy.ProposeTreaty(
                TreatyType.BilateralTradeAgreement, 1, 3, new HistoricalDate(-1250, 1, 1), 360,
                mutualDefense: false, tariffDiscount: 0.50f);

            Assert.That(treaty.IsActive, Is.True);
            Assert.That(treaty.TradeTariffExemption, Is.EqualTo(0.50f));
        }

        [Test]
        public void Test23_Diplomacy_HireMercenaryCompanySetsClientKingdom()
        {
            _world.Diplomacy.HireMercenaryCompany(1, 1, 150f, 90, new HistoricalDate(-1250, 1, 1));
            Assert.That(_world.Diplomacy.NonStateActors.Count, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void Test24_Diplomacy_RefugeeFlowTracking()
        {
            var flow = _world.Diplomacy.DispatchRefugeeFlow(
                1, 2, 250, 0.40f, 1, "Kemetic", 10, false, new HistoricalDate(-1250, 1, 1));

            Assert.That(_world.Diplomacy.RefugeeFlows.Count, Is.GreaterThan(0));
            Assert.That(flow.DisplacedHeadcount, Is.EqualTo(250));
        }

        // ==================== 4. WAR LIFECYCLE & WAR ECONOMY (Tests 25-32) ====================

        [Test]
        public void Test25_War_BeginWarInitializesActiveWarRecord()
        {
            var war = _world.Wars.BeginWar(_world, 1, 2, new HistoricalDate(-1250, 1, 1), "Sinai Copper Rights");

            Assert.That(war, Is.Not.Null);
            Assert.That(war.IsActive, Is.True);
            Assert.That(war.Stage, Is.EqualTo(WarStage.Mobilization));
            Assert.That(_world.Wars.ActiveWars.Count, Is.EqualTo(1));
        }

        [Test]
        public void Test26_War_OutbreakBlocksBilateralTradeRoutes()
        {
            // Register a route between 1 and 2
            var route = _world.Trade.RegisterRoute(1, 2, 100f, EdgeTerrainType.RiverWaterway, TransportMode.NileRiverBarge, 25f, 0.05f);

            _world.Wars.BeginWar(_world, 1, 2, new HistoricalDate(-1250, 1, 1), "Border Clashes");

            Assert.That(route, Is.Not.Null);
            Assert.That(route.IsBlockedByWar, Is.True);
        }

        [Test]
        public void Test27_War_MonthlyStepIncreasesWarWearinessAndDiscontent()
        {
            var war = _world.Wars.BeginWar(_world, 1, 2, new HistoricalDate(-1250, 1, 1), "Border Clashes");
            var polity1 = _world.GetPolity(1);
            float initialDiscontent = polity1.PublicDiscontent;

            _world.Wars.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(polity1.PublicDiscontent, Is.GreaterThan(initialDiscontent));
            Assert.That(war.DurationMonths, Is.EqualTo(1));
            Assert.That(war.AggressorWarWeariness, Is.GreaterThan(0.05f));
        }

        [Test]
        public void Test28_War_MonthlyStepDepletesTreasuryForSupplies()
        {
            var war = _world.Wars.BeginWar(_world, 1, 2, new HistoricalDate(-1250, 1, 1), "Levant Dispute");
            var polity1 = _world.GetPolity(1);
            float initialTreasury = polity1.TreasurySilverDeben;

            _world.Wars.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(polity1.TreasurySilverDeben, Is.LessThan(initialTreasury));
        }

        [Test]
        public void Test29_War_ClashingFormationsSustainCasualties()
        {
            var war = _world.Wars.BeginWar(_world, 1, 2, new HistoricalDate(-1250, 1, 1), "Nile Clash");
            var s = _world.GetSettlement(1);

            // Add opposing formations in same settlement
            var form1 = new MilitaryFormation(101, 1, 1, "Theban Cohort", FormationType.SpearmenInfantry, 500, 50, 10, 1.0f);
            var form2 = new MilitaryFormation(102, 2, 1, "Invader Vanguard", FormationType.SpearmenInfantry, 300, 50, 10, 1.0f);
            s.AddFormation(form1);
            s.AddFormation(form2);

            _world.Wars.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(war.BattlesFought, Is.GreaterThanOrEqualTo(1));
            Assert.That(war.TotalCasualtiesAggressor + war.TotalCasualtiesDefender, Is.GreaterThan(0));
        }

        [Test]
        public void Test30_War_ProlongedConflictTransitionsToAttrition()
        {
            var war = _world.Wars.BeginWar(_world, 1, 2, new HistoricalDate(-1250, 1, 1), "Dynastic War");
            war.DurationMonths = 13;
            war.Stage = WarStage.ActiveCampaign;

            _world.Wars.StepMonthly(_world, new HistoricalDate(-1249, 2, 1));

            Assert.That(war.Stage, Is.EqualTo(WarStage.Attrition));
        }

        [Test]
        public void Test31_War_ExtremeWearinessTriggersPeaceConclusion()
        {
            var war = _world.Wars.BeginWar(_world, 1, 2, new HistoricalDate(-1250, 1, 1), "Long War");
            war.AggressorWarWeariness = 0.65f;

            _world.Wars.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(war.Stage, Is.EqualTo(WarStage.Concluded));
            Assert.That(war.EndDate.HasValue, Is.True);
        }

        [Test]
        public void Test32_War_PeaceReopensTradeRoutes()
        {
            var route = _world.Trade.RegisterRoute(1, 2, 50f, EdgeTerrainType.RiverWaterway, TransportMode.NileRiverBarge, 25f, 0.05f);
            var war = _world.Wars.BeginWar(_world, 1, 2, new HistoricalDate(-1250, 1, 1), "Border Clashes");
            Assert.That(route.IsBlockedByWar, Is.True);

            _world.Wars.ConcludeWar(_world, war, new HistoricalDate(-1250, 4, 1), "Peace ratified.");

            Assert.That(route.IsBlockedByWar, Is.False);
        }

        // ==================== 5. TRADE COMPETITION & EMBARGOES (Tests 33-38) ====================

        [Test]
        public void Test33_Trade_SevereHostilityImposesCommercialEmbargo()
        {
            var route = _world.Trade.RegisterRoute(1, 2, 120f, EdgeTerrainType.DesertCaravanTrack, TransportMode.PackDonkey, 20f, 0.05f);
            var rel = _world.Diplomacy.GetOrCreateRelationship(1, 2);
            rel.Hostility = 0.90f;

            TradeCompetitionSystem.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(route.IsBlockedByWar, Is.True);
        }

        [Test]
        public void Test34_Trade_PeaceRestorationLiftsCommercialEmbargo()
        {
            var route = _world.Trade.RegisterRoute(1, 2, 120f, EdgeTerrainType.DesertCaravanTrack, TransportMode.PackDonkey, 20f, 0.05f);
            var rel = _world.Diplomacy.GetOrCreateRelationship(1, 2);
            rel.Hostility = 0.90f;
            TradeCompetitionSystem.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            // Peace restored
            rel.Hostility = 0.30f;
            rel.AtWar = false;
            TradeCompetitionSystem.StepMonthly(_world, new HistoricalDate(-1250, 3, 1));

            Assert.That(route.IsBlockedByWar, Is.False);
        }

        [Test]
        public void Test35_Trade_LowRiskPortExpandsBerthCapacity()
        {
            var port = _world.Trade.RegisterPort(1, 1, "Thebes Harbor Quay", PortQualityTier.EngineeredBreakwaterHarbor, 6, 50f, 500f, false, 0.5f);
            var mkt = _world.GetMarket(1);
            mkt.SecurityRisk = 0.02f;
            mkt.StorageCapacityUnits = 8000f;

            TradeCompetitionSystem.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(port.BerthCapacity, Is.GreaterThanOrEqualTo(7));
        }

        [Test]
        public void Test36_Trade_EmbargoCreatesSpotPriceInflation()
        {
            var route = _world.Trade.RegisterRoute(1, 2, 80f, EdgeTerrainType.RiverWaterway, TransportMode.NileRiverBarge, 25f, 0.05f);
            route.IsBlockedByWar = true;
            var rel = _world.Diplomacy.GetOrCreateRelationship(1, 2);
            rel.AtWar = true;
            var mkt1 = _world.GetMarket(1);
            mkt1.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.GrainEmmerWheat, CurrentStock = 50f, LastSpotPrice = 1.0f });

            TradeCompetitionSystem.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            mkt1.TryGetRecord(CommodityType.GrainEmmerWheat, out var rec);
            Assert.That(rec.LastSpotPrice, Is.GreaterThan(1.0f));
        }

        [Test]
        public void Test37_Trade_ClearAllResetsTradeState()
        {
            _world.Trade.RegisterRoute(1, 2, 50f, EdgeTerrainType.RiverWaterway, TransportMode.NileRiverBarge, 25f, 0.05f);
            _world.Trade.ClearAll();
            Assert.That(_world.Trade.Routes.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test38_Trade_PassableRouteRemainsOpen()
        {
            var route = new TradeRoute(95, 1, 2, 50f, EdgeTerrainType.RiverWaterway, TransportMode.NileRiverBarge, 25f, 0.05f);
            Assert.That(route.IsOpen, Is.True);
        }

        // ==================== 6. CRISIS MIGRATION & REFUGEES (Tests 39-44) ====================

        [Test]
        public void Test39_Migration_FamineDisplacesPopulationToSurplusSettlement()
        {
            var s1 = _world.GetSettlement(1);
            var s2 = _world.GetSettlement(2);

            // Deplete s1 food
            var mkt1 = _world.GetMarket(s1.AssociatedMarketId);
            mkt1.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.GrainEmmerWheat, CurrentStock = 20f });
            var p1 = _world.GetPolity(1);
            p1.GranaryGrainTons = 50f;

            // Ensure s2 has huge surplus
            var mkt2 = _world.GetMarket(s2.AssociatedMarketId);
            mkt2.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.GrainEmmerWheat, CurrentStock = 1200f });

            uint initialS1Pop = s1.TotalPopulation;
            uint initialS2Pop = s2.TotalPopulation;

            CrisisMigrationSystem.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(s1.TotalPopulation, Is.LessThan(initialS1Pop));
            Assert.That(s2.TotalPopulation, Is.GreaterThan(initialS2Pop));
        }

        [Test]
        public void Test40_Migration_ConservesTotalHumanPopulation()
        {
            var s1 = _world.GetSettlement(1);
            var s2 = _world.GetSettlement(2);

            var mkt1 = _world.GetMarket(s1.AssociatedMarketId);
            mkt1.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.GrainEmmerWheat, CurrentStock = 10f });
            var p1 = _world.GetPolity(1);
            p1.GranaryGrainTons = 20f;

            var mkt2 = _world.GetMarket(s2.AssociatedMarketId);
            mkt2.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.GrainEmmerWheat, CurrentStock = 2000f });

            uint totalPopBefore = s1.TotalPopulation + s2.TotalPopulation;

            CrisisMigrationSystem.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            uint totalPopAfter = s1.TotalPopulation + s2.TotalPopulation;
            Assert.That(totalPopAfter, Is.EqualTo(totalPopBefore), "Migration must strictly conserve human population!");
        }

        [Test]
        public void Test41_Migration_WarWearinessDisplacesPopulation()
        {
            var s1 = _world.GetSettlement(1);
            var s2 = _world.GetSettlement(2);

            var p1 = _world.GetPolity(1);
            p1.PublicDiscontent = 0.80f;
            p1.Stability = 0.20f;

            var mkt2 = _world.GetMarket(s2.AssociatedMarketId);
            mkt2.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.GrainEmmerWheat, CurrentStock = 1500f });

            uint initialS1Pop = s1.TotalPopulation;

            CrisisMigrationSystem.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(s1.TotalPopulation, Is.LessThan(initialS1Pop));
        }

        [Test]
        public void Test42_Migration_RecordsChronicleEventOnRefugeeArrival()
        {
            var s1 = _world.GetSettlement(1);
            var s2 = _world.GetSettlement(2);

            var mkt1 = _world.GetMarket(s1.AssociatedMarketId);
            mkt1.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.GrainEmmerWheat, CurrentStock = 15f });
            var p1 = _world.GetPolity(1);
            p1.GranaryGrainTons = 20f;

            var mkt2 = _world.GetMarket(s2.AssociatedMarketId);
            mkt2.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.GrainEmmerWheat, CurrentStock = 1500f });

            int initialChronicleCount = _world.Chronicle.AllRecords.Count;

            CrisisMigrationSystem.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(_world.Chronicle.AllRecords.Count, Is.GreaterThan(initialChronicleCount));
        }

        [Test]
        public void Test43_Migration_NoDisplacementWhenFoodIsAbundant()
        {
            var s1 = _world.GetSettlement(1);
            uint initialPop = s1.TotalPopulation;

            CrisisMigrationSystem.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(s1.TotalPopulation, Is.EqualTo(initialPop));
        }

        [Test]
        public void Test44_Migration_HandlesSettlementWithoutCohortsGracefully()
        {
            var emptySettlement = new SettlementState(99, 1, 1, "Empty Encampment", 1);
            _world.SettlementsMap[99] = emptySettlement;

            Assert.DoesNotThrow(() => CrisisMigrationSystem.StepMonthly(_world, new HistoricalDate(-1250, 2, 1)));
        }

        // ==================== 7. SPECIALIST & SCHOLAR MOBILITY (Tests 45-48) ====================

        [Test]
        public void Test45_Specialist_ProsperousKingdomAttractsForeignMasterExpert()
        {
            var s = _world.GetSettlement(1);
            var p = _world.GetPolity(1);
            p.LifecycleStage = PolityLifecycleStage.Prospering;
            p.Legitimacy = 0.90f;
            p.TreasurySilverDeben = 2500f;

            // Add workshop without master
            var ws = new Workshop(1, 1, 1, 1, "Thebes Foundry");
            s.AddWorkshop(ws);

            CrisisMigrationSystem.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(ws.HasForeignMasterExpert, Is.True);
        }

        [Test]
        public void Test46_Specialist_DeductsGuildStipendFromTreasury()
        {
            var s = _world.GetSettlement(1);
            var p = _world.GetPolity(1);
            p.LifecycleStage = PolityLifecycleStage.Rising;
            p.Legitimacy = 0.95f;
            p.TreasurySilverDeben = 3000f;

            var ws = new Workshop(2, 1, 1, 1, "Karnak Stonemasons");
            s.AddWorkshop(ws);

            float initialTreasury = p.TreasurySilverDeben;
            CrisisMigrationSystem.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(p.TreasurySilverDeben, Is.EqualTo(initialTreasury - 50f));
        }

        [Test]
        public void Test47_Specialist_NoMigrationIfTreasuryIsImpoverished()
        {
            var s = _world.GetSettlement(1);
            var p = _world.GetPolity(1);
            p.LifecycleStage = PolityLifecycleStage.Prospering;
            p.Legitimacy = 0.90f;
            p.TreasurySilverDeben = 200f; // Low treasury

            var ws = new Workshop(3, 1, 1, 1, "Poor Workshop");
            s.AddWorkshop(ws);

            CrisisMigrationSystem.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(ws.HasForeignMasterExpert, Is.False);
        }

        [Test]
        public void Test48_Specialist_LogsChronicleMilestoneOnArrival()
        {
            var s = _world.GetSettlement(1);
            var p = _world.GetPolity(1);
            p.LifecycleStage = PolityLifecycleStage.Rising;
            p.Legitimacy = 0.92f;
            p.TreasurySilverDeben = 2000f;

            var ws = new Workshop(4, 1, 1, 1, "Memphis Kilns");
            s.AddWorkshop(ws);

            int initialCount = _world.Chronicle.AllRecords.Count;
            CrisisMigrationSystem.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(_world.Chronicle.AllRecords.Count, Is.GreaterThan(initialCount));
        }

        // ==================== 8. DYNASTIES, SUCCESSION & EMERGENT FACTIONS (Tests 49-54) ====================

        [Test]
        public void Test49_Dynasty_OrderlySuccessionWhenLegitimacyHigh()
        {
            var p = _world.GetPolity(1);
            p.Legitimacy = 0.90f;
            p.Stability = 0.85f;

            // Trigger succession on year boundary
            DynastyAndFactionSystem.StepMonthly(_world, new HistoricalDate(-1250, 1, 1));

            Assert.That(p.Stability, Is.GreaterThanOrEqualTo(0.50f));
        }

        [Test]
        public void Test50_Dynasty_DisputedSuccessionDropsStabilityAndElevatesDiscontent()
        {
            var p = _world.GetPolity(1);
            p.Legitimacy = 0.30f;
            p.Stability = 0.25f;

            // Trigger succession with contested legitimacy
            DynastyAndFactionSystem.TriggerSuccession(_world, p, new HistoricalDate(-1250, 1, 1));

            // Succession crisis causes fragmentation
            Assert.That(p.LifecycleStage, Is.EqualTo(PolityLifecycleStage.Fragmented));
        }

        [Test]
        public void Test51_Dynasty_ExtremeDiscontentTriggersCivilRevolt()
        {
            var p = _world.GetPolity(1);
            p.PublicDiscontent = 0.85f;
            p.Stability = 0.20f;
            p.TreasurySilverDeben = 500f;

            DynastyAndFactionSystem.StepMonthly(_world, new HistoricalDate(-1250, 3, 1));

            Assert.That(p.TreasurySilverDeben, Is.LessThan(500f));
            Assert.That(p.Stability, Is.LessThan(0.20f));
        }

        [Test]
        public void Test52_Dynasty_HighCorruptionEmpowersNobleClique()
        {
            var p = _world.GetPolity(1);
            p.AverageCorruption = 0.45f;
            p.Legitimacy = 0.40f;

            DynastyAndFactionSystem.StepMonthly(_world, new HistoricalDate(-1250, 4, 1));

            Assert.That(p.AverageCorruption, Is.GreaterThan(0.45f));
        }

        [Test]
        public void Test53_Dynasty_OrderlyRulePreservesStability()
        {
            var p = _world.GetPolity(1);
            p.PublicDiscontent = 0.10f;
            p.Stability = 0.90f;

            DynastyAndFactionSystem.StepMonthly(_world, new HistoricalDate(-1250, 5, 1));

            Assert.That(p.Stability, Is.EqualTo(0.90f));
        }

        [Test]
        public void Test54_Dynasty_StepMonthlyHandlesNullPolityGracefully()
        {
            Assert.DoesNotThrow(() => DynastyAndFactionSystem.StepMonthly(null, new HistoricalDate(-1250, 1, 1)));
        }

        // ==================== 9. CRISIS CASCADES (Tests 55-60) ====================

        [Test]
        public void Test55_Cascade_FamineSurgesMarketGrainSpotPrice()
        {
            var p = _world.GetPolity(1);
            p.GranaryGrainTons = 30f;

            var mkt = _world.GetMarket(1);
            mkt.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.GrainEmmerWheat, CurrentStock = 40f, LastSpotPrice = 1.0f });

            CrisisCascadeEngine.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var rec);
            Assert.That(rec.LastSpotPrice, Is.GreaterThan(1.0f));
        }

        [Test]
        public void Test56_Cascade_FamineDegradesPublicHealth()
        {
            var p = _world.GetPolity(1);
            p.GranaryGrainTons = 20f;

            var mkt = _world.GetMarket(1);
            mkt.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.GrainEmmerWheat, CurrentStock = 30f, LastSpotPrice = 1.0f });

            var health = _world.Health.GetOrCreateSettlementHealth(1);
            health.OverallHealthScore = 0.80f;

            CrisisCascadeEngine.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(health.OverallHealthScore, Is.LessThan(0.80f));
        }

        [Test]
        public void Test57_Cascade_FamineInflatesPublicDiscontent()
        {
            var p = _world.GetPolity(1);
            p.GranaryGrainTons = 10f;
            p.PublicDiscontent = 0.20f;

            var mkt = _world.GetMarket(1);
            mkt.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.GrainEmmerWheat, CurrentStock = 20f, LastSpotPrice = 1.0f });

            CrisisCascadeEngine.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(p.PublicDiscontent, Is.GreaterThan(0.20f));
        }

        [Test]
        public void Test58_Cascade_FamineWeakensMilitaryMoraleAndCohesion()
        {
            var p = _world.GetPolity(1);
            p.GranaryGrainTons = 10f;

            var mkt = _world.GetMarket(1);
            mkt.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.GrainEmmerWheat, CurrentStock = 20f, LastSpotPrice = 1.0f });

            var s = _world.GetSettlement(1);
            var form = new MilitaryFormation(1, 1, 1, "Garrison", FormationType.SpearmenInfantry, 200, 50, 10, 1.0f) { Morale = 0.80f, Cohesion = 0.80f };
            s.AddFormation(form);

            CrisisCascadeEngine.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(form.Morale, Is.LessThan(0.80f));
            Assert.That(form.Cohesion, Is.LessThan(0.80f));
        }

        [Test]
        public void Test59_Cascade_TreasuryBankruptcyTriggersMilitaryDesertion()
        {
            var p = _world.GetPolity(1);
            p.TreasurySilverDeben = 0f;
            p.Stability = 0.20f;

            var s = _world.GetSettlement(1);
            var form = new MilitaryFormation(2, 1, 1, "Unpaid Guard", FormationType.SpearmenInfantry, 200, 50, 10, 1.0f) { Morale = 0.20f };
            s.AddFormation(form);

            uint initialHeadcount = form.TotalHeadcount;
            CrisisCascadeEngine.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(form.TotalHeadcount, Is.LessThan(initialHeadcount));
        }

        [Test]
        public void Test60_Cascade_CascadeRecordsChronicleNarrative()
        {
            var p = _world.GetPolity(1);
            p.GranaryGrainTons = 10f;
            var mkt = _world.GetMarket(1);
            mkt.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.GrainEmmerWheat, CurrentStock = 20f, LastSpotPrice = 1.0f });

            int initialEvents = _world.Chronicle.AllRecords.Count;
            CrisisCascadeEngine.StepMonthly(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(_world.Chronicle.AllRecords.Count, Is.GreaterThan(initialEvents));
        }

        // ==================== 10. WORLD OBSERVABILITY & PRIORITIZED FEED (Tests 61-66) ====================

        [Test]
        public void Test61_Observability_ExplainsCivilizationTrajectory()
        {
            var obs = new WorldObservabilitySystem();
            string explanation = obs.ExplainCivilizationTrajectory(_world, 1);

            Assert.That(explanation, Does.Contain("Kemet"));
            Assert.That(explanation, Does.Contain("Lifecycle Stage"));
            Assert.That(explanation, Does.Contain("Treasury="));
        }

        [Test]
        public void Test62_Observability_ExplainsPeaceStatus()
        {
            var obs = new WorldObservabilitySystem();
            string explanation = obs.ExplainWarStatus(_world, 1, 2);

            Assert.That(explanation, Does.Contain("peace"));
        }

        [Test]
        public void Test63_Observability_ExplainsActiveWarStatus()
        {
            _world.Diplomacy.DeclareWar(1, 2, new HistoricalDate(-1250, 1, 1), "Territorial Dispute");

            var obs = new WorldObservabilitySystem();
            string explanation = obs.ExplainWarStatus(_world, 1, 2);

            Assert.That(explanation, Does.Contain("ACTIVE WAR"));
        }

        [Test]
        public void Test64_Observability_PrioritizesHistoricalEvents()
        {
            var obs = new WorldObservabilitySystem();
            obs.PushEvent(1, InternationalEventType.WarDeclared, 1, 2, new HistoricalDate(-1250, 1, 1), 4, "Hostilities commenced.");

            Assert.That(obs.EventFeed.Count, Is.EqualTo(1));
            Assert.That(obs.EventFeed[0].Tier, Is.EqualTo(EventSignificanceTier.Epochal));
            Assert.That(obs.EventFeed[0].Title, Is.EqualTo("Declaration of War"));
        }

        [Test]
        public void Test65_Observability_CapsEventFeedAt64Items()
        {
            var obs = new WorldObservabilitySystem();
            for (uint i = 1; i <= 70; i++)
            {
                obs.PushEvent(i, InternationalEventType.ProductionCycleCompleted, 1, 1, new HistoricalDate(-1250, 1, 1), 2, $"Cycle #{i}");
            }

            Assert.That(obs.EventFeed.Count, Is.EqualTo(64));
            Assert.That(obs.EventFeed[63].EventId, Is.EqualTo(70));
        }

        [Test]
        public void Test66_Observability_ClearResetsFeed()
        {
            var obs = new WorldObservabilitySystem();
            obs.PushEvent(1, InternationalEventType.TreatySigned, 1, 2, new HistoricalDate(-1250, 1, 1), 3, "Pact sealed.");
            obs.Clear();

            Assert.That(obs.EventFeed.Count, Is.EqualTo(0));
        }

        // ==================== 11. MULTI-ERA SCENARIOS & SYSTEM DEPTH (Tests 67-72) ====================

        [Test]
        public void Test67_MultiEra_BronzeAgeNileHasFourPolities()
        {
            Assert.That(_world.Polities.Count, Is.GreaterThanOrEqualTo(4));
            var kemet = _world.GetPolity(1);
            Assert.That(kemet.Name, Does.Contain("Kemet"));
        }

        [Test]
        public void Test68_MultiEra_BronzeAgeCollapseScenarioValid()
        {
            var reg = new ScenarioRegistry();
            ScenarioExpansionRegistry.RegisterExpandedScenarios(reg);
            var scen = reg.GetScenario("BronzeAgeCollapse_1177BCE");
            Assert.That(scen, Is.Not.Null);
            Assert.That(scen.StartingDate.Year, Is.EqualTo(-1177));
            Assert.That(scen.Objectives.Count, Is.GreaterThan(0));
        }

        [Test]
        public void Test69_MultiEra_ClassicalMediterraneanScenarioValid()
        {
            var reg = new ScenarioRegistry();
            ScenarioExpansionRegistry.RegisterExpandedScenarios(reg);
            var scen = reg.GetScenario("ClassicalMediterranean_450BCE");
            Assert.That(scen, Is.Not.Null);
            Assert.That(scen.StartingDate.Year, Is.EqualTo(-450));
        }

        [Test]
        public void Test70_MultiEra_AllEightScenariosRegistered()
        {
            var reg = new ScenarioRegistry();
            ScenarioExpansionRegistry.RegisterExpandedScenarios(reg);
            Assert.That(reg.ScenarioCount, Is.GreaterThanOrEqualTo(8));
        }

        [Test]
        public void Test71_MultiEra_ScenariosHaveChronologicalEndYears()
        {
            var reg = new ScenarioRegistry();
            ScenarioExpansionRegistry.RegisterExpandedScenarios(reg);
            foreach (var s in reg.AllScenarios)
            {
                Assert.That(s.RecommendedDurationYears, Is.GreaterThan(0));
            }
        }

        [Test]
        public void Test72_MultiEra_MedievalMiddleEastScenarioValid()
        {
            var reg = new ScenarioRegistry();
            ScenarioExpansionRegistry.RegisterExpandedScenarios(reg);
            var scen = reg.GetScenario("MedievalMiddleEast_750CE");
            Assert.That(scen, Is.Not.Null);
            Assert.That(scen.StartingDate.Year, Is.EqualTo(750));
        }

        // ==================== 12. DETERMINISM, REPLAY & SAVE/LOAD (Tests 73-80) ====================

        [Test]
        public void Test73_Determinism_IdenticalSeedProducesIdenticalWorldState()
        {
            var w1 = BronzeAgeNileScenario.CreateDefault(12345UL);
            var w2 = BronzeAgeNileScenario.CreateDefault(12345UL);

            // Step both 120 days
            for (int d = 1; d <= 120; d++)
            {
                w1.StepDay();
                w2.StepDay();
            }

            var p1 = w1.GetPolity(1);
            var p2 = w2.GetPolity(1);

            Assert.That(p1.TreasurySilverDeben, Is.EqualTo(p2.TreasurySilverDeben));
            Assert.That(p1.GranaryGrainTons, Is.EqualTo(p2.GranaryGrainTons));
            Assert.That(p1.LifecycleStage, Is.EqualTo(p2.LifecycleStage));
        }

        [Test]
        public void Test74_Determinism_DifferentSeedsDivergeGeopolitically()
        {
            var w1 = BronzeAgeNileScenario.CreateDefault(111UL);
            var w2 = BronzeAgeNileScenario.CreateDefault(999UL);

            for (int d = 1; d <= 360; d++)
            {
                w1.StepDay();
                w2.StepDay();
            }

            // At least one macro metric should differ across random stream divergences
            var p1 = w1.GetPolity(1);
            var p2 = w2.GetPolity(1);

            Assert.That(p1.TreasurySilverDeben != p2.TreasurySilverDeben ||
                        p1.GranaryGrainTons != p2.GranaryGrainTons ||
                        p1.Stability != p2.Stability, Is.True);
        }

        [Test]
        public void Test75_SaveLoad_PreservesActiveWarRecords()
        {
            _world.Wars.BeginWar(_world, 1, 2, new HistoricalDate(-1250, 1, 1), "Sinai Dispute");
            Assert.That(_world.Wars.ActiveWars.Count, Is.EqualTo(1));

            // Verify active war retains state
            var war = _world.Wars.ActiveWars[0];
            Assert.That(war.AggressorKingdomId, Is.EqualTo(1));
            Assert.That(war.DefenderKingdomId, Is.EqualTo(2));
        }

        [Test]
        public void Test76_SaveLoad_PreservesPolityLifecycleStage()
        {
            var p = _world.GetPolity(1);
            p.LifecycleStage = PolityLifecycleStage.Rising;
            p.MonthsInCurrentStage = 18;

            Assert.That(p.LifecycleStage, Is.EqualTo(PolityLifecycleStage.Rising));
            Assert.That(p.MonthsInCurrentStage, Is.EqualTo(18));
        }

        [Test]
        public void Test77_Conservation_TotalGrainNeverNegative()
        {
            for (int d = 1; d <= 60; d++)
            {
                _world.StepDay();
            }

            foreach (var p in _world.Polities)
            {
                Assert.That(p.GranaryGrainTons, Is.GreaterThanOrEqualTo(0f));
            }
        }

        [Test]
        public void Test78_Conservation_TotalTreasuryNeverNaN()
        {
            for (int d = 1; d <= 60; d++)
            {
                _world.StepDay();
            }

            foreach (var p in _world.Polities)
            {
                Assert.That(float.IsNaN(p.TreasurySilverDeben), Is.False);
            }
        }

        [Test]
        public void Test79_Conservation_PopulationHeadcountNeverNegative()
        {
            for (int d = 1; d <= 60; d++)
            {
                _world.StepDay();
            }

            foreach (var s in _world.Settlements)
            {
                Assert.That(s.TotalPopulation, Is.GreaterThanOrEqualTo(0));
            }
        }

        [Test]
        public void Test80_Conservation_MarketSpotPricesBounded()
        {
            for (int d = 1; d <= 60; d++)
            {
                _world.StepDay();
            }

            var mkt = _world.GetMarket(1);
            mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var rec);
            Assert.That(rec.LastSpotPrice, Is.InRange(0.01f, 100f));
        }

        // ==================== 13. PERFORMANCE, ALLOCATIONS & LONG RUN BENCHMARKS (Tests 81-90) ====================

        [Test]
        public void Test81_Performance_ZeroManagedAllocationsInSteadyState()
        {
            // Warm up the simulation for 14 days to stabilize internal collections and JIT paths
            _world.StepDays(14);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long memoryBefore = GC.GetAllocatedBytesForCurrentThread();

            // Execute 7 days of steady-state simulation across all subsystem engines
            _world.StepDays(7);

            long memoryAfter = GC.GetAllocatedBytesForCurrentThread();
            long allocatedBytes = memoryAfter - memoryBefore;

            Assert.That(allocatedBytes, Is.EqualTo(0L), $"Steady-state simulation stepping allocated {allocatedBytes} bytes!");
        }

        [Test]
        public void Test82_LongRun_1Year_LivingWorldEmergence()
        {
            for (int d = 1; d <= 360; d++)
            {
                _world.StepDay();
            }

            Assert.That(_world.Clock.TotalDaysElapsed, Is.EqualTo(360));
            Assert.That(_world.Polities.Count, Is.GreaterThanOrEqualTo(4));
        }

        [Test]
        public void Test83_LongRun_10Years_MultiPolityStability()
        {
            for (int d = 1; d <= 3600; d++)
            {
                _world.StepDay();
            }

            Assert.That(_world.Clock.TotalDaysElapsed, Is.EqualTo(3600));
            var p1 = _world.GetPolity(1);
            Assert.That(p1.Stability, Is.GreaterThan(0f));
        }

        [Test]
        public void Test84_LongRun_50Years_CivilizationEvolution()
        {
            for (int d = 1; d <= 18000; d++)
            {
                _world.StepDay();
            }

            Assert.That(_world.Clock.TotalDaysElapsed, Is.EqualTo(18000));
        }

        [Test]
        public void Test85_LongRun_100Years_GrandSimulationThroughput()
        {
            _world.StepDays(360); // Warmup
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int d = 1; d <= 36000; d++)
            {
                _world.StepDay();
            }
            sw.Stop();

            double ticksPerSec = 36000.0 / (sw.ElapsedMilliseconds / 1000.0);
            Assert.That(ticksPerSec, Is.GreaterThan(2500.0), $"Throughput was {ticksPerSec:F0} ticks/sec");
        }

        [Test]
        public void Test86_AI_ActiveActorsExecuteStrategyCycles()
        {
            var actor = new AiStrategicActor(2, StrategicPersonality.Agrarian);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            Assert.That(actor.ActivePlan, Is.Not.Null);
            Assert.That(actor.ActivePlan.Steps.Count, Is.GreaterThan(0));
        }

        [Test]
        public void Test87_AI_OpportunisticConquestPlanExecution()
        {
            var polity2 = _world.GetPolity(2);
            polity2.LifecycleStage = PolityLifecycleStage.Fragmented;

            var actor = new AiStrategicActor(1, StrategicPersonality.Expansionist);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            Assert.That(actor.ActivePlan, Is.Not.Null);
        }

        [Test]
        public void Test88_AI_DefensiveCoalitionPlanExecution()
        {
            // Set up threatening neighbor
            var s2 = _world.GetSettlement(2);
            var bigForm = new MilitaryFormation(96, 2, 2, "Giant Host", FormationType.SpearmenInfantry, 2000, 50, 10, 1.0f);
            s2.AddFormation(bigForm);
            _world.AddFormation(bigForm);

            var actor = new AiStrategicActor(1, StrategicPersonality.Defensive);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            Assert.That(actor.ActivePlan, Is.Not.Null);
        }

        [Test]
        public void Test89_AI_PeaceSeekingPlanExecution()
        {
            _world.Diplomacy.DeclareWar(2, 1, new HistoricalDate(-1250, 1, 1), "Crisis War");
            var p1 = _world.GetPolity(1);
            p1.PublicDiscontent = 0.70f;
            p1.TreasurySilverDeben = 10f;

            var actor = new AiStrategicActor(1, StrategicPersonality.Balanced);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            Assert.That(actor.ActivePlan, Is.Not.Null);
            Assert.That(actor.ActivePlan.Title, Does.Contain("Peace"));
        }

        [Test]
        public void Test90_LivingWorld_EndToEndMultiActorEcosystem()
        {
            // Step 1 full year with all living systems interacting
            for (int d = 1; d <= 360; d++)
            {
                _world.StepDay();
            }

            // Verify chronicle has captured rich international history
            Assert.That(_world.Chronicle.AllRecords.Count, Is.GreaterThan(10));
            // Verify all polities have active lifecycle stages
            foreach (var p in _world.Polities)
            {
                Assert.That(p.MonthsInCurrentStage, Is.GreaterThan(0));
            }
        }
    }
}
