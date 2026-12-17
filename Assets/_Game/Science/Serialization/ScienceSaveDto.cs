using System;

namespace Game.Science.Serialization
{
    [Serializable]
    public sealed class ScienceSaveDto
    {
        public int SchemaVersion;
        public uint NextObservationId;
        public uint NextHypothesisId;
        public uint NextExperimentId;
        public uint NextKnowledgeId;
        public uint NextTechniqueId;
        public uint NextPrototypeId;
        public uint NextValidationId;
        public uint NextBatchId;
        public uint NextProblemId;
        public uint NextCandidateId;
        public uint NextValidatedProcessId;
        public uint NextStandardProcessId;
        public uint NextTechnologyId;
        public uint NextRetoolingProjectId;
        public uint NextEquipmentId;
        public uint NextProductionCapabilityId;
        public uint NextOpportunityId;
        public uint NextAdoptionId;
        public uint NextKnowledgeDefinitionId;
        public uint NextKnowledgeHoldingId;
        public uint NextArtifactId;
        public uint NextNetworkNodeId;
        public uint NextNetworkEdgeId;
        public uint NextTranslationId;

        public ScientificObservationSaveDto[] Observations;
        public ScientificHypothesisSaveDto[] Hypotheses;
        public ScientificKnowledgeSaveDto[] KnowledgeRecords;
        public ScientificTechniqueSaveDto[] Techniques;
        public PrototypeSaveDto[] Prototypes;
        public ValidationRecordSaveDto[] Validations;
        public ResearchInstitutionSaveDto[] Institutions;
        public ResearchExperimentSaveDto[] Experiments;
        public RegionalScienceProfileSaveDto[] RegionalProfiles;
        public MaterialBatchSaveDto[] MaterialBatches;
        public ResearchProblemSaveDto[] Problems;
        public ValidatedProcessSaveDto[] ValidatedProcesses;
        public StandardProcessSaveDto[] StandardProcesses;
        public TechnologySaveDto[] Technologies;
        public TechnologyProductionRequirementSaveDto[] ProductionRequirements;
        public WorkshopRetoolingProjectSaveDto[] RetoolingProjects;
        public ProductionCapabilitySaveDto[] ProductionCapabilities;
        public InvestmentOpportunitySaveDto[] InvestmentOpportunities;
        public EconomicAdoptionSaveDto[] EconomicAdoptions;
        public KnowledgeDefinitionSaveDto[] KnowledgeDefinitions;
        public KnowledgeHoldingSaveDto[] KnowledgeHoldings;
        public CodifiedKnowledgeArtifactSaveDto[] CodifiedArtifacts;
        public KnowledgeNetworkNodeSaveDto[] NetworkNodes;
        public KnowledgeNetworkEdgeSaveDto[] NetworkEdges;
        public TranslationRecordSaveDto[] TranslationRecords;
        public SecrecyRegimeSaveDto[] SecrecyRegimes;
        public InstitutionalTrustRelationSaveDto[] TrustRelations;
        public ApprenticeshipContractSaveDto[] ApprenticeshipContracts;
        public ScholarMissionSaveDto[] ScholarMissions;
        public LocalAssimilationProjectSaveDto[] AssimilationProjects;
    }

    [Serializable]
    public struct QualityVectorSaveDto
    {
        public float Completeness;
        public float Accuracy;
        public float Specificity;
        public float Reproducibility;
    }

    [Serializable]
    public sealed class ScientificObservationSaveDto
    {
        public uint ObservationId;
        public uint ObserverAgentId;
        public byte Domain;
        public uint SettlementId;
        public ushort TerritoryId;
        public int Year;
        public byte Month;
        public byte Day;
        public string PhenomenonTag;
        public float MeasuredValue;
        public float ExpectedValue;
        public float ObservationQuality;
        public float EnvironmentalContext;
        public ushort ReplicationCount;
        public float DocumentationQuality;
        public string Provenance;
        public uint ParentExperimentId;
    }

    [Serializable]
    public sealed class ScientificHypothesisSaveDto
    {
        public uint HypothesisId;
        public uint[] OriginatingObservationIds;
        public uint ProposerAgentId;
        public string PropositionTag;
        public string ProposedMechanism;
        public byte Domain;
        public float Confidence;
        public byte Status;
        public uint[] SupportingObservationIds;
        public uint[] ContradictoryObservationIds;
        public string TargetTechniqueTag;
        public int Year;
        public byte Month;
        public byte Day;
    }

