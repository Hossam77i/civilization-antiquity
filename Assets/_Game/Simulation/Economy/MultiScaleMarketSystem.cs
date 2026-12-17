using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Simulation.World;

namespace Game.Simulation.Economy
{
    public readonly struct CommodityPriceSummary
    {
        public CommodityType Commodity { get; }
        public float AveragePriceDeben { get; }
        public float MinPriceDeben { get; }
        public float MaxPriceDeben { get; }
        public float TotalMarketStock { get; }
        public float PriceDispersionRatio { get; }

        public CommodityPriceSummary(
            CommodityType commodity,
            float averagePriceDeben,
            float minPriceDeben,
            float maxPriceDeben,
            float totalMarketStock,
            float priceDispersionRatio)
        {
            Commodity = commodity;
            AveragePriceDeben = averagePriceDeben;
            MinPriceDeben = minPriceDeben;
            MaxPriceDeben = maxPriceDeben;
            TotalMarketStock = totalMarketStock;
            PriceDispersionRatio = priceDispersionRatio;
        }
    }

    /// <summary>
    /// Multi-scale market coordinator orchestrating municipal, regional, and international commodity markets.
    /// Invariant: Prices do not instantly equalize across markets; price dispersion persists due to physical transport
    /// friction, tariffs, risk, and imperfect merchant information.
    /// ZERO steady-state heap allocations.
    /// </summary>
    public sealed class MultiScaleMarketSystem
    {
        private static readonly CommodityType[] s_TrackedCommodities = new[]
        {
            CommodityType.GrainBarley,
            CommodityType.GrainEmmerWheat,
            CommodityType.LinenTextiles,
            CommodityType.Pottery,
            CommodityType.Wine,
            CommodityType.CopperOre,
            CommodityType.TinOre,
            CommodityType.CedarTimber,
            CommodityType.BronzeIngot,
            CommodityType.GoldUnits
        };

        private readonly Dictionary<CommodityType, CommodityPriceSummary> _priceSummaries;

        public IReadOnlyDictionary<CommodityType, CommodityPriceSummary> PriceSummaries => _priceSummaries;

        public MultiScaleMarketSystem()
        {
            _priceSummaries = new Dictionary<CommodityType, CommodityPriceSummary>(s_TrackedCommodities.Length);
            InitSummaries();
        }

        public void Clear()
        {
            _priceSummaries.Clear();
            InitSummaries();
        }

        private void InitSummaries()
        {
            for (int i = 0; i < s_TrackedCommodities.Length; i++)
            {
                var com = s_TrackedCommodities[i];
                _priceSummaries[com] = new CommodityPriceSummary(com, 1.0f, 1.0f, 1.0f, 0f, 0f);
            }
        }

        /// <summary>
        /// Weekly evaluation of market equilibrium, inventory clearing, and price dispersion.
        /// Zero managed allocations; single-pass stackalloc aggregation.
        /// </summary>
        public void StepWeekly(SimulationWorld world)
        {
            if (world == null) return;

            var markets = world.MarketsList;
            int marketCount = markets?.Count ?? 0;
            if (marketCount == 0) return;

            int n = s_TrackedCommodities.Length;
            Span<float> sumPrices = stackalloc float[n];
            Span<float> minPrices = stackalloc float[n];
            Span<float> maxPrices = stackalloc float[n];
            Span<float> totalStocks = stackalloc float[n];
            Span<int> validCounts = stackalloc int[n];

            for (int i = 0; i < n; i++)
            {
                minPrices[i] = float.MaxValue;
                maxPrices[i] = float.MinValue;
            }

            for (int m = 0; m < marketCount; m++)
            {
                var market = markets[m];
                for (int c = 0; c < n; c++)
                {
                    if (market.TryGetRecord(s_TrackedCommodities[c], out var rec))
                    {
                        float p = rec.LastSpotPrice;
                        sumPrices[c] += p;
                        if (p < minPrices[c]) minPrices[c] = p;
                        if (p > maxPrices[c]) maxPrices[c] = p;
                        totalStocks[c] += rec.CurrentStock;
                        validCounts[c]++;
                    }
                }
            }

            for (int c = 0; c < n; c++)
            {
                var com = s_TrackedCommodities[c];
                int count = validCounts[c];
                if (count > 0)
                {
                    float avg = sumPrices[c] / count;
                    float min = minPrices[c] == float.MaxValue ? avg : minPrices[c];
                    float max = maxPrices[c] == float.MinValue ? avg : maxPrices[c];
                    float dispersion = avg > 0.001f ? (max - min) / avg : 0f;

                    _priceSummaries[com] = new CommodityPriceSummary(com, avg, min, max, totalStocks[c], dispersion);
                }
            }
        }
    }
}
