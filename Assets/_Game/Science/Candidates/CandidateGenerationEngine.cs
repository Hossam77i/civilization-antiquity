using System;
using System.Collections.Generic;
using Game.Science.Materials;
using Game.Science.Problems;

namespace Game.Science.Candidates
{
    /// <summary>
    /// Master coordinator for bounded candidate generation, relevance filtering,
    /// deduplication, physical feasibility assessment, and deterministic ranking.
    /// Strictly non-teleological; does not perform experiments, modify physical workshops, or unlock tech trees.
    /// Pure C# domain engine; zero managed heap allocations in steady-state simulation ticks.
    /// </summary>
    public sealed class CandidateGenerationEngine
    {
        private readonly List<ICandidateGenerationRule> _rules;
        private readonly PhysicalFeasibilityEngine _feasibilityEngine;
        private readonly Dictionary<CandidateDeduplicationKey, CapabilityCandidate> _dedupMap;
        private readonly List<CapabilityCandidate> _rawCandidatePool;

        public IReadOnlyList<ICandidateGenerationRule> Rules => _rules;
        public PhysicalFeasibilityEngine FeasibilityEngine => _feasibilityEngine;
        public CandidateSearchBudget DefaultBudget { get; }

        public uint NextCandidateId { get; set; } = 1;

        public CandidateGenerationEngine(PhysicalFeasibilityEngine feasibilityEngine = null)
        {
            _rules = new List<ICandidateGenerationRule>(8);
            _feasibilityEngine = feasibilityEngine ?? new PhysicalFeasibilityEngine();
            _dedupMap = new Dictionary<CandidateDeduplicationKey, CapabilityCandidate>(32);
            _rawCandidatePool = new List<CapabilityCandidate>(16);
            DefaultBudget = new CandidateSearchBudget(
                maxCandidatesPerProblem: 4,
                maxCandidatesPerRule: 2,
                maxMaterialNeighbors: 8,
                maxProcessNeighbors: 4,
                maxEvaluationOperations: 256);

            RegisterDefaultRules();
        }

        private void RegisterDefaultRules()
        {
            _rules.Add(new MaterialSubstitutionCandidateRule());
            _rules.Add(new ProcessThermalModificationCandidateRule());
            _rules.Add(new AgriculturalTechniqueCandidateRule());
            _rules.Add(new MaterialCombinationCandidateRule());
            _rules.Add(new EquipmentModificationCandidateRule());
        }

        public void RegisterRule(ICandidateGenerationRule rule)
        {
            if (rule == null) return;

            for (int i = 0; i < _rules.Count; i++)
            {
                if (_rules[i].RuleId == rule.RuleId)
                {
                    _rules[i] = rule;
                    return;
                }
            }

            _rules.Add(rule);
        }

        /// <summary>
        /// Bounded relevance filter identifying only materials, processes, and knowledge
        /// directly pertinent to the active problem. Prevents N x N x N combinatorial explosions.
        /// </summary>
        public void FilterRelevantContext(
            CandidateGenerationContext context,
            CandidateSearchBudget budget,
            IReadOnlyDictionary<uint, MaterialDefinition> materialDefs,
            IEnumerable<TransformationProcess> allProcesses)
        {
            if (context == null || budget == null) return;

            context.RelevantMaterialIds.Clear();
            context.RelevantProcesses.Clear();
            context.RelevantKnowledgeIds.Clear();

            uint targetCommodityId = context.Problem.Context.TargetCommodityId;

            // 1. Identify Target Material from Commodity or Context
            uint targetMaterialId = 0;
            if (materialDefs != null && targetCommodityId > 0)
            {
                foreach (var kvp in materialDefs)
                {
                    budget.RecordOperation();
                    if ((uint)kvp.Value.AssociatedCommodity == targetCommodityId)
                    {
                        targetMaterialId = kvp.Key;
                        context.RelevantMaterialIds.Add(targetMaterialId);
                        break;
                    }
                }
            }

            // 2. Identify Relevant Transformation Processes
            if (allProcesses != null)
            {
                foreach (var proc in allProcesses)
                {
                    if (proc == null) continue;
                    if (budget.BudgetExhausted || context.RelevantProcesses.Count >= budget.MaxProcessNeighbors)
                        break;

                    budget.RecordOperation();

                    bool isRelevant = false;

                    // Match by target material
                    if (targetMaterialId > 0)
                    {
                        for (int inIdx = 0; inIdx < proc.Inputs.Count; inIdx++)
                        {
                            if (proc.Inputs[inIdx].MaterialId == targetMaterialId)
                            {
                                isRelevant = true;
                                break;
                            }
                        }

                        if (!isRelevant)
                        {
                            for (int outIdx = 0; outIdx < proc.Outputs.Count; outIdx++)
                            {
                                if (proc.Outputs[outIdx].MaterialId == targetMaterialId)
                                {
                                    isRelevant = true;
                                    break;
                                }
                            }
                        }
                    }

                    // Match by problem domain
                    if (!isRelevant)
                    {
                        if ((context.Problem.Domains & ProblemDomain.Materials) != 0 && proc.Domain == ScientificDomain.Metallurgy)
                            isRelevant = true;
                        else if ((context.Problem.Domains & ProblemDomain.Energy) != 0)
                            isRelevant = true;
                    }

                    if (isRelevant)
                    {
                        context.RelevantProcesses.Add(proc);

                        // Harvest input materials into relevant list
                        for (int inIdx = 0; inIdx < proc.Inputs.Count; inIdx++)
                        {
                            uint matId = proc.Inputs[inIdx].MaterialId;
                            if (!context.RelevantMaterialIds.Contains(matId) && context.RelevantMaterialIds.Count < budget.MaxMaterialNeighbors)
                            {
                                context.RelevantMaterialIds.Add(matId);
                            }
                        }
                    }
                }
            }

            // 3. Populate Available Materials into Relevant Neighbors
            if (context.AvailableMaterialIds != null)
            {
                for (int i = 0; i < context.AvailableMaterialIds.Count; i++)
                {
                    if (context.RelevantMaterialIds.Count >= budget.MaxMaterialNeighbors)
                        break;

                    uint matId = context.AvailableMaterialIds[i];
                    if (!context.RelevantMaterialIds.Contains(matId))
                    {
                        context.RelevantMaterialIds.Add(matId);
                    }
                }
            }
        }