    [Serializable]
    public sealed class ScientificKnowledgeSaveDto
    {
        public uint KnowledgeId;
        public byte Domain;
        public byte Tier;
        public string CanonicalTag;
        public uint[] SourceHypothesisIds;
        public uint[] SourceObservationIds;
        public float Confidence;
        public QualityVectorSaveDto Quality;
        public uint PrimaryDiscovererAgentId;
        public uint OriginInstitutionId;
        public int Year;
        public byte Month;
        public byte Day;
        public byte VerificationState;
        public byte Accessibility;
        public int TotalReplications;
        public float CodificationLevel;
        public float ActivePracticeFrequency;
        public bool IsFalsified;
    }

    [Serializable]
    public sealed class ScientificTechniqueSaveDto
    {
        public uint TechniqueId;
        public uint OriginatingKnowledgeId;
        public string ProcedureTag;
        public string Description;
        public byte Domain;
        public byte RequiredProfession;
        public byte RequiredSkillTier;
        public float RequiredApparatusTier;
        public string RequiredConditions;
        public float Reproducibility;
        public byte Status;
        public int Year;
        public byte Month;
        public byte Day;
    }

    [Serializable]
    public sealed class PrototypeSaveDto
    {
        public uint PrototypeId;
        public uint TechniqueId;
        public string ArtifactDesignation;
        public uint[] CreatorAgentIds;
        public uint InstitutionId;
        public float PerformanceMetric;
        public ushort DefectCount;
        public ushort IterationCount;
        public byte ValidationState;
        public int Year;
        public byte Month;
        public byte Day;
        public string[] MaterialComponentReferences;
    }

    [Serializable]
    public sealed class ValidationRecordSaveDto
    {
        public uint ValidationId;
        public uint PrototypeId;
        public uint TechniqueId;
        public ushort IndependentReplications;
        public ushort SuccessfulReplications;
        public float EvidenceQuality;
        public float ValidationConfidence;
        public uint[] ValidatingAgentIds;
        public uint[] ValidatingInstitutionIds;
        public int Year;
        public byte Month;
        public byte Day;
        public bool IsFullyValidated;
    }

    [Serializable]
    public sealed class ResearchInstitutionSaveDto
    {
        public uint InstitutionId;
        public uint SettlementId;
        public uint PolityId;
        public string Name;
        public byte Category;
        public float ApparatusTier;
        public int ArchiveScrollCount;
        public float MonthlyOperatingBudgetSilver;
        public ushort ResearcherCapacity;
        public uint[] ActiveResearcherIds;
        public ushort ApprenticeCapacity;
        public uint[] ActiveApprenticeIds;
        public uint[] StoredKnowledgeIds;
        public bool IsOperational;
    }

    [Serializable]
    public sealed class ResearchExperimentSaveDto
    {
        public uint ExperimentId;
        public uint LeadResearcherId;
        public uint[] AssistingResearcherIds;
        public uint InstitutionId;
        public uint HypothesisId;
        public byte TargetDomain;
        public string ExperimentalProcedure;
        public float AllocatedFundingSilver;
        public float AllocatedLaborHours;
        public ushort DurationDays;
        public ushort ElapsedDays;
        public byte Lifecycle;
        public byte Outcome;
        public float ApparatusTier;
        public float ExpectedObservationValue;
        public float ActualObservationValue;
        public uint[] ProducedObservationIds;
        public float ResultingKnowledgeDelta;
        public uint ResultingTechniqueId;
        public uint LinkedMaterialProcessId;
        public int StartYear;
        public byte StartMonth;
        public byte StartDay;
        public int EndYear;
        public byte EndMonth;
        public byte EndDay;

        // Stage 2.1-C-C Extensions
        public uint CandidateId;
        public uint ProblemId;
        public byte ExperimentType;
        public byte Status;
        public byte TerminalOutcome;
        public byte FailureMode;
        public uint ParentRecordId;
        public byte ReplicationLevel;
        public int PriorReplications;
        public string FailureDiagnostics;
        public bool SufficientEvidenceForFutureValidation;
        public ExperimentProcessConditionsSaveDto ProcessConditions;
        public ExperimentControlSaveDto Controls;
        public ExperimentMeasurementSaveDto[] Measurements;
        public QualityVectorSaveDto ObservationQuality;
        public uint[] ResultingKnowledgeRecordIds;
        public ExperimentInputRequirementSaveDto[] Inputs;
        public string[] EquipmentTags;
    }

    [Serializable]
    public struct ExperimentProcessConditionsSaveDto
    {
        public float RequiredTemperatureC;
        public float AchievedTemperatureC;
        public float RequiredDurationHours;
        public float ActualDurationHours;
        public byte Fuel;
        public float ConsumedFuelKg;
        public byte Atmosphere;
        public bool ForcedDraft;
        public float FurnaceTier;
        public float EnvironmentalContamination;
    }

