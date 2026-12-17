using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.International.Chronicle;
using Game.International.Research;
using Game.Simulation.Chronicle;
using Game.Simulation.Diplomacy;
using Game.Simulation.Trade;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Engines
{
    /// <summary>
    /// Governs daily physical transit of cargo shipments along geographic logistics edges.
    /// Enforces transport mode speeds, escrow/storage reservations, route loss risk,
    /// destination delivery & settlement storage bounds, and payment upon actual arrival.
    /// Free of LINQ allocations.
    /// </summary>
    public sealed class LogisticsEngine
    {
        public const float DefaultDailySpeedKm = 25f;

        public static float GetDailySpeedForMode(TransportMode mode, float fallbackSpeedKm = DefaultDailySpeedKm)
        {
            return mode switch
            {
                TransportMode.NileRiverBarge => 40f,
                TransportMode.NileSailBoat => 48f,
                TransportMode.CoastalMerchantGalley => 60f,
                TransportMode.PackDonkey => 28f,
                TransportMode.OxCart => 22f,
                _ => fallbackSpeedKm
            };
        }

        public int ExecuteDailyTransit(
            IList<ActiveTransitShipment> shipments,
            IDictionary<uint, MarketState> markets,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null,
            float dailySpeedKm = DefaultDailySpeedKm,
            IDictionary<uint, PolityState> polities = null,
            IReadOnlyList<StorageFacility> storageFacilities = null,
            IReadOnlyList<TechnologyState> technologies = null,
            DiplomacyEngine diplomacy = null,
            IDictionary<uint, SettlementState> settlements = null)
        {
            if (shipments == null || markets == null) return 0;

            int deliveriesCompleted = 0;

            for (int i = shipments.Count - 1; i >= 0; i--)
            {
                var shipment = shipments[i];
                if (shipment.IsDelivered || shipment.IsLostOrPlundered)
                {
                    ReleaseDestinationReservation(shipment, storageFacilities);
                    shipments.RemoveAt(i);
                    continue;
                }

                float modeSpeed = dailySpeedKm != DefaultDailySpeedKm
                    ? dailySpeedKm
                    : GetDailySpeedForMode(shipment.Mode, dailySpeedKm);
                bool isMaritime = shipment.Mode == TransportMode.NileRiverBarge ||
                                  shipment.Mode == TransportMode.NileSailBoat ||
                                  shipment.Mode == TransportMode.CoastalMerchantGalley;
                if (isMaritime && technologies != null)
                {
                    modeSpeed *= TechnologyEffectHelper.GetMaritimeTransitMultiplier(technologies, shipment.SenderKingdomId);
                }
                shipment.EdgeTraversedKm += modeSpeed;

                if (shipment.EdgeTraversedKm >= shipment.TargetDistanceKm)
                {
                    // Deterministic partial transit loss under high unescorted route risk
                    float mitigation = Math.Min(0.8f, shipment.EscortSoldiers * 0.04f);
                    float techRiskMult = isMaritime && technologies != null
                        ? TechnologyEffectHelper.GetMaritimeRiskMultiplier(technologies, shipment.SenderKingdomId)
                        : 1.0f;
                    float netRisk = Math.Max(0f, shipment.RouteRisk01 * techRiskMult * (1f - mitigation));
                    if (netRisk > 0.08f && shipment.RemainingCargoQuantity > 0)
                    {
                        shipment.ApplyCasualtyLoss(netRisk * 0.35f);
                    }

                    ReleaseDestinationReservation(shipment, storageFacilities);

                    if (shipment.RemainingCargoQuantity == 0 || shipment.IsLostOrPlundered)
                    {
                        shipment.IsLostOrPlundered = true;
                        chronicle?.RecordEvent(0, InternationalEventType.TradeCaravanDelivered, shipment.SenderKingdomId, 1, 1, currentDate, 2,
                            $"Shipment #{shipment.ShipmentId} ({shipment.Commodity}) was lost to raiders along the frontier route.");
                        shipments.RemoveAt(i);
                        continue;
                    }

                    shipment.IsDelivered = true;
                    deliveriesCompleted++;

                    float qtyDelivered = shipment.RemainingCargoQuantity;
                    uint destSettId = shipment.DestinationSettlementId > 0 ? shipment.DestinationSettlementId : shipment.DestinationMarketId;
                    if (storageFacilities != null && destSettId > 0)
                    {
                        for (int s = 0; s < storageFacilities.Count; s++)
                        {
                            var sf = storageFacilities[s];
                            if (sf.SettlementId == destSettId && sf.IsOperational)
                            {
                                sf.AddStock(shipment.Commodity, qtyDelivered);
                                break;
                            }
                        }
                    }

                    if (markets.TryGetValue(shipment.DestinationMarketId, out var destMarket))
                    {
                        if (destMarket.TryGetRecord(shipment.Commodity, out var rec))
                        {
                            rec.CurrentStock += qtyDelivered;
                            rec.DailySupply += (qtyDelivered / 7f);
                            destMarket.UpdateRecord(rec);
                        }

                        chronicle?.RecordEvent(0, InternationalEventType.TradeCaravanDelivered, shipment.SenderKingdomId, 1, destMarket.TerritoryId, currentDate, 1,
                            $"Trade cargo delivers {qtyDelivered:F0}t of {shipment.Commodity} to {destMarket.Name}.");
                    }

                    if (polities != null && shipment.ExpectedSilverRevenueDeben > 0f &&
                        polities.TryGetValue(shipment.SenderKingdomId, out var senderPolity))
                    {
                        float deliveryFraction = shipment.DispatchedQuantity > 0
                            ? Math.Clamp(qtyDelivered / shipment.DispatchedQuantity, 0f, 1f)
                            : 1f;
                        float treatyBonus = 1.0f;
                        if (diplomacy != null && settlements != null && destSettId > 0 &&
                            settlements.TryGetValue(destSettId, out var destSettlement) &&
                            destSettlement.KingdomId != shipment.SenderKingdomId)
                        {
                            treatyBonus += diplomacy.GetActiveTradeTariffDiscount(shipment.SenderKingdomId, destSettlement.KingdomId);
                        }
                        senderPolity.TreasurySilverDeben += (shipment.ExpectedSilverRevenueDeben * deliveryFraction * treatyBonus);
                    }

                    shipments.RemoveAt(i);
                }
            }

            return deliveriesCompleted;
        }

        private static void ReleaseDestinationReservation(ActiveTransitShipment shipment, IReadOnlyList<StorageFacility> storages)
        {
            if (shipment == null || storages == null) return;
            uint destSettId = shipment.DestinationSettlementId > 0 ? shipment.DestinationSettlementId : shipment.DestinationMarketId;
            for (int s = 0; s < storages.Count; s++)
            {
                if (storages[s].SettlementId == destSettId)
                {
                    storages[s].ReleaseIncomingReservation(shipment.DispatchedQuantity);
                    break;
                }
            }
        }
    }
}
