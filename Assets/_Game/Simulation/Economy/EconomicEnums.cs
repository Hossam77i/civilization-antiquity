using System;

namespace Game.Simulation.Economy
{
    /// <summary>
    /// Historically authentic forms of currency and transaction media.
    /// Excludes modern fiat anachronisms.
    /// </summary>
    public enum CurrencyType : byte
    {
        BarterCommodity = 0,             // Direct exchange of barley, beer, or cloth
        WeighedSilverDeben = 1,          // Standard ancient Egyptian deben (~91g weighed silver/copper)
        WeighedElectrum = 2,             // Ancient natural gold-silver alloy
        StampedCoinage = 3,              // Early archaic/classical stamped coins (Lydian/Greek style)
        StandardizedStateCurrency = 4,   // Standardized royal imperial coinage
        TempleCreditToken = 5            // Clay receipts and temple storehouse tokens
    }

    /// <summary>
    /// Credit instrument and obligation types across historical institutions.
    /// </summary>
    public enum CreditInstrumentType : byte
    {
        InformalPersonalLoan = 0,        // Neighbor/kinship seed grain or silver loan
        TempleCreditLine = 1,            // Priesthood granary loan against future harvest
        MerchantPromissoryNote = 2,      // Clay tablet promissory note for commercial voyages
        BankingHouseBond = 3,            // Financial house commercial credit
        SovereignDebtPaper = 4           // Royal treasury borrowing from merchant syndicates
    }

    /// <summary>
    /// Legal and organizational archetypes of economic enterprises and firms.
    /// </summary>
    public enum FirmType : byte
    {
        HouseholdWorkshop = 0,           // Family-operated craft workshop
        GuildEnterprise = 1,             // Guild-regulated artisan enterprise
        CommercialEstate = 2,            // Agricultural and pastoral villa/estate
        MerchantHouse = 3,               // Family merchant syndicate operating trading routes
        TradingCompany = 4,              // Multi-investor expeditionary trade company
        MiningSyndicate = 5,             // Extraction consortium operating quarries and mines
        BankingHouse = 6,                // Money-lending and exchange institution
        JointStockEnterprise = 7,        // Shared-capital corporate entity (advanced eras)
        CharteredMonopoly = 8            // Royal charter enterprise with exclusive trade rights
    }

    /// <summary>
    /// Emergent socio-economic class stratifications.
    /// </summary>
    public enum EconomicClass : byte
    {
        SubsistenceFarmer = 0,
        TenantPeasant = 1,
        SkilledArtisan = 2,
        MerchantTrader = 3,
        FinancierCreditor = 4,
        LandowningElite = 5,
        AdministrativeBureaucrat = 6
    }

    /// <summary>
    /// Emergent macro-economic crisis states.
    /// </summary>
    public enum EconomicCrisisType : byte
    {
        None = 0,
        CropFailureFamine = 1,
        CommodityShock = 2,
        CreditContractionPanic = 3,
        CurrencyDebasementCrisis = 4,
        SovereignDebtDefault = 5,
        SupplyChainBlockade = 6,
        TradeWarContagion = 7
    }

    /// <summary>
    /// Analytical classification of global / systemic world economic order.
    /// Strictly read-only; never mutates simulation state directly.
    /// </summary>
    public enum WorldEconomicOrderState : byte
    {
        AgrarianTributary = 0,
        RegionalCommercial = 1,
        MercantileEmpire = 2,
        IntegratedMaritimeLeague = 3,
        FragmentedDepression = 4,
        CrisisEconomy = 5
    }

    /// <summary>
    /// Distinct household consumption categories.
    /// </summary>
    public enum HouseholdConsumptionCategory : byte
    {
        FoodStaple = 0,
        ShelterFuel = 1,
        ClothingTools = 2,
        HealthcareSanitation = 3,
        CulturalReligious = 4,
        LuxuryStatus = 5
    }

    /// <summary>
    /// Physical energy and prime mover sources driving economic productivity.
    /// </summary>
    public enum EnergySourceType : byte
    {
        HumanLabor = 0,
        AnimalPower = 1,
        BiomassWood = 2,
        WaterCurrent = 3,
        WindSails = 4,
        CoalSteam = 5,
        AdvancedFuel = 6
    }

    /// <summary>
    /// Status of formal commercial and supply contracts.
    /// </summary>
    public enum ContractFulfillmentStatus : byte
    {
        ActivePending = 0,
        FulfilledSuccess = 1,
        DefaultedBreach = 2,
        RenegotiatedRestructured = 3
    }
}
