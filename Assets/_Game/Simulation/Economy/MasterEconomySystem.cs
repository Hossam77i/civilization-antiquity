using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Simulation.World;

namespace Game.Simulation.Economy
{
    /// <summary>
    /// Master Economy System: the central simulation coordinator for global markets,
    /// households, labor wages, firms, credit, currency, capital formation, and economic crises.
    /// Operates under strict simulation purity: 0 UnityEngine references, 0 heap allocations during steady-state stepping.
    /// </summary>
    public sealed class MasterEconomySystem
    {
        private readonly SimulationWorld _world;

        public HouseholdEconomySystem Households { get; }
        public LaborMarketSystem Labor { get; }
        public EnterpriseAndFirmSystem Firms { get; }
        public CreditAndBankingSystem Credit { get; }
        public CurrencyAndMonetarySystem Currency { get; }
        public CapitalAndInvestmentEngine Capital { get; }
        public MultiScaleMarketSystem Markets { get; }
        public EconomicCrisisEngine Crises { get; }
        public WorldEconomicOrderEngine EconomicOrder { get; }
        public WorldEconomicOrderEngine WorldOrder => EconomicOrder;

        public MasterEconomySystem(SimulationWorld world)
        {
            _world = world;

            Households = new HouseholdEconomySystem();
            Labor = new LaborMarketSystem();
            Firms = new EnterpriseAndFirmSystem();
            Credit = new CreditAndBankingSystem();
            Currency = new CurrencyAndMonetarySystem();
            Capital = new CapitalAndInvestmentEngine();
            Markets = new MultiScaleMarketSystem();
            Crises = new EconomicCrisisEngine();
            EconomicOrder = new WorldEconomicOrderEngine();

            InitializeDefaultNearEastEconomy();
        }

        public void ClearAll()
        {
            Households.Clear();
            Labor.Clear();
            Firms.Clear();
            Credit.Clear();
            Currency.Clear();
            Capital.Clear();
            Markets.Clear();
            Crises.Clear();
            EconomicOrder.Clear();
        }

        public void InitializeDefaultNearEastEconomy()
        {
            ClearAll();

            // 1. Currencies
            Currency.RegisterCurrency(1, "Egyptian Silver Deben", CurrencyType.WeighedSilverDeben, 91.0f);
            Currency.RegisterCurrency(2, "Hittite Weighed Silver Shekel", CurrencyType.WeighedSilverDeben, 8.4f);
            Currency.RegisterCurrency(4, "Canaanite Shekel", CurrencyType.WeighedSilverDeben, 11.4f);

            // 2. Household Strata for Thebes (Settlement #1)
            Households.RegisterStratum(1, EconomicClass.SubsistenceFarmer, 2400, 0.50f);
            Households.RegisterStratum(1, EconomicClass.TenantPeasant, 1200, 0.80f);
            Households.RegisterStratum(1, EconomicClass.SkilledArtisan, 400, 2.50f);
            Households.RegisterStratum(1, EconomicClass.MerchantTrader, 150, 8.00f);
            Households.RegisterStratum(1, EconomicClass.LandowningElite, 50, 45.00f);

            // Household Strata for Memphis (Settlement #2)
            Households.RegisterStratum(2, EconomicClass.SubsistenceFarmer, 1800, 0.50f);
            Households.RegisterStratum(2, EconomicClass.TenantPeasant, 800, 0.80f);
            Households.RegisterStratum(2, EconomicClass.SkilledArtisan, 300, 2.50f);
            Households.RegisterStratum(2, EconomicClass.MerchantTrader, 120, 7.50f);
            Households.RegisterStratum(2, EconomicClass.LandowningElite, 40, 40.00f);

            // 3. Labor Markets
            Labor.GetOrCreateNode(1, 4200);
            Labor.GetOrCreateNode(2, 3060);

            // 4. Initial Firms
            Firms.RegisterFirm(1, 1, "Theban Royal Bronze Foundry", FirmType.GuildEnterprise, CommodityType.CopperOre, CommodityType.BronzeIngot, 45, 120f);
            Firms.RegisterFirm(1, 1, "Karnak Temple Linen Guild", FirmType.HouseholdWorkshop, CommodityType.None, CommodityType.LinenTextiles, 30, 60f);
            Firms.RegisterFirm(1, 2, "Memphis Nile Shipwrights", FirmType.MerchantHouse, CommodityType.CedarTimber, CommodityType.Wine, 40, 150f);
            Firms.RegisterFirm(4, 30, "Byblos Cedar Extraction Guild", FirmType.TradingCompany, CommodityType.None, CommodityType.CedarTimber, 60, 200f);

            // 5. Initial Credit Lines
            Credit.IssueLoan(1, 1, CreditInstrumentType.TempleCreditLine, 50f, 0.015f, 100f, 24);
        }

        // --- Multi-Cadence SimLOD Stepping Hooks ---

        public void StepDay()
        {
            // Daily fast updates: light cash flow / transaction checks (0 heap allocations)
        }

        public void StepWeekly()
        {
            Markets.StepWeekly(_world);
        }

        public void StepMonthly()
        {
            Households.StepMonthly(_world);
            Labor.StepMonthly(_world, Households);
            Firms.StepMonthly(_world, Labor);
            Credit.StepMonthly(_world, Firms);
            Currency.StepMonthly(_world);
            Capital.StepMonthly(_world, Firms);
            Crises.StepMonthly(_world, Households, Credit, Currency);
        }

        public void StepSeasonal()
        {
            EconomicOrder.EvaluateEconomicOrder(_world, Firms, Credit, Crises);
        }
    }
}
