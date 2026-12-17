using System;
using Game.International.Chronicle;

namespace Game.Simulation.History
{
    /// <summary>
    /// Evaluates the objective and long-term significance of historical events.
    /// Incorporates scale, human casualties, economic disruption, geographic reach,
    /// and downstream causal momentum rather than using arbitrary random rolls.
    /// Allocation-free in steady-state execution.
    /// </summary>
    public sealed class HistoricalSignificanceEngine
    {
        public float EvaluateEventSignificance(
            InternationalEventType eventType,
            byte severityTier,
            uint casualties,
            float economicImpactDeben,
            int durationDays)
        {
            // Base severity (SeverityTier: 1=Minor, 2=Significant, 3=Major, 4=Catastrophic)
            float score = severityTier * 22f;

            // Casualty scale (0 to 20 pts)
            if (casualties > 0)
            {
                score += Math.Min(20f, (casualties / 50f) * 2f);
            }

            // Economic impact scale (0 to 20 pts)
            if (economicImpactDeben > 0f)
            {
                score += Math.Min(20f, (economicImpactDeben / 200f) * 2f);
            }

            // Duration / persistence (0 to 15 pts)
            if (durationDays > 0)
            {
                score += Math.Min(15f, (durationDays / 30f) * 2f);
            }

            // Event-type multiplier
            switch (eventType)
            {
                case InternationalEventType.EmergentWonderRecognized:
                case InternationalEventType.EpochalStateCollapse:
                case InternationalEventType.GoldenAgeDawned:
                case InternationalEventType.DarkAgeBegan:
                    score += 20f;
                    break;

                case InternationalEventType.FamineErupted:
                case InternationalEventType.EpidemicSpread:
                case InternationalEventType.SuccessorStateFormed:
                case InternationalEventType.CivilWarErupted:
                    score += 15f;
                    break;

                case InternationalEventType.ProjectCompleted:
                case InternationalEventType.TechnologicalFlourishing:
                case InternationalEventType.TradeNetworkBoom:
                    score += 10f;
                    break;
            }

            return Math.Clamp(score, 5f, 100f);
        }

        public HistoricalMemoryTier DetermineMemoryTier(float significanceScore)
        {
            if (significanceScore >= 80f) return HistoricalMemoryTier.Culture;
            if (significanceScore >= 60f) return HistoricalMemoryTier.State;
            if (significanceScore >= 35f) return HistoricalMemoryTier.Settlement;
            return HistoricalMemoryTier.Individual;
        }

        public bool ShouldInitiateHistoricalArc(float significanceScore, InternationalEventType eventType)
        {
            return significanceScore >= 65f ||
                   eventType == InternationalEventType.FamineErupted ||
                   eventType == InternationalEventType.GoldenAgeDawned ||
                   eventType == InternationalEventType.DarkAgeBegan ||
                   eventType == InternationalEventType.EpochalStateCollapse ||
                   eventType == InternationalEventType.EmergentWonderRecognized;
        }
    }
}
