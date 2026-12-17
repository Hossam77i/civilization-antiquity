using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.International.Research;
using Game.Simulation.Crafts;
using Game.Simulation.Military;
using Game.Simulation.Population;
using Game.Simulation.Resources;
using Game.Science.Serialization;
using Game.Time;

namespace Game.Simulation.World
{
    [Serializable]
    public sealed class TaxPolicySaveRecord
    {
        public byte ObligationType;
        public float RatePercentage;
        public float ExemptionThreshold;
        public bool IsActive;
    }

    [Serializable]
    public sealed class ActivePolicySaveRecord
    {
        public byte PolicyType;
        public string Identifier;
        public string DisplayName;
        public float TaxRateMultiplier;
        public float CorveeLaborDraftRatio;
        public float TariffMultiplier;
        public float MilitarySpendingMultiplier;
        public float ReliefGrainThresholdTons;
        public bool IsActive;
    }

    [Serializable]
    public sealed class InstitutionSaveRecord
    {
        public uint InstitutionId;
        public uint KingdomId;
        public uint SettlementId;
        public byte Category;
        public string Name;
        public float PhysicalIntegrity;
        public float MonthlyMaintenanceCostSilver;
        public float AllocatedMonthlyBudgetSilver;
        public uint ChiefOfficialAgentId;
        public List<uint> StaffAgentIds = new();
        public float InstitutionalExperience;
        public float CorruptionLevel;
        public float OperationalEfficiency;
    }

    [Serializable]
    public sealed class PublicProjectSaveRecord
    {
        public uint ProjectId;
        public ushort DefinitionId;
        public ushort HostTerritoryId;
        public uint HostSettlementId;
        public string InstanceName;
        public byte Stage;
        public float PledgedCapital;
        public float ExpendedCapital;
        public float CompletedLaborHours;
        public float CompletedEngineeringHours;
        public float PhysicalIntegrity;
    }

    [Serializable]
    public sealed class ProjectDefinitionSaveRecord
    {
        public ushort DefinitionId;
        public string Identifier;
        public string DisplayName;
        public byte Category;
        public float TargetTotalCapital;
        public float TargetLaborHoursTotal;
        public float TargetEngineeringHoursTotal;
        public float AnnualMaintenanceBudgetRate;
        public float ArableLandExpansionHectares;
        public float RouteTransportCostReductionRatio;
        public float AdditionalStorageCapacityUnits;
        public float CommercialThroughputBonusRatio;
    }

    [Serializable]
    public sealed class AgronomicVarietySaveRecord
    {
        public uint VarietyId;
        public ushort BaseCropId;
        public string Identifier;
        public string DisplayName;
        public byte VarietyType;
        public uint OriginKingdomId;
        public float BaseYieldMultiplier;
        public float WaterRequirementMultiplier;
        public float FertilizerDemandMultiplier;
        public float DroughtTolerance;
        public float SalinityTolerance;
        public float FloodTolerance;
        public float GDDRequirementMultiplier;
        public float YieldStabilityFactor;
        public float PerishabilityMultiplier;
        public float NutritionalDensityFactor;
        public float SeedRetentionRate;
        public byte PreferredSoil;
        public float RegionalAdaptationScore;
        public bool IsLocallyAdapted;
        public bool IsCommercialized;
        public string TradeoffSummary;
    }

    [Serializable]
    public sealed class LivestockBreedSaveRecord
    {
        public uint BreedId;
        public byte Species;
        public byte BreedType;
        public string Identifier;
        public string DisplayName;
        public uint OriginKingdomId;
        public int GenerationIndex;
        public float DraftPowerScore;
        public float MilkProductionPerWeekLiters;
        public float MeatYieldKgPerAnimal;
        public float FiberWoolQualityScore;
        public float EnduranceAndSpeedScore;
        public float DiseaseResistanceScore;
        public float DroughtToleranceScore;
        public float AnnualFertilityRate;
        public float DailyFeedRequirementKg;
        public float HeatToleranceScore;
        public bool IsForeignStock;
        public bool IsQuarantined;
        public float AcclimatizationProgress;
        public string TradeoffSummary;
    }

    [Serializable]
    public sealed class AgriculturalTrialSaveRecord
    {
        public uint ExperimentId;
        public uint KingdomId;
        public uint SettlementId;
        public byte TrialType;
        public byte Pathway;
        public string Title;
        public ushort TargetCropId;
        public uint TargetVarietyId;
        public byte TargetLivestockSpecies;
        public uint TargetBreedId;
        public uint LeadAgronomistAgentId;
        public uint SponsoringInstitutionId;
        public float PledgedSeedKg;
        public float ExpendedSeedKg;
        public float PledgedCapitalSilverDeben;
        public float ExpendedCapitalSilverDeben;
        public float RequiredLaborHours;
        public float CompletedLaborHours;
        public int RequiredSeasons;
        public int CompletedSeasons;
        public float CurrentUncertainty;
        public float AccumulatedObservations;
        public float EnvironmentalStressFactor;
        public byte Outcome;
        public float ResultingKnowledgeScore;
        public uint ProducedVarietyId;
        public uint ProducedBreedId;
    }

    [Serializable]
    public sealed class AgriculturalKnowledgeSaveRecord
    {
        public uint KnowledgeId;
        public uint KingdomId;
        public string Identifier;
        public string Title;
        public byte Tier;
        public ushort RelatedCropId;
        public float CompetenceScore;
        public bool IsPublicPractice;
        public float GeneralKnowledgeYieldBonus;
        public float WaterEfficiencyBonus;
    }

    [Serializable]
    public sealed class PolitySaveRecord
    {
        public uint KingdomId;
        public string Name;
        public float TreasurySilverDeben;
        public float GranaryGrainTons;
        public uint CapitalSettlementId;
        public byte GovernmentStructureType;
        public float Legitimacy;
        public float Stability;
        public float AverageCorruption;
        public float PublicDiscontent;
        public float AdminBudgetShare;
        public float MilitaryBudgetShare;
        public float InfraBudgetShare;
        public float EduBudgetShare;
        public float ResearchBudgetShare;
        public float ReliefBudgetShare;
        public float AdminCapacity;
        public float FiscalCapacity;
        public float MilitaryCapacity;
        public float EconomicCapacity;
        public float EducationalCapacity;
        public float KnowledgeCapacity;
        public float InfraCapacity;
        public float DiplomaticCapacity;
        public byte LifecycleStage;
        public string LifecycleNarrative;
        public int MonthsInCurrentStage;
        public List<TaxPolicySaveRecord> TaxPolicies = new();
        public List<ActivePolicySaveRecord> ActivePolicies = new();
    }

    [Serializable]
    public sealed class SettlementSaveRecord
    {
        public uint SettlementId;
        public uint KingdomId;
        public ushort TerritoryId;
        public string Name;
        public uint AssociatedMarketId;
        public byte WorkforceFocusMode;
        public uint Priests;
        public uint Scribes;
        public float FoodNeed01 = 0.85f;
        public float HousingNeed01 = 0.85f;
        public float ClothingNeed01 = 0.78f;
        public float HouseholdGoodsNeed01 = 0.78f;
        public float ToolsNeed01 = 0.78f;
        public float CulturalNeed01 = 0.78f;
        public float SecurityNeed01 = 0.85f;
        public float OverallNeedSatisfaction01 = 0.82f;
        public float EducationLiteracyRate01 = 0.15f;
        public string PrimaryUnmetNeedToken = "None";
    }

    [Serializable]
    public sealed class ParcelSaveRecord
    {
        public uint ParcelId;
        public ushort TerritoryId;
        public ushort SettlementId;
        public byte SoilType;
        public byte BaseFertility;
        public byte SoilMoisture;
        public ushort CurrentCropId;
        public byte GrowthStage;
        public byte DaysInCurrentStage;
        public ushort AccumulatedGDD;
        // Schema v5 hydrology & soil persistence fields
        public byte IrrigationAccess = (byte)IrrigationAccessLevel.NaturalBasin;
        public byte Salinity = 10;
        public byte OrganicMatter = 180;
        public byte FloodExposure = 220;
        public byte HealthNormalized = 255;
        public ushort PreviousCropId;
        public ushort AccumulatedMoistureMm;
    }

    [Serializable]
    public sealed class CropSaveRecord
    {
        public ushort CropId;
        public string Identifier;
        public string DisplayName;
        public float OptimalTemperatureC;
        public float BaseTemperatureC;
        public ushort TotalGDDRequired;
        public float BaseYieldKgPerHectare;
        public ushort HarvestCommodityId;
        public ushort ByproductCommodityId;
    }

    [Serializable]
    public sealed class CommodityMarketSaveRecord
    {
        public ushort Commodity;
        public float CurrentStock;
        public float DailySupply;
        public float DailyDemand;
        public float BaselinePrice;
        public float ElasticityExponent;
        public float LastSpotPrice;
    }

    [Serializable]
    public sealed class MarketSaveRecord
    {
        public uint MarketId;
        public ushort SettlementId;
        public ushort TerritoryId;
        public string Name;
        public float TransactionTaxRate;
        public float SecurityRisk;
        public float StorageCapacityUnits;
        public List<CommodityMarketSaveRecord> Commodities = new();
    }

    [Serializable]
    public sealed class MaterialPortionSaveRecord
    {
        public ushort Commodity;
        public float Quantity;
        public bool IsOptional;
    }

    [Serializable]
    public sealed class CraftSaveRecord
    {
        public ushort CraftId;
        public string Identifier;
        public string DisplayName;
        public byte Profession;
        public byte MinimumSkillTier;
        public ushort RequiredTechnologyId;
        public byte RequiredTechStage;
        public float LaborHoursPerBatch;
        public float ToolRequirementTier;
        public List<MaterialPortionSaveRecord> Inputs = new();
        public List<MaterialPortionSaveRecord> Outputs = new();
        public List<MaterialPortionSaveRecord> Byproducts = new();
    }

    [Serializable]
    public sealed class WorkshopSaveRecord
    {
        public uint WorkshopId;
        public uint SettlementId;
        public uint KingdomId;
        public uint EnterpriseId;
        public ushort CraftId;
        public string Name;
        public uint MasterPersonId;
        public uint AssignedExpertAgentId;
        public float ToolEfficiencyMultiplier;
        public float LastWeeklyOutputUnits;
        public byte OperationalStatus;
        public float ProductionEfficiency = 1.0f;
        public float OperatingCostDebenPerWeek;
        public int RequiredWorkers = 10;
        public float ProductionDurationDays = 7f;
        public float CycleProgressDays;
        public float StorageCapacityTons;
        public bool EnforcesStorageCap;
        public string BlockedReason = string.Empty;
        public ushort ConstrainingInputCommodity;
        public bool IsPausedByPlayer;
        public bool IsUnderConstruction;
    }

    [Serializable]
    public sealed class EnterpriseSaveRecord
    {
        public uint EnterpriseId;
        public uint KingdomId;
        public uint OwnerPersonId;
        public string Name;
        public float LiquidCapitalDeben;
        public bool IsForeignOwned;
        public byte OwnershipType;
        public List<uint> OwnedWorkshopIds = new();
    }

    [Serializable]
    public sealed class ResourceSaveRecord
    {
        public uint DepositId;
        public ushort TerritoryId;
        public string Name;
        public ushort Commodity;
        public byte Tier;
        public bool IsRenewable;
        public float InitialReservesTons;
        public float RemainingReservesTons;
        public float TotalExtractedTons;
        public float AccessibilityFactor;
        public float LaborHoursPerTonExtracted;
    }

    [Serializable]
    public sealed class ExtractionJobSaveRecord
    {
        public uint JobId;
        public uint DepositId;
        public uint SettlementId;
        public uint AssignedCohortId;
        public float AllocatedLaborHoursPerWeek;
        public bool IsActive;
    }

