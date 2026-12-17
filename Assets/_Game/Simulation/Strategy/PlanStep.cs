using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Simulation.Strategy
{
    /// <summary>
    /// An actionable operational phase or project step within a multi-year StrategicPlan.
    /// Manages prerequisites, sequencing, dependency blockers, and execution status.
    /// Bridges the high-level strategy to concrete governance commands.
    /// </summary>
    public sealed class PlanStep
    {
        public uint StepId { get; init; }
        public uint PlanId { get; init; }
        public int SequenceOrder { get; set; }
        public string Title { get; set; }
        public string ActionName { get; set; }
        public uint TargetEntityId { get; set; }
        public float ParameterValue { get; set; }

        // Resource & Authority Requirements
        public float EstimatedCostDeben { get; set; }
        public float EstimatedCostGrain { get; set; }
        public int EstimatedDurationDays { get; set; }
        public float RequiredAuthority { get; set; }

        public PlanStepStatus Status { get; private set; } = PlanStepStatus.Pending;
        public List<uint> Dependencies { get; } = new(4);
        public bool IsCriticalPath { get; set; } = true;
        public HistoricalDate? CompletionDate { get; private set; }
        public string ExecutionNarrative { get; set; }

        public bool IsCompleted => Status == PlanStepStatus.Completed;
        public bool IsBlocked => Status == PlanStepStatus.Blocked;

        public PlanStep(
            uint stepId,
            uint planId,
            int sequenceOrder,
            string title,
            string actionName,
            uint targetEntityId,
            float parameterValue,
            float costDeben,
            float costGrain,
            int durationDays,
            float requiredAuthority = 0.25f)
        {
            StepId = stepId;
            PlanId = planId;
            SequenceOrder = sequenceOrder;
            Title = title ?? "Strategic Step";
            ActionName = actionName ?? "ExecuteGovernanceAction";
            TargetEntityId = targetEntityId;
            ParameterValue = parameterValue;
            EstimatedCostDeben = costDeben;
            EstimatedCostGrain = costGrain;
            EstimatedDurationDays = Math.Max(1, durationDays);
            RequiredAuthority = Math.Clamp(requiredAuthority, 0.05f, 1.0f);
            ExecutionNarrative = $"Step pending execution in sequence #{sequenceOrder}.";
        }

        public void AddDependency(uint dependencyStepId)
        {
            if (dependencyStepId > 0 && !Dependencies.Contains(dependencyStepId))
            {
                Dependencies.Add(dependencyStepId);
            }
        }

        /// <summary>
        /// Evaluates whether all preceding dependent steps have successfully completed.
        /// </summary>
        public bool EvaluateReadiness(IReadOnlyDictionary<uint, PlanStep> allSteps)
        {
            if (Status != PlanStepStatus.Pending && Status != PlanStepStatus.Blocked)
            {
                return Status == PlanStepStatus.Ready || Status == PlanStepStatus.Executing;
            }

            for (int i = 0; i < Dependencies.Count; i++)
            {
                uint depId = Dependencies[i];
                if (allSteps.TryGetValue(depId, out var depStep))
                {
                    if (!depStep.IsCompleted)
                    {
                        Status = PlanStepStatus.Blocked;
                        ExecutionNarrative = $"Blocked by unfinished dependency: Step #{depId} ({depStep.Title}).";
                        return false;
                    }
                }
            }

            Status = PlanStepStatus.Ready;
            ExecutionNarrative = "Prerequisites fulfilled. Ready for sovereign edict issuance.";
            return true;
        }

        public void MarkExecuting()
        {
            Status = PlanStepStatus.Executing;
            ExecutionNarrative = $"Executing action {ActionName} through royal administrative channels.";
        }

        public void MarkCompleted(HistoricalDate date)
        {
            Status = PlanStepStatus.Completed;
            CompletionDate = date;
            ExecutionNarrative = $"Concluded successfully on {date.ToEraString()}.";
        }

        public void MarkBlocked(string reason)
        {
            Status = PlanStepStatus.Blocked;
            ExecutionNarrative = reason ?? "Execution blocked by institutional resistance or resource deficit.";
        }

        public void MarkFailed(string reason)
        {
            Status = PlanStepStatus.Failed;
            ExecutionNarrative = reason ?? "Step execution failed.";
        }

        public void RestoreState(PlanStepStatus status, HistoricalDate? completionDate, string narrative)
        {
            Status = status;
            CompletionDate = completionDate;
            ExecutionNarrative = narrative;
        }
    }
}
