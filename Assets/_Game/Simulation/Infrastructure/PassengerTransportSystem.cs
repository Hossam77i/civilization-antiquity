#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class PassengerTransportSystem
    {
        private readonly SimulationWorld _world;
        private readonly Dictionary<uint, PassengerMovementRecord> _movements = new(32);
        private readonly List<PassengerMovementRecord> _movementsList = new(32);
        private uint _nextMovementId = 1;

        public IReadOnlyList<PassengerMovementRecord> Movements => _movementsList;

        public PassengerTransportSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _movements.Clear();
            _movementsList.Clear();
            _nextMovementId = 1;
        }

        public PassengerMovementRecord RegisterPassengerMovement(
            uint originSettlementId,
            uint destSettlementId,
            int passengerCount,
            string purpose,
            float distanceKm,
            float averageSpeedKmh,
            float costPerPerson)
        {
            float travelHours = distanceKm / Math.Max(1.0f, averageSpeedKmh);
            float travelDays = travelHours / 12.0f;

            var movement = new PassengerMovementRecord
            {
                MovementId = _nextMovementId++,
                OriginSettlementId = originSettlementId,
                DestinationSettlementId = destSettlementId,
                PassengerCount = Math.Max(1, passengerCount),
                Purpose = string.IsNullOrWhiteSpace(purpose) ? "Travel" : purpose,
                TravelDays = Math.Max(0.1f, travelDays),
                TransportCostPerPerson = Math.Max(0.01f, costPerPerson),
                IsCompleted = false
            };

            _movements[movement.MovementId] = movement;
            _movementsList.Add(movement);
            return movement;
        }

        public void RegisterExistingMovement(PassengerMovementRecord movement)
        {
            if (movement == null) return;
            if (movement.MovementId >= _nextMovementId)
                _nextMovementId = movement.MovementId + 1;

            _movements[movement.MovementId] = movement;
            _movementsList.Add(movement);
        }

        public bool IsCommutingViable(float distanceKm, float speedKmh)
        {
            // Commuting is physically viable if one-way travel time is <= 1.0 hour
            float oneWayHours = distanceKm / Math.Max(1.0f, speedKmh);
            return oneWayHours <= 1.0f;
        }
    }
}
