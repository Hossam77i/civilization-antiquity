using System;
using System.Collections.Generic;
using Game.Presentation.Economy;
using Game.Simulation;
using Game.Simulation.World;

namespace Game.Presentation.UI
{
    /// <summary>
    /// UI Presenter for the National Economy, Markets, and Financial Institutions Dashboard.
    /// Exposes national accounts, labor wages, household welfare, firm health, credit availability,
    /// and currency stability to the player interface.
    /// </summary>
    public sealed class EconomicDashboardPresenter
    {
        private readonly EconomicProjectionEngine _projections = new();

        public uint PlayerKingdomId { get; set; } = 1;
        public uint SelectedSettlementId { get; set; } = 1;

        public NationalEconomyDashboardViewData NationalDashboard { get; private set; }
        public IReadOnlyList<HouseholdStratumViewData> SettlementStrata { get; private set; } = Array.Empty<HouseholdStratumViewData>();
        public IReadOnlyList<FirmSummaryViewData> KingdomFirms { get; private set; } = Array.Empty<FirmSummaryViewData>();
        public IReadOnlyList<MarketPriceViewData> SettlementPrices { get; private set; } = Array.Empty<MarketPriceViewData>();
        public IReadOnlyList<CreditLoanViewData> KingdomLoans { get; private set; } = Array.Empty<CreditLoanViewData>();

        public event Action OnEconomyUpdated;

        public void Refresh(SimulationWorld world)
        {
            if (world?.Economy == null) return;

            NationalDashboard = _projections.ProjectNationalDashboard(world, PlayerKingdomId);
            SettlementStrata = _projections.ProjectSettlementStrata(world, SelectedSettlementId);
            KingdomFirms = _projections.ProjectFirms(world, PlayerKingdomId);
            SettlementPrices = _projections.ProjectSettlementMarketPrices(world, SelectedSettlementId);
            KingdomLoans = _projections.ProjectKingdomLoans(world, PlayerKingdomId);

            OnEconomyUpdated?.Invoke();
        }

        public void SelectSettlement(SimulationWorld world, uint settlementId)
        {
            SelectedSettlementId = settlementId;
            Refresh(world);
        }

        public string GetNationalHealthSummary()
        {
            if (NationalDashboard == null) return "Economy unevaluated.";
            return $"GDP: {NationalDashboard.GrossDomesticProductDeben:F0} deben | Real Wage: {NationalDashboard.AverageRealWageDeben:F2} | Inflation: {NationalDashboard.InflationRatePercent:F1}% | Gini: {NationalDashboard.GiniInequalityIndex:F2}";
        }

        public string GetCreditSummary()
        {
            if (NationalDashboard == null) return "Credit uninitialized.";
            return $"Credit Availability: {NationalDashboard.SystemicCreditAvailabilityIndex * 100f:F0}% | Outstanding Credit: {NationalDashboard.TotalOutstandingCreditDeben:F0} deben";
        }

        public string GetCrisisSummary()
        {
            if (NationalDashboard == null) return "No crisis.";
            if (NationalDashboard.ActiveCrisisSummary == "None")
            {
                return "Economic Stability: Markets and finances are operating in equilibrium.";
            }
            return $"WARNING: Active Economic Crisis detected — {NationalDashboard.ActiveCrisisSummary}!";
        }
    }
}
