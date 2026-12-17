#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class FreightTransportSystem
    {
        private readonly SimulationWorld _world;
        private readonly Dictionary<uint, FreightShipmentRecord> _shipments = new(64);
        private readonly List<FreightShipmentRecord> _shipmentsList = new(64);
        private uint _nextShipmentId = 1;

        public IReadOnlyList<FreightShipmentRecord> Shipments => _shipmentsList;

        public FreightTransportSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _shipments.Clear();
            _shipmentsList.Clear();
            _nextShipmentId = 1;
        }

        public FreightShipmentRecord DispatchShipment(
            uint originSettlementId,
            uint destinationSettlementId,
            uint routeId,
            CargoCommodity commodity,
            float quantityTons,
            VehicleCategory transportMode)
        {
            var route = _world.Infrastructure?.Routes?.GetRoute(routeId);
            float lengthKm = route?.LengthKm ?? 20.0f;
            float opCostPerKm = route?.OperatingCostPerTonKm ?? 0.05f;
            float tollRate = route?.TollRatePerTon ?? 0.0f;

            float baseSpeed = transportMode switch
            {
                VehicleCategory.HumanPorter => 4.0f,
                VehicleCategory.PackAnimal => 5.0f,
                VehicleCategory.DraftCartWagon => 6.0f,
                VehicleCategory.RiverBarge => 8.0f,
                VehicleCategory.SailingShip => 14.0f,
                VehicleCategory.SteamLocomotive => 45.0f,
                VehicleCategory.Steamship => 22.0f,
                VehicleCategory.MotorTruck => 65.0f,
                _ => 5.0f
            };

            float effectiveSpeed = Math.Min(route?.EffectiveSpeedKmh ?? baseSpeed, baseSpeed);
            float travelHours = lengthKm / Math.Max(0.5f, effectiveSpeed);
            int travelDays = Math.Max(1, (int)Math.Ceiling(travelHours / 12.0f));

            float freightCost = (lengthKm * opCostPerKm * quantityTons) + (tollRate * quantityTons);

            var shipment = new FreightShipmentRecord
            {
                ShipmentId = _nextShipmentId++,
                OriginSettlementId = originSettlementId,
                DestinationSettlementId = destinationSettlementId,
                CurrentRouteId = routeId,
                Commodity = commodity,
                QuantityTons = quantityTons,
                TransportMode = transportMode,
                DepartureDate = _world.Clock.CurrentDate,
                EstimatedArrivalDate = _world.Clock.CurrentDate.AddDays(travelDays),
                DeliveredQuantityTons = 0f,
                SpoiledLostTons = 0f,
                FreightCostDeben = freightCost,
                IsDelivered = false,
                IsLootedOrDestroyed = false
            };

            _shipments[shipment.ShipmentId] = shipment;
            _shipmentsList.Add(shipment);

            if (route != null)
            {
                route.CurrentDailyLoadTons += quantityTons;
            }

            return shipment;
        }

        public void RegisterExistingShipment(FreightShipmentRecord shipment)
        {
            if (shipment == null) return;
            if (shipment.ShipmentId >= _nextShipmentId)
                _nextShipmentId = shipment.ShipmentId + 1;

            _shipments[shipment.ShipmentId] = shipment;
            _shipmentsList.Add(shipment);
        }

        public FreightShipmentRecord? GetShipment(uint shipmentId)
        {
            _shipments.TryGetValue(shipmentId, out var s);
            return s;
        }

        public void DeliverShipment(FreightShipmentRecord shipment, float spoilageLossRate)
        {
            if (shipment == null || shipment.IsDelivered) return;

            float clampedLossRate = Math.Clamp(spoilageLossRate, 0.0f, 1.0f);
            float lost = shipment.QuantityTons * clampedLossRate;
            float delivered = shipment.QuantityTons - lost;

            // Strict cargo conservation
            shipment.DeliveredQuantityTons = delivered;
            shipment.SpoiledLostTons = lost;
            shipment.IsDelivered = true;

            var route = _world.Infrastructure?.Routes?.GetRoute(shipment.CurrentRouteId);
            if (route != null)
            {
                route.CurrentDailyLoadTons = Math.Max(0f, route.CurrentDailyLoadTons - shipment.QuantityTons);
            }
        }
    }
}