    [Serializable]
    public struct ExperimentControlSaveDto
    {
        public bool HasControl;
        public uint ControlProcessId;
        public float ControlYieldRatio;
        public float ControlFuelConsumedKg;
        public float ControlDefectRate;
        public float TreatmentYieldRatio;
        public float TreatmentFuelConsumedKg;
        public float TreatmentDefectRate;
    }

    [Serializable]
    public struct ExperimentMeasurementSaveDto
    {
        public string MeasurementType;
        public float ExpectedValue;
        public float ObservedValue;
        public string Unit;
        public float MeasurementError;
        public float Confidence;
    }

    [Serializable]
    public struct ExperimentInputRequirementSaveDto
    {
        public uint MaterialId;
        public float RequiredMassKg;
        public float MinPurity;
        public bool IsSubstitute;
        public uint SubstitutedMaterialId;
    }

    [Serializable]
    public sealed class RegionalScienceProfileSaveDto
    {
        public uint RegionId;
        public byte CurrentLOD;
        public int KnownKnowledgeCount;
        public float MeanKnowledgeQuality;
        public int ActiveExperimentsCount;
        public float ResearcherDensity;
        public float ApparatusTierAverage;
    }

    [Serializable]
    public sealed class MaterialBatchSaveDto
    {
        public uint BatchId;
        public uint MaterialId;
        public float MassKg;
        public byte State;
        public float TemperatureCelsius;
        public float Purity;
        public float Quality;
        public string Provenance;
        public ushort ProcessingStepsCount;
        public MaterialPropertyVectorSaveDto Properties;
    }

    [Serializable]
    public struct MaterialPropertyVectorSaveDto
    {
        public float HardnessMohs;
        public float TensileStrengthMpa;
        public float CompressiveStrengthMpa;
        public float Ductility;
        public float MeltingPointCelsius;
        public float CorrosionResistance;
        public float ThermalConductivity;
        public float ElectricalConductivity;
        public float DensityGramsPerCm3;
        public float HeatResistanceCelsius;
    }

    [Serializable]
    public sealed class ResearchProblemSaveDto
    {
        public uint ProblemId;
        public string DeduplicationKey;
        public string Title;
        public byte Category;
        public uint Domains;
        public ProblemContextSaveDto Context;
        public ProblemEvidenceSaveDto Evidence;
        public ProblemOwnershipSaveDto Ownership;
        public byte Lifecycle;
        public byte SeverityTier;
        public float SeverityScore;
        public float Urgency;
        public float PriorityScore;
        public int DetectedYear;
        public byte DetectedMonth;
        public byte DetectedDay;
        public int UpdatedYear;
        public byte UpdatedMonth;
        public byte UpdatedDay;
        public uint ParentRecordId;
        public uint ChronicleRecordId;
        public ProblemResolutionSaveDto Resolution;
        public CapabilityCandidateSaveDto[] Candidates;
    }

    [Serializable]
    public sealed class ProblemEvidenceSaveDto
    {
        public float ObservedStock;
        public float ObservedDemand;
        public float ObservedPrice;
        public float BaselinePrice;
        public float ObservedYield;
        public float ExpectedYield;
        public float ObservedFailureRate;
        public float ObservedCapacity;
        public float ObservedShortfall;
        public int DurationDays;
        public int AffectedPopulation;
        public float EconomicImpactDeben;
        public float StrategicRisk;
        public float CustomMetric;
        public string EvidenceDescription;
    }

    [Serializable]
    public sealed class ProblemContextSaveDto
    {
        public uint OriginSettlementId;
        public uint KingdomId;
        public ushort TerritoryId;
        public uint TargetCommodityId;
        public uint TargetEntityId;
        public MaterialPropertyVectorSaveDto DesiredProperties;
        public float MaxTolerableCostDeben;
        public float MinTolerableQuality;
    }

    [Serializable]
    public sealed class ProblemOwnershipSaveDto
    {
        public byte Scope;
        public uint PrimaryEntityId;
        public uint SecondaryEntityId;
        public int AffectedPopulationEstimate;
    }

    [Serializable]
    public sealed class ProblemResolutionSaveDto
    {
        public bool IsResolved;
        public byte ResolutionType;
        public uint ResolvingEntityId;
        public int ResolvedYear;
        public byte ResolvedMonth;
        public byte ResolvedDay;
        public string ResolutionSummary;
    }

