using System;

namespace Game.Economy.Commerce
{
    /// <summary>
    /// Pure mathematical price discovery engine.
    /// Calculates endogenous spot prices from supply, demand, elasticity, taxes, and risk.
    /// Free of managed heap allocations.
    /// </summary>
    public static class MarketPriceCalculator
    {
        public const float Epsilon = 0.001f;
        public const float DefaultInventoryReleaseFactor = 0.05f; // 5% of standing reserve treated as daily liquid float

        /// <summary>
        /// Computes the endogenous spot price for a commodity at a specific market node.
        /// </summary>
        public static float CalculateSpotPrice(
            float baselinePrice,
            float dailyDemand,
            float dailySupply,
            float standingInventory,
            float elasticityExponent,
            float transactionTaxRate,
            float securityRisk,
            float inventoryReleaseFactor = DefaultInventoryReleaseFactor)
        {
            if (baselinePrice <= 0f) baselinePrice = 1f;
            if (dailyDemand < 0f) dailyDemand = 0f;
            if (dailySupply < 0f) dailySupply = 0f;
            if (standingInventory < 0f) standingInventory = 0f;
            if (elasticityExponent <= 0f) elasticityExponent = 1f;

            // Total daily effective supply = new production + liquid released inventory
            float effectiveSupply = dailySupply + (standingInventory * inventoryReleaseFactor);

            // Scarcity ratio = Demand / EffectiveSupply
            float scarcityRatio = (dailyDemand + Epsilon) / (effectiveSupply + Epsilon);

            // Power by elasticity exponent
            float rawElasticMultiplier = (float)Math.Pow(scarcityRatio, elasticityExponent);

            // Clamping multiplier between 0.1x (profound glut) and 20.0x (starvation famine)
            float clampedMultiplier = Math.Clamp(rawElasticMultiplier, 0.10f, 20.0f);

            // Base market price before taxes and risk
            float pretaxPrice = baselinePrice * clampedMultiplier;

            // Apply local transaction taxes and security risk markup
            float finalPrice = pretaxPrice * (1f + Math.Max(0f, transactionTaxRate)) * (1f + Math.Max(0f, securityRisk));

            return (float)Math.Round(finalPrice, 2);
        }
    }
}
