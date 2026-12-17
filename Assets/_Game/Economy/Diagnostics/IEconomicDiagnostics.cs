using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Projects;

namespace Game.Economy.Diagnostics
{
    /// <summary>
    /// Diagnostic explanation record for why an agricultural parcel produced a specific yield.
    /// Eliminates unexplainable magic numbers.
    /// </summary>
    public readonly struct AgriculturalAudit
    {
        public readonly uint ParcelId;
        public readonly ushort CropId;
        public readonly float BasePotentialKg;
        public readonly float DroughtStressLossKg;
        public readonly float SalinityDamageKg;
        public readonly float LaborDeficitLossKg;
        public readonly float PestAndDiseaseLossKg;
        public readonly float FinalHarvestedKg;

        public AgriculturalAudit(
            uint parcelId,
            ushort cropId,
            float basePotential,
            float droughtLoss,
            float salinityLoss,
            float laborLoss,
            float pestLoss,
            float finalHarvested)
        {
            ParcelId = parcelId;
            CropId = cropId;
            BasePotentialKg = basePotential;
            DroughtStressLossKg = droughtLoss;
            SalinityDamageKg = salinityLoss;
            LaborDeficitLossKg = laborLoss;
            PestAndDiseaseLossKg = pestLoss;
            FinalHarvestedKg = finalHarvested;
        }
    }

    /// <summary>
    /// Diagnostic explanation record for why a commodity has a specific price at a market.
    /// </summary>
    public readonly struct MarketPriceAudit
    {
        public readonly uint MarketId;
        public readonly CommodityType Commodity;
        public readonly float BaselinePrice;
        public readonly float DailySupply;
        public readonly float StandingInventory;
        public readonly float DailyDemand;
        public readonly float ScarcityMultiplier;
        public readonly float TaxSurcharge;
        public readonly float RiskSurcharge;
        public readonly float FinalSpotPrice;

        public MarketPriceAudit(
            uint marketId,
            CommodityType commodity,
            float basePrice,
            float supply,
            float inventory,
            float demand,
            float scarcityMult,
            float taxSurcharge,
            float riskSurcharge,
            float finalPrice)
        {
            MarketId = marketId;
            Commodity = commodity;
            BaselinePrice = basePrice;
            DailySupply = supply;
            StandingInventory = inventory;
            DailyDemand = demand;
            ScarcityMultiplier = scarcityMult;
            TaxSurcharge = taxSurcharge;
            RiskSurcharge = riskSurcharge;
            FinalSpotPrice = finalPrice;
        }
    }

    /// <summary>
    /// Diagnostic explanation record for why a project is delayed or on schedule.
    /// </summary>
    public readonly struct ProjectAudit
    {
        public readonly uint ProjectId;
        public readonly string ProjectName;
        public readonly ProjectLifecycleStage Stage;
        public readonly float CompletionProgressRatio;
        public readonly float PledgedCapitalRatio;
        public readonly float LaborMobilizationRatio;
        public readonly string PrimaryBottleneckReason;

        public ProjectAudit(
            uint projectId,
            string projectName,
            ProjectLifecycleStage stage,
            float completionRatio,
            float capitalRatio,
            float laborRatio,
            string bottleneckReason)
        {
            ProjectId = projectId;
            ProjectName = projectName;
            Stage = stage;
            CompletionProgressRatio = completionRatio;
            PledgedCapitalRatio = capitalRatio;
            LaborMobilizationRatio = laborRatio;
            PrimaryBottleneckReason = bottleneckReason;
        }
    }

    /// <summary>
    /// Central observability contract exposing causal diagnostics for Agriculture, Markets, Logistics, and Projects.
    /// </summary>
    public interface IEconomicDiagnostics
    {
        AgriculturalAudit AuditParcelYield(uint parcelId);
        MarketPriceAudit AuditMarketPrice(uint marketId, CommodityType commodity);
        LandedCostBreakdown AuditLandedCost(uint originMarketId, uint destinationMarketId, CommodityType commodity, float purchasePrice);
        ProjectAudit AuditProject(uint projectId);
    }
}
