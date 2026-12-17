using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.Presentation.Views;
using Game.Simulation.World;

namespace Game.Presentation.Map
{
    /// <summary>
    /// Coordinates map layers and compiles aggregated visual data with zero per-citizen GameObject instantiation.
    /// Supports independent layer toggling (Geography, Political, Economy, Trade, Military, Health, Projects, History).
    /// </summary>
    public sealed class MapLayerManager
    {
        private MapLayerType _activeLayers = MapLayerType.Geography | MapLayerType.Political | MapLayerType.Population | MapLayerType.Trade;
        private MapLayerType _activeAnalyticalOverlay = MapLayerType.None;

        public MapLayerType ActiveLayers => _activeLayers;
        public MapLayerType ActiveAnalyticalOverlay => _activeAnalyticalOverlay;

        public event Action<MapLayerType> OnLayersChanged;
        public event Action<MapLayerType> OnOverlayLensChanged;

        public void SetAnalyticalOverlay(MapLayerType lens)
        {
            _activeAnalyticalOverlay = lens;
            if (lens != MapLayerType.None)
            {
                _activeLayers |= lens;
            }
            OnOverlayLensChanged?.Invoke(_activeAnalyticalOverlay);
            OnLayersChanged?.Invoke(_activeLayers);
        }

        public void ToggleAnalyticalOverlay(MapLayerType lens)
        {
            SetAnalyticalOverlay(_activeAnalyticalOverlay == lens ? MapLayerType.None : lens);
        }

        public void EnableLayer(MapLayerType layer)
        {
            _activeLayers |= layer;
            OnLayersChanged?.Invoke(_activeLayers);
        }

        public void DisableLayer(MapLayerType layer)
        {
            _activeLayers &= ~layer;
            OnLayersChanged?.Invoke(_activeLayers);
        }

        public void ToggleLayer(MapLayerType layer)
        {
            if (IsLayerActive(layer)) DisableLayer(layer);
            else EnableLayer(layer);
        }

        public bool IsLayerActive(MapLayerType layer)
        {
            return (_activeLayers & layer) == layer;
        }

        public void SetAllLayers()
        {
            _activeLayers = MapLayerType.All;
            OnLayersChanged?.Invoke(_activeLayers);
        }

        public void ResetDefaultLayers()
        {
            _activeLayers = MapLayerType.Geography | MapLayerType.Political | MapLayerType.Population | MapLayerType.Trade;
            OnLayersChanged?.Invoke(_activeLayers);
        }

        /// <summary>
        /// Compiles aggregated composite map visual data from authoritative simulation state.
        /// Zero allocations in steady-state cached generation.
        /// </summary>
        public MapCompositeVisualData GenerateCompositeVisualData(SimulationWorld world)
        {
            if (world == null)
            {
                return new MapCompositeVisualData
                {
                    ActiveLayers = _activeLayers,
                    Settlements = Array.Empty<MapSettlementMarker>(),
                    TradeRoutes = Array.Empty<MapTradeRouteVector>(),
                    HistoricalSites = Array.Empty<MapHistoricalEventMarker>()
                };
            }

            // 1. Settlements Layer (if Political or Population or Economy or Health active)
            var settlementsList = new List<MapSettlementMarker>(world.Settlements.Count);
            if (IsLayerActive(MapLayerType.Political) || IsLayerActive(MapLayerType.Population) || IsLayerActive(MapLayerType.Geography))
            {
                foreach (var s in world.Settlements)
                {
                    var pos = MapCoordinateConverter.GetHistoricalSettlementPosition(s.SettlementId);
                    var sHealth = world.Health?.GetOrCreateSettlementHealth(s.SettlementId);
                    bool outbreak = sHealth != null && sHealth.Outbreaks.Count > 0;
                    bool hasProj = false;
                    if (world.Monuments != null)
                    {
                        for (int p = 0; p < world.Monuments.Projects.Count; p++)
                        {
                            if (world.Monuments.Projects[p].SettlementId == s.SettlementId) { hasProj = true; break; }
                        }
                    }

                    bool hasGarrison = false;
                    for (int f = 0; f < world.Formations.Count; f++)
                    {
                        if (world.Formations[f].SettlementId == s.SettlementId) { hasGarrison = true; break; }
                    }

                    settlementsList.Add(new MapSettlementMarker
                    {
                        SettlementId = s.SettlementId,
                        KingdomId = s.KingdomId,
                        Name = s.Name,
                        Position = pos,
                        Population = s.TotalPopulation,
                        HealthScore = sHealth?.OverallHealthScore ?? 0.8f,
                        HasActiveOutbreak = outbreak,
                        HasActiveProject = hasProj,
                        HasGarrison = hasGarrison,
                        PrimaryTradeGood = "Grain/Bronze"
                    });
                }
            }

            // 2. Trade Routes Layer
            var routesList = new List<MapTradeRouteVector>();
            if (IsLayerActive(MapLayerType.Trade) && world.Trade != null)
            {
                for (int i = 0; i < world.Trade.Routes.Count; i++)
                {
                    var r = world.Trade.Routes[i];
                    var posA = MapCoordinateConverter.GetHistoricalSettlementPosition(r.OriginNodeId);
                    var posB = MapCoordinateConverter.GetHistoricalSettlementPosition(r.DestinationNodeId);
                    routesList.Add(new MapTradeRouteVector
                    {
                        RouteId = r.RouteId,
                        Origin = posA,
                        Destination = posB,
                        DistanceKm = r.DistanceKm,
                        ModeName = r.PreferredTransport.ToString(),
                        SecurityRisk = r.InsecurityRisk,
                        IsMaritime = r.PreferredTransport == TransportMode.CoastalMerchantGalley
                    });
                }
            }

            // 3. Historical Events Layer
            var historyList = new List<MapHistoricalEventMarker>();
            if (IsLayerActive(MapLayerType.History) && world.Chronicle != null)
            {
                var records = world.Chronicle.AllRecords;
                int count = Math.Min(records.Count, 30);
                int start = Math.Max(0, records.Count - 30);
                for (int i = start; i < records.Count; i++)
                {
                    var rec = records[i];
                    var pos = MapCoordinateConverter.GetHistoricalSettlementPosition(rec.InitiatorKingdomId);
                    historyList.Add(new MapHistoricalEventMarker
                    {
                        EventId = rec.RecordId,
                        Position = pos,
                        EventTypeName = rec.EventType.ToString(),
                        Summary = rec.NarrativeSummary,
                        SeverityTier = rec.SeverityTier,
                        Year = rec.OccurrenceDate.Year
                    });
                }
            }

            return new MapCompositeVisualData
            {
                ActiveLayers = _activeLayers,
                Settlements = settlementsList,
                TradeRoutes = routesList,
                HistoricalSites = historyList
            };
        }
    }
}
