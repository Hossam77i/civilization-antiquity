using System;
using System.Collections.Generic;

namespace Game.Science.Candidates
{
    /// <summary>
    /// Strictly deterministic total ordering comparer for CapabilityCandidate entities.
    /// Orders by RankScore -> Feasibility -> Expected Benefit -> Risk -> RuleId -> CandidateId.
    /// Eliminates non-deterministic dictionary/hash set orderings and guarantees bit-for-bit replay.
    /// </summary>
    public sealed class CandidatePriorityComparer : IComparer<CapabilityCandidate>
    {
        public static readonly CandidatePriorityComparer Instance = new();

        public int Compare(CapabilityCandidate x, CapabilityCandidate y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x is null) return 1;
            if (y is null) return -1;

            // 1. RankScore (descending)
            int scoreCmp = y.RankScore.CompareTo(x.RankScore);
            if (scoreCmp != 0) return scoreCmp;

            // 2. Feasibility Status (descending: Feasible > ConditionallyFeasible > Unknown > Infeasible)
            int feasCmp = ((byte)y.Feasibility.Status).CompareTo((byte)x.Feasibility.Status);
            if (feasCmp != 0) return feasCmp;

            // 3. Expected Benefit (descending)
            int benCmp = y.ExpectedBenefit.CompareTo(x.ExpectedBenefit);
            if (benCmp != 0) return benCmp;

            // 4. Risk (ascending: lower risk first)
            int riskCmp = x.Risk.CompareTo(y.Risk);
            if (riskCmp != 0) return riskCmp;

            // 5. GenerationRuleId (ascending)
            int ruleCmp = x.Provenance.GenerationRuleId.CompareTo(y.Provenance.GenerationRuleId);
            if (ruleCmp != 0) return ruleCmp;

            // 6. CandidateId (ascending tie-breaker)
            return x.CandidateId.CompareTo(y.CandidateId);
        }
    }
}
