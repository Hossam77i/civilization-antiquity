using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Time;

namespace Game.Simulation.Engines
{
    /// <summary>
    /// Governs decentralized municipal market equilibrium spot price discovery
    /// and autonomous merchant trade arbitrage across the logistics network.
    /// Strictly enforces zero-allocation loops and rational economic decisions.
    /// </summary>
    public sealed class MarketEngine
    {
        public const float DefaultMinimumMarginDeben = 1.0f;
        public const float DefaultSafetyReserveBuffer = 100f;
        private uint _nextShipmentId = 1;

        public void ExecuteWeeklyPriceDiscovery(IList<MarketState> markets)
        {
            if (markets == null) return;

            for (int i = 0; i < markets.Count; i++)
            {
                markets[i].RecomputeAllSpotPrices();
            }
        }

        /// <summary>
        /// Autonomous merchant arbitrage loop:
        /// Identifies inter-market price differentials, evaluates Landed Cost,
        /// and dispatches trade shipments if and only if expected net margin exceeds the threshold.
        /// Causes market price feedback: origin supply decreases (price rises), destination supply increases (price drops).
        /// </summary>
        public int ExecuteAutonomousTradeArbitrage(
            IList<MarketState> markets,
            IList<ActiveTransitShipment> activeShipments,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null,
            float minMargin = DefaultMinimumMarginDeben,
            float transportCostPerTonKm = 0.01f)
        {
            if (markets == null || markets.Count < 2 || activeShipments == null) return 0;

            int shipmentsDispatched = 0;

            // Audit pair-wise market trade opportunities
            for (int i = 0; i < markets.Count; i++)
            {
                var originMarket = markets[i];
                var originCommodities = originMarket.RegisteredCommodities;

                for (int j = 0; j < markets.Count; j++)
                {
                    if (i == j) continue;
                    var destMarket = markets[j];

                    // Distance between municipal markets (approx 150 km between Nile centers)
                    float distanceKm = Math.Abs((int)originMarket.SettlementId - (int)destMarket.SettlementId) * 150f;
                    if (distanceKm <= 0f) distanceKm = 100f;

                    for (int c = 0; c < originCommodities.Count; c++)
                    {
                        var commodity = originCommodities[c];

                        if (!originMarket.TryGetRecord(commodity, out var originRec)) continue;
                        if (!destMarket.TryGetRecord(commodity, out var destRec)) continue;

                        float availableSurplus = originRec.CurrentStock - DefaultSafetyReserveBuffer;
                        if (availableSurplus <= 20f) continue; // Must have liquid exportable surplus

                        // Landed Cost evaluation
                        var landedCost = LandedCostCalculator.Evaluate(
                            originRec.LastSpotPrice,
                            distanceKm,
                            transportCostPerTonKm,
                            unitWeightKg: 1000f,
                            destMarket.TransactionTaxRate,
                            handlingAndStoragePerUnit: 0.20f,
                            routeLossRiskFactor: destMarket.SecurityRisk);

                        float netMargin = destRec.LastSpotPrice - landedCost.TotalLandedCost;

                        // Rational economic filter: trade occurs IF AND ONLY IF expected net margin is positive and exceeds threshold
                        if (netMargin >= minMargin)
                        {
                            float tradeQty = Math.Min(availableSurplus, 50f);

                            originRec.CurrentStock -= tradeQty;
                            originRec.DailyDemand += (tradeQty / 7f);
                            originMarket.UpdateRecord(originRec);

                            uint shipmentId = _nextShipmentId++;
                            var shipment = new ActiveTransitShipment(
                                shipmentId,
                                1, // Contract Id
                                TransportMode.PackDonkey,
                                originMarket.MarketId,
                                destMarket.MarketId,
                                commodity,
                                (uint)tradeQty,
                                1, // Initial Edge ID
                                currentDate,
                                5, // Escort soldiers
                                2.0f)
                            {
                                TargetDistanceKm = distanceKm,
                                OriginSettlementId = originMarket.SettlementId,
                                DestinationSettlementId = destMarket.SettlementId,
                                SenderKingdomId = 1
                            };

                            activeShipments.Add(shipment);
                            shipmentsDispatched++;

                            chronicle?.RecordEvent(0, InternationalEventType.TradeCaravanDispatched, 1, 1, destMarket.TerritoryId, currentDate, 1,
                                $"Merchant caravan dispatches {tradeQty} tons of {commodity} from {originMarket.Name} to {destMarket.Name} (Expected Margin: {Math.Round(netMargin, 2)} Deben/ton).");
                        }
                    }
                }
            }

            return shipmentsDispatched;
        }
    }
}
