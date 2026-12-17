using System;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Core.Random;
using Game.Economy.Commerce;
using Game.International.Labor;
using Game.Science.Candidates;
using Game.Science.Materials;
using Game.Science.Problems;
using Game.Science.Serialization;
using Game.Simulation.Chronicle;
using Game.Simulation.Engines;
using Game.Simulation.World;
using Game.Time;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class CapabilityCandidateTests
    {
        private (SimulationWorld world, ResearchProblem problem, CandidateGenerationEngine engine) CreateTestHarness(ulong seed = 77777UL)
        {
            var date = new HistoricalDate(-1400, 1, 1);
            var world = new SimulationWorld(seed, date);

            // Setup market with acute tin scarcity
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
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.BronzeIngot,
                CurrentStock = 5f,
                DailyDemand = 10f,
                DailySupply = 2f,
                BaselinePrice = 50f,
                LastSpotPrice = 120f,
                ElasticityExponent = 1.5f
            });
            world.AddMarket(market);

            // Induce tin scarcity research problem
            var prob = new ResearchProblem(
                problemId: 101,
                deduplicationKey: "Cat_1_Dom_2_Sett_10_Comm_TinOre",
                title: "Acute Tin Deficit in Metallurgical Foundries",
                category: ProblemCategory.ResourceScarcity,
                domains: ProblemDomain.Materials | ProblemDomain.Economy,
                context: new ProblemContext(
                    originSettlementId: 10,
                    kingdomId: 1,
                    territoryId: 1,
                    targetCommodityId: (uint)CommodityType.TinOre,
                    targetEntityId: 0),
                evidence: new ProblemEvidence(
                    observedStock: 2f,
                    observedDemand: 15f,
                    observedPrice: 70f,
                    baselinePrice: 25f,
                    durationDays: 30,
                    affectedPopulation: 1500,
                    economicImpactDeben: 1200f,
                    strategicRisk: 0.85f),
                ownership: new ProblemOwnership(ProblemOwnershipScope.Settlement, 10, 1, 1500),
                detectedDate: date,
                parentRecordId: 9001);

            world.Problems.EnqueueOrUpdate(prob);

            var engine = world.Science.CandidateGeneration;

            return (world, prob, engine);
        }

        private CandidateGenerationContext CreateDefaultContext(
            ResearchProblem problem,
            float maxTempC = 1150f,
            SkillTier maxSkill = SkillTier.TierII_Journeyman,
            IReadOnlyList<uint> availableMaterials = null,
            IReadOnlyList<string> equipmentTags = null,
            IReadOnlyDictionary<uint, float> localMaterialStock = null)
        {
            var mats = availableMaterials ?? new uint[]
            {
                StandardHistoricalMaterials.MalachiteCopperOreId,
                StandardHistoricalMaterials.RefinedCopperId,
                StandardHistoricalMaterials.ArsenicMineralOreId,
                StandardHistoricalMaterials.GalenaLeadOreId,
                StandardHistoricalMaterials.HardwoodCharcoalId,
                StandardHistoricalMaterials.LimestoneFluxId,
                StandardHistoricalMaterials.OakWoodAshId,
                StandardHistoricalMaterials.RefractoryCrucibleClayId
            };

            var equip = equipmentTags ?? new string[] { "furnace", "bellows", "crucible", "ingot_mold", "kiln" };

            var localStock = localMaterialStock ?? new Dictionary<uint, float>
            {
                [StandardHistoricalMaterials.MalachiteCopperOreId] = 300f,
                [StandardHistoricalMaterials.RefinedCopperId] = 200f,
                [StandardHistoricalMaterials.ArsenicMineralOreId] = 50f,
                [StandardHistoricalMaterials.GalenaLeadOreId] = 80f,
                [StandardHistoricalMaterials.HardwoodCharcoalId] = 500f,
                [StandardHistoricalMaterials.LimestoneFluxId] = 100f,
                [StandardHistoricalMaterials.RefractoryCrucibleClayId] = 50f
            };

            return new CandidateGenerationContext(
                problem,
                settlementId: 10,
                kingdomId: 1,
                maxAchievableTempC: maxTempC,
                maxArtisanSkill: maxSkill,
                availableMaterialIds: mats,
                localMaterialStockKg: localStock,
                availableProcesses: Array.Empty<TransformationProcess>(),
                availableEquipmentTags: equip);
        }

        #region 1. Candidate Generation

        [Test]
        public void Test01_ProblemProducesRelevantCandidates()
        {
            var (world, prob, engine) = CreateTestHarness();
            var ctx = CreateDefaultContext(prob);

            var candidates = engine.GenerateCandidatesForProblem(
                prob,
                ctx,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes);

            Assert.That(candidates, Is.Not.Null);
            Assert.That(candidates.Count, Is.GreaterThan(0));
            Assert.That(candidates[0].ProblemId, Is.EqualTo(prob.ProblemId));
            Assert.That(candidates[0].Type, Is.EqualTo(CandidateType.MaterialSubstitution));
        }

        [Test]
        public void Test02_IrrelevantCandidatesAreExcluded()
        {
            var (world, prob, engine) = CreateTestHarness();
            var ctx = CreateDefaultContext(prob);

            var candidates = engine.GenerateCandidatesForProblem(
                prob,
                ctx,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes);

            // A metallurgical tin scarcity problem must NOT produce agricultural technique candidates
            for (int i = 0; i < candidates.Count; i++)
            {
                Assert.That(candidates[i].Type, Is.Not.EqualTo(CandidateType.AgriculturalTechnique));
            }
        }

        [Test]
        public void Test03_CandidateTypeClassificationWorks()
        {
            var (world, prob, engine) = CreateTestHarness();
            var ctx = CreateDefaultContext(prob);

            var candidates = engine.GenerateCandidatesForProblem(
                prob,
                ctx,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes);

            Assert.That(candidates[0].Type, Is.EqualTo(CandidateType.MaterialSubstitution));
            Assert.That(candidates[0].Title, Does.Contain("Substitute"));
        }

        [Test]
        public void Test04_CandidateProvenanceIsPreserved()
        {
            var (world, prob, engine) = CreateTestHarness();
            var ctx = CreateDefaultContext(prob);

            var candidates = engine.GenerateCandidatesForProblem(
                prob,
                ctx,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes);

            Assert.That(candidates[0].Provenance, Is.Not.Null);
            Assert.That(candidates[0].Provenance.ProblemId, Is.EqualTo(prob.ProblemId));
            Assert.That(candidates[0].Provenance.ParentRecordId, Is.EqualTo(9001));
            Assert.That(candidates[0].Provenance.RuleName, Does.Contain("MaterialSubstitution"));
        }

        #endregion

        #region 2. Bounding & Search Budget

        [Test]
        public void Test05_MaxCandidatesPerProblemRespected()
        {
            var (world, prob, engine) = CreateTestHarness();
            var ctx = CreateDefaultContext(prob);
            var budget = new CandidateSearchBudget(maxCandidatesPerProblem: 2);

            var candidates = engine.GenerateCandidatesForProblem(
                prob,
                ctx,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes,
                budget);

            Assert.That(candidates.Count, Is.LessThanOrEqualTo(2));
        }

        [Test]
        public void Test06_MaxCandidatesPerRuleRespected()
        {
            var (world, prob, engine) = CreateTestHarness();
            var ctx = CreateDefaultContext(prob);
            var budget = new CandidateSearchBudget(maxCandidatesPerProblem: 10, maxCandidatesPerRule: 1);

            var candidates = engine.GenerateCandidatesForProblem(
                prob,
                ctx,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes,
                budget);

            int subCount = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].Provenance.GenerationRuleId == 101) subCount++;
            }

            Assert.That(subCount, Is.LessThanOrEqualTo(1));
        }

        [Test]
        public void Test07_SearchBudgetTerminates()
        {
            var (world, prob, engine) = CreateTestHarness();
            var ctx = CreateDefaultContext(prob);
            // Ultra-tiny budget of 2 operations
            var budget = new CandidateSearchBudget(maxEvaluationOperations: 2);

            var candidates = engine.GenerateCandidatesForProblem(
                prob,
                ctx,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes,
                budget);

            Assert.That(budget.BudgetExhausted, Is.True);
            Assert.That(budget.OperationsExecuted, Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void Test08_CandidateCountRemainsBoundedUnderHugeMaterialSets()
        {
            var (world, prob, engine) = CreateTestHarness();

            // Create 150 synthetic materials to stress search space
            var hugeMaterials = new List<uint>();
            for (uint m = 500; m < 650; m++)
            {
                hugeMaterials.Add(m);
            }
            hugeMaterials.Add(StandardHistoricalMaterials.ArsenicMineralOreId);
            hugeMaterials.Add(StandardHistoricalMaterials.GalenaLeadOreId);

            var ctx = CreateDefaultContext(prob, availableMaterials: hugeMaterials);

            var candidates = engine.GenerateCandidatesForProblem(
                prob,
                ctx,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes);

            Assert.That(candidates.Count, Is.LessThanOrEqualTo(4));
        }

        #endregion

        #region 3. Deduplication

        [Test]
        public void Test09_EquivalentCandidatesCollapse()
        {
            var (world, prob, engine) = CreateTestHarness();
            var ctx = CreateDefaultContext(prob);

            // Register duplicate rule
            engine.RegisterRule(new MaterialSubstitutionCandidateRule());

            var candidates = engine.GenerateCandidatesForProblem(
                prob,
                ctx,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes);

            // Check that all deduplication keys are unique
            var seenKeys = new HashSet<CandidateDeduplicationKey>();
            for (int i = 0; i < candidates.Count; i++)
            {
                Assert.That(seenKeys.Add(candidates[i].KeyStruct), Is.True, $"Duplicate candidate key found: {candidates[i].KeyStruct.GetHashCode()}");
            }
        }

        [Test]
        public void Test10_CanonicalIDsAreDeterministic()
        {
            var (worldA, probA, engineA) = CreateTestHarness(seed: 1111UL);
            var (worldB, probB, engineB) = CreateTestHarness(seed: 1111UL);

            var ctxA = CreateDefaultContext(probA);
            var ctxB = CreateDefaultContext(probB);

            var candA = engineA.GenerateCandidatesForProblem(probA, ctxA, worldA.Science.Substitutions, worldA.Science.Materials.Materials, worldA.Science.Materials.Processes);
            var candB = engineB.GenerateCandidatesForProblem(probB, ctxB, worldB.Science.Substitutions, worldB.Science.Materials.Materials, worldB.Science.Materials.Processes);

            Assert.That(candA.Count, Is.EqualTo(candB.Count));
            for (int i = 0; i < candA.Count; i++)
            {
                Assert.That(candA[i].KeyStruct, Is.EqualTo(candB[i].KeyStruct));
                Assert.That(candA[i].DeduplicationKey, Is.EqualTo(candB[i].DeduplicationKey));
            }
        }

        #endregion

        #region 4. Physical Feasibility

        [Test]
        public void Test11_TemperatureInsufficient_IsMarkedInfeasible()
        {
            var (world, prob, engine) = CreateTestHarness();
            // Max achievable temp is only 800°C, but bronze smelting requires 1085°C (deficit > 200°C)
            var ctx = CreateDefaultContext(prob, maxTempC: 800f);

            var candidates = engine.GenerateCandidatesForProblem(
                prob,
                ctx,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes);

            Assert.That(candidates.Count, Is.GreaterThan(0));
            var cand = candidates[0];
            Assert.That(cand.Feasibility.Status, Is.EqualTo(FeasibilityStatus.Infeasible));
            Assert.That((cand.Feasibility.Diagnostics & FeasibilityDiagnosticReason.TemperatureInsufficient), Is.Not.EqualTo(FeasibilityDiagnosticReason.None));
        }

        [Test]
        public void Test12_MissingMaterial_IsDiagnosed()
        {
            var (world, prob, engine) = CreateTestHarness();
            // Context has no arsenic ore in available materials or local stock
            var ctx = CreateDefaultContext(
                prob,
                availableMaterials: new uint[] { StandardHistoricalMaterials.RefinedCopperId },
                localMaterialStock: new Dictionary<uint, float> { [StandardHistoricalMaterials.RefinedCopperId] = 200f });

            var cand = new CapabilityCandidate(
                candidateId: 1,
                problemId: prob.ProblemId,
                title: "Test Ingot",
                type: CandidateType.MaterialSubstitution,
                keyStruct: new CandidateDeduplicationKey(prob.ProblemId, (byte)CandidateType.MaterialSubstitution, 101, 0, StandardHistoricalMaterials.RefinedCopperId, StandardHistoricalMaterials.ArsenicMineralOreId, StandardHistoricalMaterials.RefinedCopperId, 0),
                inputs: new[] { new CandidateInput(StandardHistoricalMaterials.ArsenicMineralOreId, 10f) },
                outputs: new[] { new CandidateOutput(StandardHistoricalMaterials.ClassicBronzeId, 10f) },
                process: new CandidateProcess(0, "Proc", 1000f, 4f, FuelType.Charcoal, 10f, AtmosphereType.VariableDraft, true),
                prerequisites: new CandidatePrerequisites(new[] { StandardHistoricalMaterials.ArsenicMineralOreId }, requiredKnowledgeIds: new[] { 1u }),
                provenance: new CandidateProvenance(prob.ProblemId, 101, "Rule", "Rationale", 0, new HistoricalDate(-1400, 1, 1), sourceKnowledgeIds: new[] { 1u }),
                feasibility: default,
                expectedBenefit: 0.8f,
                risk: 0.2f,
                estimatedCostDeben: 10f,
                generationDate: new HistoricalDate(-1400, 1, 1));

            var result = engine.FeasibilityEngine.EvaluateFeasibility(cand, ctx);

            Assert.That((result.Diagnostics & FeasibilityDiagnosticReason.MissingMaterial), Is.Not.EqualTo(FeasibilityDiagnosticReason.None));
            Assert.That(result.IsConditionallyFeasible, Is.True);
        }

        [Test]
        public void Test13_MissingEquipment_IsDiagnosed()
        {
            var (world, prob, engine) = CreateTestHarness();
            // Context has no bellows
            var ctx = CreateDefaultContext(prob, equipmentTags: new string[] { "furnace" });

            var cand = new CapabilityCandidate(
                candidateId: 1,
                problemId: prob.ProblemId,
                title: "Draft Process",
                type: CandidateType.ProcessModification,
                keyStruct: default,
                inputs: new[] { new CandidateInput(StandardHistoricalMaterials.RefinedCopperId, 10f) },
                outputs: new[] { new CandidateOutput(StandardHistoricalMaterials.ClassicBronzeId, 10f) },
                process: new CandidateProcess(0, "Proc", 1000f, 4f, FuelType.Charcoal, 10f, AtmosphereType.VariableDraft, true, new[] { "bellows" }, SkillTier.TierII_Journeyman),
                prerequisites: new CandidatePrerequisites(requiredEquipmentTags: new[] { "bellows" }),
                provenance: new CandidateProvenance(prob.ProblemId, 102, "Rule", "Rationale", 0, new HistoricalDate(-1400, 1, 1)),
                feasibility: default,
                expectedBenefit: 0.8f,
                risk: 0.2f,
                estimatedCostDeben: 10f,
                generationDate: new HistoricalDate(-1400, 1, 1));

            var result = engine.FeasibilityEngine.EvaluateFeasibility(cand, ctx);

            Assert.That((result.Diagnostics & FeasibilityDiagnosticReason.MissingEquipment), Is.Not.EqualTo(FeasibilityDiagnosticReason.None));
            Assert.That(result.Status, Is.EqualTo(FeasibilityStatus.ConditionallyFeasible));
        }

        [Test]
        public void Test14_UnknownProperty_RemainsUnknown()
        {
            var (world, prob, engine) = CreateTestHarness();
            var ctx = CreateDefaultContext(prob);

            // Candidate with unobserved properties
            var cand = new CapabilityCandidate(
                candidateId: 1,
                problemId: prob.ProblemId,
                title: "Novel Alloy Hypothesis",
                type: CandidateType.MaterialSubstitution,
                keyStruct: new CandidateDeduplicationKey(prob.ProblemId, (byte)CandidateType.MaterialSubstitution, 101, 0, 999, 0, 999, 0),
                inputs: new[] { new CandidateInput(StandardHistoricalMaterials.RefinedCopperId, 10f) },
                outputs: new[] { new CandidateOutput(StandardHistoricalMaterials.ClassicBronzeId, 10f) },
                process: new CandidateProcess(0, "Proc", 1000f, 4f, FuelType.Charcoal, 10f, AtmosphereType.VariableDraft, true),
                prerequisites: new CandidatePrerequisites(),
                provenance: new CandidateProvenance(prob.ProblemId, 101, "Rule", "Rationale", 0, new HistoricalDate(-1400, 1, 1)),
                feasibility: default,
                expectedBenefit: 0.7f,
                risk: 0.3f,
                estimatedCostDeben: 10f,
                generationDate: new HistoricalDate(-1400, 1, 1));

            var result = engine.FeasibilityEngine.EvaluateFeasibility(cand, ctx);

            // Crucial Invariant: Unknown != Infeasible
            Assert.That(result.Status, Is.EqualTo(FeasibilityStatus.Unknown));
            Assert.That(result.FeasibilityScore, Is.GreaterThan(0.20f));
            Assert.That((result.Diagnostics & FeasibilityDiagnosticReason.UnknownMaterialProperty), Is.Not.EqualTo(FeasibilityDiagnosticReason.None));
        }

        [Test]
        public void Test15_ConditionallyFeasible_RemainsDistinguishable()
        {
            var (world, prob, engine) = CreateTestHarness();
            // Temperature requirement is 1180°C, and max is 1150°C (deficit is only 30°C, within 100°C over-firing limit)
            var ctx = CreateDefaultContext(prob, maxTempC: 1150f);

            var cand = new CapabilityCandidate(
                candidateId: 1,
                problemId: prob.ProblemId,
                title: "High-Draft Smelt",
                type: CandidateType.ThermalProcessModification,
                keyStruct: default,
                inputs: new[] { new CandidateInput(StandardHistoricalMaterials.RefinedCopperId, 10f) },
                outputs: new[] { new CandidateOutput(StandardHistoricalMaterials.ClassicBronzeId, 10f) },
                process: new CandidateProcess(0, "Proc", 1180f, 4f, FuelType.Charcoal, 10f, AtmosphereType.VariableDraft, true),
                prerequisites: new CandidatePrerequisites(),
                provenance: new CandidateProvenance(prob.ProblemId, 102, "Rule", "Rationale", 0, new HistoricalDate(-1400, 1, 1)),
                feasibility: default,
                expectedBenefit: 0.8f,
                risk: 0.2f,
                estimatedCostDeben: 10f,
                generationDate: new HistoricalDate(-1400, 1, 1));

            var result = engine.FeasibilityEngine.EvaluateFeasibility(cand, ctx);

            Assert.That(result.Status, Is.EqualTo(FeasibilityStatus.ConditionallyFeasible));
            Assert.That(result.FeasibilityScore, Is.InRange(0.60f, 0.85f));
        }

        #endregion

        #region 5. Ranking & Prioritization

        [Test]
        public void Test16_RelevantCandidatesRankHigher()
        {
            var (world, prob, engine) = CreateTestHarness();
            var ctx = CreateDefaultContext(prob);

            var candA = new CapabilityCandidate(1, prob.ProblemId, "High Benefit", CandidateType.MaterialSubstitution, default, null, null, null, null, null, new PhysicalFeasibilityResult(FeasibilityStatus.Feasible, 0, 0.9f), expectedBenefit: 0.90f, risk: 0.10f, 10f, new HistoricalDate(-1400, 1, 1));
            var candB = new CapabilityCandidate(2, prob.ProblemId, "Low Benefit", CandidateType.MaterialSubstitution, default, null, null, null, null, null, new PhysicalFeasibilityResult(FeasibilityStatus.Feasible, 0, 0.9f), expectedBenefit: 0.30f, risk: 0.50f, 10f, new HistoricalDate(-1400, 1, 1));

            Assert.That(candA.RankScore, Is.GreaterThan(candB.RankScore));
            int cmp = CandidatePriorityComparer.Instance.Compare(candA, candB);
            Assert.That(cmp, Is.LessThan(0)); // candA before candB
        }

        [Test]
        public void Test17_MoreFeasibleCandidatesRankHigher()
        {
            var (world, prob, engine) = CreateTestHarness();

            var candFeasible = new CapabilityCandidate(1, prob.ProblemId, "Feasible", CandidateType.MaterialSubstitution, default, null, null, null, null, null, new PhysicalFeasibilityResult(FeasibilityStatus.Feasible, 0, 0.9f), expectedBenefit: 0.70f, risk: 0.20f, 10f, new HistoricalDate(-1400, 1, 1));
            var candInfeasible = new CapabilityCandidate(2, prob.ProblemId, "Infeasible", CandidateType.MaterialSubstitution, default, null, null, null, null, null, new PhysicalFeasibilityResult(FeasibilityStatus.Infeasible, FeasibilityDiagnosticReason.ThermodynamicViolation, 0.1f), expectedBenefit: 0.95f, risk: 0.10f, 10f, new HistoricalDate(-1400, 1, 1));

            Assert.That(candFeasible.RankScore, Is.GreaterThan(candInfeasible.RankScore));
            int cmp = CandidatePriorityComparer.Instance.Compare(candFeasible, candInfeasible);
            Assert.That(cmp, Is.LessThan(0));
        }

        [Test]
        public void Test18_DeterministicTieBreakingWorks()
        {
            var (world, prob, engine) = CreateTestHarness();

            var candA = new CapabilityCandidate(10, prob.ProblemId, "Cand A", CandidateType.MaterialSubstitution, default, null, null, null, null, new CandidateProvenance(prob.ProblemId, 101, "R", "R", 0, new HistoricalDate(-1400, 1, 1)), new PhysicalFeasibilityResult(FeasibilityStatus.Feasible, 0, 0.9f), expectedBenefit: 0.70f, risk: 0.20f, 10f, new HistoricalDate(-1400, 1, 1));
            var candB = new CapabilityCandidate(20, prob.ProblemId, "Cand B", CandidateType.MaterialSubstitution, default, null, null, null, null, new CandidateProvenance(prob.ProblemId, 101, "R", "R", 0, new HistoricalDate(-1400, 1, 1)), new PhysicalFeasibilityResult(FeasibilityStatus.Feasible, 0, 0.9f), expectedBenefit: 0.70f, risk: 0.20f, 10f, new HistoricalDate(-1400, 1, 1));

            Assert.That(candA.RankScore, Is.EqualTo(candB.RankScore));
            int cmp = CandidatePriorityComparer.Instance.Compare(candA, candB);
            Assert.That(cmp, Is.LessThan(0)); // candA (ID 10) wins over candB (ID 20)
        }

        #endregion

        #region 6. Authoritative Boundary & Non-Mutation

        [Test]
        public void Test19_MaterialSynthesisEngineRemainsAuthoritative()
        {
            var (world, prob, engine) = CreateTestHarness();
            var ctx = CreateDefaultContext(prob);

            int batchCountBefore = world.MaterialBatches.Count;

            var candidates = engine.GenerateCandidatesForProblem(
                prob,
                ctx,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes);

            // Candidate generation must NOT create physical material batches or execute transformations
            Assert.That(world.MaterialBatches.Count, Is.EqualTo(batchCountBefore));
        }

        [Test]
        public void Test20_CraftEngineRemainsAuthoritative()
        {
            var (world, prob, engine) = CreateTestHarness();
            var ctx = CreateDefaultContext(prob);

            int workshopCountBefore = world.Workshops.Count;

            var candidates = engine.GenerateCandidatesForProblem(
                prob,
                ctx,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes);

            // CraftEngine workshop counts and equipment must remain untouched
            Assert.That(world.Workshops.Count, Is.EqualTo(workshopCountBefore));
        }

        [Test]
        public void Test21_CandidateGenerationDoesNotMutateSimulationEconomy()
        {
            var (world, prob, engine) = CreateTestHarness();
            var ctx = CreateDefaultContext(prob);

            var market = world.GetMarket(1);
            market.TryGetRecord(CommodityType.TinOre, out var tinRecordBefore);
            float stockBefore = tinRecordBefore.CurrentStock;
            float priceBefore = tinRecordBefore.LastSpotPrice;

            var candidates = engine.GenerateCandidatesForProblem(
                prob,
                ctx,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes);

            market.TryGetRecord(CommodityType.TinOre, out var tinRecordAfter);
            Assert.That(tinRecordAfter.CurrentStock, Is.EqualTo(stockBefore));
            Assert.That(tinRecordAfter.LastSpotPrice, Is.EqualTo(priceBefore));
        }

        #endregion

        #region 7. Determinism & Multi-Stream PRNG Isolation

        [Test]
        public void Test22_SameStateProducesSameCandidates()
        {
            var (worldA, probA, engineA) = CreateTestHarness(seed: 55555UL);
            var (worldB, probB, engineB) = CreateTestHarness(seed: 55555UL);

            var ctxA = CreateDefaultContext(probA);
            var ctxB = CreateDefaultContext(probB);

            var candA = engineA.GenerateCandidatesForProblem(probA, ctxA, worldA.Science.Substitutions, worldA.Science.Materials.Materials, worldA.Science.Materials.Processes);
            var candB = engineB.GenerateCandidatesForProblem(probB, ctxB, worldB.Science.Substitutions, worldB.Science.Materials.Materials, worldB.Science.Materials.Processes);

            Assert.That(candA.Count, Is.EqualTo(candB.Count));
            for (int i = 0; i < candA.Count; i++)
            {
                Assert.That(candA[i].RankScore, Is.EqualTo(candB[i].RankScore));
                Assert.That(candA[i].Title, Is.EqualTo(candB[i].Title));
            }
        }

        [Test]
        public void Test23_SameSeedProducesSameCandidates()
        {
            var (worldA, probA, engineA) = CreateTestHarness(seed: 99999UL);
            var (worldB, probB, engineB) = CreateTestHarness(seed: 99999UL);

            var ctxA = CreateDefaultContext(probA);
            var ctxB = CreateDefaultContext(probB);

            var candA = engineA.GenerateCandidatesForProblem(probA, ctxA, worldA.Science.Substitutions, worldA.Science.Materials.Materials, worldA.Science.Materials.Processes);
            var candB = engineB.GenerateCandidatesForProblem(probB, ctxB, worldB.Science.Substitutions, worldB.Science.Materials.Materials, worldB.Science.Materials.Processes);

            Assert.That(candA.Count, Is.EqualTo(candB.Count));
            for (int i = 0; i < candA.Count; i++)
            {
                Assert.That(candA[i].CandidateId, Is.EqualTo(candB[i].CandidateId));
            }
        }

        [Test]
        public void Test24_Determinism_PRNGStream11_ScienceDiscoveryIsolation()
        {
            var providerA = new RandomStreamProvider(123456789UL);
            var providerB = new RandomStreamProvider(123456789UL);

            // Stream 11 is ScienceDiscovery
            var discoveryStream = providerA.ScienceDiscovery;
            for (int i = 0; i < 50; i++)
            {
                discoveryStream.NextFloat();
            }

            // Stream 2 (Climate) and Stream 3 (Economy) in providerA must be completely untouched
            for (int i = 0; i < 20; i++)
            {
                Assert.That(providerA.Climate.NextFloat(), Is.EqualTo(providerB.Climate.NextFloat()), "Stream 11 polluted Climate Stream!");
                Assert.That(providerA.Economy.NextFloat(), Is.EqualTo(providerB.Economy.NextFloat()), "Stream 11 polluted Economy Stream!");
            }
        }

        #endregion

        #region 8. Save / Load & Midpoint Continuation

        [Test]
        public void Test25_SaveLoad_CandidateRoundtripPreservedBitForBit()
        {
            var (world, prob, engine) = CreateTestHarness();
            var ctx = CreateDefaultContext(prob);

            var candidates = engine.GenerateCandidatesForProblem(
                prob,
                ctx,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes);

            prob.SetCandidates(candidates);

            // Export to DTO
            var saveData = SaveLoadCoordinator.Save(world);
            Assert.That(saveData.ScienceData.Problems[0].Candidates, Is.Not.Null);
            Assert.That(saveData.ScienceData.Problems[0].Candidates.Length, Is.EqualTo(candidates.Count));

            // Restore into fresh world
            var freshWorld = new SimulationWorld(77777UL, new HistoricalDate(-1400, 1, 1));
            SaveLoadCoordinator.Restore(freshWorld, saveData);

            Assert.That(freshWorld.Problems.Count, Is.EqualTo(1));
            var restoredProb = freshWorld.Problems.AllProblems[0];
            Assert.That(restoredProb.Candidates.Count, Is.EqualTo(candidates.Count));

            for (int i = 0; i < candidates.Count; i++)
            {
                var orig = candidates[i];
                var rest = restoredProb.Candidates[i];

                Assert.That(rest.CandidateId, Is.EqualTo(orig.CandidateId));
                Assert.That(rest.Title, Is.EqualTo(orig.Title));
                Assert.That(rest.RankScore, Is.EqualTo(orig.RankScore));
                Assert.That(rest.Feasibility.Status, Is.EqualTo(orig.Feasibility.Status));
                Assert.That(rest.Feasibility.FeasibilityScore, Is.EqualTo(orig.Feasibility.FeasibilityScore));
            }
        }

        [Test]
        public void Test26_SaveLoad_MidpointContinuationProducesIdenticalCandidates()
        {
            ulong testSeed = 88888UL;

            // Continuous World A
            var (worldA, probA, engineA) = CreateTestHarness(testSeed);
            var ctxA = CreateDefaultContext(probA);
            var candA = engineA.GenerateCandidatesForProblem(probA, ctxA, worldA.Science.Substitutions, worldA.Science.Materials.Materials, worldA.Science.Materials.Processes);
            probA.SetCandidates(candA);

            // Save midpoint
            var saveData = SaveLoadCoordinator.Save(worldA);

            // Restored World B
            var worldB = new SimulationWorld(testSeed, new HistoricalDate(-1400, 1, 1));
            SaveLoadCoordinator.Restore(worldB, saveData);

            var probB = worldB.Problems.AllProblems[0];
            Assert.That(probB.Candidates.Count, Is.EqualTo(candA.Count));

            for (int i = 0; i < candA.Count; i++)
            {
                Assert.That(probB.Candidates[i].CandidateId, Is.EqualTo(candA[i].CandidateId));
                Assert.That(probB.Candidates[i].RankScore, Is.EqualTo(candA[i].RankScore));
            }
        }

        #endregion

        #region 9. Performance & Long-Run Stability

        [Test]
        public void Test27_Performance_ZeroManagedHeapAllocations_DuringWeeklySteps()
        {
            var world = new SimulationWorld(99999UL, new HistoricalDate(-1400, 1, 1));
            var market = new MarketState(1, 10, 1, "Thebes Market", 0.05f, 0.10f, 1000f);
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CopperOre,
                CurrentStock = 100f,
                DailyDemand = 10f,
                DailySupply = 10f,
                BaselinePrice = 10f,
                LastSpotPrice = 10f,
                ElasticityExponent = 1.0f
            });
            world.AddMarket(market);

            // Warm up
            world.StepDays(14);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long beforeBytes = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(7);
            long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - beforeBytes;

            Assert.That(allocatedBytes, Is.EqualTo(0), $"Steady-state weekly simulation step must allocate 0 bytes, but allocated {allocatedBytes} bytes.");
        }

        [Test]
        public void Test28_Performance_BoundedExecutionTime()
        {
            var (world, prob, engine) = CreateTestHarness();
            var ctx = CreateDefaultContext(prob);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 50; i++)
            {
                engine.GenerateCandidatesForProblem(
                    prob,
                    ctx,
                    world.Science.Substitutions,
                    world.Science.Materials.Materials,
                    world.Science.Materials.Processes);
            }
            sw.Stop();

            double msPerRun = sw.Elapsed.TotalMilliseconds / 50.0;
            Assert.That(msPerRun, Is.LessThan(0.50), $"Candidate generation must execute in <0.5 ms per problem, took {msPerRun:F3} ms.");
        }

        [Test]
        public void Test29_LongRun_100YearSimulationStability()
        {
            var world = BronzeAgeNileScenario.CreateDefault(55555UL);
            var sw = System.Diagnostics.Stopwatch.StartNew();

            for (int day = 0; day < 36000; day++)
            {
                world.StepDays(1);
            }
            sw.Stop();

            Console.WriteLine($"\n[100-YEAR CANDIDATE RUN COMPLETE] 36,000 days in {sw.ElapsedMilliseconds} ms ({(36000.0 / (sw.ElapsedMilliseconds / 1000.0)):F0} ticks/sec).\n");

            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1250 + 100));
            Assert.That(world.Problems, Is.Not.Null);
        }

        [Test]
        public void Test30_LongRun_200YearDeepContinuity()
        {
            var world = BronzeAgeNileScenario.CreateDefault(777123UL);
            var sw = System.Diagnostics.Stopwatch.StartNew();

            for (int day = 0; day < 72000; day++)
            {
                world.StepDays(1);
            }
            sw.Stop();

            Console.WriteLine($"\n[200-YEAR CANDIDATE RUN COMPLETE] 72,000 days in {sw.ElapsedMilliseconds} ms ({(72000.0 / (sw.ElapsedMilliseconds / 1000.0)):F0} ticks/sec).\n");

            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1250 + 200));
        }

        #endregion

        #region 10. Grounded Scenarios (Section 44)

        [Test]
        public void Scenario_Example1_TinScarcity_GeneratesArsenicSubstitutionCandidate()
        {
            var (world, prob, engine) = CreateTestHarness();
            var ctx = CreateDefaultContext(prob);

            var candidates = engine.GenerateCandidatesForProblem(
                prob,
                ctx,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes);

            Assert.That(candidates.Count, Is.GreaterThan(0));
            var bestCand = candidates[0];
            Assert.That(bestCand.Type, Is.EqualTo(CandidateType.MaterialSubstitution));
            Assert.That(bestCand.Inputs[0].MaterialId, Is.EqualTo(StandardHistoricalMaterials.ArsenicMineralOreId));

            // Must NOT automatically create validated technology
            Assert.That(world.Prototypes.Count, Is.EqualTo(0));
            Assert.That(world.Validations.Count, Is.EqualTo(0));
        }

        [Test]
        public void Scenario_Example2_FuelCrisis_GeneratesThermalInsulationCandidate()
        {
            var (world, _, engine) = CreateTestHarness();

            var fuelProb = new ResearchProblem(
                problemId: 102,
                deduplicationKey: "Cat_1_Dom_Energy_Sett_10",
                title: "Acute Smelting Fuel Depletion",
                category: ProblemCategory.ResourceScarcity,
                domains: ProblemDomain.Energy | ProblemDomain.Materials,
                context: new ProblemContext(originSettlementId: 10, kingdomId: 1, territoryId: 1, targetCommodityId: (uint)CommodityType.CedarTimber, targetEntityId: 0),
                evidence: new ProblemEvidence(observedStock: 5f, observedDemand: 50f, observedPrice: 40f, baselinePrice: 15f),
                ownership: new ProblemOwnership(ProblemOwnershipScope.Settlement, 10, 1, 1000),
                detectedDate: new HistoricalDate(-1400, 1, 1));

            var ctx = CreateDefaultContext(fuelProb);

            var candidates = engine.GenerateCandidatesForProblem(
                fuelProb,
                ctx,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes);

            Assert.That(candidates.Count, Is.GreaterThan(0));
            bool hasThermalMod = false;
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].Type == CandidateType.ThermalProcessModification)
                {
                    hasThermalMod = true;
                    Assert.That(candidates[i].Process.ProposedFuelMassKg, Is.LessThan(45f)); // Refractory fuel savings
                    break;
                }
            }
            Assert.That(hasThermalMod, Is.True);
        }

        [Test]
        public void Scenario_Example3_AgriculturalStress_GeneratesSalinityMitigation()
        {
            var (world, _, engine) = CreateTestHarness();

            var agriProb = new ResearchProblem(
                problemId: 103,
                deduplicationKey: "Cat_Agri_Sett_10",
                title: "Delta Soil Salinization Crop Failure",
                category: ProblemCategory.AgriculturalConstraint,
                domains: ProblemDomain.Agronomy,
                context: new ProblemContext(originSettlementId: 10, kingdomId: 1, territoryId: 1, targetCommodityId: (uint)CommodityType.GrainBarley, targetEntityId: 0),
                evidence: new ProblemEvidence(observedYield: 15f, expectedYield: 40f, observedFailureRate: 0.35f),
                ownership: new ProblemOwnership(ProblemOwnershipScope.Settlement, 10, 1, 2000),
                detectedDate: new HistoricalDate(-1400, 1, 1));

            var ctx = CreateDefaultContext(agriProb);

            var candidates = engine.GenerateCandidatesForProblem(
                agriProb,
                ctx,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes);

            Assert.That(candidates.Count, Is.GreaterThan(0));
            Assert.That(candidates[0].Type, Is.EqualTo(CandidateType.AgriculturalTechnique));
        }

        #endregion
    }
}
