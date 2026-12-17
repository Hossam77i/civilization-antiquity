using System;

namespace Game.Simulation.Institutions
{
    /// <summary>
    /// Functional category of an administrative or civic institution.
    /// </summary>
    public enum InstitutionCategory : byte
    {
        CentralAdministration = 0,
        RegionalGovernorship = 1,
        JudicialCourt = 2,
        FiscalTreasury = 3,
        LawEnforcement = 4,
        StateArchive = 5,
        PublicWorksBoard = 6,
        ReligiousCouncil = 7
    }

    /// <summary>
    /// Lifecycle and organizational maturity stage of an institution.
    /// </summary>
    public enum InstitutionalMaturity : byte
    {
        Nascent = 0,
        Consolidating = 1,
        Mature = 2,
        Bureaucratized = 3,
        Sclerotic = 4,
        Decadent = 5
    }

    /// <summary>
    /// Legal philosophy and jurisdictional tradition.
    /// </summary>
    public enum LegalTradition : byte
    {
        CustomaryCommon = 0,
        CodifiedStatutory = 1,
        ReligiousSacred = 2,
        AutocraticDecree = 3,
        MixedPluralistic = 4
    }

    /// <summary>
    /// Substantive domain of codified or customary law.
    /// </summary>
    public enum LegalDomain : byte
    {
        PropertyRights = 0,
        DebtAndCredit = 1,
        CommercialContracts = 2,
        CriminalJustice = 3,
        WaterAndLandRights = 4,
        FamilyAndInheritance = 5,
        PublicOrderAndTreason = 6
    }

    /// <summary>
    /// Level and authority scope of a judicial court.
    /// </summary>
    public enum CourtJurisdictionType : byte
    {
        LocalMagistrate = 0,
        ProvincialCourt = 1,
        RoyalHighCourt = 2,
        CommercialTribunal = 3,
        ReligiousEcclesiasticalCourt = 4
    }

    /// <summary>
    /// Formal verdict rendered in a legal dispute or prosecution.
    /// </summary>
    public enum CaseVerdictType : byte
    {
        Pending = 0,
        Acquitted = 1,
        Convicted = 2,
        Settled = 3,
        Dismissed = 4,
        DefaultJudgment = 5
    }

    /// <summary>
    /// Sanction or remediation applied upon legal conviction.
    /// </summary>
    public enum PunishmentType : byte
    {
        None = 0,
        FineRestitution = 1,
        CorporealPunishment = 2,
        EnslavementBondage = 3,
        ExileOstracism = 4,
        ExecutionCapital = 5
    }

    /// <summary>
    /// Nature of primary evidence presented in judicial proceedings.
    /// </summary>
    public enum EvidenceType : byte
    {
        EyewitnessTestimony = 0,
        WrittenContractOrSeal = 1,
        PhysicalArtifact = 2,
        OathOrOrdeal = 3,
        AdministrativeRecord = 4
    }

    /// <summary>
    /// Recruitment and appointment method for civil servants and officials.
    /// </summary>
    public enum AppointmentMechanism : byte
    {
        RoyalAppointment = 0,
        HereditaryPatronage = 1,
        BureaucraticMeritExam = 2,
        VenalSaleOfOffice = 3,
        LocalCouncilElection = 4
    }

    /// <summary>
    /// Hierarchical administrative echelon within the state bureaucracy.
    /// </summary>
    public enum AdministrativeRank : byte
    {
        ScribeClerk = 0,
        AssessorOverseer = 1,
        MagistrateJudge = 2,
        ProvincialGovernor = 3,
        GrandVizierMinister = 4
    }

    /// <summary>
    /// Essential civic and public service maintained by the state.
    /// </summary>
    public enum PublicServiceType : byte
    {
        GranarySurplusReserve = 0,
        IrrigationCanalMaintenance = 1,
        RoadBridgeRepair = 2,
        MunicipalSanitation = 3,
        EmergencyDisasterRelief = 4
    }

    /// <summary>
    /// Structural reform to state administration and governance.
    /// </summary>
    public enum AdministrativeReformType : byte
    {
        CivilServiceMeritocracy = 0,
        StandardizedWeightsMeasures = 1,
        CentralizedLandCadastre = 2,
        JudicialSeparationOfPowers = 3,
        AntiCorruptionInspectorate = 4,
        FiscalCensusModernization = 5,
        ArchivePreservationAct = 6
    }

    /// <summary>
    /// Relationship between imperial center and provincial administration.
    /// </summary>
    public enum ProvincialAutonomyStatus : byte
    {
        DirectCrownRule = 0,
        DevolvedPrefecture = 1,
        TributaryAutonomy = 2,
        ContestedFrontier = 3,
        DissidentRebellion = 4
    }

    /// <summary>
    /// Outcome of an official administrative or fiscal audit.
    /// </summary>
    public enum AuditVerdict : byte
    {
        Pending = 0,
        Clean = 1,
        MinorDiscrepancy = 2,
        MajorEmbezzlement = 3,
        GrossTreasonCorruption = 4
    }

    /// <summary>
    /// Mechanism of tax assessment and collection.
    /// </summary>
    public enum TaxCollectionMethod : byte
    {
        DirectCrownBureaucrats = 0,
        TaxFarmingAuction = 1,
        FeudalTitheQuota = 2,
        MerchantGuildLevy = 3
    }
}
