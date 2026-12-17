using System;
using Game.Time;

namespace Game.Simulation.Diplomacy
{
    /// <summary>
    /// Represents an imperfect intelligence assessment or belief held by an observer regarding a subject polity.
    /// Distinguishes subjective belief from objective reality (Reality != Belief).
    /// Confidence decays as freshness attenuates over time, or can be poisoned by deliberate deception.
    /// </summary>
    public sealed class IntelligenceReport
    {
        public uint ReportId { get; set; }
        public uint ObserverActorId { get; set; }
        public uint SubjectActorId { get; set; }
        public IntelligenceTopic Topic { get; set; }
        public float EstimatedValue { get; set; }
        public float ActualValue { get; set; }
        public float Confidence { get; set; } // 0.0f (complete guess) to 1.0f (absolute certainty)
        public HistoricalDate ObservationDate { get; set; }
        public int FreshnessDays { get; set; }
        public InformationReliabilityTier Reliability { get; set; }
        public bool IsDeception { get; set; }

        public IntelligenceReport() { }

        public IntelligenceReport(
            uint reportId,
            uint observerId,
            uint subjectId,
            IntelligenceTopic topic,
            float estimatedValue,
            float actualValue,
            float confidence,
            HistoricalDate date,
            InformationReliabilityTier reliability,
            bool isDeception = false)
        {
            ReportId = reportId;
            ObserverActorId = observerId;
            SubjectActorId = subjectId;
            Topic = topic;
            EstimatedValue = estimatedValue;
            ActualValue = actualValue;
            Confidence = Math.Clamp(confidence, 0.0f, 1.0f);
            ObservationDate = date;
            FreshnessDays = 0;
            Reliability = reliability;
            IsDeception = isDeception;
        }

        /// <summary>
        /// Weekly freshness decay. Reduces confidence as intel ages.
        /// Zero allocations.
        /// </summary>
        public void StepWeekly(int days = 7)
        {
            FreshnessDays += days;

            // Decay confidence based on age and reliability
            float decayFactor = Reliability switch
            {
                InformationReliabilityTier.Rumor => 0.08f,
                InformationReliabilityTier.SecondHandReport => 0.04f,
                InformationReliabilityTier.DiplomaticDispatch => 0.02f,
                InformationReliabilityTier.VerifiedEspionage => 0.01f,
                InformationReliabilityTier.DirectVisualObservation => 0.015f,
                _ => 0.03f
            };

            Confidence = Math.Max(0.05f, Confidence - (decayFactor * (days / 7.0f)));
        }

        public void UpdateEstimate(float newEstimate, float actual, float newConfidence, HistoricalDate date, bool deception = false)
        {
            EstimatedValue = newEstimate;
            ActualValue = actual;
            Confidence = Math.Clamp(newConfidence, 0.0f, 1.0f);
            ObservationDate = date;
            FreshnessDays = 0;
            IsDeception = deception;
        }
    }
}
