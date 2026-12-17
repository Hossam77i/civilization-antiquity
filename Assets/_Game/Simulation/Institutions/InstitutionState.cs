using System;

namespace Game.Simulation.Institutions
{
    /// <summary>
    /// Represents an organized administrative organ or department of the state.
    /// </summary>
    public sealed class AdministrativeInstitutionRecord
    {
        public uint InstitutionId { get; set; }
        public uint KingdomId { get; set; }
        public uint SettlementId { get; set; }
        public string Name { get; set; }
        public InstitutionCategory Category { get; set; }
        public InstitutionalMaturity Maturity { get; set; }
        public float BudgetAllocatedDeben { get; set; }
        public float BudgetMaintenanceCostDeben { get; set; }
        public int StaffHeadcount { get; set; }
        public float OperationalEfficiency { get; set; }
        public float CorruptionRate { get; set; }
        public float ReachRadiusKm { get; set; }
        public float ArchiveIntegrity { get; set; }
        public int EstablishedYear { get; set; }

        public AdministrativeInstitutionRecord(
            uint institutionId,
            uint kingdomId,
            uint settlementId,
            string name,
            InstitutionCategory category,
            InstitutionalMaturity maturity,
            float budgetAllocated,
            float maintenanceCost,
            int staffHeadcount,
            float operationalEfficiency,
            float corruptionRate,
            float reachRadiusKm,
            float archiveIntegrity,
            int establishedYear)
        {
            InstitutionId = institutionId;
            KingdomId = kingdomId;
            SettlementId = settlementId;
            Name = name ?? string.Empty;
            Category = category;
            Maturity = maturity;
            BudgetAllocatedDeben = budgetAllocated;
            BudgetMaintenanceCostDeben = maintenanceCost;
            StaffHeadcount = staffHeadcount;
            OperationalEfficiency = operationalEfficiency;
            CorruptionRate = corruptionRate;
            ReachRadiusKm = reachRadiusKm;
            ArchiveIntegrity = archiveIntegrity;
            EstablishedYear = establishedYear;
        }
    }

    /// <summary>
    /// Codified legal statute or recognized customary body of law.
    /// </summary>
    public sealed class LegalStatuteRecord
    {
        public uint StatuteId { get; set; }
        public uint KingdomId { get; set; }
        public LegalDomain Domain { get; set; }
        public LegalTradition Tradition { get; set; }
        public string CodeTitle { get; set; }
        public float SeverityFactor { get; set; }
        public float ProceduralClarity { get; set; }
        public float PropertyProtectionLevel { get; set; }
        public float EnforcementRigidity { get; set; }
        public int EnactedYear { get; set; }

        public LegalStatuteRecord(
            uint statuteId,
            uint kingdomId,
            LegalDomain domain,
            LegalTradition tradition,
            string codeTitle,
            float severityFactor,
            float proceduralClarity,
            float propertyProtectionLevel,
            float enforcementRigidity,
            int enactedYear)
        {
            StatuteId = statuteId;
            KingdomId = kingdomId;
            Domain = domain;
            Tradition = tradition;
            CodeTitle = codeTitle ?? string.Empty;
            SeverityFactor = severityFactor;
            ProceduralClarity = proceduralClarity;
            PropertyProtectionLevel = propertyProtectionLevel;
            EnforcementRigidity = enforcementRigidity;
            EnactedYear = enactedYear;
        }
    }

