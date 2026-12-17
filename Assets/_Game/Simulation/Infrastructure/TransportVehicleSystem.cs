#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class TransportVehicleSystem
    {
        private readonly SimulationWorld _world;
        private readonly Dictionary<uint, TransportVehicleFleetRecord> _fleets = new(32);
        private readonly List<TransportVehicleFleetRecord> _fleetsList = new(32);
        private uint _nextFleetId = 1;

        public IReadOnlyList<TransportVehicleFleetRecord> Fleets => _fleetsList;

        public TransportVehicleSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _fleets.Clear();
            _fleetsList.Clear();
            _nextFleetId = 1;
        }

        public TransportVehicleFleetRecord CommissionFleet(
            uint ownerPolityId,
            uint homeSettlementId,
            VehicleCategory category,
            int initialCount)
        {
            float payload = category switch
            {
                VehicleCategory.HumanPorter => 0.035f,
                VehicleCategory.PackAnimal => 0.120f,
                VehicleCategory.DraftCartWagon => 1.200f,
                VehicleCategory.RiverBarge => 60.000f,
                VehicleCategory.SailingShip => 250.000f,
                VehicleCategory.SteamLocomotive => 800.000f,
                VehicleCategory.Steamship => 1500.000f,
                VehicleCategory.MotorTruck => 15.000f,
                _ => 0.100f
            };

            float speed = category switch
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

            string fuelType = category switch
            {
                VehicleCategory.HumanPorter => "GrainRations",
                VehicleCategory.PackAnimal => "PastureFodder",
                VehicleCategory.DraftCartWagon => "OatFodder",
                VehicleCategory.RiverBarge => "ManpowerOrWind",
                VehicleCategory.SailingShip => "WindCurrent",
                VehicleCategory.SteamLocomotive => "CoalAndWater",
                VehicleCategory.Steamship => "CoalBunker",
                VehicleCategory.MotorTruck => "PetroleumDistillate",
                _ => "Fodder"
            };

            var fleet = new TransportVehicleFleetRecord
            {
                FleetId = _nextFleetId++,
                OwnerPolityId = ownerPolityId,
                HomeSettlementId = homeSettlementId,
                Category = category,
                VehicleCount = Math.Max(1, initialCount),
                PayloadCapacityPerUnitTons = payload,
                CruisingSpeedKmh = speed,
                FuelOrFeedType = fuelType,
                DailyFuelPerUnit = category == VehicleCategory.SteamLocomotive ? 2.5f : 0.02f,
                MaintenanceCostPerUnit = 0.005f,
                AverageCondition = 1.0f
            };

            _fleets[fleet.FleetId] = fleet;
            _fleetsList.Add(fleet);
            return fleet;
        }

        public void RegisterExistingFleet(TransportVehicleFleetRecord fleet)
        {
            if (fleet == null) return;
            if (fleet.FleetId >= _nextFleetId)
                _nextFleetId = fleet.FleetId + 1;

            _fleets[fleet.FleetId] = fleet;
            _fleetsList.Add(fleet);
        }

        public TransportVehicleFleetRecord? GetFleet(uint fleetId)
        {
            _fleets.TryGetValue(fleetId, out var f);
            return f;
        }

        public float GetTotalCapacity(uint polityId, VehicleCategory category)
        {
            float total = 0f;
            for (int i = 0; i < _fleetsList.Count; i++)
            {
                var f = _fleetsList[i];
                if (f.OwnerPolityId == polityId && f.Category == category)
                {
                    total += f.TotalPayloadCapacityTons;
                }
            }
            return total;
        }
    }
}
