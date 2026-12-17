#nullable enable
using System;
using System.Collections.Generic;
using System.Text;

namespace Game.Simulation.Campaign
{
    /// <summary>
    /// Causal explanation solver answering "Why did this happen?" across historical civilization events.
    /// Traverses the Historical Chronicle DAG and analyzes systemic factors.
    /// </summary>
    public sealed class CausalExplanationEngine
    {
        private readonly HistoricalChronicleDag _dag;
        private readonly CampaignState _state;

        public CausalExplanationEngine(HistoricalChronicleDag dag, CampaignState state)
        {
            _dag = dag ?? throw new ArgumentNullException(nameof(dag));
            _state = state ?? throw new ArgumentNullException(nameof(state));
        }

        /// <summary>
        /// Generates an end-to-end causal trace for any event in the historical chronicle DAG.
        /// Deconstructs root causes, intermediate transmission mechanisms, and proximate triggers.
        /// </summary>
        public CausalTraceRecord ExplainEvent(uint eventNodeId)
        {
            var trace = new CausalTraceRecord
            {
                TargetNodeId = eventNodeId
            };

            var targetNode = _dag.GetNode(eventNodeId);
            if (targetNode == null)
            {
                trace.NarrativeSummary = $"Event {eventNodeId} was not found in the historical chronicle.";
                trace.ExplanatoryConfidence = 0.0f;
                return trace;
            }

            trace.TargetTitle = targetNode.Title;

            var incomingEdges = _dag.GetIncomingEdges(eventNodeId);
            for (int i = 0; i < incomingEdges.Count; i++)
            {
                var edge = incomingEdges[i];
                var parent = _dag.GetNode(edge.SourceNodeId);
                if (parent == null) continue;

                if (edge.RelationType == CausalRelationType.DirectCause || edge.RelationType == CausalRelationType.CatalyticFactor)
                {
                    trace.ProximateTriggers.Add(parent);
                }
                else if (edge.RelationType == CausalRelationType.FeedbackLoop)
                {
                    trace.PrimaryFeedbackLoops.Add($"{parent.Title} ↔ {targetNode.Title} ({edge.Explanation})");
                }
                else
                {
                    trace.IntermediateSteps.Add(parent);
                }
            }

            // Backward ancestors traversal to isolate primary root causes
            var allAncestors = _dag.GetCausalAncestors(eventNodeId, maxDepth: 10);
            for (int i = 0; i < allAncestors.Count; i++)
            {
                var ancestor = allAncestors[i];
                // Root causes have no parents or represent fundamental structural shocks
                if (ancestor.TriggeredByNodeIds.Count == 0 || ancestor.Significance >= 0.8f)
                {
                    if (!trace.RootCauses.Contains(ancestor) && !trace.ProximateTriggers.Contains(ancestor))
                    {
                        trace.RootCauses.Add(ancestor);
                    }
                }
                else if (!trace.IntermediateSteps.Contains(ancestor) && !trace.ProximateTriggers.Contains(ancestor))
                {
                    trace.IntermediateSteps.Add(ancestor);
                }
            }

            // Build human-readable narrative explanation
            var sb = new StringBuilder();
            sb.Append($"[{targetNode.Title}] (Year {targetNode.Timestamp.Year}): ");
            if (trace.RootCauses.Count > 0)
            {
                sb.Append($"Originating from root structural causes (");
                for (int i = 0; i < trace.RootCauses.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append($"{trace.RootCauses[i].Title}");
                }
                sb.Append("), ");
            }

            if (trace.IntermediateSteps.Count > 0)
            {
                sb.Append($"propagated across {trace.IntermediateSteps.Count} intermediate institutional/economic mechanisms, ");
            }

            if (trace.ProximateTriggers.Count > 0)
            {
                sb.Append($"and immediately triggered by ");
                for (int i = 0; i < trace.ProximateTriggers.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append($"{trace.ProximateTriggers[i].Title}");
                }
                sb.Append(".");
            }
            else
            {
                sb.Append("emerging autonomously from systemic conditions.");
            }

            trace.NarrativeSummary = sb.ToString();
            trace.ExplanatoryConfidence = trace.RootCauses.Count > 0 || trace.ProximateTriggers.Count > 0 ? 0.95f : 0.65f;

            return trace;
        }

        /// <summary>
        /// Explains the overarching trajectory of a polity (e.g. why did it collapse or flourish).
        /// </summary>
        public string ExplainCivilizationTrajectory(uint polityId)
        {
            if (!_state.Profiles.TryGetValue(polityId, out var profile))
                return $"Polity {polityId} does not have an active campaign profile.";

            var sb = new StringBuilder();
            sb.Append($"{profile.PolityName} is currently {profile.Trajectory} in the {profile.CurrentEra} Era. ");
            sb.Append($"State Capacity: {profile.StateCapacityScore:P0}, Institutional Health: {profile.InstitutionalHealth:P0}, ");
            sb.Append($"Industrialization: {profile.IndustrializationProgress:P0}, Active Crises: {profile.ActiveCrisisCount}. ");

            switch (profile.Trajectory)
            {
                case CivilizationTrajectory.Collapsing:
                    sb.Append("Collapse is driven by systemic institutional degradation, critical resource deficits, and uncontained cascading crises.");
                    break;
                case CivilizationTrajectory.InCrisis:
                    sb.Append("Under severe stress from multi-domain crisis feedback, depleting treasury reserves and straining societal stability.");
                    break;
                case CivilizationTrajectory.Flourishing:
                case CivilizationTrajectory.Ascendant:
                    sb.Append("Growth propelled by robust institutions, deep technological capability, extensive trade networks, and high state capacity.");
                    break;
                default:
                    sb.Append("Maintaining equilibrium between institutional capacity and socio-economic resource demands.");
                    break;
            }

            return sb.ToString();
        }

        /// <summary>
        /// Branching counterfactual analysis: "What if event X had never occurred?"
        /// Computes the sub-graph of dependent historical consequences that would be prevented or alleviated.
        /// </summary>
        public CausalTraceRecord EvaluateCounterfactual(uint avertedNodeId, string hypothetical)
        {
            var avertedNode = _dag.GetNode(avertedNodeId);
            var result = new CausalTraceRecord
            {
                TargetNodeId = avertedNodeId,
                TargetTitle = avertedNode?.Title ?? $"Event {avertedNodeId}"
            };

            var descendants = _dag.GetCausalDescendants(avertedNodeId, maxDepth: 10);
            for (int i = 0; i < descendants.Count; i++)
            {
                result.IntermediateSteps.Add(descendants[i]);
            }

            var sb = new StringBuilder();
            sb.Append($"[Counterfactual Scenario: \"{hypothetical}\"] ");
            if (avertedNode != null)
            {
                sb.Append($"If {avertedNode.Title} (Year {avertedNode.Timestamp.Year}) had been averted, ");
                sb.Append($"an estimated {descendants.Count} downstream cascade events would have been avoided or significantly mitigated.");
            }
            else
            {
                sb.Append($"Event {avertedNodeId} not found in historical record.");
            }

            result.NarrativeSummary = sb.ToString();
            result.ExplanatoryConfidence = 0.90f;
            return result;
        }
    }
}
