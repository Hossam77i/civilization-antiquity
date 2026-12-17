using System;
using System.Collections.Generic;
using Game.Simulation.Strategy;
using Game.Simulation.World;

namespace Game.Presentation.Strategy
{
    public sealed class ProjectionPoint
    {
        public int YearOffset { get; init; }
        public int ProjectedYear { get; init; }
        public float ExpectedValue { get; init; }
        public float LowerBound { get; init; }
        public float UpperBound { get; init; }
        public float Confidence { get; init; }
    }

    public sealed class DomainProjectionTrajectory
    {
        public StrategicDomain Domain { get; init; }
        public IndicatorMetricType Metric { get; init; }
        public List<ProjectionPoint> Trajectory { get; } = new(4);
        public string AnalysisNarrative { get; set; }
        public string PrimaryRiskFactor { get; set; }
    }

    public sealed class NationalStrategicOutlook
    {
        public int BaseYear { get; init; }
        public uint KingdomId { get; init; }
        public Dictionary<IndicatorMetricType, DomainProjectionTrajectory> Trajectories { get; } = new();
        public float FoodSecurityRunwayYears { get; set; }
        public float TreasurySolvencyRunwayYears { get; set; }
        public List<string> StrategicRiskWarnings { get; } = new(6);
        public List<string> StrategicOpportunities { get; } = new(6);
    }

    /// <summary>
    /// Pure read-only projection engine for strategic statecraft.
    /// Evaluates multi-horizon trajectories with realistic uncertainty bands.
    /// Strictly guarantees the core architectural invariant: does NOT mutate simulation state.
    /// </summary>
    public static class StrategicProjectionEngine
    {
        public static NationalStrategicOutlook GenerateOutlook(SimulationWorld world, uint kingdomId)
        {
            if (world == null) return new NationalStrategicOutlook();

            var polity = world.GetPolity(kingdomId);
            if (polity == null) return new NationalStrategicOutlook();

            int currentYear = world.Clock.CurrentDate.Year;
            var indicators = StrategicIndicatorEngine.EvaluateKingdom(world, kingdomId);
            var resilience = StrategicResilienceEvaluator.EvaluateResilience(world, kingdomId);
            float reach = world.Governance?.Ruler?.AdministrativeReach ?? 0.70f;

            var outlook = new NationalStrategicOutlook
            {
                BaseYear = currentYear,
                KingdomId = kingdomId,
                FoodSecurityRunwayYears = resilience.GranaryEmergencyBufferMonths / 12f,
                TreasurySolvencyRunwayYears = resilience.FiscalRunwayMonths / 12f
            };

            // Calculate trajectories for key strategic indicators
            AddTrajectory(outlook, StrategicDomain.Agriculture, IndicatorMetricType.FoodSecurity, indicators.FoodSecurity, reach, currentYear, world);
            AddTrajectory(outlook, StrategicDomain.Economy, IndicatorMetricType.FiscalStability, indicators.FiscalStability, reach, currentYear, world);
            AddTrajectory(outlook, StrategicDomain.Administration, IndicatorMetricType.AdministrativeCapacity, indicators.AdministrativeCapacity, reach, currentYear, world);
            AddTrajectory(outlook, StrategicDomain.Military, IndicatorMetricType.MilitaryReadiness, indicators.MilitaryReadiness, reach, currentYear, world);
            AddTrajectory(outlook, StrategicDomain.Trade, IndicatorMetricType.TradeConnectivity, indicators.TradeConnectivity, reach, currentYear, world);
            AddTrajectory(outlook, StrategicDomain.Science, IndicatorMetricType.ScientificCapability, indicators.ScientificCapability, reach, currentYear, world);
            AddTrajectory(outlook, StrategicDomain.Infrastructure, IndicatorMetricType.InfrastructureResilience, indicators.InfrastructureResilience, reach, currentYear, world);
            AddTrajectory(outlook, StrategicDomain.Health, IndicatorMetricType.PublicHealth, indicators.PublicHealth, reach, currentYear, world);

            // Synthesize qualitative strategic warnings and opportunities
            if (outlook.FoodSecurityRunwayYears < 0.5f)
            {
                outlook.StrategicRiskWarnings.Add("Critical Food Insecurity: Granary reserves are insufficient for half a single non-inundation year.");
            }
            if (outlook.TreasurySolvencyRunwayYears < 0.25f)
            {
                outlook.StrategicRiskWarnings.Add("Fiscal Emergency: Royal treasury will exhaust payroll within 3 months under current appropriations.");
            }
            if (resilience.TradeRouteRedundancy < 0.35f)
            {
                outlook.StrategicRiskWarnings.Add("Chokepoint Vulnerability: Foreign mineral and timber supplies depend entirely on one trade corridor.");
            }

            if (indicators.ScientificCapability > 0.60f)
            {
                outlook.StrategicOpportunities.Add("Technological Primacy: Scholarly scribal networks are primed for major metallurgical and hydraulic advances.");
            }
            if (indicators.TradeConnectivity > 0.50f)
            {
                outlook.StrategicOpportunities.Add("Commercial Hegemony: Maritime and caravan connectivity can establish crown market monopolies.");
            }

            return outlook;
        }

