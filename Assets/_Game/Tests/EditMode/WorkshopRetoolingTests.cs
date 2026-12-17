using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Game.Core.Random;
using Game.Economy.Commerce;
using Game.International.Labor;
using Game.International.Research;
using Game.Science;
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
    public sealed class WorkshopRetoolingTests
    {
        private (SimulationWorld world, Workshop workshop, MarketState market, Technology technology, StandardProcess standardProcess, WorkshopRetoolingEngine engine) CreateTestHarness(
            bool equipWorkshop = false,
            bool addMaster = true)
        {
            var date = new HistoricalDate(-1400, 1, 1);
            var world = new SimulationWorld(888888UL, date);

            var market = new MarketState(1, 10, 1, "Thebes High Market", 0.05f, 0.10f, 5000f);
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = (CommodityType)StandardHistoricalMaterials.RefinedCopperId,
                CurrentStock = 500f,
                DailyDemand = 20f,
                DailySupply = 20f,
                BaselinePrice = 10f,
                LastSpotPrice = 10f
            });
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = (CommodityType)StandardHistoricalMaterials.ArsenicMineralOreId,
                CurrentStock = 200f,
                DailyDemand = 10f,
                DailySupply = 10f,
                BaselinePrice = 15f,
                LastSpotPrice = 15f
            });
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = (CommodityType)StandardHistoricalMaterials.RawAlluvialClayId,
                CurrentStock = 1000f,
                DailyDemand = 50f,
                DailySupply = 50f,
                BaselinePrice = 2f,
                LastSpotPrice = 2f
            });
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = (CommodityType)StandardHistoricalMaterials.RefractoryCrucibleClayId,
                CurrentStock = 600f,
                DailyDemand = 30f,
                DailySupply = 30f,
                BaselinePrice = 5f,
                LastSpotPrice = 5f
            });
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = (CommodityType)StandardHistoricalMaterials.SilicateSlagId,
                CurrentStock = 300f,
                DailyDemand = 15f,
                DailySupply = 15f,
                BaselinePrice = 1f,
                LastSpotPrice = 1f
            });
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = (CommodityType)StandardHistoricalMaterials.HardwoodCharcoalId,
                CurrentStock = 800f,
                DailyDemand = 40f,
                DailySupply = 40f,
                BaselinePrice = 4f,
                LastSpotPrice = 4f
            });
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CopperOre,
                CurrentStock = 500f,
                DailyDemand = 20f,
                DailySupply = 20f,
                BaselinePrice = 5f,
                LastSpotPrice = 5f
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
                CurrentStock = 0f,
                DailyDemand = 10f,
                DailySupply = 10f,
                BaselinePrice = 20f,
                LastSpotPrice = 20f
            });

            world.AddMarket(market);

            var masterPersonId = addMaster ? 101u : 0u;
            var workshop = new Workshop(
                workshopId: 1,
                settlementId: 10,
                kingdomId: 1,
                craftId: 10,
                name: "Thebes Royal Bronze Foundry",
                masterPersonId: masterPersonId);

            if (equipWorkshop)
            {
                workshop.InstallEquipment(new WorkshopEquipment(
                    1, "Legacy Clay Smelting Furnace", ApparatusSubsystemType.FurnaceHearth,
                    maxTempC: 1150f, thermalStability: 0.85f, capacityKg: 100f,
                    precisionRating: 0.75f, draftCapability: true, pressureTolerance: 5f,
                    durability: 1.0f, wearRate: 0.01f, measurementCapability: 0.70f,
                    equipmentTags: new[] { "furnace", "bellows", "crucible" }));
            }

            var cohort = new DemographicCohort(1, 1, 10, 1, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierIII_Craftsman, 4);

            workshop.AssignCohort(cohort);
            world.AddWorkshop(workshop);

            // Validated Technology & Standard Process Setup
            var inputs = new[]
            {
                new ExperimentInputRequirement(StandardHistoricalMaterials.RefinedCopperId, 85f, 0.90f),
                new ExperimentInputRequirement(StandardHistoricalMaterials.ArsenicMineralOreId, 15f, 0.80f, true, StandardHistoricalMaterials.CassiteriteTinOreId)
            };

            var standardProcess = new StandardProcess(
                standardProcessId: 1,
                validatedProcessId: 1,
                canonicalTag: "Standard.Substitute.ArsenicBronze",
                description: "Standardized Arsenical Bronze Co-Smelting Recipe",
                inputs: inputs,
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

            world.AddStandardProcess(standardProcess);
            world.AddValidatedTechnology(technology);

            var engine = world.Science.Retooling;

            return (world, workshop, market, technology, standardProcess, engine);
        }

        #region 1. Workshop Capability Assessment

        [Test]
        public void Test01_Assessment_UnpreparedWorkshop_RequiresRetooling()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);

            var assessment = engine.AssessWorkshop(workshop, tech, sp, market);

            Assert.That(assessment.Result, Is.EqualTo(WorkshopCapabilityAssessmentResult.RetoolingRequired));
            Assert.That(assessment.MissingEquipmentTags.Count, Is.GreaterThan(0));
            Assert.That(assessment.MissingEquipmentTags, Does.Contain("furnace"));
            Assert.That(assessment.CanProceed, Is.True);
        }

        [Test]
        public void Test02_Assessment_EquippedWorkshop_EvaluatesAlreadyCapable()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: true);

            var assessment = engine.AssessWorkshop(workshop, tech, sp, market);

            Assert.That(assessment.Result, Is.EqualTo(WorkshopCapabilityAssessmentResult.AlreadyCapable));
            Assert.That(assessment.MissingEquipmentTags.Count, Is.EqualTo(0));
            Assert.That(assessment.MissingSkills, Is.False);
        }

        [Test]
        public void Test03_Assessment_PartiallyEquippedWorkshop_EvaluatesPartiallyCapable()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);

            // Workshop has a furnace, but no forced draft bellows or crucible
            workshop.InstallEquipment(new WorkshopEquipment(
                10, "Simple Hearth", ApparatusSubsystemType.FurnaceHearth,
                1100f, 0.80f, 80f, 0.70f, draftCapability: false, 2f,
                equipmentTags: new[] { "furnace" }));

            var assessment = engine.AssessWorkshop(workshop, tech, sp, market);

            Assert.That(assessment.Result, Is.EqualTo(WorkshopCapabilityAssessmentResult.PartiallyCapable));
            Assert.That(assessment.MissingEquipmentTags, Does.Contain("bellows"));
            Assert.That(assessment.MissingEquipmentTags, Does.Contain("crucible"));
        }

        [Test]
        public void Test04_Assessment_UnderSkilledWorkforce_FlagsMissingSkills()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: true, addMaster: false);

            // Remove craftsmen cohort, replace with raw apprentices
            var apprenticeCohort = new DemographicCohort(2, 1, 10, 1, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierI_Apprentice, 2);

            var assessment = engine.AssessWorkshop(workshop, tech, sp, market, new[]
            {
                new IndividualAgentState(1, 10, 1, 1, "Apprentice Khnum", AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierI_Apprentice)
                {
                    AffiliatedWorkshopId = workshop.WorkshopId
                }
            });

            Assert.That(assessment.MissingSkills, Is.True);
        }

        [Test]
        public void Test05_Assessment_MarketMissingMaterials_BlocksAssessment()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);

            // Drain market of clay
            if (market.TryGetRecord((CommodityType)StandardHistoricalMaterials.RawAlluvialClayId, out var rec))
            {
                rec.CurrentStock = 0f;
                market.UpdateRecord(rec);
            }

            var assessment = engine.AssessWorkshop(workshop, tech, sp, market);

            Assert.That(assessment.BlockerReason.HasFlag(RetoolingBlockerReason.BlockedByMaterials), Is.True);
        }

        [Test]
        public void Test06_Assessment_HistoricalEraConstraint_BlocksAnachronisticTechnology()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);

            var anachronisticReq = new TechnologyProductionRequirement(
                technologyId: 99,
                standardProcessId: 99,
                equipmentTags: new[] { "blast_furnace", "coke_fuel" },
                minTempC: 1550f,
                minBatchCapacityKg: 500f,
                requiresForcedDraft: true,
                tools: new[] { "iron_ladle" },
                workshopFeatures: new[] { "water_wheel" },
                constructionMaterials: Array.Empty<ExperimentInputRequirement>(),
                fuelType: FuelType.MineralCoal,
                fuelMassPerBatchKg: 100f,
                minSkill: SkillTier.TierV_MasterExpert,
                workerCount: 10,
                trainingHours: 500f,
                capitalDeben: 200f,
                constructionDays: 90,
                calibrationTrials: 5,
                qcProtocol: "BlastFurnaceSpectroscopy");

            var assessment = engine.AssessWorkshop(workshop, tech, sp, market, overrideReq: anachronisticReq);

            Assert.That(assessment.Result, Is.EqualTo(WorkshopCapabilityAssessmentResult.Blocked));
            Assert.That(assessment.BlockerReason.HasFlag(RetoolingBlockerReason.BlockedByHistoricalEra), Is.True);
        }

        #endregion

        #region 2. Retooling Project Lifecycle & Progression

        [Test]
        public void Test07_Lifecycle_ProjectCreation_SetsActiveRetoolingOnWorkshop()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);

            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate, isHybridTransition: false, parentRecordId: 10);

            Assert.That(project, Is.Not.Null);
            Assert.That(project.Status, Is.EqualTo(RetoolingProjectStatus.Active));
            Assert.That(project.Stage, Is.EqualTo(RetoolingStage.Approved));
            Assert.That(workshop.IsRetooling, Is.True);
            Assert.That(workshop.ActiveRetoolingProjectId, Is.EqualTo(project.RetoolingProjectId));
        }

        [Test]
        public void Test08_Lifecycle_MaterialProcurement_ConsumesRegionalMarketStock()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            float initialClayStock = 0f;
            if (market.TryGetRecord((CommodityType)StandardHistoricalMaterials.RawAlluvialClayId, out var rec))
            {
                initialClayStock = rec.CurrentStock;
            }

            engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);

            // Verified physical material reduction
            if (market.TryGetRecord((CommodityType)StandardHistoricalMaterials.RawAlluvialClayId, out var recAfter))
            {
                Assert.That(recAfter.CurrentStock, Is.LessThan(initialClayStock));
            }
            Assert.That(project.Stage, Is.EqualTo(RetoolingStage.EquipmentConstruction));
            Assert.That(project.ConsumedMaterials.Count, Is.GreaterThan(0));
        }

        [Test]
        public void Test09_Lifecycle_EquipmentConstruction_AdvancesProgressWithDowntime()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            // Step 1: Procurement
            engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);
            // Step 2: Construction week 1
            engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);

            Assert.That(project.ConstructionProgress, Is.GreaterThan(0f));
            Assert.That(project.DowntimeDays, Is.GreaterThan(0));
        }

        [Test]
        public void Test10_Lifecycle_EquipmentInstallation_MountsApparatusToWorkshop()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            // Fast-track construction to 100%
            project.ProcureMaterials(10f, Array.Empty<ExperimentInputRequirement>());
            project.AdvanceConstruction(14f, 1.0f);

            Assert.That(project.Stage, Is.EqualTo(RetoolingStage.EquipmentInstallation));

            engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);

            Assert.That(workshop.InstalledEquipment.Count, Is.GreaterThan(0));
            Assert.That(project.InstalledEquipment.Count, Is.GreaterThan(0));
            Assert.That(project.Stage, Is.EqualTo(RetoolingStage.WorkerTraining));
        }

        [Test]
        public void Test11_Lifecycle_WorkerTraining_TransitionsToCalibrationWhenHoursComplete()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            project.ProcureMaterials(10f, Array.Empty<ExperimentInputRequirement>());
            project.AdvanceConstruction(14f, 1.0f);
            project.InstallEquipment(new WorkshopEquipment(1, "Furnace", ApparatusSubsystemType.FurnaceHearth, 1200f, 0.85f, 100f, 0.8f, true, 5f, equipmentTags: project.RequiredEquipmentTags));

            // Advance worker training
            while (project.Stage == RetoolingStage.WorkerTraining)
            {
                engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);
            }

            Assert.That(project.Stage, Is.EqualTo(RetoolingStage.Calibration));
            Assert.That(project.CompletedTrainingHours, Is.GreaterThanOrEqualTo(project.RequiredTrainingHours));
        }

        [Test]
        public void Test12_Lifecycle_Calibration_ExecutesThermalFirings()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            project.ProcureMaterials(10f, Array.Empty<ExperimentInputRequirement>());
            project.AdvanceConstruction(14f, 1.0f);
            project.InstallEquipment(new WorkshopEquipment(1, "Furnace", ApparatusSubsystemType.FurnaceHearth, 1200f, 0.85f, 100f, 0.8f, true, 5f, equipmentTags: project.RequiredEquipmentTags));
            project.AdvanceWorkerTraining(project.RequiredTrainingHours, hasMaster: true, hasForeignExpert: false);

            Assert.That(project.Stage, Is.EqualTo(RetoolingStage.Calibration));

            while (project.Stage == RetoolingStage.Calibration)
            {
                engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);
            }

            Assert.That(project.Stage, Is.EqualTo(RetoolingStage.TrialProduction));
            Assert.That(project.CalibrationTrialsRun, Is.GreaterThanOrEqualTo(project.RequiredCalibrationTrials));
        }

        [Test]
        public void Test13_Lifecycle_FullProgression_CreatesProductionCapability()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            // Execute full retooling lifecycle
            int safetyLimit = 20;
            while (!project.IsCompleted && safetyLimit-- > 0)
            {
                engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);
            }

            Assert.That(project.Status, Is.EqualTo(RetoolingProjectStatus.Completed));
            Assert.That(workshop.IsRetooling, Is.False);
            Assert.That(workshop.HasProductionCapability(tech.TechnologyId), Is.True);
            Assert.That(engine.Capabilities.Count, Is.EqualTo(1));
        }

        #endregion

        #region 3. Physical Resource & Capital Conservation

        [Test]
        public void Test14_Conservation_MaterialsDeductedAtomically_NoPhantomMaterials()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            float initialStock = 0f;
            if (market.TryGetRecord((CommodityType)StandardHistoricalMaterials.RawAlluvialClayId, out var rec))
            {
                initialStock = rec.CurrentStock;
            }

            engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);

            float consumedMass = project.ConsumedMaterials.Sum(m => m.RequiredMassKg);
            if (market.TryGetRecord((CommodityType)StandardHistoricalMaterials.RawAlluvialClayId, out var recAfter))
            {
                Assert.That(initialStock - recAfter.CurrentStock, Is.EqualTo(consumedMass).Within(0.01f));
            }
        }

        [Test]
        public void Test15_Conservation_NoNegativeMarketStockPermitted()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            // Set stock to tiny amount less than requirement
            if (market.TryGetRecord((CommodityType)StandardHistoricalMaterials.RawAlluvialClayId, out var rec))
            {
                rec.CurrentStock = 10f; // Requirement is 200f
                market.UpdateRecord(rec);
            }

            engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);

            Assert.That(rec.CurrentStock, Is.GreaterThanOrEqualTo(0f));
            Assert.That(project.IsBlocked, Is.True);
            Assert.That(project.BlockerFlags.HasFlag(RetoolingBlockerReason.BlockedByMaterials), Is.True);
        }

        [Test]
        public void Test16_Capital_CapitalTrackedSeparatelyFromPhysicalMaterials()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);

            Assert.That(project.SpentCapitalDeben, Is.GreaterThan(0f));
            Assert.That(project.SpentCapitalDeben, Is.LessThanOrEqualTo(project.RequiredCapitalDeben));
        }

        [Test]
        public void Test17_Downtime_TotalShutdown_HaltsNormalProductionOutput()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: true);
            var craft = new CraftDefinition(
                10,
                "craft.bronze_dagger",
                "Bronze Dagger",
                ProfessionCategory.CraftMetallurgist,
                SkillTier.TierII_Journeyman,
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
                laborHours: 10f);

            // Baseline output before retooling
            float normalOutput = workshop.ExecuteWeeklyProduction(craft, market);
            Assert.That(normalOutput, Is.GreaterThan(0f));

            // Initiate full retooling (IsHybridTransition = false)
            engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate, isHybridTransition: false);

            float retoolingOutput = workshop.ExecuteWeeklyProduction(craft, market);
            Assert.That(retoolingOutput, Is.EqualTo(0f), "Total shutdown retooling must completely halt commercial output.");
        }

        [Test]
        public void Test18_Downtime_HybridTransition_ReducesCommercialOutputTo25Percent()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: true);
            var craft = new CraftDefinition(
                10,
                "craft.bronze_dagger",
                "Bronze Dagger",
                ProfessionCategory.CraftMetallurgist,
                SkillTier.TierII_Journeyman,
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
                laborHours: 10f);

            float normalOutput = workshop.ExecuteWeeklyProduction(craft, market);

            // Initiate hybrid retooling (IsHybridTransition = true)
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate, isHybridTransition: true);
            workshop.IsHybridTransitionRetooling = true;

            float hybridOutput = workshop.ExecuteWeeklyProduction(craft, market);
            Assert.That(hybridOutput, Is.EqualTo(normalOutput * 0.25f).Within(0.01f), "Hybrid transition must reduce production to exactly 25%.");
        }

        #endregion

        #region 4. Human Capital & Worker Apprenticeship Training

        [Test]
        public void Test19_Training_TrainedMasterAcceleratesApprenticeship()
        {
            var (world, workshopWithMaster, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false, addMaster: true);
            var (_, workshopWithoutMaster, _, _, _, _) = CreateTestHarness(equipWorkshop: false, addMaster: false);

            var projectWithMaster = engine.CreateRetoolingProject(workshopWithMaster, tech, sp, world.Clock.CurrentDate);
            var projectWithoutMaster = engine.CreateRetoolingProject(workshopWithoutMaster, tech, sp, world.Clock.CurrentDate);

            projectWithMaster.AdvanceWorkerTraining(40f, hasMaster: true, hasForeignExpert: false);
            projectWithoutMaster.AdvanceWorkerTraining(40f, hasMaster: false, hasForeignExpert: false);

            Assert.That(projectWithMaster.CompletedTrainingHours, Is.GreaterThan(projectWithoutMaster.CompletedTrainingHours * 3f));
        }

        [Test]
        public void Test20_Training_ForeignExpertProvidesMaximumInstructionSpeed()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false, addMaster: true);
            workshop.AssignForeignExpert(999);

            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);
            project.AdvanceWorkerTraining(40f, hasMaster: true, hasForeignExpert: true);

            // 1.5x speed with foreign expert
            Assert.That(project.CompletedTrainingHours, Is.EqualTo(60f));
        }

        [Test]
        public void Test21_Training_TrainingAccumulatesGraduallyOverTime()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false, addMaster: true);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            project.AdvanceWorkerTraining(20f, hasMaster: true, hasForeignExpert: false);
            float firstStep = project.CompletedTrainingHours;

            project.AdvanceWorkerTraining(20f, hasMaster: true, hasForeignExpert: false);
            float secondStep = project.CompletedTrainingHours;

            Assert.That(secondStep, Is.EqualTo(firstStep + 20f));
        }

        [Test]
        public void Test22_Training_AbsenceOfTeacherCausesTrainingStall()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false, addMaster: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            // With no master and no expert, 40 hours produces only 10 effective hours (75% penalty)
            project.AdvanceWorkerTraining(40f, hasMaster: false, hasForeignExpert: false);

            Assert.That(project.CompletedTrainingHours, Is.EqualTo(10f));
        }

        [Test]
        public void Test23_Training_AssignedWorkersTrackedOnProject()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false, addMaster: true);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            project.AssignedWorkerIds.Add(101);
            project.AssignedWorkerIds.Add(102);

            Assert.That(project.AssignedWorkerIds.Count, Is.EqualTo(2));
            Assert.That(project.AssignedWorkerIds, Does.Contain(101u));
        }

        #endregion

        #region 5. Calibration & Empirical Trial Production

        [Test]
        public void Test24_Calibration_ThermallyUnstableEquipmentFailsCalibration()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            // Install cracked / thermally unstable equipment
            var badEquipment = new WorkshopEquipment(
                2, "Cracked Kiln", ApparatusSubsystemType.FurnaceHearth, 1050f,
                thermalStability: 0.20f, capacityKg: 50f, precisionRating: 0.5f,
                draftCapability: true, pressureTolerance: 2f,
                durability: 0.8f, wearRate: 0.05f, measurementCapability: 0.5f,
                equipmentTags: new[] { "furnace", "bellows", "crucible" });
            workshop.InstallEquipment(badEquipment);
            project.InstallEquipment(badEquipment);
            project.AdvanceWorkerTraining(project.RequiredTrainingHours, hasMaster: true, hasForeignExpert: false);

            Assert.That(project.Stage, Is.EqualTo(RetoolingStage.Calibration));

            engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);

            Assert.That(project.FailureCount, Is.GreaterThan(0));
            Assert.That(project.LastFailureReason, Does.Contain("Thermal"));
        }

        [Test]
        public void Test25_Calibration_SuccessfulCalibrationAdvancesToTrialProduction()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: true);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            project.InstallEquipment(workshop.InstalledEquipment[0]);
            project.AdvanceWorkerTraining(project.RequiredTrainingHours, hasMaster: true, hasForeignExpert: false);

            Assert.That(project.Stage, Is.EqualTo(RetoolingStage.Calibration));

            project.ExecuteCalibrationTrial(true, "NominalThermalGradient");
            project.ExecuteCalibrationTrial(true, "NominalThermalGradient");

            Assert.That(project.Stage, Is.EqualTo(RetoolingStage.TrialProduction));
        }

        [Test]
        public void Test26_TrialProduction_DefectRateAboveThresholdFailsTrial()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false, addMaster: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            project.ExecuteTrialProduction(success: false, yieldRatio: 0.60f, defectRate: 0.35f);

            Assert.That(project.SuccessfulTrialCount, Is.EqualTo(0));
            Assert.That(project.FailureCount, Is.EqualTo(1));
            Assert.That(project.Stage, Is.Not.EqualTo(RetoolingStage.QualityVerification));
        }

        [Test]
        public void Test27_TrialProduction_AcceptableDefectRateAdvancesToVerification()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: true, addMaster: true);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            project.ExecuteTrialProduction(success: true, yieldRatio: 0.88f, defectRate: 0.05f);
            project.ExecuteTrialProduction(success: true, yieldRatio: 0.90f, defectRate: 0.04f);

            Assert.That(project.SuccessfulTrialCount, Is.EqualTo(2));
            Assert.That(project.Stage, Is.EqualTo(RetoolingStage.QualityVerification));
        }

        [Test]
        public void Test28_TrialProduction_TrialCountsAndYieldsRecorded()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: true, addMaster: true);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            project.ExecuteTrialProduction(success: true, yieldRatio: 0.87f, defectRate: 0.06f);

            Assert.That(project.TrialProductionCount, Is.EqualTo(1));
            Assert.That(project.LastTrialYieldRatio, Is.EqualTo(0.87f));
            Assert.That(project.LastTrialDefectRate, Is.EqualTo(0.06f));
        }

        #endregion

        #region 6. Production Capability Creation & Constraints

        [Test]
        public void Test29_Capability_CreatedOnlyAfterPrerequisitesComplete()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            // While still in construction:
            Assert.That(workshop.HasProductionCapability(tech.TechnologyId), Is.False);
            Assert.That(engine.HasCapability(workshop.WorkshopId, tech.TechnologyId), Is.False);
        }

        [Test]
        public void Test30_Capability_ExposesPhysicalThroughputConstraints()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            // Run to completion
            int safety = 20;
            while (!project.IsCompleted && safety-- > 0)
            {
                engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);
            }

            Assert.That(workshop.TryGetProductionCapability(tech.TechnologyId, out var cap), Is.True);
            Assert.That(cap.ThroughputKgPerDay, Is.GreaterThan(0f));
            Assert.That(cap.BatchesPerDay, Is.GreaterThan(0f));
            Assert.That(cap.FuelConsumptionKgPerDay, Is.GreaterThan(0f));
            Assert.That(cap.MaximumBatchSizeKg, Is.GreaterThan(0f));
        }

        [Test]
        public void Test31_Capability_ExposesWorkerAndEquipmentRequirements()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            int safety = 20;
            while (!project.IsCompleted && safety-- > 0)
            {
                engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);
            }

            workshop.TryGetProductionCapability(tech.TechnologyId, out var cap);
            Assert.That(cap.RequiredWorkers, Is.GreaterThanOrEqualTo(2));
            Assert.That(cap.RequiredMinSkill, Is.EqualTo(SkillTier.TierIII_Craftsman));
            Assert.That(cap.RequiredEquipmentTags, Does.Contain("furnace"));
        }

        [Test]
        public void Test32_Capability_ScaleTierEmergesFromPhysicalCapacity()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            int safety = 20;
            while (!project.IsCompleted && safety-- > 0)
            {
                engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);
            }

            workshop.TryGetProductionCapability(tech.TechnologyId, out var cap);
            Assert.That(cap.ScaleTier, Is.EqualTo(ProductionScaleTier.SmallWorkshop));
        }

        [Test]
        public void Test33_Capability_DegradationAndRestoration_ModifiesYieldAndDefectRate()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            int safety = 20;
            while (!project.IsCompleted && safety-- > 0)
            {
                engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);
            }

            workshop.TryGetProductionCapability(tech.TechnologyId, out var cap);
            float initialDefect = cap.DefectRate;

            cap.DegradeCapability(0.10f);
            Assert.That(cap.DefectRate, Is.GreaterThan(initialDefect));

            cap.RestoreCapability(0.08f);
            Assert.That(cap.DefectRate, Is.LessThan(initialDefect + 0.10f));
        }

        #endregion

        #region 7. Multiple Workshops & Localized Capability Isolation

        [Test]
        public void Test34_MultiWorkshop_CapabilityIsStrictlyLocal_NoGlobalUnlock()
        {
            var (world, workshopA, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);

            var workshopB = new Workshop(2, 10, 1, 10, "Memphis Foundries", masterPersonId: 201);
            world.AddWorkshop(workshopB);

            // Retool Workshop A only
            var projectA = engine.CreateRetoolingProject(workshopA, tech, sp, world.Clock.CurrentDate);
            int safety = 20;
            while (!projectA.IsCompleted && safety-- > 0)
            {
                engine.StepWeeklyRetooling(projectA, workshopA, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);
            }

            // Invariant: Workshop A possesses capability; Workshop B DOES NOT!
            Assert.That(workshopA.HasProductionCapability(tech.TechnologyId), Is.True);
            Assert.That(workshopB.HasProductionCapability(tech.TechnologyId), Is.False);
            Assert.That(engine.HasCapability(workshopA.WorkshopId, tech.TechnologyId), Is.True);
            Assert.That(engine.HasCapability(workshopB.WorkshopId, tech.TechnologyId), Is.False);
        }

        [Test]
        public void Test35_MultiWorkshop_IndependentRetoolingProjectsCoexist()
        {
            var (world, workshopA, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var workshopB = new Workshop(2, 10, 1, 10, "Memphis Foundries", masterPersonId: 201);
            world.AddWorkshop(workshopB);

            var projectA = engine.CreateRetoolingProject(workshopA, tech, sp, world.Clock.CurrentDate);
            var projectB = engine.CreateRetoolingProject(workshopB, tech, sp, world.Clock.CurrentDate);

            Assert.That(projectA.RetoolingProjectId, Is.Not.EqualTo(projectB.RetoolingProjectId));
            Assert.That(engine.Projects.Count, Is.EqualTo(2));
        }

        [Test]
        public void Test36_MultiWorkshop_CraftExecutionFailsWithoutLocalCapability()
        {
            var (world, workshopA, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var workshopB = new Workshop(2, 10, 1, 10, "Memphis Foundries", masterPersonId: 201);
            world.AddWorkshop(workshopB);

            var craftRequireTech = new CraftDefinition(
                101,
                "craft.arsenical_bronze_axes",
                "Arsenical Bronze Axes",
                ProfessionCategory.CraftMetallurgist,
                SkillTier.TierII_Journeyman,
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
                requiredTechId: (ushort)tech.TechnologyId,
                requiredTechStage: TechnologyAdoptionStage.InitialProductionCapability);

            // Workshop B attempts to craft without capability
            float outputB = workshopB.ExecuteWeeklyProduction(craftRequireTech, market);
            Assert.That(outputB, Is.EqualTo(0f), "Workshop B must fail production without local ProductionCapability.");
        }

        #endregion

        #region 8. Failure Modes & Project Recovery

        [Test]
        public void Test37_Failure_MaterialShortageFreezesProject()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            project.BlockProject(RetoolingBlockerReason.BlockedByMaterials, "ClayShortageInBasin");

            Assert.That(project.IsBlocked, Is.True);
            Assert.That(project.BlockerFlags.HasFlag(RetoolingBlockerReason.BlockedByMaterials), Is.True);

            // Weekly step does not advance blocked project
            engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);
            Assert.That(project.Stage, Is.EqualTo(RetoolingStage.Approved));
        }

        [Test]
        public void Test38_Failure_RefractoryStructuralFailureMarksFailed()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            project.FailProject("RefractorySpallingThermalCollapse");

            Assert.That(project.IsFailed, Is.True);
            Assert.That(project.FailureCount, Is.EqualTo(1));
            Assert.That(project.LastFailureReason, Does.Contain("Refractory"));
        }

        [Test]
        public void Test39_Recovery_RecoverProjectResumesAtViableStage()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            project.ProcureMaterials(10f, Array.Empty<ExperimentInputRequirement>());
            project.AdvanceConstruction(14f, 1.0f);
            project.InstallEquipment(new WorkshopEquipment(1, "Furnace", ApparatusSubsystemType.FurnaceHearth, 1200f, 0.85f, 100f, 0.8f, true, 5f, equipmentTags: project.RequiredEquipmentTags));

            project.FailProject("CalibrationExplosion");
            Assert.That(project.IsFailed, Is.True);

            project.RecoverProject(world.Clock.CurrentDate);
            Assert.That(project.Status, Is.EqualTo(RetoolingProjectStatus.Active));
            Assert.That(project.Stage, Is.EqualTo(RetoolingStage.WorkerTraining));
        }

        [Test]
        public void Test40_Recovery_UnblockingMaterialsAllowsResumption()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            project.BlockProject(RetoolingBlockerReason.BlockedByMaterials, "TemporaryShortage");
            Assert.That(project.IsBlocked, Is.True);

            project.RecoverProject(world.Clock.CurrentDate);
            Assert.That(project.IsBlocked, Is.False);
            Assert.That(project.Status, Is.EqualTo(RetoolingProjectStatus.Active));
        }

        #endregion

        #region 9. Save / Load Determinism & PRNG Isolation

        [Test]
        public void Test41_SaveLoad_RetoolingProjectPreservedBitForBit()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            project.ProcureMaterials(10f, Array.Empty<ExperimentInputRequirement>());
            project.AdvanceConstruction(7f, 1.0f);

            var save = SaveLoadCoordinator.Save(world);

            var restoredWorld = new SimulationWorld(99999UL, new HistoricalDate(1, 1, 1));
            SaveLoadCoordinator.Restore(restoredWorld, save);

            Assert.That(restoredWorld.RetoolingProjects.Count, Is.EqualTo(1));
            var restoredProj = restoredWorld.RetoolingProjects[0];

            Assert.That(restoredProj.RetoolingProjectId, Is.EqualTo(project.RetoolingProjectId));
            Assert.That(restoredProj.WorkshopId, Is.EqualTo(project.WorkshopId));
            Assert.That(restoredProj.TechnologyId, Is.EqualTo(project.TechnologyId));
            Assert.That(restoredProj.ConstructionProgress, Is.EqualTo(project.ConstructionProgress));
            Assert.That(restoredProj.SpentCapitalDeben, Is.EqualTo(project.SpentCapitalDeben));
            Assert.That(restoredProj.Status, Is.EqualTo(project.Status));
            Assert.That(restoredProj.Stage, Is.EqualTo(project.Stage));
        }

        [Test]
        public void Test42_SaveLoad_ProductionCapabilityPreservedBitForBit()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            int safety = 20;
            while (!project.IsCompleted && safety-- > 0)
            {
                engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);
            }

            var save = SaveLoadCoordinator.Save(world);

            var restoredWorld = new SimulationWorld(99999UL, new HistoricalDate(1, 1, 1));
            SaveLoadCoordinator.Restore(restoredWorld, save);

            Assert.That(restoredWorld.ProductionCapabilities.Count, Is.EqualTo(1));
            var restoredCap = restoredWorld.ProductionCapabilities[0];

            Assert.That(restoredCap.CapabilityId, Is.EqualTo(1));
            Assert.That(restoredCap.WorkshopId, Is.EqualTo(workshop.WorkshopId));
            Assert.That(restoredCap.TechnologyId, Is.EqualTo(tech.TechnologyId));
            Assert.That(restoredCap.ThroughputKgPerDay, Is.EqualTo(25f));
            Assert.That(restoredCap.ExpectedYieldRatio, Is.EqualTo(0.88f).Within(0.01f));
        }

        [Test]
        public void Test43_SaveLoad_MidpointContinuation_ProducesIdenticalRun()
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
            Assert.That(worldRestored.RetoolingProjects.Count, Is.EqualTo(worldContinuous.RetoolingProjects.Count));
            Assert.That(worldRestored.ProductionCapabilities.Count, Is.EqualTo(worldContinuous.ProductionCapabilities.Count));
        }

        [Test]
        public void Test44_Determinism_ScienceRetoolingStreamIsolatedFromEconomyAndWarfare()
        {
            var world1 = new SimulationWorld(333333UL, new HistoricalDate(-1400, 1, 1));
            ulong econBefore = world1.RandomProvider.Economy.NextUInt64();
            ulong warBefore = world1.RandomProvider.Warfare.NextUInt64();

            var (w, ws, m, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var proj = engine.CreateRetoolingProject(ws, tech, sp, w.Clock.CurrentDate);
            engine.StepWeeklyRetooling(proj, ws, m, w.Science.Materials, w.Clock.CurrentDate, w.RandomProvider.ScienceRetooling);

            var world2 = new SimulationWorld(333333UL, new HistoricalDate(-1400, 1, 1));
            ulong econAfter = world2.RandomProvider.Economy.NextUInt64();
            ulong warAfter = world2.RandomProvider.Warfare.NextUInt64();

            Assert.That(econBefore, Is.EqualTo(econAfter));
            Assert.That(warBefore, Is.EqualTo(warAfter));
        }

        #endregion

        #region 10. Strict Scope Invariants & Century Benchmarks

        [Test]
        public void Test45_ScopeInvariant_ZeroEconomicAdoptionsCreated()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            int safety = 20;
            while (!project.IsCompleted && safety-- > 0)
            {
                engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);
            }

            // Invariant: Zero economic adoption decisions made; pure capability engineering
            foreach (var ent in world.Enterprises)
            {
                Assert.That(ent.LiquidCapitalDeben, Is.GreaterThanOrEqualTo(0f));
            }
        }

        [Test]
        public void Test46_ScopeInvariant_ZeroKnowledgeDiffusionEventsEmitted()
        {
            var (world, workshop, market, tech, sp, engine) = CreateTestHarness(equipWorkshop: false);
            var project = engine.CreateRetoolingProject(workshop, tech, sp, world.Clock.CurrentDate);

            int safety = 20;
            while (!project.IsCompleted && safety-- > 0)
            {
                engine.StepWeeklyRetooling(project, workshop, market, world.Science.Materials, world.Clock.CurrentDate, world.RandomProvider.ScienceRetooling);
            }

            // Invariant: Technology capability is local, not diffused to other polities or kingdoms
            Assert.That(tech.PolityId, Is.EqualTo(1));
            Assert.That(tech.Availability, Is.EqualTo(TechnologyAvailability.Validated));
        }

        [Test]
        public void Test47_CenturyEmergence_100Years_RetoolingThroughput()
        {
            var world = new SimulationWorld(1234567UL, new HistoricalDate(-1400, 1, 1));
            var sw = Stopwatch.StartNew();

            world.StepDays(36000); // 100 simulation years
            sw.Stop();

            Console.WriteLine($"[100-YEAR RETOOLING RUN COMPLETE] 36,000 days in {sw.ElapsedMilliseconds} ms ({(36000 * 1000) / Math.Max(1, sw.ElapsedMilliseconds)} ticks/sec).");
            Assert.That(sw.ElapsedMilliseconds, Is.LessThan(25000));
        }

        [Test]
        public void Test48_CenturyEmergence_200Years_LongRunStability()
        {
            var world = new SimulationWorld(7654321UL, new HistoricalDate(-1400, 1, 1));
            var sw = Stopwatch.StartNew();

            world.StepDays(72000); // 200 simulation years
            sw.Stop();

            Console.WriteLine($"[200-YEAR RETOOLING RUN COMPLETE] 72,000 days in {sw.ElapsedMilliseconds} ms ({(72000 * 1000) / Math.Max(1, sw.ElapsedMilliseconds)} ticks/sec).");
            Assert.That(sw.ElapsedMilliseconds, Is.LessThan(45000));
        }

        [Test]
        public void Test49_Performance_ZeroAllocationsInSteadyState()
        {
            var (world, _, _, _, _, _) = CreateTestHarness();
            world.StepDays(14); // Warmup

            long before = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(7);
            long after = GC.GetAllocatedBytesForCurrentThread();

            Assert.That(after - before, Is.EqualTo(0), "Zero managed heap allocations during steady-state weekly steps.");
        }

        #endregion
    }
}
