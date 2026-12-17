using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Simulation.Strategy
{
    /// <summary>
    /// Encapsulates a sovereign strategic ambition, objective, and intentional direction.
    /// Drives long-horizon planning, prioritization, and resource commitment without magical bonuses.
    /// Progress is derived strictly from authoritative simulation state metrics.
    /// </summary>
    public sealed class StrategicIntent
    {
        public uint IntentId { get; init; }
        public uint KingdomId { get; init; }
        public uint RulerId { get; set; }
        public HistoricalDate StartDate { get; init; }
        public StrategicHorizon TargetHorizon { get; set; }
        public StrategicDomain Domain { get; set; }
        public string Objective { get; set; }
        public StrategicPriorityLevel Priority { get; set; }

        // Authoritative Measurement Target
        public string TargetMetricKey { get; set; }
        public float TargetMetricValue { get; set; }
        public float BaselineMetricValue { get; set; }
        public float CurrentProgress { get; private set; } // 0.0 to 1.0
        public float Confidence { get; set; } = 0.80f;     // Derived from information confidence and administrative reach

        public IntentStatus Status { get; private set; } = IntentStatus.Active;
        public HistoricalDate ReviewDate { get; set; }
        public string AdaptationPolicy { get; set; }
        public string TerminationReason { get; set; }

        public uint? AssociatedPlanId { get; set; }

        // Contextual Strategic Breakdown
        public List<string> RequiredCapabilities { get; } = new(4);
        public List<string> DesiredOutcomes { get; } = new(4);
        public List<string> AcceptableCosts { get; } = new(4);
        public List<string> Risks { get; } = new(4);
        public List<string> Dependencies { get; } = new(4);

        public bool IsActive => Status == IntentStatus.Active;
        public bool IsTerminated => Status == IntentStatus.Completed || Status == IntentStatus.Abandoned || Status == IntentStatus.Failed;

        public StrategicIntent(
            uint intentId,
            uint kingdomId,
            uint rulerId,
            HistoricalDate startDate,
            StrategicHorizon horizon,
            StrategicDomain domain,
            string objective,
            StrategicPriorityLevel priority,
            string targetMetricKey,
            float targetMetricValue,
            float baselineMetricValue)
        {
            IntentId = intentId;
            KingdomId = kingdomId;
            RulerId = rulerId;
            StartDate = startDate;
            TargetHorizon = horizon;
            Domain = domain;
            Objective = objective ?? "Sovereign Strategic Directive";
            Priority = priority;
            TargetMetricKey = targetMetricKey ?? "GeneralReadiness";
            TargetMetricValue = targetMetricValue;
            BaselineMetricValue = baselineMetricValue;
            CurrentProgress = 0f;
            ReviewDate = new HistoricalDate(startDate.Year + (horizon == StrategicHorizon.Immediate ? 1 : (horizon == StrategicHorizon.MediumTerm ? 5 : 20)), startDate.Month, startDate.Day);
            AdaptationPolicy = "Review annually; adapt resource allocation if progress stalls for two consecutive harvest cycles.";
        }

        /// <summary>
        /// Updates strategic progress deterministically from authoritative simulation state.
        /// Zero artificial magic: directly evaluates metric movement from baseline toward target.
        /// </summary>
        public void UpdateProgress(float currentMetricValue)
        {
            if (Status != IntentStatus.Active) return;

            float denominator = TargetMetricValue - BaselineMetricValue;
            if (Math.Abs(denominator) < 0.0001f)
            {
                CurrentProgress = currentMetricValue >= TargetMetricValue ? 1.0f : 0.0f;
            }
            else
            {
                CurrentProgress = Math.Clamp((currentMetricValue - BaselineMetricValue) / denominator, 0.0f, 1.0f);
            }

            if (CurrentProgress >= 1.0f)
            {
                Status = IntentStatus.Completed;
                TerminationReason = $"Strategic objective '{Objective}' successfully fulfilled at metric value {currentMetricValue:F2}.";
            }
        }

        public void Complete(string reason)
        {
            Status = IntentStatus.Completed;
            CurrentProgress = 1.0f;
            TerminationReason = reason ?? "Strategic objective successfully fulfilled.";
        }

        public void Suspend(string reason)
        {
            if (Status == IntentStatus.Active)
            {
                Status = IntentStatus.Suspended;
                TerminationReason = reason ?? "Suspended by sovereign decree.";
            }
        }

        public void Resume()
        {
            if (Status == IntentStatus.Suspended)
            {
                Status = IntentStatus.Active;
                TerminationReason = null;
            }
        }

        public void Abandon(string reason)
        {
            Status = IntentStatus.Abandoned;
            TerminationReason = reason ?? "Strategic intent abandoned due to shifting imperial priorities.";
        }

        public void Fail(string reason)
        {
            Status = IntentStatus.Failed;
            TerminationReason = reason ?? "Strategic intent failed due to structural barriers or catastrophic shocks.";
        }

        public void RestoreState(IntentStatus status, float progress, string terminationReason)
        {
            Status = status;
            CurrentProgress = Math.Clamp(progress, 0.0f, 1.0f);
            TerminationReason = terminationReason;
        }
    }
}
