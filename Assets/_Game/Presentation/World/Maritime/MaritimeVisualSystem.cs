using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.Presentation.Map;
using Game.Simulation.Trade;
using Game.Simulation.World;

namespace Game.Presentation.World.Maritime
{
    /// <summary>
    /// Pure C# presentation system translating simulation trade ports, maritime routes,
    /// river barges, and coastal merchant vessels into visual maritime models.
    /// Strictly maintains zero GameObject instantiation.
    /// </summary>
    public sealed class MaritimeVisualSystem
    {
        private readonly List<PortVisualData> _ports = new(16);
        private readonly List<VesselVisualData> _vessels = new(32);
        private float _animationPhase = 0f;
        private int _activeShipmentCount = 0;

        public IReadOnlyList<PortVisualData> Ports => _ports;
        public IReadOnlyList<VesselVisualData> Vessels => _vessels;

        public void UpdateContinuous(float deltaTime)
        {
            _animationPhase = (_animationPhase + (deltaTime * 0.05f)) % 1.0f;
            for (int i = _activeShipmentCount; i < _vessels.Count; i++)
            {
                var v = _vessels[i];
                v.Progress01 = (_animationPhase + (i * 0.25f)) % 1.0f;
            }
        }

        public void UpdateFromSimulation(SimulationWorld world, float deltaTime)
        {
            if (world == null) return;

            UpdateContinuous(deltaTime);

            // 1. Ports
            if (world.Trade != null)
            {
                var ports = world.Trade.Ports;
                while (_ports.Count < ports.Count)
                {
                    _ports.Add(new PortVisualData());
                }
                while (_ports.Count > ports.Count)
                {
                    _ports.RemoveAt(_ports.Count - 1);
                }

                for (int i = 0; i < ports.Count; i++)
                {
                    var p = ports[i];
                    var pos = MapCoordinateConverter.GetHistoricalSettlementPosition(p.SettlementId);

                    var tier = p.Tier switch
                    {
                        PortQualityTier.NaturalShelteredBay => PortFacilityTier.RiverbankLandingStage,
                        PortQualityTier.RiverEstuaryWharf => PortFacilityTier.StoneQuayHarbor,
                        PortQualityTier.EngineeredBreakwaterHarbor => PortFacilityTier.MajorEntrepôtBasin,
                        PortQualityTier.DeepWaterPortComplex => PortFacilityTier.ImperialNavalArsenal,
                        _ => PortFacilityTier.RiverbankLandingStage
                    };

                    var pv = _ports[i];
                    pv.PortId = p.PortId;
                    pv.SettlementId = p.SettlementId;
                    pv.Name = p.Name;
                    pv.Position = new MapPoint2D(pos.X - 10f, pos.Y + 15f);
                    pv.FacilityTier = tier;
                    pv.BerthCapacity = p.BerthCapacity;
                    pv.DockedShipsCount = Math.Max(1, (int)(p.BerthCapacity * 0.40f));
                    pv.MonthlyCargoThroughputTons = p.TotalTonnageHandled;
                    pv.IsBlockaded = p.IsBlockaded;
                }

                // 2. Active physical cargo shipments take visual priority along routes, supplemented by route patrols
                var routes = world.Trade.Routes;
                var shipments = world.ActiveShipments;
                _activeShipmentCount = shipments.Count;
                int totalVessels = shipments.Count + routes.Count;
                while (_vessels.Count < totalVessels)
                {
                    _vessels.Add(new VesselVisualData { VesselId = (uint)(_vessels.Count + 1) });
                }
                while (_vessels.Count > totalVessels)
                {
                    _vessels.RemoveAt(_vessels.Count - 1);
                }

                for (int i = 0; i < shipments.Count; i++)
                {
                    var sh = shipments[i];
                    var v = _vessels[i];
                    uint origId = sh.OriginSettlementId > 0 ? sh.OriginSettlementId : sh.OriginMarketId;
                    uint destId = sh.DestinationSettlementId > 0 ? sh.DestinationSettlementId : sh.DestinationMarketId;
                    var posA = MapCoordinateConverter.GetHistoricalSettlementPosition(origId);
                    var posB = MapCoordinateConverter.GetHistoricalSettlementPosition(destId);

                    v.RouteId = sh.ShipmentId;
                    v.Progress01 = sh.Progress01;
                    v.CurrentPosition = new MapPoint2D(
                        posA.X + ((posB.X - posA.X) * v.Progress01),
                        posA.Y + ((posB.Y - posA.Y) * v.Progress01));
                    v.Destination = posB;
                    v.PrimaryCargo = sh.Commodity;
                    v.VesselType = sh.Mode switch
                    {
                        TransportMode.CoastalMerchantGalley => VesselVisualType.PhoenicianBiremeGalley,
                        TransportMode.NileRiverBarge => VesselVisualType.RiverineGrainBarge,
                        TransportMode.NileSailBoat => VesselVisualType.RoyalPharaonicBarge,
                        _ => VesselVisualType.NilePapyrusFishingSkiff
                    };
                    v.IsUnderPirateAttack = sh.RouteRisk01 > 0.35f;
                }

                for (int rIdx = 0; rIdx < routes.Count; rIdx++)
                {
                    var r = routes[rIdx];
                    var v = _vessels[shipments.Count + rIdx];

                    var posA = MapCoordinateConverter.GetHistoricalSettlementPosition(r.OriginNodeId);
                    var posB = MapCoordinateConverter.GetHistoricalSettlementPosition(r.DestinationNodeId);

                    v.RouteId = r.RouteId;
                    v.Progress01 = (_animationPhase + (rIdx * 0.25f)) % 1.0f;
                    v.CurrentPosition = new MapPoint2D(
                        posA.X + ((posB.X - posA.X) * v.Progress01),
                        posA.Y + ((posB.Y - posA.Y) * v.Progress01));
                    v.Destination = posB;
                    v.PrimaryCargo = r.Terrain == EdgeTerrainType.OpenSeaLane ? CommodityType.CedarTimber : CommodityType.GrainEmmerWheat;

                    v.VesselType = r.Terrain switch
                    {
                        EdgeTerrainType.OpenSeaLane or EdgeTerrainType.CoastalSeaLane => VesselVisualType.CoastalCedarTrader,
                        EdgeTerrainType.RiverWaterway => VesselVisualType.RiverineGrainBarge,
                        _ => VesselVisualType.NilePapyrusFishingSkiff
                    };

                    v.IsUnderPirateAttack = r.InsecurityRisk > 0.50f;
                }
            }
        }
    }
}
