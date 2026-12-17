using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Economy
{
    /// <summary>
    /// Represents a discrete historical currency regime issued by a sovereign polity or temple authority.
    /// In Bronze Age Egypt, the deben was an uncoined unit of weight in silver (~91g) or copper;
    /// later eras introduced stamped electrum and standardized royal state coinage.
    /// </summary>
    public sealed class CurrencyDefinition
    {
        public uint CurrencyId { get; init; }
        public uint IssuerKingdomId { get; init; }
        public string Name { get; set; }
        public CurrencyType Type { get; set; }

        public float PureMetalGramsPerUnit { get; set; }  // e.g. 91.0g for silver deben
        public float DebasementRatio { get; set; }       // 0.0f = pure standard, 0.50f = 50% base alloy dilution
        public float TrustAcceptanceIndex { get; set; }  // 0.0f = rejected worthless, 1.0f = universally honored
        public float TotalCirculationUnits { get; set; }
        public float ExchangeRateToStandardDeben { get; set; } // 1.0 = par

        public CurrencyDefinition(
            uint currencyId,
            uint issuerKingdomId,
            string name,
            CurrencyType type,
            float metalGrams = 91.0f)
        {
            CurrencyId = currencyId;
            IssuerKingdomId = issuerKingdomId;
            Name = name;
            Type = type;
            PureMetalGramsPerUnit = metalGrams;
            DebasementRatio = 0.0f;
            TrustAcceptanceIndex = 1.0f;
            TotalCirculationUnits = 10000f;
            ExchangeRateToStandardDeben = 1.0f;
        }

        public void RecomputeExchangeRate(float issuerLegitimacy01)
        {
            // Intrinsic value derived from remaining pure metal content
            float intrinsicValueRatio = (1.0f - DebasementRatio);

            // Trust penalty accelerates if debasement exceeds 15%
            if (DebasementRatio > 0.15f)
            {
                TrustAcceptanceIndex = Math.Clamp(1.0f - (DebasementRatio * 1.1f), 0.10f, 1.0f);
            }
            else
            {
                TrustAcceptanceIndex = Math.Clamp(TrustAcceptanceIndex + 0.02f, 0.10f, 1.0f);
            }

            // Market exchange rate reflects metal purity and trust in issuer's authority
            ExchangeRateToStandardDeben = Math.Clamp(intrinsicValueRatio * TrustAcceptanceIndex * (0.5f + (issuerLegitimacy01 * 0.5f)), 0.05f, 5.0f);
        }
    }

    public sealed class CurrencyAndMonetarySystem
    {
        private readonly Dictionary<uint, CurrencyDefinition> _currencies = new();
        private uint _nextCurrencyId = 1;

        public IReadOnlyDictionary<uint, CurrencyDefinition> Currencies => _currencies;

        public void Clear()
        {
            _currencies.Clear();
            _nextCurrencyId = 1;
        }

        public CurrencyDefinition RegisterCurrency(
            uint kingdomId,
            string name,
            CurrencyType type,
            float metalGrams = 91.0f)
        {
            var currency = new CurrencyDefinition(_nextCurrencyId++, kingdomId, name, type, metalGrams);
            _currencies[kingdomId] = currency;
            return currency;
        }

        public void RestoreCurrency(CurrencyDefinition currency)
        {
            _currencies[currency.IssuerKingdomId] = currency;
            if (currency.CurrencyId >= _nextCurrencyId) _nextCurrencyId = currency.CurrencyId + 1;
        }

        public CurrencyDefinition GetCurrencyForKingdom(uint kingdomId)
        {
            if (_currencies.TryGetValue(kingdomId, out var curr))
            {
                return curr;
            }
            return null;
        }

        /// <summary>
        /// Debases the currency of a polity: dilutes silver/gold ratio, yielding short-term minting seigniorage,
        /// but causing price inflation and trade discount penalties.
        /// </summary>
        public float EnactDebasement(uint kingdomId, float debasementDelta, SimulationWorld world)
        {
            var currency = GetCurrencyForKingdom(kingdomId);
            if (currency == null) return 0f;

            currency.DebasementRatio = Math.Clamp(currency.DebasementRatio + debasementDelta, 0.0f, 0.85f);
            currency.RecomputeExchangeRate(world?.GetPolity(kingdomId)?.Legitimacy ?? 0.85f);

            // Minting seigniorage silver profit
            float silverGained = currency.TotalCirculationUnits * debasementDelta * 0.50f;
            if (world != null)
            {
                var polity = world.GetPolity(kingdomId);
                if (polity != null)
                {
                    polity.TreasurySilverDeben += silverGained;
                }
                world.Chronicle?.RecordEvent(
                    world.Clock.CurrentDate,
                    $"Monetary Reform: Kingdom #{kingdomId} debased the {currency.Name} by {debasementDelta * 100f:F0}%. Exchange rate shifted to {currency.ExchangeRateToStandardDeben:F2} debens.");
            }

            return silverGained;
        }

        public void StepMonthly(SimulationWorld world)
        {
            if (world == null) return;

            foreach (var kvp in _currencies)
            {
                var polity = world.GetPolity(kvp.Key);
                kvp.Value.RecomputeExchangeRate(polity?.Legitimacy ?? 0.85f);
            }
        }
    }
}
