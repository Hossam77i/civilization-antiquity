using System;

namespace Game.Science.Economics
{
    /// <summary>
    /// Multi-dimensional assessment of economic uncertainty and production vulnerability.
    /// Derived from market price volatility, input material scarcity, defect rates, and market saturation.
    /// </summary>
    public readonly struct EconomicRiskAssessment
    {
        public readonly float PriceVolatilityRisk;
        public readonly float InputSupplyRisk;
        public readonly float DefectRisk;
        public readonly float MarketCompetitionRisk;
        public readonly float CompositeRiskScore;
        public readonly string RiskExplanation;

        public EconomicRiskAssessment(
            float priceVolatilityRisk,
            float inputSupplyRisk,
            float defectRisk,
            float competitionRisk,
            string explanation = "")
        {
            PriceVolatilityRisk = Math.Clamp(priceVolatilityRisk, 0f, 1f);
            InputSupplyRisk = Math.Clamp(inputSupplyRisk, 0f, 1f);
            DefectRisk = Math.Clamp(defectRisk, 0f, 1f);
            MarketCompetitionRisk = Math.Clamp(competitionRisk, 0f, 1f);

            // Weighted composite: 30% price, 30% input supply, 25% defects, 15% competition
            CompositeRiskScore = Math.Clamp(
                (PriceVolatilityRisk * 0.30f) +
                (InputSupplyRisk * 0.30f) +
                (DefectRisk * 0.25f) +
                (MarketCompetitionRisk * 0.15f),
                0f, 1f);

            RiskExplanation = explanation ?? string.Empty;
        }

        public static EconomicRiskAssessment LowRisk => new(0.10f, 0.10f, 0.05f, 0.10f, "Low operational and market risk.");
    }
}