    [Serializable]
    public sealed class CapabilityCandidateSaveDto
    {
        public uint CandidateId;
        public uint ProblemId;
        public string Title;
        public byte Type;
        public CandidateDeduplicationKeySaveDto Key;
        public CandidateInputSaveDto[] Inputs;
        public CandidateOutputSaveDto[] Outputs;
        public CandidateProcessSaveDto Process;
        public CandidatePrerequisitesSaveDto Prerequisites;
        public CandidateProvenanceSaveDto Provenance;
        public PhysicalFeasibilitySaveDto Feasibility;
        public float ExpectedBenefit;
        public float Risk;
        public float EstimatedCostDeben;
        public float RankScore;
        public int GenerationYear;
        public byte GenerationMonth;
        public byte GenerationDay;
    }

    [Serializable]
    public struct CandidateDeduplicationKeySaveDto
    {
        public uint ProblemId;
        public byte CandidateType;
        public uint GenerationRuleId;
        public uint ProcessId;
        public uint PrimaryInputMaterialId;
        public uint SecondaryInputMaterialId;
        public uint PrimaryOutputMaterialId;
        public uint ParameterHash;
    }

    [Serializable]
    public struct CandidateInputSaveDto
    {
        public uint MaterialId;
        public float MassKg;
        public float MinPurity;
        public bool IsSubstitute;
        public uint SubstitutedMaterialId;
    }

    [Serializable]
    public struct CandidateOutputSaveDto
    {
        public uint MaterialId;
        public float MassKg;
        public bool IsPrimaryTarget;
        public bool IsByproduct;
        public float ExpectedPurity;
    }

    [Serializable]
    public sealed class CandidateProcessSaveDto
    {
        public uint BaseProcessId;
        public string CanonicalTag;
        public float ProposedTemperatureC;
        public float ProposedDurationHours;
        public byte ProposedFuel;
        public float ProposedFuelMassKg;
        public byte ProposedAtmosphere;
        public bool RequiresForcedDraft;
        public string[] RequiredEquipmentTags;
        public byte RequiredMinSkill;
        public MaterialPropertyVectorSaveDto EstimatedProperties;
    }

    [Serializable]
    public sealed class CandidatePrerequisitesSaveDto
    {
        public uint[] RequiredMaterialIds;
        public uint[] RequiredKnowledgeIds;
        public uint[] RequiredTechniqueIds;
        public string[] RequiredEquipmentTags;
        public byte RequiredMinSkill;
        public float RequiredTemperatureC;
        public float RequiredEnergyMJ;
    }

    [Serializable]
    public sealed class CandidateProvenanceSaveDto
    {
        public uint ProblemId;
        public uint GenerationRuleId;
        public string RuleName;
        public string Rationale;
        public uint ParentRecordId;
        public int GenerationYear;
        public byte GenerationMonth;
        public byte GenerationDay;
        public uint[] SourceKnowledgeIds;
        public uint[] AvailableMaterialIds;
    }

    [Serializable]
    public struct PhysicalFeasibilitySaveDto
    {
        public byte Status;
        public ushort Diagnostics;
        public float FeasibilityScore;
        public float RequiredTemperatureC;
        public float MaxAchievableTemperatureC;
        public string PrimaryBlockerDescription;
    }

    [Serializable]
    public struct ValidationEvidenceMatrixSaveDto
    {
        public float Consistency;
        public float Accuracy;
        public float Specificity;
        public float Reproducibility;
        public float Independence;
        public float EnvironmentalCoverage;
        public float BoundaryCoverage;
        public float ProcessStability;
        public float MeasurementConfidence;
        public ushort TotalTrialsCount;
        public ushort SuccessfulTrialsCount;
        public ushort FailedTrialsCount;
        public ushort IndependentReplicationsCount;
        public ushort DistinctInstitutionsCount;
    }

    [Serializable]
    public sealed class ValidatedProcessSaveDto
    {
        public uint ValidatedProcessId;
        public uint CandidateId;
        public uint ProblemId;
        public uint OriginatingExperimentId;
        public string Title;
        public byte Domain;

        public uint[] SupportingObservationIds;
        public uint[] SupportingKnowledgeIds;
        public uint[] ReplicationIds;

        public ExperimentInputRequirementSaveDto[] InputMaterials;
        public CandidateOutputSaveDto[] OutputMaterials;
        public string[] RequiredEquipmentTags;
        public string[] RequiredTools;

        public float OperatingTemperatureMinC;
        public float OperatingTemperatureMaxC;
        public float OperatingDurationMinHours;
        public float OperatingDurationMaxHours;
        public byte Fuel;
        public byte Atmosphere;
        public bool RequiresForcedDraft;
        public string CoolingRequirement;

