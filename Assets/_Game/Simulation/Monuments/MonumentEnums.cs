using System;

namespace Game.Simulation.Monuments
{
    /// <summary>
    /// Functional categorization of great public works, monumental architecture, and civic wonders.
    /// Reflects civilizational purpose and societal role.
    /// </summary>
    public enum MonumentCategory : byte
    {
        Religious = 1,
        RoyalPolitical = 2,
        Military = 3,
        Hydraulic = 4,
        Transportation = 5,
        Commercial = 6,
        ScientificEducational = 7,
        Cultural = 8,
        Urban = 9
    }

    /// <summary>
    /// Sequential and conditional lifecycle phases for monumental construction projects.
    /// Governs engineering progression from concept to long-term historical legacy.
    /// </summary>
    public enum MonumentProjectPhase : byte
    {
        Proposed = 0,
        FeasibilityEvaluation = 1,
        Financing = 2,
        SitePreparation = 3,
        Foundations = 4,
        PrimaryStructure = 5,
        SecondaryStructure = 6,
        RoofingAndFinishing = 7,
        DecorationAndAdornment = 8,
        FinalInspection = 9,
        CompletedActive = 10,
        UnderMaintenance = 11,
        Suspended = 12,
        Damaged = 13,
        Abandoned = 14,
        Ruined = 15
    }

    /// <summary>
    /// Political, religious, or economic entity that sponsors and finances a great project.
    /// Determines project purpose, funding mechanisms, legitimacy impact, and faction memory.
    /// </summary>
    public enum ProjectSponsorType : byte
    {
        SovereignRuler = 1,
        RoyalDynasty = 2,
        MunicipalSenate = 3,
        TemplePriesthood = 4,
        MerchantSyndicate = 5,
        MilitaryCommand = 6,
        AristocraticElite = 7,
        ForeignPatron = 8,
        CommunityConsortium = 9
    }

    /// <summary>
    /// Specialized labor cohorts mobilized for monumental construction.
    /// Different phases require distinct combinations of general and highly skilled labor.
    /// </summary>
    public enum LaborCohortType : byte
    {
        CorveeFarmer = 1,
        GeneralLaborer = 2,
        TransportHauler = 3,
        MasterMason = 4,
        Carpenter = 5,
        Metalworker = 6,
        ArchitectEngineer = 7,
        OverseerInspector = 8,
        SpecialistArtisan = 9
    }

    /// <summary>
    /// Emergent historical significance tier of a completed monumental work.
    /// Emerges dynamically from scale, craftsmanship quality, innovation, and generational survival.
    /// </summary>
    public enum MonumentSignificanceTier : byte
    {
        Local = 1,
        Provincial = 2,
        National = 3,
        Civilizational = 4,
        ContinentalWonder = 5,
        WorldWonder = 6
    }

    /// <summary>
    /// Specialized engineering and scientific disciplines required for monumental construction.
    /// Missing disciplines block feasibility and generate research problems in the Science engine.
    /// </summary>
    [Flags]
    public enum EngineeringDiscipline : uint
    {
        None                      = 0,
        StructuralMasonry         = 1 << 0,
        MonumentalFoundations     = 1 << 1,
        HydraulicEngineering     = 1 << 2,
        HeavyTimberCarpentry      = 1 << 3,
        SurveyingAndGeometry      = 1 << 4,
        LiftingAndSledges         = 1 << 5,
        EarthworkAndTerracing     = 1 << 6,
        SubterraneanQuarrying     = 1 << 7,
        DeepHarborCaissons        = 1 << 8,
        MonumentalAcoustics       = 1 << 9
    }
}
