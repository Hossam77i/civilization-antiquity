using System;
using Game.Presentation.Commands;
using Game.Simulation.Governance;
using Game.Time;

namespace Game.Presentation.Governance
{
    /// <summary>
    /// Represents an actionable governance decision available to the player/ruler.
    /// Bridges high-level statecraft options with underlying concrete simulation commands.
    /// </summary>
    public sealed record PlayerDecision
    {
        public string DecisionId { get; init; }
        public string Title { get; init; }
        public string Description { get; init; }
        public CommandCategory Category { get; init; }
        public float RequiredAuthority { get; init; }
        public float ImmediateCostDeben { get; init; }
        public float ImmediateCostGrain { get; init; }
        public uint TargetEntityId { get; init; }
        public GovernancePortfolioType RequiredPortfolio { get; init; }
        public uint? AssociatedSituationId { get; init; }
        public int EstimatedDaysToComplete { get; init; }
        public Func<uint, HistoricalDate, ISimulationCommand> CommandFactory { get; init; }
    }
}
