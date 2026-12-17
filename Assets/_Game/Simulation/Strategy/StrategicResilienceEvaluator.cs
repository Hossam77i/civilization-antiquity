using System;
using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Simulation.World;

namespace Game.Simulation.Strategy
{
    /// <summary>
    /// Diagnoses dangerous strategic dependencies, single points of failure,
    /// and systemic shock survivability across civilizational domains.
    /// Does not reduce resilience to a single magic number: isolates concrete structural risks.
    /// </summary>
    public static class StrategicResilienceEvaluator
    {
        public sealed class ResilienceReport
        {
            public uint KingdomId { get; init; }
            public float CropDiversificationRatio { get; set; }   // 1.0 = highly diversified, 0.2 = monoculture
            public float TradeRouteRedundancy { get; set; }        // Multiple independent corridors vs single lifeline
            public float GranaryEmergencyBufferMonths { get; set; }// Food storage resilience against drought
            public float FiscalRunwayMonths { get; set; }          // Months treasury can sustain current expenditures
            public List<string> CriticalDependencies { get; } = new(4);
            public List<string> StructuralVulnerabilities { get; } = new(4);
        }

        public static ResilienceReport EvaluateResilience(SimulationWorld world, uint kingdomId)
        {
            var report = new ResilienceReport { KingdomId = kingdomId };
            if (world == null) return report;

            var polity = world.GetPolity(kingdomId);
            if (polity == null) return report;

            // 1. Evaluate Crop Monoculture vs Diversification
            var cropsCultivated = new HashSet<ushort>();
            int totalParcels = 0;
            for (int p = 0; p < world.Parcels.Count; p++)
            {
                var parcel = world.Parcels[p];
                var s = world.GetSettlement(parcel.SettlementId);
                if (s != null && s.KingdomId == kingdomId)
                {
                    totalParcels++;
                    if (parcel.CurrentCropId > 0)
                    {
                        cropsCultivated.Add(parcel.CurrentCropId);
                    }
                }
            }

            report.CropDiversificationRatio = Math.Clamp(cropsCultivated.Count / 4.0f, 0.20f, 1.0f);
            if (cropsCultivated.Count <= 1)
            {
                report.CriticalDependencies.Add("Monoculture Dependency: Kingdom relies almost exclusively on a single crop variety.");
                report.StructuralVulnerabilities.Add("Vulnerable to specific botanical blight or seasonal flood timing failure.");
            }

            // 2. Evaluate Trade Route Concentration
            int activeRoutes = 0;
            if (world.Trade != null)
            {
                for (int r = 0; r < world.Trade.Routes.Count; r++)
                {
                    var route = world.Trade.Routes[r];
                    if (route.IsPassable && !route.IsBlockedByWar && !route.IsBlockaded && (route.OriginNodeId == kingdomId || route.DestinationNodeId == kingdomId))
                    {
                        activeRoutes++;
                    }
                }
            }

            report.TradeRouteRedundancy = Math.Clamp(activeRoutes / 3.0f, 0.10f, 1.0f);
            if (activeRoutes == 1)
            {
                report.CriticalDependencies.Add("Single Trade Lifeline: All foreign commerce flows through one vulnerable route corridor.");
                report.StructuralVulnerabilities.Add("Blockade, desert piracy, or diplomatic embargo could instantly sever external trade.");
            }

            // 3. Evaluate Food Granary Buffer
            float totalPop = 0f;
            foreach (var s in world.Settlements)
            {
                if (s.KingdomId == kingdomId) totalPop += s.TotalPopulation;
            }
            float monthlyNeed = Math.Max(1.0f, totalPop * 0.025f);
            report.GranaryEmergencyBufferMonths = polity.GranaryGrainTons / monthlyNeed;
            if (report.GranaryEmergencyBufferMonths < 3.0f)
            {
                report.CriticalDependencies.Add($"Depleted Granary Buffer: Only {report.GranaryEmergencyBufferMonths:F1} months of emergency food reserves remain.");
                report.StructuralVulnerabilities.Add("A single bad harvest cycle will trigger immediate civilian starvation.");
            }

            // 4. Evaluate Fiscal Runway
            float monthlySpend = (polity.Budget != null && polity.Budget.TotalLastExpended > 0.01f ? polity.Budget.TotalLastExpended : 25.0f);
            report.FiscalRunwayMonths = monthlySpend > 0.01f ? polity.TreasurySilverDeben / monthlySpend : 12f;
            if (report.FiscalRunwayMonths < 2.0f)
            {
                report.CriticalDependencies.Add($"Near-Insolvent Treasury: Only {report.FiscalRunwayMonths:F1} months of state operations buffered.");
                report.StructuralVulnerabilities.Add("Unable to mobilize emergency military levies or hire specialist physicians.");
            }

            return report;
        }

        /// <summary>
        /// Evaluates how well an ongoing strategy can absorb a specific shock.
        /// </summary>
        public static float EvaluateShockSurvivability(SimulationWorld world, uint kingdomId, ShockType shock, out string appraisal)
        {
            var res = EvaluateResilience(world, kingdomId);
            float score = 0.5f;

            switch (shock)
            {
                case ShockType.DroughtFamine:
                    score = Math.Clamp((res.GranaryEmergencyBufferMonths / 12f) * 0.6f + (res.CropDiversificationRatio * 0.4f), 0.10f, 1.0f);
                    appraisal = score > 0.70f
                        ? "Robust food storage and diversified cultivars allow the realm to absorb a failed inundation without catastrophic mortality."
                        : "Dangerous vulnerability: Low granary reserves mean drought will force emergency rationing or famine.";
                    break;

                case ShockType.FrontierInvasion:
                    float mil = StrategicIndicatorEngine.EvaluateKingdom(world, kingdomId).MilitaryReadiness;
                    score = Math.Clamp(mil * 0.7f + (res.FiscalRunwayMonths / 6f) * 0.3f, 0.10f, 1.0f);
                    appraisal = score > 0.65f
                        ? "Active military garrisons and training depth can contest hostile border incursions."
                        : "Frontier defenses are exposed; military response will be slow and costly.";
                    break;

                case ShockType.TradeBlockade:
                    score = Math.Clamp(res.TradeRouteRedundancy * 0.6f + (res.FiscalRunwayMonths / 6f) * 0.4f, 0.10f, 1.0f);
                    appraisal = score > 0.60f
                        ? "Alternate overland routes cushion foreign blockades."
                        : "Severe exposure: Commercial isolation will trigger fiscal contraction.";
                    break;

                default:
                    score = 0.50f;
                    appraisal = "Moderate systemic resilience against unexpected societal disruptions.";
                    break;
            }

            return score;
        }
    }
}
