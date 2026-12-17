#nullable enable
using System;

namespace Game.Simulation.Campaign
{
    /// <summary>
    /// Historical civilization eras.
    /// Eras are not calendar-locked; polities emerge into eras based on material, technological, and institutional conditions.
    /// </summary>
    public enum HistoricalEra : byte
    {
        Prehistoric = 0,
        Archaic = 1,
        BronzeAge = 2,
        IronAge = 3,
        Classical = 4,
        Medieval = 5,
        EarlyModern = 6,
        Industrial = 7,
        Modern = 8,
        PostModern = 9
    }

    /// <summary>
    /// Master grand campaign scenarios (Scenarios A through T).
    /// </summary>
    public enum CampaignScenarioType : byte
    {
        None = 0,
        ScenarioA_BronzeAgeCollapse = 1,
        ScenarioB_MesopotamianSalinization = 2,
        ScenarioC_ClassicalMediterraneanTrade = 3,
        ScenarioD_SilkRoadEurasianTrade = 4,
        ScenarioE_MedievalFeudalDecentralization = 5,
        ScenarioF_BlackDeathDemographicShock = 6,
        ScenarioG_EarlyModernFiscalMilitaryState = 7,
        ScenarioH_AtlanticTradeEmergence = 8,
        ScenarioI_IndustrialRevolutionCoalEnergy = 9,
        ScenarioJ_LateIndustrialImperialCompetition = 10,
        ScenarioK_ResourceRichStagnation = 11,
        ScenarioL_ResourcePoorManufacturingHub = 12,
        ScenarioM_ClosedAgrarianAutarky = 13,
        ScenarioN_MaritimeThalassocracy = 14,
        ScenarioO_ContinentalHegemon = 15,
        ScenarioP_RapidIndustrialCatchup = 16,
        ScenarioQ_DemographicStagnationAging = 17,
        ScenarioR_InstitutionalDegradationKleptocracy = 18,
        ScenarioS_CivilWarStateFracture = 19,
        ScenarioT_TheLongCivilization1000Year = 20
    }

    /// <summary>
    /// Domain of a societal or civilizational crisis.
    /// </summary>
    public enum CrisisDomain : byte
    {
        Famine = 0,
        Epidemic = 1,
        Financial = 2,
        Energy = 3,
        Demographic = 4,
        SocialUnrest = 5,
        MilitaryDefeat = 6,
        InstitutionalDecay = 7,
        Ecological = 8,
        SupplyChain = 9
    }

    /// <summary>
    /// Dynamic lifecycle phase of an emergent crisis.
    /// </summary>
    public enum CrisisPhase : byte
    {
        Dormant = 0,
        Incubation = 1,
        Escalation = 2,
        Acute = 3,
        Containment = 4,
        Recovery = 5,
        ChronicAftermath = 6
    }

    /// <summary>
    /// Type of causal relation between events in the Historical Chronicle DAG.
    /// </summary>
    public enum CausalRelationType : byte
    {
        DirectCause = 0,
        SecondaryEffect = 1,
        CatalyticFactor = 2,
        MitigatingFactor = 3,
        NecessaryPrecondition = 4,
        FeedbackLoop = 5
    }

    /// <summary>
    /// Holistic civilizational trajectory.
    /// </summary>
    public enum CivilizationTrajectory : byte
    {
        Flourishing = 0,
        Stable = 1,
        Stagnating = 2,
        Overextended = 3,
        InCrisis = 4,
        Collapsing = 5,
        Rebuilding = 6,
        Ascendant = 7
    }

    /// <summary>
    /// Simulation Level of Detail (SimLOD) for multi-millennium campaign scaling.
    /// </summary>
    public enum SimLodLevel : byte
    {
        MicroDaily = 0,
        MesoWeekly = 1,
        MacroMonthly = 2,
        EpochAnnual = 3
    }

    /// <summary>
    /// Cadence for automatic state checkpoints.
    /// </summary>
    public enum CheckpointCadence : byte
    {
        Manual = 0,
        Annual = 1,
        Decadal = 2,
        CenturyScale = 3,
        OnCrisisEvent = 4
    }
}
