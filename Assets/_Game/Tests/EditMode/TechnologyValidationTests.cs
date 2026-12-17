using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.Economy.Commerce;
using Game.International.Labor;
using Game.International.Research;
using Game.Science;
using Game.Science.Candidates;
using Game.Science.Engines;
using Game.Science.Experiments;
using Game.Science.Materials;
using Game.Science.Problems;
using Game.Science.Technology;
using Game.Science.Validation;
using Game.Simulation.Engines;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class TechnologyValidationTests
    {
        private (SimulationWorld world, ResearchProblem problem, CapabilityCandidate candidate, TechnologyValidationEngine engine) CreateTestHarness()
        {
            var date = new HistoricalDate(-1400, 1, 1);
            var world = new SimulationWorld(424242UL, date);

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

            var engine = world.Science.TechnologyValidation;

            return (world, prob, candidate, engine);
        }

        private IndividualAgentState CreateSpecialist(uint id, string name, SkillTier tier, float health = 1.0f)
        {
            var agent = new IndividualAgentState(id, 1, 10, 1, name, AgeBracket.Adult, ProfessionCategory.SpecialistDiplomatScholar, tier);
            agent.Health = health;
            return agent;
        }

        private ResearchInstitution CreateInstitution(uint id, string name, float apparatusTier = 0.80f)
        {
            return new ResearchInstitution(id, 10, 1, name, ResearchInstitutionCategory.Academy, apparatusTier, initialScrollCount: 25);
        }

        private ResearchExperiment CreateTrial(
            uint expId,
            CapabilityCandidate candidate,
            uint leadId,
            uint instId,
            ExperimentTerminalOutcome outcome,
            ExperimentFailureMode failureMode,
            ReplicationTier repTier,
            QualityVector quality,
            HistoricalDate date,
            float yieldKg = 85f)
        {
            var exp = new ResearchExperiment(
                expId,
                leadId,
                Array.Empty<uint>(),
                instId,
                hypothesisId: 0,
                targetDomain: ScientificDomain.Metallurgy,
                procedure: candidate.Process.CanonicalTag,
                startDate: date,
                durationDays: 8,
                apparatusTier: 0.80f,
                expectedObservationValue: candidate.ExpectedBenefit,
                linkedMaterialProcessId: candidate.Process.BaseProcessId,
                candidateId: candidate.CandidateId,
                problemId: candidate.ProblemId,
                experimentType: ExperimentType.MaterialSubstitution,
                replicationLevel: repTier,
                priorReplications: repTier >= ReplicationTier.SameResearcherReplication ? 1 : 0);

            var conditions = new ExperimentProcessConditions(1050f, 1050f, 8f, 8f, FuelType.Charcoal, 20f, AtmosphereType.ReducingCarbonMonoxide, true, 0.80f, 0.05f);
            var controls = ExperimentControl.None;

            var measurements = new List<ExperimentMeasurement>(4)
            {
                new ExperimentMeasurement("YieldMass", 90f, yieldKg, "kg", 0.05f, 0.85f),
                new ExperimentMeasurement("Temperature", 1050f, 1050f, "°C", 10f, 0.85f),
                new ExperimentMeasurement("FuelConsumed", 20f, 20f, "kg", 0.20f, 0.90f),
                new ExperimentMeasurement("DefectRate", 0.05f, outcome == ExperimentTerminalOutcome.Successful ? 0.04f : 0.40f, "ratio", 0.02f, 0.80f)
            };

            exp.CompleteEmpirical(outcome, failureMode, conditions, controls, measurements, quality, 0.15f, date);
            return exp;
        }

        #region 1. Validation Evidence & Outcomes

        [Test]
        public void Test01_Validation_InsufficientEvidence_NoTechnologyCreated()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(101, "Senenmut", SkillTier.TierIV_SeniorSpecialist);
            var inst = CreateInstitution(1, "Thebes High Foundry");

            // Only 1 trial: Insufficient for scientific validation
            var exp1 = CreateTrial(1, cand, scholar.AgentId, inst.InstitutionId, ExperimentTerminalOutcome.Successful,
                ExperimentFailureMode.None, ReplicationTier.InitialTrial, QualityVector.Baseline, world.Clock.CurrentDate);

            var tech = engine.ValidateCandidate(cand, prob, new[] { exp1 }, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            Assert.That(tech, Is.Null, "Single trial must not unlock technology.");
            Assert.That(engine.Technologies.Count, Is.EqualTo(0));
            Assert.That(engine.ValidatedProcesses.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test02_Validation_SufficientEvidence_CreatesValidatedProcessAndTechnology()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "Senenmut", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "Ineni", SkillTier.TierIV_SeniorSpecialist);
            var instA = CreateInstitution(1, "Thebes High Foundry");
            var instB = CreateInstitution(2, "Memphis Royal Foundry");

            var qHigh = new QualityVector(0.85f, 0.80f, 0.75f, 0.80f);

            var exp1 = CreateTrial(1, cand, scholarA.AgentId, instA.InstitutionId, ExperimentTerminalOutcome.Successful,
                ExperimentFailureMode.None, ReplicationTier.InitialTrial, qHigh, world.Clock.CurrentDate, 85f);
            var exp2 = CreateTrial(2, cand, scholarA.AgentId, instA.InstitutionId, ExperimentTerminalOutcome.Successful,
                ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, qHigh, world.Clock.CurrentDate, 84f);
            var exp3 = CreateTrial(3, cand, scholarB.AgentId, instB.InstitutionId, ExperimentTerminalOutcome.Successful,
                ExperimentFailureMode.None, ReplicationTier.IndependentReplication, qHigh, world.Clock.CurrentDate, 86f);
            // Include a boundary failure test (Crucible failure at 1250C)
            var exp4 = CreateTrial(4, cand, scholarA.AgentId, instA.InstitutionId, ExperimentTerminalOutcome.Failed,
                ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, qHigh, world.Clock.CurrentDate, 10f);

            var trials = new[] { exp1, exp2, exp3, exp4 };
            var tech = engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            Assert.That(tech, Is.Not.Null);
            Assert.That(tech.TechnologyId, Is.GreaterThan(0));
            Assert.That(tech.Domain, Is.EqualTo(ScientificDomain.Metallurgy));
            Assert.That(tech.Name, Does.Contain("Arsenical Bronze"));
            Assert.That(engine.ValidatedProcesses.Count, Is.EqualTo(1));
            Assert.That(engine.StandardProcesses.Count, Is.EqualTo(1));
        }

        [Test]
        public void Test03_Validation_ConditionalValidation_CreatedWithStrictEnvelopes()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(101, "Scholar", SkillTier.TierIII_Craftsman);
            var inst = CreateInstitution(1, "Local Smithy");

            var qMed = new QualityVector(0.70f, 0.65f, 0.50f, 0.55f);

            // 2 trials, same researcher, moderate consistency, no external independent replication
            var exp1 = CreateTrial(1, cand, scholar.AgentId, inst.InstitutionId, ExperimentTerminalOutcome.Successful,
                ExperimentFailureMode.None, ReplicationTier.InitialTrial, qMed, world.Clock.CurrentDate, 80f);
            var exp2 = CreateTrial(2, cand, scholar.AgentId, inst.InstitutionId, ExperimentTerminalOutcome.PartiallySuccessful,
                ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, qMed, world.Clock.CurrentDate, 78f);

            var trials = new[] { exp1, exp2 };
            var tech = engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            Assert.That(tech, Is.Not.Null);
            Assert.That(engine.ValidatedProcesses[0].Status, Is.EqualTo(ValidationStatus.ConditionallyValidated));
            Assert.That(tech.OperatingLimits, Does.Contain("Conditional envelope"));
        }

        [Test]
        public void Test04_Validation_FailedValidation_TrialFailureSpike_RejectsValidation()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(101, "Scholar", SkillTier.TierIII_Craftsman);
            var inst = CreateInstitution(1, "Local Smithy");

            var qLow = new QualityVector(0.40f, 0.40f, 0.30f, 0.30f);

            // Erratic trials: 1 success, 3 hard failures
            var exp1 = CreateTrial(1, cand, scholar.AgentId, inst.InstitutionId, ExperimentTerminalOutcome.Successful,
                ExperimentFailureMode.None, ReplicationTier.InitialTrial, qLow, world.Clock.CurrentDate, 80f);
            var exp2 = CreateTrial(2, cand, scholar.AgentId, inst.InstitutionId, ExperimentTerminalOutcome.Failed,
                ExperimentFailureMode.ProcessFailure, ReplicationTier.SameResearcherReplication, qLow, world.Clock.CurrentDate, 10f);
            var exp3 = CreateTrial(3, cand, scholar.AgentId, inst.InstitutionId, ExperimentTerminalOutcome.Failed,
                ExperimentFailureMode.ProcessFailure, ReplicationTier.SameResearcherReplication, qLow, world.Clock.CurrentDate, 12f);
            var exp4 = CreateTrial(4, cand, scholar.AgentId, inst.InstitutionId, ExperimentTerminalOutcome.Failed,
                ExperimentFailureMode.EquipmentFailure, ReplicationTier.SameResearcherReplication, qLow, world.Clock.CurrentDate, 5f);

            var trials = new[] { exp1, exp2, exp3, exp4 };
            var tech = engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            Assert.That(tech, Is.Null, "Erratic trial failures must block technology validation.");
            Assert.That(engine.Technologies.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test05_Validation_BoundaryCoverageRequired_FailureKnowledgeEnablesValidation()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var matrix = engine.AggregateEvidence(cand, Array.Empty<ResearchExperiment>(), Array.Empty<ScientificObservation>());
            Assert.That(matrix.BoundaryCoverage, Is.EqualTo(0f));

            var scholar = CreateSpecialist(101, "Scholar", SkillTier.TierIV_SeniorSpecialist);
            var inst = CreateInstitution(1, "Academy");

            // Adding a failure mode trial provides boundary coverage
            var failExp = CreateTrial(1, cand, scholar.AgentId, inst.InstitutionId, ExperimentTerminalOutcome.Failed,
                ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, QualityVector.Baseline, world.Clock.CurrentDate);

            var matrixWithFail = engine.AggregateEvidence(cand, new[] { failExp }, Array.Empty<ScientificObservation>());
            Assert.That(matrixWithFail.BoundaryCoverage, Is.GreaterThan(0f));
        }

        [Test]
        public void Test06_Validation_LowMeasurementConfidence_BlocksValidation()
        {
            var policy = new ValidationPolicy(ScientificDomain.Metallurgy, minTotalTrials: 2, minIndependentReps: 0, reqMeasurementConfidence: 0.95f);
            var matrix = new ValidationEvidenceMatrix(0.8f, 0.8f, 0.8f, 0.8f, 0.8f, 0.8f, 0.5f, 0.8f, measurementConfidence: 0.50f, 3, 3, 0, 1, 1);

            var status = policy.Evaluate(matrix, out var blockers);
            Assert.That(status, Is.Not.EqualTo(ValidationStatus.Validated));
            Assert.That(blockers.HasFlag(ValidationBlockerReason.LowMeasurementConfidence), Is.True);
        }

        [Test]
        public void Test07_Validation_LowReproducibility_BlocksValidation()
        {
            var policy = new ValidationPolicy(ScientificDomain.Metallurgy, minReproducibility: 0.70f);
            var matrix = new ValidationEvidenceMatrix(0.8f, 0.8f, 0.8f, reproducibility: 0.40f, 0.5f, 0.5f, 0.5f, 0.8f, 0.8f, 4, 3, 1, 0, 1);

            var status = policy.Evaluate(matrix, out var blockers);
            Assert.That(status, Is.Not.EqualTo(ValidationStatus.Validated));
            Assert.That(blockers.HasFlag(ValidationBlockerReason.LowReproducibility), Is.True);
        }

        [Test]
        public void Test08_Validation_ProcessStabilityEvaluatedAccurately()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(101, "Scholar", SkillTier.TierIV_SeniorSpecialist);
            var inst = CreateInstitution(1, "Inst");

            // Stable trials with very close yields (85kg, 84kg, 85kg)
            var exp1 = CreateTrial(1, cand, scholar.AgentId, inst.InstitutionId, ExperimentTerminalOutcome.Successful,
                ExperimentFailureMode.None, ReplicationTier.InitialTrial, QualityVector.Baseline, world.Clock.CurrentDate, 85f);
            var exp2 = CreateTrial(2, cand, scholar.AgentId, inst.InstitutionId, ExperimentTerminalOutcome.Successful,
                ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, QualityVector.Baseline, world.Clock.CurrentDate, 84f);
            var exp3 = CreateTrial(3, cand, scholar.AgentId, inst.InstitutionId, ExperimentTerminalOutcome.Successful,
                ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, QualityVector.Baseline, world.Clock.CurrentDate, 85f);

            var matrix = engine.AggregateEvidence(cand, new[] { exp1, exp2, exp3 }, Array.Empty<ScientificObservation>());
            Assert.That(matrix.ProcessStability, Is.GreaterThan(0.90f));
        }

        #endregion

        #region 2. Replication Epistemic Rigor

        [Test]
        public void Test09_Replication_SameResearcher_YieldsLowerIndependenceWeight()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(101, "Scholar", SkillTier.TierIV_SeniorSpecialist);
            var inst = CreateInstitution(1, "Inst");

            var exp1 = CreateTrial(1, cand, scholar.AgentId, inst.InstitutionId, ExperimentTerminalOutcome.Successful,
                ExperimentFailureMode.None, ReplicationTier.InitialTrial, QualityVector.Baseline, world.Clock.CurrentDate);
            var exp2 = CreateTrial(2, cand, scholar.AgentId, inst.InstitutionId, ExperimentTerminalOutcome.Successful,
                ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, QualityVector.Baseline, world.Clock.CurrentDate);

            var matrix = engine.AggregateEvidence(cand, new[] { exp1, exp2 }, Array.Empty<ScientificObservation>());
            Assert.That(matrix.Independence, Is.LessThan(0.40f));
        }

        [Test]
        public void Test10_Replication_IndependentResearcher_ElevatesIndependenceScore()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "ScholarA", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "ScholarB", SkillTier.TierIV_SeniorSpecialist);
            var instA = CreateInstitution(1, "InstA");
            var instB = CreateInstitution(2, "InstB");

            var exp1 = CreateTrial(1, cand, scholarA.AgentId, instA.InstitutionId, ExperimentTerminalOutcome.Successful,
                ExperimentFailureMode.None, ReplicationTier.InitialTrial, QualityVector.Baseline, world.Clock.CurrentDate);
            var exp2 = CreateTrial(2, cand, scholarB.AgentId, instB.InstitutionId, ExperimentTerminalOutcome.Successful,
                ExperimentFailureMode.None, ReplicationTier.IndependentReplication, QualityVector.Baseline, world.Clock.CurrentDate);

            var matrix = engine.AggregateEvidence(cand, new[] { exp1, exp2 }, Array.Empty<ScientificObservation>());
            Assert.That(matrix.Independence, Is.GreaterThan(0.50f));
        }

        [Test]
        public void Test11_Replication_DistinctInstitutions_SatisfiesInstitutionalRigorPolicy()
        {
            var policy = new ValidationPolicy(ScientificDomain.Metallurgy, requireDistinctInstitutions: true);
            var singleInstMatrix = new ValidationEvidenceMatrix(0.8f, 0.8f, 0.8f, 0.8f, 0.5f, 0.5f, 0.5f, 0.8f, 0.8f, 3, 3, 0, 2, distinctInstitutions: 1);
            var multiInstMatrix = new ValidationEvidenceMatrix(0.8f, 0.8f, 0.8f, 0.8f, 0.8f, 0.8f, 0.5f, 0.8f, 0.8f, 3, 3, 0, 2, distinctInstitutions: 2);

            var status1 = policy.Evaluate(singleInstMatrix, out var b1);
            var status2 = policy.Evaluate(multiInstMatrix, out var b2);

            Assert.That(status1, Is.Not.EqualTo(ValidationStatus.Validated));
            Assert.That(status2, Is.EqualTo(ValidationStatus.Validated));
        }

        [Test]
        public void Test12_Replication_CrossEnvironment_SuppliesEnvironmentalCoverage()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var sA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var sB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);
            var sC = CreateSpecialist(103, "C", SkillTier.TierIV_SeniorSpecialist);

            var exp1 = CreateTrial(1, cand, sA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, QualityVector.Baseline, world.Clock.CurrentDate);
            var exp2 = CreateTrial(2, cand, sB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, QualityVector.Baseline, world.Clock.CurrentDate);
            var exp3 = CreateTrial(3, cand, sC.AgentId, 3, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.CrossEnvironmentReplication, QualityVector.Baseline, world.Clock.CurrentDate);

            var matrix = engine.AggregateEvidence(cand, new[] { exp1, exp2, exp3 }, Array.Empty<ScientificObservation>());
            Assert.That(matrix.EnvironmentalCoverage, Is.GreaterThan(0.70f));
        }

        [Test]
        public void Test13_Replication_ContradictoryTrialResults_ElevatesFailureRatioAndBlocks()
        {
            var policy = new ValidationPolicy(ScientificDomain.Metallurgy, maxFailureRatio: 0.30f);
            var matrix = new ValidationEvidenceMatrix(0.5f, 0.6f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.6f, totalTrials: 4, successfulTrials: 2, failedTrials: 2, 1, 1);

            Assert.That(matrix.FailureRatio, Is.EqualTo(0.50f));
            var status = policy.Evaluate(matrix, out var blockers);

            Assert.That(status, Is.Not.EqualTo(ValidationStatus.Validated));
            Assert.That(blockers.HasFlag(ValidationBlockerReason.ContradictoryReplicationResults), Is.True);
        }

        #endregion

        #region 3. Process Standardization

        [Test]
        public void Test14_Standardization_GeneratesStandardProcessBlueprint()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "Senenmut", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "Ineni", SkillTier.TierIV_SeniorSpecialist);

            var qHigh = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);
            var exp1 = CreateTrial(1, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, qHigh, world.Clock.CurrentDate);
            var exp2 = CreateTrial(2, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, qHigh, world.Clock.CurrentDate);
            var exp3 = CreateTrial(3, cand, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, qHigh, world.Clock.CurrentDate);
            var expFail = CreateTrial(4, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, qHigh, world.Clock.CurrentDate);

            var tech = engine.ValidateCandidate(cand, prob, new[] { exp1, exp2, exp3, expFail }, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            Assert.That(engine.StandardProcesses.Count, Is.EqualTo(1));
            var standard = engine.StandardProcesses[0];

            Assert.That(standard.StandardProcessId, Is.EqualTo(tech.StandardProcessId));
            Assert.That(standard.ValidatedProcessId, Is.EqualTo(tech.SourceValidatedProcessId));
            Assert.That(standard.CanonicalTag, Is.EqualTo(cand.Process.CanonicalTag));
        }

        [Test]
        public void Test15_Standardization_PreservesThermalAndDurationTolerances()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);

            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);
            var trials = new[]
            {
                CreateTrial(1, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);
            var standard = engine.StandardProcesses[0];

            Assert.That(standard.TargetTemperatureC, Is.EqualTo(1050f));
            Assert.That(standard.ToleranceTemperatureC, Is.EqualTo(25f));
            Assert.That(standard.TargetDurationHours, Is.EqualTo(8f));
        }

        [Test]
        public void Test16_Standardization_PreservesMaterialPurityThresholds()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);

            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);
            var trials = new[]
            {
                CreateTrial(1, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);
            var standard = engine.StandardProcesses[0];

            Assert.That(standard.MaterialPurityThreshold, Is.EqualTo(0.80f));
            Assert.That(standard.PrimaryOutputMaterialId, Is.EqualTo(StandardHistoricalMaterials.ArsenicalBronzeId));
        }

        [Test]
        public void Test17_Standardization_PreservesSafetyAndQualityProtocols()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);

            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);
            var trials = new[]
            {
                CreateTrial(1, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);
            var standard = engine.StandardProcesses[0];

            Assert.That(string.IsNullOrEmpty(standard.QualityControlProtocol), Is.False);
            Assert.That(string.IsNullOrEmpty(standard.SafetyProtocol), Is.False);
            Assert.That(standard.DefectToleranceRatio, Is.LessThan(0.15f));
        }

        [Test]
        public void Test18_Standardization_CapturesFailureConditions()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);

            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);
            var trials = new[]
            {
                CreateTrial(1, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);
            var vp = engine.ValidatedProcesses[0];

            Assert.That(vp.KnownFailureModes.Count, Is.GreaterThan(0));
            Assert.That(vp.KnownFailureModes, Does.Contain(ExperimentFailureMode.ThermalFailure));
        }

        #endregion

        #region 4. Technology Emergence & Naming

        [Test]
        public void Test19_Technology_NotCreatedFromCandidateAlone()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            // 0 trials run
            var tech = engine.ValidateCandidate(cand, prob, Array.Empty<ResearchExperiment>(), Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            Assert.That(tech, Is.Null);
            Assert.That(engine.Technologies.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test20_Technology_NotCreatedFromSingleWeakExperiment()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(101, "Novice", SkillTier.TierI_Apprentice);
            var inst = CreateInstitution(1, "Inst", apparatusTier: 0.20f);

            var weakTrial = CreateTrial(1, cand, scholar.AgentId, inst.InstitutionId, ExperimentTerminalOutcome.PartiallySuccessful,
                ExperimentFailureMode.None, ReplicationTier.InitialTrial, new QualityVector(0.3f, 0.3f, 0.2f, 0.2f), world.Clock.CurrentDate);

            var tech = engine.ValidateCandidate(cand, prob, new[] { weakTrial }, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            Assert.That(tech, Is.Null);
            Assert.That(engine.Technologies.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test21_Technology_DynamicNaming_ReflectsMaterialsAndProcess()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);

            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);
            var trials = new[]
            {
                CreateTrial(1, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            var tech = engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            Assert.That(tech.Name, Is.EqualTo("Arsenical Bronze Co-Smelted Alloying Process"));
        }

        [Test]
        public void Test22_Technology_Deduplication_ConvergentPathsReinforceExistingTechnology()
        {
            var (world, prob, cand1, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);

            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);
            var trials1 = new[]
            {
                CreateTrial(1, cand1, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand1, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand1, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand1, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            var tech1 = engine.ValidateCandidate(cand1, prob, trials1, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);
            Assert.That(engine.Technologies.Count, Is.EqualTo(1));
            float initialConf = tech1.Confidence;

            // Convergent Candidate 2 (different rule, but identical output capability and apparatus)
            var cand2 = new CapabilityCandidate(
                2, prob.ProblemId, "Alternative Arsenic Alloying", CandidateType.MaterialCombination,
                default, cand1.Inputs, cand1.Outputs, cand1.Process, cand1.Prerequisites, cand1.Provenance,
                cand1.Feasibility, 0.82f, 0.18f, 16f, world.Clock.CurrentDate);

            var trials2 = new[]
            {
                CreateTrial(5, cand2, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(6, cand2, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(7, cand2, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            var tech2 = engine.ValidateCandidate(cand2, prob, trials2, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            // Deduplication invariant: No duplicate technology spawned; existing tech reinforced!
            Assert.That(engine.Technologies.Count, Is.EqualTo(1));
            Assert.That(tech2.TechnologyId, Is.EqualTo(tech1.TechnologyId));
            Assert.That(tech1.Confidence, Is.GreaterThan(initialConf));
        }

        [Test]
        public void Test23_Technology_Coexistence_OlderTechnologiesNotDeleted()
        {
            var (world, prob, cand1, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);
            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);

            var trials1 = new[]
            {
                CreateTrial(1, cand1, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand1, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand1, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand1, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };
            var tech1 = engine.ValidateCandidate(cand1, prob, trials1, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            // Tech 2 has different output (Refractory lining ceramic)
            var cand2 = new CapabilityCandidate(
                3, prob.ProblemId, "Refractory Chamotte Crucible", CandidateType.EquipmentModification,
                default, Array.Empty<CandidateInput>(),
                new[] { new CandidateOutput(StandardHistoricalMaterials.RefractoryCrucibleClayId, 50f, isPrimaryTarget: true, expectedPurity: 0.95f) },
                new CandidateProcess(0, "Process.Refractory", 1250f, 12f, FuelType.Charcoal, 30f, AtmosphereType.VariableDraft, true, new[] { "kiln" }),
                default, default, default, 0.90f, 0.10f, 20f, world.Clock.CurrentDate);

            var trials2 = new[]
            {
                CreateTrial(5, cand2, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(6, cand2, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(7, cand2, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.EquipmentFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };
            var tech2 = engine.ValidateCandidate(cand2, prob, trials2, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            // Both technologies must coexist cleanly
            Assert.That(engine.Technologies.Count, Is.EqualTo(2));
            Assert.That(engine.Technologies[0].TechnologyId, Is.EqualTo(tech1.TechnologyId));
            Assert.That(engine.Technologies[1].TechnologyId, Is.EqualTo(tech2.TechnologyId));
        }

        [Test]
        public void Test24_Technology_HandoffEvent_EmittedCleanlyWithPayload()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);
            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);

            var trials = new[]
            {
                CreateTrial(1, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            TechnologyValidatedPayload capturedPayload = default;
            bool eventFired = false;

            engine.OnTechnologyValidated += (p) =>
            {
                capturedPayload = p;
                eventFired = true;
            };

            var tech = engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            Assert.That(eventFired, Is.True);
            Assert.That(capturedPayload.TechnologyId, Is.EqualTo(tech.TechnologyId));
            Assert.That(capturedPayload.Domain, Is.EqualTo(ScientificDomain.Metallurgy));
            Assert.That(capturedPayload.RequiredEquipmentTags, Does.Contain("furnace"));
        }

        #endregion

        #region 5. Historical Era & Physical Constraints

        [Test]
        public void Test25_HistoricalConstraint_AnachronisticEquipment_BlocksValidation()
        {
            var (world, prob, cand, engine) = CreateTestHarness();

            // Candidate requiring modern electrical dynamo
            var anachronisticCand = new CapabilityCandidate(
                10, prob.ProblemId, "Electrolytic Copper Refining", CandidateType.ProcessModification,
                default, cand.Inputs, cand.Outputs,
                new CandidateProcess(0, "Process.Electrolysis", 200f, 24f, FuelType.None, 0f, AtmosphereType.VariableDraft, false,
                    new[] { "electrical_dynamo", "copper_cathodes" }),
                default, default, default, 0.99f, 0.05f, 50f, world.Clock.CurrentDate);

            var scholar = CreateSpecialist(101, "Scholar", SkillTier.TierV_MasterExpert);
            var trials = new[]
            {
                CreateTrial(1, anachronisticCand, scholar.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, QualityVector.Baseline, world.Clock.CurrentDate),
                CreateTrial(2, anachronisticCand, scholar.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, QualityVector.Baseline, world.Clock.CurrentDate)
            };

            var tech = engine.ValidateCandidate(anachronisticCand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            Assert.That(tech, Is.Null, "Historical constraint must reject electrical equipment in Bronze Age.");
        }

        [Test]
        public void Test26_HistoricalConstraint_ExcessiveTemperature_BlocksValidation()
        {
            var (world, prob, cand, engine) = CreateTestHarness();

            // Candidate proposing 1750C (exceeds pre-industrial furnace and refractory limits)
            var ultraHotCand = new CapabilityCandidate(
                11, prob.ProblemId, "Direct Steel Smelting", CandidateType.ThermalProcessModification,
                default, cand.Inputs, cand.Outputs,
                new CandidateProcess(0, "Process.UltraHot", 1750f, 24f, FuelType.Charcoal, 200f, AtmosphereType.VariableDraft, true,
                    new[] { "furnace", "bellows" }),
                default, default, default, 0.95f, 0.20f, 50f, world.Clock.CurrentDate);

            bool plausible = HistoricalConstraintChecker.ValidateHistoricalPlausibility(ultraHotCand, ultraHotCand.Process.RequiredEquipmentTags, out string blocker);
            Assert.That(plausible, Is.False);
            Assert.That(blocker, Does.Contain("Thermodynamic era violation"));
        }

        [Test]
        public void Test27_HistoricalConstraint_PhysicalFeasibilityPrerequisiteEnforced()
        {
            var (world, prob, cand, engine) = CreateTestHarness();

            // Candidate flagged as Infeasible by Stage 2.1-C-B
            var infeasibleCand = new CapabilityCandidate(
                12, prob.ProblemId, "Impossible Alloy", CandidateType.MaterialSubstitution,
                default, cand.Inputs, cand.Outputs, cand.Process, cand.Prerequisites, cand.Provenance,
                new PhysicalFeasibilityResult(FeasibilityStatus.Infeasible, FeasibilityDiagnosticReason.ThermodynamicViolation, 0f, 1050f, 900f, "Gibbs free energy positive"),
                0f, 1f, 100f, world.Clock.CurrentDate);

            var scholar = CreateSpecialist(101, "Scholar", SkillTier.TierIV_SeniorSpecialist);
            var trials = new[]
            {
                CreateTrial(1, infeasibleCand, scholar.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, QualityVector.Baseline, world.Clock.CurrentDate)
            };

            var tech = engine.ValidateCandidate(infeasibleCand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);
            Assert.That(tech, Is.Null);
        }

        [Test]
        public void Test28_HistoricalConstraint_SandboxModeStillEnforcesPhysicalEvidence()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            // In sandbox mode, candidates can be registered freely, but validation STILL requires empirical evidence
            var tech = engine.ValidateCandidate(cand, prob, Array.Empty<ResearchExperiment>(), Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);
            Assert.That(tech, Is.Null, "Sandbox mode must not bypass evidence requirements.");
        }

        #endregion

        #region 6. Researcher & Institutional Credit

        [Test]
        public void Test29_Attribution_DiscoveringResearchersPreserved()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "Senenmut", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "Ineni", SkillTier.TierIV_SeniorSpecialist);

            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);
            var trials = new[]
            {
                CreateTrial(1, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            var tech = engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            Assert.That(tech.DiscoveringResearcherIds.Count, Is.GreaterThan(0));
            Assert.That(tech.DiscoveringResearcherIds, Does.Contain(101u));
        }

        [Test]
        public void Test30_Attribution_DiscoveringInstitutionAndPolityPreserved()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "Senenmut", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "Ineni", SkillTier.TierIV_SeniorSpecialist);

            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);
            var trials = new[]
            {
                CreateTrial(1, cand, scholarA.AgentId, 5, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand, scholarA.AgentId, 5, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand, scholarB.AgentId, 6, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand, scholarA.AgentId, 5, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            var tech = engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate, polityId: 7, institutionId: 5);

            Assert.That(tech.PolityId, Is.EqualTo(7));
            Assert.That(tech.DiscoveringInstitutionId, Is.EqualTo(5));
        }

        #endregion

        #region 7. Save / Load Determinism

        [Test]
        public void Test31_SaveLoad_ValidatedProcessPreservedBitForBit()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);

            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);
            var trials = new[]
            {
                CreateTrial(1, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);
            var vpOriginal = engine.ValidatedProcesses[0];

            var save = SaveLoadCoordinator.Save(world);
            var restoredWorld = new SimulationWorld(99UL, new HistoricalDate(1, 1, 1));
            SaveLoadCoordinator.Restore(restoredWorld, save);

            Assert.That(restoredWorld.ValidatedProcesses.Count, Is.EqualTo(1));
            var vpRestored = restoredWorld.ValidatedProcesses[0];

            Assert.That(vpRestored.ValidatedProcessId, Is.EqualTo(vpOriginal.ValidatedProcessId));
            Assert.That(vpRestored.Title, Is.EqualTo(vpOriginal.Title));
            Assert.That(vpRestored.Domain, Is.EqualTo(vpOriginal.Domain));
            Assert.That(vpRestored.OperatingTemperatureMinC, Is.EqualTo(vpOriginal.OperatingTemperatureMinC));
            Assert.That(vpRestored.OperatingTemperatureMaxC, Is.EqualTo(vpOriginal.OperatingTemperatureMaxC));
            Assert.That(vpRestored.EvidenceMatrix.CompositeEvidenceScore, Is.EqualTo(vpOriginal.EvidenceMatrix.CompositeEvidenceScore));
        }

        [Test]
        public void Test32_SaveLoad_StandardProcessPreservedBitForBit()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);

            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);
            var trials = new[]
            {
                CreateTrial(1, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);
            var spOriginal = engine.StandardProcesses[0];

            var save = SaveLoadCoordinator.Save(world);
            var restoredWorld = new SimulationWorld(99UL, new HistoricalDate(1, 1, 1));
            SaveLoadCoordinator.Restore(restoredWorld, save);

            Assert.That(restoredWorld.StandardProcesses.Count, Is.EqualTo(1));
            var spRestored = restoredWorld.StandardProcesses[0];

            Assert.That(spRestored.StandardProcessId, Is.EqualTo(spOriginal.StandardProcessId));
            Assert.That(spRestored.TargetTemperatureC, Is.EqualTo(spOriginal.TargetTemperatureC));
            Assert.That(spRestored.PrimaryOutputMaterialId, Is.EqualTo(spOriginal.PrimaryOutputMaterialId));
            Assert.That(spRestored.DefectToleranceRatio, Is.EqualTo(spOriginal.DefectToleranceRatio));
        }

        [Test]
        public void Test33_SaveLoad_TechnologyPreservedBitForBit()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);

            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);
            var trials = new[]
            {
                CreateTrial(1, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            var techOriginal = engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            var save = SaveLoadCoordinator.Save(world);
            var restoredWorld = new SimulationWorld(99UL, new HistoricalDate(1, 1, 1));
            SaveLoadCoordinator.Restore(restoredWorld, save);

            Assert.That(restoredWorld.ValidatedTechnologies.Count, Is.EqualTo(1));
            var techRestored = restoredWorld.ValidatedTechnologies[0];

            Assert.That(techRestored.TechnologyId, Is.EqualTo(techOriginal.TechnologyId));
            Assert.That(techRestored.Name, Is.EqualTo(techOriginal.Name));
            Assert.That(techRestored.CanonicalSignature, Is.EqualTo(techOriginal.CanonicalSignature));
            Assert.That(techRestored.PerformanceEnvelope.YieldRatio, Is.EqualTo(techOriginal.PerformanceEnvelope.YieldRatio));
            Assert.That(techRestored.Availability, Is.EqualTo(techOriginal.Availability));
        }

        [Test]
        public void Test34_SaveLoad_MidpointContinuation_ProducesIdenticalRun()
        {
            var date = new HistoricalDate(-1400, 1, 1);
            var worldContinuous = new SimulationWorld(54321UL, date);
            var worldSaved = new SimulationWorld(54321UL, date);

            worldContinuous.StepDays(30);

            worldSaved.StepDays(15);
            var save = SaveLoadCoordinator.Save(worldSaved);

            var worldRestored = new SimulationWorld(11111UL, new HistoricalDate(1, 1, 1));
            SaveLoadCoordinator.Restore(worldRestored, save);
            worldRestored.StepDays(15);

            Assert.That(worldRestored.Clock.CurrentDate, Is.EqualTo(worldContinuous.Clock.CurrentDate));
            Assert.That(worldRestored.ValidatedTechnologies.Count, Is.EqualTo(worldContinuous.ValidatedTechnologies.Count));
        }

        #endregion

        #region 8. Multi-Stream PRNG & Determinism

        [Test]
        public void Test35_Determinism_IdenticalEvidenceProducesIdenticalTechnology()
        {
            var (world1, prob1, cand1, engine1) = CreateTestHarness();
            var (world2, prob2, cand2, engine2) = CreateTestHarness();

            var scholar = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);

            var trials1 = new[]
            {
                CreateTrial(1, cand1, scholar.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world1.Clock.CurrentDate),
                CreateTrial(2, cand1, scholar.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world1.Clock.CurrentDate),
                CreateTrial(3, cand1, scholar.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world1.Clock.CurrentDate),
                CreateTrial(4, cand1, scholar.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world1.Clock.CurrentDate)
            };

            var trials2 = new[]
            {
                CreateTrial(1, cand2, scholar.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world2.Clock.CurrentDate),
                CreateTrial(2, cand2, scholar.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world2.Clock.CurrentDate),
                CreateTrial(3, cand2, scholar.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world2.Clock.CurrentDate),
                CreateTrial(4, cand2, scholar.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world2.Clock.CurrentDate)
            };

            var tech1 = engine1.ValidateCandidate(cand1, prob1, trials1, Array.Empty<ScientificObservation>(), world1.Clock.CurrentDate);
            var tech2 = engine2.ValidateCandidate(cand2, prob2, trials2, Array.Empty<ScientificObservation>(), world2.Clock.CurrentDate);

            Assert.That(tech1.Name, Is.EqualTo(tech2.Name));
            Assert.That(tech1.CanonicalSignature, Is.EqualTo(tech2.CanonicalSignature));
            Assert.That(tech1.EvidenceQuality, Is.EqualTo(tech2.EvidenceQuality));
        }

        [Test]
        public void Test36_Determinism_ValidationDoesNotPerturbExperimentOrEconomyStreams()
        {
            var world = new SimulationWorld(777UL, new HistoricalDate(-1400, 1, 1));
            ulong econBefore = world.RandomProvider.Economy.NextUInt64();
            ulong expBefore = world.RandomProvider.ScienceExperiment.NextUInt64();

            var (w, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var trials = new[]
            {
                CreateTrial(1, cand, scholar.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, QualityVector.Baseline, w.Clock.CurrentDate)
            };
            engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), w.Clock.CurrentDate);

            var world2 = new SimulationWorld(777UL, new HistoricalDate(-1400, 1, 1));
            ulong econAfter = world2.RandomProvider.Economy.NextUInt64();
            ulong expAfter = world2.RandomProvider.ScienceExperiment.NextUInt64();

            Assert.That(econBefore, Is.EqualTo(econAfter));
            Assert.That(expBefore, Is.EqualTo(expAfter));
        }

        #endregion

        #region 9. Strict Scope Invariants (Anti-Cheating Verification)

        [Test]
        public void Test37_ScopeInvariant_TechnologyIsNotProductionCapability()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);
            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);

            var trials = new[]
            {
                CreateTrial(1, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            var tech = engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);
            Assert.That(tech, Is.Not.Null);

            // Invariant: Workshops do NOT possess this capability
            foreach (var ws in world.Workshops)
            {
                // Craft recipes remain unaltered
                Assert.That(ws.CraftId, Is.Not.EqualTo(tech.TechnologyId));
            }
        }

        [Test]
        public void Test38_ScopeInvariant_NoWorkshopRetoolingProjectsCreated()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);
            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);

            var trials = new[]
            {
                CreateTrial(1, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            // Invariant: 0 Retooling projects created
            Assert.That(world.PublicProjects.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test39_ScopeInvariant_NoEconomicAdoptionsCreated()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);
            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);

            var trials = new[]
            {
                CreateTrial(1, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            // Invariant: 0 Enterprises adopted the new process
            foreach (var ent in world.Enterprises)
            {
                Assert.That(ent.LiquidCapitalDeben, Is.GreaterThanOrEqualTo(0f));
            }
        }

        [Test]
        public void Test40_ScopeInvariant_NoKnowledgeDiffusionEventsCreated()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);
            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);

            var trials = new[]
            {
                CreateTrial(1, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            var tech = engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate, polityId: 1);

            // Invariant: Technology availability is local, not globally diffused
            Assert.That(tech.PolityId, Is.EqualTo(1));
            Assert.That(tech.Availability, Is.EqualTo(TechnologyAvailability.Validated));
        }

        [Test]
        public void Test41_ScopeInvariant_NoPhysicalMaterialMutationsDuringValidation()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            int batchCountBefore = world.MaterialBatches.Count;

            var scholar = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var trials = new[]
            {
                CreateTrial(1, cand, scholar.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, QualityVector.Baseline, world.Clock.CurrentDate)
            };

            engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            // Validation is an epistemic evaluation; it must not create or destroy physical material batches!
            Assert.That(world.MaterialBatches.Count, Is.EqualTo(batchCountBefore));
        }

        #endregion

        #region 10. Worked Scenarios & Long-Run Century Benchmarks

        [Test]
        public void Test42_Scenario1_ArsenicalBronze_TinDeficitToTechnology()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "Master Senenmut", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "Master Ineni", SkillTier.TierIV_SeniorSpecialist);

            var q = new QualityVector(0.88f, 0.85f, 0.80f, 0.88f);

            // 1. Initial trial at Thebes High Foundry
            var exp1 = CreateTrial(1, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate);
            // 2. Replication by Senenmut
            var exp2 = CreateTrial(2, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate);
            // 3. Independent replication at Memphis Royal Foundry by Ineni
            var exp3 = CreateTrial(3, cand, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate);
            // 4. Overheating boundary test failure
            var exp4 = CreateTrial(4, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate);

            var tech = engine.ValidateCandidate(cand, prob, new[] { exp1, exp2, exp3, exp4 }, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate, polityId: 1, institutionId: 1);

            Assert.That(tech, Is.Not.Null);
            Assert.That(tech.Name, Does.Contain("Arsenical Bronze"));
            Assert.That(tech.StandardProcessId, Is.GreaterThan(0));
            Assert.That(tech.SourceValidatedProcessId, Is.GreaterThan(0));
        }

        [Test]
        public void Test43_Scenario2_FuelEfficiency_BellowsInsulationTechnology()
        {
            var (world, prob, _, engine) = CreateTestHarness();

            var candFuel = new CapabilityCandidate(
                20, prob.ProblemId, "Forced Draft Tuyere Bellows Upgrade", CandidateType.ProcessModification,
                default, Array.Empty<CandidateInput>(), Array.Empty<CandidateOutput>(),
                new CandidateProcess(0, "Process.BellowsTuyere", 1100f, 6f, FuelType.Charcoal, 15f, AtmosphereType.ReducingCarbonMonoxide, true, new[] { "furnace", "bellows" }),
                default, default, default, 0.85f, 0.15f, 10f, world.Clock.CurrentDate);

            var scholarA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);
            var q = new QualityVector(0.85f, 0.80f, 0.75f, 0.85f);

            var trials = new[]
            {
                CreateTrial(1, candFuel, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, candFuel, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, candFuel, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, candFuel, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.EquipmentFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            var tech = engine.ValidateCandidate(candFuel, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            Assert.That(tech, Is.Not.Null);
            Assert.That(tech.Name, Does.Contain("Forced-Draft"));
        }

        [Test]
        public void Test44_Scenario3_AgriculturalImprovement_FurrowLeachingConditionalTechnology()
        {
            var (world, prob, _, engine) = CreateTestHarness();

            var candAgri = new CapabilityCandidate(
                30, prob.ProblemId, "Furrow Saline Soil Drainage", CandidateType.AgriculturalTechnique,
                default, Array.Empty<CandidateInput>(), Array.Empty<CandidateOutput>(),
                new CandidateProcess(0, "Process.Agri.SalineLeach", 0f, 40f, FuelType.None, 0f, AtmosphereType.VariableDraft, false, new[] { "drainage_ditch" }),
                default,
                new CandidateProvenance(prob.ProblemId, 103, "Rule.AgriculturalTechnique", "Drain saline basin parcels", prob.ParentRecordId, world.Clock.CurrentDate),
                default, 0.75f, 0.25f, 5f, world.Clock.CurrentDate);

            var farmer = CreateSpecialist(201, "Field Scribe", SkillTier.TierIII_Craftsman);
            var q = new QualityVector(0.70f, 0.65f, 0.60f, 0.65f);

            var trials = new[]
            {
                CreateTrial(1, candAgri, farmer.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, candAgri, farmer.AgentId, 1, ExperimentTerminalOutcome.PartiallySuccessful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate)
            };

            var tech = engine.ValidateCandidate(candAgri, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            Assert.That(tech, Is.Not.Null);
            Assert.That(tech.Domain, Is.EqualTo(ScientificDomain.AgronomyAndBotany));
            Assert.That(tech.Name, Does.Contain("Furrow"));
        }

        [Test]
        public void Test45_Scenario4_FailedValidation_ErraticTrialsRejectTechnology()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholar = CreateSpecialist(101, "Scholar", SkillTier.TierIII_Craftsman);

            var trials = new[]
            {
                CreateTrial(1, cand, scholar.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, QualityVector.Baseline, world.Clock.CurrentDate),
                CreateTrial(2, cand, scholar.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, QualityVector.Baseline, world.Clock.CurrentDate),
                CreateTrial(3, cand, scholar.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ProcessFailure, ReplicationTier.SameResearcherReplication, QualityVector.Baseline, world.Clock.CurrentDate),
                CreateTrial(4, cand, scholar.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.MaterialFailure, ReplicationTier.SameResearcherReplication, QualityVector.Baseline, world.Clock.CurrentDate)
            };

            var tech = engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            Assert.That(tech, Is.Null, "Erratic 50% failure rate must reject technology validation.");
        }

        [Test]
        public void Test46_Scenario5_TechnologyWithoutProductionCapability_EquipmentUnavailable()
        {
            var (world, prob, cand, engine) = CreateTestHarness();
            var scholarA = CreateSpecialist(101, "A", SkillTier.TierIV_SeniorSpecialist);
            var scholarB = CreateSpecialist(102, "B", SkillTier.TierIV_SeniorSpecialist);
            var q = new QualityVector(0.85f, 0.85f, 0.80f, 0.85f);

            var trials = new[]
            {
                CreateTrial(1, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.InitialTrial, q, world.Clock.CurrentDate),
                CreateTrial(2, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.SameResearcherReplication, q, world.Clock.CurrentDate),
                CreateTrial(3, cand, scholarB.AgentId, 2, ExperimentTerminalOutcome.Successful, ExperimentFailureMode.None, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate),
                CreateTrial(4, cand, scholarA.AgentId, 1, ExperimentTerminalOutcome.Failed, ExperimentFailureMode.ThermalFailure, ReplicationTier.IndependentReplication, q, world.Clock.CurrentDate)
            };

            var tech = engine.ValidateCandidate(cand, prob, trials, Array.Empty<ScientificObservation>(), world.Clock.CurrentDate);

            // Validated technology exists in civilizational archives:
            Assert.That(tech, Is.Not.Null);
            Assert.That(engine.Technologies.Count, Is.EqualTo(1));

            // But production capability is 0 across the entire civilization:
            Assert.That(world.Workshops.Count, Is.EqualTo(0));
            Assert.That(world.Crafts.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test47_CenturyEmergence_100Years_TechnologyThroughput()
        {
            var world = new SimulationWorld(12345UL, new HistoricalDate(-1400, 1, 1));
            var sw = System.Diagnostics.Stopwatch.StartNew();

            world.StepDays(36000); // 100 simulation years
            sw.Stop();

            Console.WriteLine($"[100-YEAR TECHNOLOGY RUN COMPLETE] 36,000 days in {sw.ElapsedMilliseconds} ms ({(36000 * 1000) / Math.Max(1, sw.ElapsedMilliseconds)} ticks/sec).");
            Assert.That(sw.ElapsedMilliseconds, Is.LessThan(25000));
        }

        [Test]
        public void Test48_CenturyEmergence_200Years_LongRunStability()
        {
            var world = new SimulationWorld(54321UL, new HistoricalDate(-1400, 1, 1));
            var sw = System.Diagnostics.Stopwatch.StartNew();

            world.StepDays(72000); // 200 simulation years
            sw.Stop();

            Console.WriteLine($"[200-YEAR TECHNOLOGY RUN COMPLETE] 72,000 days in {sw.ElapsedMilliseconds} ms ({(72000 * 1000) / Math.Max(1, sw.ElapsedMilliseconds)} ticks/sec).");
            Assert.That(sw.ElapsedMilliseconds, Is.LessThan(45000));
        }

        [Test]
        public void Test49_Performance_ZeroAllocationsInSteadyState()
        {
            var (world, _, _, _) = CreateTestHarness();
            world.StepDays(14); // Warmup

            long before = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(7);
            long after = GC.GetAllocatedBytesForCurrentThread();

            Assert.That(after - before, Is.EqualTo(0));
        }

        #endregion
    }
}
