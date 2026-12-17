using System;
using System.Collections.Generic;

namespace Game.Economy.Commerce
{
    /// <summary>
    /// Inventory and market dynamics for a single commodity traded at a market node.
    /// </summary>
    public struct CommodityMarketRecord
    {
        public CommodityType Commodity;
        public float CurrentStock;
        public float DailySupply;
        public float DailyDemand;
        public float BaselinePrice;
        public float ElasticityExponent; // e.g. 1.8 for staple grain, 0.6 for luxury incense
        public float LastSpotPrice;
    }

    /// <summary>
    /// Discrete local market state for a settlement, frontier outpost, or maritime harbor.
    /// Manages independent price discovery; no global prices exist in the world.
    /// </summary>
    public sealed class MarketState
    {
        public uint MarketId { get; init; }
        public ushort SettlementId { get; init; }
        public ushort TerritoryId { get; init; }
        public string Name { get; init; }
        public float TransactionTaxRate { get; set; } // e.g. 0.05 (5%)
        public float SecurityRisk { get; set; }        // 0.0 to 1.0
        public float StorageCapacityUnits { get; set; }

        private readonly Dictionary<CommodityType, CommodityMarketRecord> _commodities;
        private readonly List<CommodityType> _registeredCommodities;

        public MarketState(uint marketId, ushort settlementId, ushort territoryId, string name, float taxRate, float securityRisk, float storageCap)
        {
            MarketId = marketId;
            SettlementId = settlementId;
            TerritoryId = territoryId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            TransactionTaxRate = taxRate;
            SecurityRisk = securityRisk;
            StorageCapacityUnits = storageCap;
            _commodities = new Dictionary<CommodityType, CommodityMarketRecord>(16);
            _registeredCommodities = new List<CommodityType>(16);
        }

        public void RegisterCommodity(CommodityMarketRecord record)
        {
            if (!_commodities.ContainsKey(record.Commodity))
                _registeredCommodities.Add(record.Commodity);
            _commodities[record.Commodity] = record;
        }

        public bool TryGetRecord(CommodityType commodity, out CommodityMarketRecord record)
        {
            return _commodities.TryGetValue(commodity, out record);
        }

        public void UpdateRecord(CommodityMarketRecord record)
        {
            if (!_commodities.ContainsKey(record.Commodity))
                _registeredCommodities.Add(record.Commodity);
            _commodities[record.Commodity] = record;
        }

        public void RecomputeAllSpotPrices()
        {
            for (int i = 0; i < _registeredCommodities.Count; i++)
            {
                var key = _registeredCommodities[i];
                var record = _commodities[key];
                float newPrice = MarketPriceCalculator.CalculateSpotPrice(
                    record.BaselinePrice,
                    record.DailyDemand,
                    record.DailySupply,
                    record.CurrentStock,
                    record.ElasticityExponent,
                    TransactionTaxRate,
                    SecurityRisk);
                record.LastSpotPrice = newPrice;
                _commodities[key] = record;
            }
        }

        public IReadOnlyList<CommodityType> RegisteredCommodities => _registeredCommodities;
        public IEnumerable<CommodityMarketRecord> AllRecords => _commodities.Values;
    }
}
