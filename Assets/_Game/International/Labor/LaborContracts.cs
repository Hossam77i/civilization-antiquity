using System;
using Game.Time;

namespace Game.International.Labor
{
    /// <summary>
    /// Listing offering available surplus workforce cohorts or specialists to foreign polities.
    /// </summary>
    public sealed class WorkforceOffer
    {
        public uint ListingId { get; init; }
        public uint OriginKingdomId { get; init; }
        public ProfessionCategory Profession { get; init; }
        public SkillTier MinimumSkillTier { get; init; }
        public uint HeadcountAvailable { get; init; }
        public float MonthlyWagePerPersonDeben { get; init; }
        public ushort MinContractMonths { get; init; }
        public ushort MaxContractMonths { get; init; }
        public HistoricalDate AvailableFromDate { get; init; }
        public WorkforceMarketStatus Status { get; set; }
    }

    /// <summary>
    /// Listing requesting urgent workforce cohorts or specialists from international markets.
    /// </summary>
    public sealed class WorkforceRequest
    {
        public uint RequestId { get; init; }
        public uint RequestingKingdomId { get; init; }
        public ProfessionCategory Profession { get; init; }
        public SkillTier RequiredSkillTier { get; init; }
        public uint HeadcountRequired { get; init; }
        public float MaxMonthlyWagePerPersonDeben { get; init; }
        public ushort ContractDurationMonths { get; init; }
        public HistoricalDate DeadlineDate { get; init; }
        public WorkforceMarketStatus Status { get; set; }
    }

    /// <summary>
    /// Binding bilateral employment contract for a specialist or master expert.
    /// </summary>
    public sealed class ExpertContract
    {
        public uint ContractId { get; init; }
        public uint ExpertPersonId { get; init; }
        public uint OriginKingdomId { get; init; }
        public uint EmployerKingdomId { get; init; }
        public ProfessionCategory Profession { get; init; }
        public SkillTier SkillTier { get; init; }
        public ExpertContractType ContractType { get; init; }
        public float MonthlySalaryDeben { get; init; }
        public ushort DurationMonths { get; init; }
        public ushort ElapsedMonths { get; set; }
        public HistoricalDate StartDate { get; init; }
        public HistoricalDate ExpirationDate { get; init; }
        public ushort RequiredApprenticeTrainees { get; init; }
        public ushort TrainedApprenticesCount { get; set; }
        public float PenaltyEscrowDeposit { get; init; }
        public bool IsActive { get; set; }

        public bool IsExpired => ElapsedMonths >= DurationMonths;
    }

    /// <summary>
    /// Detailed breakdown of the human capital opportunity cost evaluation.
    /// </summary>
    public readonly struct OpportunityCostBreakdown
    {
        public readonly float ForeignSalaryRevenue;
        public readonly float DiplomaticPrestigeValue;
        public readonly float DomesticProjectDelayCost;
        public readonly float ReplacementTrainingCost;
        public readonly float NetBenefit;
        public readonly bool IsExportRecommended;

        public OpportunityCostBreakdown(
            float foreignSalary,
            float diplomaticValue,
            float domesticDelayCost,
            float replacementCost)
        {
            ForeignSalaryRevenue = foreignSalary;
            DiplomaticPrestigeValue = diplomaticValue;
            DomesticProjectDelayCost = domesticDelayCost;
            ReplacementTrainingCost = replacementCost;
            NetBenefit = (foreignSalary + diplomaticValue) - (domesticDelayCost + replacementCost);
            IsExportRecommended = NetBenefit > 0f;
        }
    }

    /// <summary>
    /// Mandatory human capital opportunity cost auditor.
    /// Prevents rulers from irrationally exporting vital specialists for quick foreign coin
    /// when the resulting delay on domestic infrastructure inflicts catastrophic losses.
    /// </summary>
    public static class OpportunityCostCalculator
    {
        public static OpportunityCostBreakdown Evaluate(
            float totalForeignSalaryOfferDeben,
            float diplomaticLeverageValueDeben,
            float domesticProjectMonthlyYieldValueDeben,
            ushort projectDelayMonths,
            float replacementTrainingCostDeben)
        {
            float totalDelayCost = domesticProjectMonthlyYieldValueDeben * projectDelayMonths;
            return new OpportunityCostBreakdown(
                totalForeignSalaryOfferDeben,
                diplomaticLeverageValueDeben,
                totalDelayCost,
                replacementTrainingCostDeben);
        }
    }
}