    [Serializable]
    public sealed class CohortSaveRecord
    {
        public uint CohortId;
        public uint KingdomId;
        public uint SettlementId;
        public ushort TerritoryId;
        public byte AgeBracket;
        public byte Profession;
        public byte SkillTier;
        public uint Headcount;
        public float EducationProgress;
        public ushort ExperienceDays;
        public float Health;
        public float FoodSatisfaction;
        public uint AffiliatedWorkshopId;
        public uint AffiliatedFormationId;
        public bool IsForeignWorker;
    }

    [Serializable]
    public sealed class IndividualAgentSaveRecord
    {
        public uint AgentId;
        public uint KingdomId;
        public uint SettlementId;
        public ushort TerritoryId;
        public string Name;
        public byte AgeBracket;
        public byte Profession;
        public byte SkillTier;
        public ushort ExperienceDays;
        public float EducationProgress;
        public float WealthSilverDeben;
        public float Health;
        public uint AffiliatedWorkshopId;
        public uint AffiliatedFormationId;
        public uint EmployerEnterpriseId;
        public uint AffiliatedInstitutionId;
        public string OfficeTitle;
        public float Loyalty;
        public float CorruptionTendency;
        public float MonthlySalarySilverDeben;
        public bool IsForeignExpert;
        public uint ActiveContractId;
    }

    [Serializable]
    public sealed class FormationSaveRecord
    {
        public uint FormationId;
        public uint KingdomId;
        public uint SettlementId;
        public string Name;
        public byte FormationType;
        public uint RecruitsCount;
        public uint TrainedSoldiersCount;
        public uint VeteransCount;
        public float OfficerSkillFactor;
        public float TrainingReadiness;
        public uint EquippedWeaponsCount;
        public uint EquippedChariotsCount;
        public byte Branch;
        public uint AssignedCommandNodeId;
        public float Morale = 0.85f;
        public float Fatigue = 0.05f;
        public float Cohesion = 0.90f;
        public uint CasualtiesHistory;
        public float SupplyRationsDays = 14f;
        public float SupplyWaterDays = 7f;
        public uint SupplyMunitions = 1000;
        public float SupplyWeaponsIntegrity = 1.0f;
    }

    [Serializable]
    public sealed class MilitaryOfficerSaveRecord
    {
        public uint OfficerId;
        public uint KingdomId;
        public string Name;
        public byte Rank;
        public float TacticalAcumen;
        public float LeadershipMorale;
        public float DoctrineAptitude;
        public byte PrimaryDoctrine;
        public uint BattlesFought;
        public uint VictoriesCount;
        public uint CasualtiesSustained;
        public uint AcademyPedigree;
        public uint CurrentCommandNodeId;
    }

    [Serializable]
    public sealed class MilitaryCommandNodeSaveRecord
    {
        public uint CommandNodeId;
        public uint KingdomId;
        public uint ParentNodeId;
        public byte Rank;
        public uint AppointedOfficerId;
        public int CommandSpanCapacity;
        public float CommunicationLineIntegrity;
        public List<uint> SubordinateNodeIds = new();
        public List<uint> AssignedFormationIds = new();
    }

    [Serializable]
    public sealed class MilitaryAcademySaveRecord
    {
        public uint AcademyId;
        public uint KingdomId;
        public uint SettlementId;
        public string Name;
        public byte FocusDoctrine;
        public uint CadetsEnrolled;
        public uint GraduationRatePerYear;
        public float FacultyAcumen;
        public float CurriculumQuality;
    }

    [Serializable]
    public sealed class MilitarySupplyDepotSaveRecord
    {
        public uint DepotId;
        public uint KingdomId;
        public uint SettlementId;
        public string Name;
        public float RationsStock;
        public float WaterStock;
        public uint WeaponsStock;
        public uint AmmunitionStock;
        public float MaxCapacity;
    }

    [Serializable]
    public sealed class ParticipantSaveRecord
    {
        public uint KingdomId;
        public ushort ContributedScholarsCount;
        public float ContributedFundingDebenPerMonth;
        public float ContributedMaterialValueDeben;
    }

    [Serializable]
    public sealed class ResearchProjectSaveRecord
    {
        public uint ProjectId;
        public string Identifier;
        public byte Domain;
        public float RequiredTheoreticalProgress;
        public float AccumulatedTheoreticalProgress;
        public float RequiredExperimentalProgress;
        public float AccumulatedExperimentalProgress;
        public byte CurrentStage;
        public bool IsCompleted;
        public List<ParticipantSaveRecord> Participants = new();
    }

    [Serializable]
    public sealed class TechnologySaveRecord
    {
        public ushort TechnologyId;
        public uint KingdomId;
        public string Identifier;
        public byte Domain;
        public byte Stage;
        public float TheoreticalKnowledgeProgress;
        public float PrototypeTestingProgress;
        public ushort TrainedArtisansCount;
        public ushort RequiredArtisansForProduction;
        public bool HasToolingAndMolds;
        public bool HasDedicatedWorkshopBureau;
        public ushort PrerequisiteTechId;
        public ushort PrerequisiteTechId2;
    }

    [Serializable]
    public sealed class ExpertContractSaveRecord
    {
        public uint ContractId;
        public uint ExpertPersonId;
        public uint OriginKingdomId;
        public uint EmployerKingdomId;
        public byte Profession;
        public byte SkillTier;
        public byte ContractType;
        public float MonthlySalaryDeben;
        public ushort DurationMonths;
        public ushort ElapsedMonths;
        public ushort RequiredApprenticeTrainees;
        public ushort TrainedApprenticesCount;
        public float PenaltyEscrowDeposit;
        public bool IsActive;
    }

    [Serializable]
    public sealed class ShipmentSaveRecord
    {
        public uint ShipmentId;
        public uint AssociatedContractId;
        public byte Mode;
        public uint OriginMarketId;
        public uint DestinationMarketId;
        public uint OriginSettlementId;
        public uint DestinationSettlementId;
        public uint SenderKingdomId = 1;
        public ushort Commodity;
        public uint DispatchedQuantity;
        public uint RemainingCargoQuantity;
        public uint CurrentEdgeId;
        public float EdgeTraversedKm;
        public float TargetDistanceKm;
        public float ExpectedSilverRevenueDeben;
        public float TransitCostDeben;
        public float RouteRisk01;
        public bool IsDelivered;
        public bool IsLostOrPlundered;
    }

    [Serializable]
    public sealed class ChronicleSaveRecord
    {
        public uint RecordId;
        public uint ParentRecordId;
        public ushort EventType;
        public uint InitiatorKingdomId;
        public uint TargetKingdomId;
        public ushort TerritoryId;
        public int Year;
        public byte Month;
        public byte Day;
        public byte SeverityTier;
        public string NarrativeSummary;
    }

    [Serializable]
    public sealed class UrbanDistrictSaveRecord
    {
        public uint DistrictId;
        public uint SettlementId;
        public string Name;
        public byte DistrictType;
        public byte Level;
        public uint HousingCapacity;
        public uint OccupancyHeadcount;
        public float SanitationCondition;
        public float EconomicProductivityModifier;
        public float MonthlyMaintenanceCostDeben;
    }

    [Serializable]
    public sealed class MunicipalInfrastructureSaveRecord
    {
        public uint InfrastructureId;
        public uint SettlementId;
        public string Name;
        public byte Type;
        public byte Tier;
        public float OperationalCapacity;
        public float Durability;
        public float MonthlyMaintenanceCost;
    }

    [Serializable]
    public sealed class MunicipalitySaveRecord
    {
        public uint SettlementId;
        public uint KingdomId;
        public string SettlementName;
        public byte CurrentSpecialization;
        public byte DominantEmergingSpecialization;
        public float SpecializationConfidence;
        public byte ConsecutiveDominanceCycles;
        public float[] SpecializationScores = new float[12];
        public float MunicipalTreasuryDeben;
        public float MunicipalTaxRate;
        public float LastMonthlyTaxRevenue;
        public float LastMonthlyMaintenanceSpend;
        public float WaterSupplyCapacity;
        public float CurrentDailyWaterDemand;
        public float WaterStressIndex;
        public float OverallSanitationIndex;
        public float PublicOrderIndex;
        public float FoodSecurityMonths;
        public int NetMigrationBalanceWeekly;
        public byte DevelopmentTier;
        public float DevelopmentScore01;
        public string NextTierBlocker = "None";
        public List<UrbanDistrictSaveRecord> Districts = new();
        public List<MunicipalInfrastructureSaveRecord> Infrastructures = new();
    }

    [Serializable]
    public sealed class DiseaseOutbreakSaveRecord
    {
        public uint OutbreakId;
        public uint SettlementId;
        public uint DiseaseId;
        public uint ExposedCount;
        public uint IncubatingCount;
        public uint SymptomaticCount;
        public uint RecoveringCount;
        public uint ImmuneCount;
        public uint TotalFatalities;
        public uint TotalRecoveries;
        public uint TotalChronicImpairments;
        public uint PeakSymptomatic;
        public ushort DaysActive;
        public bool IsQuarantined;
        public float QuarantineEffectiveness;
        public bool IsActive;
    }

    [Serializable]
    public sealed class RemedyStockSaveRecord
    {
        public uint RemedyId;
        public float Quantity;
    }

    [Serializable]
    public sealed class MedicalInstitutionSaveRecord
    {
        public uint InstitutionId;
        public uint SettlementId;
        public string Name;
        public byte Type;
        public byte Tier;
        public uint InpatientBedCapacity;
        public uint OccupiedBeds;
        public uint AssignedPhysicianCohortId;
        public uint PhysicianHeadcount;
        public float PhysicianSkillLevel;
        public float MonthlyMaintenanceDeben;
        public float SanitationScore;
        public bool QuarantineWardActive;
        public uint PatientsTreatedTotal;
        public uint FatalitiesPreventedTotal;
        public uint TreatmentFailuresTotal;
        public List<RemedyStockSaveRecord> Remedies = new();
    }

    [Serializable]
    public sealed class SettlementHealthSaveRecord
    {
        public uint SettlementId;
        public byte ActivePolicy;
        public ushort PolicyDaysRemaining;
        public float OverallHealthScore;
        public float EffectiveLaborMultiplier;
        public uint WeeklyFatalities;
        public uint TotalHistoricalFatalities;
        public List<DiseaseOutbreakSaveRecord> Outbreaks = new();
        public List<RemedyStockSaveRecord> Stockpile = new();
    }

    [Serializable]
    public sealed class CulturalElementAdoptionSaveRecord
    {
        public uint ElementId;
        public float AdoptionShare;
    }

    [Serializable]
    public sealed class CulturalInstitutionSaveRecord
    {
        public uint InstitutionId;
        public uint SettlementId;
        public string Name;
        public byte Type;
        public byte Tier;
        public uint StaffHeadcount;
        public float StaffPrestige;
        public float MonthlyUpkeepDeben;
        public uint PrimaryElementId;
        public float DiffusionBonusMultiplier;
        public float TourismAttractiveness;
    }

    [Serializable]
    public sealed class CulturalArtifactSaveRecord
    {
        public uint ArtifactId;
        public uint WorkshopId;
        public uint SettlementId;
        public string Name;
        public byte Category;
        public uint AssociatedElementId;
        public float QualityScore;
        public float HistoricalPrestige;
        public byte PhysicalMedium;
        public int CreationDateYear;
        public byte CreationDateMonth;
        public byte CreationDateDay;
        public bool IsMonumental;
    }

    [Serializable]
    public sealed class CulturalFestivalSaveRecord
    {
        public uint FestivalId;
        public uint SettlementId;
        public string Name;
        public byte Type;
        public uint SponsoringElementId;
        public byte DurationDays;
        public byte DaysRemaining;
        public float GrainConsumedPerDay;
        public float LuxuryConsumedPerDay;
        public byte RequiredLuxury;
        public uint ExpectedPilgrimVisitors;
        public float CohesionBonusYield;
        public float PrestigeYield;
        public bool IsActive;
    }

