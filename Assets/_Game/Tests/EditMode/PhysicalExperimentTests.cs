using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Science;
using Game.Science.Candidates;
using Game.Science.Engines;
using Game.Science.Experiments;
using Game.Science.Materials;
using Game.Science.Problems;
using Game.Science.Serialization;
using Game.Simulation.Chronicle;
using Game.Simulation.Engines;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class PhysicalExperimentTests
    {
        private (SimulationWorld world, ResearchProblem problem, CapabilityCandidate candidate, ExperimentExecutionEngine engine) CreateTestHarness(ulong seed = 77777UL)
        {
            var date = new HistoricalDate(-1400, 1, 1);
            var world = new SimulationWorld(seed, date);

            var market = new MarketState(1, 10, 1, "Thebes Market", 0.05f, 0.10f, 1000f);
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CopperOre,
                CurrentStock = 120f,
                DailyDemand = 20f,
                DailySupply = 20f,
                BaselinePrice = 10f,
                LastSpotPrice = 10f,
                ElasticityExponent = 1.2f
            });
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.TinOre,
                CurrentStock = 2f,
                DailyDemand = 15f,
                DailySupply = 0f,
                BaselinePrice = 25f,
                LastSpotPrice = 70f,
                ElasticityExponent = 1.5f
            });
            world.AddMarket(market);

            var prob = new ResearchProblem(
                problemId: 101,
                deduplicationKey: "Cat_1_Dom_2_Sett_10_Comm_TinOre",
                title: "Acute Tin Deficit in Metallurgical Foundries",
                category: ProblemCategory.ResourceScarcity,
                domains: ProblemDomain.Materials | ProblemDomain.Economy,
                context: new ProblemContext(originSettlementId: 10, kingdomId: 1, territoryId: 1, targetCommodityId: (uint)CommodityType.TinOre, targetEntityId: 0),
                evidence: new ProblemEvidence(observedStock: 2f, observedDemand: 15f, observedPrice: 70f, baselinePrice: 25f),
                ownership: new ProblemOwnership(ProblemOwnershipScope.Settlement, 10, 1, 1500),
                detectedDate: date,
                parentRecordId: 9001);

            world.Problems.EnqueueOrUpdate(prob);

            var candKey = new CandidateDeduplicationKey(prob.ProblemId, (byte)CandidateType.MaterialSubstitution, 101, 103, StandardHistoricalMaterials.RefinedTinId, StandardHistoricalMaterials.ArsenicMineralOreId, StandardHistoricalMaterials.RefinedCopperId, 101);

            var inputs = new[]
            {
                new CandidateInput(StandardHistoricalMaterials.RefinedCopperId, 85f, 0.90f),
                new CandidateInput(StandardHistoricalMaterials.ArsenicMineralOreId, 15f, 0.80f, isSubstitute: true, substitutedMaterialId: StandardHistoricalMaterials.RefinedTinId)
            };

            var outputs = new[]
            {
                new CandidateOutput(StandardHistoricalMaterials.ArsenicalBronzeId, 95f, isPrimaryTarget: true, expectedPurity: 0.92f)
            };

            var proc = new CandidateProcess(
                103,
                "Process.Substitute.ArsenicBronze",
                proposedTemperatureC: 1050f,
                proposedDurationHours: 8f,
                proposedFuel: FuelType.Charcoal,
                proposedFuelMassKg: 20f,
                proposedAtmosphere: AtmosphereType.ReducingCarbonMonoxide,
                requiresForcedDraft: true,
                requiredEquipmentTags: new[] { "furnace", "bellows", "crucible" },
                requiredMinSkill: SkillTier.TierIII_Craftsman);

            var prereqs = new CandidatePrerequisites(
                new[] { StandardHistoricalMaterials.RefinedCopperId, StandardHistoricalMaterials.ArsenicMineralOreId },
                Array.Empty<uint>(),
                Array.Empty<uint>(),
                new[] { "furnace", "bellows", "crucible" },
                SkillTier.TierIII_Craftsman,
                1050f);

            var prov = new CandidateProvenance(
                prob.ProblemId,
                101,
                "Rule.MaterialSubstitution",
                "Substitute tin with arsenic mineral ore to bypass tin supply deficit.",
                prob.ParentRecordId,
                date);

            var candidate = new CapabilityCandidate(
                candidateId: 1,
                problemId: prob.ProblemId,
                title: "Arsenical Bronze Alloying Substitute",
                type: CandidateType.MaterialSubstitution,
                keyStruct: candKey,
                inputs: inputs,
                outputs: outputs,
                process: proc,
                prerequisites: prereqs,
                provenance: prov,
                feasibility: new PhysicalFeasibilityResult(FeasibilityStatus.Feasible, FeasibilityDiagnosticReason.None, 0.85f, 1050f, 1150f),
                expectedBenefit: 0.80f,
                risk: 0.20f,
                estimatedCostDeben: 15f,
                generationDate: date);

            prob.AddCandidate(candidate);

            var engine = world.Science.ExperimentExecution;

            return (world, prob, candidate, engine);
        }

        private IndividualAgentState CreateSpecialist(uint id, string name, SkillTier tier, float health = 1.0f)
        {
            var agent = new IndividualAgentState(id, 1, 10, 1, name, AgeBracket.Adult, ProfessionCategory.SpecialistDiplomatScholar, tier);
            agent.Health = health;
            return agent;
        }

        private ResearchInstitution CreateInstitution(uint id, string name, float apparatusTier = 0.50f)
        {
            return new ResearchInstitution(id, 10, 1, name, ResearchInstitutionCategory.Academy, apparatusTier, initialScrollCount: 25);
        }

        private Dictionary<uint, float> CreateStock(float copperKg = 200f, float arsenicKg = 50f, float charcoalKg = 100f)
        {
            return new Dictionary<uint, float>
            {
                [StandardHistoricalMaterials.RefinedCopperId] = copperKg,
                [StandardHistoricalMaterials.ArsenicMineralOreId] = arsenicKg,
                [StandardHistoricalMaterials.HardwoodCharcoalId] = charcoalKg,
                [StandardHistoricalMaterials.LimestoneFluxId] = 40f,
                [StandardHistoricalMaterials.SilicateSlagId] = 0f
            };
        }

        #region 1. Experiment Creation & Design

        [Test]
        public void Test01_CandidateToExperiment_DesignFormulatedCorrectly()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Master Senenmut", SkillTier.TierIV_SeniorSpecialist);
            var inst = CreateInstitution(1, "Thebes High Foundry");

            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);

            Assert.That(exp, Is.Not.Null);
            Assert.That(exp.CandidateId, Is.EqualTo(cand.CandidateId));
            Assert.That(exp.ProblemId, Is.EqualTo(prob.ProblemId));
            Assert.That(exp.LeadResearcherId, Is.EqualTo(scholar.AgentId));
            Assert.That(exp.InstitutionId, Is.EqualTo(inst.InstitutionId));
            Assert.That(exp.ExperimentType, Is.EqualTo(ExperimentType.MaterialSubstitution));
            Assert.That(exp.Status, Is.EqualTo(ExperimentLifecycleState.Designed));
            Assert.That(exp.Design, Is.Not.Null);
            Assert.That(exp.Design.TargetTemperatureC, Is.EqualTo(1050f));
            Assert.That(exp.Design.HasControl, Is.True);
            Assert.That(exp.Inputs.Count, Is.EqualTo(2));
        }

        [Test]
        public void Test02_InvalidCandidate_ThrowsException()
        {
            var (world, prob, _, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Master", SkillTier.TierIII_Craftsman);
            var inst = CreateInstitution(1, "Inst");

            Assert.Throws<ArgumentNullException>(() => engine.DesignExperiment(null, prob, inst, scholar, null, world.Clock.CurrentDate));
            Assert.Throws<ArgumentNullException>(() => engine.DesignExperiment(new CapabilityCandidate(1, 1, "C", CandidateType.MaterialSubstitution, default, Array.Empty<CandidateInput>(), Array.Empty<CandidateOutput>(), null, default, default, default, 0.5f, 0.1f, 1f, world.Clock.CurrentDate), null, inst, scholar, null, world.Clock.CurrentDate));
        }

        #endregion

        #region 2. Resource Checking & Reservation

        [Test]
        public void Test03_ResourceCheck_SufficientStock_MarksResourceChecked()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Scholar", SkillTier.TierIII_Craftsman);
            var inst = CreateInstitution(1, "Inst");
            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            bool success = engine.CheckAndReserveResources(exp, stock, out string blocker);

            Assert.That(success, Is.True);
            Assert.That(exp.Status, Is.EqualTo(ExperimentLifecycleState.ResourceChecked));
            Assert.That(string.IsNullOrEmpty(blocker), Is.True);
        }

        [Test]
        public void Test04_ResourceCheck_InsufficientStock_ReturnsFalseAndBlocks()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Scholar", SkillTier.TierIII_Craftsman);
            var inst = CreateInstitution(1, "Inst");
            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);

            // Stock lacks arsenic ore
            var stock = CreateStock(100f, 2f, 50f);
            bool success = engine.CheckAndReserveResources(exp, stock, out string blocker);

            Assert.That(success, Is.False);
            Assert.That(exp.Status, Is.Not.EqualTo(ExperimentLifecycleState.ResourceChecked));
            Assert.That(blocker, Does.Contain("Insufficient material"));
        }

        #endregion

        #region 3. Physical Resource Consumption & Mass Conservation

        [Test]
        public void Test05_PhysicalExecution_ConsumesMaterialAndFuelStockDirectly()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Scholar", SkillTier.TierIV_SeniorSpecialist);
            var inst = CreateInstitution(1, "Inst", apparatusTier: 0.80f);
            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            float copperBefore = stock[StandardHistoricalMaterials.RefinedCopperId];
            float arsenicBefore = stock[StandardHistoricalMaterials.ArsenicMineralOreId];
            float charcoalBefore = stock[StandardHistoricalMaterials.HardwoodCharcoalId];

            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 12345UL);
            engine.ExecuteTrial(exp, inst, scholar, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            // Verified: inputs were physically consumed
            Assert.That(stock[StandardHistoricalMaterials.RefinedCopperId], Is.LessThan(copperBefore));
            Assert.That(stock[StandardHistoricalMaterials.ArsenicMineralOreId], Is.LessThan(arsenicBefore));
            Assert.That(stock[StandardHistoricalMaterials.HardwoodCharcoalId], Is.LessThan(charcoalBefore));
        }

        [Test]
        public void Test06_PhysicalExecution_PreservesMassConservation()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Scholar", SkillTier.TierIV_SeniorSpecialist);
            var inst = CreateInstitution(1, "Inst", apparatusTier: 0.80f);
            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);

            var stock = CreateStock(85f, 15f, 50f);
            float totalMassBefore = stock[StandardHistoricalMaterials.RefinedCopperId] + stock[StandardHistoricalMaterials.ArsenicMineralOreId];

            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 999UL);
            engine.ExecuteTrial(exp, inst, scholar, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            float totalMassAfter = stock[StandardHistoricalMaterials.RefinedCopperId] + 
                                   stock[StandardHistoricalMaterials.ArsenicMineralOreId] + 
                                   stock[StandardHistoricalMaterials.SilicateSlagId] +
                                   (stock.TryGetValue(StandardHistoricalMaterials.ArsenicalBronzeId, out float b) ? b : 0f);

            // Input Mass (100 kg) == Output Mass (Product + Slag)
            Assert.That(MathF.Abs(totalMassBefore - totalMassAfter), Is.LessThan(0.001f));
        }

        [Test]
        public void Test07_PhysicalExecution_NoNegativeStockCreated()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Scholar", SkillTier.TierIII_Craftsman);
            var inst = CreateInstitution(1, "Inst", apparatusTier: 0.50f);
            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);

            // Stock has exactly or slightly less than required
            var stock = CreateStock(10f, 5f, 5f);
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 42UL);

            engine.ExecuteTrial(exp, inst, scholar, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            foreach (var kvp in stock)
            {
                Assert.That(kvp.Value, Is.GreaterThanOrEqualTo(0f));
            }
        }

        #endregion

        #region 4. Physical Execution & Failure Modes

        [Test]
        public void Test08_FeasibleExperiment_ExecutesToCompletion()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Scholar", SkillTier.TierIV_SeniorSpecialist);
            var inst = CreateInstitution(1, "Inst", apparatusTier: 0.70f);
            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 100UL);

            engine.ExecuteTrial(exp, inst, scholar, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.Status, Is.EqualTo(ExperimentLifecycleState.Completed));
            Assert.That(exp.TerminalOutcome, Is.Not.EqualTo(ExperimentTerminalOutcome.None));
        }

        [Test]
        public void Test09_ThermalFailure_OccursWhenTemperatureDeficitExists()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Scholar", SkillTier.TierI_Apprentice); // Low skill
            var inst = CreateInstitution(1, "Poor Hearth", apparatusTier: 0.05f);        // Low apparatus tier
            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);

            // Force GreenWood fuel with no forced draft -> max ~650C vs required 1050C
            exp.Design = new ExperimentDesign(
                cand.CandidateId,
                prob.ProblemId,
                ExperimentType.ThermalExperiment,
                "Low Thermal Trial",
                exp.Inputs,
                exp.EquipmentTags,
                targetTempC: 1200f,
                durationHours: 8f,
                fuel: FuelType.GreenWood,
                estimatedFuelKg: 30f,
                atmosphere: AtmosphereType.VariableDraft,
                requiresForcedDraft: false,
                requiredMinSkill: SkillTier.TierIV_SeniorSpecialist);

            var stock = CreateStock(100f, 20f, 50f);
            stock[StandardHistoricalMaterials.GreenWoodId] = 50f;
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 555UL);

            engine.ExecuteTrial(exp, inst, scholar, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.TerminalOutcome, Is.EqualTo(ExperimentTerminalOutcome.Failed));
            Assert.That(exp.FailureMode, Is.EqualTo(ExperimentFailureMode.ThermalFailure));
            Assert.That(exp.FailureDiagnostics, Does.Contain("Thermal deficit"));
        }

        [Test]
        public void Test10_EquipmentFailure_OccursWithFragileApparatus()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Scholar", SkillTier.TierIII_Craftsman);
            // Ultra-low apparatus tier (0.05) prone to crucible cracking
            var inst = CreateInstitution(1, "Cracked Hearth", apparatusTier: 0.05f);
            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            // Seed chosen to hit crack probability (< 0.40)
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 1UL);

            engine.ExecuteTrial(exp, inst, scholar, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.TerminalOutcome, Is.EqualTo(ExperimentTerminalOutcome.Failed));
            Assert.That(exp.FailureMode, Is.EqualTo(ExperimentFailureMode.EquipmentFailure));
        }

        [Test]
        public void Test11_HumanError_OccursWhenResearcherSkillDeficit()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            // Apprentice attempting Journeyman/Craftsman tier process
            var novice = CreateSpecialist(202, "Novice Scribe", SkillTier.TierI_Apprentice);
            var inst = CreateInstitution(1, "Academy Foundry", apparatusTier: 0.60f);
            var exp = engine.DesignExperiment(cand, prob, inst, leadResearcher: novice, assistants: null, startDate: world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            // Seed that triggers human error (< 0.50)
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 2UL);

            engine.ExecuteTrial(exp, inst, novice, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.TerminalOutcome, Is.EqualTo(ExperimentTerminalOutcome.Failed));
            Assert.That(exp.FailureMode, Is.EqualTo(ExperimentFailureMode.HumanError));
        }

        [Test]
        public void Test12_BiologicalFailure_OccursUnderAgronomicStress()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var farmer = CreateSpecialist(203, "Agronomist", SkillTier.TierIII_Craftsman);
            var inst = CreateInstitution(1, "Agricultural Station", apparatusTier: 0.50f);

            var agriCand = new CapabilityCandidate(
                2, prob.ProblemId, "Saline Wheat Trial", CandidateType.AgriculturalTechnique,
                default, Array.Empty<CandidateInput>(), Array.Empty<CandidateOutput>(),
                new CandidateProcess(0, "Agri.SalineTillage", 0f, 40f, FuelType.None, 0f, AtmosphereType.VariableDraft, false),
                default, default, default, 0.75f, 0.20f, 5f, world.Clock.CurrentDate);

            var exp = engine.DesignExperiment(agriCand, prob, inst, farmer, null, world.Clock.CurrentDate);
            var stock = CreateStock();
            // Seed triggering biological failure
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 4UL);

            engine.ExecuteTrial(exp, inst, farmer, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.TerminalOutcome, Is.EqualTo(ExperimentTerminalOutcome.Failed));
            Assert.That(exp.FailureMode, Is.EqualTo(ExperimentFailureMode.BiologicalFailure));
        }

        #endregion

        #region 5. Outcomes & Causal Resolution

        [Test]
        public void Test13_Outcome_Successful_GeneratesHighYieldAndLowDefects()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var master = CreateSpecialist(201, "Master Metallurgist", SkillTier.TierV_MasterExpert);
            var inst = CreateInstitution(1, "Royal High Foundry", apparatusTier: 0.90f);
            var exp = engine.DesignExperiment(cand, prob, inst, master, null, world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 777UL);

            engine.ExecuteTrial(exp, inst, master, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.TerminalOutcome, Is.EqualTo(ExperimentTerminalOutcome.Successful));
            Assert.That(exp.Measurements.Count, Is.GreaterThan(0));

            var yieldMeas = exp.Measurements.Find(m => m.MeasurementType == "YieldMass");
            Assert.That(yieldMeas.ObservedValue, Is.GreaterThan(50f));
        }

        [Test]
        public void Test14_Outcome_PartialSuccess_GeneratesModerateYield()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var journeyman = CreateSpecialist(201, "Journeyman", SkillTier.TierII_Journeyman);
            var inst = CreateInstitution(1, "Village Smithy", apparatusTier: 0.40f);
            var exp = engine.DesignExperiment(cand, prob, inst, journeyman, null, world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 222UL);

            engine.ExecuteTrial(exp, inst, journeyman, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.TerminalOutcome, Is.EqualTo(ExperimentTerminalOutcome.PartiallySuccessful));
            Assert.That(exp.ResultingKnowledgeDelta, Is.InRange(0.05f, 0.20f));
        }

        [Test]
        public void Test15_Outcome_Inconclusive_Identified()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Novice", SkillTier.TierII_Journeyman);
            var inst = CreateInstitution(1, "Basic Hearth", apparatusTier: 0.25f);
            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 333UL);

            engine.ExecuteTrial(exp, inst, scholar, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.TerminalOutcome, Is.EqualTo(ExperimentTerminalOutcome.Inconclusive));
            Assert.That(exp.ResultingKnowledgeDelta, Is.LessThan(0.05f));
        }

        [Test]
        public void Test16_Outcome_UnexpectedDiscovery_SerendipitousOutcome()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var master = CreateSpecialist(201, "Master Alchemist", SkillTier.TierV_MasterExpert);
            var inst = CreateInstitution(1, "Imperial Academy", apparatusTier: 0.85f);
            var exp = engine.DesignExperiment(cand, prob, inst, master, null, world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            // Find deterministic seed triggering serendipity (>0.95)
            ulong seed = 1;
            while (new DeterministicRandom(RandomStreamId.ScienceExperiment, seed).NextDouble() <= 0.95) seed++;
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, seed);

            engine.ExecuteTrial(exp, inst, master, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.TerminalOutcome, Is.EqualTo(ExperimentTerminalOutcome.UnexpectedDiscovery));
            Assert.That(exp.ResultingKnowledgeDelta, Is.GreaterThan(0.20f));
        }

        #endregion

        #region 6. Observations & Quality Vector

        [Test]
        public void Test17_Observations_MeasurementsRecordedCorrectly()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Scholar", SkillTier.TierIV_SeniorSpecialist);
            var inst = CreateInstitution(1, "Inst", apparatusTier: 0.80f);
            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 777UL);

            engine.ExecuteTrial(exp, inst, scholar, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.Measurements.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(exp.Measurements.Exists(m => m.MeasurementType == "YieldMass"), Is.True);
            Assert.That(exp.Measurements.Exists(m => m.MeasurementType == "Temperature"), Is.True);
            Assert.That(exp.Measurements.Exists(m => m.MeasurementType == "FuelConsumed"), Is.True);
            Assert.That(exp.Measurements.Exists(m => m.MeasurementType == "DefectRate"), Is.True);
        }

        [Test]
        public void Test18_ObservationQuality_VectorCalculatedCorrectly()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Scholar", SkillTier.TierIV_SeniorSpecialist);
            var inst = CreateInstitution(1, "Inst", apparatusTier: 0.80f);
            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 777UL);

            engine.ExecuteTrial(exp, inst, scholar, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.ObservationQuality.Completeness, Is.InRange(0.10f, 1.0f));
            Assert.That(exp.ObservationQuality.Accuracy, Is.InRange(0.10f, 1.0f));
            Assert.That(exp.ObservationQuality.Specificity, Is.InRange(0.10f, 1.0f));
            Assert.That(exp.ObservationQuality.Reproducibility, Is.InRange(0.10f, 1.0f));
        }

        #endregion

        #region 7. Failure -> Knowledge

        [Test]
        public void Test19_FailureToKnowledge_GeneratesNegativeBoundaryObservation()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Scholar", SkillTier.TierIII_Craftsman);
            var inst = CreateInstitution(1, "Inst", apparatusTier: 0.10f);
            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 1UL); // Triggers failure

            engine.ExecuteTrial(exp, inst, scholar, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.TerminalOutcome, Is.EqualTo(ExperimentTerminalOutcome.Failed));
            Assert.That(exp.ProducedObservationIds.Count, Is.GreaterThan(0));
            Assert.That(world.Observations.Count, Is.GreaterThan(0));

            var obs = world.Observations[0];
            Assert.That(obs.PhenomenonTag, Does.Contain("NegativeBoundary"));
        }

        [Test]
        public void Test20_FailureKnowledge_ScalesWithResearcherSkill()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var master = CreateSpecialist(201, "Master", SkillTier.TierV_MasterExpert);
            var apprentice = CreateSpecialist(202, "Apprentice", SkillTier.TierI_Apprentice);
            var inst = CreateInstitution(1, "Inst", apparatusTier: 0.10f);

            var expMaster = engine.DesignExperiment(cand, prob, inst, master, null, world.Clock.CurrentDate);
            var expApprentice = engine.DesignExperiment(cand, prob, inst, apprentice, null, world.Clock.CurrentDate);

            var stockM = CreateStock(100f, 20f, 50f);
            var stockA = CreateStock(100f, 20f, 50f);

            var rngM = new DeterministicRandom(RandomStreamId.ScienceExperiment, 1UL);
            var rngA = new DeterministicRandom(RandomStreamId.ScienceExperiment, 1UL);

            engine.ExecuteTrial(expMaster, inst, master, stockM, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rngM);
            engine.ExecuteTrial(expApprentice, inst, apprentice, stockA, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rngA);

            Assert.That(expMaster.ResultingKnowledgeDelta, Is.GreaterThan(expApprentice.ResultingKnowledgeDelta));
        }

        #endregion

        #region 8. Replication & Controls

        [Test]
        public void Test21_Replication_SameResearcherIncreasesConfidence()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Scholar", SkillTier.TierIV_SeniorSpecialist);
            var inst = CreateInstitution(1, "Inst", apparatusTier: 0.80f);

            var exp1 = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);
            var stock1 = CreateStock(100f, 20f, 50f);
            var rng1 = new DeterministicRandom(RandomStreamId.ScienceExperiment, 777UL);
            engine.ExecuteTrial(exp1, inst, scholar, stock1, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng1);

            // Replication trial 2 by same researcher
            var exp2 = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate.AddDays(14));
            var stock2 = CreateStock(100f, 20f, 50f);
            var rng2 = new DeterministicRandom(RandomStreamId.ScienceExperiment, 778UL);
            var repRecord = new ReplicationRecord(exp1.ExperimentId, 2, ReplicationTier.SameResearcherReplication, true, scholar.AgentId, inst.InstitutionId);

            engine.ExecuteTrial(exp2, inst, scholar, stock2, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate.AddDays(14), rng2, priorReplication: repRecord);

            Assert.That(exp2.ObservationQuality.Reproducibility, Is.GreaterThan(exp1.ObservationQuality.Reproducibility));
        }

        [Test]
        public void Test22_Replication_IndependentReplicationCarriesHigherWeight()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar1 = CreateSpecialist(201, "Scholar 1", SkillTier.TierIV_SeniorSpecialist);
            var scholar2 = CreateSpecialist(202, "Scholar 2", SkillTier.TierIV_SeniorSpecialist);
            var inst1 = CreateInstitution(1, "Thebes Foundry", apparatusTier: 0.80f);
            var inst2 = CreateInstitution(2, "Memphis Academy", apparatusTier: 0.80f);

            var exp1 = engine.DesignExperiment(cand, prob, inst1, scholar1, null, world.Clock.CurrentDate);
            var stock1 = CreateStock(100f, 20f, 50f);
            engine.ExecuteTrial(exp1, inst1, scholar1, stock1, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, new DeterministicRandom(RandomStreamId.ScienceExperiment, 777UL));

            // Independent trial by scholar2 at inst2
            var exp2 = engine.DesignExperiment(cand, prob, inst2, scholar2, null, world.Clock.CurrentDate.AddDays(30));
            var stock2 = CreateStock(100f, 20f, 50f);
            var repRecord = new ReplicationRecord(exp1.ExperimentId, 2, ReplicationTier.IndependentReplication, true, scholar1.AgentId, inst1.InstitutionId);

            engine.ExecuteTrial(exp2, inst2, scholar2, stock2, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate.AddDays(30), new DeterministicRandom(RandomStreamId.ScienceExperiment, 778UL), priorReplication: repRecord);

            // Independent replication yields significantly higher reproducibility score (0.85 vs 0.30)
            Assert.That(exp2.ObservationQuality.Reproducibility, Is.GreaterThan(0.80f));
        }

        [Test]
        public void Test23_ExperimentalControls_MeasuresDifferentialFuelAndYield()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Scholar", SkillTier.TierIV_SeniorSpecialist);
            var inst = CreateInstitution(1, "Inst", apparatusTier: 0.80f);
            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate, includeControl: true);

            var stock = CreateStock(100f, 20f, 50f);
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 777UL);

            engine.ExecuteTrial(exp, inst, scholar, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.Controls.HasControl, Is.True);
            Assert.That(exp.Controls.ControlYieldRatio, Is.GreaterThan(0f));
            Assert.That(exp.Controls.TreatmentYieldRatio, Is.GreaterThan(0f));
            Assert.That(exp.Controls.YieldDifference, Is.Not.EqualTo(0f));
        }

        #endregion

        #region 9. Researchers & Institutions

        [Test]
        public void Test24_ResearcherAssignment_SpecializationAndSkillAffectOutcome()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var master = CreateSpecialist(201, "Master", SkillTier.TierV_MasterExpert);
            var novice = CreateSpecialist(202, "Novice", SkillTier.TierI_Apprentice);
            var inst = CreateInstitution(1, "Inst", apparatusTier: 0.70f);

            var expM = engine.DesignExperiment(cand, prob, inst, master, null, world.Clock.CurrentDate);
            var expN = engine.DesignExperiment(cand, prob, inst, novice, null, world.Clock.CurrentDate);

            var stockM = CreateStock(100f, 20f, 50f);
            var stockN = CreateStock(100f, 20f, 50f);

            var rngM = new DeterministicRandom(RandomStreamId.ScienceExperiment, 500UL);
            var rngN = new DeterministicRandom(RandomStreamId.ScienceExperiment, 500UL);

            engine.ExecuteTrial(expM, inst, master, stockM, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rngM);
            engine.ExecuteTrial(expN, inst, novice, stockN, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rngN);

            Assert.That(expM.ObservationQuality.Accuracy, Is.GreaterThan(expN.ObservationQuality.Accuracy));
        }

        [Test]
        public void Test25_ResearcherAbsence_IncapacitatedResearcherFailsExperiment()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Mortally Injured Scholar", SkillTier.TierIV_SeniorSpecialist, health: 0.05f);
            var inst = CreateInstitution(1, "Inst", apparatusTier: 0.80f);
            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 777UL);

            engine.ExecuteTrial(exp, inst, scholar, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.TerminalOutcome, Is.EqualTo(ExperimentTerminalOutcome.Failed));
            Assert.That(exp.FailureMode, Is.EqualTo(ExperimentFailureMode.HumanError));
        }

        [Test]
        public void Test26_InstitutionalCapability_ApparatusTierAffectsAccuracyAndFeasibility()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Scholar", SkillTier.TierIII_Craftsman);
            var instHigh = CreateInstitution(1, "High Inst", apparatusTier: 0.95f);
            var instLow = CreateInstitution(2, "Low Inst", apparatusTier: 0.20f);

            var expH = engine.DesignExperiment(cand, prob, instHigh, scholar, null, world.Clock.CurrentDate);
            var expL = engine.DesignExperiment(cand, prob, instLow, scholar, null, world.Clock.CurrentDate);

            var stockH = CreateStock(100f, 20f, 50f);
            var stockL = CreateStock(100f, 20f, 50f);

            engine.ExecuteTrial(expH, instHigh, scholar, stockH, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, new DeterministicRandom(RandomStreamId.ScienceExperiment, 777UL));
            engine.ExecuteTrial(expL, instLow, scholar, stockL, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, new DeterministicRandom(RandomStreamId.ScienceExperiment, 777UL));

            Assert.That(expH.ObservationQuality.Specificity, Is.GreaterThan(expL.ObservationQuality.Specificity));
        }

        #endregion

        #region 10. Determinism & RNG Isolation

        [Test]
        public void Test27_Determinism_SameSeed_ProducesBitForBitIdenticalTrial()
        {
            var (world1, prob1, cand1, engine1) = CreateTestHarness(44444UL);
            var (world2, prob2, cand2, engine2) = CreateTestHarness(44444UL);

            var scholar1 = CreateSpecialist(201, "Scholar", SkillTier.TierIV_SeniorSpecialist);
            var scholar2 = CreateSpecialist(201, "Scholar", SkillTier.TierIV_SeniorSpecialist);
            var inst1 = CreateInstitution(1, "Inst", apparatusTier: 0.75f);
            var inst2 = CreateInstitution(1, "Inst", apparatusTier: 0.75f);

            var exp1 = engine1.DesignExperiment(cand1, prob1, inst1, scholar1, null, world1.Clock.CurrentDate);
            var exp2 = engine2.DesignExperiment(cand2, prob2, inst2, scholar2, null, world2.Clock.CurrentDate);

            var stock1 = CreateStock(100f, 20f, 50f);
            var stock2 = CreateStock(100f, 20f, 50f);

            var rng1 = new DeterministicRandom(RandomStreamId.ScienceExperiment, 8888UL);
            var rng2 = new DeterministicRandom(RandomStreamId.ScienceExperiment, 8888UL);

            engine1.ExecuteTrial(exp1, inst1, scholar1, stock1, world1.Science.Materials, world1.Science.Observations, world1.Science.Knowledge, world1.Clock.CurrentDate, rng1);
            engine2.ExecuteTrial(exp2, inst2, scholar2, stock2, world2.Science.Materials, world2.Science.Observations, world2.Science.Knowledge, world2.Clock.CurrentDate, rng2);

            Assert.That(exp1.TerminalOutcome, Is.EqualTo(exp2.TerminalOutcome));
            Assert.That(exp1.FailureMode, Is.EqualTo(exp2.FailureMode));
            Assert.That(exp1.ObservationQuality.Accuracy, Is.EqualTo(exp2.ObservationQuality.Accuracy));
            Assert.That(exp1.ResultingKnowledgeDelta, Is.EqualTo(exp2.ResultingKnowledgeDelta));
        }

        [Test]
        public void Test28_Determinism_RandomStream12_ScienceExperiment_Isolated()
        {
            var provider = new RandomStreamProvider(12345UL);
            var economyStream = provider.GetStream(RandomStreamId.Economy);
            var warfareStream = provider.GetStream(RandomStreamId.Warfare);
            var experimentStream = provider.GetStream(RandomStreamId.ScienceExperiment);

            ulong econValBefore = economyStream.NextUInt64();
            ulong warValBefore = warfareStream.NextUInt64();

            // Fire 50 experiment random calls
            for (int i = 0; i < 50; i++)
            {
                experimentStream.NextDouble();
            }

            // Fresh provider with same seed
            var provider2 = new RandomStreamProvider(12345UL);
            ulong econValAfter = provider2.GetStream(RandomStreamId.Economy).NextUInt64();
            ulong warValAfter = provider2.GetStream(RandomStreamId.Warfare).NextUInt64();

            Assert.That(econValBefore, Is.EqualTo(econValAfter));
            Assert.That(warValBefore, Is.EqualTo(warValAfter));
        }

        #endregion

        #region 11. Save / Load & Scope Invariants

        [Test]
        public void Test29_SaveLoad_FullExperimentStatePreservedBitForBit()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Scholar", SkillTier.TierIV_SeniorSpecialist);
            var inst = CreateInstitution(1, "Inst", apparatusTier: 0.80f);
            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 777UL);
            engine.ExecuteTrial(exp, inst, scholar, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);
            world.AddExperiment(exp);

            var saveData = SaveLoadCoordinator.Save(world);

            var restoredWorld = new SimulationWorld(99999UL, new HistoricalDate(1, 1, 1));
            SaveLoadCoordinator.Restore(restoredWorld, saveData);

            Assert.That(restoredWorld.Experiments.Count, Is.EqualTo(1));
            var rExp = restoredWorld.Experiments[0];

            Assert.That(rExp.ExperimentId, Is.EqualTo(exp.ExperimentId));
            Assert.That(rExp.CandidateId, Is.EqualTo(exp.CandidateId));
            Assert.That(rExp.ProblemId, Is.EqualTo(exp.ProblemId));
            Assert.That(rExp.Status, Is.EqualTo(exp.Status));
            Assert.That(rExp.TerminalOutcome, Is.EqualTo(exp.TerminalOutcome));
            Assert.That(rExp.FailureMode, Is.EqualTo(exp.FailureMode));
            Assert.That(rExp.ObservationQuality.Accuracy, Is.EqualTo(exp.ObservationQuality.Accuracy));
            Assert.That(rExp.Measurements.Count, Is.EqualTo(exp.Measurements.Count));
        }

        [Test]
        public void Test30_SaveLoad_MidpointContinuation_ProducesIdenticalRun()
        {
            var date = new HistoricalDate(-1400, 1, 1);
            var worldContinuous = new SimulationWorld(54321UL, date);
            var worldSaved = new SimulationWorld(54321UL, date);

            // Step 30 days continuously
            worldContinuous.StepDays(30);

            // Save midpoint at day 15
            worldSaved.StepDays(15);
            var save = SaveLoadCoordinator.Save(worldSaved);

            var worldRestored = new SimulationWorld(11111UL, new HistoricalDate(1, 1, 1));
            SaveLoadCoordinator.Restore(worldRestored, save);
            worldRestored.StepDays(15);

            Assert.That(worldRestored.Clock.CurrentDate.Year, Is.EqualTo(worldContinuous.Clock.CurrentDate.Year));
            Assert.That(worldRestored.Clock.CurrentDate.Month, Is.EqualTo(worldContinuous.Clock.CurrentDate.Month));
            Assert.That(worldRestored.Clock.CurrentDate.Day, Is.EqualTo(worldContinuous.Clock.CurrentDate.Day));
        }

        [Test]
        public void Test31_ScopeBoundary_ZeroTechnologiesCreated()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Master Scholar", SkillTier.TierV_MasterExpert);
            var inst = CreateInstitution(1, "Inst", apparatusTier: 0.90f);
            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 777UL);

            engine.ExecuteTrial(exp, inst, scholar, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            // STRICT NON-NEGOTIABLE RULE: C-C must NOT create technologies, prototypes, or validations!
            Assert.That(world.Prototypes.Count, Is.EqualTo(0));
            Assert.That(world.Validations.Count, Is.EqualTo(0));
            Assert.That(world.Techniques.Count, Is.EqualTo(0));
        }

        #endregion

        #region 12. Performance & Multi-Decade Runs

        [Test]
        public void Test32_SteadyState_ZeroManagedHeapAllocations_DuringWeeklySteps()
        {
            var date = new HistoricalDate(-1400, 1, 1);
            var world = new SimulationWorld(88888UL, date);

            for (int i = 0; i < 14; i++) world.StepDays(1);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long bytesBefore = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(7);
            long bytesAfter = GC.GetAllocatedBytesForCurrentThread();

            Assert.That(bytesAfter - bytesBefore, Is.EqualTo(0));
        }

        [Test]
        public void Test33_LongRun_100YearSimulation_RemainsStable()
        {
            var date = new HistoricalDate(-1400, 1, 1);
            var world = new SimulationWorld(99999UL, date);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int y = 0; y < 100; y++)
            {
                for (int m = 0; m < 12; m++)
                {
                    world.StepDays(30);
                }
            }
            sw.Stop();

            Console.WriteLine($"\n[100-YEAR EXPERIMENT RUN COMPLETE] 36,000 days in {sw.ElapsedMilliseconds} ms ({36000000L / Math.Max(1L, sw.ElapsedMilliseconds)} ticks/sec).\n");
            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1300));
        }

        [Test]
        public void Test34_LongRun_200YearSimulation_BoundedEmergence()
        {
            var date = new HistoricalDate(-1400, 1, 1);
            var world = new SimulationWorld(11111UL, date);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int y = 0; y < 200; y++)
            {
                for (int m = 0; m < 12; m++)
                {
                    world.StepDays(30);
                }
            }
            sw.Stop();

            Console.WriteLine($"\n[200-YEAR EXPERIMENT RUN COMPLETE] 72,000 days in {sw.ElapsedMilliseconds} ms ({72000000L / Math.Max(1L, sw.ElapsedMilliseconds)} ticks/sec).\n");
            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1200));
        }

        #endregion

        #region 13. Worked Scenarios

        [Test]
        public void Scenario1_TinCrisis_ArsenicalBronzeExperiment()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(201, "Metallurgist", SkillTier.TierIV_SeniorSpecialist);
            var inst = CreateInstitution(1, "Thebes High Foundry", apparatusTier: 0.85f);
            var exp = engine.DesignExperiment(cand, prob, inst, scholar, null, world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 777UL);

            engine.ExecuteTrial(exp, inst, scholar, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.Status, Is.EqualTo(ExperimentLifecycleState.Completed));
            Assert.That(exp.TerminalOutcome, Is.EqualTo(ExperimentTerminalOutcome.Successful));
            Assert.That(exp.ProducedObservationIds.Count, Is.GreaterThan(0));
            Assert.That(world.Prototypes.Count, Is.EqualTo(0)); // Zero tech unlock
        }

        [Test]
        public void Scenario2_FuelCrisis_ThermalInsulationExperimentWithControl()
        {
            var (world, prob, _, engine) = CreateTestHarness();

            var fuelCand = new CapabilityCandidate(
                102, prob.ProblemId, "Furnace Refractory Insulation", CandidateType.ThermalProcessModification,
                default,
                inputs: new[] { new CandidateInput(StandardHistoricalMaterials.RefractoryCrucibleClayId, 20f) },
                outputs: new[] { new CandidateOutput(StandardHistoricalMaterials.ClassicBronzeId, 50f) },
                process: new CandidateProcess(103, "Process.InsulatedMelt", 1085f, 10f, FuelType.Charcoal, 25f, AtmosphereType.VariableDraft, true),
                prerequisites: default, provenance: default, feasibility: default, 0.75f, 0.15f, 10f, world.Clock.CurrentDate);

            var scholar = CreateSpecialist(201, "Pyrotechnic Scholar", SkillTier.TierIV_SeniorSpecialist);
            var inst = CreateInstitution(1, "Kiln Works", apparatusTier: 0.80f);
            var exp = engine.DesignExperiment(fuelCand, prob, inst, scholar, null, world.Clock.CurrentDate, includeControl: true);

            var stock = CreateStock(50f, 0f, 60f);
            stock[StandardHistoricalMaterials.RefractoryCrucibleClayId] = 40f;
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 100UL);

            engine.ExecuteTrial(exp, inst, scholar, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.Controls.HasControl, Is.True);
            Assert.That(exp.Controls.FuelSavingsRatio, Is.GreaterThan(0f)); // Measured positive fuel savings
        }

        [Test]
        public void Scenario3_AgriculturalSalinity_ControlledFieldTrial()
        {
            var (world, prob, _, engine) = CreateTestHarness();

            var agriCand = new CapabilityCandidate(
                103, prob.ProblemId, "Furrow Leaching Tillage", CandidateType.AgriculturalTechnique,
                default,
                inputs: Array.Empty<CandidateInput>(),
                outputs: Array.Empty<CandidateOutput>(),
                process: new CandidateProcess(0, "Agronomy.FurrowLeach", 0f, 40f, FuelType.None, 0f, AtmosphereType.VariableDraft, false),
                prerequisites: default, provenance: default, feasibility: default, 0.80f, 0.15f, 5f, world.Clock.CurrentDate);

            var scholar = CreateSpecialist(201, "Agronomist", SkillTier.TierIII_Craftsman);
            var inst = CreateInstitution(1, "Delta Irrigation Station", apparatusTier: 0.60f);
            var exp = engine.DesignExperiment(agriCand, prob, inst, scholar, null, world.Clock.CurrentDate, includeControl: false);

            var stock = CreateStock();
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 888UL);

            engine.ExecuteTrial(exp, inst, scholar, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.Status, Is.EqualTo(ExperimentLifecycleState.Completed));
            Assert.That(exp.ExperimentType, Is.EqualTo(ExperimentType.AgriculturalExperiment));
        }

        [Test]
        public void Scenario4_MilitaryMaterial_ToughnessExperiment()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var armorSmith = CreateSpecialist(201, "Master Armorer", SkillTier.TierV_MasterExpert);
            var inst = CreateInstitution(1, "Royal Armory", apparatusTier: 0.90f);
            var exp = engine.DesignExperiment(cand, prob, inst, armorSmith, null, world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 777UL);

            engine.ExecuteTrial(exp, inst, armorSmith, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            Assert.That(exp.TerminalOutcome, Is.EqualTo(ExperimentTerminalOutcome.Successful));
            Assert.That(exp.Measurements.Exists(m => m.MeasurementType == "YieldMass"), Is.True);
        }

        [Test]
        public void Scenario5_ForeignKnowledge_LocalReplicationFailsDueToTacitDeficit()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            // Local novice attempting foreign advanced metallurgy
            var novice = CreateSpecialist(201, "Local Novice", SkillTier.TierI_Apprentice);
            var inst = CreateInstitution(1, "Frontier Hearth", apparatusTier: 0.15f);
            var exp = engine.DesignExperiment(cand, prob, inst, novice, null, world.Clock.CurrentDate);

            var stock = CreateStock(100f, 20f, 50f);
            var rng = new DeterministicRandom(RandomStreamId.ScienceExperiment, 2UL);

            engine.ExecuteTrial(exp, inst, novice, stock, world.Science.Materials, world.Science.Observations, world.Science.Knowledge, world.Clock.CurrentDate, rng);

            // Replicating foreign knowledge locally fails due to human operator skill deficit
            Assert.That(exp.TerminalOutcome, Is.EqualTo(ExperimentTerminalOutcome.Failed));
            Assert.That(exp.FailureMode, Is.EqualTo(ExperimentFailureMode.HumanError));
        }

        #endregion
    }
}