    /// <summary>
    /// Active or archived judicial case undergoing the legal pipeline:
    /// Complaint -> Investigation -> Evidence -> Hearing -> Verdict -> Appeal -> Enforcement.
    /// </summary>
    public sealed class CourtCaseRecord
    {
        public uint CaseId { get; set; }
        public uint KingdomId { get; set; }
        public uint SettlementId { get; set; }
        public LegalDomain Domain { get; set; }
        public CourtJurisdictionType Jurisdiction { get; set; }
        public uint PlaintiffCohortId { get; set; }
        public uint DefendantCohortId { get; set; }
        public float ClaimValueDeben { get; set; }
        public int DaysInProcess { get; set; }
        public EvidenceType PrimaryEvidence { get; set; }
        public float EvidenceStrength { get; set; }
        public CaseVerdictType Verdict { get; set; }
        public PunishmentType Punishment { get; set; }
        public float CompensationAwardedDeben { get; set; }
        public bool IsWrongfulJudgment { get; set; }
        public bool WasAppealed { get; set; }
        public bool IsResolved { get; set; }
        public int FiledYear { get; set; }

        public CourtCaseRecord(
            uint caseId,
            uint kingdomId,
            uint settlementId,
            LegalDomain domain,
            CourtJurisdictionType jurisdiction,
            uint plaintiffCohortId,
            uint defendantCohortId,
            float claimValueDeben,
            EvidenceType primaryEvidence,
            float evidenceStrength,
            int filedYear)
        {
            CaseId = caseId;
            KingdomId = kingdomId;
            SettlementId = settlementId;
            Domain = domain;
            Jurisdiction = jurisdiction;
            PlaintiffCohortId = plaintiffCohortId;
            DefendantCohortId = defendantCohortId;
            ClaimValueDeben = claimValueDeben;
            DaysInProcess = 0;
            PrimaryEvidence = primaryEvidence;
            EvidenceStrength = evidenceStrength;
            Verdict = CaseVerdictType.Pending;
            Punishment = PunishmentType.None;
            CompensationAwardedDeben = 0f;
            IsWrongfulJudgment = false;
            WasAppealed = false;
            IsResolved = false;
            FiledYear = filedYear;
        }
    }

    /// <summary>
    /// Individual administrative official, judge, magistrate, or scribe.
    /// </summary>
    public sealed class CivilServantRecord
    {
        public uint OfficialId { get; set; }
        public uint KingdomId { get; set; }
        public uint SettlementId { get; set; }
        public string Name { get; set; }
        public AdministrativeRank Rank { get; set; }
        public InstitutionCategory Category { get; set; }
        public AppointmentMechanism AppointmentType { get; set; }
        public float Competence { get; set; }
        public float Loyalty { get; set; }
        public float CorruptionTemptation { get; set; }
        public float SalaryDeben { get; set; }
        public int TenureYears { get; set; }
        public int EmbezzledTotalDeben { get; set; }
        public bool IsDismissed { get; set; }

        public CivilServantRecord(
            uint officialId,
            uint kingdomId,
            uint settlementId,
            string name,
            AdministrativeRank rank,
            InstitutionCategory category,
            AppointmentMechanism appointmentType,
            float competence,
            float loyalty,
            float corruptionTemptation,
            float salaryDeben,
            int tenureYears)
        {
            OfficialId = officialId;
            KingdomId = kingdomId;
            SettlementId = settlementId;
            Name = name ?? string.Empty;
            Rank = rank;
            Category = category;
            AppointmentType = appointmentType;
            Competence = competence;
            Loyalty = loyalty;
            CorruptionTemptation = corruptionTemptation;
            SalaryDeben = salaryDeben;
            TenureYears = tenureYears;
            EmbezzledTotalDeben = 0;
            IsDismissed = false;
        }
    }

    /// <summary>
    /// Formal population census and cadastral survey record.
    /// Distinguishes Ground Truth Population from Recorded Population.
    /// </summary>
    public sealed class CensusRecord
    {
        public uint CensusId { get; set; }
        public uint KingdomId { get; set; }
        public uint SettlementId { get; set; }
        public int YearTaken { get; set; }
        public int GroundTruthPopulation { get; set; }
        public int RecordedPopulation { get; set; }
        public float CoverageQuality { get; set; }
        public int CadastralPlotsRecorded { get; set; }
        public float TotalTaxableValueDeben { get; set; }
        public float ArchiveDegradation { get; set; }

