using System;

namespace Game.Economy.Commerce
{
    /// <summary>
    /// Detailed diagnostic breakdown of a Landed Cost evaluation.
    /// Provides 100% explainability for merchant trade decisions.
    /// </summary>
    public readonly struct LandedCostBreakdown
    {
        public readonly float PurchasePrice;
        public readonly float TransportCost;
        public readonly float TariffCost;
        public readonly float StorageHandlingCost;
        public readonly float RiskExpectedLoss;
        public readonly float TotalLandedCost;

        public LandedCostBreakdown(
            float purchasePrice,
            float transportCost,
            float tariffCost,
            float storageCost,
            float riskLoss)
        {
            PurchasePrice = purchasePrice;
            TransportCost = transportCost;
            TariffCost = tariffCost;
            StorageHandlingCost = storageCost;
            RiskExpectedLoss = riskLoss;
            TotalLandedCost = (float)Math.Round(purchasePrice + transportCost + tariffCost + storageCost + riskLoss, 2);
        }
    }

    /// <summary>
    /// Pure mathematical engine evaluating the true Landed Cost of moving commodities between markets.
    /// Prevents irrational trades where nominal purchase price is low but transit friction destroys margin.
    /// </summary>
    public static class LandedCostCalculator
    {
        public static LandedCostBreakdown Evaluate(
            float purchasePricePerUnit,
            float distanceKm,
            float costPerTonKm,
            float unitWeightKg,
            float cumulativeTariffRate,
            float handlingAndStoragePerUnit,
            float routeLossRiskFactor)
        {
            if (purchasePricePerUnit < 0f) purchasePricePerUnit = 0f;
            if (distanceKm < 0f) distanceKm = 0f;
            if (costPerTonKm < 0f) costPerTonKm = 0f;
            if (unitWeightKg <= 0f) unitWeightKg = 1f;

            // Transport cost per unit = distance * rate * (weight in metric tons)
            float transportCost = distanceKm * costPerTonKm * (unitWeightKg / 1000f);

            // Customs tariff based on purchase value
            float tariffCost = purchasePricePerUnit * Math.Max(0f, cumulativeTariffRate);

            // Handling & transit warehouse storage
            float storageCost = Math.Max(0f, handlingAndStoragePerUnit);

            // Expected loss from transit risk (banditry, spoilage, breakage)
            float riskLoss = purchasePricePerUnit * Math.Clamp(routeLossRiskFactor, 0f, 1f);

            return new LandedCostBreakdown(
                purchasePricePerUnit,
                transportCost,
                tariffCost,
                storageCost,
                riskLoss);
        }

        /// <summary>
        /// Compares landed cost against destination market spot price.
        /// Returns net profit margin per unit (positive = profitable arbitrage, negative = loss-making).
        /// </summary>
        public static float CalculateArbitrageMargin(in LandedCostBreakdown breakdown, float destinationSpotPrice)
        {
            return destinationSpotPrice - breakdown.TotalLandedCost;
        }
    }
}
