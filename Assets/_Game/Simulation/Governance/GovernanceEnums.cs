using System;

namespace Game.Simulation.Governance
{
    /// <summary>
    /// Administrative portfolio domains delegable to royal officials and ministers.
    /// </summary>
    public enum GovernancePortfolioType : byte
    {
        None = 0,
        TreasuryAndTaxation = 1,
        AgricultureAndIrrigation = 2,
        MilitaryAndDefense = 3,
        PublicWorksAndInfrastructure = 4,
        ReligiousSanctuariesAndTemples = 5,
        ForeignAffairsAndDiplomacy = 6,
        ScribalKnowledgeAndEducation = 7,
        PublicHealthAndSanitation = 8,
        MonumentalArchitecture = 9
    }

    /// <summary>
    /// Administrative execution status of a royal edict or policy decree.
    /// Captures the historical reality that decrees are not instant RTS commands:
    /// they can be full, partial, delayed, resisted, or thwarted by institutional capacity.
    /// </summary>
    public enum ImplementationStatus : byte
    {
        Pending = 0,
        InProgress = 1,
        FullImplementation = 2,
        PartialImplementation = 3,
        DelayedImplementation = 4,
        ResistedImplementation = 5,
        FailedImplementation = 6,
        Revoked = 7
    }

    /// <summary>
    /// Functional severity of an emergent crisis or situation facing the kingdom.
    /// </summary>
    public enum SituationSeverity : byte
    {
        MinorOpportunity = 0,
        ModerateConcern = 1,
        SevereCrisis = 2,
        CatastrophicEmergency = 3
    }

    /// <summary>
    /// Functional category of an emergent situation surfaced from authoritative simulation state.
    /// </summary>
    public enum SituationCategory : byte
    {
        FamineAndSubsistence = 0,
        EpidemicAndSanitation = 1,
        MilitaryInsecurity = 2,
        FactionalDiscord = 3,
        FiscalInsolvency = 4,
        AdministrativeCorruption = 5,
        InfrastructureDecay = 6,
        CommercialOpportunity = 7,
        IntellectualDiscovery = 8,
        NaturalDisasterRecovery = 9
    }

    /// <summary>
    /// Personality and institutional alignment traits of royal officials and advisors.
    /// </summary>
    public enum AdvisorPersonalityTrait : byte
    {
        HonestAdministrator = 0,
        CorruptEmbezzler = 1,
        ConservativeTraditionalist = 2,
        ZealousReformer = 3,
        AmbitiousFactionary = 4,
        PragmaticTechnocrat = 5,
        MilitantHawk = 6,
        PacifistDiplomat = 7
    }
}
