using System;

namespace Game.Civics
{
    /// <summary>
    /// The 12 emergent urban specializations for municipalities in the civilization simulation.
    /// Specialization is never selected arbitrarily or pre-ordained; it emerges dynamically from
    /// geography, physical resource deposits, infrastructure, workforce cohorts, and institutions.
    /// </summary>
    public enum UrbanSpecializationType : byte
    {
        UnspecializedTown = 0,
        AgriculturalGranaryHub = 1,
        MiningAndSmeltingCenter = 2,
        IndustrialCraftsManufactory = 3,
        MaritimeHarborAndShipyard = 4,
        FortifiedMilitaryGarrison = 5,
        ScholarlyAndUniversityCenter = 6,
        CommercialFinancialEntrepôt = 7,
        SacredTemplePilgrimageSite = 8,
        MedicalAndSanatoriumCenter = 9,
        CulturalAndTourismDestination = 10,
        AdministrativeCapitalCitadel = 11
    }

    /// <summary>
    /// Functional urban districts comprising a municipality.
    /// Each district provides functional capacities (housing, artisan craft, trade, barracks)
    /// and imposes sanitation and maintenance loads.
    /// </summary>
    public enum UrbanDistrictType : byte
    {
        Residential = 0,
        MarketSquare = 1,
        ArtisanCraftQuarter = 2,
        AdministrativeCitadel = 3,
        TemplePrecinct = 4,
        HarborWharf = 5,
        GranaryWarehouse = 6,
        MilitaryBarracks = 7,
        AgriculturalFringe = 8
    }

    /// <summary>
    /// Civic public works and infrastructure assets erected in municipalities.
    /// Provides critical carrying capacities (potable water, sanitation, storage, fortification)
    /// and requires recurring municipal treasury maintenance to prevent physical decay.
    /// </summary>
    public enum InfrastructureType : byte
    {
        AqueductCisternSystem = 0,
        DrainageCanalLatrines = 1,
        GranarySiloComplex = 2,
        DefensiveWallRamparts = 3,
        HarborQuayWharves = 4,
        PavedThoroughfareRoads = 5,
        CivicForumPlaza = 6
    }

    /// <summary>
    /// Physical condition of civic infrastructure assets.
    /// </summary>
    public enum InfrastructureCondition : byte
    {
        Pristine = 0,
        Good = 1,
        Worn = 2,
        Dilapidated = 3,
        Ruined = 4
    }

    /// <summary>
    /// Historical evolution stages for Bronze Age Nile & Levant settlements.
    /// Transitions depend transparently on population, housing, food security,
    /// water/sanitation, production, trade, infrastructure, and civic culture.
    /// </summary>
    public enum SettlementDevelopmentTier : byte
    {
        AgriculturalHamlet = 0,
        GrowingVillage = 1,
        EstablishedTown = 2,
        UrbanCenter = 3,
        AdministrativeCity = 4,
        CeremonialCapital = 5
    }
}
