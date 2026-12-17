using Game.Time;

namespace Game.Science.Problems
{
    /// <summary>
    /// Tracks the resolution state, method, date, and historical causal provenance of a ResearchProblem.
    /// Stage 2.1-C-A establishes this boundary; later stages (or economic/policy events) record resolution.
    /// </summary>
    public sealed class ProblemResolutionState
    {
        public bool IsResolved { get; set; }
        public ProblemResolutionType ResolutionType { get; set; }
        public uint ResolvingEntityId { get; set; } // TechnologyId, TradeTreatyId, PolicyId, etc.
        public HistoricalDate ResolvedDate { get; set; }
        public string ResolutionSummary { get; set; }

        public ProblemResolutionState()
        {
            IsResolved = false;
            ResolutionType = ProblemResolutionType.Unresolved;
            ResolvingEntityId = 0;
            ResolvedDate = default;
            ResolutionSummary = string.Empty;
        }

        public void MarkResolved(ProblemResolutionType resolutionType, uint resolvingEntityId, HistoricalDate resolvedDate, string summary)
        {
            IsResolved = true;
            ResolutionType = resolutionType;
            ResolvingEntityId = resolvingEntityId;
            ResolvedDate = resolvedDate;
            ResolutionSummary = summary ?? string.Empty;
        }

        public void Reset()
        {
            IsResolved = false;
            ResolutionType = ProblemResolutionType.Unresolved;
            ResolvingEntityId = 0;
            ResolutionSummary = string.Empty;
        }
    }
}
