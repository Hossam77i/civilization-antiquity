using System;
using System.Collections.Generic;
using Game.Simulation.Strategy;
using Game.Simulation.World;

namespace Game.Presentation.Strategy
{
    public sealed class CounterfactualScenario
    {
        public string Title { get; init; }
        public string StrategyDoctrine { get; init; }
        public string Description { get; init; }
        public float ProjectedFoodSecurityDelta5Yr { get; init; }
        public float ProjectedFiscalStabilityDelta5Yr { get; init; }
        public float ProjectedMilitaryReadinessDelta5Yr { get; init; }
        public float RequiredInvestmentSilverDeben { get; init; }
        public float RequiredInvestmentGrainTons { get; init; }
        public List<string> TradeoffsAndOpportunityCosts { get; } = new(4);
        public List<string> PrimaryBenefits { get; } = new(4);
        public float ViabilityRating01 { get; init; }
    }

    /// <summary>
    /// Evaluates bounded "what-if" counterfactual strategic paths for sovereign decision-making.
    /// Strictly read-only: does NOT mutate simulation state.
    /// </summary>
    public static class StrategicCounterfactualService
    {
        public static List<CounterfactualScenario> EvaluateAlternativeStrategies(SimulationWorld world, uint kingdomId)
        {
            var results = new List<CounterfactualScenario>(4);
            if (world == null) return results;

            var polity = world.GetPolity(kingdomId);
            if (polity == null) return results;

            var indicators = StrategicIndicatorEngine.EvaluateKingdom(world, kingdomId);
            float currentSilver = polity.TreasurySilverDeben;
            float currentGrain = polity.GranaryGrainTons;

            // Scenario 1: Status Quo
            var statusQuo = new CounterfactualScenario
            {
                Title = "Current Trajectory (Status Quo)",
                StrategyDoctrine = "Maintain Existing National Priorities",
                Description = "Continue current balance of ministerial appropriations without enacting structural strategic realignments.",
                ProjectedFoodSecurityDelta5Yr = 0.00f,
                ProjectedFiscalStabilityDelta5Yr = 0.00f,
                ProjectedMilitaryReadinessDelta5Yr = 0.00f,
                RequiredInvestmentSilverDeben = 0f,
                RequiredInvestmentGrainTons = 0f,
                ViabilityRating01 = 0.85f
            };
            statusQuo.PrimaryBenefits.Add("Zero political friction from ministerial pushback.");
            statusQuo.PrimaryBenefits.Add("Preserves existing treasury reserves for unexpected contingencies.");
            statusQuo.TradeoffsAndOpportunityCosts.Add("Fails to address systemic vulnerabilities in single trade lifelines or granary depletion.");
            results.Add(statusQuo);

            // Scenario 2: Agrarian & Granary Hegemony
            float agrarianCostSilver = 400f;
            float agrarianCostGrain = 250f;
            var agrarian = new CounterfactualScenario
            {
                Title = "Agrarian Basin & Granary Expansion",
                StrategyDoctrine = "Sovereign Food Security Doctrine",
                Description = "Realign state resources to construct municipal granary reserves, expand irrigation canals, and subsidize emmer wheat cultivars.",
                ProjectedFoodSecurityDelta5Yr = 0.28f,
                ProjectedFiscalStabilityDelta5Yr = -0.12f,
                ProjectedMilitaryReadinessDelta5Yr = -0.08f,
                RequiredInvestmentSilverDeben = agrarianCostSilver,
                RequiredInvestmentGrainTons = agrarianCostGrain,
                ViabilityRating01 = currentSilver >= agrarianCostSilver ? 0.90f : (currentSilver / agrarianCostSilver) * 0.8f
            };
            agrarian.PrimaryBenefits.Add("Eliminates famine risk across catastrophic multi-year low Nile inundations.");
            agrarian.PrimaryBenefits.Add("Supports rapid civilian population growth and urban carrying capacity.");
            agrarian.TradeoffsAndOpportunityCosts.Add("High upfront treasury expenditure and corvée labor diversion away from military garrisons.");
            agrarian.TradeoffsAndOpportunityCosts.Add("Generates fiscal strain until expanded acreage enters full productive yield.");
            results.Add(agrarian);

            // Scenario 3: Martial Frontier Defense
            float martialCostSilver = 650f;
            float martialCostGrain = 400f;
            var martial = new CounterfactualScenario
            {
                Title = "Martial Frontier Fortresses & Standing Army",
                StrategyDoctrine = "Imperial Sovereign Defense Doctrine",
                Description = "Equip royal formations with bronze armaments, construct border garrison fortresses, and elevate military readiness.",
                ProjectedFoodSecurityDelta5Yr = -0.10f,
                ProjectedFiscalStabilityDelta5Yr = -0.22f,
                ProjectedMilitaryReadinessDelta5Yr = 0.35f,
                RequiredInvestmentSilverDeben = martialCostSilver,
                RequiredInvestmentGrainTons = martialCostGrain,
                ViabilityRating01 = currentSilver >= martialCostSilver ? 0.85f : (currentSilver / martialCostSilver) * 0.7f
            };
            martial.PrimaryBenefits.Add("Deters foreign invasion and crushes desert nomad raiding parties.");
            martial.PrimaryBenefits.Add("Projects decisive diplomatic pressure over neighboring vassal polities.");
            martial.TradeoffsAndOpportunityCosts.Add("Consumes 35% of total bronze production, starving domestic workshop retooling.");
            martial.TradeoffsAndOpportunityCosts.Add("Standing military wages permanently elevate recurrent monthly treasury expenditure.");
            results.Add(martial);

            // Scenario 4: Maritime & Caravan Trade Expansion
            float tradeCostSilver = 500f;
            float tradeCostGrain = 150f;
            var trade = new CounterfactualScenario
            {
                Title = "Maritime Port & Caravan Commerce Network",
                StrategyDoctrine = "Mercantile Supremacy Doctrine",
                Description = "Develop deep-water berths, secure desert caravan trails, and establish crown trading posts in foreign nodes.",
                ProjectedFoodSecurityDelta5Yr = 0.05f,
                ProjectedFiscalStabilityDelta5Yr = 0.25f,
                ProjectedMilitaryReadinessDelta5Yr = 0.05f,
                RequiredInvestmentSilverDeben = tradeCostSilver,
                RequiredInvestmentGrainTons = tradeCostGrain,
                ViabilityRating01 = currentSilver >= tradeCostSilver ? 0.92f : (currentSilver / tradeCostSilver) * 0.8f
            };
            trade.PrimaryBenefits.Add("Generates substantial ongoing tariff revenue in silver deben.");
            trade.PrimaryBenefits.Add("Secures vital imports of cedar timber, tin, lapis lazuli, and exotic incense.");
            trade.TradeoffsAndOpportunityCosts.Add("Increases exposure to foreign embargoes and naval piracy.");
            trade.TradeoffsAndOpportunityCosts.Add("Elevates epidemic transmission risk via commercial maritime corridors.");
            results.Add(trade);

            return results;
        }
    }
}
