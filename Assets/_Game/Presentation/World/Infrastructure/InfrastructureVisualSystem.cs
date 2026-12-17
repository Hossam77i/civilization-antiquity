using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.Presentation.Map;
using Game.Presentation.Views;
using Game.Simulation.Trade;
using Game.Simulation.World;

namespace Game.Presentation.World.Infrastructure
{
    /// <summary>
    /// Pure C# presentation system deriving visible road networks, raised flood causeways,
    /// and granary depots from trade logistics and municipal infrastructure state.
    /// </summary>
    public sealed class InfrastructureVisualSystem
    {
        private readonly List<RoadSegmentVisualData> _roads = new(32);
        private readonly List<StorageDepotVisualData> _depots = new(16);

        public IReadOnlyList<RoadSegmentVisualData> Roads => _roads;
        public IReadOnlyList<StorageDepotVisualData> Depots => _depots;

        public void UpdateFromSimulation(SimulationWorld world)
        {
            if (world == null) return;

            var inundation = ReadModelFactory.GetInundationPhase(world.Clock.CurrentDate.Month);
            bool isFloodPeak = inundation == PresentationInundationPhase.PeakInundation;

            // 1. Trade corridor roads
            if (world.Trade != null)
            {
                var routes = world.Trade.Routes;
                while (_roads.Count < routes.Count)
                {
                    _roads.Add(new RoadSegmentVisualData { SegmentId = (uint)(_roads.Count + 1) });
                }

                for (int i = 0; i < routes.Count; i++)
                {
                    var r = routes[i];
                    var road = _roads[i];

                    var posA = MapCoordinateConverter.GetHistoricalSettlementPosition(r.OriginNodeId);
                    var posB = MapCoordinateConverter.GetHistoricalSettlementPosition(r.DestinationNodeId);

                    road.OriginSettlementId = r.OriginNodeId;
                    road.DestinationSettlementId = r.DestinationNodeId;
                    road.StartPoint = posA;
                    road.EndPoint = posB;
                    road.DistanceKm = r.DistanceKm;
                    road.TrafficVolumeTonsPerMonth = r.CurrentThroughputTons * 30f;

                    // Road Tier emerges from throughput and terrain
                    if (road.TrafficVolumeTonsPerMonth > 2000f)
                        road.RoadTier = RoadVisualTier.RoyalPavedHighway;
                    else if (road.TrafficVolumeTonsPerMonth > 500f)
                        road.RoadTier = RoadVisualTier.EngineeredGravelCauseway;
                    else if (r.Terrain == EdgeTerrainType.DesertCaravanTrack)
                        road.RoadTier = RoadVisualTier.DesertCaravanTrack;
                    else
                        road.RoadTier = RoadVisualTier.BeatenClayFootpath;

                    // Flood vulnerability & wear
                    if (isFloodPeak && road.RoadTier < RoadVisualTier.EngineeredGravelCauseway &&
                        posA.Y < 650f && posB.Y < 650f)
                    {
                        road.IsFlooded = true;
                        road.WearCondition = RoadWearCondition.SubmergedByFlood;
                    }
                    else if (r.IsBlockedByWar)
                    {
                        road.IsFlooded = false;
                        road.WearCondition = RoadWearCondition.SeveredByHostilities;
                    }
                    else if (r.InsecurityRisk > 0.40f)
                    {
                        road.IsFlooded = false;
                        road.WearCondition = RoadWearCondition.RutsAndWashouts;
                    }
                    else
                    {
                        road.IsFlooded = false;
                        road.WearCondition = RoadWearCondition.PristineMaintained;
                    }
                }
            }

            // 2. Storage Depots
            _depots.Clear();
            uint depotIndex = 1;
            foreach (var s in world.Settlements)
            {
                var m = world.GetMarket(s.SettlementId);
                float grainStock = 0f;
                if (m != null && m.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec))
                {
                    grainStock = grainRec.CurrentStock;
                }

                _depots.Add(new StorageDepotVisualData
                {
                    DepotId = depotIndex++,
                    SettlementId = s.SettlementId,
                    DepotName = $"{s.Name} Royal Granary Silos",
                    CapacityTons = m?.StorageCapacityUnits ?? 1000f,
                    CurrentStockTons = grainStock
                });
            }
        }
    }
}
