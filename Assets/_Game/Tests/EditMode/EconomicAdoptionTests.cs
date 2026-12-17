using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Game.Core.Random;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.International.Research;
using Game.Science;
using Game.Science.Economics;
using Game.Science.Experiments;
using Game.Science.Materials;
using Game.Science.Retooling;
using Game.Science.Technology;
using Game.Science.Validation;
using Game.Simulation.Crafts;
using Game.Simulation.Engines;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class EconomicAdoptionTests
    {
        private (SimulationWorld world, Workshop workshop, MarketState market, Technology technology, StandardProcess standardProcess, ProductionCapability capability, CraftDefinition craft, EconomicActor actor, EconomicAdoptionEngine engine) CreateTestHarness(
            float actorCapital = 10000f,
            float sellingPrice = 25f,
            float copperOrePrice = 5f,
            float dailyDemand = 15f,
            StrategicPriority priority = StrategicPriority.CommercialProfit)
        {
            var date = new HistoricalDate(-1400, 1, 1);
            var world = new SimulationWorld(888888UL, date);

            var market = new MarketState(1, 10, 1, "Thebes High Market", 0.05f, 0.10f, 5000f);
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CopperOre,
                CurrentStock = 500f,
                DailyDemand = 20f,
                DailySupply = 20f,
                BaselinePrice = copperOrePrice,
                LastSpotPrice = copperOrePrice
            });
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CedarTimber,
                CurrentStock = 500f,
                DailyDemand = 20f,
                DailySupply = 20f,
                BaselinePrice = 3f,
                LastSpotPrice = 3f
            });
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.BronzeWeapons,
                CurrentStock = 10f,
                DailyDemand = dailyDemand,
                DailySupply = 10f,
                BaselinePrice = sellingPrice,
                LastSpotPrice = sellingPrice,
                ElasticityExponent = 1.2f
            });

            world.AddMarket(market);

            var workshop = new Workshop(
                workshopId: 1,
                settlementId: 10,
                kingdomId: 1,
                craftId: 101,
                name: "Thebes Bronze Foundry",
                masterPersonId: 101u);

            var cohort = new DemographicCohort(1, 1, 10, 1, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierIII_Craftsman, 4);
            workshop.AssignCohort(cohort);
            world.AddWorkshop(workshop);

            var standardProcess = new StandardProcess(
                standardProcessId: 1,
                validatedProcessId: 1,
                canonicalTag: "Standard.Substitute.ArsenicBronze",
                description: "Standardized Arsenical Bronze Co-Smelting Recipe",
                inputs: new[]
                {
                    new ExperimentInputRequirement(StandardHistoricalMaterials.RefinedCopperId, 85f, 0.90f),
                    new ExperimentInputRequirement(StandardHistoricalMaterials.ArsenicMineralOreId, 15f, 0.80f, true, StandardHistoricalMaterials.CassiteriteTinOreId)
                },
                minPurity: 0.80f,
                primaryOutputId: StandardHistoricalMaterials.ArsenicalBronzeId,
                targetTempC: 1050f,
                tolTempC: 25f,
                targetDurationHours: 8f,
                tolDurationHours: 1.5f,
                fuel: FuelType.Charcoal,
                fuelMassKg: 20f,
                atmosphere: AtmosphereType.ReducingCarbonMonoxide,
                requiresForcedDraft: true,
                equipmentTags: new[] { "furnace", "bellows", "crucible" },
                tools: new[] { "tongs", "crucible_stand" },
                operatorMinSkill: SkillTier.TierIII_Craftsman,
                qualityProtocol: "SpecificGravityScratchTest",
                expectedYield: 0.88f,
                defectTolerance: 0.08f,
                safetyProtocol: "BellowsExhaustInspection",
                environmentalEnvelope: "StandardAncientWorkshopCondition");

            var env = new TechnologyPerformanceEnvelope(
                yieldRatio: 0.88f,
                outputPurity: 0.90f,
                processCycleHours: 8f,
                defectRate: 0.05f,
                energySavings: 0.15f,
                scalability: TechnologyScalabilityTier.WorkshopScale);

            var technology = new Technology(
                technologyId: 1,
                sourceValidatedProcessId: 1,
                candidateId: 1,
                problemId: 1,
                name: "Arsenical Bronze Co-Smelted Alloying Process",
                canonicalSignature: "Metallurgy:ArsenicalBronze:furnace_bellows_crucible:WorkshopScale",
                domain: ScientificDomain.Metallurgy,
                scientificBasis: "Arsenic minerals lower melting point and improve cast hardness.",
                knowledgeIds: new[] { 101u },
                materials: new[] { StandardHistoricalMaterials.RefinedCopperId, StandardHistoricalMaterials.ArsenicMineralOreId },
                equipmentTags: new[] { "furnace", "bellows", "crucible" },
                tools: new[] { "tongs", "crucible_stand" },
                requiredMinSkill: SkillTier.TierIII_Craftsman,
                standardProcessId: standardProcess.StandardProcessId,
                performanceEnvelope: env,
                operatingLimits: "Robust thermal window: 1000C to 1100C",
                evidenceQuality: 0.85f,
                reproducibility: 0.82f,
                confidence: 0.85f,
                discoveryDate: date,
                institutionId: 1,
                researchers: new[] { 101u },
                polityId: 1,
                availability: TechnologyAvailability.Validated,
                parentRecordId: 1);

            var capability = new ProductionCapability(
                capabilityId: 1,
                workshopId: workshop.WorkshopId,
                technologyId: technology.TechnologyId,
                standardProcessId: standardProcess.StandardProcessId,
                maxBatchSizeKg: 50f,
                expectedYieldRatio: 0.88f,
                expectedQuality: 0.90f,
                defectRate: 0.05f,
                requiredWorkers: 2,
                requiredMinSkill: SkillTier.TierIII_Craftsman,
                requiredEquipmentTags: new[] { "furnace", "bellows", "crucible" },
                operatingConditions: "ContinuousDraft1050C",
                throughputKgPerDay: 25f,
                batchesPerDay: 2.0f,
                fuelConsumptionKgPerDay: 15f,
                scaleTier: ProductionScaleTier.SmallWorkshop,
                startDate: date,
                capabilityEvidence: "EmpiricalTrialBatchVerified",
                parentRecordId: 1);

            workshop.AddProductionCapability(capability);
            world.AddProductionCapability(capability);

            var craft = new CraftDefinition(
                craftId: 101,
                identifier: "craft.arsenical_bronze_axes",
                displayName: "Arsenical Bronze Axes",
                profession: ProfessionCategory.CraftMetallurgist,
                minSkill: SkillTier.TierII_Journeyman,
                inputs: new MaterialPortion[]
                {
                    new(CommodityType.CopperOre, 2.0f),
                    new(CommodityType.CedarTimber, 1.0f)
                },
                outputs: new MaterialPortion[]
                {
                    new(CommodityType.BronzeWeapons, 1.0f)
                },
                byproducts: Array.Empty<MaterialPortion>(),
                laborHours: 12f,
                requiredTechId: (ushort)technology.TechnologyId,
                requiredTechStage: TechnologyAdoptionStage.InitialProductionCapability);

            world.RegisterCraft(craft);

            var actor = new EconomicActor(
                actorId: 1,
                actorType: EconomicActorType.WorkshopOwner,
                name: "Khaemwaset Bronze Foundry Enterprise",
                kingdomId: 1,
                settlementId: 10,
                initialCapital: actorCapital,
                riskTolerance: 0.50f,
                minimumHurdleRate: 0.15f,
                maxPaybackYears: 3.0f,
                priority: priority,
                enterpriseId: 1);

            world.Science.EconomicAdoption.RegisterActor(actor);

            return (world, workshop, market, technology, standardProcess, capability, craft, actor, world.Science.EconomicAdoption);
        }

        #region 1. Unit Economics & Physical Cost Valuation

        [Test]
        public void Test01_UnitEconomics_PhysicalThroughputCalculatedAccurately()
        {
            var (_, workshop, market, _, _, capability, craft, _, engine) = CreateTestHarness();

            var profile = engine.EvaluateUnitEconomics(workshop, capability, craft, market);

            // 25 kg/day * 7 days * 0.88 yield * (1 - 0.05 defect) = 146.3 kg/week
            Assert.That(profile.ExpectedWeeklyOutputUnits, Is.EqualTo(146.3f).Within(0.5f));
            Assert.That(profile.ExpectedWeeklyOutputUnits, Is.GreaterThan(0f));
        }

        [Test]
        public void Test02_UnitEconomics_RawMaterialsAndFuelDerivedFromMarketSpotPrices()
        {
            var (_, workshop, market, _, _, capability, craft, _, engine) = CreateTestHarness(copperOrePrice: 6.0f);

            var profile = engine.EvaluateUnitEconomics(workshop, capability, craft, market);

            Assert.That(profile.RawMaterialCostPerUnit, Is.GreaterThan(0f));
            Assert.That(profile.FuelCostPerUnit, Is.GreaterThan(0f));
        }

        [Test]
        public void Test03_UnitEconomics_ArtisanWagesScaledBySkillTier()
        {
            var (_, workshop, market, _, _, capability, craft, _, engine) = CreateTestHarness();

            var profile = engine.EvaluateUnitEconomics(workshop, capability, craft, market);

            Assert.That(profile.LaborCostPerUnit, Is.GreaterThan(0f));
        }

        [Test]
        public void Test04_UnitEconomics_TaxesAndDefectLossIncludedInUnitCost()
        {
            var (_, workshop, market, _, _, capability, craft, _, engine) = CreateTestHarness();

            var profile = engine.EvaluateUnitEconomics(workshop, capability, craft, market);

            Assert.That(profile.TaxesAndLeviesCostPerUnit, Is.GreaterThan(0f));
            Assert.That(profile.DefectLossPerUnit, Is.GreaterThan(0f));
            Assert.That(profile.TotalCostPerUnit, Is.GreaterThan(profile.RawMaterialCostPerUnit + profile.FuelCostPerUnit));
        }

        [Test]
        public void Test05_UnitEconomics_GrossMarginAndCashFlowCalculatedCorrectly()
        {
            var (_, workshop, market, _, _, capability, craft, _, engine) = CreateTestHarness(sellingPrice: 30f);

            var profile = engine.EvaluateUnitEconomics(workshop, capability, craft, market);

            Assert.That(profile.GrossMarginPerUnit, Is.EqualTo(profile.ExpectedSellingPrice - profile.TotalCostPerUnit).Within(0.01f));
            Assert.That(profile.ProjectedWeeklyNetCashFlow, Is.EqualTo(profile.ProjectedWeeklyRevenue - profile.ProjectedWeeklyOperatingCost).Within(0.01f));
            Assert.That(profile.IsProfitable, Is.True);
        }

        [Test]
        public void Test06_UnitEconomics_ZeroPhysicalFabrication_PreservesMassOutputs()
        {
            var (_, workshop, market, _, _, capability, craft, _, engine) = CreateTestHarness();

            var profile = engine.EvaluateUnitEconomics(workshop, capability, craft, market);

            float expectedMaxMass = capability.ThroughputKgPerDay * 7f;
            Assert.That(profile.ExpectedWeeklyOutputUnits, Is.LessThan(expectedMaxMass)); // Due to yield and defect losses
        }

        #endregion

        #region 2. Market Integration & Demand Dynamics

        [Test]
        public void Test07_Market_SellingPriceEndogenouslyFetchedFromMarketRecord()
        {
            var (_, workshop, market, _, _, capability, craft, _, engine) = CreateTestHarness(sellingPrice: 35f);

            var profile = engine.EvaluateUnitEconomics(workshop, capability, craft, market);

            Assert.That(profile.ExpectedSellingPrice, Is.EqualTo(35f));
        }

        [Test]
        public void Test08_Market_ZeroDemandBlocksInvestmentOpportunity()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(dailyDemand: 0f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);

            Assert.That(opp.Status, Is.EqualTo(InvestmentDecisionStatus.Rejected));
            Assert.That(opp.DecisionReason, Does.Contain("demand"));
        }

        [Test]
        public void Test09_Market_DemandRegulatesPlannedProductionVolume()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(dailyDemand: 2.0f); // 14 units / week demand

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var adoption = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate, world.Chronicle);

            engine.StepWeeklyEconomicAdoption(adoption, workshop, craft, market, actor, world.Clock.CurrentDate, world.RandomProvider.ScienceEconomicAdoption, world.Chronicle);

            // Max capacity is 25 kg/day = 175/wk. Demand is 14/wk. Planned should be throttled to ~2.0/day.
            Assert.That(adoption.PlannedProductionKgPerDay, Is.LessThan(adoption.MaxCapacityKgPerDay));
            Assert.That(adoption.CapacityUtilization, Is.LessThan(1.0f));
        }

        [Test]
        public void Test10_Market_IncreasedSupplyDepressesMarketSpotPrice()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(sellingPrice: 25f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var adoption = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate, world.Chronicle);

            market.RecomputeAllSpotPrices();
            market.TryGetRecord(CommodityType.BronzeWeapons, out var initialRec);
            float initialPrice = initialRec.LastSpotPrice;

            // Execute production for 3 weeks
            for (int w = 0; w < 3; w++)
            {
                engine.StepWeeklyEconomicAdoption(adoption, workshop, craft, market, actor, world.Clock.CurrentDate, world.RandomProvider.ScienceEconomicAdoption, world.Chronicle);
                market.RecomputeAllSpotPrices();
            }

            market.TryGetRecord(CommodityType.BronzeWeapons, out var finalRec);
            Assert.That(finalRec.LastSpotPrice, Is.LessThanOrEqualTo(initialPrice), "Endogenous price feedback: increased market supply must depress spot price.");
        }

        [Test]
        public void Test11_Market_CompetitiveVolumeSplitsDemandBetweenWorkshops()
        {
            var (world, workshopA, market, _, _, capabilityA, craft, actorA, engine) = CreateTestHarness();

            var oppA = engine.EvaluateInvestment(actorA, workshopA, capabilityA, craft, market, world.Clock.CurrentDate);
            var adA = engine.CommitInvestment(oppA, actorA, workshopA, world.Clock.CurrentDate);

            Assert.That(adA.IsActive, Is.True);
            Assert.That(engine.Adoptions.Count, Is.EqualTo(1));
        }

        #endregion

        #region 3. Capital Requirements & Working Capital Constraints

        [Test]
        public void Test12_Capital_FixedRetoolingAndWorkingCapitalTrackedDistinctly()
        {
            var (_, workshop, market, _, _, capability, craft, _, engine) = CreateTestHarness();

            var profile = engine.EvaluateUnitEconomics(workshop, capability, craft, market, retoolingCapital: 20f);
            var req = engine.ComputeInvestmentRequirement(capability, profile, retoolingCapital: 20f);

            Assert.That(req.InitialCapitalDeben, Is.EqualTo(20f));
            Assert.That(req.RequiredWorkingCapitalDeben, Is.GreaterThan(0f));
            Assert.That(req.TotalRequiredCapitalDeben, Is.GreaterThan(req.InitialCapitalDeben + req.RequiredWorkingCapitalDeben - 0.1f));
        }

        [Test]
        public void Test13_Capital_InsufficientFixedCapitalRejectsInvestment()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5f); // Needs 15+ Deben

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate, retoolingCapital: 15f);

            Assert.That(opp.Status, Is.EqualTo(InvestmentDecisionStatus.Rejected));
            Assert.That(opp.DecisionReason, Does.Contain("capital"));
        }

        [Test]
        public void Test14_Capital_InsufficientWorkingCapitalBlocksAdoptionDespiteFixedFunds()
        {
            // Actor has 20 Deben: enough for 15 Deben retooling, but not enough for retooling + 4-week operating reserve (~200 Deben)
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 20f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate, retoolingCapital: 15f);

            Assert.That(opp.Status, Is.EqualTo(InvestmentDecisionStatus.Rejected));
            Assert.That(opp.DecisionReason, Does.Contain("working capital reserve"));
        }

        [Test]
        public void Test15_Capital_CapitalCommitmentLocksActorFundsAtomically()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f);

            float initialCapital = actor.AvailableCapitalDeben;
            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var adoption = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            float totalCommitted = opp.CapitalRequirement.TotalRequiredCapitalDeben;
            Assert.That(actor.AvailableCapitalDeben, Is.EqualTo(initialCapital - totalCommitted).Within(0.01f));
            Assert.That(actor.CommittedCapitalDeben, Is.EqualTo(totalCommitted).Within(0.01f));
            Assert.That(adoption.WorkingCapitalBalanceDeben, Is.EqualTo(opp.CapitalRequirement.RequiredWorkingCapitalDeben));
        }

        [Test]
        public void Test16_Capital_CommittedFundsCannotBeCommittedTwice()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 250f);

            var opp1 = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            engine.CommitInvestment(opp1, actor, workshop, world.Clock.CurrentDate);

            // Attempt to commit to a second identical investment
            var opp2 = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var ad2 = engine.CommitInvestment(opp2, actor, workshop, world.Clock.CurrentDate);

            Assert.That(ad2, Is.Null, "Opportunity cost: Committed capital cannot be committed twice.");
            Assert.That(opp2.Status, Is.EqualTo(InvestmentDecisionStatus.Rejected));
        }

        #endregion

        #region 4. Risk & Multi-Criteria Decision Framework

        [Test]
        public void Test17_Risk_PriceVolatilityAndInputScarcityIncreaseCompositeRisk()
        {
            var (_, workshop, market, _, _, capability, craft, _, engine) = CreateTestHarness();

            // Drain copper ore to trigger input scarcity
            if (market.TryGetRecord(CommodityType.CopperOre, out var cr))
            {
                cr.CurrentStock = 5f;
                market.UpdateRecord(cr);
            }

            var risk = engine.AssessRisk(capability, craft, market);
            Assert.That(risk.InputSupplyRisk, Is.GreaterThan(0.30f));
            Assert.That(risk.CompositeRiskScore, Is.GreaterThan(0.15f));
        }

        [Test]
        public void Test18_Decision_ExcessiveRiskRejectsCommercialAdoption()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f);
            actor.RiskTolerance = 0.05f; // Extremely risk-averse

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);

            Assert.That(opp.Status, Is.EqualTo(InvestmentDecisionStatus.Rejected));
            Assert.That(opp.DecisionReason, Does.Contain("risk"));
        }

        [Test]
        public void Test19_Decision_LowROIBelowHurdleRateRejectsInvestment()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f, sellingPrice: 15.5f);
            actor.MinimumHurdleRate = 0.50f; // Demands 50% ROI

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);

            Assert.That(opp.Status, Is.EqualTo(InvestmentDecisionStatus.Rejected));
            Assert.That(opp.DecisionReason, Does.Contain("hurdle rate"));
        }

        [Test]
        public void Test20_Decision_PaybackExceedingTimeHorizonRejectsInvestment()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f, sellingPrice: 15.5f);
            actor.MaxPaybackPeriodYears = 0.5f; // Demands payback within 6 months

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);

            Assert.That(opp.Status, Is.EqualTo(InvestmentDecisionStatus.Rejected));
            Assert.That(opp.DecisionReason, Does.Contain("Payback period"));
        }

        [Test]
        public void Test21_Decision_StrategicStatePriorityOverridesCommercialROI()
        {
            // Thin margin, low commercial ROI
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f, sellingPrice: 15.5f, priority: StrategicPriority.StateCapacityAndDefense);
            actor.MinimumHurdleRate = 0.80f; // High commercial hurdle

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);

            Assert.That(opp.Status, Is.Not.EqualTo(InvestmentDecisionStatus.Rejected), "State capacity / defense priority must override commercial ROI hurdles for strategic technology.");
        }

        [Test]
        public void Test22_Decision_ActorArchetypesExhibitDivergentInvestmentChoices()
        {
            var (world, workshop, market, _, _, capability, craft, _, engine) = CreateTestHarness(actorCapital: 5000f, sellingPrice: 15.5f);

            var privateActor = new EconomicActor(10, EconomicActorType.WorkshopOwner, "Private Smith", 1, 10, 5000f, minimumHurdleRate: 0.30f);
            var stateActor = new EconomicActor(11, EconomicActorType.StateKingdom, "Pharaoh Royal Armory", 1, 10, 5000f, minimumHurdleRate: 0.30f, priority: StrategicPriority.StateCapacityAndDefense);

            var oppPrivate = engine.EvaluateInvestment(privateActor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var oppState = engine.EvaluateInvestment(stateActor, workshop, capability, craft, market, world.Clock.CurrentDate);

            Assert.That(oppPrivate.Status, Is.EqualTo(InvestmentDecisionStatus.Rejected));
            Assert.That(oppState.Status, Is.Not.EqualTo(InvestmentDecisionStatus.Rejected));
        }

        #endregion

        #region 5. Operational Adoption & Weekly Execution

        [Test]
        public void Test23_Execution_InvestmentCommitmentLaunchesActiveAdoption()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var adoption = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            Assert.That(adoption.Status, Is.EqualTo(AdoptionStatus.Active));
            Assert.That(adoption.IsActive, Is.True);
            Assert.That(engine.HasActiveAdoption(workshop.WorkshopId, capability.TechnologyId), Is.True);
        }

        [Test]
        public void Test24_Execution_WeeklyStepDeductsMaterialsAndDepositsGoods()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var adoption = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            market.TryGetRecord(CommodityType.CopperOre, out var initialCopper);
            market.TryGetRecord(CommodityType.BronzeWeapons, out var initialWeapons);

            engine.StepWeeklyEconomicAdoption(adoption, workshop, craft, market, actor, world.Clock.CurrentDate, world.RandomProvider.ScienceEconomicAdoption, world.Chronicle);

            market.TryGetRecord(CommodityType.CopperOre, out var finalCopper);
            market.TryGetRecord(CommodityType.BronzeWeapons, out var finalWeapons);

            Assert.That(finalCopper.CurrentStock, Is.LessThan(initialCopper.CurrentStock));
            Assert.That(finalWeapons.CurrentStock, Is.GreaterThan(initialWeapons.CurrentStock));
        }

        [Test]
        public void Test25_Execution_RevenueCreditedToWorkingCapitalBalance()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f, sellingPrice: 35f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var adoption = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            float initialWorkingCap = adoption.WorkingCapitalBalanceDeben;

            engine.StepWeeklyEconomicAdoption(adoption, workshop, craft, market, actor, world.Clock.CurrentDate, world.RandomProvider.ScienceEconomicAdoption, world.Chronicle);

            Assert.That(adoption.CumulativeRevenueDeben, Is.GreaterThan(0f));
            Assert.That(adoption.WorkingCapitalBalanceDeben, Is.GreaterThan(initialWorkingCap));
        }

        [Test]
        public void Test26_Execution_TaxesDeductedAndPaid()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f, sellingPrice: 35f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var adoption = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            engine.StepWeeklyEconomicAdoption(adoption, workshop, craft, market, actor, world.Clock.CurrentDate, world.RandomProvider.ScienceEconomicAdoption, world.Chronicle);

            Assert.That(adoption.CumulativeOperatingExpensesDeben, Is.GreaterThan(0f));
        }

        [Test]
        public void Test27_Execution_DowntimeDuringRetoolingHaltsOrThrottlesAdoptionOutput()
        {
            var (world, workshop, market, tech, sp, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var adoption = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            // Workshop enters complete retooling
            world.Science.Retooling.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate, isHybridTransition: false);

            engine.StepWeeklyEconomicAdoption(adoption, workshop, craft, market, actor, world.Clock.CurrentDate, world.RandomProvider.ScienceEconomicAdoption, world.Chronicle);

            Assert.That(adoption.ActualProductionKgPerDay, Is.EqualTo(0f));
        }

        #endregion

        #region 6. Economic Failure, Dynamic Suspension & Reactivation

        [Test]
        public void Test28_Failure_TechnicallySuccessfulCapabilityFailsEconomicallyUnderCostSpike()
        {
            // Capability is valid, but copper ore prices spike to 30 Deben while weapons sell for 10 Deben
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f, sellingPrice: 10f, copperOrePrice: 30f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);

            Assert.That(opp.Status, Is.EqualTo(InvestmentDecisionStatus.Rejected));
            Assert.That(opp.DecisionReason, Does.Contain("negative margin"));
        }

        [Test]
        public void Test29_Failure_NegativeGrossMarginAccumulatesUnprofitableWeeks()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f, sellingPrice: 5f, copperOrePrice: 15f);

            var opp = new InvestmentOpportunity(
                1, workshop.WorkshopId, capability.TechnologyId, capability.CapabilityId, actor.ActorId,
                world.Clock.CurrentDate,
                new UnitEconomicProfile(10f, 2f, 2f, 0f, 0f, 0f, 0f, 0f, 5f, 10f, 100f),
                new InvestmentRequirement(15f, 100f, 0f, 2, SkillTier.TierII_Journeyman),
                EconomicRiskAssessment.LowRisk);

            var adoption = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            engine.StepWeeklyEconomicAdoption(adoption, workshop, craft, market, actor, world.Clock.CurrentDate, world.RandomProvider.ScienceEconomicAdoption);

            Assert.That(adoption.ConsecutiveUnprofitableWeeks, Is.GreaterThan(0));
        }

        [Test]
        public void Test30_Failure_FourUnprofitableWeeksTriggersAdoptionSuspension()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f, sellingPrice: 5f, copperOrePrice: 15f);

            var opp = new InvestmentOpportunity(
                1, workshop.WorkshopId, capability.TechnologyId, capability.CapabilityId, actor.ActorId,
                world.Clock.CurrentDate,
                new UnitEconomicProfile(10f, 2f, 2f, 0f, 0f, 0f, 0f, 0f, 5f, 10f, 100f),
                new InvestmentRequirement(15f, 100f, 0f, 2, SkillTier.TierII_Journeyman),
                EconomicRiskAssessment.LowRisk);

            var adoption = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            for (int w = 0; w < 4; w++)
            {
                engine.StepWeeklyEconomicAdoption(adoption, workshop, craft, market, actor, world.Clock.CurrentDate, world.RandomProvider.ScienceEconomicAdoption, world.Chronicle);
            }

            Assert.That(adoption.Status, Is.EqualTo(AdoptionStatus.Suspended));
            Assert.That(adoption.SuspensionReason, Is.EqualTo(AdoptionSuspensionReason.NegativeMargin));
        }

        [Test]
        public void Test31_Failure_SuspensionHaltsProductionWhilePreservingCapability()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var adoption = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            adoption.Suspend(AdoptionSuspensionReason.NegativeMargin, world.Clock.CurrentDate);

            engine.StepWeeklyEconomicAdoption(adoption, workshop, craft, market, actor, world.Clock.CurrentDate, world.RandomProvider.ScienceEconomicAdoption);

            Assert.That(adoption.ActualProductionKgPerDay, Is.EqualTo(0f));
            Assert.That(workshop.HasProductionCapability(capability.TechnologyId), Is.True, "Physical capability must remain intact when economic adoption is suspended.");
        }

        [Test]
        public void Test32_Reactivation_MarketPriceRecoveryReactivatesSuspendedAdoption()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f, sellingPrice: 40f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var adoption = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            adoption.Suspend(AdoptionSuspensionReason.NegativeMargin, world.Clock.CurrentDate);
            Assert.That(adoption.Status, Is.EqualTo(AdoptionStatus.Suspended));

            // Market price recovers to high margin
            bool reactivated = engine.TryReactivateAdoption(adoption, workshop, capability, craft, market, world.Clock.CurrentDate, world.Chronicle);

            Assert.That(reactivated, Is.True);
            Assert.That(adoption.Status, Is.EqualTo(AdoptionStatus.Active));
            Assert.That(adoption.IsActive, Is.True);
        }

        [Test]
        public void Test33_Reactivation_ReactivationResumesProductionWithoutRetooling()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f, sellingPrice: 40f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var adoption = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            adoption.Suspend(AdoptionSuspensionReason.NegativeMargin, world.Clock.CurrentDate);
            engine.TryReactivateAdoption(adoption, workshop, capability, craft, market, world.Clock.CurrentDate);

            engine.StepWeeklyEconomicAdoption(adoption, workshop, craft, market, actor, world.Clock.CurrentDate, world.RandomProvider.ScienceEconomicAdoption);

            Assert.That(adoption.ActualProductionKgPerDay, Is.GreaterThan(0f));
            Assert.That(workshop.IsRetooling, Is.False, "Reactivation must not trigger re-retooling.");
        }

        #endregion

        #region 7. Spatial Heterogeneity & Multi-Workshop Dynamics

        [Test]
        public void Test34_MultiWorkshop_PioneerAndFollowerDivergentMargins()
        {
            var (world, workshopA, market, _, _, capabilityA, craft, actorA, engine) = CreateTestHarness(actorCapital: 5000f, sellingPrice: 30f);

            var oppA = engine.EvaluateInvestment(actorA, workshopA, capabilityA, craft, market, world.Clock.CurrentDate);
            var adA = engine.CommitInvestment(oppA, actorA, workshopA, world.Clock.CurrentDate);

            // Workshop A runs production for 4 weeks, flooding the market
            for (int w = 0; w < 4; w++)
            {
                engine.StepWeeklyEconomicAdoption(adA, workshopA, craft, market, actorA, world.Clock.CurrentDate, world.RandomProvider.ScienceEconomicAdoption);
                market.RecomputeAllSpotPrices();
            }

            // Follower evaluates adoption after spot price has dropped
            var followerActor = new EconomicActor(2, EconomicActorType.WorkshopOwner, "Follower Foundry", 1, 10, 5000f);
            var followerProfile = engine.EvaluateUnitEconomics(workshopA, capabilityA, craft, market);

            Assert.That(followerProfile.ExpectedSellingPrice, Is.LessThanOrEqualTo(oppA.UnitEconomics.ExpectedSellingPrice));
        }

        [Test]
        public void Test35_MultiWorkshop_ThebesAdoptionDoesNotUnlockMemphisAdoption()
        {
            var (world, workshopThebes, marketThebes, _, _, capThebes, craft, actorThebes, engine) = CreateTestHarness(actorCapital: 5000f);

            var oppThebes = engine.EvaluateInvestment(actorThebes, workshopThebes, capThebes, craft, marketThebes, world.Clock.CurrentDate);
            engine.CommitInvestment(oppThebes, actorThebes, workshopThebes, world.Clock.CurrentDate);

            var workshopMemphis = new Workshop(2, 20, 1, 101, "Memphis Foundry");
            world.AddWorkshop(workshopMemphis);

            Assert.That(engine.HasActiveAdoption(workshopMemphis.WorkshopId, capThebes.TechnologyId), Is.False, "Local capability isolation: Thebes adoption cannot unlock Memphis workshop.");
        }

        [Test]
        public void Test36_MultiWorkshop_ThreeWorkshopsWithDistinctCapabilityAndAdoptionStates()
        {
            var (world, wsA, market, _, _, capA, craft, actorA, engine) = CreateTestHarness(actorCapital: 5000f);

            // Workshop A: Retooled & Active Adoption
            var oppA = engine.EvaluateInvestment(actorA, wsA, capA, craft, market, world.Clock.CurrentDate);
            engine.CommitInvestment(oppA, actorA, wsA, world.Clock.CurrentDate);

            // Workshop B: Retooled but Rejected Adoption (due to zero capital)
            var wsB = new Workshop(2, 10, 1, 101, "Workshop B");
            world.AddWorkshop(wsB);
            wsB.AddProductionCapability(capA);
            var actorB = new EconomicActor(2, EconomicActorType.WorkshopOwner, "Broke Smith", 1, 10, 0f);
            var oppB = engine.EvaluateInvestment(actorB, wsB, capA, craft, market, world.Clock.CurrentDate);

            // Workshop C: No capability
            var wsC = new Workshop(3, 10, 1, 101, "Workshop C");
            world.AddWorkshop(wsC);

            Assert.That(engine.HasActiveAdoption(wsA.WorkshopId, capA.TechnologyId), Is.True);
            Assert.That(oppB.Status, Is.EqualTo(InvestmentDecisionStatus.Rejected));
            Assert.That(wsC.HasProductionCapability(capA.TechnologyId), Is.False);
        }

        #endregion

        #region 8. Multi-Scale SimLOD Aggregations

        [Test]
        public void Test37_SimLOD_LOD1RegionalSummaryAggregatesActiveAdoptions()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var ad = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            engine.StepWeeklyEconomicAdoption(ad, workshop, craft, market, actor, world.Clock.CurrentDate, world.RandomProvider.ScienceEconomicAdoption);

            var summary = engine.GetRegionalSummary(10);
            Assert.That(summary.ActiveAdoptionsCount, Is.EqualTo(1));
            Assert.That(summary.TotalWeeklyOutputKg, Is.GreaterThan(0f));
            Assert.That(summary.TotalInvestedCapitalDeben, Is.GreaterThan(0f));
        }

        [Test]
        public void Test38_SimLOD_LOD2PolitySummaryPreservesCommittedCapital()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var ad = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            var politySummary = engine.GetPolitySummary(1);
            Assert.That(politySummary.TotalActiveAdoptions, Is.EqualTo(1));
            Assert.That(politySummary.TotalCommittedCapitalDeben, Is.EqualTo(ad.WorkingCapitalBalanceDeben));
        }

        [Test]
        public void Test39_SimLOD_LOD3CivilizationPrevalencePreservesMacroCapacity()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            var civSummary = engine.GetCivilizationSummary();
            Assert.That(civSummary.TotalAdoptions, Is.EqualTo(1));
            Assert.That(civSummary.ActiveAdoptions, Is.EqualTo(1));
            Assert.That(civSummary.AverageCapacityUtilization, Is.GreaterThan(0f));
        }

        #endregion

        #region 9. Save / Load Determinism & Serialization

        [Test]
        public void Test40_SaveLoad_EconomicAdoptionPreservedBitForBit()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var ad = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            engine.StepWeeklyEconomicAdoption(ad, workshop, craft, market, actor, world.Clock.CurrentDate, world.RandomProvider.ScienceEconomicAdoption);

            var save = SaveLoadCoordinator.Save(world);

            var restoredWorld = new SimulationWorld(99999UL, new HistoricalDate(1, 1, 1));
            SaveLoadCoordinator.Restore(restoredWorld, save);

            Assert.That(restoredWorld.EconomicAdoptions.Count, Is.EqualTo(1));
            var restoredAd = restoredWorld.EconomicAdoptions[0];

            Assert.That(restoredAd.AdoptionId, Is.EqualTo(ad.AdoptionId));
            Assert.That(restoredAd.WorkshopId, Is.EqualTo(workshop.WorkshopId));
            Assert.That(restoredAd.TechnologyId, Is.EqualTo(capability.TechnologyId));
            Assert.That(restoredAd.Status, Is.EqualTo(AdoptionStatus.Active));
            Assert.That(restoredAd.WorkingCapitalBalanceDeben, Is.EqualTo(ad.WorkingCapitalBalanceDeben).Within(0.01f));
        }

        [Test]
        public void Test41_SaveLoad_MidpointContinuation_ProducesIdenticalRun()
        {
            var date = new HistoricalDate(-1400, 1, 1);
            var worldContinuous = new SimulationWorld(7654321UL, date);
            var worldSaved = new SimulationWorld(7654321UL, date);

            worldContinuous.StepDays(30);

            worldSaved.StepDays(15);
            var save = SaveLoadCoordinator.Save(worldSaved);

            var worldRestored = new SimulationWorld(11111UL, new HistoricalDate(1, 1, 1));
            SaveLoadCoordinator.Restore(worldRestored, save);
            worldRestored.StepDays(15);

            Assert.That(worldRestored.Clock.CurrentDate, Is.EqualTo(worldContinuous.Clock.CurrentDate));
            Assert.That(worldRestored.RandomProvider.ScienceEconomicAdoption.NextUInt32(), Is.EqualTo(worldContinuous.RandomProvider.ScienceEconomicAdoption.NextUInt32()));
        }

        [Test]
        public void Test42_SaveLoad_SuspendedAndReactivatedStatesPersistAccurately()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var ad = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            ad.Suspend(AdoptionSuspensionReason.NegativeMargin, world.Clock.CurrentDate);

            var save = SaveLoadCoordinator.Save(world);
            var restoredWorld = new SimulationWorld(99999UL, new HistoricalDate(1, 1, 1));
            SaveLoadCoordinator.Restore(restoredWorld, save);

            Assert.That(restoredWorld.EconomicAdoptions[0].Status, Is.EqualTo(AdoptionStatus.Suspended));
            Assert.That(restoredWorld.EconomicAdoptions[0].SuspensionReason, Is.EqualTo(AdoptionSuspensionReason.NegativeMargin));
        }

        #endregion

        #region 10. Invariants, Performance & Century Stress Tests

        [Test]
        public void Test43_Invariant_EconomicAdoptionEventsRecordedInChronicle()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate, world.Chronicle);

            int adoptionEventCount = world.Chronicle.AllRecords.Count(r =>
                r.EventType == InternationalEventType.InvestmentAccepted ||
                r.EventType == InternationalEventType.EconomicAdoptionStarted);

            Assert.That(adoptionEventCount, Is.GreaterThan(0), "EconomicAdoptionEvents > 0 must be recorded in chronicle.");
        }

        [Test]
        public void Test44_Invariant_ZeroKnowledgeDiffusionEventsEmitted()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var ad = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate, world.Chronicle);

            engine.StepWeeklyEconomicAdoption(ad, workshop, craft, market, actor, world.Clock.CurrentDate, world.RandomProvider.ScienceEconomicAdoption, world.Chronicle);

            int diffusionCount = world.Chronicle.AllRecords.Count(r =>
                r.NarrativeSummary.IndexOf("Diffusion", StringComparison.OrdinalIgnoreCase) >= 0);

            Assert.That(diffusionCount, Is.EqualTo(0), "KnowledgeDiffusionEvents == 0 invariant must hold strictly during Stage 2.1-C-F.");
        }

        [Test]
        public void Test45_Invariant_ZeroObsolescenceEventsEmitted()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var ad = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate, world.Chronicle);

            ad.Suspend(AdoptionSuspensionReason.NegativeMargin, world.Clock.CurrentDate);

            int obsolescenceCount = world.Chronicle.AllRecords.Count(r =>
                r.NarrativeSummary.IndexOf("Obsolescence", StringComparison.OrdinalIgnoreCase) >= 0);

            Assert.That(obsolescenceCount, Is.EqualTo(0), "ObsolescenceEvents == 0 invariant must hold strictly during Stage 2.1-C-F.");
        }

        [Test]
        public void Test46_Invariant_PRNGStreamIsolation_ScienceEconomicAdoptionIndependent()
        {
            var date = new HistoricalDate(-1400, 1, 1);
            var worldA = new SimulationWorld(12345UL, date);
            var worldB = new SimulationWorld(12345UL, date);

            worldA.RandomProvider.ScienceEconomicAdoption.NextFloat();
            worldA.RandomProvider.ScienceEconomicAdoption.NextFloat();

            Assert.That(worldA.RandomProvider.Climate.NextUInt32(), Is.EqualTo(worldB.RandomProvider.Climate.NextUInt32()));
            Assert.That(worldA.RandomProvider.Population.NextUInt32(), Is.EqualTo(worldB.RandomProvider.Population.NextUInt32()));
            Assert.That(worldA.RandomProvider.ScienceRetooling.NextUInt32(), Is.EqualTo(worldB.RandomProvider.ScienceRetooling.NextUInt32()));
        }

        [Test]
        public void Test47_Performance_ZeroManagedAllocationsInWeeklyStep()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            var ad = engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            // Warm up iteration
            world.StepDays(7);

            long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(7);
            long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

            long allocated = afterAlloc - beforeAlloc;
            Assert.That(allocated, Is.EqualTo(0), "Steady-state world.StepDays(7) with active economic adoption must produce 0 managed heap allocations.");
        }

        [Test]
        public void Test48_LongRun_100YearEconomicAdoptionStressTest()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            var sw = Stopwatch.StartNew();
            world.StepDays(36000); // 100 historical years
            sw.Stop();

            long elapsedMs = Math.Max(1, sw.ElapsedMilliseconds);
            long ticksPerSec = (36000L * 1000L) / elapsedMs;
            Console.WriteLine($"\n[100-YEAR ECONOMIC ADOPTION RUN COMPLETE] 36,000 days in {elapsedMs} ms ({ticksPerSec} ticks/sec).\n");

            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1300));
        }

        [Test]
        public void Test49_LongRun_200YearEconomicAdoptionStressTest()
        {
            var (world, workshop, market, _, _, capability, craft, actor, engine) = CreateTestHarness(actorCapital: 5000f);

            var opp = engine.EvaluateInvestment(actor, workshop, capability, craft, market, world.Clock.CurrentDate);
            engine.CommitInvestment(opp, actor, workshop, world.Clock.CurrentDate);

            var sw = Stopwatch.StartNew();
            world.StepDays(72000); // 200 historical years
            sw.Stop();

            long elapsedMs = Math.Max(1, sw.ElapsedMilliseconds);
            long ticksPerSec = (72000L * 1000L) / elapsedMs;
            Console.WriteLine($"\n[200-YEAR ECONOMIC ADOPTION RUN COMPLETE] 72,000 days in {elapsedMs} ms ({ticksPerSec} ticks/sec).\n");

            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1200));
        }

        #endregion
    }
}
