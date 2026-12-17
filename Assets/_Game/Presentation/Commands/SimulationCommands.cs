using System;
using System.Collections.Generic;
using Game.Civics;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.Simulation.Diplomacy;
using Game.Simulation.Governance;
using Game.Simulation.Monuments;
using Game.Simulation.Politics;
using Game.Simulation.Strategy;
using Game.Time;

namespace Game.Presentation.Commands
{
    #region Economy & Commerce

    public sealed record SetTaxPolicyCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float NewTaxRate) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Economy;
        public string ActionName => "SetTaxPolicy";
    }

    public sealed record AdjustTaxRateCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float DeltaRate) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Economy;
        public string ActionName => "AdjustTaxRate";
    }

    public sealed record SubsidizeIndustryCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint WorkshopId,
        float SubsidySilverDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Economy;
        public string ActionName => "SubsidizeIndustry";
    }

    public sealed record ImposeTariffCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint RouteId,
        float TariffRate) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Economy;
        public string ActionName => "ImposeTariff";
    }

    public sealed record EstablishMarketplaceCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float InitialFundingDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Economy;
        public string ActionName => "EstablishMarketplace";
    }

    #endregion

    #region Agriculture & Irrigation

    public sealed record EmergencyGrainReleaseCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float ReleaseGrainTons) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Agriculture;
        public string ActionName => "EmergencyGrainRelease";
    }

    public sealed record AllocateArableLandCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        int AdditionalParcelsCount) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Agriculture;
        public string ActionName => "AllocateArableLand";
    }

    public sealed record PrioritizeCropCultivationCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        ushort CropId) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Agriculture;
        public string ActionName => "PrioritizeCropCultivation";
    }

    public sealed record AuthorizeIrrigationCanalCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float BudgetSilverDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Agriculture;
        public string ActionName => "AuthorizeIrrigationCanal";
    }

    public sealed record DistributeSeedGrainCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float SeedGrainTons) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Agriculture;
        public string ActionName => "DistributeSeedGrain";
    }

    #endregion

    #region Infrastructure & Logistics

    public sealed record CommissionRoadCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint OriginSettlementId,
        uint DestinationSettlementId,
        float ConstructionBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "CommissionRoad";
    }

    public sealed record CommissionCanalCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float CanalLengthKm,
        float ConstructionBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "CommissionCanal";
    }

    public sealed record CommissionHarborQuayCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float ExpansionBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "CommissionHarborQuay";
    }

    public sealed record RepairInfrastructureCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint InfrastructureId,
        float RepairBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "RepairInfrastructure";
    }

    public sealed record PrioritizeMaintenanceCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float MonthlyMaintenanceAllocationDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "PrioritizeMaintenance";
    }

    #endregion

    #region Military & Tactical Command

    public sealed record RecruitSoldiersCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint FormationId,
        uint RecruitCount) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Military;
        public string ActionName => "RecruitSoldiers";
    }

    public sealed record IssueBattleOrderCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint FormationId,
        bool FortifyPosition) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Military;
        public string ActionName => "IssueBattleOrder";
    }

    public sealed record AppointMilitaryCommanderCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint FormationId,
        uint CommanderAgentId) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Military;
        public string ActionName => "AppointMilitaryCommander";
    }

    public sealed record TrainRegimentCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint FormationId,
        int TrainingDays) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Military;
        public string ActionName => "TrainRegiment";
    }

    public sealed record MobilizeGarrisonCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        bool MobilizeFull) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Military;
        public string ActionName => "MobilizeGarrison";
    }

    public sealed record EstablishFortificationCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float ConstructionBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Military;
        public string ActionName => "EstablishFortification";
    }

    #endregion

    #region Science, Technology & Knowledge

    public sealed record FundResearchProblemCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint ProblemId,
        float FundingSilverDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Science;
        public string ActionName => "FundResearchProblem";
    }

    public sealed record AdoptTechnologyCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint WorkshopId,
        uint TechnologyId) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Science;
        public string ActionName => "AdoptTechnology";
    }

    public sealed record EstablishScribalAcademyCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float EndowmentSilverDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Science;
        public string ActionName => "EstablishScribalAcademy";
    }

    public sealed record InviteForeignScholarCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint ForeignKingdomId,
        float StipendDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Science;
        public string ActionName => "InviteForeignScholar";
    }

    public sealed record SponsorPhysicalExperimentCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint HypothesisId,
        float ExperimentBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Science;
        public string ActionName => "SponsorPhysicalExperiment";
    }

    public sealed record CommissionScholarlyTranslationCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint ArtifactId,
        ushort TargetLanguageId) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Science;
        public string ActionName => "CommissionScholarlyTranslation";
    }

    public sealed record CommissionTechResearchCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        ushort TechnologyId,
        float FundingDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Science;
        public string ActionName => "CommissionTechResearch";
    }

    #endregion

    #region Diplomacy & International Relations

    public sealed record ProposeBilateralTreatyCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        TreatyType TreatyType,
        uint TargetKingdomId,
        int DurationDays,
        float TariffDiscount = 0.20f) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Diplomacy;
        public string ActionName => "ProposeBilateralTreaty";
    }

    public sealed record SendDiplomaticGiftCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint TargetKingdomId,
        float GiftSilverDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Diplomacy;
        public string ActionName => "SendDiplomaticGift";
    }

    public sealed record DispatchDiplomaticEnvoyCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint TargetKingdomId,
        string DiplomaticMissionObjective) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Diplomacy;
        public string ActionName => "DispatchDiplomaticEnvoy";
    }

    public sealed record NegotiateTradeAgreementCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint TargetKingdomId,
        float BilateralTariffReductionPercent) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Diplomacy;
        public string ActionName => "NegotiateTradeAgreement";
    }

    public sealed record RequestForeignAidCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint TargetKingdomId,
        float RequestedGrainTons) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Diplomacy;
        public string ActionName => "RequestForeignAid";
    }

    public sealed record DemandTributeCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint TargetKingdomId,
        float AnnualTributeDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Diplomacy;
        public string ActionName => "DemandTribute";
    }

    #endregion

    #region Politics, Governance & Factions

    public sealed record RespondToFactionGrievanceCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        SocialGroupType GroupType,
        float ConcessionSilverDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Politics;
        public string ActionName => "RespondToFactionGrievance";
    }

    public sealed record AppointGovernanceOfficialCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint OfficialId,
        GovernancePortfolioType Portfolio) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Politics;
        public string ActionName => "AppointGovernanceOfficial";
    }

    public sealed record DismissGovernanceOfficialCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint OfficialId) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Politics;
        public string ActionName => "DismissGovernanceOfficial";
    }

    public sealed record EnactPoliticalReformCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        string ReformName,
        float BureaucraticCentralizationDelta) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Politics;
        public string ActionName => "EnactPoliticalReform";
    }

    public sealed record InvestigateOfficialCorruptionCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint OfficialId) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Politics;
        public string ActionName => "InvestigateOfficialCorruption";
    }

    public sealed record GrantEstatePrivilegeCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint FactionId,
        float TaxExemptionPercent) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Politics;
        public string ActionName => "GrantEstatePrivilege";
    }

    #endregion

    #region Municipalities & Urban Specialization

    public sealed record DesignateUrbanSpecializationCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        UrbanSpecializationType Specialization) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Municipal;
        public string ActionName => "DesignateUrbanSpecialization";
    }

    public sealed record UpgradeUrbanDistrictCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        uint DistrictId,
        float UpgradeBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Municipal;
        public string ActionName => "UpgradeUrbanDistrict";
    }

    public sealed record ConstructCivicBuildingCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        string BuildingName,
        float ConstructionBudgetDeben) : ISimulationCommand
    {
        public string SemanticBuildingKey = "";
        public CommandCategory Category => CommandCategory.Municipal;
        public string ActionName => "ConstructCivicBuilding";
    }

    public sealed record ImproveSanitationCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float SanitationBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Municipal;
        public string ActionName => "ImproveSanitation";
    }

    #endregion

    #region Culture & Traditions

    public sealed record SponsorReligiousFestivalCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float FestivalBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Culture;
        public string ActionName => "SponsorReligiousFestival";
    }

    public sealed record SponsorMonumentalArchitectCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float HonorariumDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Culture;
        public string ActionName => "SponsorMonumentalArchitect";
    }

    public sealed record EstablishRoyalArchiveCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float PapyrusScrollsBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Culture;
        public string ActionName => "EstablishRoyalArchive";
    }

    public sealed record FoundCulturalTempleCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        string TempleName,
        float ConstructionBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Culture;
        public string ActionName => "FoundCulturalTemple";
    }

    #endregion

    #region Health & Public Sanitation

    public sealed record EnactQuarantineCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        bool EnableQuarantine) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Health;
        public string ActionName => "EnactQuarantine";
    }

    public sealed record MobilizePhysiciansCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float EmergencyFundsDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Health;
        public string ActionName => "MobilizePhysicians";
    }

    public sealed record DistributeMedicinalHerbsCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        uint RemedyId,
        float QuantityUnits) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Health;
        public string ActionName => "DistributeMedicinalHerbs";
    }

    public sealed record ImproveAqueductWaterCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float EngineeringBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Health;
        public string ActionName => "ImproveAqueductWater";
    }

    #endregion

    #region Great Projects & Monuments

    public sealed record ProposeMonumentProjectCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        string ProjectName,
        MonumentCategory ProjectCategory,
        string SpecificType,
        uint SettlementId,
        ushort TerritoryId,
        ProjectSponsorType SponsorType,
        float Complexity,
        EngineeringDiscipline Engineering,
        float AllocatedBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Projects;
        public string ActionName => "ProposeMonumentProject";
    }

    public sealed record AllocateProjectLaborCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint ProjectId,
        int AdditionalCorvéeWorkers) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Projects;
        public string ActionName => "AllocateProjectLabor";
    }

    public sealed record SetWorkforceFocusCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        byte FocusMode) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Economy;
        public string ActionName => "SetWorkforceFocus";
    }

    public sealed record SuspendMonumentProjectCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint ProjectId) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Projects;
        public string ActionName => "SuspendMonumentProject";
    }

    public sealed record ResumeMonumentProjectCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint ProjectId) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Projects;
        public string ActionName => "ResumeMonumentProject";
    }

    public sealed record PrioritizeMonumentProjectCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint ProjectId,
        bool HighPriority) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Projects;
        public string ActionName => "PrioritizeMonumentProject";
    }

    #endregion

    #region Long-Horizon Strategy & Statecraft

    public sealed record FormulateStrategicIntentCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        string Title,
        StrategicHorizon Horizon,
        StrategicDomain Domain,
        StrategicPriorityLevel Priority,
        IndicatorMetricType TargetMetric,
        float TargetValue,
        float BaselineValue,
        int TargetYear,
        float Confidence = 0.85f) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Strategy;
        public string ActionName => "FormulateStrategicIntent";
    }

    public sealed record AdoptStrategicPlanCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        string Title,
        StrategicDomain PrimaryDomain,
        StrategicHorizon Horizon,
        int PlannedEndYear,
        List<PlanStep> Steps = null,
        uint? LinkedIntentId = null) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Strategy;
        public string ActionName => "AdoptStrategicPlan";
    }

    public sealed record AdaptStrategicPlanCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint PlanId,
        string RevisionNote) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Strategy;
        public string ActionName => "AdaptStrategicPlan";
    }

    public sealed record SuspendStrategicPlanCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint PlanId,
        string Reason) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Strategy;
        public string ActionName => "SuspendStrategicPlan";
    }

    public sealed record AbandonStrategicPlanCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint PlanId,
        string Reason) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Strategy;
        public string ActionName => "AbandonStrategicPlan";
    }

    public sealed record SetNationalPrioritiesCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        NationalPriorityProfile Priorities) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Strategy;
        public string ActionName => "SetNationalPriorities";
    }

    #endregion

    #region Geopolitics & Civilization Competition (Stage 3.4)

    public sealed record DeclareStrategicWarCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint AggressorActorId,
        uint DefenderActorId,
        Game.Simulation.Geopolitics.WarObjective Objective,
        uint TargetSettlementId) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Geopolitics;
        public string ActionName => "DeclareStrategicWar";
    }

    public sealed record SettlePeaceTreatyCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint WarId) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Geopolitics;
        public string ActionName => "SettlePeaceTreaty";
    }

    public sealed record FormCoalitionCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        string CoalitionName,
        uint TargetActorId,
        string Reason) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Geopolitics;
        public string ActionName => "FormCoalition";
    }

    public sealed record EnactTradeEmbargoCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint EnforcerActorId,
        uint TargetActorId,
        bool BlocksMaritime = true,
        bool BlocksOverland = true) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Geopolitics;
        public string ActionName => "EnactTradeEmbargo";
    }

    public sealed record SetBorderGarrisonPolicyCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint FrontierId,
        int NewGarrisonStrength,
        Game.Simulation.Geopolitics.BorderStatus DesiredStatus) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Geopolitics;
        public string ActionName => "SetBorderGarrisonPolicy";
    }

    public sealed record EstablishVassalTreatyCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        string TreatyName,
        uint SuzerainActorId,
        uint VassalActorId,
        int AnnualSilverTribute,
        int AnnualGrainTonsTribute) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Geopolitics;
        public string ActionName => "EstablishVassalTreaty";
    }

    #endregion

    #region Global Economy, Markets & Finance (Stage 3.5)

    public sealed record IssueSovereignLoanCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint LenderEntityId,
        float PrincipalAmountDeben,
        float MonthlyInterestRate,
        int MaturityMonths) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Economy;
        public string ActionName => "IssueSovereignLoan";
    }

    public sealed record AdjustCurrencyDebasementCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        float DebasementDelta) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Economy;
        public string ActionName => "AdjustCurrencyDebasement";
    }

    public sealed record CharterEnterpriseCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        string EnterpriseName,
        Game.Simulation.Economy.FirmType FirmType,
        Game.Economy.Commerce.CommodityType InputCommodity,
        Game.Economy.Commerce.CommodityType OutputCommodity,
        int InitialWorkforce,
        float InitialCapitalDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Economy;
        public string ActionName => "CharterEnterprise";
    }

    public sealed record LaunchCapitalInvestmentCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        string ProjectName,
        float TotalCostDeben,
        int DurationMonths,
        float ProductivityBonus) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Economy;
        public string ActionName => "LaunchCapitalInvestment";
    }

    public sealed record EnactGrainReliefCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float GrainTonsToDistribute) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Economy;
        public string ActionName => "EnactGrainRelief";
    }

    #endregion

    #region Stage 3.6 Society, Demographics & Human Capital

    public sealed record EnactSocialReformCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        Game.Simulation.Society.SocialReformType ReformType,
        float MonthlyCostDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Society;
        public string ActionName => "EnactSocialReform";
    }

    public sealed record FoundEducationInstitutionCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        string InstitutionName,
        Game.Simulation.Society.EducationInstitutionType InstitutionType,
        int CapacityStudents,
        float TeacherQuality,
        float MaintenanceDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Society;
        public string ActionName => "FoundEducationInstitution";
    }

    public sealed record DisburseSocialReliefCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float ReliefSilverDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Society;
        public string ActionName => "DisburseSocialRelief";
    }

    public sealed record GrantVeteranLandSettlementCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        int VeteranHeadcount) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Military;
        public string ActionName => "GrantVeteranLandSettlement";
    }

    public sealed record SetMigrationPolicyCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        bool AllowImmigration,
        bool AllowEmigration) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Diplomacy;
        public string ActionName => "SetMigrationPolicy";
    }

    #endregion

    #region Stage 3.7 Law, Justice, Administration, Institutions & State Capacity 2.0

    public sealed record EstablishAdministrativeBodyCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        string Name,
        Game.Simulation.Institutions.InstitutionCategory CategoryType,
        Game.Simulation.Institutions.InstitutionalMaturity Maturity,
        float BudgetAllocatedDeben,
        int StaffHeadcount,
        float ReachRadiusKm) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Institutions;
        public string ActionName => "EstablishAdministrativeBody";
    }

    public sealed record CodifyLegalStatuteCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        Game.Simulation.Institutions.LegalDomain Domain,
        Game.Simulation.Institutions.LegalTradition Tradition,
        string CodeTitle,
        float SeverityFactor,
        float ProceduralClarity,
        float PropertyProtectionLevel,
        float EnforcementRigidity) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Institutions;
        public string ActionName => "CodifyLegalStatute";
    }

    public sealed record AppointCivilServantCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        string Name,
        Game.Simulation.Institutions.AdministrativeRank Rank,
        Game.Simulation.Institutions.InstitutionCategory CategoryType,
        Game.Simulation.Institutions.AppointmentMechanism AppointmentType,
        float Competence,
        float Loyalty,
        float CorruptionTemptation,
        float SalaryDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Institutions;
        public string ActionName => "AppointCivilServant";
    }

    public sealed record CommissionCadastralSurveyCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Institutions;
        public string ActionName => "CommissionCadastralSurvey";
    }

    public sealed record DispatchRoyalAuditorCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint TargetInstitutionId,
        uint AuditorOfficialId,
        int DurationDays) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Institutions;
        public string ActionName => "DispatchRoyalAuditor";
    }

    public sealed record ReformTaxCollectionCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        Game.Simulation.Institutions.TaxCollectionMethod CollectionMethod,
        float NominalTaxRate,
        float TaxExemptionRateNobility) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Institutions;
        public string ActionName => "ReformTaxCollection";
    }

    public sealed record AdjustProvincialAutonomyCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint ProvinceId,
        Game.Simulation.Institutions.ProvincialAutonomyStatus AutonomyStatus) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Institutions;
        public string ActionName => "AdjustProvincialAutonomy";
    }

    public sealed record FundPublicInfrastructureCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        Game.Simulation.Institutions.PublicServiceType ServiceType,
        float MonthlyCostDeben,
        float InitialCondition) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Institutions;
        public string ActionName => "FundPublicInfrastructure";
    }

    public sealed record EnactAdministrativeReformCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        Game.Simulation.Institutions.AdministrativeReformType ReformType,
        float MonthlyBudgetCostDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Institutions;
        public string ActionName => "EnactAdministrativeReform";
    }

    #endregion

    #region Stage 3.8 Industry Commands

    public sealed record EstablishMineCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint DepositId,
        uint SettlementId,
        Game.Simulation.Industry.ExtractionMethod Method,
        Game.Simulation.Industry.ToolTier Tools,
        int Workforce) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Industry;
        public string ActionName => "EstablishMine";
    }

    public sealed record ExpandExtractionCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint OperationId,
        int AddedWorkforce,
        Game.Simulation.Industry.ToolTier UpgradedTools) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Industry;
        public string ActionName => "ExpandExtraction";
    }

    public sealed record EstablishFoundryCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        string FacilityName,
        Game.Simulation.Industry.MaterialType InputOre,
        Game.Simulation.Industry.MaterialType OutputMetal,
        int WorkforceCapacity,
        float ThroughputTons,
        float EnergyMJ) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Industry;
        public string ActionName => "EstablishFoundry";
    }

    public sealed record EstablishFactoryCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        string FacilityName,
        Game.Simulation.Industry.IndustrialFacilityType FacilityType,
        Game.Simulation.Industry.IndustrialScaleTier ScaleTier,
        Game.Simulation.Industry.MaterialType PrimaryInput,
        Game.Simulation.Industry.MaterialType PrimaryOutput,
        int WorkforceCapacity,
        float ThroughputTons,
        float EnergyMJ) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Industry;
        public string ActionName => "EstablishFactory";
    }

    public sealed record BuildPowerFacilityCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        string FacilityName,
        Game.Simulation.Industry.EnergySourceType SourceType,
        Game.Simulation.Industry.EnergyCarrierType CarrierType,
        float InstalledCapacityMJ,
        float StorageCapacityMJ) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Industry;
        public string ActionName => "BuildPowerFacility";
    }

    public sealed record ExpandEnergyNetworkCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint NodeId,
        float CapacityIncreaseMJ,
        float EfficiencyBonus) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Industry;
        public string ActionName => "ExpandEnergyNetwork";
    }

    public sealed record FundIndustrialSchoolCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        float FundingAmountDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Industry;
        public string ActionName => "FundIndustrialSchool";
    }

    public sealed record ImportMachineryCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint FacilityId,
        Game.Simulation.Industry.MachineToolType ToolType,
        Game.Simulation.Industry.ToolTier Tier) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Industry;
        public string ActionName => "ImportMachinery";
    }

    public sealed record EstablishIndustrialConcessionCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        string ConcessionHolderName,
        Game.Simulation.Industry.MaterialCategory CategoryType) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Industry;
        public string ActionName => "EstablishIndustrialConcession";
    }

    public sealed record SubsidizeStrategicIndustryCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        Game.Simulation.Industry.MaterialCategory CategoryType,
        float SubsidyDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Industry;
        public string ActionName => "SubsidizeStrategicIndustry";
    }

    public sealed record EstablishIndustrialStandardCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        string StandardName,
        Game.Simulation.Industry.StandardizationLevel Level,
        float ToleranceGaugeMm) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Industry;
        public string ActionName => "EstablishIndustrialStandard";
    }

    public sealed record CreateStrategicStockpileCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        Game.Simulation.Industry.MaterialType Material,
        float TargetTons) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Industry;
        public string ActionName => "CreateStrategicStockpile";
    }

    public sealed record LaunchIndustrialSurveyCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint ProvinceId,
        float SurveyEffort) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Industry;
        public string ActionName => "LaunchIndustrialSurvey";
    }

    #endregion

    #region Stage 3.9 Infrastructure, Transportation & Territorial Development

    public sealed record BuildRoadRouteCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint OriginSettlementId,
        uint DestinationSettlementId,
        Game.Simulation.Infrastructure.RoadClass RoadClass,
        float LengthKm,
        float ConstructionBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "BuildRoadRoute";
    }

    public sealed record UpgradeRoadRouteCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint RouteId,
        Game.Simulation.Infrastructure.RoadClass TargetClass,
        float UpgradeBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "UpgradeRoadRoute";
    }

    public sealed record ConstructBridgeSpanCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint RouteId,
        Game.Simulation.Infrastructure.BridgeType BridgeType,
        float SpanMeters,
        float ConstructionBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "ConstructBridgeSpan";
    }

    public sealed record ExcavateCanalRouteCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint OriginSettlementId,
        uint DestinationSettlementId,
        float LengthKm,
        float ConstructionBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "ExcavateCanalRoute";
    }

    public sealed record ExpandPortFacilityCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        Game.Simulation.Infrastructure.PortScale TargetScale,
        float AddedQuayMeters,
        float ExpansionBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "ExpandPortFacility";
    }

    public sealed record ConstructRailwayLineCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint RouteId,
        Game.Simulation.Infrastructure.RailwayGauge Gauge,
        float ConstructionBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "ConstructRailwayLine";
    }

    public sealed record BuildRailwayStationCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float ConstructionBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "BuildRailwayStation";
    }

    public sealed record ImproveUrbanWaterNetworkCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        int AddedPopulationCapacity,
        float BudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "ImproveUrbanWaterNetwork";
    }

    public sealed record ExpandUrbanSanitationCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        int AddedPopulationCapacity,
        float BudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "ExpandUrbanSanitation";
    }

    public sealed record EstablishPostalRouteCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint RouteId) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "EstablishPostalRoute";
    }

    public sealed record CommissionMilitaryRoadCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint RouteId) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "CommissionMilitaryRoad";
    }

    public sealed record SubsidizeInfrastructureProjectCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint ProjectId,
        float SubsidyDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "SubsidizeInfrastructureProject";
    }

    public sealed record GrantInfrastructureConcessionCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint RouteId,
        float UpfrontBonusDeben,
        float AnnualRoyaltyDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "GrantInfrastructureConcession";
    }

    public sealed record SetInfrastructureTollRateCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint RouteId,
        float TollRatePerTon) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "SetInfrastructureTollRate";
    }

    public sealed record PrioritizeRouteMaintenanceCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint RouteId,
        Game.Simulation.Infrastructure.MaintenancePriority Priority) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "PrioritizeRouteMaintenance";
    }

    public sealed record EmergencyRepairInfrastructureCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint RouteId,
        float RepairBudgetDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Infrastructure;
        public string ActionName => "EmergencyRepairInfrastructure";
    }

    #endregion

    #region Stage 3.10 Sovereign Campaign Commands

    public sealed record InitializeCampaignScenarioCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        Game.Simulation.Campaign.CampaignScenarioType ScenarioType) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Campaign;
        public string ActionName => "InitializeCampaignScenario";
    }

    public sealed record TriggerCivilizationReformCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        string ReformName,
        float ReformBudgetSilver) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Campaign;
        public string ActionName => "TriggerCivilizationReform";
    }

    public sealed record DeclareMobilizationCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        float MobilizationRatio) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Campaign;
        public string ActionName => "DeclareMobilization";
    }

    public sealed record InstituteCrisisContainmentCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint CrisisId,
        float ContainmentBudgetSilver) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Campaign;
        public string ActionName => "InstituteCrisisContainment";
    }

    public sealed record EnactCampaignTradeSanctionCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint TargetPolityId) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Campaign;
        public string ActionName => "EnactCampaignTradeSanction";
    }

    public sealed record CommissionGrandMonumentCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        string MonumentName,
        float DedicatedCapitalSilver) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Campaign;
        public string ActionName => "CommissionGrandMonument";
    }

    public sealed record SubsidizeIndustrialTransitionCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        float SubsidyBudgetSilver) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Campaign;
        public string ActionName => "SubsidizeIndustrialTransition";
    }

    public sealed record CreateCampaignCheckpointCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        string CheckpointLabel) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Campaign;
        public string ActionName => "CreateCampaignCheckpoint";
    }

    public sealed record RestoreCampaignCheckpointCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint CheckpointId) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Campaign;
        public string ActionName => "RestoreCampaignCheckpoint";
    }

    public sealed record QueryCausalExplanationCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint EventNodeId) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Campaign;
        public string ActionName => "QueryCausalExplanation";
    }

    public sealed record AdjustCampaignSimLodCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        Game.Simulation.Campaign.SimLodLevel TargetLod) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Campaign;
        public string ActionName => "AdjustCampaignSimLod";
    }

    public sealed record SettleFrontierTerritoryCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        string SettlementName,
        uint ColonistPopulation) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Campaign;
        public string ActionName => "SettleFrontierTerritory";
    }

    public sealed record DispatchTradeCaravanCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint SettlementId,
        float ExportGrainTons,
        float ImportSilverDeben) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Economy;
        public string ActionName => "DispatchTradeCaravan";
    }

    public sealed record DispatchGuidedCargoCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        uint OriginSettlementId,
        uint DestinationSettlementId,
        CommodityType Commodity,
        float QuantityTons,
        TransportMode Mode,
        float TransitCostDeben,
        float ExpectedSilverRevenueDeben,
        float RouteRisk01) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Economy;
        public string ActionName => "DispatchGuidedCargo";
    }

    #endregion

    #region Guided Chronicle Progression & Economic Relief

    public sealed record ClaimProgressionTaskRewardCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        string TaskId) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Politics;
        public string ActionName => "ClaimProgressionTaskReward";
    }

    public sealed record RequestEmergencyAssistanceCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        string ReasonTag) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Economy;
        public string ActionName => "RequestEmergencyAssistance";
    }

    public sealed record SetProgressionDeveloperRevealCommand(
        uint CommandId,
        uint PlayerId,
        uint KingdomId,
        HistoricalDate IssuedDate,
        bool RevealAll) : ISimulationCommand
    {
        public CommandCategory Category => CommandCategory.Politics;
        public string ActionName => "SetProgressionDeveloperReveal";
    }

    #endregion
}
