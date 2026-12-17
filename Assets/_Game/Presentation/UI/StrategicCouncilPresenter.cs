using System;
using System.Collections.Generic;
using Game.Presentation.Strategy;
using Game.Simulation.Strategy;
using Game.Simulation.World;

namespace Game.Presentation.UI
{
    /// <summary>
    /// UI Presenter for the Sovereign Strategic Council and National Statecraft view.
    /// Exposes long-horizon national priorities, strategic intents, multi-step programs,
    /// multi-horizon projections, ministerial opinions, and structured council disagreements.
    /// </summary>
    public sealed class StrategicCouncilPresenter
    {
        public uint PlayerKingdomId { get; set; } = 1;

        public StrategicCouncilReport CouncilReport { get; private set; }
        public NationalStrategicOutlook Outlook { get; private set; }
        public IReadOnlyList<CounterfactualScenario> AlternativeScenarios { get; private set; } = Array.Empty<CounterfactualScenario>();
        public IReadOnlyList<StrategicIntent> ActiveIntents { get; private set; } = Array.Empty<StrategicIntent>();
        public IReadOnlyList<StrategicPlan> ActivePlans { get; private set; } = Array.Empty<StrategicPlan>();
        public NationalPriorityProfile Priorities { get; private set; }
        public StrategicIndicatorProfile Indicators { get; private set; }
        public StrategicResilienceEvaluator.ResilienceReport Resilience { get; private set; }

        public event Action OnCouncilUpdated;

        public void Refresh(SimulationWorld world)
        {
            if (world == null || world.Strategy == null) return;

            PlayerKingdomId = world.Strategy.PlayerKingdomId;
            Priorities = world.Strategy.Priorities;
            ActiveIntents = world.Strategy.ActiveIntents;
            ActivePlans = world.Strategy.ActivePlans;

            Indicators = StrategicIndicatorEngine.EvaluateKingdom(world, PlayerKingdomId);
            Resilience = StrategicResilienceEvaluator.EvaluateResilience(world, PlayerKingdomId);

            CouncilReport = StrategicCouncilEngine.EvaluateCouncil(world, PlayerKingdomId);
            Outlook = StrategicProjectionEngine.GenerateOutlook(world, PlayerKingdomId);
            AlternativeScenarios = StrategicCounterfactualService.EvaluateAlternativeStrategies(world, PlayerKingdomId);

            OnCouncilUpdated?.Invoke();
        }

        public string GetCouncilConsensusSummary()
        {
            if (CouncilReport == null) return "Council has not convened.";
            return $"Royal Council Consensus: {CouncilReport.CouncilConsensus01 * 100f:F0}% | Active Ministerial Disagreements: {CouncilReport.ActiveDisagreements.Count}";
        }

        public string GetOutlookSummary()
        {
            if (Outlook == null) return "No long-horizon outlook available.";
            return $"Food Buffer: {Outlook.FoodSecurityRunwayYears:F1} yrs | Treasury Solvency: {Outlook.TreasurySolvencyRunwayYears:F1} yrs | Critical Risks: {Outlook.StrategicRiskWarnings.Count}";
        }

        public string GetResilienceSummary()
        {
            if (Resilience == null) return "Resilience not evaluated.";
            return $"Emergency Granary Buffer: {Resilience.GranaryEmergencyBufferMonths:F1} months | Fiscal Runway: {Resilience.FiscalRunwayMonths:F1} months | Route Redundancy: {Resilience.TradeRouteRedundancy * 100f:F0}%";
        }
    }
}