    [Serializable]
    public sealed class HistoricalMemorySaveRecord
    {
        public uint MemoryId;
        public uint SettlementId;
        public ushort EventType;
        public uint CauseChronicleRecordId;
        public int OccurrenceDateYear;
        public byte OccurrenceDateMonth;
        public byte OccurrenceDateDay;
        public float ImpactMagnitude;
        public float DecayRatePerYear;
        public string Narrative;
    }

    [Serializable]
    public sealed class TourismAttractionSaveRecord
    {
        public uint AttractionId;
        public uint SettlementId;
        public string Name;
        public byte Type;
        public float BaseAttractiveness;
        public float PreservationCondition;
        public float AccessibilityScore;
        public uint VisitorCapacityPerMonth;
        public uint CurrentMonthlyVisitors;
    }

    [Serializable]
    public sealed class SettlementCultureSaveRecord
    {
        public uint SettlementId;
        public uint PrimaryLanguageId;
        public float LiteracyRate;
        public float CulturalPrestige;
        public float SocialCohesion;
        public float TourismReputation;
        public float MonthlyHospitalityRevenueDeben;
        public uint MonthlyTouristArrivals;
        public List<CulturalElementAdoptionSaveRecord> Adoptions = new();
        public List<CulturalInstitutionSaveRecord> Institutions = new();
        public List<CulturalArtifactSaveRecord> Artifacts = new();
        public List<CulturalFestivalSaveRecord> Festivals = new();
        public List<HistoricalMemorySaveRecord> Memories = new();
        public List<TourismAttractionSaveRecord> Attractions = new();
    }

    [Serializable]
    public sealed class TerritoryHazardProfileSaveRecord
    {
        public ushort TerritoryId;
        public float FloodVulnerability;
        public float FlashFloodVulnerability;
        public float SeismicVulnerability;
        public float DroughtVulnerability;
        public float StormVulnerability;
        public float PreparednessMitigation;
    }

    [Serializable]
    public sealed class ActiveDisasterSaveRecord
    {
        public uint DisasterId;
        public byte Type;
        public byte Magnitude;
        public uint SettlementId;
        public ushort TerritoryId;
        public int OccurrenceDateYear;
        public byte OccurrenceDateMonth;
        public byte OccurrenceDateDay;
        public byte CurrentPhase;
        public byte PhaseDaysRemaining;
        public uint TotalFatalitiesSustained;
        public uint TotalInjuriesSustained;
        public uint DisplacedPopulation;
        public float InfrastructureDamagePercentage;
        public float AgriculturalDamagePercentage;
        public float MarketStockDamagePercentage;
        public uint AssociatedChronicleRecordId;
        public bool IsResolved;
    }

    [Serializable]
    public sealed class DisasterReconstructionProjectSaveRecord
    {
        public uint ProjectId;
        public uint DisasterId;
        public uint SettlementId;
        public string Name;
        public float RequiredLaborHours;
        public float AccumulatedLaborHours;
        public float RequiredMaterialValueDeben;
        public float CommittedMaterialValueDeben;
        public byte RequiredCommodity;
        public bool IsCompleted;
    }

    // Stage 2.6 Politics, Factions, Elections & Succession Save Records
    [Serializable]
    public sealed class RulerSaveRecord
    {
        public uint AgentId;
        public uint KingdomId;
        public string Name;
        public uint DynastyId;
        public int AgeYears;
        public float Health;
        public int RuleDurationDays;
        public bool IsAlive;
        public uint RegentAgentId;
        public float MilitaryCompetence;
        public float AdministrativeSkill;
        public float DiplomaticFinesse;
        public float PietyScore;
        public float CrueltyOrLeniency;
        public float DynasticLegitimacy;
        public float ReligiousLegitimacy;
        public float MilitaryLegitimacy;
        public float TraditionalLegitimacy;
        public float PopularLegitimacy;
        public float AdministrativeLegitimacy;
        public float EconomicLegitimacy;
    }

    [Serializable]
    public sealed class SocialGroupSaveRecord
    {
        public uint KingdomId;
        public byte GroupType;
        public uint DemographicMass;
        public float WealthSilverDeben;
        public float Satisfaction;
        public float Radicalization;
        public float GrievanceIntensity;
        public byte PrimaryInterest;
    }

    [Serializable]
    public sealed class PoliticalDemandSaveRecord
    {
        public uint DemandId;
        public uint KingdomId;
        public uint FactionId;
        public byte OriginGroup;
        public byte InterestType;
        public byte RequestedReform;
        public float Urgency;
        public int DaysPending;
        public bool IsResolved;
        public bool WasConceded;
        public string NarrativeDescription;
    }

    [Serializable]
    public sealed class PoliticalFactionSaveRecord
    {
        public uint FactionId;
        public uint KingdomId;
        public string Name;
        public byte Type;
        public uint LeaderAgentId;
        public float WealthScore;
        public float ManpowerScore;
        public float MilitaryCoercionScore;
        public float ReligiousAuthorityScore;
        public float InstitutionalAccessScore;
        public float OrganizationLevel;
        public float CohesionScore;
        public float LoyaltyToRuler;
        public float Radicalization;
        public List<byte> MemberGroupTypes = new();
        public List<float> MemberWeights = new();
        public List<PoliticalDemandSaveRecord> Demands = new();
    }

    [Serializable]
    public sealed class PoliticalOfficeSaveRecord
    {
        public uint OfficeId;
        public uint KingdomId;
        public byte OfficeType;
        public string Title;
        public uint CurrentHolderAgentId;
        public uint AffiliatedFactionId;
        public float MonthlySalaryDeben;
        public float CorruptionLeakageRate;
        public int TermDurationDays;
        public int DaysInOffice;
    }

    [Serializable]
    public sealed class PoliticalInstitutionSaveRecord
    {
        public uint InstitutionId;
        public uint KingdomId;
        public string Name;
        public byte Type;
        public int MeetingCadenceDays;
        public int DaysUntilNextSession;
        public byte VotingProcedure;
        public bool HasSuccessionRatificationAuthority;
        public bool HasTaxVetoAuthority;
        public bool HasWarDeclarationAuthority;
        public List<uint> MemberAgentIds = new();
    }

    [Serializable]
    public sealed class SuccessionCandidateSaveRecord
    {
        public uint AgentId;
        public string Name;
        public uint DynastyId;
        public int AgeYears;
        public float ClaimStrength;
        public uint BackingFactionId;
        public float PersonalPrestige;
        public bool IsEligible;
    }

    [Serializable]
    public sealed class SuccessionStateSaveRecord
    {
        public uint KingdomId;
        public byte ActiveLaw;
        public byte CrisisState;
        public uint DesignatedHeirAgentId;
        public uint RegentAgentId;
        public List<SuccessionCandidateSaveRecord> Candidates = new();
    }

    [Serializable]
    public sealed class ElectionSaveRecord
    {
        public uint ElectionId;
        public uint KingdomId;
        public byte TargetOffice;
        public byte SystemType;
        public bool IsActive;
        public int DaysRemaining;
        public uint WinnerAgentId;
        public List<uint> CandidateAgentIds = new();
        public List<int> VoteTallies = new();
        public List<float> CampaignSpending = new();
    }

    [Serializable]
    public sealed class PoliticalConflictSaveRecord
    {
        public uint KingdomId;
        public byte ActiveConflict;
        public int ConflictDurationDays;
        public uint CoupFactionId;
        public float CoupPlanningProgress;
        public bool CoupAttempted;
        public bool CoupSucceeded;
        public uint RebelFactionId;
        public uint RebelOriginSettlementId;
        public uint RebelHeadcount;
        public bool RebellionActive;
        public uint LoyalistFactionId;
        public uint InsurgentFactionId;
        public uint RebelClaimantAgentId;
        public bool CivilWarActive;
        public int TotalCasualties;
    }

    [Serializable]
    public sealed class PolityPoliticalSaveRecord
    {
        public uint KingdomId;
        public RulerSaveRecord Ruler;
        public byte GovernmentStructureType;
        public string StructureName;
        public float BaselineLegitimacy;
        public float BaselineCorruptionResistance;
        public float MaxAdministrativeReachKm;
        public float AdministrativeOverloadThreshold;
        public float CentralizationIndex;
        public List<SocialGroupSaveRecord> SocialGroups = new();
        public List<PoliticalFactionSaveRecord> Factions = new();
        public List<PoliticalOfficeSaveRecord> Offices = new();
        public List<PoliticalInstitutionSaveRecord> Institutions = new();
        public SuccessionStateSaveRecord Succession;
        public ElectionSaveRecord ActiveElection;
        public PoliticalConflictSaveRecord Conflict;
    }

    // Stage 2.7 Diplomacy, Intelligence & Non-State Actors Save Records
    [Serializable]
    public sealed class DiplomaticMemorySaveRecord
    {
        public uint MemoryId;
        public byte MemoryType;
        public int Year;
        public byte Month;
        public byte Day;
        public float Impact;
        public float DecayRatePerYear;
        public string Description;
    }

    [Serializable]
    public sealed class DiplomaticRelationshipSaveRecord
    {
        public uint ActorIdA;
        public uint ActorIdB;
        public float Trust;
        public float Hostility;
        public float Respect;
        public float Fear;
        public float PrestigeDifference;
        public float LegitimacyRecognition;
        public float Dependency;
        public float EconomicInterdependence;
        public float MilitaryCooperation;
        public float CulturalAffinity;
        public float ReligiousAffinity;
        public float StrategicAlignment;
        public float TributeObligationDeben;
        public float GrievanceDebt;
        public bool AtWar;
        public int WarStartYear;
        public byte WarStartMonth;
        public byte WarStartDay;
        public uint WarAggressorId;
        public List<DiplomaticMemorySaveRecord> Memories = new();
    }

    [Serializable]
    public sealed class TreatySaveRecord
    {
        public uint TreatyId;
        public byte Type;
        public uint SignatoryA;
        public uint SignatoryB;
        public int SignYear;
        public byte SignMonth;
        public byte SignDay;
        public int DurationDays;
        public bool IsActive;
        public bool IsBroken;
        public bool DemilitarizedZone;
        public float AnnualTributeDeben;
        public float GrainSupplyGuaranteeTons;
        public float TradeTariffExemption;
        public bool MutualDefense;
        public bool MilitaryAccess;
        public bool HasSecretClause;
        public uint SecretTargetActorId;
        public string SecretClauseDescription;
        public int ViolationCount;
        public int LastViolationYear;
        public byte LastViolationMonth;
        public byte LastViolationDay;
        public uint LastViolatorId;
        public string LastViolationReason;
    }

    [Serializable]
    public sealed class DiplomaticMissionSaveRecord
    {
        public uint MissionId;
        public uint OriginKingdomId;
        public uint DestinationKingdomId;
        public byte MissionType;
        public string EnvoyName;
        public float EnvoyDiplomaticSkill;
        public int DaysInTransit;
        public int TotalTravelDaysRequired;
        public byte Status;
        public float CarriedSilverDeben;
        public float CarriedGrainTons;
        public string OutcomeSummary;
    }

    [Serializable]
    public sealed class IntelligenceReportSaveRecord
    {
        public uint ReportId;
        public uint ObserverActorId;
        public uint SubjectActorId;
        public byte Topic;
        public float EstimatedValue;
        public float ActualValue;
        public float Confidence;
        public int ObsYear;
        public byte ObsMonth;
        public byte ObsDay;
        public int FreshnessDays;
        public byte Reliability;
        public bool IsDeception;
    }