        private static void AddTrajectory(
            NationalStrategicOutlook outlook,
            StrategicDomain domain,
            IndicatorMetricType metric,
            float currentValue,
            float reach,
            int currentYear,
            SimulationWorld world)
        {
            var traj = new DomainProjectionTrajectory
            {
                Domain = domain,
                Metric = metric
            };

            // Horizon steps: +1 year, +5 years, +20 years, +50 years
            int[] horizonSteps = { 1, 5, 20, 50 };

            // Determine net trend based on active plans and statecraft priorities
            float priorityBias = 0.0f;
            if (world.Strategy != null)
            {
                priorityBias = (world.Strategy.Priorities.GetPriorityWeight(domain) - 0.50f) * 0.08f;
                // Add boost if an active plan targets this domain
                for (int p = 0; p < world.Strategy.ActivePlans.Count; p++)
                {
                    var plan = world.Strategy.ActivePlans[p];
                    if (plan.IsActive && !plan.IsSuspended && plan.Title.Contains(domain.ToString()))
                    {
                        priorityBias += 0.05f;
                    }
                }
            }

            for (int i = 0; i < horizonSteps.Length; i++)
            {
                int dt = horizonSteps[i];
                float expected = Math.Clamp(currentValue + (priorityBias * dt * 0.25f), 0.05f, 0.98f);
                float uncertaintySpread = (float)(0.04f * Math.Sqrt(dt) * (1.6f - reach));
                float lower = Math.Clamp(expected - uncertaintySpread, 0.02f, 1.0f);
                float upper = Math.Clamp(expected + uncertaintySpread, 0.02f, 1.0f);
                float confidence = Math.Clamp(1.0f - (uncertaintySpread * 1.5f), 0.20f, 0.95f);

                traj.Trajectory.Add(new ProjectionPoint
                {
                    YearOffset = dt,
                    ProjectedYear = currentYear + dt,
                    ExpectedValue = expected,
                    LowerBound = lower,
                    UpperBound = upper,
                    Confidence = confidence
                });
            }

            traj.AnalysisNarrative = priorityBias >= 0.02f
                ? $"Positive trajectory expected under active focus in {domain}."
                : (priorityBias <= -0.02f
                    ? $"Depreciating trend projected due to competing national priorities away from {domain}."
                    : $"Stable baseline equilibrium projected across the multi-horizon timeline for {domain}.");

            traj.PrimaryRiskFactor = metric switch
            {
                IndicatorMetricType.FoodSecurity => "Climatic drought and low Nile flood volativity",
                IndicatorMetricType.FiscalStability => "Military maintenance escalation and harvest shortfall",
                IndicatorMetricType.AdministrativeCapacity => "Scribal corruption and provincial autonomy drift",
                IndicatorMetricType.MilitaryReadiness => "Desert nomadic incursions and bronze equipment shortages",
                _ => "Unforeseen systemic shocks"
            };

            outlook.Trajectories[metric] = traj;
        }
    }
}
