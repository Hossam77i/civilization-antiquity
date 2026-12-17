using System;
using System.Collections.Generic;
using Game.Presentation.Commands;
using Game.Presentation.Knowledge;
using Game.Presentation.Views;
using Game.Simulation.Governance;
using Game.Simulation.World;

namespace Game.Presentation.Governance
{
    /// <summary>
    /// Evaluates player governance decisions and constructs a multi-layered causal preview.
    /// Evaluates institutional authority, administrative reach, official competence,
    /// economic capacity, and the Fog of Knowledge.
    /// </summary>
    public sealed class DecisionPreviewService
    {
        private readonly FogOfKnowledgeManager _fogManager;

        public DecisionPreviewService(FogOfKnowledgeManager fogManager = null)
        {
            _fogManager = fogManager ?? new FogOfKnowledgeManager();
        }

        public DecisionPreviewResult EvaluateDecision(SimulationWorld world, PlayerDecision decision)
        {
            var preview = new DecisionPreviewResult
            {
                DecisionId = decision.DecisionId,
                IsValid = true
            };

            if (world == null)
            {
                preview.IsValid = false;
                preview.Status = CommandStatus.Rejected;
                preview.StatusExplanation = "Simulation world instance is null.";
                return preview;
            }

            var ruler = world.Governance.Ruler;
            var official = world.Governance.GetOfficialByPortfolio(decision.RequiredPortfolio);
            var polity = world.GetPolity(world.Governance.PlayerKingdomId);

            // 1. Evaluate Royal Authority Precondition
            float currentAuth = ruler.RoyalDecreeAuthority;
            preview.Prerequisites.Add($"Royal Decree Authority: {(currentAuth * 100f):F0}% (Requires {(decision.RequiredAuthority * 100f):F0}%)");
            if (currentAuth < decision.RequiredAuthority)
            {
                preview.IsValid = false;
                preview.Status = CommandStatus.InsufficientAuthority;
                preview.StatusExplanation = $"Insufficient Royal Decree Authority ({(currentAuth * 100f):F0}% < {(decision.RequiredAuthority * 100f):F0}%). Sovereign edict would face institutional defiance.";
            }

            // 2. Evaluate Economic Costs & Geography
            var settlement = world.GetSettlement(decision.TargetEntityId) ?? world.GetSettlement(1);
            float distanceKm = settlement != null ? (settlement.SettlementId == 1 ? 0f : settlement.SettlementId * 75f) : 0f;
            float friction = ruler.CalculateProvincialFriction(distanceKm);
            preview.ImplementationFriction = friction;

            float officialComp = official?.Competence ?? 0.50f;
            float officialLoyalty = official?.Loyalty ?? 0.50f;
            preview.ProjectedQuality = ruler.CalculateImplementationQuality(officialComp, officialLoyalty, friction);

            // Costs
            var costParts = new List<string>(4);
            if (decision.ImmediateCostDeben > 0f)
            {
                costParts.Add($"{decision.ImmediateCostDeben:F0} Silver Deben");
                if (polity != null && polity.TreasurySilverDeben < decision.ImmediateCostDeben)
                {
                    preview.IsValid = false;
                    preview.Status = CommandStatus.InsufficientResources;
                    preview.StatusExplanation = $"Insufficient treasury funds ({polity.TreasurySilverDeben:F0} Deben < {decision.ImmediateCostDeben:F0} Deben).";
                }
            }
            if (decision.ImmediateCostGrain > 0f)
            {
                costParts.Add($"{decision.ImmediateCostGrain:F0} Tons Grain");
                if (polity != null && polity.GranaryGrainTons < decision.ImmediateCostGrain)
                {
                    preview.IsValid = false;
                    preview.Status = CommandStatus.InsufficientResources;
                    preview.StatusExplanation = $"Insufficient royal granary stock ({polity.GranaryGrainTons:F0} < {decision.ImmediateCostGrain:F0} Tons).";
                }
            }
            preview.ImmediateCosts = costParts.Count > 0 ? string.Join(", ", costParts) : "None";

            // Known Direct Effects
            preview.KnownEffects.Add($"Issues formal royal decree in domain: {decision.Category}.");
            if (decision.ImmediateCostDeben > 0f)
            {
                preview.KnownEffects.Add($"Disburses {decision.ImmediateCostDeben:F0} Deben from royal treasury.");
            }
            if (decision.ImmediateCostGrain > 0f)
            {
                preview.KnownEffects.Add($"Distributes {decision.ImmediateCostGrain:F0} Tons grain from local granaries.");
            }

            // Estimated Effects based on Official & Friction
            if (official != null)
            {
                preview.EstimatedEffects.Add($"Administered by {official.Name} ({official.Title}, Competence: {(official.Competence * 100f):F0}%).");
                preview.EstimatedEffects.Add($"Projected implementation effectiveness: {(preview.ProjectedQuality * 100f):F0}%. Execution time ~{decision.EstimatedDaysToComplete} days.");
            }
            else
            {
                preview.EstimatedEffects.Add("No minister currently assigned to this portfolio. Execution will suffer bureaucratic delays.");
            }

            // Identified Risks & Political Faction Reaction
            if (official != null && official.Integrity < 0.70f)
            {
                float riskLoss = official.CalculateEmbezzlementLoss(decision.ImmediateCostDeben);
                if (riskLoss > 0.01f)
                {
                    preview.IdentifiedRisks.Add($"Minister integrity is {(official.Integrity * 100f):F0}%. Estimated risk of scribal graft/loss: ~{riskLoss:F1} Deben.");
                }
            }

            if (friction > 0.30f)
            {
                preview.IdentifiedRisks.Add($"Provincial distance ({distanceKm:F0} km) introduces {(friction * 100f):F0}% administrative friction. Local nomarchs may delay decree enforcement.");
            }

            // Hidden Factors & Fog of Knowledge
            var conf = _fogManager.EvaluateSettlementConfidence(world, decision.TargetEntityId);
            preview.ConfidenceLevel = conf;
            if (conf != InformationConfidenceLevel.DirectObservation)
            {
                preview.HiddenFactors.Add($"Intelligence confidence on target region is {conf}. Unrecorded famine or corruption may alter the true outcome.");
            }
            else
            {
                preview.HiddenFactors.Add("Direct administrative observation verified by imperial scribes.");
            }

            // Opportunity Costs
            if (decision.EstimatedDaysToComplete > 0 && official != null)
            {
                preview.OpportunityCosts = $"Occupies {official.Name}'s administrative focus for ~{decision.EstimatedDaysToComplete} days.";
            }
            else
            {
                preview.OpportunityCosts = "Minimal administrative diversion.";
            }

            return preview;
        }
    }
}