        public byte RequiredMinSkill;
        public byte RequiredResearchCapability;

        public float ExpectedYieldRatio;
        public float ExpectedQuality;
        public float ExpectedDefectRate;

        public ValidationEvidenceMatrixSaveDto EvidenceMatrix;
        public byte Status;
        public byte[] KnownFailureModes;
        public string OperatingLimits;
        public string EnvironmentalConstraints;

        public int ValidationYear;
        public byte ValidationMonth;
        public byte ValidationDay;
        public uint[] ValidatingResearcherIds;
        public uint InstitutionId;
        public uint PolityId;
        public uint ParentRecordId;
    }

    [Serializable]
    public sealed class StandardProcessSaveDto
    {
        public uint StandardProcessId;
        public uint ValidatedProcessId;
        public string CanonicalTag;
        public string Description;

        public ExperimentInputRequirementSaveDto[] InputRequirements;
        public float MaterialPurityThreshold;
        public uint PrimaryOutputMaterialId;

        public float TargetTemperatureC;
        public float ToleranceTemperatureC;
        public float TargetDurationHours;
        public float ToleranceDurationHours;

        public byte RequiredFuel;
        public float EstimatedFuelMassKg;
        public byte Atmosphere;
        public bool RequiresForcedDraft;

        public string[] RequiredEquipmentTags;
        public string[] RequiredTools;
        public byte OperatorMinSkill;

        public string QualityControlProtocol;
        public float ExpectedOutputYieldRatio;
        public float DefectToleranceRatio;
        public string SafetyProtocol;
        public string EnvironmentalOperatingEnvelope;
    }

    [Serializable]
    public struct TechnologyPerformanceEnvelopeSaveDto
    {
        public float YieldRatio;
        public float OutputPurity;
        public float ProcessCycleHours;
        public float DefectRate;
        public float EnergyEfficiencySavingsRatio;
        public byte ScalabilityTier;
    }

    [Serializable]
    public sealed class TechnologySaveDto
    {
        public uint TechnologyId;
        public uint SourceValidatedProcessId;
        public uint OriginatingCandidateId;
        public uint OriginatingProblemId;

        public string Name;
        public string CanonicalSignature;
        public byte Domain;
        public string ScientificBasis;

        public uint[] RequiredKnowledgeIds;
        public uint[] RequiredMaterials;
        public string[] RequiredEquipmentTags;
        public string[] RequiredTools;
        public byte RequiredMinSkill;

        public uint StandardProcessId;
        public TechnologyPerformanceEnvelopeSaveDto PerformanceEnvelope;
        public string OperatingLimits;

        public float EvidenceQuality;
        public float Reproducibility;
        public float Confidence;

        public int DiscoveryYear;
        public byte DiscoveryMonth;
        public byte DiscoveryDay;
        public uint DiscoveringInstitutionId;
        public uint[] DiscoveringResearcherIds;
        public uint PolityId;

        public byte Availability;
        public uint ParentRecordId;
    }

    [Serializable]
    public sealed class WorkshopEquipmentSaveDto
    {
        public uint EquipmentId;
        public string Name;
        public byte Subsystem;
        public float MaxTemperatureC;
        public float ThermalStability;
        public float CapacityKg;
        public float PrecisionRating;
        public bool DraftCapability;
        public float PressureTolerance;
        public float Durability;
        public float WearRate;
        public float MeasurementCapability;
        public string[] EquipmentTags;
    }

    [Serializable]
    public sealed class TechnologyProductionRequirementSaveDto
    {
        public uint TechnologyId;
        public uint StandardProcessId;
        public string[] RequiredEquipmentTags;
        public float MinOperatingTemperatureC;
        public float MinBatchCapacityKg;
        public bool RequiresForcedDraft;
        public string[] RequiredTools;
        public string[] RequiredWorkshopFeatures;
        public ExperimentInputRequirementSaveDto[] RequiredConstructionMaterials;
        public byte RequiredFuelType;
        public float RequiredFuelMassPerBatchKg;
        public byte RequiredMinSkill;
        public int RequiredWorkerCount;
        public float RequiredTrainingHours;
        public float RequiredCapitalDeben;
        public int RequiredConstructionDays;
        public int RequiredCalibrationTrials;
        public string RequiredQualityControlProtocol;
        public string RequiredInfrastructure;
        public string EnvironmentalRequirements;
        public byte MinimumWorkshopScale;
        public uint[] RequiredKnowledgeAccess;
    }

