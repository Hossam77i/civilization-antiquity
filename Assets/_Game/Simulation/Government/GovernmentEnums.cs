namespace Game.Simulation.Government
{
    /// <summary>
    /// Historical organizational structure through which supreme authority is exercised.
    /// Fully data-driven; supports Bronze Age palace autocracies to republican assemblies.
    /// Never hardcoded to a modern ministry model.
    /// </summary>
    public enum GovernmentStructureType : byte
    {
        CentralizedPalaceMonarchy = 0, // e.g. Pharaonic Egypt, Mycenaean Wanax
        TempleState = 1,               // e.g. Sumerian Temple-City Ensi
        CityStateCouncil = 2,          // e.g. Phoenician Merchant Oligarchy, Early Greek Polis
        ProvincialEmpire = 3,          // e.g. New Kingdom Satrapy/Viceroyalty, Imperial Rome
        NomadicConfederation = 4,      // e.g. Shasu tribal confederacy, Steppe clans
        FeudalLordship = 5             // Future medieval extension
    }

    /// <summary>
    /// Core organizational category for an administrative institution.
    /// Represents persistent state capabilities staffed by human officials.
    /// </summary>
    public enum InstitutionCategory : byte
    {
        PalaceAdministration = 0,         // Executive coordination, royal household, decrees
        ScribalChanceryAndArchives = 1,   // Cadastral surveys, census, legal records, administrative training
        GranaryAndRationDepartment = 2,   // Storage, grain tax intake, public rationing, famine relief
        TaxAndCadastralAssessment = 3,    // Land measurement, harvest yield assessment, duty enforcement
        TempleEstateAdministration = 4,   // Sacred land management, priestly stipends, temple granaries
        MilitaryCommandAndArmory = 5,     // Muster rolls, weapon procurement, fort garrisons, recruit drill
        PublicWorksAndIrrigation = 6,     // Canals, dikes, roads, monuments, corvée labor oversight
        CustomsAndHarborAuthority = 7,    // Trade inspection, harbor dues, caravan taxes, frontier customs
        TreasuryAndFiscalBureau = 8,      // Metal weight records, salary payment, tribute tracking
        AgriculturalTrialStation = 9,     // Experimental botanical plots, variety acclimatization, soil testing
        LivestockBreedingEstablishment = 10, // Stud paddocks, bloodline selection, draft/war animal breeding
        FarmerTrainingCenter = 11         // Agricultural instruction, apprentice training, practice dissemination
    }

    /// <summary>
    /// Concrete historical tax obligation types.
    /// Avoids anachronistic modern monetary taxation assumptions.
    /// </summary>
    public enum TaxObligationType : byte
    {
        AgriculturalHarvestTithes = 0,   // Physical grain harvested from basin/field parcels
        MarketTransactionTariff = 1,     // Duty collected in silver or goods on market spot sales
        ResourceExtractionRoyalty = 2,   // Physical ore or timber royalty collected from mines/forests
        CorveeLaborLevy = 3,             // Mandatory public labor days drafted from population cohorts
        PropertySilverTax = 4,           // Direct silver tax on wealthy estates and enterprises
        ForeignVassalTribute = 5         // Annual tribute paid by vassal or dependent polities
    }

    /// <summary>
    /// Expenditure budget categories through which a government allocates its resources.
    /// Enforces real economic tradeoffs: spending on military creates opportunity costs for infrastructure.
    /// </summary>
    public enum BudgetExpenditureCategory : byte
    {
        CivilAdministration = 0,         // Salaries for scribes, overseers, judges, palace staff
        MilitaryDefense = 1,             // Soldier stipends, weapon manufacturing, garrison provisions
        InfrastructureAndPublicWorks = 2, // Canals, paved roads, granary construction, port dredging
        EducationAndScribalTraining = 3, // Apprenticeship subsidies, scribal schools, academies
        ResearchAndKnowledge = 4,        // Metallurgical trials, architectural prototyping, astronomy
        EmergencyGrainRelief = 5,        // Famine grain distribution to starving populace
        TreasuryReserves = 6             // Unallocated savings held in royal vault
    }

    /// <summary>
    /// Strategic decree or regulatory policy active in a polity.
    /// </summary>
    public enum PolicyType : byte
    {
        StandardTaxation = 0,
        OppressiveTaxation = 1,
        LightTaxation = 2,
        CorveeMobilizationMandate = 3,
        FreeTradeConcession = 4,
        ProtectionistTariff = 5,
        MilitaryMobilizationDrive = 6,
        EmergencyFamineRelief = 7
    }

    /// <summary>
    /// Individual dimensions of multidimensional State Capacity.
    /// </summary>
    public enum StateCapacityDimension : byte
    {
        Administrative = 0,
        Fiscal = 1,
        Military = 2,
        Economic = 3,
        Educational = 4,
        Knowledge = 5,
        Infrastructure = 6,
        Diplomatic = 7
    }
}
