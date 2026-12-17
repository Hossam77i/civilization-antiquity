using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Simulation;
using Game.Simulation.Economy;
using Game.Simulation.World;

namespace Game.Presentation.Economy
{
    public sealed record NationalEconomyDashboardViewData(
        float GrossDomesticProductDeben,
        float AverageRealWageDeben,
        float InflationRatePercent,
        float GiniInequalityIndex,
        float SystemicCreditAvailabilityIndex,
        float TotalOutstandingCreditDeben,
        int ActiveFirmsCount,
        int BankruptFirmsCount,
        string CurrencyName,
        float CurrencyDebasementRatio,
        float CurrencyExchangeRate,
        string ActiveCrisisSummary,
        string WorldEconomicOrderState);

    public sealed record HouseholdStratumViewData(
        uint SettlementId,
        string SettlementName,
        string ClassName,
        int Headcount,
        float AverageWealthDeben,
        float MonthlyIncomeDeben,
        float MonthlyExpenditureDeben,
        float FoodSecurityIndex,
        float PurchasingPowerIndex);

    public sealed record FirmSummaryViewData(
        uint FirmId,
        string Name,
        string SettlementName,
        string FirmType,
        string InputCommodity,
        string OutputCommodity,
        int Workforce,
        float TreasuryCashDeben,
        float MonthlyRevenueDeben,
        float MonthlyOperatingCostDeben,
        bool IsSolvent,
        bool IsBankrupt);

    public sealed record MarketPriceViewData(
        uint SettlementId,
        string SettlementName,
        string CommodityName,
        float SpotPriceDeben,
        float CurrentStockUnits);

    public sealed record CreditLoanViewData(
        uint LoanId,
        string InstrumentType,
        float RemainingBalanceDeben,
        float MonthlyInterestRate,
        int RemainingMonths,
        bool IsDefaulted);

    /// <summary>
    /// Pure read-only projection engine for national accounts, markets, firms, credit, and household welfare.
    /// STRICT ARCHITECTURAL INVARIANT:
    /// ZERO state mutation. Reads authoritative simulation state to produce view models.
    /// </summary>
    public sealed class EconomicProjectionEngine
    {
        public NationalEconomyDashboardViewData ProjectNationalDashboard(SimulationWorld world, uint kingdomId)
        {
            if (world?.Economy == null)
            {
                return new NationalEconomyDashboardViewData(
                    GrossDomesticProductDeben: 0f,
                    AverageRealWageDeben: 1.0f,
                    InflationRatePercent: 0f,
                    GiniInequalityIndex: 0.35f,
                    SystemicCreditAvailabilityIndex: 1.0f,
                    TotalOutstandingCreditDeben: 0f,
                    ActiveFirmsCount: 0,
                    BankruptFirmsCount: 0,
                    CurrencyName: "Uncoined Silver",
                    CurrencyDebasementRatio: 0f,
                    CurrencyExchangeRate: 1.0f,
                    ActiveCrisisSummary: "None",
                    WorldEconomicOrderState: "AgrarianTributary");
            }

            // 1. GDP aggregation (aggregate firm revenues + agricultural parcels output estimation)
            float aggregateFirmRevenue = 0f;
            int activeFirms = 0;
            int bankruptFirms = 0;
            var firms = world.Economy.Firms.Firms;
            for (int i = 0; i < firms.Count; i++)
            {
                if (firms[i].KingdomId == kingdomId)
                {
                    if (firms[i].IsBankrupt) bankruptFirms++;
                    else
                    {
                        activeFirms++;
                        aggregateFirmRevenue += firms[i].MonthlyRevenueDeben;
                    }
                }
            }

            // 2. Average Wage across settlements
            float sumWages = 0f;
            int settlementCount = 0;
            var laborNodes = world.Economy.Labor.Nodes;
            foreach (var kvp in laborNodes)
            {
                var s = world.GetSettlement(kvp.Key);
                if (s != null && s.KingdomId == kingdomId)
                {
                    sumWages += kvp.Value.MarketClearingWageDeben;
                    settlementCount++;
                }
            }
            float avgWage = settlementCount > 0 ? (sumWages / settlementCount) : 1.0f;

            // 3. Inequality & Strata
            float gini = world.Economy.Households.CalculateRegionalGiniIndex();

            // 4. Credit & Banking
            float creditAvailability = world.Economy.Credit.SystemicCreditAvailabilityIndex;
            float totalOutstandingCredit = world.Economy.Credit.TotalOutstandingCreditDeben;

            // 5. Monetary
            string currName = "Uncoined Deben Standard";
            float debasement = 0f;
            float exchangeRate = 1.0f;
            var curr = world.Economy.Currency.GetCurrencyForKingdom(kingdomId);
            if (curr != null)
            {
                currName = curr.Name;
                debasement = curr.DebasementRatio;
                exchangeRate = curr.ExchangeRateToStandardDeben;
            }

            // 6. Crises
            string crisisSummary = "None";
            var crises = world.Economy.Crises.GetActiveCrisesForKingdom(kingdomId);
            if (crises.Count > 0)
            {
                crisisSummary = crises[0].CrisisType.ToString();
            }

            // 7. World Order
            string orderState = world.Economy.WorldOrder.CurrentOrder.ToString();

            return new NationalEconomyDashboardViewData(
                GrossDomesticProductDeben: aggregateFirmRevenue * 12f,
                AverageRealWageDeben: avgWage,
                InflationRatePercent: debasement * 100f,
                GiniInequalityIndex: gini,
                SystemicCreditAvailabilityIndex: creditAvailability,
                TotalOutstandingCreditDeben: totalOutstandingCredit,
                ActiveFirmsCount: activeFirms,
                BankruptFirmsCount: bankruptFirms,
                CurrencyName: currName,
                CurrencyDebasementRatio: debasement,
                CurrencyExchangeRate: exchangeRate,
                ActiveCrisisSummary: crisisSummary,
                WorldEconomicOrderState: orderState);
        }