    [Serializable]
    public sealed class WorkshopRetoolingProjectSaveDto
    {
        public uint RetoolingProjectId;
        public uint WorkshopId;
        public uint TechnologyId;
        public uint StandardProcessId;
        public byte Status;
        public byte Stage;
        public int StartYear;
        public byte StartMonth;
        public byte StartDay;
        public int ExpectedCompletionYear;
        public byte ExpectedCompletionMonth;
        public byte ExpectedCompletionDay;
        public int ActualCompletionYear;
        public byte ActualCompletionMonth;
        public byte ActualCompletionDay;

        public float RequiredCapitalDeben;
        public float SpentCapitalDeben;

        public ExperimentInputRequirementSaveDto[] RequiredMaterials;
        public ExperimentInputRequirementSaveDto[] ConsumedMaterials;

        public string[] RequiredEquipmentTags;
        public WorkshopEquipmentSaveDto[] InstalledEquipment;

        public string[] RequiredTools;
        public string[] InstalledTools;

        public int RequiredWorkerCount;
        public uint[] AssignedWorkerIds;
        public uint MasterPersonId;
        public uint AssignedExpertAgentId;

        public float RequiredTrainingHours;
        public float CompletedTrainingHours;

        public float ConstructionProgress;
        public float CalibrationProgress;
        public int CalibrationTrialsRun;
        public int RequiredCalibrationTrials;

        public int DowntimeDays;
        public bool IsHybridTransition;

        public int TrialProductionCount;
        public int SuccessfulTrialCount;
        public float LastTrialYieldRatio;
        public float LastTrialDefectRate;

        public int FailureCount;
        public string LastFailureReason;
        public ushort BlockerFlags;
        public uint ParentRecordId;
    }

    [Serializable]
    public sealed class ProductionCapabilitySaveDto
    {
        public uint CapabilityId;
        public uint WorkshopId;
        public uint TechnologyId;
        public uint StandardProcessId;

        public float MaximumBatchSizeKg;
        public float ExpectedYieldRatio;
        public float ExpectedQuality;
        public float DefectRate;

        public int RequiredWorkers;
        public byte RequiredMinSkill;
        public string[] RequiredEquipmentTags;

        public string OperatingConditions;
        public float ThroughputKgPerDay;
        public float BatchesPerDay;
        public float FuelConsumptionKgPerDay;
        public byte ScaleTier;

        public int StartYear;
        public byte StartMonth;
        public byte StartDay;
        public string CapabilityEvidence;
        public uint ParentRecordId;
        public bool IsOperational;
    }

    [Serializable]
    public sealed class InvestmentOpportunitySaveDto
    {
        public uint OpportunityId;
        public uint WorkshopId;
        public uint TechnologyId;
        public uint ProductionCapabilityId;
        public uint ActorId;

        public int StartYear;
        public byte StartMonth;
        public byte StartDay;

        public float RawMaterialCostPerUnit;
        public float FuelCostPerUnit;
        public float LaborCostPerUnit;
        public float TotalCostPerUnit;
        public float ExpectedSellingPrice;
        public float GrossMarginPerUnit;
        public float ExpectedWeeklyOutputUnits;
        public float ProjectedWeeklyRevenue;
        public float ProjectedWeeklyOperatingCost;
        public float ProjectedWeeklyNetCashFlow;
        public float AnnualizedROI;
        public float PaybackPeriodWeeks;

        public float InitialCapitalDeben;
        public float RequiredWorkingCapitalDeben;
        public float ContingencyCapitalDeben;
        public float TotalRequiredCapitalDeben;

        public byte Status;
        public string DecisionReason;
        public float CommittedCapitalDeben;
    }

    [Serializable]
    public sealed class EconomicAdoptionSaveDto
    {
        public uint AdoptionId;
        public uint WorkshopId;
        public uint TechnologyId;
        public uint ProductionCapabilityId;
        public uint ActorId;
        public uint EnterpriseId;
        public uint OpportunityId;

        public int StartYear;
        public byte StartMonth;
        public byte StartDay;

        public byte Status;
        public float MaxCapacityKgPerDay;
        public float PlannedProductionKgPerDay;
        public float ActualProductionKgPerDay;
        public float CapacityUtilization;

        public float WorkingCapitalBalanceDeben;
        public float CumulativeRevenueDeben;
        public float CumulativeOperatingExpensesDeben;
        public float CumulativeNetProfitDeben;
        public float CumulativeProducedUnits;

        public int ConsecutiveUnprofitableWeeks;
        public byte SuspensionReason;
    }

