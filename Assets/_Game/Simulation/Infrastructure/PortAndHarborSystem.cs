#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class PortAndHarborSystem
    {
        private readonly SimulationWorld _world;
        private readonly Dictionary<uint, PortFacilityRecord> _ports = new(16);
        private readonly List<PortFacilityRecord> _portsList = new(16);
        private readonly Dictionary<uint, uint> _portBySettlement = new(16);
        private uint _nextPortId = 1;

        public IReadOnlyList<PortFacilityRecord> Ports => _portsList;

        public PortAndHarborSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _ports.Clear();
            _portsList.Clear();
            _portBySettlement.Clear();
            _nextPortId = 1;
        }

        public PortFacilityRecord EstablishPort(
            uint settlementId,
            string name,
            PortScale scale,
            float quayLengthMeters,
            float draftDepthMeters,
            float warehouseCapacityTons)
        {
            float monthlyThroughput = scale switch
            {
                PortScale.MinorRiverLanding => 500.0f,
                PortScale.RiverPort => 3000.0f,
                PortScale.CoastalHarbor => 12000.0f,
                PortScale.DeepwaterPort => 45000.0f,
                PortScale.MajorCommercialTerminal => 150000.0f,
                _ => 1000.0f
            };

            var port = new PortFacilityRecord
            {
                PortId = _nextPortId++,
                SettlementId = settlementId,
                Name = string.IsNullOrWhiteSpace(name) ? $"Port of Settlement {settlementId}" : name,
                Scale = scale,
                QuayLengthMeters = Math.Max(20.0f, quayLengthMeters),
                DraftDepthMeters = Math.Max(1.5f, draftDepthMeters),
                AnchorageAreaSqKm = (int)scale * 1.5f + 0.5f,
                MonthlyThroughputCapacityTons = monthlyThroughput,
                WarehouseCapacityTons = Math.Max(100.0f, warehouseCapacityTons),
                CustomsThroughputTonsPerDay = monthlyThroughput / 30.0f,
                CraneMechanizationLevel = 0.0f,
                PhysicalCondition = 1.0f,
                HarborDuesPerTon = 0.015f
            };

            _ports[port.PortId] = port;
            _portsList.Add(port);
            _portBySettlement[settlementId] = port.PortId;

            return port;
        }

        public void RegisterExistingPort(PortFacilityRecord port)
        {
            if (port == null) return;
            if (port.PortId >= _nextPortId)
                _nextPortId = port.PortId + 1;

            _ports[port.PortId] = port;
            _portsList.Add(port);
            _portBySettlement[port.SettlementId] = port.PortId;
        }

        public PortFacilityRecord? GetPort(uint portId)
        {
            _ports.TryGetValue(portId, out var p);
            return p;
        }

        public PortFacilityRecord? GetPortBySettlement(uint settlementId)
        {
            if (_portBySettlement.TryGetValue(settlementId, out var portId))
                return GetPort(portId);
            return null;
        }

        public void ProcessMonthlyPortThroughput(PortFacilityRecord port, float monthlyCargoTons)
        {
            if (port == null) return;

            port.CurrentMonthlyLoadTons = monthlyCargoTons;
            float utilization = monthlyCargoTons / Math.Max(1.0f, port.MonthlyThroughputCapacityTons);

            if (utilization > 1.0f)
            {
                // Quadratic congestion penalty beyond 100% capacity
                float excess = utilization - 1.0f;
                port.CongestionFactor = Math.Min(3.0f, excess * excess * 2.0f);
            }
            else
            {
                port.CongestionFactor = 0.0f;
            }

            // Wear
            float wear = 0.002f * (1.0f + utilization);
            port.PhysicalCondition = Math.Max(0.10f, port.PhysicalCondition - wear);
        }

        public void ExpandPort(PortFacilityRecord port, PortScale targetScale, float addedQuayMeters, float addedWarehouseTons)
        {
            if (port == null) return;
            if (targetScale > port.Scale)
                port.Scale = targetScale;

            port.QuayLengthMeters += addedQuayMeters;
            port.WarehouseCapacityTons += addedWarehouseTons;
            port.MonthlyThroughputCapacityTons *= 1.5f;
            port.CustomsThroughputTonsPerDay = port.MonthlyThroughputCapacityTons / 30.0f;
            port.PhysicalCondition = 1.0f;
        }
    }
}
