using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Simulation.Strategy
{
    /// <summary>
    /// Represents an integrated multi-step strategic program (e.g. "The Nile Flood Basin Expansion Strategy").
    /// Orchestrates multiple linked governance edicts, tracking dependencies, sunk costs, milestones, and adaptation.
    /// In accordance with core invariants, the plan does NOT bypass governance commands:
    /// each step dispatches through the standard command pipeline.
    /// </summary>
    public sealed class StrategicPlan
    {
        public uint PlanId { get; init; }
        public uint IntentId { get; init; }
        public uint KingdomId { get; init; }
        public string Title { get; set; }
        public string Description { get; set; }
        public StrategicHorizon Horizon { get; init; }
        public HistoricalDate StartDate { get; init; }
        public HistoricalDate TargetCompletionDate { get; set; }

        private readonly List<PlanStep> _steps = new(12);
        private readonly Dictionary<uint, PlanStep> _stepsById = new(12);
        private readonly List<string> _milestones = new(6);

        // Economic Resource Ledgers & Sunk Costs
        public float CommittedSilverDeben { get; set; }
        public float CommittedGrainTons { get; set; }
        public float SunkCostSilverDeben { get; set; }
        public float SunkCostGrainTons { get; set; }

        public bool IsActive { get; private set; } = true;
        public bool IsSuspended { get; private set; } = false;
        public bool IsCompleted { get; private set; } = false;
        public bool IsFailed { get; private set; } = false;
        public bool IsAbandoned => IsFailed && !IsCompleted;
        public string StatusNarrative { get; set; }

        public void AdaptPlan(string note)
        {
            StatusNarrative = note ?? "Plan adapted by sovereign decree.";
        }

        public IReadOnlyList<PlanStep> Steps => _steps;
        public IReadOnlyList<string> Milestones => _milestones;

        public float Progress01
        {
            get
            {
                if (_steps.Count == 0) return 0f;
                int completed = 0;
                for (int i = 0; i < _steps.Count; i++)
                {
                    if (_steps[i].IsCompleted) completed++;
                }
                return (float)completed / _steps.Count;
            }
        }

        public StrategicPlan(
            uint planId,
            uint intentId,
            uint kingdomId,
            string title,
            string description,
            StrategicHorizon horizon,
            HistoricalDate startDate,
            int targetDurationYears = 5)
        {
            PlanId = planId;
            IntentId = intentId;
            KingdomId = kingdomId;
            Title = title ?? "Sovereign Strategic Plan";
            Description = description ?? string.Empty;
            Horizon = horizon;
            StartDate = startDate;
            TargetCompletionDate = new HistoricalDate(startDate.Year + Math.Max(1, targetDurationYears), startDate.Month, startDate.Day);
            StatusNarrative = $"Strategic program inaugurated on {startDate.ToEraString()}.";
        }

        public void AddStep(PlanStep step)
        {
            if (step == null) return;
            _steps.Add(step);
            _stepsById[step.StepId] = step;
            CommittedSilverDeben += step.EstimatedCostDeben;
            CommittedGrainTons += step.EstimatedCostGrain;
        }

        public void AddMilestone(string milestone)
        {
            if (!string.IsNullOrEmpty(milestone) && !_milestones.Contains(milestone))
            {
                _milestones.Add(milestone);
            }
        }

        public PlanStep GetStep(uint stepId) => _stepsById.TryGetValue(stepId, out var s) ? s : null;

        /// <summary>
        /// Scans all plan steps, updating dependency readiness, and returns steps currently ready for royal decree issuance.
        /// </summary>
        public List<PlanStep> GetNextReadySteps()
        {
            var ready = new List<PlanStep>(4);
            if (!IsActive || IsSuspended || IsCompleted || IsFailed) return ready;

            for (int i = 0; i < _steps.Count; i++)
            {
                var s = _steps[i];
                if (s.Status == PlanStepStatus.Pending || s.Status == PlanStepStatus.Blocked)
                {
                    if (s.EvaluateReadiness(_stepsById))
                    {
                        ready.Add(s);
                    }
                }
                else if (s.Status == PlanStepStatus.Ready)
                {
                    ready.Add(s);
                }
            }

            return ready;
        }

        /// <summary>
        /// Records completion of a step and tracks resource expenditure into sunk costs.
        /// </summary>
        public void CompleteStep(uint stepId, HistoricalDate currentDate)
        {
            if (_stepsById.TryGetValue(stepId, out var step))
            {
                step.MarkCompleted(currentDate);
                SunkCostSilverDeben += step.EstimatedCostDeben;
                SunkCostGrainTons += step.EstimatedCostGrain;

                // Check if all steps complete
                if (Progress01 >= 1.0f)
                {
                    IsCompleted = true;
                    IsActive = false;
                    StatusNarrative = $"All {Steps.Count} phases of strategic plan '{Title}' successfully completed.";
                }
            }
        }

        public void Suspend(string reason)
        {
            IsSuspended = true;
            StatusNarrative = reason ?? "Plan suspended by sovereign council.";
        }

        public void Resume()
        {
            IsSuspended = false;
            StatusNarrative = "Plan resumed by royal decree.";
        }

        public void Abandon(string reason)
        {
            IsActive = false;
            IsFailed = true;
            StatusNarrative = reason ?? $"Strategic plan abandoned. Incurred sunk costs: {SunkCostSilverDeben:F0} debens silver, {SunkCostGrainTons:F0} tons grain.";
        }

        public void Fail(string reason)
        {
            IsActive = false;
            IsFailed = true;
            StatusNarrative = reason ?? "Strategic plan failed to overcome structural obstacles.";
        }

        public void RestoreState(
            bool isActive,
            bool isSuspended,
            bool isCompleted,
            bool isFailed,
            float sunkDeben,
            float sunkGrain,
            string narrative)
        {
            IsActive = isActive;
            IsSuspended = isSuspended;
            IsCompleted = isCompleted;
            IsFailed = isFailed;
            SunkCostSilverDeben = sunkDeben;
            SunkCostGrainTons = sunkGrain;
            StatusNarrative = narrative;
        }
    }
}
