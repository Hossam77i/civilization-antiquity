namespace Game.International.Aid
{
    public enum AidType : byte
    {
        EmergencyCaloricGrain = 0,
        FinancialLiquidityBullion = 1,
        TechnicalEngineeringMission = 2,
        InstitutionalAdministrativeAdvisors = 3,
        DefensiveMilitaryEquipmentAndTrainers = 4,
        InfrastructureGiftConstruction = 5
    }

    public enum AidMissionState : byte
    {
        Proposed = 0,
        Negotiating = 1,
        Accepted = 2,
        InTransit = 3,
        ActiveDeployment = 4,
        Completed = 5,
        DefaultedOrFailed = 6,
        RevokedOrExpelled = 7
    }

    public enum AidMotivation : byte
    {
        HumanitarianFraternal = 0,
        MercantilistMarketAccess = 1,
        StrategicBufferDefense = 2,
        CoerciveDependencyCreation = 3,
        DiplomaticPrestige = 4
    }

    /// <summary>
    /// Extensible dimensions of geopolitical and economic dependency between polities.
    /// </summary>
    public enum DependencyDimension : byte
    {
        FoodStaplesAndCaloricGrain = 0,
        CriticalRawMaterialsAndTimber = 1,
        StrategicMetalsAndTin = 2,
        ForeignSpecialistsAndEngineers = 3,
        TechnologicalBlueprints = 4,
        TradeRouteTransitAccess = 5,
        NavalAndHarborInfrastructure = 6,
        LogisticsAndCarrierTransport = 7,
        MilitaryAllianceAndSecurityGuarantees = 8,
        SovereignDebtAndLiquidityCredit = 9,
        ForeignDirectInvestmentAndConcessions = 10,
        FuelAndEnergySupplies = 11
    }
}
