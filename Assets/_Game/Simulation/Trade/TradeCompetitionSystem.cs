using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Trade
{
    /// <summary>
    /// Manages economic trade competition, customs tariffs, commercial embargoes,
    /// and dynamic merchant company routing across inter-state corridors.
    /// Strictly 0 managed heap allocations during steady-state stepping.
    /// </summary>
    public static class TradeCompetitionSystem
    {
        public static void StepMonthly(SimulationWorld world, HistoricalDate currentDate)
        {
            if (world == null || world.Trade == null) return;

            var trade = world.Trade;

            // 1. Evaluate tariffs and embargoes between kingdoms
            for (int r = 0; r < trade.Routes.Count; r++)
            {
                var route = trade.Routes[r];
                uint kingdomA = route.OriginNodeId;
                uint kingdomB = route.DestinationNodeId;

                var rel = world.Diplomacy?.FindRelationship(kingdomA, kingdomB);

                // If at war or hostility extreme, impose embargo
                if (rel != null && (rel.AtWar || rel.Hostility >= 0.85f))
                {
                    if (!route.IsBlockedByWar)
                    {
                        route.IsBlockedByWar = true;
                        world.Chronicle?.RecordEvent(
                            0,
                            InternationalEventType.TradeRouteSevered,
                            kingdomA,
                            kingdomB,
                            0,
                            currentDate,
                            2,
                            $"[Commercial Embargo] Kingdom #{kingdomA} closed transit corridors to Kingdom #{kingdomB}.");
                    }
                }
                else if (rel != null && !rel.AtWar && route.IsBlockedByWar && rel.Hostility < 0.60f)
                {
                    // Reopen route if peace restored
                    route.IsBlockedByWar = false;
                }
            }

            // 2. Dynamic Merchant Traffic & Port Competition
            for (int pt = 0; pt < trade.Ports.Count; pt++)
            {
                var port = trade.Ports[pt];
                var settlement = world.GetSettlement(port.SettlementId);
                var mkt = settlement != null ? world.GetMarket(settlement.AssociatedMarketId) : null;
                if (mkt == null) continue;

                // Low security risk & high storage capacity attracts foreign trade
                if (mkt.SecurityRisk < 0.05f && mkt.StorageCapacityUnits >= 5000f)
                {
                    // Port prosperity boost
                    port.BerthCapacity = Math.Min(32, port.BerthCapacity + 1);
                }
            }

            // 3. Price Divergence Under Blockade
            for (int r = 0; r < trade.Routes.Count; r++)
            {
                var route = trade.Routes[r];
                if (route.IsBlockedByWar || !route.IsPassable)
                {
                    var mktA = world.GetMarket(route.OriginNodeId);
                    if (mktA != null && mktA.TryGetRecord(CommodityType.GrainEmmerWheat, out var recA))
                    {
                        if (recA.CurrentStock < 200f)
                        {
                            recA.LastSpotPrice = Math.Min(5.0f, recA.LastSpotPrice * 1.05f);
                            mktA.UpdateRecord(recA);
                        }
                    }

                    var mktB = world.GetMarket(route.DestinationNodeId);
                    if (mktB != null && mktB.TryGetRecord(CommodityType.GrainEmmerWheat, out var recB))
                    {
                        if (recB.CurrentStock < 200f)
                        {
                            recB.LastSpotPrice = Math.Min(5.0f, recB.LastSpotPrice * 1.05f);
                            mktB.UpdateRecord(recB);
                        }
                    }
                }
            }
        }
    }
}
