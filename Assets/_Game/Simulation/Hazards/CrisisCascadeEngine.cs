using System;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Hazards
{
    /// <summary>
    /// Evaluates and propagates systemic multi-domain crisis cascades.
    /// Connects environmental shocks, crop failures, fiscal collapses, and military mutinies
    /// into authentic, causally traceable historical catastrophes.
    /// Strictly 0 managed heap allocations during steady-state stepping.
    /// </summary>
    public static class CrisisCascadeEngine
    {
        public static void StepMonthly(SimulationWorld world, HistoricalDate currentDate)
        {
            if (world == null) return;

            foreach (var polity in world.Polities)
            {
                if (polity == null) continue;

                // 1. Cascading Famine & Fiscal Breakdown
                if (polity.GranaryGrainTons < 100f)
                {
                    // Scan settlements for market price explosion
                    foreach (var settlement in world.Settlements)
                    {
                        if (settlement.KingdomId != polity.KingdomId) continue;

                        var mkt = world.GetMarket(settlement.AssociatedMarketId);
                        if (mkt != null && mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec))
                        {
                            if (grainRec.CurrentStock < 80f)
                            {
                                // Cascade Step A: Spot Price Surge
                                grainRec.LastSpotPrice = Math.Min(10.0f, grainRec.LastSpotPrice * 1.15f);
                                mkt.UpdateRecord(grainRec);

                                // Cascade Step B: Public Health Degradation
                                var health = world.Health != null ? world.Health.GetOrCreateSettlementHealth(settlement.SettlementId) : null;
                                if (health != null)
                                {
                                    health.OverallHealthScore = Math.Max(0.10f, health.OverallHealthScore - 0.04f);
                                }

                                // Cascade Step C: Political Discontent Surge
                                polity.PublicDiscontent = Math.Min(1.0f, polity.PublicDiscontent + 0.03f);

                                // Cascade Step D: Military Pay Arrears & Cohesion Loss
                                if (settlement.Formations != null)
                                {
                                    for (int f = 0; f < settlement.Formations.Count; f++)
                                    {
                                        var form = settlement.Formations[f];
                                        form.Morale = Math.Max(0.10f, form.Morale - 0.05f);
                                        form.Cohesion = Math.Max(0.10f, form.Cohesion - 0.05f);
                                    }
                                }

                                world.Chronicle?.RecordEvent(
                                    0,
                                    InternationalEventType.ProductionCycleCompleted,
                                    polity.KingdomId,
                                    settlement.SettlementId,
                                    1,
                                    currentDate,
                                    3,
                                    $"[Crisis Cascade: Famine to Unrest] Acute grain depletion at {settlement.Name} inflated spot prices, depressed health, and weakened garrison cohesion.");
                                break;
                            }
                        }
                    }
                }

                // 2. Cascading Fiscal Insolvency & Military Mutiny
                if (polity.TreasurySilverDeben <= 0f && polity.Stability < 0.35f)
                {
                    // Formations mutiny due to unpaid wages
                    foreach (var settlement in world.Settlements)
                    {
                        if (settlement.KingdomId != polity.KingdomId || settlement.Formations == null) continue;

                        for (int f = 0; f < settlement.Formations.Count; f++)
                        {
                            var form = settlement.Formations[f];
                            if (form.TotalHeadcount > 50 && form.Morale < 0.30f)
                            {
                                uint desertion = (uint)(form.TotalHeadcount * 0.15f);
                                form.ApplyCasualties(desertion);
                                polity.Stability = Math.Max(0.05f, polity.Stability - 0.08f);

                                world.Chronicle?.RecordEvent(
                                    0,
                                    InternationalEventType.ProductionCycleCompleted,
                                    polity.KingdomId,
                                    settlement.SettlementId,
                                    1,
                                    currentDate,
                                    4,
                                    $"[Crisis Cascade: Military Arrears] Royal treasury bankruptcy triggered widespread garrison desertions and mutiny in {settlement.Name}.");
                                break;
                            }
                        }
                    }
                }
            }
        }
    }
}