    [Serializable]
    public sealed class CovertOperationSaveRecord
    {
        public uint OperationId;
        public uint InitiatorId;
        public uint TargetId;
        public byte OpType;
        public uint TargetFactionId;
        public uint TargetClaimantId;
        public float PlantedDeceptionValue;
        public float Progress;
        public float InfiltrationLevel;
        public float DiscoveryRisk;
        public float MonthlyFundingSilverDeben;
        public byte Status;
        public int StartYear;
        public byte StartMonth;
        public byte StartDay;
        public string OutcomeSummary;
    }

    [Serializable]
    public sealed class NonStateActorSaveRecord
    {
        public uint ActorId;
        public string Name;
        public byte Type;
        public ushort HomeTerritoryId;
        public uint BaseSettlementId;
        public int Manpower;
        public float WealthDeben;
        public float CombatPower;
        public float Aggression;
        public uint SubsidizedByKingdomId;
        public float MonthlySubsidyDeben;
        public uint MercenaryHiredByKingdomId;
        public float MonthlyRetainerDeben;
        public bool IsUnderContract;
        public int ContractDurationDays;
        public uint RaidingTargetKingdomId;
        public int RaidCount;
        public float PlunderedWealthDeben;
    }

    [Serializable]
    public sealed class ForeignInterferenceSaveRecord
    {
        public uint InterferenceId;
        public uint SponsorKingdomId;
        public uint TargetKingdomId;
        public uint TargetFactionId;
        public uint TargetClaimantId;
        public float MonthlyFundingSilverDeben;
        public bool IsActive;
        public bool IsDiscovered;
    }

    [Serializable]
    public sealed class RefugeeFlowSaveRecord
    {
        public uint FlowId;
        public ushort OriginTerritoryId;
        public uint DestinationSettlementId;
        public int DisplacedHeadcount;
        public float AverageSkillLevel;
        public byte CraftSpecialization;
        public string CulturalTradition;
        public int DaysInTransit;
        public int TotalTransitDays;
        public bool HasArrived;
        public bool CarriesEpidemic;
    }

    // Stage 2.8 Trade, Logistics & Maritime Networks Save Records
    [Serializable]
    public sealed class TradeNodeSaveRecord
    {
        public uint NodeId;
        public byte Type;
        public uint SettlementId;
        public ushort TerritoryId;
        public string Name;
        public uint AssociatedPortId;
        public uint AssociatedStorageId;
        public uint AssociatedCustomsPostId;
        public bool IsChokepoint;
        public byte Chokepoint;
        public float MapCoordX;
        public float MapCoordY;
    }

    [Serializable]
    public sealed class TradeRouteSaveRecord
    {
        public uint RouteId;
        public uint OriginNodeId;
        public uint DestinationNodeId;
        public float DistanceKm;
        public byte Terrain;
        public byte PreferredTransport;
        public float BaseSpeedKmPerDay;
        public float CostPerTonKm;
        public float InsecurityRisk;
        public float TollRate;
        public float DailyCapacityTons;
        public float CurrentThroughputTons;
        public bool IsPassable;
        public bool IsBlockedByWar;
        public bool IsBlockaded;
    }

    [Serializable]
    public sealed class StorageStockSaveEntry
    {
        public ushort Commodity;
        public float Quantity;
    }

    [Serializable]
    public sealed class StorageFacilitySaveRecord
    {
        public uint FacilityId;
        public uint SettlementId;
        public uint KingdomId;
        public string Name;
        public byte Type;
        public float CapacityTons;
        public float SpoilageProtectionFactor;
        public float MaintenanceCostDeben;
        public bool IsOperational;
        public float IncomingReservedTons;
        public float OutgoingReservedTons;
        public float OverflowLostTons;
        public List<StorageStockSaveEntry> StoredStock = new();
    }

    [Serializable]
    public sealed class PortFacilitySaveRecord
    {
        public uint PortId;
        public uint SettlementId;
        public uint KingdomId;
        public string Name;
        public byte Tier;
        public int BerthCapacity;
        public float LoadingThroughputTonsPerDay;
        public float WarehouseCapacityTons;
        public int ShipRepairCapacity;
        public bool HasShipyard;
        public bool IsBlockaded;
        public uint BlockadingKingdomId;
        public int CurrentOccupancy;
        public float TotalTonnageHandled;
        public float NavalSecurityScore;
    }

    [Serializable]
    public sealed class CustomsPostSaveRecord
    {
        public uint PostId;
        public ushort TerritoryId;
        public uint KingdomId;
        public string Name;
        public float TariffRate;
        public float TransitTollDebenPerTon;
        public float InspectionStrictness;
        public float CorruptionIndex;
        public float CollectedRevenueDeben;
        public int SmugglingInterceptionsCount;
        public int TotalInspectionsCount;
    }

    [Serializable]
    public sealed class MerchantCompanySaveRecord
    {
        public uint CompanyId;
        public uint HomeSettlementId;
        public uint HomeKingdomId;
        public string Name;
        public float CapitalSilverDeben;
        public float RiskTolerance;
        public float Reputation;
        public ushort PreferredCommodity;
        public float TotalProfitsEarned;
        public float TotalLossesSustained;
        public List<uint> ForeignTradingPostSettlementIds = new();
    }

    [Serializable]
    public sealed class TradeCargoSaveRecord
    {
        public uint CargoId;
        public uint OwnerCompanyId;
        public ushort Commodity;
        public float QuantityTons;
        public uint OriginNodeId;
        public uint DestinationNodeId;
        public uint CurrentRouteId;
        public float DistanceTraversedKm;
        public float TargetDistanceKm;
        public byte Mode;
        public byte Spoilage;
        public int DaysInTransit;
        public float Quality;
        public bool IsSmuggled;
        public ushort EscortSoldiers;
        public byte Status;
    }

    // Stage 2.9 Great Projects, Wonders & Monumental Architecture Save Records
    [Serializable]
    public sealed class HistoricalLayerSaveRecord
    {
        public uint LayerId;
        public int Year;
        public byte Month;
        public byte Day;
        public uint SponsoringKingdomId;
        public string ActionSummary;
        public float QualityContribution;
        public float SignificanceContribution;
    }

    [Serializable]
    public sealed class CommodityQuantitySaveRecord
    {
        public ushort Commodity;
        public float Quantity;
    }

    [Serializable]
    public sealed class LaborCohortQuantitySaveRecord
    {
        public byte Cohort;
        public int Headcount;
    }

    [Serializable]
    public sealed class MonumentProjectSaveRecord
    {
        public uint ProjectId;
        public string Name;
        public byte Category;
        public string SpecificType;
        public uint KingdomId;
        public uint SettlementId;
        public ushort TerritoryId;
        public byte SponsorType;
        public int FoundingYear;
        public byte FoundingMonth;
        public byte FoundingDay;
        public int PlannedCompletionYear;
        public byte PlannedCompletionMonth;
        public byte PlannedCompletionDay;
        public int ActualCompletionYear;
        public byte ActualCompletionMonth;
        public byte ActualCompletionDay;
        public byte CurrentPhase;
        public float PhaseProgress;
        public float TotalProgress;
        public float DesignComplexity;
        public int EngineeringRequirements;
        public float AllocatedBudgetDeben;
        public float SpentBudgetDeben;
        public float MonthlyMaintenanceDeben;
        public float StructuralCondition;
        public float StructuralQuality;
        public float CorruptionRate;
        public float CorruptionSkimmedDeben;
        public float SignificanceScore;
        public byte SignificanceTier;
        public bool IsWonder;
        public string BlockedDelayReason = string.Empty;
        public bool CompletionEffectApplied;
        public uint AssociatedFacilityId;
        public List<CommodityQuantitySaveRecord> RequiredMaterials = new();
        public List<CommodityQuantitySaveRecord> DeliveredMaterials = new();
        public List<CommodityQuantitySaveRecord> ConsumedMaterials = new();
        public List<LaborCohortQuantitySaveRecord> AssignedLabor = new();
        public List<HistoricalLayerSaveRecord> HistoricalLayers = new();
    }

    // Stage 2.10 Emergent History, Causal Continua & Master Integration Save Records
    [Serializable]
    public sealed class MacroHistoricalArcSaveRecord
    {
        public uint ArcId;
        public byte ArcType;
        public uint PrimaryPolityId;
        public uint PrimarySettlementId;
        public int StartYear;
        public byte StartMonth;
        public byte StartDay;
        public int EndYear;
        public byte EndMonth;
        public byte EndDay;
        public bool IsActive;
        public uint RootCauseEventId;
        public List<uint> KeyMilestoneEventIds = new();
        public float HistoricalSignificance;
        public string NarrativeSummary;
    }

    [Serializable]
    public sealed class CollectiveMemorySaveRecord
    {
        public uint MemoryId;
        public uint OriginEventId;
        public int Year;
        public byte Month;
        public byte Day;
        public uint SettlementId;
        public ushort TerritoryId;
        public uint KingdomId;
        public string PerspectiveTitle;
        public string Narrative;
        public float Sentiment;
        public float Salience;
        public int CommemorationCount;
        public byte Tier;
    }

    [Serializable]
    public sealed class MigrantFlowSaveRecord
    {
        public uint FlowId;
        public uint OriginSettlementId;
        public uint DestinationSettlementId;
        public uint Headcount;
        public float DistanceTraversedKm;
        public float TargetDistanceKm;
        public uint RouteId;
        public int DaysInTransit;
        public string Reason;
        public bool IsActive;
    }

    /// <summary>
    /// Complete, lossless serializable state DTO for the entire simulation world.
    /// Captures all 16 persistent state collections, time clock, and deterministic random states.
    /// Free of engine references, allowing fast binary or JSON persistence.
    /// </summary>
    [Serializable]
    public sealed class SimulationWorldSaveData
    {
        public int Version = 0;
        public byte HydrologyFloodSeverity = 1;
        public float HydrologyFloodLevelMeters = 7.8f;
        public TimeClockSaveData TimeClockData;
        public RandomSystemSaveData RandomData;
        public List<PolitySaveRecord> Polities = new();
        public List<SettlementSaveRecord> Settlements = new();
        public List<ParcelSaveRecord> Parcels = new();
        public List<CropSaveRecord> Crops = new();
        public List<MarketSaveRecord> Markets = new();
        public List<CraftSaveRecord> Crafts = new();
        public List<WorkshopSaveRecord> Workshops = new();
        public List<EnterpriseSaveRecord> Enterprises = new();
        public List<ResourceSaveRecord> Resources = new();
        public List<ExtractionJobSaveRecord> ExtractionJobs = new();
        public List<CohortSaveRecord> Cohorts = new();
        public List<IndividualAgentSaveRecord> IndividualAgents = new();
        public List<FormationSaveRecord> Formations = new();
        public List<MilitaryOfficerSaveRecord> Officers = new();
        public List<MilitaryCommandNodeSaveRecord> CommandNodes = new();
        public List<MilitaryAcademySaveRecord> Academies = new();
        public List<MilitarySupplyDepotSaveRecord> SupplyDepots = new();
        public List<MunicipalitySaveRecord> Municipalities = new();
        public uint NextDistrictId = 1;
        public uint NextInfrastructureId = 1;
        public List<MedicalInstitutionSaveRecord> MedicalInstitutions = new();
        public List<SettlementHealthSaveRecord> SettlementHealthRecords = new();
        public uint NextOutbreakId = 1;
        public uint NextHealthInstitutionId = 1;

        // Stage 2.5 Culture & Tourism Save Records
        public List<SettlementCultureSaveRecord> SettlementCultureRecords = new();
        public uint NextCultureInstitutionId = 1;
        public uint NextCultureArtifactId = 1;
        public uint NextCultureFestivalId = 1;
        public uint NextCultureAttractionId = 1;
        public uint NextCultureMemoryId = 1;

        // Stage 2.5 Natural Hazards Save Records
        public List<TerritoryHazardProfileSaveRecord> TerritoryHazardProfiles = new();
        public List<ActiveDisasterSaveRecord> ActiveDisasters = new();
        public List<DisasterReconstructionProjectSaveRecord> ReconstructionProjects = new();
        public uint NextDisasterId = 1;
        public uint NextDisasterProjectId = 1;

