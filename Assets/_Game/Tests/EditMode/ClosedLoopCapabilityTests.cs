using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Random;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.International.Research;
using Game.Simulation.Chronicle;
using Game.Simulation.Crafts;
using Game.Simulation.Engines;
using Game.Simulation.Military;
using Game.Simulation.Population;
using Game.Simulation.Resources;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class ClosedLoopCapabilityTests
    {
        #region 1. Refactoring & Engine Decoupling Tests

        [Test]
        public void Refactoring_Decomposition_PreservesDeterministicReplayAcrossInstances()
        {
            var world1 = BronzeAgeNileScenario.CreateDefault(4242UL);
            var world2 = BronzeAgeNileScenario.CreateDefault(4242UL);

            world1.StepDays(180);
            world2.StepDays(180);

            Assert.That(world2.Clock.TotalDaysElapsed, Is.EqualTo(world1.Clock.TotalDaysElapsed));
            Assert.That(world2.GetPolity(1).GranaryGrainTons, Is.EqualTo(world1.GetPolity(1).GranaryGrainTons).Within(0.0001f));
            Assert.That(world2.GetPolity(1).TreasurySilverDeben, Is.EqualTo(world1.GetPolity(1).TreasurySilverDeben).Within(0.0001f));
            Assert.That(world2.Formations[0].TrainingReadiness, Is.EqualTo(world1.Formations[0].TrainingReadiness).Within(0.0001f));
            Assert.That(world2.Workshops[0].LastWeeklyOutputUnits, Is.EqualTo(world1.Workshops[0].LastWeeklyOutputUnits).Within(0.0001f));

            var thebesMarket1 = world1.GetMarket(1);
            var thebesMarket2 = world2.GetMarket(1);
            thebesMarket1.TryGetRecord(CommodityType.BronzeIngot, out var b1);
            thebesMarket2.TryGetRecord(CommodityType.BronzeIngot, out var b2);
            Assert.That(b2.CurrentStock, Is.EqualTo(b1.CurrentStock).Within(0.0001f));
        }

        [Test]
        public void Refactoring_ScenarioB_RunsOnExactSameGenericEnginesWithoutNileHardcoding()
        {
            var aegeanWorld = AegeanBronzeScenario.CreateDefault(9999UL);

            Assert.That(aegeanWorld.Hydrology.Policy.Regime, Is.EqualTo(HydrologyRegime.MediterraneanWinterRain));
            Assert.That(aegeanWorld.Polities.Count, Is.EqualTo(2));
            Assert.That(aegeanWorld.Markets.Count, Is.EqualTo(2));

            // Advance 130 days under generic engines (through sowing into growing phase)
            Assert.DoesNotThrow(() => aegeanWorld.StepDays(130));

            Assert.That(aegeanWorld.Clock.TotalDaysElapsed, Is.EqualTo(130UL));
            Assert.That(aegeanWorld.Parcels[0].CurrentCropId, Is.EqualTo(10));
            Assert.That(aegeanWorld.Parcels[0].AccumulatedGDD, Is.GreaterThan(0));

            var mycenaeMarket = aegeanWorld.GetMarket(101);
            mycenaeMarket.TryGetRecord(CommodityType.CopperOre, out var copperRec);
            Assert.That(copperRec.CurrentStock, Is.GreaterThan(0f));

            // Verify chronicle logged Aegean events
            var records = aegeanWorld.Chronicle.AllRecords;
            Assert.That(records.Any(r => r.NarrativeSummary.Contains("Aegean")), Is.True);
        }

        #endregion

        #region 2. Save / Load Serialization Tests

        [Test]
        public void SaveLoad_FullPersistentSerialization_ConservesAll17StateCollections()
        {
            var world = BronzeAgeNileScenario.CreateDefault(4242UL);
            world.StepDays(90);

            var save = world.SaveState();

            Assert.That(save.Polities.Count, Is.GreaterThan(0));
            Assert.That(save.Settlements.Count, Is.GreaterThan(0));
            Assert.That(save.Parcels.Count, Is.GreaterThan(0));
            Assert.That(save.Crops.Count, Is.GreaterThan(0));
            Assert.That(save.Markets.Count, Is.GreaterThan(0));
            Assert.That(save.Crafts.Count, Is.GreaterThan(0));
            Assert.That(save.Workshops.Count, Is.GreaterThan(0));
            Assert.That(save.Enterprises.Count, Is.GreaterThan(0));
            Assert.That(save.Resources.Count, Is.GreaterThan(0));
            Assert.That(save.ExtractionJobs.Count, Is.GreaterThan(0));
            Assert.That(save.Cohorts.Count, Is.GreaterThan(0));
            Assert.That(save.IndividualAgents.Count, Is.GreaterThan(0));
            Assert.That(save.Formations.Count, Is.GreaterThan(0));
            Assert.That(save.ResearchProjects.Count, Is.GreaterThan(0));
            Assert.That(save.Technologies.Count, Is.GreaterThan(0));
            Assert.That(save.ExpertContracts.Count, Is.GreaterThan(0));
            Assert.That(save.Chronicle.Count, Is.GreaterThan(0));
        }

        [Test]
        public void SaveLoad_180DayReplayWithCleanInstance_ProducesIdenticalTrajectory()
        {
            var worldA = BronzeAgeNileScenario.CreateDefault(4242UL);
            worldA.StepDays(180);

            var saveData = worldA.SaveState();

            // Restore into a completely empty fresh world instance
            var worldB = new SimulationWorld(8888UL, new HistoricalDate(-1250, 1, 1));
            worldB.RestoreState(saveData);

            // Assert exact restoration
            Assert.That(worldB.Clock.TotalDaysElapsed, Is.EqualTo(worldA.Clock.TotalDaysElapsed));
            Assert.That(worldB.Clock.CurrentDate.Year, Is.EqualTo(worldA.Clock.CurrentDate.Year));
            Assert.That(worldB.Clock.CurrentDate.Month, Is.EqualTo(worldA.Clock.CurrentDate.Month));
            Assert.That(worldB.Clock.CurrentDate.Day, Is.EqualTo(worldA.Clock.CurrentDate.Day));

            // Continue simulation on both instances for 60 additional days
            worldA.StepDays(60);
            worldB.StepDays(60);

            var kemetA = worldA.GetPolity(1);
            var kemetB = worldB.GetPolity(1);
            Assert.That(kemetB.GranaryGrainTons, Is.EqualTo(kemetA.GranaryGrainTons).Within(0.01f));
            Assert.That(kemetB.TreasurySilverDeben, Is.EqualTo(kemetA.TreasurySilverDeben).Within(0.01f));

            var workshopA = worldA.Workshops[0];
            var workshopB = worldB.Workshops[0];
            Assert.That(workshopB.LastWeeklyOutputUnits, Is.EqualTo(workshopA.LastWeeklyOutputUnits).Within(0.01f));

            var formationA = worldA.Formations[0];
            var formationB = worldB.Formations[0];
            Assert.That(formationB.TrainingReadiness, Is.EqualTo(formationA.TrainingReadiness).Within(0.001f));
            Assert.That(formationB.EquippedWeaponsCount, Is.EqualTo(formationA.EquippedWeaponsCount));
        }

        [Test]
        public void SaveLoad_RandomStreamStateRestoration_MaintainsPRNGSequences()
        {
            var worldA = BronzeAgeNileScenario.CreateDefault(4242UL);
            worldA.StepDays(45);

            var saveData = worldA.SaveState();

            var worldB = new SimulationWorld(1111UL, new HistoricalDate(-1250, 1, 1));
            worldB.RestoreState(saveData);

            // Next random float on each stream must match exactly
            foreach (RandomStreamId stream in Enum.GetValues(typeof(RandomStreamId)))
            {
                float randA = worldA.RandomProvider.GetStream(stream).NextFloat();
                float randB = worldB.RandomProvider.GetStream(stream).NextFloat();
                Assert.That(randB, Is.EqualTo(randA), $"Random stream {stream} state diverged after restore.");
            }
        }

        [Test]
        public void SaveLoad_ActiveShipmentsAndParcelsAndDeposits_AreFullyRestored()
        {
            var worldA = BronzeAgeNileScenario.CreateDefault(4242UL);
            worldA.StepDays(35);

            var depositA = worldA.Resources[0];
            var parcelA = worldA.Parcels[0];

            var save = worldA.SaveState();

            var worldB = new SimulationWorld(1234UL, new HistoricalDate(-1250, 1, 1));
            worldB.RestoreState(save);

            var depositB = worldB.Resources[0];
            var parcelB = worldB.Parcels[0];

            Assert.That(depositB.RemainingReservesTons, Is.EqualTo(depositA.RemainingReservesTons).Within(0.001f));
            Assert.That(depositB.TotalExtractedTons, Is.EqualTo(depositA.TotalExtractedTons).Within(0.001f));
            Assert.That(parcelB.AccumulatedGDD, Is.EqualTo(parcelA.AccumulatedGDD));
            Assert.That(parcelB.GrowthStage, Is.EqualTo(parcelA.GrowthStage));
        }

        #endregion

        #region 3. People & Human Capital Tests

        [Test]
        public void People_LOD0_PromotionFromCohort_ConservesTotalHeadcount()
        {
            var world = BronzeAgeNileScenario.CreateDefault(4242UL);
            var cohort = world.Cohorts[0];
            uint headcountBefore = cohort.Headcount;
            int individualCountBefore = world.IndividualAgents.Count;

            var promotedAgent = world.Population.PromoteCohortToIndividual(cohort, "Imhotep Apprentice");

            Assert.That(cohort.Headcount, Is.EqualTo(headcountBefore - 1), "Cohort headcount must decrement by 1 upon LOD 0 promotion.");
            Assert.That(promotedAgent.Name, Is.EqualTo("Imhotep Apprentice"));
            Assert.That(promotedAgent.Profession, Is.EqualTo(cohort.Profession));
            Assert.That(promotedAgent.SkillTier, Is.EqualTo(cohort.SkillTier));
            Assert.That(promotedAgent.WealthSilverDeben, Is.EqualTo(10f));

            world.AddIndividualAgent(promotedAgent);
            Assert.That(world.IndividualAgents.Count, Is.EqualTo(individualCountBefore + 1));
        }

        [Test]
        public void People_LOD0_SkillProgressionAndEducation_AdvancesTier()
        {
            var agent = new IndividualAgentState(999, 1, 1, 1, "Khaemwaset", AgeBracket.Youth, ProfessionCategory.CraftMetallurgist, SkillTier.TierI_Apprentice);

            bool advanced1 = agent.AdvanceTraining(0.60f);
            Assert.That(advanced1, Is.False);
            Assert.That(agent.EducationProgress, Is.EqualTo(0.60f).Within(0.001f));
            Assert.That(agent.SkillTier, Is.EqualTo(SkillTier.TierI_Apprentice));

            bool advanced2 = agent.AdvanceTraining(0.45f);
            Assert.That(advanced2, Is.True);
            Assert.That(agent.SkillTier, Is.EqualTo(SkillTier.TierII_Journeyman), "Agent must advance to Tier II Journeyman upon clearing 1.0 education progress.");
        }

        [Test]
        public void People_ForeignExpertContractLifecycle_RevokesBonusesUponExpiration()
        {
            var world = BronzeAgeNileScenario.CreateDefault(4242UL);
            var thebesWorkshop = world.Workshops[0];
            thebesWorkshop.AssignedExpertAgentId = 301;

            Assert.That(thebesWorkshop.HasForeignMasterExpert, Is.True, "Workshop must recognize assigned foreign master expert.");

            // Expire the contract by setting ElapsedMonths to DurationMonths
            var contract = world.ExpertContracts[0];
            contract.ElapsedMonths = contract.DurationMonths;

            // Step 30 days into Month 2
            world.StepDays(30);

            Assert.That(contract.IsActive, Is.False, "Expired expert contract must be deactivated.");
            Assert.That(thebesWorkshop.AssignedExpertAgentId, Is.EqualTo(0u));
            Assert.That(thebesWorkshop.HasForeignMasterExpert, Is.False, "Foreign master bonus must be revoked upon contract expiration.");
        }

        #endregion

        #region 4. Natural Resource Extraction Tests

        [Test]
        public void Resources_WeeklyExtraction_ConsumesReservesAndDeliversToMarket()
        {
            var world = BronzeAgeNileScenario.CreateDefault(4242UL);
            var timnaDeposit = world.Resources.First(r => r.DepositId == 1);
            var timnaMarket = world.GetMarket(4);
            timnaMarket.TryGetRecord(CommodityType.CopperOre, out var initialOreRec);

            float reservesBefore = timnaDeposit.RemainingReservesTons;
            float stockBefore = initialOreRec.CurrentStock;

            // Step 7 days (1 extraction cycle)
            world.StepDays(7);

            timnaMarket.TryGetRecord(CommodityType.CopperOre, out var finalOreRec);

            Assert.That(timnaDeposit.RemainingReservesTons, Is.LessThan(reservesBefore), "Resource reserves must decrease upon extraction.");
            Assert.That(timnaDeposit.TotalExtractedTons, Is.GreaterThan(0f));
            Assert.That(timnaDeposit.RemainingReservesTons + timnaDeposit.TotalExtractedTons, Is.EqualTo(timnaDeposit.InitialReservesTons).Within(0.001f),
                "Conservation invariant (Initial == Remaining + Extracted) must hold strictly.");
            Assert.That(finalOreRec.CurrentStock, Is.GreaterThan(stockBefore), "Extracted copper ore must flow into settlement market stock.");
        }

        [Test]
        public void Resources_ExtractionCannotExceedRemainingReserves()
        {
            var deposit = new ResourceDeposit(99, 1, "Exhaustible Vein", CommodityType.CopperOre, ResourceTier.StrategicMetal, false, 5.0f, 1.0f, 10f);
            var cohort = new DemographicCohort(99, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.MiningLabor, SkillTier.TierII_Journeyman, 500);
            var job = new ResourceExtractionJob(99, deposit.DepositId, 1, cohort.CohortId, 5000f, true);

            var market = new MarketState(1, 1, 1, "Mine Market", 0.02f, 0.01f, 1000f);
            market.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.CopperOre, CurrentStock = 0f });

            var engine = new ResourceEngine();
            var deposits = new Dictionary<uint, ResourceDeposit> { { deposit.DepositId, deposit } };
            var cohorts = new Dictionary<uint, DemographicCohort> { { cohort.CohortId, cohort } };
            var settlements = new Dictionary<uint, SettlementState> { { 1, new SettlementState(1, 1, 1, "Mine Camp", 1) } };
            var markets = new Dictionary<uint, MarketState> { { 1, market } };

            // Execute extraction: 5000 labor hours could yield 500 tons, but deposit only has 5.0 tons
            engine.ExecuteWeeklyExtraction(new[] { job }, deposits, cohorts, settlements, markets, new HistoricalDate(-1250, 1, 1));

            Assert.That(deposit.RemainingReservesTons, Is.EqualTo(0f), "Remaining reserves must reach zero without becoming negative.");
            Assert.That(deposit.TotalExtractedTons, Is.EqualTo(5.0f));
            Assert.That(market.TryGetRecord(CommodityType.CopperOre, out var rec) && rec.CurrentStock == 5.0f, Is.True);
        }

        [Test]
        public void Resources_AllocatedLaborAffectsExtractionVolume()
        {
            var depositA = new ResourceDeposit(1, 1, "Vein A", CommodityType.CopperOre, ResourceTier.StrategicMetal, false, 1000f, 1.0f, 10f);
            var depositB = new ResourceDeposit(2, 1, "Vein B", CommodityType.CopperOre, ResourceTier.StrategicMetal, false, 1000f, 1.0f, 10f);

            var cohortA = new DemographicCohort(1, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.MiningLabor, SkillTier.TierII_Journeyman, 50);
            var cohortB = new DemographicCohort(2, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.MiningLabor, SkillTier.TierII_Journeyman, 200);

            var jobA = new ResourceExtractionJob(1, 1, 1, 1, 200f, true);
            var jobB = new ResourceExtractionJob(2, 2, 2, 2, 800f, true);

            var marketA = new MarketState(1, 1, 1, "M1", 0f, 0f, 500f);
            marketA.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.CopperOre });
            var marketB = new MarketState(2, 2, 1, "M2", 0f, 0f, 500f);
            marketB.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.CopperOre });

            var engine = new ResourceEngine();
            var deposits = new Dictionary<uint, ResourceDeposit> { { 1, depositA }, { 2, depositB } };
            var cohorts = new Dictionary<uint, DemographicCohort> { { 1, cohortA }, { 2, cohortB } };
            var settlements = new Dictionary<uint, SettlementState> { { 1, new SettlementState(1, 1, 1, "S1", 1) }, { 2, new SettlementState(2, 2, 1, "S2", 2) } };
            var markets = new Dictionary<uint, MarketState> { { 1, marketA }, { 2, marketB } };

            engine.ExecuteWeeklyExtraction(new[] { jobA, jobB }, deposits, cohorts, settlements, markets, new HistoricalDate(-1250, 1, 1));

            Assert.That(depositB.TotalExtractedTons, Is.GreaterThan(depositA.TotalExtractedTons),
                "Higher labor allocation must yield strictly higher extracted resource volume.");
        }

        #endregion

        #region 5. Crafts & Multi-Input Workshop Tests

        [Test]
        public void Crafts_MultiInputRecipe_ConsumesAllInputsAndProducesOutputsAndByproducts()
        {
            var market = new MarketState(1, 1, 1, "Craft Hub", 0.02f, 0.01f, 2000f);
            market.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.CopperOre, CurrentStock = 300f });
            market.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.CedarTimber, CurrentStock = 100f });
            market.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.LimestoneFlux, CurrentStock = 50f });
            market.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.BronzeWeapons, CurrentStock = 0f });
            market.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.BronzeTools, CurrentStock = 0f });
            market.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.SlagByproduct, CurrentStock = 0f });

            var craft = new CraftDefinition(
                10,
                "craft.multi_bronze",
                "Advanced Bronze",
                ProfessionCategory.CraftMetallurgist,
                SkillTier.TierII_Journeyman,
                inputs: new MaterialPortion[]
                {
                    new(CommodityType.CopperOre, 3.0f),
                    new(CommodityType.CedarTimber, 1.0f),
                    new(CommodityType.LimestoneFlux, 0.5f)
                },
                outputs: new MaterialPortion[]
                {
                    new(CommodityType.BronzeWeapons, 1.0f),
                    new(CommodityType.BronzeTools, 1.0f)
                },
                byproducts: new MaterialPortion[]
                {
                    new(CommodityType.SlagByproduct, 0.8f)
                },
                laborHours: 16f);

            var workshop = new Workshop(1, 1, 1, craft.CraftId, "Test Foundry", 1, false);
            var smiths = new DemographicCohort(1, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierII_Journeyman, 20);
            workshop.AssignCohort(smiths);

            float output = workshop.ExecuteWeeklyProduction(craft, market, null);

            Assert.That(output, Is.GreaterThan(0f));
            market.TryGetRecord(CommodityType.CopperOre, out var copper);
            market.TryGetRecord(CommodityType.CedarTimber, out var timber);
            market.TryGetRecord(CommodityType.LimestoneFlux, out var flux);
            market.TryGetRecord(CommodityType.BronzeWeapons, out var weapons);
            market.TryGetRecord(CommodityType.BronzeTools, out var tools);
            market.TryGetRecord(CommodityType.SlagByproduct, out var slag);

            Assert.That(copper.CurrentStock, Is.LessThan(300f), "CopperOre must be consumed.");
            Assert.That(timber.CurrentStock, Is.LessThan(100f), "CedarTimber must be consumed.");
            Assert.That(flux.CurrentStock, Is.LessThan(50f), "LimestoneFlux must be consumed.");
            Assert.That(weapons.CurrentStock, Is.GreaterThan(0f), "BronzeWeapons must be produced.");
            Assert.That(tools.CurrentStock, Is.GreaterThan(0f), "BronzeTools must be produced.");
            Assert.That(slag.CurrentStock, Is.GreaterThan(0f), "SlagByproduct must be generated.");
        }

        [Test]
        public void Crafts_MissingRequiredInput_HaltsProductionAndPreservesStocks()
        {
            var market = new MarketState(1, 1, 1, "Craft Hub", 0.02f, 0.01f, 2000f);
            market.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.CopperOre, CurrentStock = 300f });
            market.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.CedarTimber, CurrentStock = 100f });
            // LimestoneFlux is completely missing (stock 0)
            market.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.LimestoneFlux, CurrentStock = 0f });
            market.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.BronzeWeapons, CurrentStock = 0f });

            var craft = new CraftDefinition(
                10,
                "craft.multi_bronze",
                "Advanced Bronze",
                ProfessionCategory.CraftMetallurgist,
                SkillTier.TierII_Journeyman,
                inputs: new MaterialPortion[]
                {
                    new(CommodityType.CopperOre, 3.0f),
                    new(CommodityType.CedarTimber, 1.0f),
                    new(CommodityType.LimestoneFlux, 0.5f)
                },
                outputs: new MaterialPortion[]
                {
                    new(CommodityType.BronzeWeapons, 1.0f)
                },
                byproducts: Array.Empty<MaterialPortion>(),
                laborHours: 16f);

            var workshop = new Workshop(1, 1, 1, craft.CraftId, "Test Foundry", 1, false);
            var smiths = new DemographicCohort(1, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierII_Journeyman, 20);
            workshop.AssignCohort(smiths);

            float output = workshop.ExecuteWeeklyProduction(craft, market, null);

            Assert.That(output, Is.EqualTo(0f), "Production must halt if any required input is missing.");
            market.TryGetRecord(CommodityType.CopperOre, out var copper);
            market.TryGetRecord(CommodityType.CedarTimber, out var timber);
            Assert.That(copper.CurrentStock, Is.EqualTo(300f), "Copper stock must remain intact when production is blocked.");
            Assert.That(timber.CurrentStock, Is.EqualTo(100f), "Timber stock must remain intact when production is blocked.");
        }

        [Test]
        public void Crafts_TechnologyCapabilityGate_EnforcesStageRequirement()
        {
            var market = new MarketState(1, 1, 1, "Tech Hub", 0f, 0f, 1000f);
            market.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.CopperOre, CurrentStock = 200f });
            market.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.BronzeIngot, CurrentStock = 0f });

            var craft = new CraftDefinition(
                12,
                "craft.gated_bronze",
                "Gated Bronze",
                ProfessionCategory.CraftMetallurgist,
                SkillTier.TierII_Journeyman,
                inputs: new MaterialPortion[] { new(CommodityType.CopperOre, 2.0f) },
                outputs: new MaterialPortion[] { new(CommodityType.BronzeIngot, 1.0f) },
                byproducts: Array.Empty<MaterialPortion>(),
                laborHours: 10f,
                requiredTechId: 42,
                requiredTechStage: TechnologyAdoptionStage.ToolingAndDocumentation);

            var workshop = new Workshop(1, 1, 1, craft.CraftId, "Gated Foundry", 1, false);
            var smiths = new DemographicCohort(1, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierII_Journeyman, 15);
            workshop.AssignCohort(smiths);

            // Tech is only at Discovery (Stage 0), below required ToolingAndDocumentation (Stage 3)
            var tech = new TechnologyState(42, 1, "tech.casting", ResearchDomain.MetallurgyAndAlloying, 2);
            tech.Stage = TechnologyAdoptionStage.Discovery;

            float output = workshop.ExecuteWeeklyProduction(craft, market, tech);

            Assert.That(output, Is.EqualTo(0f), "Workshop must produce zero output if technology adoption stage is below prerequisite.");
        }

        #endregion

        #region 6. Autonomous Trade & Logistics Tests

        [Test]
        public void Trade_AutonomousArbitrage_DetectsPriceGradientsAndDispatchesCaravan()
        {
            var originMarket = new MarketState(1, 1, 1, "Origin Market", taxRate: 0.02f, securityRisk: 0.01f, storageCap: 5000f);
            originMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CopperOre,
                CurrentStock = 1500f,
                DailySupply = 40f,
                DailyDemand = 10f,
                BaselinePrice = 2.0f,
                ElasticityExponent = 1.2f,
                LastSpotPrice = 2.0f
            });

            var destMarket = new MarketState(2, 2, 2, "Dest Market", taxRate: 0.03f, securityRisk: 0.02f, storageCap: 5000f);
            destMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CopperOre,
                CurrentStock = 50f,
                DailySupply = 5f,
                DailyDemand = 35f,
                BaselinePrice = 8.0f,
                ElasticityExponent = 1.5f,
                LastSpotPrice = 8.0f
            });

            var markets = new List<MarketState> { originMarket, destMarket };
            var shipments = new List<ActiveTransitShipment>();
            var chronicle = new SimulationChronicle();
            var engine = new MarketEngine();

            int dispatched = engine.ExecuteAutonomousTradeArbitrage(markets, shipments, new HistoricalDate(-1250, 1, 1), chronicle, minMargin: 1.0f);

            Assert.That(dispatched, Is.GreaterThan(0), "Autonomous merchants must dispatch shipments across profitable price gradients.");
            Assert.That(shipments.Count, Is.EqualTo(1));
            Assert.That(shipments[0].Commodity, Is.EqualTo(CommodityType.CopperOre));
            Assert.That(originMarket.TryGetRecord(CommodityType.CopperOre, out var rec) && rec.CurrentStock < 1500f, Is.True,
                "Origin market stock must be deducted upon dispatch.");
        }

        [Test]
        public void Trade_LogisticsTransitAndDelivery_UpdatesDestinationMarketStock()
        {
            var destMarket = new MarketState(2, 2, 2, "Dest Market", taxRate: 0.02f, securityRisk: 0.01f, storageCap: 5000f);
            destMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CedarTimber,
                CurrentStock = 100f
            });

            var markets = new Dictionary<uint, MarketState> { { 2, destMarket } };
            var shipments = new List<ActiveTransitShipment>
            {
                new(1, 1, TransportMode.PackDonkey, 1, 2, CommodityType.CedarTimber, 50, 1, new HistoricalDate(-1250, 1, 1), 5, 2.0f)
                {
                    TargetDistanceKm = 30f // Near destination; 1 day step will deliver it
                }
            };

            var logistics = new LogisticsEngine();
            var chronicle = new SimulationChronicle();

            // Advance 2 days
            logistics.ExecuteDailyTransit(shipments, markets, new HistoricalDate(-1250, 1, 2), chronicle);
            logistics.ExecuteDailyTransit(shipments, markets, new HistoricalDate(-1250, 1, 3), chronicle);

            Assert.That(shipments.Count, Is.EqualTo(0), "Completed shipment must be removed from active transit.");
            destMarket.TryGetRecord(CommodityType.CedarTimber, out var cedar);
            Assert.That(cedar.CurrentStock, Is.EqualTo(150f), "Cargo must be delivered into destination market inventory.");
        }

        [Test]
        public void Trade_UnprofitableTrade_IsRejectedByRationalMerchants()
        {
            var m1 = new MarketState(1, 1, 1, "Market A", 0.05f, 0.01f, 1000f);
            m1.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.CopperOre, CurrentStock = 500f, LastSpotPrice = 5.0f });

            var m2 = new MarketState(2, 2, 4, "Market B", 0.05f, 0.01f, 1000f);
            m2.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.CopperOre, CurrentStock = 450f, LastSpotPrice = 5.2f });

            var shipments = new List<ActiveTransitShipment>();
            var engine = new MarketEngine();

            // Price difference is 0.2 deben, while transport cost across 300 km is ~1.5 deben -> unprofitable
            int dispatched = engine.ExecuteAutonomousTradeArbitrage(new[] { m1, m2 }, shipments, new HistoricalDate(-1250, 1, 1), null, minMargin: 1.0f);

            Assert.That(dispatched, Is.EqualTo(0), "Rational merchants must reject trades where landed cost exceeds destination selling price.");
            Assert.That(shipments.Count, Is.EqualTo(0));
        }

        #endregion

        #region 7. Military Armament Procurement Tests

        [Test]
        public void Military_ArmamentProcurement_PurchasesWeaponsFromMarket()
        {
            var market = new MarketState(1, 1, 1, "Capital Market", 0.02f, 0.01f, 5000f);
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.BronzeWeapons,
                CurrentStock = 100f,
                LastSpotPrice = 12.0f
            });

            var polity = new PolityState(1, "Kingdom", initialTreasuryDeben: 1000f, initialGrainTons: 500f, capitalId: 1);
            var formation = new MilitaryFormation(1, 1, 1, "Spear Phalanx", FormationType.SpearmenInfantry, recruits: 50, trainedSoldiers: 50, veterans: 0, officerSkill: 1.2f);
            formation.EquippedWeaponsCount = 50; // Needs 50 more weapons for 100 soldiers

            var military = new MilitaryEngine();
            var chronicle = new SimulationChronicle();

            var formations = new List<MilitaryFormation> { formation };
            var settlements = new Dictionary<uint, SettlementState> { { 1, new SettlementState(1, 1, 1, "Capital", 1) } };
            var markets = new Dictionary<uint, MarketState> { { 1, market } };
            var polities = new Dictionary<uint, PolityState> { { 1, polity } };

            military.ExecuteMonthlyArmamentProcurement(formations, settlements, markets, polities, new HistoricalDate(-1250, 2, 1), chronicle);

            Assert.That(formation.EquippedWeaponsCount, Is.EqualTo(100), "Formation must equip 50 purchased weapons.");
            Assert.That(polity.TreasurySilverDeben, Is.LessThan(1000f), "Treasury silver must be deducted for weapons purchase.");
            market.TryGetRecord(CommodityType.BronzeWeapons, out var weaponRec);
            Assert.That(weaponRec.CurrentStock, Is.EqualTo(50f), "Market weapon inventory must be decremented.");
        }

        [Test]
        public void Military_ProcurementFailure_WhenMarketHasZeroWeapons()
        {
            var market = new MarketState(1, 1, 1, "Empty Market", 0.02f, 0.01f, 1000f);
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.BronzeWeapons,
                CurrentStock = 0f,
                LastSpotPrice = 15.0f
            });

            var polity = new PolityState(1, "Kingdom", initialTreasuryDeben: 500f, initialGrainTons: 500f, capitalId: 1);
            var formation = new MilitaryFormation(1, 1, 1, "Unarmed Guard", FormationType.SpearmenInfantry, recruits: 40, trainedSoldiers: 60, veterans: 0, officerSkill: 1.0f);
            formation.EquippedWeaponsCount = 20;

            var military = new MilitaryEngine();
            var formations = new List<MilitaryFormation> { formation };
            var settlements = new Dictionary<uint, SettlementState> { { 1, new SettlementState(1, 1, 1, "Capital", 1) } };
            var markets = new Dictionary<uint, MarketState> { { 1, market } };
            var polities = new Dictionary<uint, PolityState> { { 1, polity } };

            Assert.DoesNotThrow(() =>
                military.ExecuteMonthlyArmamentProcurement(formations, settlements, markets, polities, new HistoricalDate(-1250, 2, 1), null));

            Assert.That(formation.EquippedWeaponsCount, Is.EqualTo(20), "Weapons count must remain unchanged when market stock is zero.");
            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(500f), "No silver must be deducted when procurement fails.");
        }

        #endregion

        #region 8. Performance & Zero-Allocation Benchmark Tests

        [Test]
        public void Performance_SteadyStateStepDays7_AchievesZeroManagedAllocations()
        {
            var world = BronzeAgeNileScenario.CreateDefault(4242UL);

            // Warm up the simulation for 14 days to stabilize internal collections and JIT paths
            world.StepDays(14);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long memoryBefore = GC.GetAllocatedBytesForCurrentThread();

            // Execute 7 days of simulation across all subsystem engines
            world.StepDays(7);

            long memoryAfter = GC.GetAllocatedBytesForCurrentThread();
            long allocatedBytes = memoryAfter - memoryBefore;

            Assert.That(allocatedBytes, Is.EqualTo(0L),
                $"Steady-state StepDays(7) must achieve zero managed heap allocations, but allocated {allocatedBytes} bytes.");
        }

        #endregion

        #region 9. Chronicle O(1) & Causal Navigation Tests

        [Test]
        public void Chronicle_SemanticEventTypesAndO1Lookup_ValidatesCausalTree()
        {
            var chronicle = new SimulationChronicle();
            var date = new HistoricalDate(-1250, 1, 1);

            var rootEvent = chronicle.RecordEvent(0, InternationalEventType.ResourceDepleted, 1, 1, 1, date, 1, "Mine established.");
            var childEvent = chronicle.RecordEvent(rootEvent.RecordId, InternationalEventType.TradeCaravanDispatched, 1, 2, 1, date, 1, "Caravan launched.");
            var grandchildEvent = chronicle.RecordEvent(childEvent.RecordId, InternationalEventType.MilitaryProcurementExecuted, 2, 2, 2, date, 2, "Weapons procured.");

            Assert.That(chronicle.TryGetRecord(childEvent.RecordId, out var foundChild), Is.True);
            Assert.That(foundChild.ParentRecordId, Is.EqualTo(rootEvent.RecordId));

            var chain = chronicle.GetCausalChain(grandchildEvent.RecordId);
            Assert.That(chain.Count, Is.EqualTo(3));
            Assert.That(chain[0].RecordId, Is.EqualTo(rootEvent.RecordId));
            Assert.That(chain[1].RecordId, Is.EqualTo(childEvent.RecordId));
            Assert.That(chain[2].RecordId, Is.EqualTo(grandchildEvent.RecordId));
        }

        #endregion

        #region 10. Master Closed-Loop Emergent Causal Chain Tests

        [Test]
        public void ClosedLoop_FullEmergentCausalChain_ExecutesAcrossAllSubsystems()
        {
            var world = BronzeAgeNileScenario.CreateDefault(4242UL);

            // Step 1: Resource Extraction (Days 1..7)
            var timnaDeposit = world.Resources.First(r => r.DepositId == 1);
            float initialReserves = timnaDeposit.RemainingReservesTons;
            world.StepDays(7);
            Assert.That(timnaDeposit.RemainingReservesTons, Is.LessThan(initialReserves), "Phase 1: Ore extracted.");

            // Step 2: Inundation & Sowing (Days 8..120)
            world.StepDays(113); // Total Day 120 (Peret begins)
            Assert.That(world.Parcels[0].CurrentCropId, Is.EqualTo(1), "Phase 2: Emmer wheat sown in Peret.");

            // Step 3: Agriculture Harvest (Days 121..241)
            world.StepDays(121); // Total Day 241 (Shemu harvest)
            var kemet = world.GetPolity(1);
            Assert.That(kemet.GranaryGrainTons, Is.GreaterThan(0f), "Phase 3: Harvest grain received in granary.");

            // Step 4: Workshop Production & Military Procurement
            var thebesMarket = world.GetMarket(1);
            thebesMarket.TryGetRecord(CommodityType.BronzeIngot, out var bronzeRec);
            Assert.That(bronzeRec.CurrentStock, Is.GreaterThan(0f), "Phase 4: Workshops produced bronze ingots.");

            var formation = world.Formations[0];
            Assert.That(formation.TrainingReadiness, Is.GreaterThan(0.5f), "Phase 5: Military training readiness increased.");

            // Phase 6: Chronicle contains full causal trace
            var chronicleRecords = world.Chronicle.AllRecords;
            Assert.That(chronicleRecords.Any(r => r.EventType == InternationalEventType.SeasonalHydrologyTransition), Is.True);
            Assert.That(chronicleRecords.Any(r => r.EventType == InternationalEventType.ProductionCycleCompleted), Is.True);
        }

        [Test]
        public void ClosedLoop_SaveLoadContinuity_PreservesEmergentCausalTrajectory()
        {
            // Run baseline world uninterrupted for 180 days
            var worldBaseline = BronzeAgeNileScenario.CreateDefault(7777UL);
            worldBaseline.StepDays(180);

            // Run second world for 90 days, save, restore into fresh world, and run remaining 90 days
            var worldBranchA = BronzeAgeNileScenario.CreateDefault(7777UL);
            worldBranchA.StepDays(90);

            var saveState = worldBranchA.SaveState();
            var worldBranchB = new SimulationWorld(9999UL, new HistoricalDate(-1250, 1, 1));
            worldBranchB.RestoreState(saveState);
            worldBranchB.StepDays(90);

            // The uninterrupted baseline and the save/restored branch must have reached the exact same state
            Assert.That(worldBranchB.Clock.TotalDaysElapsed, Is.EqualTo(worldBaseline.Clock.TotalDaysElapsed));
            Assert.That(worldBranchB.GetPolity(1).GranaryGrainTons, Is.EqualTo(worldBaseline.GetPolity(1).GranaryGrainTons).Within(0.01f));
            Assert.That(worldBranchB.GetPolity(1).TreasurySilverDeben, Is.EqualTo(worldBaseline.GetPolity(1).TreasurySilverDeben).Within(0.01f));
            Assert.That(worldBranchB.Formations[0].TrainingReadiness, Is.EqualTo(worldBaseline.Formations[0].TrainingReadiness).Within(0.001f));

            var mBase = worldBaseline.GetMarket(1);
            var mBranch = worldBranchB.GetMarket(1);
            mBase.TryGetRecord(CommodityType.BronzeIngot, out var bBase);
            mBranch.TryGetRecord(CommodityType.BronzeIngot, out var bBranch);
            Assert.That(bBranch.CurrentStock, Is.EqualTo(bBase.CurrentStock).Within(0.01f));
        }

        #endregion
    }
}
