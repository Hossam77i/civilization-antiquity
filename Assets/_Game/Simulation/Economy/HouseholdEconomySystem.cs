using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Simulation.World;

namespace Game.Simulation.Economy
{
    /// <summary>
    /// Represents a discrete socio-economic stratum of households within a settlement.
    /// Realistically models income, dynamic price-sensitive consumption, savings, debt, and food security.
    /// Invariant: Consumption is NOT a fixed percentage of wealth, but emerges causally from physiological
    /// needs, commodity prices, living costs, and social norms.
    /// </summary>
    public sealed class HouseholdStratumRecord
    {
        public uint SettlementId { get; init; }
        public EconomicClass Class { get; init; }
        public int Headcount { get; set; }

        public float TotalWealthDeben { get; set; }
        public float MonthlyIncomeDeben { get; set; }
        public float MonthlyExpenditureDeben { get; set; }
        public float DebtObligationDeben { get; set; }
        public float SavingsBufferDeben { get; set; }

        public float FoodSecurityIndex { get; set; }     // 0.0f = starving famine, 1.0f = fully nourished
        public float PurchasingPowerIndex { get; set; } // 0.0f = destitute, 1.0f = affluent

        // Category-specific demand quantities
        public float DemandFoodStapleUnits { get; set; }
        public float DemandShelterFuelUnits { get; set; }
        public float DemandClothingToolsUnits { get; set; }
        public float DemandHealthcareUnits { get; set; }
        public float DemandCulturalReligiousUnits { get; set; }
        public float DemandLuxuryUnits { get; set; }

        public HouseholdStratumRecord(uint settlementId, EconomicClass econClass, int headcount, float initialWealthPerCapita)
        {
            SettlementId = settlementId;
            Class = econClass;
            Headcount = Math.Max(1, headcount);
            TotalWealthDeben = Headcount * initialWealthPerCapita;
            SavingsBufferDeben = TotalWealthDeben * 0.20f;
            DebtObligationDeben = 0f;
            FoodSecurityIndex = 1.0f;
            PurchasingPowerIndex = 1.0f;
            MonthlyIncomeDeben = Headcount * (initialWealthPerCapita * 0.10f);
            MonthlyExpenditureDeben = MonthlyIncomeDeben * 0.85f;
        }

        public float AverageWealthPerCapita => Headcount > 0 ? TotalWealthDeben / Headcount : 0f;
    }

    /// <summary>
    /// Manages the household economic layer across all municipal settlements.
    /// Models consumption demand generation, income dispersion, inequality, and social mobility.
    /// </summary>
    public sealed class HouseholdEconomySystem
    {
        private readonly List<HouseholdStratumRecord> _strata = new(64);

        public IReadOnlyList<HouseholdStratumRecord> Strata => _strata;

        public void Clear()
        {
            _strata.Clear();
        }

        public HouseholdStratumRecord RegisterStratum(uint settlementId, EconomicClass econClass, int headcount, float initialWealthPerCapita)
        {
            for (int i = 0; i < _strata.Count; i++)
            {
                if (_strata[i].SettlementId == settlementId && _strata[i].Class == econClass)
                {
                    _strata[i].Headcount = headcount;
                    return _strata[i];
                }
            }

            var record = new HouseholdStratumRecord(settlementId, econClass, headcount, initialWealthPerCapita);
            _strata.Add(record);
            return record;
        }

        public HouseholdStratumRecord GetStratum(uint settlementId, EconomicClass econClass)
        {
            for (int i = 0; i < _strata.Count; i++)
            {
                if (_strata[i].SettlementId == settlementId && _strata[i].Class == econClass)
                {
                    return _strata[i];
                }
            }
            return null;
        }

        public List<HouseholdStratumRecord> GetStrataForSettlement(uint settlementId)
        {
            var result = new List<HouseholdStratumRecord>();
            for (int i = 0; i < _strata.Count; i++)
            {
                if (_strata[i].SettlementId == settlementId)
                {
                    result.Add(_strata[i]);
                }
            }
            return result;
        }

