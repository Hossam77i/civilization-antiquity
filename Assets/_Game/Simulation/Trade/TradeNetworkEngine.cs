using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Simulation.Diplomacy;
using Game.Simulation.Engines;
using Game.Simulation.Government;
using Game.Simulation.Health;
using Game.Simulation.Politics;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Trade
{
    /// <summary>
    /// Master coordinator for regional and global trade networks, physical logistics,
    /// maritime shipping, storage facilities, customs taxation, and merchant arbitrage.
    /// Operates without monolithic trade power scalars; trade emerges causally from
    /// supply, demand, physical transport constraints, tariffs, and security.
    /// Allocation-free in steady-state execution.
    /// </summary>
    public sealed class TradeNetworkEngine
    {
        // Core Storage Lists
        private readonly List<TradeNode> _nodes = new(32);
        private readonly List<TradeRoute> _routes = new(64);
        private readonly List<StorageFacility> _storages = new(16);
        private readonly List<PortFacility> _ports = new(16);
        private readonly List<CustomsBorderPost> _customsPosts = new(16);
        private readonly List<MerchantCompany> _merchants = new(16);
        private readonly List<TradeCargo> _cargos = new(64);
        private readonly Stack<TradeCargo> _cargoPool = new(64);

        // ID Generators
        private uint _nextNodeId = 1;
        private uint _nextRouteId = 1;
        private uint _nextStorageId = 1;
        private uint _nextPortId = 1;
        private uint _nextCustomsId = 1;
        private uint _nextMerchantId = 1;
        private uint _nextCargoId = 1;

        #region Public Accessors

        public IReadOnlyList<TradeNode> Nodes => _nodes;
        public IReadOnlyList<TradeRoute> Routes => _routes;
        public IReadOnlyList<StorageFacility> Storages => _storages;
        public IReadOnlyList<PortFacility> Ports => _ports;
        public IReadOnlyList<CustomsBorderPost> CustomsPosts => _customsPosts;
        public IReadOnlyList<MerchantCompany> Merchants => _merchants;
        public IReadOnlyList<TradeCargo> Cargos => _cargos;

        public uint NextNodeId { get => _nextNodeId; set => _nextNodeId = value; }
        public uint NextRouteId { get => _nextRouteId; set => _nextRouteId = value; }
        public uint NextStorageId { get => _nextStorageId; set => _nextStorageId = value; }
        public uint NextPortId { get => _nextPortId; set => _nextPortId = value; }
        public uint NextCustomsId { get => _nextCustomsId; set => _nextCustomsId = value; }
        public uint NextMerchantId { get => _nextMerchantId; set => _nextMerchantId = value; }
        public uint NextCargoId { get => _nextCargoId; set => _nextCargoId = value; }

        #endregion

        #region Registration & Entity Management

        public TradeNode RegisterNode(
            TradeNodeType type,
            uint settlementId,
            ushort territoryId,
            string name,
            float x = 0f,
            float y = 0f,
            bool isChokepoint = false,
            ChokepointType chokepoint = ChokepointType.None)
        {
            var node = new TradeNode(_nextNodeId++, type, settlementId, territoryId, name, x, y, isChokepoint, chokepoint);
            _nodes.Add(node);
            return node;
        }

        public TradeRoute RegisterRoute(
            uint originNodeId,
            uint destNodeId,
            float distanceKm,
            EdgeTerrainType terrain,
            TransportMode preferredTransport,
            float speedKmPerDay,
            float costPerTonKm,
            float insecurityRisk = 0.05f,
            float dailyCapacityTons = 200f)
        {
            var route = new TradeRoute(_nextRouteId++, originNodeId, destNodeId, distanceKm, terrain, preferredTransport, speedKmPerDay, costPerTonKm, insecurityRisk, dailyCapacityTons);
            _routes.Add(route);
            return route;
        }

        public StorageFacility RegisterStorage(
            uint settlementId,
            uint kingdomId,
            string name,
            StorageFacilityType type,
            float capacityTons,
            float spoilageProtection = 0.50f,
            float maintenanceDeben = 10f)
        {
            var storage = new StorageFacility(_nextStorageId++, settlementId, kingdomId, name, type, capacityTons, spoilageProtection, maintenanceDeben);
            _storages.Add(storage);
            return storage;
        }

        public PortFacility RegisterPort(
            uint settlementId,
            uint kingdomId,
            string name,
            PortQualityTier tier,
            int berthCapacity,
            float dailyThroughputTons,
            float warehouseCapacityTons = 500f,
            bool hasShipyard = false,
            float navalSecurity = 0.50f)
        {
            var port = new PortFacility(_nextPortId++, settlementId, kingdomId, name, tier, berthCapacity, dailyThroughputTons, warehouseCapacityTons, hasShipyard, navalSecurity);
            _ports.Add(port);
            return port;
        }

        public CustomsBorderPost RegisterCustomsPost(
            ushort territoryId,
            uint kingdomId,
            string name,
            float tariffRate = 0.10f,
            float transitTollPerTon = 0.50f,
            float strictness = 0.50f,
            float corruption = 0.10f)
        {
            var post = new CustomsBorderPost(_nextCustomsId++, territoryId, kingdomId, name, tariffRate, transitTollPerTon, strictness, corruption);
            _customsPosts.Add(post);
            return post;
        }

        public MerchantCompany RegisterMerchantCompany(
            uint homeSettlementId,
            uint homeKingdomId,
            string name,
            float initialCapitalDeben = 500f,
            float riskTolerance = 0.50f,
            CommodityType preferredCommodity = CommodityType.GrainEmmerWheat)
        {
            var comp = new MerchantCompany(_nextMerchantId++, homeSettlementId, homeKingdomId, name, initialCapitalDeben, riskTolerance, preferredCommodity);
            _merchants.Add(comp);
            return comp;
        }

        public TradeCargo DispatchCargo(
            uint ownerCompanyId,
            CommodityType commodity,
            float quantityTons,
            uint originNodeId,
            uint destNodeId,
            uint routeId,
            float targetDistanceKm,
            TransportMode mode,
            bool isSmuggled = false,
            ushort escortSoldiers = 0,
            HistoricalDate date = default,
            SimulationChronicle chronicle = null)
        {
            TradeCargo cargo;
            if (_cargoPool.Count > 0)
            {
                cargo = _cargoPool.Pop();
                cargo.Reset(_nextCargoId++, ownerCompanyId, commodity, quantityTons, originNodeId, destNodeId, routeId, targetDistanceKm, mode, isSmuggled, escortSoldiers);
            }
            else
            {
                cargo = new TradeCargo(_nextCargoId++, ownerCompanyId, commodity, quantityTons, originNodeId, destNodeId, routeId, targetDistanceKm, mode, isSmuggled, escortSoldiers);
            }
            _cargos.Add(cargo);

            chronicle?.RecordEvent(
                0,
                isSmuggled ? InternationalEventType.SmugglingOperationDetected : InternationalEventType.CaravanDispatched,
                ownerCompanyId,
                destNodeId,
                0,
                date,
                1,
                $"Dispatched shipment #{cargo.CargoId} of {quantityTons:F0} tons of {commodity} towards Node #{destNodeId}");

            return cargo;
        }

        public TradeRoute FindRoute(uint routeId)
        {
            for (int i = 0; i < _routes.Count; i++)
            {
                if (_routes[i].RouteId == routeId) return _routes[i];
            }
            return null;
        }

        public PortFacility FindPort(uint portId)
        {
            for (int i = 0; i < _ports.Count; i++)
            {
                if (_ports[i].PortId == portId) return _ports[i];
            }
            return null;
        }

        public StorageFacility FindStorage(uint facilityId)
        {
            for (int i = 0; i < _storages.Count; i++)
            {
                if (_storages[i].FacilityId == facilityId) return _storages[i];
            }
            return null;
        }

        public CustomsBorderPost FindCustomsPost(uint postId)
        {
            for (int i = 0; i < _customsPosts.Count; i++)
            {
                if (_customsPosts[i].PostId == postId) return _customsPosts[i];
            }
            return null;
        }

        #endregion

        #region Simulation Steps

        /// <summary>
        /// Daily step: advances physical cargo transit along routes, applies transit spoilage,
        /// and handles deliveries into destination markets/storages.
        /// Zero allocations.
        /// </summary>
        public void StepDaily(
            HistoricalDate currentDate,
            Dictionary<uint, MarketState> markets,
            Dictionary<uint, SettlementState> settlements,
            Dictionary<uint, PolityState> polities,
            HealthEngine health,
            SimulationChronicle chronicle,
            IRandomStream random)
        {
            for (int i = _cargos.Count - 1; i >= 0; i--)
            {
                var cargo = _cargos[i];
                if (cargo.Status != TradeCargoStatus.InTransit)
                {
                    _cargos.RemoveAt(i);
                    _cargoPool.Push(cargo);
                    continue;
                }

                // Check route conditions
                var route = FindRoute(cargo.CurrentRouteId);
                float speed = route?.BaseSpeedKmPerDay ?? 25f;

                // River upstream vs downstream modifier
                if (route != null && route.Terrain == EdgeTerrainType.RiverWaterway)
                {
                    // Downstream is faster; upstream requires towing/rowing against current
                    if (cargo.OriginNodeId < cargo.DestinationNodeId)
                        speed *= 1.30f;
                    else
                        speed *= 0.70f;
                }

                // Advance transit
                if (cargo.StepDaily(speed))
                {
                    // Arrived at destination! Deliver cargo
                    ResolveCargoDelivery(cargo, markets, settlements, polities, health, chronicle, currentDate);
                    _cargos.RemoveAt(i);
                    _cargoPool.Push(cargo);
                }
                else if (cargo.Status == TradeCargoStatus.Spoiled || cargo.Status == TradeCargoStatus.Plundered)
                {
                    _cargos.RemoveAt(i);
                    _cargoPool.Push(cargo);
                }
            }
        }

        private void ResolveCargoDelivery(
            TradeCargo cargo,
            Dictionary<uint, MarketState> markets,
            Dictionary<uint, SettlementState> settlements,
            Dictionary<uint, PolityState> polities,
            HealthEngine health,
            SimulationChronicle chronicle,
            HistoricalDate date)
        {
            // Deliver into destination market
            if (markets != null && markets.TryGetValue(cargo.DestinationNodeId, out var destMarket))
            {
                uint destKingdomId = (settlements != null && settlements.TryGetValue(destMarket.SettlementId, out var s)) ? s.KingdomId : (uint)destMarket.SettlementId;

                if (destMarket.TryGetRecord(cargo.Commodity, out var rec))
                {
                    rec.CurrentStock += cargo.QuantityTons;
                    destMarket.UpdateRecord(rec);
                }

                // Update Port throughput if destination is a port
                for (int p = 0; p < _ports.Count; p++)
                {
                    if (_ports[p].SettlementId == destMarket.SettlementId)
                    {
                        _ports[p].ProcessTonnage(cargo.QuantityTons);
                        break;
                    }
                }

                // Health exposure: foreign trade can transmit disease if origin was infected
                if (health != null && cargo.OriginNodeId != cargo.DestinationNodeId)
                {
                    var originHealth = health.GetOrCreateSettlementHealth(cargo.OriginNodeId);
                    if (originHealth != null && originHealth.Outbreaks.Count > 0)
                    {
                        var destHealth = health.GetOrCreateSettlementHealth(destMarket.SettlementId);
                        if (destHealth != null)
                        {
                            health.DeclareOutbreak(destMarket.SettlementId, 99, 25);
                            chronicle?.RecordEvent(
                                0,
                                InternationalEventType.EpidemicSpread,
                                cargo.OriginNodeId,
                                destKingdomId,
                                destMarket.TerritoryId,
                                date,
                                2,
                                $"Trade shipment from infected node #{cargo.OriginNodeId} triggered epidemic in {destMarket.Name}");
                        }
                    }
                }

                chronicle?.RecordEvent(
                    0,
                    InternationalEventType.TradeCaravanDelivered,
                    cargo.OwnerCompanyId,
                    destMarket.MarketId,
                    destMarket.TerritoryId,
                    date,
                    1,
                    $"Shipment #{cargo.CargoId} delivered {cargo.QuantityTons:F0} tons of {cargo.Commodity} to {destMarket.Name}");
            }
        }

        /// <summary>
        /// Weekly step: decentralized merchant arbitrage, customs inspections, smuggling,
        /// and storage facility spoilage.
        /// Zero allocations.
        /// </summary>
        public void StepWeekly(
            HistoricalDate currentDate,
            IList<MarketState> marketsList,
            Dictionary<uint, MarketState> marketsMap,
            Dictionary<uint, SettlementState> settlements,
            Dictionary<uint, PolityState> polities,
            DiplomacyEngine diplomacy,
            PoliticsEngine politics,
            SimulationChronicle chronicle,
            IRandomStream random)
        {
            // 1. Spoilage in Storage Facilities
            for (int s = 0; s < _storages.Count; s++)
            {
                float spoiledTons = _storages[s].ApplyWeeklySpoilage();
                if (spoiledTons > 1.0f && chronicle != null)
                {
                    chronicle.RecordEvent(
                        0,
                        InternationalEventType.CargoSpoilageRecorded,
                        _storages[s].KingdomId,
                        _storages[s].SettlementId,
                        0,
                        currentDate,
                        1,
                        $"{spoiledTons:F1} tons spoiled in {_storages[s].Name}");
                }
            }

            // 2. Merchant Company Belief Decay
            for (int m = 0; m < _merchants.Count; m++)
            {
                _merchants[m].StepWeekly(7);
            }

            // 3. Decentralized Merchant Arbitrage Loop
            ExecuteMerchantArbitrage(marketsList, settlements, polities, diplomacy, politics, chronicle, random, currentDate);
        }

        private void ExecuteMerchantArbitrage(
            IList<MarketState> marketsList,
            Dictionary<uint, SettlementState> settlements,
            Dictionary<uint, PolityState> polities,
            DiplomacyEngine diplomacy,
            PoliticsEngine politics,
            SimulationChronicle chronicle,
            IRandomStream random,
            HistoricalDate currentDate)
        {
            if (marketsList == null || marketsList.Count < 2) return;

            for (int i = 0; i < marketsList.Count; i++)
            {
                var originMarket = marketsList[i];
                var originCommodities = originMarket.RegisteredCommodities;
                uint originKingdomId = (settlements != null && settlements.TryGetValue(originMarket.SettlementId, out var os)) ? os.KingdomId : (uint)originMarket.SettlementId;

                for (int j = 0; j < marketsList.Count; j++)
                {
                    if (i == j) continue;
                    var destMarket = marketsList[j];
                    uint destKingdomId = (settlements != null && settlements.TryGetValue(destMarket.SettlementId, out var ds)) ? ds.KingdomId : (uint)destMarket.SettlementId;

                    // Find connected route
                    TradeRoute selectedRoute = null;
                    for (int r = 0; r < _routes.Count; r++)
                    {
                        var route = _routes[r];
                        if (route.IsOpen && route.OriginNodeId == originMarket.MarketId && route.DestinationNodeId == destMarket.MarketId)
                        {
                            selectedRoute = route;
                            break;
                        }
                    }

                    if (selectedRoute == null) continue;

                    // Check diplomatic status (war/embargo)
                    if (diplomacy != null)
                    {
                        var rel = diplomacy.FindRelationship(originKingdomId, destKingdomId);
                        if (rel != null && rel.AtWar) continue; // War blocks legal commerce
                    }

                    float distanceKm = selectedRoute.DistanceKm;
                    if (distanceKm <= 0f) distanceKm = 100f;

                    // Customs Tariff & Embargo
                    float tariffRate = destMarket.TransactionTaxRate;
                    CustomsBorderPost customsPost = null;
                    for (int cp = 0; cp < _customsPosts.Count; cp++)
                    {
                        if (_customsPosts[cp].KingdomId == destKingdomId)
                        {
                            customsPost = _customsPosts[cp];
                            tariffRate = customsPost.TariffRate;
                            break;
                        }
                    }

                    // Check if bilateral trade treaty provides tariff exemption
                    if (diplomacy != null)
                    {
                        for (int t = 0; t < diplomacy.Treaties.Count; t++)
                        {
                            var treaty = diplomacy.Treaties[t];
                            if (treaty.IsActive && treaty.TradeTariffExemption > 0f &&
                                treaty.IsParty(originKingdomId) && treaty.IsParty(destKingdomId))
                            {
                                tariffRate = Math.Max(0f, tariffRate * (1.0f - treaty.TradeTariffExemption));
                                break;
                            }
                        }
                    }

                    for (int c = 0; c < originCommodities.Count; c++)
                    {
                        var commodity = originCommodities[c];
                        if (!originMarket.TryGetRecord(commodity, out var originRec)) continue;
                        if (!destMarket.TryGetRecord(commodity, out var destRec)) continue;

                        float availableSurplus = originRec.CurrentStock - 100f; // Safety buffer
                        if (availableSurplus <= 20f) continue;

                        float costPerTonKm = selectedRoute?.CostPerTonKm ?? 0.015f;
                        float routeRisk = selectedRoute?.InsecurityRisk ?? destMarket.SecurityRisk;

                        // Landed Cost evaluation
                        var landedCost = LandedCostCalculator.Evaluate(
                            originRec.LastSpotPrice,
                            distanceKm,
                            costPerTonKm,
                            unitWeightKg: 1000f,
                            tariffRate,
                            handlingAndStoragePerUnit: 0.20f,
                            routeLossRiskFactor: routeRisk);

                        float netMargin = destRec.LastSpotPrice - landedCost.TotalLandedCost;

                        // Rational economic filter
                        if (netMargin >= 1.0f)
                        {
                            float tradeQty = Math.Min(availableSurplus, 50f);

                            // Smuggling decision: if tariff is punitive (>25%), merchants with high risk tolerance attempt smuggling
                            bool attemptSmuggle = tariffRate > 0.25f && (random?.NextFloat() < 0.40f);
                            float tariffAssessed = 0f;
                            bool intercepted = false;
                            float bribePaid = 0f;

                            if (customsPost != null)
                            {
                                float estVal = tradeQty * originRec.LastSpotPrice;
                                bool cleared = customsPost.EvaluateCargo(commodity, tradeQty, estVal, attemptSmuggle, random, out tariffAssessed, out intercepted, out bribePaid);

                                if (intercepted)
                                {
                                    // Contraband seized! Merchant loses goods
                                    originRec.CurrentStock -= tradeQty;
                                    originMarket.UpdateRecord(originRec);

                                    chronicle?.RecordEvent(
                                        0,
                                        InternationalEventType.SmuggledContrabandSeized,
                                        destKingdomId,
                                        originKingdomId,
                                        customsPost.TerritoryId,
                                        currentDate,
                                        2,
                                        $"Customs post {customsPost.Name} seized {tradeQty:F0} tons of smuggled {commodity}");
                                    continue;
                                }

                                if (tariffAssessed > 0f && polities != null && polities.TryGetValue(destKingdomId, out var destPolity))
                                {
                                    destPolity.TreasurySilverDeben += tariffAssessed;
                                }
                            }

                            // Displace inventory from origin market
                            originRec.CurrentStock -= tradeQty;
                            originRec.DailyDemand += (tradeQty / 7f);
                            originMarket.UpdateRecord(originRec);

                            // Dispatch physical cargo
                            var mode = selectedRoute?.PreferredTransport ?? TransportMode.PackDonkey;
                            DispatchCargo(1, commodity, tradeQty, originMarket.MarketId, destMarket.MarketId, selectedRoute?.RouteId ?? 1, distanceKm, mode, attemptSmuggle, 0, currentDate, chronicle);

                            // Update merchant company profits and beliefs
                            if (_merchants.Count > 0)
                            {
                                var comp = _merchants[0];
                                comp.RecordProfit(netMargin * tradeQty * 0.50f);
                                comp.UpdatePriceObservation(destMarket.MarketId, commodity, destRec.LastSpotPrice);
                            }

                            // Political feedback: merchant wealth increases Mercantile Traders social group satisfaction
                            if (politics != null)
                            {
                                var originPolState = politics.GetPolityPolitics(originKingdomId);
                                var merchantGroup = originPolState?.GetSocialGroup(SocialGroupType.MercantileTraders);
                                if (merchantGroup != null)
                                {
                                    merchantGroup.WealthSilverDeben += (netMargin * tradeQty * 0.20f);
                                    merchantGroup.Satisfaction = Math.Min(1.0f, merchantGroup.Satisfaction + 0.005f);
                                }
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Monthly step: processes storage maintenance, port development, and trade hub emergence.
        /// Zero allocations.
        /// </summary>
        public void StepMonthly(
            HistoricalDate currentDate,
            Dictionary<uint, PolityState> polities,
            SimulationChronicle chronicle)
        {
            // 1. Port Development & Upgrades
            for (int p = 0; p < _ports.Count; p++)
            {
                var port = _ports[p];
                if (port.TotalTonnageHandled > 2000f && !port.IsBlockaded)
                {
                    port.DevelopPort(50f);
                }
            }

            // 2. Storage Maintenance Fees
            for (int s = 0; s < _storages.Count; s++)
            {
                var storage = _storages[s];
                if (storage.IsOperational && storage.MaintenanceCostDeben > 0f && polities != null)
                {
                    if (polities.TryGetValue(storage.KingdomId, out var polity))
                    {
                        if (polity.TreasurySilverDeben >= storage.MaintenanceCostDeben)
                        {
                            polity.TreasurySilverDeben -= storage.MaintenanceCostDeben;
                        }
                        else
                        {
                            storage.IsOperational = false; // Closed due to budget shortfall
                        }
                    }
                }
                else if (!storage.IsOperational && storage.MaintenanceCostDeben > 0f && polities != null)
                {
                    if (polities.TryGetValue(storage.KingdomId, out var polity) &&
                        polity.TreasurySilverDeben >= storage.MaintenanceCostDeben * 2f)
                    {
                        polity.TreasurySilverDeben -= storage.MaintenanceCostDeben;
                        storage.IsOperational = true; // Re-open once treasury recovers
                    }
                }
            }
        }

        #endregion

        #region Reset

        public void ClearAll()
        {
            _nodes.Clear();
            _routes.Clear();
            _storages.Clear();
            _ports.Clear();
            _customsPosts.Clear();
            _merchants.Clear();
            _cargos.Clear();
            _cargoPool.Clear();

            _nextNodeId = 1;
            _nextRouteId = 1;
            _nextStorageId = 1;
            _nextPortId = 1;
            _nextCustomsId = 1;
            _nextMerchantId = 1;
            _nextCargoId = 1;
        }

        #endregion

        #region Restore Helpers

        public void RestoreNode(TradeNode node)
        {
            if (node != null) _nodes.Add(node);
        }

        public void RestoreRoute(TradeRoute route)
        {
            if (route != null) _routes.Add(route);
        }

        public void RestoreStorage(StorageFacility storage)
        {
            if (storage != null) _storages.Add(storage);
        }

        public void RestorePort(PortFacility port)
        {
            if (port != null) _ports.Add(port);
        }

        public void RestoreCustomsPost(CustomsBorderPost post)
        {
            if (post != null) _customsPosts.Add(post);
        }

        public void RestoreMerchant(MerchantCompany merchant)
        {
            if (merchant != null) _merchants.Add(merchant);
        }

        public void RestoreCargo(TradeCargo cargo)
        {
            if (cargo != null) _cargos.Add(cargo);
        }

        #endregion
    }
}