    [Serializable]
    public sealed class KnowledgeSubjectSaveDto
    {
        public byte Domain;
        public string PrimaryMaterial;
        public string SecondaryMaterial;
        public string ProcessTag;
        public string TargetPhenomenon;
        public string ToolOrEquipment;
        public string EnvironmentalEnvelope;
        public string MeasurementMetric;
    }

    [Serializable]
    public sealed class KnowledgeProvenanceSaveDto
    {
        public uint ExperimentId;
        public uint ObservationId;
        public uint ReplicationId;
        public uint ValidatedProcessId;
        public uint StandardProcessId;
        public uint LeadResearcherId;
        public uint InstitutionId;
        public uint KingdomId;
        public uint SettlementId;
        public uint ParentRecordId;
    }

    [Serializable]
    public sealed class KnowledgeLineageSaveDto
    {
        public uint ProblemId;
        public uint CandidateId;
        public uint ExperimentId;
        public uint ObservationId;
        public uint ReplicationId;
        public uint ValidationRecordId;
        public uint ValidatedProcessId;
        public uint StandardProcessId;
        public uint TechnologyId;
        public uint PredecessorKnowledgeId;
    }

    [Serializable]
    public sealed class KnowledgeDependencySaveDto
    {
        public uint TargetKnowledgeId;
        public byte DependencyType;
        public uint AlternativeGroupId;
        public float MinimumConfidence;
        public float MinimumMastery;
    }

    [Serializable]
    public sealed class KnowledgeDefinitionSaveDto
    {
        public uint KnowledgeId;
        public string CanonicalName;
        public KnowledgeSubjectSaveDto Subject;
        public byte Form;
        public byte Maturity;
        public byte Tier;
        public QualityVectorSaveDto Quality;
        public float TheoreticalConfidence;
        public float PracticalEfficacy;
        public KnowledgeProvenanceSaveDto Provenance;
        public KnowledgeLineageSaveDto Lineage;
        public KnowledgeDependencySaveDto[] Dependencies;
        public uint[] SupportedTechnologyIds;
        public uint ApplicationFlags;
        public int EarliestYear;
        public byte EarliestMonth;
        public byte EarliestDay;
        public int LatestYear;
        public byte LatestMonth;
        public byte LatestDay;
        public uint Version;
        public uint SupersedesId;
        public string EquivalenceSignature;
        public string PrimaryLanguageTag;
        public byte DefaultAccessPolicy;
        public bool IsActive;
    }

    [Serializable]
    public sealed class KnowledgeHoldingSaveDto
    {
        public uint HoldingId;
        public uint KnowledgeId;
        public byte HolderType;
        public uint HolderId;
        public uint KingdomId;
        public uint SettlementId;
        public byte AccessLevel;
        public float Confidence;
        public float PracticalMastery;
        public float TheoreticalUnderstanding;
        public float CodificationLevel;
        public float TacitDepth;
        public float ExplicitDepth;
        public int LastPracticedYear;
        public byte LastPracticedMonth;
        public byte LastPracticedDay;
        public int LastVerifiedYear;
        public byte LastVerifiedMonth;
        public byte LastVerifiedDay;
        public int LastAccessYear;
        public byte LastAccessMonth;
        public byte LastAccessDay;
        public byte Condition;
        public bool IsActive;
        public float TeachingReadiness;
        public int ExperienceEvidenceCount;
    }

    [Serializable]
    public sealed class CodifiedKnowledgeArtifactSaveDto
    {
        public uint ArtifactId;
        public uint KnowledgeId;
        public byte CreatorHolderType;
        public uint CreatorHolderId;
        public uint CreatorKingdomId;
        public uint CreatorSettlementId;
        public uint InstitutionId;
        public int CreationYear;
        public byte CreationMonth;
        public byte CreationDay;
        public uint LanguageId;
        public byte WritingSystem;
        public byte Medium;
        public byte Domain;
        public string Title;
        public string Summary;
        public float AbstractionLevel;
        public float ProceduralCompleteness;
        public float MeasurementPrecision;
        public float DiagrammaticCompleteness;
        public float PreservationQuality;
        public string KnownLimitations;
        public uint Version;
        public uint ParentArtifactId;
        public uint ParentRecordId;
        public int EarliestYear;
        public byte EarliestMonth;
        public byte EarliestDay;
    }

    [Serializable]
    public sealed class KnowledgeNetworkNodeSaveDto
    {
        public uint NodeId;
        public byte HolderType;
        public uint HolderId;
        public uint KingdomId;
        public uint SettlementId;
        public byte NodeType;
        public ushort TerritoryId;
        public bool IsActive;
    }

