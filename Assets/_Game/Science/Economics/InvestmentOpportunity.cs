using System;
using Game.Time;

namespace Game.Science.Economics
{
    /// <summary>
    /// Explicit opportunity entity representing an enterprise's evaluation of adopting
    /// a validated technology and its associated production capability at a specific workshop.
    /// Tracks capital requirements, unit economics, risk assessment, and decision lifecycle.
    /// </summary>
    public sealed class InvestmentOpportunity
    {
        public uint OpportunityId { get; init; }
        public uint WorkshopId { get; init; }
        public uint TechnologyId { get; init; }
        public uint ProductionCapabilityId { get; init; }
        public uint ActorId { get; init; }

        public HistoricalDate CreationDate { get; init; }
        public UnitEconomicProfile UnitEconomics { get; private set; }
        public InvestmentRequirement CapitalRequirement { get; init; }
        public EconomicRiskAssessment Risk { get; init; }

        public InvestmentDecisionStatus Status { get; private set; }
        public string DecisionReason { get; private set; }
        public float CommittedCapitalDeben { get; private set; }

        public float ExpectedAnnualProfitDeben => UnitEconomics.ProjectedWeeklyNetCashFlow * 50f;
        public float ExpectedROI => UnitEconomics.AnnualizedROI;

        public InvestmentOpportunity(
            uint opportunityId,
            uint workshopId,
            uint technologyId,
            uint capabilityId,
            uint actorId,
            HistoricalDate creationDate,
            UnitEconomicProfile unitEconomics,
            InvestmentRequirement capitalRequirement,
            EconomicRiskAssessment risk,
            InvestmentDecisionStatus initialStatus = InvestmentDecisionStatus.Evaluating)
        {
            OpportunityId = opportunityId;
            WorkshopId = workshopId;
            TechnologyId = technologyId;
            ProductionCapabilityId = capabilityId;
            ActorId = actorId;
            CreationDate = creationDate;
            UnitEconomics = unitEconomics;
            CapitalRequirement = capitalRequirement;
            Risk = risk;
            Status = initialStatus;
            DecisionReason = string.Empty;
            CommittedCapitalDeben = 0f;
        }

        public void UpdateEconomics(UnitEconomicProfile updatedProfile)
        {
            UnitEconomics = updatedProfile;
        }

        public void Propose()
        {
            Status = InvestmentDecisionStatus.InvestmentProposed;
            DecisionReason = "Multi-criteria satisfied: favorable margins, adequate working capital, and acceptable risk.";
        }

        public void AcceptAndCommit(float committedAmount)
        {
            Status = InvestmentDecisionStatus.CapitalCommitted;
            CommittedCapitalDeben = committedAmount;
            DecisionReason = "Investment approved: hurdle rate, margins, and capital reserves satisfied.";
        }

        public void MarkOperational()
        {
            Status = InvestmentDecisionStatus.Operational;
            DecisionReason = "Capability transitioned to active commercial operation.";
        }

        public void Reject(string reason)
        {
            Status = InvestmentDecisionStatus.Rejected;
            DecisionReason = reason ?? "Rejected by enterprise decision criteria.";
        }

        public void Suspend(string reason)
        {
            Status = InvestmentDecisionStatus.Suspended;
            DecisionReason = reason ?? "Suspended due to adverse market conditions.";
        }

        public void Abandon(string reason)
        {
            Status = InvestmentDecisionStatus.Abandoned;
            DecisionReason = reason ?? "Investment abandoned.";
        }
    }
}
