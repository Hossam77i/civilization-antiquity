using System;

namespace Game.Simulation.Society
{
    /// <summary>
    /// Granular demographic age bands modeling human physiological life stages.
    /// Invariant: 8 distinct bands capturing early childhood through senescence.
    /// </summary>
    public enum SocietyAgeBand : byte
    {
        Infant = 0,       // 0-4: Critical survival, high infant mortality, maternal dependence
        Child = 1,        // 5-11: Early learning, household chores, primary schooling
        Adolescent = 2,   // 12-16: Apprenticeship, junior agricultural labor, rite of passage
        YoungAdult = 3,   // 17-25: Prime reproductive cohort, military service, career entry
        Adult = 4,        // 26-40: Prime economic productivity, family heads, master craftsmen
        MiddleAge = 5,    // 41-55: Senior leadership, institutional administration, mentorship
        Elder = 6,        // 56-70: Advisory council, master scholars, declining physical labor
        VeryElder = 7     // 71+: Frail elders, high senescence, historical/oral memory keepers
    }

    public enum BiologicalSex : byte
    {
        Male = 0,
        Female = 1
    }

    public enum HouseholdStructureType : byte
    {
        Nuclear = 0,               // Parents and direct offspring
        ExtendedFamily = 1,        // Multi-generational cohabiting household
        PatriarchalClan = 2,       // Broad kinship clan with shared land tenure
        GuildHousehold = 3,        // Master artisan, journeymen, apprentices under one roof
        MonasticCommunal = 4       // Temple or religious communal residence
    }

    public enum MarriageFormType : byte
    {
        Monogamous = 0,
        PolygynousAlliance = 1,    // High-status elites with multiple spouses
        EndogamousClan = 2,        // Preserving clan property within lineage
        ExogamousIntermarriage = 3 // Cross-lineage diplomatic or tribal alliance
    }

    public enum InheritanceSystemType : byte
    {
        PatrilinealPrimogeniture = 0, // Eldest son inherits principal estate
        PartibleEqualDivision = 1,    // Equal division among offspring (fragments estates)
        Ultimogeniture = 2,           // Youngest son inherits hearth
        CorporateTempleInheritance = 3 // Property reverts to temple/guild trust
    }

    public enum EducationInstitutionType : byte
    {
        FamilyApprenticeship = 0,    // Informal household trade transmission
        TempleSanctuarySchool = 1,   // Religious instruction, sacred rites, basic literacy
        ScribalAcademy = 2,          // Formal administrative scribal training, accounting
        PhilosophicalCircle = 3,     // Logic, natural philosophy, mathematics
        MilitaryCadetAcademy = 4,    // Officer tactics, chariot drills, fortification
        ImperialUniversity = 5,      // Advanced jurisprudence, medicine, statecraft
        CraftGuildWorkshop = 6       // Standardized craft guild training
    }

    public enum SkillDomain : byte
    {
        Agriculture = 0,
        AnimalHusbandry = 1,
        Carpentry = 2,
        Masonry = 3,
        Metallurgy = 4,
        Pottery = 5,
        Weaving = 6,
        Navigation = 7,
        Shipbuilding = 8,
        Accounting = 9,
        Administration = 10,
        Medicine = 11,
        Engineering = 12,
        MilitaryTactics = 13,
        TradeCommerce = 14,
        Diplomacy = 15,
        Scholarship = 16,
        ReligiousRitual = 17
    }

    public enum SocialStratumType : byte
    {
        UntouchableBondsperson = 0,  // Debt slaves, captive laborers, unfree persons
        RuralPeasantry = 1,          // Subsistence farmers, tenant cultivators
        UrbanArtisanat = 2,          // Specialized smiths, weavers, potters, stonemasons
        MercantileBurghers = 3,      // Caravan traders, shipowners, shopkeepers
        BureaucraticScribes = 4,     // Royal administrators, tax collectors, accountants
        PriestlyOrder = 5,           // Temple hierarchs, diviners, ritual custodians
        AristocraticNobility = 6,    // Landowning hereditary nobility, warlords
        RulingDynasty = 7            // Royal palace household, sovereign lineage
    }

    public enum StatusDimension : byte
    {
        EconomicWealth = 0,
        PoliticalInfluence = 1,
        SocialStatus = 2,
        LegalPrivilege = 3,
        MilitaryPrestige = 4,
        ReligiousAuthority = 5
    }

    public enum SocialNetworkType : byte
    {
        KinshipClan = 0,
        CraftGuild = 1,
        ReligiousBrotherhood = 2,
        MilitaryRegiment = 3,
        MerchantConsortium = 4,
        PatronClientNetwork = 5
    }

    public enum SocialMovementType : byte
    {
        None = 0,
        GrainTaxRevolt = 1,
        PeasantLandUprising = 2,
        GuildProtectionStrike = 3,
        AbolitionDebtJubilee = 4,
        ReligiousPurification = 5,
        ConstitutionalReform = 6
    }

    public enum SocialReformType : byte
    {
        UniversalGranaryRelief = 0,
        PublicScribalSchoolExpansion = 1,
        PhysicianSanctuaryCharter = 2,
        DebtBondageAbolition = 3,
        AgrarianLandRedistribution = 4,
        GuildEntryLiberalization = 5,
        VeteranLandGrants = 6
    }

    public enum CoercedLaborType : byte
    {
        FreeWageWorker = 0,
        CorveePublicObligation = 1,
        DebtPawnage = 2,
        ChattelBondage = 3
    }
}