    [Serializable]
    public sealed class KnowledgeNetworkEdgeSaveDto
    {
        public uint EdgeId;
        public uint SourceNodeId;
        public uint TargetNodeId;
        public byte EdgeType;
        public float DistanceKm;
        public float RouteQuality;
        public float ContactFrequencyPerYear;
        public float LanguageCompatibility;
        public float InstitutionalCompatibility;
        public float TransmissionCapacity;
        public float Reliability;
        public int StartYear;
        public byte StartMonth;
        public byte StartDay;
        public bool IsActive;
    }

    [Serializable]
    public sealed class TranslationRecordSaveDto
    {
        public uint TranslationId;
        public uint SourceArtifactId;
        public uint TranslatedArtifactId;
        public uint SourceLanguageId;
        public uint TargetLanguageId;
        public byte SourceWritingSystem;
        public byte TargetWritingSystem;
        public byte TranslatorHolderType;
        public uint TranslatorHolderId;
        public uint TranslatorKingdomId;
        public uint TranslatorSettlementId;
        public float TranslatorExplicitUnderstanding;
        public float TranslatorPracticalMastery;
        public float TerminologyCoverage;
        public float ConceptualCompatibility;
        public float MeasurementMismatch;
        public float FidelityScore;
        public byte DominantFriction;
        public int TranslationYear;
        public byte TranslationMonth;
        public byte TranslationDay;
        public uint ParentRecordId;
    }

    [Serializable]
    public sealed class SecrecyRegimeSaveDto
    {
        public uint RegimeId;
        public uint KnowledgeId;
        public byte AuthorityHolderType;
        public uint AuthorityHolderId;
        public uint AuthorityKingdomId;
        public uint AuthoritySettlementId;
        public byte Policy;
        public byte ClearanceRequired;
        public float EnforcementStrictness;
        public float LeakProbability;
        public bool IsActive;
        public int EstablishedYear;
        public byte EstablishedMonth;
        public byte EstablishedDay;
    }

    [Serializable]
    public sealed class InstitutionalTrustRelationSaveDto
    {
        public uint TrustId;
        public byte HolderAType;
        public uint HolderAId;
        public uint HolderAKingdomId;
        public uint HolderASettlementId;
        public byte HolderBType;
        public uint HolderBId;
        public uint HolderBKingdomId;
        public uint HolderBSettlementId;
        public float TrustScore;
        public float EspionageSuspicion;
        public float InformationReliability;
        public float SourceCredibility;
        public int LastInteractionYear;
        public byte LastInteractionMonth;
        public byte LastInteractionDay;
    }

    [Serializable]
    public sealed class ApprenticeshipContractSaveDto
    {
        public uint ContractId;
        public uint KnowledgeId;
        public byte MasterHolderType;
        public uint MasterHolderId;
        public uint MasterKingdomId;
        public uint MasterSettlementId;
        public byte ApprenticeHolderType;
        public uint ApprenticeHolderId;
        public uint ApprenticeKingdomId;
        public uint ApprenticeSettlementId;
        public int StartYear;
        public byte StartMonth;
        public byte StartDay;
        public int RequiredTrials;
        public int CompletedTrials;
        public float TransferFidelity;
        public bool IsCompleted;
        public bool IsTerminated;
    }

    [Serializable]
    public sealed class ScholarMissionSaveDto
    {
        public uint MissionId;
        public uint OriginNodeId;
        public uint DestinationNodeId;
        public uint ScholarAgentId;
        public uint TargetKnowledgeId;
        public uint TargetArtifactId;
        public byte Status;
        public float DistanceKm;
        public int TotalTravelDays;
        public int TotalStudyDays;
        public int TravelDaysRemaining;
        public int StudyDaysRemaining;
        public float LanguageCompatibility;
        public float FidelityAchieved;
        public int StartYear;
        public byte StartMonth;
        public byte StartDay;
        public int CompletedYear;
        public byte CompletedMonth;
        public byte CompletedDay;
    }

    [Serializable]
    public sealed class LocalAssimilationProjectSaveDto
    {
        public uint AssimilationId;
        public uint KnowledgeId;
        public uint WorkshopId;
        public uint SettlementId;
        public byte Status;
        public float Progress;
        public float LocalMaterialSuitability;
        public float ClimateCompatibility;
        public float InstitutionalReadiness;
        public int TrialsConducted;
        public int RequiredTrials;
        public int StartYear;
        public byte StartMonth;
        public byte StartDay;
        public int CompletedYear;
        public byte CompletedMonth;
        public byte CompletedDay;
    }
}
