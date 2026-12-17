using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Science.Candidates
{
    /// <summary>
    /// Autonomous capability candidate representing a proposed hypothesis, recipe modification,
    /// or material substitution designed to resolve an active ResearchProblem.
    /// Strictly non-teleological; does NOT represent validated technology, prototype, or production capability.
    /// Pure C# domain entity; serializable and deterministic.
    /// </summary>
    public sealed class CapabilityCandidate
    {
        public uint CandidateId { get; set; }
        public uint ProblemId { get; init; }
        public string Title { get; init; }
        public CandidateType Type { get; init; }
        public CandidateDeduplicationKey KeyStruct { get; init; }
        public string DeduplicationKey => $"Cand_P{ProblemId}_T{(byte)Type}_R{Provenance.GenerationRuleId}_Proc{Process.BaseProcessId}_In{KeyStruct.PrimaryInputMaterialId}_Out{KeyStruct.PrimaryOutputMaterialId}";

        public IReadOnlyList<CandidateInput> Inputs { get; init; }
        public IReadOnlyList<CandidateOutput> Outputs { get; init; }
        public CandidateProcess Process { get; init; }
        public CandidatePrerequisites Prerequisites { get; init; }
        public CandidateProvenance Provenance { get; init; }
        public PhysicalFeasibilityResult Feasibility { get; private set; }

        public float ExpectedBenefit { get; init; }
        public float Risk { get; init; }
        public float EstimatedCostDeben { get; init; }
        public float RankScore { get; private set; }
        public HistoricalDate GenerationDate { get; init; }

        public CapabilityCandidate(
            uint candidateId,
            uint problemId,
            string title,
            CandidateType type,
            CandidateDeduplicationKey keyStruct,
            IReadOnlyList<CandidateInput> inputs,
            IReadOnlyList<CandidateOutput> outputs,
            CandidateProcess process,
            CandidatePrerequisites prerequisites,
            CandidateProvenance provenance,
            PhysicalFeasibilityResult feasibility,
            float expectedBenefit,
            float risk,
            float estimatedCostDeben,
            HistoricalDate generationDate,
            float rankScore = 0f)
        {
            CandidateId = candidateId;
            ProblemId = problemId;
            Title = title ?? string.Empty;
            Type = type;
            KeyStruct = keyStruct;
            Inputs = inputs ?? Array.Empty<CandidateInput>();
            Outputs = outputs ?? Array.Empty<CandidateOutput>();
            Process = process ?? new CandidateProcess(0, "DefaultProcess", 0f, 1f, Materials.FuelType.Charcoal, 0f, Materials.AtmosphereType.VariableDraft, false);
            Prerequisites = prerequisites ?? new CandidatePrerequisites();
            Provenance = provenance ?? new CandidateProvenance(problemId, 0, "Default", "Default", 0, generationDate);
            Feasibility = feasibility;
            ExpectedBenefit = Math.Clamp(expectedBenefit, 0f, 1.0f);
            Risk = Math.Clamp(risk, 0f, 1.0f);
            EstimatedCostDeben = MathF.Max(0f, estimatedCostDeben);
            GenerationDate = generationDate;

            if (rankScore > 0f)
            {
                RankScore = rankScore;
            }
            else
            {
                RecalculateRankScore();
            }
        }

        public void UpdateFeasibility(PhysicalFeasibilityResult result)
        {
            Feasibility = result;
            RecalculateRankScore();
        }

        public void RecalculateRankScore(float problemPriorityWeight = 1.0f)
        {
            float feasibilityWeight = Feasibility.Status switch
            {
                FeasibilityStatus.Feasible => 1.0f,
                FeasibilityStatus.ConditionallyFeasible => 0.70f,
                FeasibilityStatus.Unknown => 0.50f,
                _ => 0.10f
            };

            RankScore = (ExpectedBenefit * 0.40f) +
                        (Feasibility.FeasibilityScore * feasibilityWeight * 0.35f) +
                        ((1.0f - Risk) * 0.15f) +
                        (Math.Clamp(problemPriorityWeight, 0.1f, 2.0f) * 0.10f);
        }
    }
}
