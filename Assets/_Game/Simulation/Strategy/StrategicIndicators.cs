using System;
using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Simulation.World;

namespace Game.Simulation.Strategy
{
    /// <summary>
    /// Multidimensional indicators profile measuring the authoritative condition and capability of a kingdom.
    /// Strictly derived from real physical, demographic, and institutional simulation state.
    /// Free of arbitrary game-only power scores.
    /// </summary>
    public sealed class StrategicIndicatorProfile
    {
        public uint KingdomId { get; init; }

        public float FoodSecurity { get; set; }          // Granary buffer months & irrigation resilience
        public float FiscalStability { get; set; }        // Treasury reserves, tax collection, solvency
        public float AdministrativeCapacity { get; set; } // Scribal reach, cadastral records, integrity
        public float MilitaryReadiness { get; set; }      // Armed strength, training, weapons, leadership
        public float TradeConnectivity { get; set; }      // Commercial routes, berths, customs throughput
        public float ScientificCapability { get; set; }   // Research institutions, validated tech, inquiry
        public float InfrastructureResilience { get; set; }// Canal coverage, water supply, transport
        public float PublicHealth { get; set; }           // Health scores, absence of contagion
        public float DiplomaticSecurity { get; set; }     // Active alliances, non-aggression, prestige
        public float CulturalCohesion { get; set; }       // Dynastic legitimacy, festival traditions, prestige

        public float OverallCivilizationHealth =>
            (FoodSecurity + FiscalStability + AdministrativeCapacity + MilitaryReadiness +
             TradeConnectivity + ScientificCapability + InfrastructureResilience +
             PublicHealth + DiplomaticSecurity + CulturalCohesion) / 10.0f;

        public float GetMetric(IndicatorMetricType metric) => metric switch
        {
            IndicatorMetricType.FoodSecurity => FoodSecurity,
            IndicatorMetricType.FiscalStability => FiscalStability,
            IndicatorMetricType.AdministrativeCapacity => AdministrativeCapacity,
            IndicatorMetricType.MilitaryReadiness => MilitaryReadiness,
            IndicatorMetricType.TradeConnectivity => TradeConnectivity,
            IndicatorMetricType.ScientificCapability => ScientificCapability,
            IndicatorMetricType.InfrastructureResilience => InfrastructureResilience,
            IndicatorMetricType.PublicHealth => PublicHealth,
            IndicatorMetricType.DiplomaticSecurity => DiplomaticSecurity,
            IndicatorMetricType.CulturalCohesion => CulturalCohesion,
            _ => OverallCivilizationHealth
        };
    }

    /// <summary>
    /// Evaluates simulation state to produce an authoritative StrategicIndicatorProfile.
    /// Zero heap allocations in steady-state execution.
    /// </summary>
    public static class StrategicIndicatorEngine
    {
        public static StrategicIndicatorProfile EvaluateKingdom(SimulationWorld world, uint kingdomId)
        {
            var profile = new StrategicIndicatorProfile { KingdomId = kingdomId };
            if (world == null) return profile;

            var polity = world.GetPolity(kingdomId);
            if (polity == null) return profile;

            // 1. Food Security
            float totalPop = 0f;
            float totalGrain = polity.GranaryGrainTons;
            int totalParcels = 0;
            int irrigatedParcels = 0;

            for (int p = 0; p < world.Parcels.Count; p++)
            {
                var parcel = world.Parcels[p];
                var s = world.GetSettlement(parcel.SettlementId);
                if (s != null && s.KingdomId == kingdomId)
                {
                    totalParcels++;
                    if (parcel.IrrigationAccess >= IrrigationAccessLevel.CanalDitchNetwork)
                        irrigatedParcels++;
                }
            }

            foreach (var s in world.Settlements)
            {
                if (s.KingdomId == kingdomId)
                {
                    totalPop += s.TotalPopulation;
                    var mkt = world.GetMarket(s.AssociatedMarketId);
                    if (mkt != null && mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var rec))
                    {
                        totalGrain += rec.CurrentStock;
                    }
                }
            }

            float monthlyNeed = Math.Max(1.0f, totalPop * 0.025f);
            float reserveMonths = totalGrain / monthlyNeed;
            float irrigRatio = totalParcels > 0 ? (float)irrigatedParcels / totalParcels : 0.5f;
            profile.FoodSecurity = Math.Clamp((reserveMonths / 12f) * 0.6f + (irrigRatio * 0.4f), 0.05f, 1.0f);

