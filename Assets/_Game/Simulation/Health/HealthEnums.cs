using System;

namespace Game.Simulation.Health
{
    /// <summary>
    /// Discrete biological health state for an individual or demographic cohort member.
    /// Supports disease-specific progression without forcing homogeneous lifecycles.
    /// </summary>
    public enum HealthCondition : byte
    {
        Healthy = 0,
        Exposed = 1,
        Incubating = 2,
        Symptomatic = 3,
        Recovering = 4,
        Immune = 5,
        ChronicallyImpaired = 6,
        Deceased = 7
    }

    /// <summary>
    /// Etiological categorization of diseases and pathological afflictions.
    /// Data-driven classifications rather than hardcoded universal scripts.
    /// </summary>
    public enum DiseaseClass : byte
    {
        Infectious = 0,
        Waterborne = 1,
        Airborne = 2,
        VectorBorne = 3,
        Foodborne = 4,
        TraumaInjury = 5,
        NutritionalDeficiency = 6,
        Occupational = 7,
        Parasitic = 8,
        Chronic = 9
    }

    /// <summary>
    /// Physical transmission pathway connecting environmental, logistical, and social vectors.
    /// </summary>
    public enum DiseaseTransmissionRoute : byte
    {
        DirectContact = 0,
        Waterborne = 1,
        AirborneDroplet = 2,
        VectorBorne = 3,
        Foodborne = 4,
        TraumaticWound = 5,
        EnvironmentalExposure = 6
    }

    /// <summary>
    /// Historically grounded tiers of medical institutions providing care, inpatient beds, and training.
    /// Gated by historical era, civic infrastructure, and state capacity.
    /// </summary>
    public enum MedicalInstitutionType : byte
    {
        HouseholdHerbalShrine = 0,     // Informal domestic healing
        TempleHealingSanctuary = 1,    // E.g., Egyptian Per-Ankh / House of Life, Mesopotamian Asipu
        CivicInfirmary = 2,            // Municipal inpatient treatment ward
        MilitaryFieldHospital = 3,     // Attached to army formations or supply depots
        FormalMedicalAcademy = 4       // Advanced scholarly training & systematic codification
    }

    /// <summary>
    /// Physical form and preparation methodology of compounded pharmaceutical remedies.
    /// </summary>
    public enum RemedyType : byte
    {
        HerbalInfusion = 0,
        AntisepticPoultice = 1,
        MineralSalve = 2,
        FeverTincture = 3,
        SurgicalSutureCasting = 4,
        NutritionalExtract = 5
    }

    /// <summary>
    /// Institutional and municipal epidemic intervention policies enacted by local or state authorities.
    /// </summary>
    public enum EpidemicResponsePolicy : byte
    {
        None = 0,
        Quarantine = 1,
        EmergencySanitation = 2,
        FieldSanatoriumExpansion = 3,
        MassRemedyDistribution = 4
    }
}
