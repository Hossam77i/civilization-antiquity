using System;

namespace Game.Science.Problems
{
    /// <summary>
    /// Quantitative, empirical evidence backing the detection and escalation of a ResearchProblem.
    /// Stores concrete simulation telemetry metrics rather than arbitrary abstract scores.
    /// </summary>
    public sealed class ProblemEvidence
    {
        public float ObservedStock { get; set; }
        public float ObservedDemand { get; set; }
        public float ObservedPrice { get; set; }
        public float BaselinePrice { get; set; }
        public float ObservedYield { get; set; }
        public float ExpectedYield { get; set; }
        public float ObservedFailureRate { get; set; }
        public float ObservedCapacity { get; set; }
        public float ObservedShortfall { get; set; }
        public int DurationDays { get; set; }
        public int AffectedPopulation { get; set; }
        public float EconomicImpactDeben { get; set; }
        public float StrategicRisk { get; set; } // 0.0 to 1.0
        public float CustomMetric { get; set; }
        public string EvidenceDescription { get; set; }

        public ProblemEvidence()
        {
            EvidenceDescription = string.Empty;
        }

        public ProblemEvidence(
            float observedStock = 0f,
            float observedDemand = 0f,
            float observedPrice = 0f,
            float baselinePrice = 0f,
            float observedYield = 0f,
            float expectedYield = 0f,
            float observedFailureRate = 0f,
            float observedCapacity = 0f,
            float observedShortfall = 0f,
            int durationDays = 0,
            int affectedPopulation = 0,
            float economicImpactDeben = 0f,
            float strategicRisk = 0f,
            float customMetric = 0f,
            string description = "")
        {
            ObservedStock = observedStock;
            ObservedDemand = observedDemand;
            ObservedPrice = observedPrice;
            BaselinePrice = baselinePrice;
            ObservedYield = observedYield;
            ExpectedYield = expectedYield;
            ObservedFailureRate = observedFailureRate;
            ObservedCapacity = observedCapacity;
            ObservedShortfall = observedShortfall;
            DurationDays = durationDays;
            AffectedPopulation = affectedPopulation;
            EconomicImpactDeben = economicImpactDeben;
            StrategicRisk = Math.Clamp(strategicRisk, 0f, 1f);
            CustomMetric = customMetric;
            EvidenceDescription = description ?? string.Empty;
        }

        /// <summary>
        /// Derives a continuous, non-negative quantitative severity score from the underlying empirical metrics.
        /// </summary>
        public float CalculateSeverityScore()
        {
            float economicComponent = MathF.Log10(MathF.Max(1f, EconomicImpactDeben + 1f)) * 0.35f;
            float strategicComponent = StrategicRisk * 0.40f;
            float durationComponent = Math.Clamp(DurationDays / 180f, 0f, 1f) * 0.15f;
            float populationComponent = Math.Clamp(AffectedPopulation / 5000f, 0f, 1f) * 0.10f;

            float score = economicComponent + strategicComponent + durationComponent + populationComponent;
            return MathF.Max(0.01f, score);
        }

        /// <summary>
        /// Derives the urgency factor (0.0 to 1.0) governing how quickly this problem demands attention.
        /// </summary>
        public float CalculateUrgency()
        {
            float priceRatio = BaselinePrice > 0.001f ? MathF.Max(0f, (ObservedPrice - BaselinePrice) / BaselinePrice) : 0f;
            float scarcityRatio = ObservedDemand > 0.001f ? Math.Clamp((ObservedDemand - ObservedStock) / ObservedDemand, 0f, 1f) : 0f;
            float failureFactor = Math.Clamp(ObservedFailureRate, 0f, 1f);

            float urgency = (scarcityRatio * 0.40f) + (failureFactor * 0.30f) + (StrategicRisk * 0.20f) + (Math.Clamp(priceRatio * 0.25f, 0f, 0.5f) * 0.10f);
            return Math.Clamp(urgency, 0.05f, 1.0f);
        }

        /// <summary>
        /// Updates the current evidence record with newly observed telemetry, accumulating duration
        /// and tracking the worst-case observed metrics.
        /// </summary>
        public void Merge(ProblemEvidence newEvidence, int elapsedDays)
        {
            if (newEvidence == null) return;

            ObservedStock = newEvidence.ObservedStock;
            ObservedDemand = newEvidence.ObservedDemand;
            ObservedPrice = newEvidence.ObservedPrice;
            if (newEvidence.BaselinePrice > 0f) BaselinePrice = newEvidence.BaselinePrice;
            ObservedYield = newEvidence.ObservedYield;
            if (newEvidence.ExpectedYield > 0f) ExpectedYield = newEvidence.ExpectedYield;
            ObservedFailureRate = MathF.Max(ObservedFailureRate, newEvidence.ObservedFailureRate);
            ObservedCapacity = newEvidence.ObservedCapacity;
            ObservedShortfall = MathF.Max(ObservedShortfall, newEvidence.ObservedShortfall);
            DurationDays += elapsedDays;
            AffectedPopulation = Math.Max(AffectedPopulation, newEvidence.AffectedPopulation);
            EconomicImpactDeben += newEvidence.EconomicImpactDeben;
            StrategicRisk = MathF.Max(StrategicRisk, newEvidence.StrategicRisk);
            CustomMetric = newEvidence.CustomMetric;

            if (!string.IsNullOrEmpty(newEvidence.EvidenceDescription))
            {
                EvidenceDescription = newEvidence.EvidenceDescription;
            }
        }
    }
}