        // Stage 2.6 Politics, Factions, Elections & Succession Save Records
        public List<PolityPoliticalSaveRecord> PolityPoliticalRecords = new();

        // Stage 2.7 Diplomacy, Intelligence & Non-State Actors Save Records
        public List<DiplomaticRelationshipSaveRecord> DiplomaticRelationships = new();
        public List<TreatySaveRecord> Treaties = new();
        public List<DiplomaticMissionSaveRecord> DiplomaticMissions = new();
        public List<IntelligenceReportSaveRecord> IntelligenceReports = new();
        public List<CovertOperationSaveRecord> CovertOperations = new();
        public List<NonStateActorSaveRecord> NonStateActors = new();
        public List<ForeignInterferenceSaveRecord> ForeignInterferences = new();
        public List<RefugeeFlowSaveRecord> RefugeeFlows = new();
        public uint NextDiplomacyMemoryId = 1;
        public uint NextTreatyId = 1;
        public uint NextMissionId = 1;
        public uint NextIntelReportId = 1;
        public uint NextCovertOpId = 1;
        public uint NextNonStateActorId = 1;
        public uint NextInterferenceId = 1;
        public uint NextRefugeeFlowId = 1;

        // Stage 2.8 Trade, Logistics & Maritime Networks Save Records
        public List<TradeNodeSaveRecord> TradeNodes = new();
        public List<TradeRouteSaveRecord> TradeRoutes = new();
        public List<StorageFacilitySaveRecord> StorageFacilities = new();
        public List<PortFacilitySaveRecord> PortFacilities = new();
        public List<CustomsPostSaveRecord> CustomsPosts = new();
        public List<MerchantCompanySaveRecord> MerchantCompanies = new();
        public List<TradeCargoSaveRecord> TradeCargos = new();
        public uint NextTradeNodeId = 1;
        public uint NextTradeRouteId = 1;
        public uint NextTradeStorageId = 1;
        public uint NextPortFacilityId = 1;
        public uint NextCustomsPostId = 1;
        public uint NextMerchantCompanyId = 1;
        public uint NextTradeCargoId = 1;

        // Stage 2.9 Great Projects, Wonders & Monumental Architecture Save Records
        public List<MonumentProjectSaveRecord> MonumentProjects = new();
        public uint NextMonumentProjectId = 1;
        public uint NextHistoricalLayerId = 1;

        // Stage 2.10 Emergent History, Causal Continua & Master Integration Save Records
        public List<MacroHistoricalArcSaveRecord> MacroHistoricalArcs = new();
        public List<CollectiveMemorySaveRecord> CollectiveMemories = new();
        public List<MigrantFlowSaveRecord> ActiveMigrantFlows = new();
        public uint NextArcId = 1;
        public uint NextHistoricalMemoryId = 1;
        public uint NextMigrantFlowId = 1;
        public List<uint> FamineSettlementIds = new();
        public List<byte> FamineSeverities = new();
        public List<uint> ProsperityKingdomIds = new();
        public List<int> ProsperityYears = new();
        public List<uint> CrisisKingdomIds = new();
        public List<int> CrisisYears = new();

        public List<ResearchProjectSaveRecord> ResearchProjects = new();
        public List<TechnologySaveRecord> Technologies = new();
        public List<ExpertContractSaveRecord> ExpertContracts = new();
        public List<ShipmentSaveRecord> ActiveShipments = new();
        public List<InstitutionSaveRecord> Institutions = new();
        public List<PublicProjectSaveRecord> PublicProjects = new();
        public List<ProjectDefinitionSaveRecord> ProjectDefinitions = new();
        public List<AgronomicVarietySaveRecord> Varieties = new();
        public List<LivestockBreedSaveRecord> Breeds = new();
        public List<AgriculturalTrialSaveRecord> AgronomicTrials = new();
        public List<AgriculturalKnowledgeSaveRecord> AgriculturalKnowledge = new();
        public ScienceSaveDto ScienceData;
        public List<ChronicleSaveRecord> Chronicle = new();

        // Stage 3.2 Player Governance, Officials, Edicts & Situations
        public RulerGovernanceSaveRecord RulerGovernance;
        public List<GovernanceOfficialSaveRecord> GovernanceOfficials = new();
        public List<ActiveEdictSaveRecord> ActiveEdicts = new();
        public List<EmergentSituationSaveRecord> EmergentSituations = new();
        public uint NextOfficialId = 1;
        public uint NextEdictId = 1;
        public uint NextSituationId = 1;

        // Stage 3.3 Strategic Statecraft, Long-Horizon Planning & National Strategy
        public uint StrategyPlayerKingdomId = 1;
        public List<byte> PriorityDomains = new();
        public List<byte> PriorityLevels = new();
        public List<StrategicIntentSaveRecord> StrategicIntents = new();
        public List<StrategicPlanSaveRecord> StrategicPlans = new();
        public List<PlanStepSaveRecord> PlanSteps = new();
        public List<InstitutionalMemorySaveRecord> InstitutionalMemories = new();
        public List<RulerDeedSaveRecord> RulerDeeds = new();
        public List<AiStrategicActorSaveRecord> AiStrategicActors = new();
        public uint NextStrategyIntentId = 1;
        public uint NextStrategyPlanId = 1;
        public uint NextStrategyStepId = 1;

        // Stage 3.4 Geopolitics & Emergent World Order
        public List<GeopoliticalActorSaveRecord> GeopoliticalActors = new();
        public List<BorderStatusSaveRecord> GeopoliticalBorders = new();
        public List<GeopoliticalTreatySaveRecord> GeopoliticalTreaties = new();
        public List<GeopoliticalCoalitionSaveRecord> GeopoliticalCoalitions = new();
        public List<GeopoliticalWarSaveRecord> GeopoliticalWars = new();
        public List<TradeEmbargoSaveRecord> GeopoliticalEmbargoes = new();
        public byte CurrentWorldOrderState;
        public uint GlobalHegemonActorId;
        public string WorldOrderRationale;
        public int DaysInCurrentOrder;

        // Stage 3.5 Global Economy, Markets & Finance
        public List<HouseholdStratumSaveRecord> HouseholdStrata = new();
        public List<LaborMarketNodeSaveRecord> LaborMarketNodes = new();
        public List<EconomicFirmSaveRecord> EconomicFirms = new();
        public List<CreditLoanSaveRecord> CreditLoans = new();
        public List<CurrencySaveRecord> Currencies = new();
        public List<CapitalProjectSaveRecord> CapitalProjects = new();
        public List<EconomicCrisisSaveRecord> EconomicCrises = new();
        public byte CurrentWorldEconomicOrderState;
        public string CurrentWorldEconomicOrderRationale;
        public int DaysInCurrentWorldEconomicOrder;
        public float SystemicCreditAvailabilityIndex = 1.0f;
        public float TotalCumulativeDefaultLossesDeben;

        // Stage 3.6 Society, Demographics, Social Mobility & Human Capital
        public List<DemographicSexCohortSaveRecord> SocietyCohorts = new();
        public List<HouseholdAggregateSaveRecord> SocietyHouseholds = new();
        public List<EducationInstitutionSaveRecord> SocietyInstitutions = new();
        public List<SocialMovementSaveRecord> SocietyMovements = new();
        public List<ActiveSocialReformSaveRecord> SocietyReforms = new();
        public List<DiasporaCommunitySaveRecord> SocietyDiasporas = new();
        public List<StratumHeadcountSaveRecord> SocietyStratumHeadcounts = new();
        public float[] SocietySkillProficiencies = new float[18];
        public float SocietyGeneralizedTrust = 0.70f;
        public float SocietyPatronClientLoyalty = 0.75f;
        public float SocietyGuildCohesion = 0.80f;
        public float SocietyCrimeRateIndex = 0.08f;
        public float SocietySmugglingRate = 0.05f;
        public float SocietyBlackMarketRate = 0.06f;
        public int SocietyTotalHistoricalBirths;
        public int SocietyTotalHistoricalDeaths;
        public int SocietyTotalUpwardMobility;
        public int SocietyTotalDownwardMobility;
        public int SocietyTotalBrainDrain;
        public int SocietyTotalBrainGain;
        public int SocietyTotalRefugeesIntegrated;

        // Stage 3.7 Law, Justice, Administration, Institutions & State Capacity 2.0
        public List<AdministrativeInstitutionSaveRecord> StateInstitutionsList = new();
        public List<LegalStatuteSaveRecord> StateLegalStatutes = new();
        public List<CourtCaseSaveRecord> StateCourtCases = new();
        public List<CivilServantSaveRecord> StateCivilServants = new();
        public List<CensusSaveRecord> StateCensuses = new();
        public List<ProvincialNodeSaveRecord> StateProvinces = new();
        public List<PublicServiceSaveRecord> StatePublicServices = new();
        public List<AuditSaveRecord> StateAudits = new();
        public List<AdministrativeReformSaveRecord> StateReforms = new();

        public float StatePublicTrustInJustice = 0.70f;
        public int StateTotalCasesResolved;
        public int StateTotalWrongfulConvictions;
        public int StateTotalAppealsHeard;
        public int StateTotalPromotions;
        public int StateTotalDismissals;
        public float StateSalaryArrearsDebtDeben;
        public float StateArchiveMaintenanceFundingRate = 1.0f;
        public int StateTotalCensusesConducted;

        // Stage 3.8 Industry, Energy, Materials, Manufacturing & Industrialization
        public List<IndustrialDepositSaveRecord> IndustryDeposits = new();
        public List<IndustrialExtractionSaveRecord> IndustryExtractions = new();
        public List<IndustrialStockSaveRecord> IndustryStocks = new();
        public List<IndustrialEnergyNodeSaveRecord> IndustryEnergyNodes = new();
        public List<IndustrialMachineToolSaveRecord> IndustryMachineTools = new();
        public List<IndustrialFacilitySaveRecord> IndustryFacilities = new();
        public List<IndustrialClusterSaveRecord> IndustryClusters = new();
        public List<IndustrialPollutionSaveRecord> IndustryPollutions = new();
        public List<IndustrialStandardSaveRecord> IndustryStandards = new();
        public List<IndustrialCrisisSaveRecord> IndustryCrises = new();

        public float IndustrySafetyRegulationLevel = 0.1f;
        public float IndustryLaborUnrestFactor = 0.05f;
        public int IndustryTotalOccupationalInjuries = 0;
        public int IndustryLudditeSabotageIncidents = 0;
        public float IndustryScrapMetalStockTons = 0f;
        public float IndustryTechnicalEducationFundingDeben = 0f;
        public int StateTotalArchivesDestroyed;
        public int StateTotalRebellionsTriggered;
        public int StateTotalProvincesPacified;
        public byte StateTaxCollectionMethod;
        public float StateNominalTaxRate = 0.15f;
        public float StateTaxExemptionRateNobility = 0.10f;
        public float StateTotalGrossAssessedTaxDeben;
        public float StateTotalRealizedRevenueDeben;
        public float StateTotalLeakageDeben;
        public float StateTotalTaxArrearsDeben;
        public float StateTotalAssetsSeizedDeben;
        public int StateTotalAuditsConducted;
        public int StateTotalCorruptOfficialsUncovered;
        public Game.Simulation.Institutions.StateCapacity2Profile StateCapacityProfile;

