using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Science.Candidates
{
    /// <summary>
    /// Complete causal lineage and provenance tracking for a CapabilityCandidate.
    /// Connects the candidate back to the originating ResearchProblem, generation rule,
    /// available materials, and Chronicle events without creating duplicate provenance graphs.
    /// </summary>
    public sealed class CandidateProvenance
    {
        public uint ProblemId { get; init; }
        public uint GenerationRuleId { get; init; }
        public string RuleName { get; init; }
        public string Rationale { get; init; }
        public uint ParentRecordId { get; init; }
        public HistoricalDate GenerationDate { get; init; }
        public IReadOnlyList<uint> SourceKnowledgeIds { get; init; }
        public IReadOnlyList<uint> AvailableMaterialIds { get; init; }

        public CandidateProvenance(
            uint problemId,
            uint generationRuleId,
            string ruleName,
            string rationale,
            uint parentRecordId,
            HistoricalDate generationDate,
            IReadOnlyList<uint> sourceKnowledgeIds = null,
            IReadOnlyList<uint> availableMaterialIds = null)
        {
            ProblemId = problemId;
            GenerationRuleId = generationRuleId;
            RuleName = ruleName ?? "GenericRule";
            Rationale = rationale ?? string.Empty;
            ParentRecordId = parentRecordId;
            GenerationDate = generationDate;
            SourceKnowledgeIds = sourceKnowledgeIds ?? Array.Empty<uint>();
            AvailableMaterialIds = availableMaterialIds ?? Array.Empty<uint>();
        }
    }
}