        public List<HouseholdStratumViewData> ProjectSettlementStrata(SimulationWorld world, uint settlementId)
        {
            var list = new List<HouseholdStratumViewData>();
            if (world?.Economy == null) return list;

            var s = world.GetSettlement(settlementId);
            string sName = s?.Name ?? $"Settlement #{settlementId}";

            var strata = world.Economy.Households.GetStrataForSettlement(settlementId);
            for (int i = 0; i < strata.Count; i++)
            {
                var st = strata[i];
                list.Add(new HouseholdStratumViewData(
                    SettlementId: settlementId,
                    SettlementName: sName,
                    ClassName: st.Class.ToString(),
                    Headcount: st.Headcount,
                    AverageWealthDeben: st.AverageWealthPerCapita,
                    MonthlyIncomeDeben: st.MonthlyIncomeDeben,
                    MonthlyExpenditureDeben: st.MonthlyExpenditureDeben,
                    FoodSecurityIndex: st.FoodSecurityIndex,
                    PurchasingPowerIndex: st.PurchasingPowerIndex));
            }

            return list;
        }

        public List<FirmSummaryViewData> ProjectFirms(SimulationWorld world, uint kingdomId)
        {
            var list = new List<FirmSummaryViewData>();
            if (world?.Economy == null) return list;

            var firms = world.Economy.Firms.Firms;
            for (int i = 0; i < firms.Count; i++)
            {
                var f = firms[i];
                if (f.KingdomId == kingdomId)
                {
                    var s = world.GetSettlement(f.SettlementId);
                    list.Add(new FirmSummaryViewData(
                        FirmId: f.FirmId,
                        Name: f.Name,
                        SettlementName: s?.Name ?? $"Settlement #{f.SettlementId}",
                        FirmType: f.FirmType.ToString(),
                        InputCommodity: f.InputCommodity.ToString(),
                        OutputCommodity: f.OutputCommodity.ToString(),
                        Workforce: f.WorkforceCount,
                        TreasuryCashDeben: f.TreasuryCashDeben,
                        MonthlyRevenueDeben: f.MonthlyRevenueDeben,
                        MonthlyOperatingCostDeben: f.MonthlyOperatingCostDeben,
                        IsSolvent: f.IsSolvent,
                        IsBankrupt: f.IsBankrupt));
                }
            }

            return list;
        }

        public List<MarketPriceViewData> ProjectSettlementMarketPrices(SimulationWorld world, uint settlementId)
        {
            var list = new List<MarketPriceViewData>();
            if (world?.Economy == null) return list;

            var s = world.GetSettlement(settlementId);
            string sName = s?.Name ?? $"Settlement #{settlementId}";

            var market = world.GetMarket(settlementId);
            if (market == null) return list;

            foreach (var rec in market.AllRecords)
            {
                list.Add(new MarketPriceViewData(
                    SettlementId: settlementId,
                    SettlementName: sName,
                    CommodityName: rec.Commodity.ToString(),
                    SpotPriceDeben: rec.LastSpotPrice,
                    CurrentStockUnits: rec.CurrentStock));
            }

            return list;
        }

        public List<CreditLoanViewData> ProjectKingdomLoans(SimulationWorld world, uint kingdomId)
        {
            var list = new List<CreditLoanViewData>();
            if (world?.Economy == null) return list;

            var loans = world.Economy.Credit.Loans;
            for (int i = 0; i < loans.Count; i++)
            {
                var l = loans[i];
                if (l.BorrowerEntityId == kingdomId)
                {
                    int remMonths = Math.Max(0, l.MaturityMonthsTotal - l.ElapsedMonths);
                    list.Add(new CreditLoanViewData(
                        LoanId: l.LoanId,
                        InstrumentType: l.InstrumentType.ToString(),
                        RemainingBalanceDeben: l.RemainingBalanceDeben,
                        MonthlyInterestRate: l.MonthlyInterestRate,
                        RemainingMonths: remMonths,
                        IsDefaulted: l.IsDefaulted));
                }
            }

            return list;
        }
    }
}