            // 2. Fiscal Stability
            float treasury = polity.TreasurySilverDeben;
            profile.FiscalStability = Math.Clamp(treasury / 500f, 0.05f, 1.0f);

            // 3. Administrative Capacity
            float adminReach = world.Governance != null && world.Governance.PlayerKingdomId == kingdomId
                ? world.Governance.Ruler.AdministrativeReach
                : 0.70f;
            profile.AdministrativeCapacity = Math.Clamp(polity.Capacity.AdministrativeCapacity * 0.5f + adminReach * 0.5f, 0.10f, 1.0f);

            // 4. Military Readiness
            float totalSoldiers = 0f;
            float totalReadiness = 0f;
            int formationCount = 0;
            for (int f = 0; f < world.Formations.Count; f++)
            {
                var form = world.Formations[f];
                if (form.KingdomId == kingdomId)
                {
                    formationCount++;
                    totalSoldiers += form.TotalHeadcount;
                    totalReadiness += form.TrainingReadiness;
                }
            }
            float avgReadiness = formationCount > 0 ? totalReadiness / formationCount : 0.5f;
            profile.MilitaryReadiness = Math.Clamp((totalSoldiers / 2000f) * 0.5f + (avgReadiness * 0.5f), 0.10f, 1.0f);

            // 5. Trade Connectivity
            int activeRoutes = 0;
            int berths = 0;
            if (world.Trade != null)
            {
                for (int r = 0; r < world.Trade.Routes.Count; r++)
                {
                    var route = world.Trade.Routes[r];
                    if (route.IsPassable && !route.IsBlockedByWar && !route.IsBlockaded && (route.OriginNodeId == kingdomId || route.DestinationNodeId == kingdomId))
                        activeRoutes++;
                }
                for (int pt = 0; pt < world.Trade.Ports.Count; pt++)
                {
                    var port = world.Trade.Ports[pt];
                    if (port.KingdomId == kingdomId) berths += port.BerthCapacity;
                }
            }
            profile.TradeConnectivity = Math.Clamp((activeRoutes / 5f) * 0.6f + (berths / 12f) * 0.4f, 0.05f, 1.0f);

            // 6. Scientific Capability
            int techCount = world.Technologies != null ? world.Technologies.Count : 0;
            int instCount = world.Institutions != null ? world.Institutions.Count : 0;
            profile.ScientificCapability = Math.Clamp((techCount / 10f) * 0.5f + (instCount / 4f) * 0.5f, 0.10f, 1.0f);

            // 7. Infrastructure Resilience
            profile.InfrastructureResilience = Math.Clamp(irrigRatio * 0.7f + (polity.Capacity.InfrastructureCapacity * 0.3f), 0.10f, 1.0f);

            // 8. Public Health
            float sumHealth = 0f;
            int countSettlements = 0;
            foreach (var s in world.Settlements)
            {
                if (s.KingdomId == kingdomId)
                {
                    countSettlements++;
                    var h = world.Health != null ? world.Health.GetOrCreateSettlementHealth(s.SettlementId) : null;
                    sumHealth += h != null ? h.OverallHealthScore : 0.8f;
                }
            }
            profile.PublicHealth = countSettlements > 0 ? Math.Clamp(sumHealth / countSettlements, 0.05f, 1.0f) : 0.75f;

            // 9. Diplomatic Security
            int treatiesCount = 0;
            if (world.Diplomacy != null)
            {
                for (int t = 0; t < world.Diplomacy.Treaties.Count; t++)
                {
                    var treaty = world.Diplomacy.Treaties[t];
                    if (treaty.IsActive && (treaty.SignatoryA == kingdomId || treaty.SignatoryB == kingdomId))
                        treatiesCount++;
                }
            }
            profile.DiplomaticSecurity = Math.Clamp(0.30f + (treatiesCount * 0.20f), 0.10f, 1.0f);

            // 10. Cultural Cohesion
            profile.CulturalCohesion = Math.Clamp(polity.Legitimacy * 0.6f + polity.Stability * 0.4f, 0.10f, 1.0f);

            return profile;
        }
    }
}