        public CensusRecord(
            uint censusId,
            uint kingdomId,
            uint settlementId,
            int yearTaken,
            int groundTruthPopulation,
            int recordedPopulation,
            float coverageQuality,
            int cadastralPlotsRecorded,
            float totalTaxableValueDeben)
        {
            CensusId = censusId;
            KingdomId = kingdomId;
            SettlementId = settlementId;
            YearTaken = yearTaken;
            GroundTruthPopulation = groundTruthPopulation;
            RecordedPopulation = recordedPopulation;
            CoverageQuality = coverageQuality;
            CadastralPlotsRecorded = cadastralPlotsRecorded;
            TotalTaxableValueDeben = totalTaxableValueDeben;
            ArchiveDegradation = 0f;
        }
    }

    /// <summary>
    /// Provincial administrative center governing center-periphery dynamics.
    /// </summary>
    public sealed class ProvincialAdministrativeNode
    {
        public uint ProvinceId { get; set; }
        public uint KingdomId { get; set; }
        public uint SettlementId { get; set; }
        public string ProvinceName { get; set; }
        public uint GovernorOfficialId { get; set; }
        public ProvincialAutonomyStatus AutonomyStatus { get; set; }
        public float DistanceToCapitalKm { get; set; }
        public int CommunicationLatencyDays { get; set; }
        public float LocalEliteCaptureIndex { get; set; }
        public float AdministrativeComplianceRate { get; set; }
        public float ProvincialRebelliousness { get; set; }
        public float LocalRevenueRetentionRate { get; set; }

        public ProvincialAdministrativeNode(
            uint provinceId,
            uint kingdomId,
            uint settlementId,
            string provinceName,
            uint governorOfficialId,
            ProvincialAutonomyStatus autonomyStatus,
            float distanceToCapitalKm,
            int communicationLatencyDays,
            float localEliteCaptureIndex,
            float administrativeComplianceRate,
            float provincialRebelliousness,
            float localRevenueRetentionRate)
        {
            ProvinceId = provinceId;
            KingdomId = kingdomId;
            SettlementId = settlementId;
            ProvinceName = provinceName ?? string.Empty;
            GovernorOfficialId = governorOfficialId;
            AutonomyStatus = autonomyStatus;
            DistanceToCapitalKm = distanceToCapitalKm;
            CommunicationLatencyDays = communicationLatencyDays;
            LocalEliteCaptureIndex = localEliteCaptureIndex;
            AdministrativeComplianceRate = administrativeComplianceRate;
            ProvincialRebelliousness = provincialRebelliousness;
            LocalRevenueRetentionRate = localRevenueRetentionRate;
        }
    }

    /// <summary>
    /// Public civic service managed and maintained by state apparatus.
    /// </summary>
    public sealed class PublicServiceRecord
    {
        public uint ServiceId { get; set; }
        public uint KingdomId { get; set; }
        public uint SettlementId { get; set; }
        public PublicServiceType ServiceType { get; set; }
        public float MonthlyOperatingCostDeben { get; set; }
        public float MaintenanceCondition { get; set; }
        public float EffectiveCoverageRate { get; set; }
        public int PopulationServed { get; set; }

        public PublicServiceRecord(
            uint serviceId,
            uint kingdomId,
            uint settlementId,
            PublicServiceType serviceType,
            float monthlyOperatingCostDeben,
            float maintenanceCondition,
            float effectiveCoverageRate,
            int populationServed)
        {
            ServiceId = serviceId;
            KingdomId = kingdomId;
            SettlementId = settlementId;
            ServiceType = serviceType;
            MonthlyOperatingCostDeben = monthlyOperatingCostDeben;
            MaintenanceCondition = maintenanceCondition;
            EffectiveCoverageRate = effectiveCoverageRate;
            PopulationServed = populationServed;
        }
    }