        // Stage 3.9 Infrastructure, Transportation & Territorial Development
        public List<InfrastructureRouteSaveRecord> InfrastructureRoutes = new();
        public List<InfrastructureBridgeSaveRecord> InfrastructureBridges = new();
        public List<InfrastructureTunnelSaveRecord> InfrastructureTunnels = new();
        public List<InfrastructureWaterwaySaveRecord> InfrastructureWaterways = new();
        public List<InfrastructurePortSaveRecord> InfrastructurePorts = new();
        public List<InfrastructureRailwaySaveRecord> InfrastructureRailways = new();
        public List<InfrastructureFleetSaveRecord> InfrastructureFleets = new();
        public List<InfrastructureShipmentSaveRecord> InfrastructureShipments = new();
        public List<InfrastructureProjectSaveRecord> InfrastructureProjects = new();
        public List<InfrastructureSpatialSaveRecord> InfrastructureSpatials = new();
        public List<InfrastructureUtilitySaveRecord> InfrastructureUtilities = new();
        public List<InfrastructureFinanceSaveRecord> InfrastructureFinances = new();
        public byte InfrastructureNationalStandardGauge = 1;
        public List<uint> InfrastructurePostalRoutes = new();
        public List<uint> InfrastructureMilitaryRoads = new();

        // Stage 3.10 Master Civilization Integration & Grand Campaign
        public byte CampaignActiveScenario;
        public byte CampaignCurrentSimLod;
        public Game.Time.HistoricalDate CampaignStartDate;
        public List<CampaignProfileSaveRecord> CampaignProfiles = new();
        public List<CampaignCrisisSaveRecord> CampaignCrises = new();
        public List<CampaignChronicleNodeSaveRecord> CampaignChronicleNodes = new();
        public List<CampaignChronicleEdgeSaveRecord> CampaignChronicleEdges = new();
        public List<CampaignCascadeSaveRecord> CampaignCascades = new();
        public List<CampaignCheckpointSaveRecord> CampaignCheckpoints = new();
        public List<LivingWorldWarSaveRecord> LivingWorldWars = new();
        public uint NextLivingWorldWarId = 1;
        public uint CampaignNextCrisisId = 1;
        public uint CampaignNextChronicleNodeId = 1;
        public uint CampaignNextChronicleEdgeId = 1;
        public uint CampaignNextCascadeId = 1;
        public uint CampaignNextCheckpointId = 1;

        // Schema v5: Guided Progression, Reward Ledger, Economic Relief & Feature Discovery
        public GuidedProgressionSaveRecord GuidedProgression = new();
        public List<AssessedMiningTonsSaveRecord> GovernmentAssessedMiningTons = new();
    }

    [Serializable]
    public sealed class AssessedMiningTonsSaveRecord
    {
        public uint KingdomId;
        public float Tons;
    }

    [Serializable]
    public sealed class RulerGovernanceSaveRecord
    {
        public uint KingdomId;
        public string Title;
        public string RulerName;
        public float RoyalDecreeAuthority;
        public float AdministrativeReach;
        public float DynasticLegitimacy;
        public float ReligiousPrestige;
        public float MilitaryLoyalty;
        public float FactionTrustIndex;
    }

    [Serializable]
    public sealed class GovernanceOfficialSaveRecord
    {
        public uint OfficialId;
        public string Name;
        public string Title;
        public byte AssignedPortfolio;
        public uint FactionId;
        public float Competence;
        public float Loyalty;
        public float Integrity;
        public float PoliticalInfluence;
        public int ExperienceYears;
        public byte Trait;
    }

    [Serializable]
    public sealed class ActiveEdictSaveRecord
    {
        public uint EdictId;
        public uint CommandId;
        public string ActionName;
        public uint TargetEntityId;
        public float ParameterValue;
        public HistoricalDate IssuedDate;
        public int RequiredDays;
        public int ElapsedDays;
        public float ImplementationQuality;
        public byte Status;
    }

    [Serializable]
    public sealed class EmergentSituationSaveRecord
    {
        public uint SituationId;
        public byte Category;
        public byte Severity;
        public string Title;
        public string Summary;
        public uint SettlementId;
        public HistoricalDate DetectedDate;
        public List<string> RootCauses = new();
        public bool IsResolved;
    }

    #region Stage 3.3 Strategic Statecraft Save Records

    [Serializable]
    public sealed class StrategicIntentSaveRecord
    {
        public uint IntentId;
        public uint KingdomId;
        public uint RulerId;
        public HistoricalDate StartDate;
        public byte TargetHorizon;
        public byte Domain;
        public string Objective;
        public byte Priority;
        public string TargetMetricKey;
        public float TargetMetricValue;
        public float BaselineMetricValue;
        public float CurrentProgress;
        public float Confidence;
        public byte Status;
        public string TerminationReason;
        public uint? AssociatedPlanId;
    }

    [Serializable]
    public sealed class StrategicPlanSaveRecord
    {
        public uint PlanId;
        public uint IntentId;
        public uint KingdomId;
        public string Title;
        public string Description;
        public byte Horizon;
        public HistoricalDate StartDate;
        public HistoricalDate TargetCompletionDate;
        public float CommittedSilverDeben;
        public float CommittedGrainTons;
        public float SunkCostSilverDeben;
        public float SunkCostGrainTons;
        public bool IsActive;
        public bool IsSuspended;
        public bool IsCompleted;
        public bool IsFailed;
        public string StatusNarrative;
        public List<string> Milestones = new();
    }

    [Serializable]
    public sealed class PlanStepSaveRecord
    {
        public uint StepId;
        public uint PlanId;
        public int SequenceOrder;
        public string Title;
        public string ActionName;
        public uint TargetEntityId;
        public float ParameterValue;
        public float EstimatedCostDeben;
        public float EstimatedCostGrain;
        public int EstimatedDurationDays;
        public float RequiredAuthority;
        public byte Status;
        public List<uint> Dependencies = new();
        public bool IsCriticalPath;
        public HistoricalDate? CompletionDate;
        public string ExecutionNarrative;
    }

    [Serializable]
    public sealed class InstitutionalMemorySaveRecord
    {
        public uint RecordId;
        public uint KingdomId;
        public byte Category;
        public HistoricalDate DateRecorded;
        public string Topic;
        public string Summary;
        public bool WasSuccessful;
        public float CapacityImpact;
    }

    [Serializable]
    public sealed class RulerDeedSaveRecord
    {
        public uint DeedId;
        public uint RulerId;
        public HistoricalDate Date;
        public byte Domain;
        public string Title;
        public string Narrative;
        public float LegitimacyDelta;
        public bool IsGlorious;
    }

    [Serializable]
    public sealed class AiStrategicActorSaveRecord
    {
        public uint KingdomId;
        public byte Personality;
        public int LastEvaluationYear;
        public int LastEvaluationMonth;
        public int LastEvaluationDay;
        public int ConsecutiveBlockedCycles;
        public StrategicIntentSaveRecord ActiveIntent;
        public StrategicPlanSaveRecord ActivePlan;
        public List<PlanStepSaveRecord> PlanSteps = new();
    }

    #endregion

    #region Stage 3.4 Geopolitics & Emergent World Order Save Records

    [Serializable]
    public sealed class GeopoliticalActorSaveRecord
    {
        public uint ActorId;
        public uint KingdomId;
        public string Name;
        public byte ActorType;
        public byte PrimaryRegion;
        public uint CapitalSettlementId;
        public List<uint> ControlledSettlements = new();
        public List<uint> ControlledTerritories = new();
        public uint SuzerainActorId;
        public float AutonomyLevel;
        public int AnnualTributeSilver;
        public int AnnualTributeGrainTons;
        public float OverextensionIndex;
        public float InternalLegitimacy;
        public float WarExhaustion;
        public List<uint> PostureTargetActorIds = new();
        public List<byte> Postures = new();
    }

    [Serializable]
    public sealed class BorderStatusSaveRecord
    {
        public uint FrontierId;
        public uint ActorAId;
        public uint ActorBId;
        public byte RegionId;
        public byte Status;
        public float FrictionLevel;
        public float FortificationLevelA;
        public float FortificationLevelB;
        public int GarrisonManpowerA;
        public int GarrisonManpowerB;
        public float SmugglingPorosity;
        public string DisputedZoneName;
        public int DaysSinceLastIncident;
    }

    [Serializable]
    public sealed class GeopoliticalTreatySaveRecord
    {
        public uint TreatyId;
        public string TreatyName;
        public uint SignatoryAId;
        public uint SignatoryBId;
        public bool IsMutualDefensePact;
        public bool IsNonAggressionPact;
        public bool GrantsMilitaryAccess;
        public bool GrantsTradePrivileges;
        public bool IsVassalageTreaty;
        public int DurationDaysTotal;
        public int ElapsedDays;
        public bool IsActive;
    }

    [Serializable]
    public sealed class GeopoliticalCoalitionSaveRecord
    {
        public uint CoalitionId;
        public string Name;
        public uint TargetActorId;
        public uint LeaderActorId;
        public List<uint> MemberActorIds = new();
        public float Cohesion;
        public bool IsActive;
        public string FormationReason;
    }

    [Serializable]
    public sealed class GeopoliticalWarSaveRecord
    {
        public uint WarId;
        public string WarName;
        public uint AggressorActorId;
        public uint DefenderActorId;
        public List<uint> AggressorAllies = new();
        public List<uint> DefenderAllies = new();
        public byte Objective;
        public byte Phase;
        public uint TargetSettlementId;
        public int DurationDays;
        public int AggressorCasualties;
        public int DefenderCasualties;
        public float AggressorWarScore;
        public bool IsActive;
        public string PeaceSummary;
    }

    [Serializable]
    public sealed class TradeEmbargoSaveRecord
    {
        public uint EmbargoId;
        public uint EnforcingActorId;
        public uint TargetActorId;
        public bool BlocksMaritimeTrade;
        public bool BlocksOverlandTrade;
        public bool IsActive;
    }

    #endregion

    #region Stage 3.5 Global Economy, Markets & Finance Save Records

    [Serializable]
    public sealed class HouseholdStratumSaveRecord
    {
        public uint SettlementId;
        public byte Class;
        public int Headcount;
        public float TotalWealthDeben;
        public float MonthlyIncomeDeben;
        public float MonthlyExpenditureDeben;
        public float DebtObligationDeben;
        public float SavingsBufferDeben;
        public float FoodSecurityIndex;
        public float PurchasingPowerIndex;
    }

    [Serializable]
    public sealed class LaborMarketNodeSaveRecord
    {
        public uint SettlementId;
        public int TotalLaborSupply;
        public int TotalLaborDemand;
        public int EmployedWorkers;
        public float AverageMonthlyWageDeben;
        public float BaseLivingCostDeben;
        public float SkillScarcityFactor;
        public float SeasonalLaborMultiplier;
        public float MilitaryRecruitmentDrain;
    }

    [Serializable]
    public sealed class EconomicFirmSaveRecord
    {
        public uint FirmId;
        public uint KingdomId;
        public uint SettlementId;
        public string Name;
        public byte FirmType;
        public byte InputCommodity;
        public byte OutputCommodity;
        public int WorkforceCount;
        public float CapitalStockDeben;
        public float TreasuryCashDeben;
        public float DebtBalanceDeben;
        public float ProductivityFactor;
        public float MonthlyCapacityUnits;
        public float MonthlyRevenueDeben;
        public float MonthlyOperatingCostDeben;
        public int ConsecutiveLossMonths;
        public bool IsSolvent;
        public bool IsBankrupt;
    }

    [Serializable]
    public sealed class CreditLoanSaveRecord
    {
        public uint LoanId;
        public uint LenderId;
        public uint BorrowerId;
        public byte InstrumentType;
        public float PrincipalDeben;
        public float RemainingBalanceDeben;
        public float MonthlyInterestRate;
        public float CollateralValueDeben;
        public int MaturityMonthsTotal;
        public int ElapsedMonths;
        public bool IsDefaulted;
    }

    [Serializable]
    public sealed class CurrencySaveRecord
    {
        public uint CurrencyId;
        public uint KingdomId;
        public string Name;
        public byte Type;
        public float StandardMetalWeightGrams;
        public float DebasementRatio;
        public float ExchangeRateToDeben;
        public float TrustAcceptanceIndex;
        public float TotalCirculationUnits;
    }