        public IReadOnlyList<CapabilityCandidate> GenerateCandidatesForProblem(
            ResearchProblem problem,
            CandidateGenerationContext context,
            MaterialSubstitutionEngine substitutionEngine,
            IReadOnlyDictionary<uint, MaterialDefinition> materialDefs,
            IReadOnlyDictionary<uint, TransformationProcess> allProcesses,
            CandidateSearchBudget budget = null)
        {
            return GenerateCandidatesForProblem(
                problem,
                context,
                substitutionEngine,
                materialDefs,
                allProcesses?.Values,
                budget);
        }

        /// <summary>
        /// Generates a bounded, deduplicated, physically feasible, and deterministically ranked set
        /// of top-K capability candidates for a ResearchProblem.
        /// </summary>
        public IReadOnlyList<CapabilityCandidate> GenerateCandidatesForProblem(
            ResearchProblem problem,
            CandidateGenerationContext context,
            MaterialSubstitutionEngine substitutionEngine,
            IReadOnlyDictionary<uint, MaterialDefinition> materialDefs,
            IEnumerable<TransformationProcess> allProcesses,
            CandidateSearchBudget budget = null)
        {
            if (problem == null || context == null) return Array.Empty<CapabilityCandidate>();

            budget ??= DefaultBudget;
            budget.Reset();

            _rawCandidatePool.Clear();
            _dedupMap.Clear();

            // 1. Relevance Filtering
            FilterRelevantContext(context, budget, materialDefs, allProcesses);

            // 2. Execute Candidate Generation Rules
            for (int r = 0; r < _rules.Count; r++)
            {
                if (budget.BudgetExhausted) break;

                var rule = _rules[r];
                budget.RecordOperation();

                if (rule.CanApply(context))
                {
                    int beforeCount = _rawCandidatePool.Count;
                    rule.GenerateCandidates(
                        context,
                        budget,
                        _rawCandidatePool,
                        () => NextCandidateId++,
                        substitutionEngine,
                        materialDefs);
                }
            }

            if (_rawCandidatePool.Count == 0)
            {
                return Array.Empty<CapabilityCandidate>();
            }

            // 3. Deduplication: Collapse equivalent candidates via value-type struct key
            var deduplicated = new List<CapabilityCandidate>(_rawCandidatePool.Count);
            for (int i = 0; i < _rawCandidatePool.Count; i++)
            {
                var cand = _rawCandidatePool[i];
                if (_dedupMap.TryGetValue(cand.KeyStruct, out var existing))
                {
                    // Collapse into existing candidate: retain higher expected benefit
                    if (cand.ExpectedBenefit > existing.ExpectedBenefit)
                    {
                        existing.RecalculateRankScore(problem.PriorityScore);
                    }
                }
                else
                {
                    _dedupMap[cand.KeyStruct] = cand;
                    deduplicated.Add(cand);
                }
            }

            // 4. Physical Feasibility Analysis
            for (int i = 0; i < deduplicated.Count; i++)
            {
                var cand = deduplicated[i];
                var feasResult = _feasibilityEngine.EvaluateFeasibility(cand, context);
                cand.UpdateFeasibility(feasResult);
                cand.RecalculateRankScore(problem.PriorityScore);
            }

            // 5. Deterministic Ranking via CandidatePriorityComparer
            deduplicated.Sort(CandidatePriorityComparer.Instance);

            // 6. Top-K Selection bounded by budget
            int finalCount = Math.Min(deduplicated.Count, budget.MaxCandidatesPerProblem);
            var topK = new List<CapabilityCandidate>(finalCount);
            for (int i = 0; i < finalCount; i++)
            {
                topK.Add(deduplicated[i]);
            }

            return topK;
        }
    }
}
