using System;
using System.Collections.Generic;
using Game.Presentation.Commands;
using Game.Presentation.Governance;
using Game.Simulation.World;

namespace Game.Presentation.UI
{
    /// <summary>
    /// Presenter for the Sovereign Decision Preview & Royal Seal Modal.
    /// Manages the pre-execution causal projection of player governance choices,
    /// explicitly isolating known results, projected estimates, identified systemic risks,
    /// and fog-obscured factors.
    /// </summary>
    public sealed class DecisionPreviewPresenter
    {
        private readonly DecisionPreviewService _previewService;
        private uint _nextCommandId = 1000;

        public PlayerDecision ActiveDecision { get; private set; }
        public DecisionPreviewResult CurrentPreview { get; private set; }

        public float EstimatedGrainCost { get; private set; }
        public bool IsAffordable { get; private set; } = true;

        public event Action<DecisionPreviewResult> OnPreviewUpdated;
        public event Action<CommandResult> OnDecisionExecuted;

        public void PreviewCommand(ISimulationCommand command, SimulationWorld world)
        {
            if (command is EmergencyGrainReleaseCommand grainCmd)
            {
                EstimatedGrainCost = grainCmd.ReleaseGrainTons;
                var polity = world?.GetPolity(grainCmd.KingdomId);
                IsAffordable = polity != null && polity.GranaryGrainTons >= grainCmd.ReleaseGrainTons;
            }
            else
            {
                EstimatedGrainCost = 0f;
                IsAffordable = true;
            }
        }

        public DecisionPreviewPresenter(DecisionPreviewService previewService = null)
        {
            _previewService = previewService ?? new DecisionPreviewService();
        }

        public void SetDecision(PlayerDecision decision, SimulationWorld world)
        {
            ActiveDecision = decision;
            if (decision == null || world == null)
            {
                CurrentPreview = null;
                OnPreviewUpdated?.Invoke(null);
                return;
            }

            CurrentPreview = _previewService.EvaluateDecision(world, decision);
            OnPreviewUpdated?.Invoke(CurrentPreview);
        }

        public bool CanExecute => CurrentPreview != null && CurrentPreview.IsValid;

        public CommandResult ExecuteDecision(CommandProcessor processor, SimulationWorld world)
        {
            if (ActiveDecision == null || processor == null || world == null)
            {
                return CommandResult.Failed(0, CommandStatus.Rejected, "Invalid execution context or decision not selected.");
            }

            if (!CanExecute)
            {
                return CommandResult.Failed(
                    0,
                    CurrentPreview?.Status ?? CommandStatus.Rejected,
                    CurrentPreview?.StatusExplanation ?? "Decision failed pre-execution validation."
                );
            }

            uint cmdId = _nextCommandId++;
            var command = ActiveDecision.CommandFactory(cmdId, world.Clock.CurrentDate);
            var result = processor.ExecuteCommand(world, command);

            OnDecisionExecuted?.Invoke(result);
            return result;
        }

        public string GetDecisionTitle() => ActiveDecision?.Title ?? "No Decision Selected";
        public string GetDecisionDescription() => ActiveDecision?.Description ?? string.Empty;

        public string GetValidityBadge()
        {
            if (CurrentPreview == null) return "UNAVAILABLE";
            return CurrentPreview.IsValid ? "VALID ROYAL EDICT" : $"BLOCKED: {CurrentPreview.Status}";
        }

        public string GetCostsSummary()
        {
            if (CurrentPreview == null) return "None";
            return $"Immediate: {CurrentPreview.ImmediateCosts} | Recurring: {CurrentPreview.RecurringCosts} | Opportunity: {CurrentPreview.OpportunityCosts}";
        }

        public string GetQualitySummary()
        {
            if (CurrentPreview == null) return "Unknown";
            return $"Projected Efficiency: {CurrentPreview.ProjectedQuality * 100f:F0}% (Provincial Friction: {CurrentPreview.ImplementationFriction * 100f:F0}%)";
        }
    }
}