    [Serializable]
    public sealed class CapitalProjectSaveRecord
    {
        public uint ProjectId;
        public uint KingdomId;
        public uint SettlementId;
        public string Name;
        public float TotalCostDeben;
        public float ExpendedCostDeben;
        public int DurationMonthsTotal;
        public int ElapsedMonths;
        public float ProductivityBonusRate;
        public bool IsCompleted;
    }

    [Serializable]
    public sealed class EconomicCrisisSaveRecord
    {
        public uint KingdomId;
        public byte CrisisType;
        public int DurationMonths;
        public float Severity01;
        public bool IsActive;
    }

    #endregion

    #region Stage 3.6 Society & Demographics Save Records

    [Serializable]
    public sealed class DemographicSexCohortSaveRecord
    {
        public uint CohortId;
        public uint SettlementId;
        public byte AgeBand;
        public byte Sex;
        public int Headcount;
        public float Health;
        public float FoodSatisfaction;
        public float LiteracyProgress;
        public float HumanCapitalRating;
        public int EmployedCount;
    }

    [Serializable]
    public sealed class HouseholdAggregateSaveRecord
    {
        public uint SettlementId;
        public int TotalHouseholds;
        public float AverageHouseholdSize;
        public byte StructureType;
        public byte MarriageType;
        public byte InheritanceType;
        public float MarriageRate;
        public float MultidimensionalPovertyIndex;
        public float TotalInheritedWealthTransferred;
        public float TotalDowryAssetsTransferred;
    }

    [Serializable]
    public sealed class EducationInstitutionSaveRecord
    {
        public uint InstitutionId;
        public uint SettlementId;
        public string Name;
        public byte Type;
        public int CapacityStudents;
        public int EnrolledStudents;
        public float TeacherQuality;
        public float MonthlyMaintenanceCostDeben;
        public bool IsActive;
    }

    [Serializable]
    public sealed class SocialMovementSaveRecord
    {
        public uint MovementId;
        public uint KingdomId;
        public byte Type;
        public float Intensity01;
        public int MobilizedAdherents;
        public int DurationMonths;
        public bool IsActive;
        public string PrimaryDemand;
    }

    [Serializable]
    public sealed class ActiveSocialReformSaveRecord
    {
        public byte Type;
        public uint KingdomId;
        public float MonthlyFiscalCostDeben;
        public int EnactedYear;
        public bool IsActive;
    }

    [Serializable]
    public sealed class DiasporaCommunitySaveRecord
    {
        public uint OriginKingdomId;
        public uint HostSettlementId;
        public string CommunityName;
        public int Headcount;
        public float CulturalCohesion;
        public float TradeNetworkBonus;
    }

    [Serializable]
    public sealed class StratumHeadcountSaveRecord
    {
        public byte StratumType;
        public int Headcount;
    }

    #endregion

    #region Stage 3.7 Institutions & State Capacity 2.0 Save Records

    [Serializable]
    public sealed class AdministrativeInstitutionSaveRecord
    {
        public uint InstitutionId;
        public uint KingdomId;
        public uint SettlementId;
        public string Name;
        public byte Category;
        public byte Maturity;
        public float BudgetAllocatedDeben;
        public float BudgetMaintenanceCostDeben;
        public int StaffHeadcount;
        public float OperationalEfficiency;
        public float CorruptionRate;
        public float ReachRadiusKm;
        public float ArchiveIntegrity;
        public int EstablishedYear;
    }

    [Serializable]
    public sealed class LegalStatuteSaveRecord
    {
        public uint StatuteId;
        public uint KingdomId;
        public byte Domain;
        public byte Tradition;
        public string CodeTitle;
        public float SeverityFactor;
        public float ProceduralClarity;
        public float PropertyProtectionLevel;
        public float EnforcementRigidity;
        public int EnactedYear;
    }

    [Serializable]
    public sealed class CourtCaseSaveRecord
    {
        public uint CaseId;
        public uint KingdomId;
        public uint SettlementId;
        public byte Domain;
        public byte Jurisdiction;
        public uint PlaintiffCohortId;
        public uint DefendantCohortId;
        public float ClaimValueDeben;
        public int DaysInProcess;
        public byte PrimaryEvidence;
        public float EvidenceStrength;
        public byte Verdict;
        public byte Punishment;
        public float CompensationAwardedDeben;
        public bool IsWrongfulJudgment;
        public bool WasAppealed;
        public bool IsResolved;
        public int FiledYear;
    }

    [Serializable]
    public sealed class CivilServantSaveRecord
    {
        public uint OfficialId;
        public uint KingdomId;
        public uint SettlementId;
        public string Name;
        public byte Rank;
        public byte Category;
        public byte AppointmentType;
        public float Competence;
        public float Loyalty;
        public float CorruptionTemptation;
        public float SalaryDeben;
        public int TenureYears;
        public int EmbezzledTotalDeben;
        public bool IsDismissed;
    }

    [Serializable]
    public sealed class CensusSaveRecord
    {
        public uint CensusId;
        public uint KingdomId;
        public uint SettlementId;
        public int YearTaken;
        public int GroundTruthPopulation;
        public int RecordedPopulation;
        public float CoverageQuality;
        public int CadastralPlotsRecorded;
        public float TotalTaxableValueDeben;
        public float ArchiveDegradation;
    }

    [Serializable]
    public sealed class ProvincialNodeSaveRecord
    {
        public uint ProvinceId;
        public uint KingdomId;
        public uint SettlementId;
        public string ProvinceName;
        public uint GovernorOfficialId;
        public byte AutonomyStatus;
        public float DistanceToCapitalKm;
        public int CommunicationLatencyDays;
        public float LocalEliteCaptureIndex;
        public float AdministrativeComplianceRate;
        public float ProvincialRebelliousness;
        public float LocalRevenueRetentionRate;
    }

    [Serializable]
    public sealed class PublicServiceSaveRecord
    {
        public uint ServiceId;
        public uint KingdomId;
        public uint SettlementId;
        public byte ServiceType;
        public float MonthlyOperatingCostDeben;
        public float MaintenanceCondition;
        public float EffectiveCoverageRate;
        public int PopulationServed;
    }

    [Serializable]
    public sealed class AuditSaveRecord
    {
        public uint AuditId;
        public uint KingdomId;
        public uint TargetInstitutionId;
        public uint AuditorOfficialId;
        public int DaysRemaining;
        public byte Verdict;
        public float UncoveredEmbezzlementDeben;
        public float SeizedAssetsDeben;
        public bool IsCompleted;
    }

    [Serializable]
    public sealed class AdministrativeReformSaveRecord
    {
        public uint ReformId;
        public uint KingdomId;
        public byte ReformType;
        public float ImplementationProgress;
        public float BureaucraticResistance;
        public float MonthlyBudgetCostDeben;
        public int EnactedYear;
        public bool IsFullyImplemented;
    }

    #endregion

    #region Stage 3.8 Industry Save Records

    [Serializable]
    public sealed class IndustrialDepositSaveRecord
    {
        public uint DepositId;
        public string Name = string.Empty;
        public byte Category;
        public byte ResourceType;
        public uint ProvinceId;
        public uint SettlementId;
        public int GridX;
        public int GridY;
        public float TotalReservesTons;
        public float RemainingReservesTons;
        public float ExtractedReservesTons;
        public float Purity;
        public byte Grade;
        public float AccessibilityFactor;
        public float WaterTableDepthMeters;
        public bool IsDiscovered;
        public float SurveyConfidence;
    }

    [Serializable]
    public sealed class IndustrialExtractionSaveRecord
    {
        public uint OperationId;
        public uint DepositId;
        public uint SettlementId;
        public byte Method;
        public byte Tools;
        public int Workforce;
        public bool HasAdequatePumping;
        public bool ShoringTimberMaintained;
        public float DailyOutputTons;
        public float CumulativeTonsExtracted;
    }

    [Serializable]
    public sealed class IndustrialStockSaveRecord
    {
        public uint SettlementId;
        public byte Material;
        public float StockTons;
    }

    [Serializable]
    public sealed class IndustrialEnergyNodeSaveRecord
    {
        public uint NodeId;
        public uint SettlementId;
        public string Name = string.Empty;
        public byte SourceType;
        public byte CarrierType;
        public float InstalledCapacityMJ;
        public float DailyGenerationMJ;
        public float DailyConsumptionMJ;
        public float StorageCapacityMJ;
        public float StoredMJ;
        public float Efficiency;
        public float LossRatePerKm;
        public bool IsOperational;
    }

    [Serializable]
    public sealed class IndustrialMachineToolSaveRecord
    {
        public uint AssetId;
        public uint FacilityId;
        public byte ToolType;
        public byte Tier;
        public float ToleranceMillimeters;
        public float DurabilityMax;
        public float CurrentDurability;
        public float MaintenanceLevel;
        public float ProductivityMultiplier;
    }

    [Serializable]
    public sealed class IndustrialFacilitySaveRecord
    {
        public uint FacilityId;
        public uint SettlementId;
        public string Name = string.Empty;
        public byte FacilityType;
        public byte ScaleTier;
        public int WorkforceAssigned;
        public int WorkforceCapacity;
        public byte PrimaryMaterialInput;
        public byte SecondaryMaterialInput;
        public byte PrimaryMaterialOutput;
        public float DailyThroughputCapacityTons;
        public float CurrentUtilizationRate;
        public float MaintenanceCondition;
        public float BreakdownRisk;
        public float CapitalValueDeben;
        public float RequiredEnergyDailyMJ;
        public int ActiveMachineToolsCount;
    }

    [Serializable]
    public sealed class IndustrialClusterSaveRecord
    {
        public uint ClusterId;
        public uint ProvinceId;
        public uint SettlementId;
        public string ClusterName = string.Empty;
        public byte Specialization;
        public float AgglomerationFactor;
        public int LaborPoolSpecialists;
        public float SupplierSynergyBonus;
        public float KnowledgeSpilloverBonus;
    }

    [Serializable]
    public sealed class IndustrialPollutionSaveRecord
    {
        public uint ProvinceId;
        public uint SettlementId;
        public float AirSmogLevel;
        public float WaterEffluentLevel;
        public float SoilHeavyMetalToxicity;
        public float SlagHeapTons;
        public float HealthDragFactor;
        public float AgriculturalYieldPenalty;
        public byte Severity;
    }

    [Serializable]
    public sealed class IndustrialStandardSaveRecord
    {
        public uint StandardId;
        public string StandardName = string.Empty;
        public byte Level;
        public float ToleranceGaugeMillimeters;
        public float AdoptionRateCivilizationWide;
    }

    [Serializable]
    public sealed class IndustrialCrisisSaveRecord
    {
        public uint CrisisId;
        public byte CrisisType;
        public uint SettlementId;
        public string Description = string.Empty;
        public float Severity;
        public int ActiveYear;
        public bool IsResolved;
    }

    #endregion

    #region Stage 3.9 Infrastructure Save Records

    [Serializable]
    public sealed class InfrastructureRouteSaveRecord
    {
        public uint RouteId;
        public uint OriginSettlementId;
        public uint DestinationSettlementId;
        public string Name = string.Empty;
        public byte RouteType;
        public byte RoadClass;
        public byte Terrain;
        public float LengthKm;
        public float SlopePercent;
        public float BaseSpeedKmh;
        public float EffectiveSpeedKmh;
        public float DailyCapacityTons;
        public float CurrentDailyLoadTons;
        public float CongestionFactor;
        public float PhysicalCondition;
        public float DeferredMaintenanceScore;
        public float OperatingCostPerTonKm;
        public float TollRatePerTon;
        public byte BridgeType;
        public byte TunnelType;
        public bool IsChokepoint;
        public byte ChokepointType;
        public bool IsOperational;
        public int ConstructionYear;
        public int LastMaintainedYear;
    }