        /// <summary>
        /// Monthly update: evaluates consumption expenditure, living costs against market prices,
        /// savings accumulation or debt distress, and food security.
        /// </summary>
        public void StepMonthly(SimulationWorld world)
        {
            if (world == null) return;

            for (int i = 0; i < _strata.Count; i++)
            {
                var stratum = _strata[i];
                var settlement = world.GetSettlement(stratum.SettlementId);
                var market = world.GetMarket(settlement?.AssociatedMarketId ?? stratum.SettlementId);

                // Baseline staple price (emmer wheat / barley)
                float grainPrice = 1.0f;
                if (market != null && (market.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec) || market.TryGetRecord(CommodityType.GrainBarley, out grainRec)))
                {
                    grainPrice = Math.Max(0.1f, grainRec.LastSpotPrice);
                }

                // Physiological food requirements: 0.03 tons grain per capita per month (~250 kg/year)
                float neededGrain = stratum.Headcount * 0.03f;
                float stapleCost = neededGrain * grainPrice;

                // Secondary living costs (clothing, tools, fuel, rent/taxes)
                float baseLivingCost = stratum.Headcount * GetBaseLivingCostPerCapita(stratum.Class);

                float totalRequiredSpend = stapleCost + baseLivingCost;

                // Evaluate purchasing power
                float availableFunds = stratum.MonthlyIncomeDeben + (stratum.SavingsBufferDeben * 0.25f);
                if (availableFunds >= totalRequiredSpend)
                {
                    // Surplus: accumulate savings
                    stratum.PurchasingPowerIndex = Math.Clamp(availableFunds / Math.Max(1f, totalRequiredSpend), 0.5f, 2.0f);
                    stratum.FoodSecurityIndex = 1.0f;
                    float surplus = stratum.MonthlyIncomeDeben - totalRequiredSpend;
                    if (surplus > 0)
                    {
                        stratum.SavingsBufferDeben += surplus * 0.60f;
                        stratum.TotalWealthDeben += surplus * 0.60f;
                    }
                    stratum.MonthlyExpenditureDeben = totalRequiredSpend;
                }
                else
                {
                    // Shortage: dissaving, food stress, or debt
                    stratum.PurchasingPowerIndex = Math.Clamp(availableFunds / Math.Max(1f, totalRequiredSpend), 0.1f, 1.0f);
                    float deficit = totalRequiredSpend - availableFunds;

                    if (stratum.SavingsBufferDeben > deficit)
                    {
                        stratum.SavingsBufferDeben -= deficit;
                        stratum.FoodSecurityIndex = 0.90f;
                    }
                    else
                    {
                        // Forced debt or undernutrition
                        float uncovered = deficit - stratum.SavingsBufferDeben;
                        stratum.SavingsBufferDeben = 0f;
                        stratum.DebtObligationDeben += uncovered;
                        stratum.FoodSecurityIndex = Math.Clamp(1.0f - (uncovered / Math.Max(10f, stapleCost)), 0.15f, 0.85f);
                    }
                    stratum.MonthlyExpenditureDeben = availableFunds;
                }

                // Update category demand quantities for market consumption
                stratum.DemandFoodStapleUnits = neededGrain * stratum.FoodSecurityIndex;
                stratum.DemandShelterFuelUnits = stratum.Headcount * 0.02f;
                stratum.DemandClothingToolsUnits = stratum.Headcount * (stratum.PurchasingPowerIndex * 0.015f);
                stratum.DemandHealthcareUnits = stratum.Headcount * (stratum.PurchasingPowerIndex * 0.01f);
                stratum.DemandCulturalReligiousUnits = stratum.Headcount * (stratum.PurchasingPowerIndex * 0.005f);
                stratum.DemandLuxuryUnits = stratum.Class >= EconomicClass.MerchantTrader ? stratum.Headcount * 0.02f * stratum.PurchasingPowerIndex : 0f;
            }
        }

        private static float GetBaseLivingCostPerCapita(EconomicClass econClass)
        {
            return econClass switch
            {
                EconomicClass.SubsistenceFarmer => 0.05f,
                EconomicClass.TenantPeasant => 0.08f,
                EconomicClass.SkilledArtisan => 0.20f,
                EconomicClass.MerchantTrader => 0.50f,
                EconomicClass.FinancierCreditor => 0.80f,
                EconomicClass.LandowningElite => 1.20f,
                EconomicClass.AdministrativeBureaucrat => 0.40f,
                _ => 0.10f
            };
        }

        /// <summary>
        /// Calculates multidimensional inequality metrics for a given settlement or kingdom.
        /// </summary>
        public (float wealthGini01, float incomeRatioTop10ToBottom50, float foodInsecurityRatio) CalculateInequality(uint settlementId)
        {
            var localStrata = GetStrataForSettlement(settlementId);
            if (localStrata.Count == 0) return (0.35f, 2.5f, 0.05f);

            float totalWealth = 0f;
            float totalPop = 0f;
            float starvingPop = 0f;

            for (int i = 0; i < localStrata.Count; i++)
            {
                totalWealth += localStrata[i].TotalWealthDeben;
                totalPop += localStrata[i].Headcount;
                if (localStrata[i].FoodSecurityIndex < 0.70f)
                {
                    starvingPop += localStrata[i].Headcount;
                }
            }

            if (totalPop <= 0f) return (0.35f, 2.5f, 0.05f);

            float foodInsecurity = starvingPop / totalPop;

            // Simplified Lorenz curve Gini estimation
            float eliteWealth = 0f;
            float peasantWealth = 0f;
            for (int i = 0; i < localStrata.Count; i++)
            {
                if (localStrata[i].Class == EconomicClass.LandowningElite || localStrata[i].Class == EconomicClass.FinancierCreditor)
                    eliteWealth += localStrata[i].TotalWealthDeben;
                else if (localStrata[i].Class == EconomicClass.SubsistenceFarmer || localStrata[i].Class == EconomicClass.TenantPeasant)
                    peasantWealth += localStrata[i].TotalWealthDeben;
            }

            float wealthGini = Math.Clamp((eliteWealth / Math.Max(1f, totalWealth)) * 0.75f + 0.20f, 0.20f, 0.85f);
            float incomeRatio = Math.Clamp((eliteWealth / Math.Max(1f, peasantWealth)) * 3.0f, 1.5f, 12.0f);

            return (wealthGini, incomeRatio, foodInsecurity);
        }

        public float CalculateRegionalGiniIndex()
        {
            if (_strata.Count == 0) return 0.35f;
            float totalGini = 0f;
            int count = 0;
            var settlements = new HashSet<uint>();
            for (int i = 0; i < _strata.Count; i++)
            {
                if (settlements.Add(_strata[i].SettlementId))
                {
                    totalGini += CalculateInequality(_strata[i].SettlementId).wealthGini01;
                    count++;
                }
            }
            return count > 0 ? (totalGini / count) : 0.35f;
        }
    }
}
