namespace Game.Science.Problems
{
    /// <summary>
    /// Explicit definition of what entity or population stratum owns / suffers from the ResearchProblem.
    /// Supports multi-scale ownership from individual artisans to kingdom-wide populations.
    /// </summary>
    public sealed class ProblemOwnership
    {
        public ProblemOwnershipScope Scope { get; init; }
        public uint PrimaryEntityId { get; init; }   // SettlementId, WorkshopId, InstitutionId, KingdomId
        public uint SecondaryEntityId { get; init; } // Optional secondary entity (e.g. EnterpriseId)
        public int AffectedPopulationEstimate { get; set; }

        public ProblemOwnership()
        {
            Scope = ProblemOwnershipScope.Settlement;
        }

        public ProblemOwnership(
            ProblemOwnershipScope scope,
            uint primaryEntityId,
            uint secondaryEntityId = 0,
            int affectedPopulationEstimate = 100)
        {
            Scope = scope;
            PrimaryEntityId = primaryEntityId;
            SecondaryEntityId = secondaryEntityId;
            AffectedPopulationEstimate = affectedPopulationEstimate;
        }
    }
}