    /// <summary>
    /// Audit investigation dispatched by the central anti-corruption inspectorate.
    /// </summary>
    public sealed class AuditRecord
    {
        public uint AuditId { get; set; }
        public uint KingdomId { get; set; }
        public uint TargetInstitutionId { get; set; }
        public uint AuditorOfficialId { get; set; }
        public int DaysRemaining { get; set; }
        public AuditVerdict Verdict { get; set; }
        public float UncoveredEmbezzlementDeben { get; set; }
        public float SeizedAssetsDeben { get; set; }
        public bool IsCompleted { get; set; }

        public AuditRecord(
            uint auditId,
            uint kingdomId,
            uint targetInstitutionId,
            uint auditorOfficialId,
            int durationDays)
        {
            AuditId = auditId;
            KingdomId = kingdomId;
            TargetInstitutionId = targetInstitutionId;
            AuditorOfficialId = auditorOfficialId;
            DaysRemaining = durationDays;
            Verdict = AuditVerdict.Pending;
            UncoveredEmbezzlementDeben = 0f;
            SeizedAssetsDeben = 0f;
            IsCompleted = false;
        }
    }

    /// <summary>
    /// Active structural administrative or institutional reform.
    /// </summary>
    public sealed class ActiveAdministrativeReformRecord
    {
        public uint ReformId { get; set; }
        public uint KingdomId { get; set; }
        public AdministrativeReformType ReformType { get; set; }
        public float ImplementationProgress { get; set; }
        public float BureaucraticResistance { get; set; }
        public float MonthlyBudgetCostDeben { get; set; }
        public int EnactedYear { get; set; }
        public bool IsFullyImplemented { get; set; }

        public ActiveAdministrativeReformRecord(
            uint reformId,
            uint kingdomId,
            AdministrativeReformType reformType,
            float implementationProgress,
            float bureaucraticResistance,
            float monthlyBudgetCostDeben,
            int enactedYear)
        {
            ReformId = reformId;
            KingdomId = kingdomId;
            ReformType = reformType;
            ImplementationProgress = implementationProgress;
            BureaucraticResistance = bureaucraticResistance;
            MonthlyBudgetCostDeben = monthlyBudgetCostDeben;
            EnactedYear = enactedYear;
            IsFullyImplemented = false;
        }
    }

    /// <summary>
    /// Multidimensional State Capacity 2.0 evaluation profile.
    /// 12 orthogonal capacity vectors + aggregate Legitimacy & Fragility indices.
    /// Struct value layout for zero heap allocations.
    /// </summary>
    [Serializable]
    public struct StateCapacity2Profile
    {
        public float AdministrativeReach;
        public float FiscalExtractionEfficiency;
        public float LegalClarityAndRuleOfLaw;
        public float JudicialThroughputAndFairness;
        public float EnforcementCoercivePower;
        public float InformationQualityAndCadastre;
        public float CommunicationSpeed;
        public float InfrastructureQuality;
        public float CrisisResponseReadiness;
        public float AntiCorruptionIntegrity;
        public float InstitutionalMemory;
        public float BureaucraticMeritocracy;

        public float InstitutionalLegitimacyScore;
        public float StateFragilityIndex;

        public float CompositeCapacity =>
            (AdministrativeReach * 0.10f) +
            (FiscalExtractionEfficiency * 0.12f) +
            (LegalClarityAndRuleOfLaw * 0.10f) +
            (JudicialThroughputAndFairness * 0.08f) +
            (EnforcementCoercivePower * 0.10f) +
            (InformationQualityAndCadastre * 0.08f) +
            (CommunicationSpeed * 0.07f) +
            (InfrastructureQuality * 0.08f) +
            (CrisisResponseReadiness * 0.08f) +
            (AntiCorruptionIntegrity * 0.07f) +
            (InstitutionalMemory * 0.06f) +
            (BureaucraticMeritocracy * 0.06f);
    }
}