    [Serializable]
    public sealed class InfrastructureBridgeSaveRecord
    {
        public uint BridgeId;
        public uint RouteId;
        public string Name = string.Empty;
        public byte Type;
        public float SpanLengthMeters;
        public float WeightCapacityTons;
        public float PhysicalCondition;
        public float FloodRiskFactor;
        public bool IsNavigableUnderneath;
        public bool IsCollapsed;
        public int ConstructionYear;
    }

    [Serializable]
    public sealed class InfrastructureTunnelSaveRecord
    {
        public uint TunnelId;
        public uint RouteId;
        public string Name = string.Empty;
        public byte Type;
        public float LengthMeters;
        public float MaxClearanceMeters;
        public float PhysicalCondition;
        public bool IsBlocked;
        public int ConstructionYear;
    }

    [Serializable]
    public sealed class InfrastructureWaterwaySaveRecord
    {
        public uint WaterwayId;
        public uint RouteId;
        public string Name = string.Empty;
        public bool IsArtificialCanal;
        public byte Navigability;
        public byte LockType;
        public int LockCount;
        public float CurrentFlowSpeedKmh;
        public float MinWaterDepthMeters;
        public float SedimentationLevel;
        public bool IsFrozenOrDry;
        public float SeasonalNavigabilityFactor;
    }

    [Serializable]
    public sealed class InfrastructurePortSaveRecord
    {
        public uint PortId;
        public uint SettlementId;
        public string Name = string.Empty;
        public byte Scale;
        public float QuayLengthMeters;
        public float AnchorageAreaSqKm;
        public float DraftDepthMeters;
        public float MonthlyThroughputCapacityTons;
        public float CurrentMonthlyLoadTons;
        public float WarehouseCapacityTons;
        public float WarehouseCurrentTons;
        public float CraneMechanizationLevel;
        public float CustomsThroughputTonsPerDay;
        public float CongestionFactor;
        public float PhysicalCondition;
        public float HarborDuesPerTon;
    }

    [Serializable]
    public sealed class InfrastructureRailwaySaveRecord
    {
        public uint RailwayId;
        public uint RouteId;
        public string Name = string.Empty;
        public byte Gauge;
        public bool IsElectrified;
        public float MaxGradientPercent;
        public float TrackWeightCapacityTons;
        public float SignalingLevel;
        public int MaintenanceDepotCount;
        public float PhysicalCondition;
    }

    [Serializable]
    public sealed class InfrastructureFleetSaveRecord
    {
        public uint FleetId;
        public uint OwnerPolityId;
        public uint HomeSettlementId;
        public byte Category;
        public int VehicleCount;
        public float PayloadCapacityPerUnitTons;
        public float CruisingSpeedKmh;
        public string FuelOrFeedType = string.Empty;
        public float DailyFuelPerUnit;
        public float MaintenanceCostPerUnit;
        public float AverageCondition;
    }

    [Serializable]
    public sealed class InfrastructureShipmentSaveRecord
    {
        public uint ShipmentId;
        public uint OriginSettlementId;
        public uint DestinationSettlementId;
        public uint CurrentRouteId;
        public byte Commodity;
        public float QuantityTons;
        public byte TransportMode;
        public Game.Time.HistoricalDate DepartureDate;
        public Game.Time.HistoricalDate EstimatedArrivalDate;
        public float DeliveredQuantityTons;
        public float SpoiledLostTons;
        public float FreightCostDeben;
        public bool IsDelivered;
        public bool IsLootedOrDestroyed;
    }

    [Serializable]
    public sealed class InfrastructureProjectSaveRecord
    {
        public uint ProjectId;
        public uint PolityId;
        public string Name = string.Empty;
        public uint TargetRouteId;
        public uint TargetSettlementId;
        public byte Phase;
        public float ProgressPercent;
        public float TotalEstimatedCostDeben;
        public float ExpenditureSpentDeben;
        public float RemainingBudgetDeben;
        public float RequiredLaborManDays;
        public float SuppliedLaborManDays;
        public float StoneRequiredTons;
        public float StoneInstalledTons;
        public float TimberRequiredTons;
        public float TimberInstalledTons;
        public float IronSteelRequiredTons;
        public float IronSteelInstalledTons;
        public byte TargetRoadClass;
        public byte TargetBridgeType;
        public bool TargetIsCanal;
        public byte TargetPortScale;
        public byte TargetRailwayGauge;
        public float TargetLengthKm;
    }

    [Serializable]
    public sealed class InfrastructureSpatialSaveRecord
    {
        public uint SettlementId;
        public float BuiltUpAreaSqKm;
        public int TotalHousingUnits;
        public int PopulationHoused;
        public float OvercrowdingRatio;
        public int InformalSettlementPopulation;
        public float SanitationCoverageRatio;
        public float CleanWaterCoverageRatio;
        public float UrbanDiseasePenalty;
    }

    [Serializable]
    public sealed class InfrastructureUtilitySaveRecord
    {
        public uint InfrastructureId;
        public uint SettlementId;
        public byte Type;
        public int CapacityServicePopulation;
        public int CurrentPopulationServed;
        public float ConditionRating;
        public float MonthlyOperatingCostDeben;
        public bool IsOperational;
    }

    [Serializable]
    public sealed class InfrastructureFinanceSaveRecord
    {
        public uint PolityId;
        public float AnnualMaintenanceBudgetDeben;
        public float AnnualMaintenanceSpentDeben;
        public float TotalTollRevenueAnnualDeben;
        public float ActiveInfrastructureDebtDeben;
        public float AnnualDebtServiceDeben;
        public int PrivateConcessionCount;
        public float ConcessionRoyaltiesDeben;
    }

    #endregion

    #region Stage 3.10 Campaign Serialization Records

    [Serializable]
    public sealed class CampaignProfileSaveRecord
    {
        public uint PolityId;
        public string PolityName = string.Empty;
        public byte CurrentEra;
        public byte Trajectory;
        public float InstitutionalHealth;
        public float CrisisVulnerability;
        public float IndustrializationProgress;
        public float TechnologicalSophistication;
        public float CulturalCohesion;
        public float StateCapacityScore;
        public double CumulativeGdpSilver;
        public uint CurrentPopulation;
        public uint PeakPopulation;
        public float ArableLandHectares;
        public float MineralOutputAnnualTons;
        public float EnergyConsumptionMegaJoules;
        public int ActiveCrisisCount;
        public int TotalCrisesSurvived;
        public string PrimarySpecialization = string.Empty;
    }

    [Serializable]
    public sealed class CampaignCrisisSaveRecord
    {
        public uint CrisisId;
        public byte Domain;
        public uint OriginPolityId;
        public List<uint> AffectedPolityIds = new();
        public byte Phase;
        public float Severity;
        public int DurationDays;
        public uint DirectCasualties;
        public double EconomicLossSilver;
        public float ContagionRate;
        public float ContainmentEffort;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public Game.Time.HistoricalDate StartDate;
        public bool HasEndDate;
        public Game.Time.HistoricalDate EndDate;
        public uint TriggerEventNodeId;
    }

    [Serializable]
    public sealed class CampaignChronicleNodeSaveRecord
    {
        public uint NodeId;
        public Game.Time.HistoricalDate Timestamp;
        public uint PolityId;
        public bool HasDomain;
        public byte AssociatedDomain;
        public string EventCategory = string.Empty;
        public string Title = string.Empty;
        public string Description = string.Empty;
        public float Significance;
        public List<uint> TriggeredByNodeIds = new();
        public List<uint> LedToNodeIds = new();
    }

    [Serializable]
    public sealed class CampaignChronicleEdgeSaveRecord
    {
        public uint EdgeId;
        public uint SourceNodeId;
        public uint TargetNodeId;
        public byte RelationType;
        public float CausalWeight;
        public string Explanation = string.Empty;
    }

    [Serializable]
    public sealed class CampaignCascadeSaveRecord
    {
        public uint CascadeId;
        public uint OriginPolityId;
        public byte SourceDomain;
        public byte TargetDomain;
        public float TransmittedMagnitude;
        public float ResidualDamping;
        public int RemainingTicks;
        public bool IsActive;
    }

    [Serializable]
    public sealed class CampaignCheckpointSaveRecord
    {
        public uint CheckpointId;
        public Game.Time.HistoricalDate Date;
        public string Label = string.Empty;
        public byte ScenarioType;
        public ulong InvariantChecksum;
        public string SummaryNotes = string.Empty;
    }

    [Serializable]
    public sealed class LivingWorldWarSaveRecord
    {
        public uint WarId;
        public uint AggressorKingdomId;
        public uint DefenderKingdomId;
        public Game.Time.HistoricalDate StartDate;
        public bool HasEndDate;
        public Game.Time.HistoricalDate EndDate;
        public byte Stage;
        public int DurationMonths;
        public uint TotalCasualtiesAggressor;
        public uint TotalCasualtiesDefender;
        public float AggressorWarWeariness;
        public float DefenderWarWeariness;
        public int BattlesFought;
        public string CasusBelli = string.Empty;
        public bool IsHistorical;
    }

    [Serializable]
    public sealed class GuidedProgressionTaskSaveRecord
    {
        public string TaskId = string.Empty;
        public byte Status;
        public float CurrentValue;
        public float TargetValue;
        public float Progress01;
        public int CompletedElapsedDay;
        public bool IsRecoveryActive;
    }

    [Serializable]
    public sealed class GuidedProgressionReceiptSaveRecord
    {
        public string TransactionId = string.Empty;
        public string TaskId = string.Empty;
        public float SilverGranted;
        public float GrainGrantedTons;
        public float OverflowConvertedToSilver;
        public float SecondaryCommodityGranted;
        public ushort SecondaryCommodity;
        public ushort CitizensAdded;
        public ushort FeatureUnlocked;
        public string LexiconTermUnlocked = string.Empty;
        public string MilestoneKey = string.Empty;
        public Game.Time.HistoricalDate GrantedDate;
    }

    [Serializable]
    public sealed class GuidedProgressionSaveRecord
    {
        public bool HasGuidedProgressionData;
        public byte PlayMode;
        public byte Difficulty;
        public uint PlayerKingdomId = 1;
        public bool AutoClaimOnComplete = true;
        public bool DeveloperRevealAll;
        public byte CurrentChapterIndex = 1;
        public bool ChronicleCompleted;
        public int LastReliefElapsedDay = -999;
        public int TotalReliefGrantsUsed;
        public int MaxReliefGrants = 4;
        public byte HealthLevel;
        public ushort DistressDrivers;
        public int ConsecutiveDistressDays;
        public int LastEvaluatedElapsedDay = -1;
        public float EarnedLiteracyBonus01;

        // Action Counters
        public int CropsSownCount;
        public int BarleySownCount;
        public int ParcelsIrrigatedCount;
        public int GranariesExpandedCount;
        public int HousingBuiltCount;
        public int WorkshopsSupportedCount;
        public int MarketsCharteredCount;
        public int TradeDispatchesCount;
        public int FiscalEdictsCount;
        public int SchoolsCharteredCount;
        public int TechsAdoptedCount;
        public int TemplesFoundedCount;
        public int FestivalsHeldCount;
        public int DiplomaticActionsCount;
        public int TreatiesSignedCount;
        public int SoldiersRecruitedCount;
        public int RegimentsDrilledCount;
        public int CampsFortifiedCount;
        public int MonumentsFundedCount;

        public List<GuidedProgressionTaskSaveRecord> Tasks = new();
        public List<GuidedProgressionReceiptSaveRecord> Receipts = new();
        public List<string> CommittedTransactionIds = new();
        public List<ushort> UnlockedFeatureIds = new();
        public List<string> UnlockedLexiconTerms = new();
        public List<string> CompletedMilestones = new();
    }

    #endregion
}
