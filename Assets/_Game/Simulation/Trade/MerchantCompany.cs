using System;
using System.Collections.Generic;
using Game.Economy.Commerce;

namespace Game.Simulation.Trade
{
    /// <summary>
    /// Represents an autonomous merchant company, trading caravan house, or maritime shipping guild.
    /// Operates under decentralized imperfect market information, risking real capital for arbitrage profits.
    /// </summary>
    public sealed class MerchantCompany
    {
        public uint CompanyId { get; set; }
        public uint HomeSettlementId { get; set; }
        public uint HomeKingdomId { get; set; }
        public string Name { get; set; }
        public float CapitalSilverDeben { get; set; }
        public float RiskTolerance { get; set; } // 0.0f (cautious) to 1.0f (daring speculator)
        public float Reputation { get; set; } // 0.0f to 1.0f
        public CommodityType PreferredCommodity { get; set; }
        public float TotalProfitsEarned { get; set; }
        public float TotalLossesSustained { get; set; }

        private readonly List<uint> _foreignTradingPostSettlementIds = new(8);
        public IReadOnlyList<uint> ForeignTradingPostSettlementIds => _foreignTradingPostSettlementIds;

        // Imperfect market intelligence cache: key = ((ulong)marketId << 32) | (uint)commodity
        private readonly Dictionary<ulong, (float Price, int FreshnessDays, float Confidence)> _priceBeliefs = new(32);
        private readonly List<ulong> _cachedBeliefKeys = new(32);

        public MerchantCompany() { }

        public MerchantCompany(
            uint companyId,
            uint homeSettlementId,
            uint homeKingdomId,
            string name,
            float initialCapitalDeben = 500f,
            float riskTolerance = 0.50f,
            CommodityType preferredCommodity = CommodityType.GrainEmmerWheat)
        {
            CompanyId = companyId;
            HomeSettlementId = homeSettlementId;
            HomeKingdomId = homeKingdomId;
            Name = name ?? "Caravan Syndicate";
            CapitalSilverDeben = Math.Max(50f, initialCapitalDeben);
            RiskTolerance = Math.Clamp(riskTolerance, 0.10f, 0.95f);
            Reputation = 0.60f;
            PreferredCommodity = preferredCommodity;
            TotalProfitsEarned = 0f;
            TotalLossesSustained = 0f;
        }

        public static ulong GetBeliefKey(uint marketId, CommodityType commodity)
        {
            return ((ulong)marketId << 32) | (uint)commodity;
        }

        public void UpdatePriceObservation(uint marketId, CommodityType commodity, float spotPrice, float initialConfidence = 0.95f)
        {
            ulong key = GetBeliefKey(marketId, commodity);
            _priceBeliefs[key] = (spotPrice, 0, Math.Clamp(initialConfidence, 0.1f, 1.0f));
        }

        public bool TryGetPriceBelief(uint marketId, CommodityType commodity, out float estimatedPrice, out float confidence)
        {
            ulong key = GetBeliefKey(marketId, commodity);
            if (_priceBeliefs.TryGetValue(key, out var entry))
            {
                estimatedPrice = entry.Price;
                confidence = entry.Confidence;
                return true;
            }

            estimatedPrice = 0f;
            confidence = 0f;
            return false;
        }

        public void StepWeekly(int days = 7)
        {
            // Freshness decay on price beliefs
            if (_priceBeliefs.Count == 0) return;

            _cachedBeliefKeys.Clear();
            foreach (var k in _priceBeliefs.Keys)
            {
                _cachedBeliefKeys.Add(k);
            }

            for (int i = 0; i < _cachedBeliefKeys.Count; i++)
            {
                var k = _cachedBeliefKeys[i];
                var entry = _priceBeliefs[k];
                int newDays = entry.FreshnessDays + days;
                float newConfidence = Math.Max(0.10f, entry.Confidence - (0.04f * (days / 7.0f)));
                _priceBeliefs[k] = (entry.Price, newDays, newConfidence);
            }
        }

        public void EstablishTradingPost(uint settlementId)
        {
            if (settlementId != 0 && !_foreignTradingPostSettlementIds.Contains(settlementId))
            {
                _foreignTradingPostSettlementIds.Add(settlementId);
            }
        }

        public void RecordProfit(float profit)
        {
            if (profit > 0f)
            {
                CapitalSilverDeben += profit;
                TotalProfitsEarned += profit;
                Reputation = Math.Min(1.0f, Reputation + 0.01f);
            }
        }

        public void RecordLoss(float loss)
        {
            if (loss > 0f)
            {
                CapitalSilverDeben = Math.Max(0f, CapitalSilverDeben - loss);
                TotalLossesSustained += loss;
                Reputation = Math.Max(0.10f, Reputation - 0.02f);
            }
        }
    }
}
