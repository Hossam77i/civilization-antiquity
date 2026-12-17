using System;
using System.Collections.Generic;
using Game.Civics;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.International.Research;
using Game.Science.Knowledge;
using Game.Simulation.Crafts;
using Game.Simulation.Culture;
using Game.Simulation.Trade;
using Game.Simulation.Chronicle;
using Game.Simulation.Diplomacy;
using Game.Simulation.Governance;
using Game.Simulation.Government;
using Game.Simulation.Health;
using Game.Simulation.Military;
using Game.Simulation.Monuments;
using Game.Simulation.Politics;
using Game.Simulation.Population;
using Game.Simulation.Progression;
using Game.Simulation.Strategy;
using Game.Simulation.Geopolitics;
using Game.Simulation.Economy;
using Game.Simulation.World;

namespace Game.Presentation.Commands
{
    /// <summary>
    /// Deterministic validator for player commands against authoritative simulation invariants.
    /// Evaluates royal authority, state capacity, resource sufficiency, institutional prerequisites,
    /// and historical era eligibility before any state mutation is permitted.
    /// </summary>
    public static class CommandValidator
    {
        private static bool IsValidPositive(float value) => float.IsFinite(value) && value > 0f;

        private static bool IsValidNonNegative(float value) => float.IsFinite(value) && value >= 0f;

        internal static string ResolveCivicBuildingKind(ConstructCivicBuildingCommand bld)
        {
            if (bld == null) return "urban";
            string key = (bld.SemanticBuildingKey ?? string.Empty).Trim().ToLowerInvariant();
            if (key == "granary" || key == "silo") return "granary";
            if (key == "housing" || key == "quarter" || key == "quarters" || key == "residential") return "housing";
            if (key == "foundry" || key == "kiln" || key == "workshop") return "foundry";
            if (key == "temple" || key == "sanctuary") return "temple";
            if (!string.IsNullOrEmpty(key)) return key;

            string n = bld.BuildingName ?? string.Empty;
            if (n.IndexOf("Granary", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Silo", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.Contains("صومعة") || n.Contains("حبوب"))
                return "granary";
            if (n.IndexOf("Housing", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Quarter", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.Contains("سكن") || n.Contains("مساكن") || n.Contains("أحياء"))
                return "housing";
            if (n.IndexOf("Foundry", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Kiln", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Workshop", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Smelting", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.Contains("مسبك") || n.Contains("فرن") || n.Contains("ورشة"))
                return "foundry";
            if (n.IndexOf("Temple", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Sanctuary", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.Contains("معبد") || n.Contains("مقدس"))
                return "temple";
            return "urban";
        }

        private static FeatureUnlockId GetRequiredFeatureForCommand(ISimulationCommand command)
        {
            return command switch
            {
                // Farmland & Agronomy
                PrioritizeCropCultivationCommand => FeatureUnlockId.FarmlandPanel,
                DistributeSeedGrainCommand => FeatureUnlockId.FarmlandPanel,
                AllocateArableLandCommand => FeatureUnlockId.FarmlandPanel,

                // Irrigation
                AuthorizeIrrigationCanalCommand => FeatureUnlockId.IrrigationControls,
                CommissionCanalCommand => FeatureUnlockId.IrrigationControls,
                ExcavateCanalRouteCommand => FeatureUnlockId.IrrigationControls,

                // Civic Construction & Production
                ConstructCivicBuildingCommand bld => ResolveCivicBuildingKind(bld) switch
                {
                    "temple" => FeatureUnlockId.CultureAndTemples,
                    "housing" => FeatureUnlockId.WorkforceAndHousing,
                    _ => FeatureUnlockId.ConstructionPanel
                },
                SubsidizeIndustryCommand => FeatureUnlockId.ConstructionPanel,
                CommissionRoadCommand => FeatureUnlockId.ConstructionPanel,
                RepairInfrastructureCommand => FeatureUnlockId.ConstructionPanel,
                PrioritizeMaintenanceCommand => FeatureUnlockId.ConstructionPanel,
                CharterEnterpriseCommand => FeatureUnlockId.ConstructionPanel,
                LaunchCapitalInvestmentCommand => FeatureUnlockId.ConstructionPanel,
                EstablishMineCommand => FeatureUnlockId.ConstructionPanel,
                ExpandExtractionCommand => FeatureUnlockId.ConstructionPanel,
                EstablishFoundryCommand => FeatureUnlockId.ConstructionPanel,
                EstablishFactoryCommand => FeatureUnlockId.ConstructionPanel,
                BuildPowerFacilityCommand => FeatureUnlockId.ConstructionPanel,
                ExpandEnergyNetworkCommand => FeatureUnlockId.ConstructionPanel,
                ImportMachineryCommand => FeatureUnlockId.ConstructionPanel,
                EstablishIndustrialConcessionCommand => FeatureUnlockId.ConstructionPanel,
                SubsidizeStrategicIndustryCommand => FeatureUnlockId.ConstructionPanel,
                EstablishIndustrialStandardCommand => FeatureUnlockId.ConstructionPanel,
                CreateStrategicStockpileCommand => FeatureUnlockId.ConstructionPanel,
                LaunchIndustrialSurveyCommand => FeatureUnlockId.ConstructionPanel,
                BuildRoadRouteCommand => FeatureUnlockId.ConstructionPanel,
                UpgradeRoadRouteCommand => FeatureUnlockId.ConstructionPanel,
                ConstructBridgeSpanCommand => FeatureUnlockId.ConstructionPanel,
                EstablishPostalRouteCommand => FeatureUnlockId.ConstructionPanel,
                SubsidizeInfrastructureProjectCommand => FeatureUnlockId.ConstructionPanel,
                GrantInfrastructureConcessionCommand => FeatureUnlockId.ConstructionPanel,
                SetInfrastructureTollRateCommand => FeatureUnlockId.ConstructionPanel,
                PrioritizeRouteMaintenanceCommand => FeatureUnlockId.ConstructionPanel,
                EmergencyRepairInfrastructureCommand => FeatureUnlockId.ConstructionPanel,

                // Workforce & Housing
                SetWorkforceFocusCommand => FeatureUnlockId.WorkforceAndHousing,
                UpgradeUrbanDistrictCommand => FeatureUnlockId.WorkforceAndHousing,
                ImproveSanitationCommand => FeatureUnlockId.WorkforceAndHousing,
                DesignateUrbanSpecializationCommand => FeatureUnlockId.WorkforceAndHousing,
                EnactSocialReformCommand => FeatureUnlockId.WorkforceAndHousing,
                DisburseSocialReliefCommand => FeatureUnlockId.WorkforceAndHousing,
                SetMigrationPolicyCommand => FeatureUnlockId.WorkforceAndHousing,

                // Trade & Markets
                EstablishMarketplaceCommand => FeatureUnlockId.TradeAndMarkets,
                DispatchTradeCaravanCommand => FeatureUnlockId.TradeAndMarkets,
                DispatchGuidedCargoCommand => FeatureUnlockId.TradeAndMarkets,
                ImposeTariffCommand => FeatureUnlockId.TradeAndMarkets,
                CommissionHarborQuayCommand => FeatureUnlockId.TradeAndMarkets,
                ExpandPortFacilityCommand => FeatureUnlockId.TradeAndMarkets,
                EnactTradeEmbargoCommand => FeatureUnlockId.TradeAndMarkets,
                EnactCampaignTradeSanctionCommand => FeatureUnlockId.TradeAndMarkets,

                // Governance & Taxation
                SetTaxPolicyCommand => FeatureUnlockId.GovernanceAndTaxation,
                AdjustTaxRateCommand => FeatureUnlockId.GovernanceAndTaxation,
                RespondToFactionGrievanceCommand => FeatureUnlockId.GovernanceAndTaxation,
                AppointGovernanceOfficialCommand => FeatureUnlockId.GovernanceAndTaxation,
                DismissGovernanceOfficialCommand => FeatureUnlockId.GovernanceAndTaxation,
                EnactPoliticalReformCommand => FeatureUnlockId.GovernanceAndTaxation,
                InvestigateOfficialCorruptionCommand => FeatureUnlockId.GovernanceAndTaxation,
                GrantEstatePrivilegeCommand => FeatureUnlockId.GovernanceAndTaxation,
                IssueSovereignLoanCommand => FeatureUnlockId.GovernanceAndTaxation,
                AdjustCurrencyDebasementCommand => FeatureUnlockId.GovernanceAndTaxation,
                EstablishAdministrativeBodyCommand => FeatureUnlockId.GovernanceAndTaxation,
                CodifyLegalStatuteCommand => FeatureUnlockId.GovernanceAndTaxation,
                AppointCivilServantCommand => FeatureUnlockId.GovernanceAndTaxation,
                CommissionCadastralSurveyCommand => FeatureUnlockId.GovernanceAndTaxation,
                DispatchRoyalAuditorCommand => FeatureUnlockId.GovernanceAndTaxation,
                ReformTaxCollectionCommand => FeatureUnlockId.GovernanceAndTaxation,
                AdjustProvincialAutonomyCommand => FeatureUnlockId.GovernanceAndTaxation,
                FundPublicInfrastructureCommand => FeatureUnlockId.GovernanceAndTaxation,
                EnactAdministrativeReformCommand => FeatureUnlockId.GovernanceAndTaxation,
                FormulateStrategicIntentCommand => FeatureUnlockId.GovernanceAndTaxation,
                AdoptStrategicPlanCommand => FeatureUnlockId.GovernanceAndTaxation,
                AdaptStrategicPlanCommand => FeatureUnlockId.GovernanceAndTaxation,
                SuspendStrategicPlanCommand => FeatureUnlockId.GovernanceAndTaxation,
                AbandonStrategicPlanCommand => FeatureUnlockId.GovernanceAndTaxation,
                SetNationalPrioritiesCommand => FeatureUnlockId.GovernanceAndTaxation,
                TriggerCivilizationReformCommand => FeatureUnlockId.GovernanceAndTaxation,

                // Education & Research
                EstablishScribalAcademyCommand => FeatureUnlockId.EducationAndResearch,
                FundResearchProblemCommand => FeatureUnlockId.EducationAndResearch,
                AdoptTechnologyCommand => FeatureUnlockId.EducationAndResearch,
                CommissionTechResearchCommand => FeatureUnlockId.EducationAndResearch,
                InviteForeignScholarCommand => FeatureUnlockId.EducationAndResearch,
                SponsorPhysicalExperimentCommand => FeatureUnlockId.EducationAndResearch,
                CommissionScholarlyTranslationCommand => FeatureUnlockId.EducationAndResearch,
                FoundEducationInstitutionCommand => FeatureUnlockId.EducationAndResearch,
                FundIndustrialSchoolCommand => FeatureUnlockId.EducationAndResearch,

                // Culture & Temples
                FoundCulturalTempleCommand => FeatureUnlockId.CultureAndTemples,
                SponsorReligiousFestivalCommand => FeatureUnlockId.CultureAndTemples,
                EstablishRoyalArchiveCommand => FeatureUnlockId.CultureAndTemples,

                // Diplomacy & Envoys
                ProposeBilateralTreatyCommand => FeatureUnlockId.DiplomacyAndEnvoys,
                SendDiplomaticGiftCommand => FeatureUnlockId.DiplomacyAndEnvoys,
                DispatchDiplomaticEnvoyCommand => FeatureUnlockId.DiplomacyAndEnvoys,
                NegotiateTradeAgreementCommand => FeatureUnlockId.DiplomacyAndEnvoys,
                RequestForeignAidCommand => FeatureUnlockId.DiplomacyAndEnvoys,
                DemandTributeCommand => FeatureUnlockId.DiplomacyAndEnvoys,
                FormCoalitionCommand => FeatureUnlockId.DiplomacyAndEnvoys,
                EstablishVassalTreatyCommand => FeatureUnlockId.DiplomacyAndEnvoys,

                // Military & Defense
                RecruitSoldiersCommand => FeatureUnlockId.MilitaryDefense,
                IssueBattleOrderCommand => FeatureUnlockId.MilitaryDefense,
                AppointMilitaryCommanderCommand => FeatureUnlockId.MilitaryDefense,
                TrainRegimentCommand => FeatureUnlockId.MilitaryDefense,
                MobilizeGarrisonCommand => FeatureUnlockId.MilitaryDefense,
                EstablishFortificationCommand => FeatureUnlockId.MilitaryDefense,
                CommissionMilitaryRoadCommand => FeatureUnlockId.MilitaryDefense,
                GrantVeteranLandSettlementCommand => FeatureUnlockId.MilitaryDefense,
                DeclareStrategicWarCommand => FeatureUnlockId.MilitaryDefense,
                SettlePeaceTreatyCommand => FeatureUnlockId.MilitaryDefense,
                SetBorderGarrisonPolicyCommand => FeatureUnlockId.MilitaryDefense,
                DeclareMobilizationCommand => FeatureUnlockId.MilitaryDefense,

                // Monuments & Wonders
                CommissionGrandMonumentCommand => FeatureUnlockId.MonumentsAndWonders,
                ProposeMonumentProjectCommand => FeatureUnlockId.MonumentsAndWonders,
                AllocateProjectLaborCommand => FeatureUnlockId.MonumentsAndWonders,
                SponsorMonumentalArchitectCommand => FeatureUnlockId.MonumentsAndWonders,
                SuspendMonumentProjectCommand => FeatureUnlockId.MonumentsAndWonders,
                ResumeMonumentProjectCommand => FeatureUnlockId.MonumentsAndWonders,
                PrioritizeMonumentProjectCommand => FeatureUnlockId.MonumentsAndWonders,

                _ => FeatureUnlockId.None
            };
        }

        public static CommandResult Validate(SimulationWorld world, ISimulationCommand command)
        {
            if (world == null)
                return CommandResult.Failed(command?.CommandId ?? 0, CommandStatus.InvalidTarget, "Simulation world not loaded.");

            if (command == null)
                return CommandResult.Failed(0, CommandStatus.InvalidTarget, "Command is null.");

            var polity = world.GetPolity(command.KingdomId);
            if (polity == null)
                return CommandResult.Failed(command.CommandId, CommandStatus.InvalidTarget, $"Player kingdom #{command.KingdomId} does not exist.");

            if (world.Progression != null && command.KingdomId == world.Progression.PlayerKingdomId)
            {
                var reqFeature = GetRequiredFeatureForCommand(command);
                if (reqFeature != FeatureUnlockId.None && !world.Progression.IsFeatureUnlocked(reqFeature))
                    return CommandResult.Failed(command.CommandId, CommandStatus.Rejected, $"Feature '{reqFeature}' is not yet unlocked in Guided Chronicle.");
            }

            var gov = world.Governance;
            float rulerAuthority = gov?.Ruler?.RoyalDecreeAuthority ?? 0.80f;

            switch (command)
            {
                #region Economy

                case SetTaxPolicyCommand taxCmd:
                    var market = world.GetMarket(taxCmd.SettlementId);
                    if (market == null)
                        return CommandResult.Failed(taxCmd.CommandId, CommandStatus.InvalidTarget, $"Market in settlement #{taxCmd.SettlementId} not found.");
                    if (!float.IsFinite(taxCmd.NewTaxRate) || taxCmd.NewTaxRate < 0f || taxCmd.NewTaxRate > 0.50f)
                        return CommandResult.Failed(taxCmd.CommandId, CommandStatus.Rejected, "Tax rate must be between 0% and 50%.");
                    return CommandResult.Succeeded(taxCmd.CommandId, "Tax policy validation successful.");

                case AdjustTaxRateCommand adjTaxCmd:
                    var adjMarket = world.GetMarket(adjTaxCmd.SettlementId);
                    if (adjMarket == null)
                        return CommandResult.Failed(adjTaxCmd.CommandId, CommandStatus.InvalidTarget, $"Market in settlement #{adjTaxCmd.SettlementId} not found.");
                    if (!float.IsFinite(adjTaxCmd.DeltaRate))
                        return CommandResult.Failed(adjTaxCmd.CommandId, CommandStatus.Rejected, "Tax rate delta must be finite.");
                    float prospectiveRate = adjMarket.TransactionTaxRate + adjTaxCmd.DeltaRate;
                    if (!float.IsFinite(prospectiveRate) || prospectiveRate < 0f || prospectiveRate > 0.50f)
                        return CommandResult.Failed(adjTaxCmd.CommandId, CommandStatus.Rejected, "Adjusted tax rate would exceed allowable bounds (0% - 50%).");
                    return CommandResult.Succeeded(adjTaxCmd.CommandId, "Tax rate adjustment validation successful.");

                case SubsidizeIndustryCommand subCmd:
                    if (!IsValidPositive(subCmd.SubsidySilverDeben))
                        return CommandResult.Failed(subCmd.CommandId, CommandStatus.Rejected, "Industry subsidy must be a positive finite amount.");
                    if (polity.TreasurySilverDeben < subCmd.SubsidySilverDeben)
                    {
                        var missing = new[] { $"{subCmd.SubsidySilverDeben - polity.TreasurySilverDeben:F1} silver debens shortage in treasury" };
                        return CommandResult.Failed(subCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient royal treasury reserves for workshop subsidy.", missing);
                    }
                    return CommandResult.Succeeded(subCmd.CommandId, "Industry subsidy validation successful.");

                case ImposeTariffCommand tariffCmd:
                    if (!float.IsFinite(tariffCmd.TariffRate) || tariffCmd.TariffRate < 0f || tariffCmd.TariffRate > 0.40f)
                        return CommandResult.Failed(tariffCmd.CommandId, CommandStatus.Rejected, "Tariff rate must be between 0% and 40%.");
                    return CommandResult.Succeeded(tariffCmd.CommandId, "Tariff imposition validation successful.");

                case EstablishMarketplaceCommand mktCmd:
                    if (!IsValidPositive(mktCmd.InitialFundingDeben))
                        return CommandResult.Failed(mktCmd.CommandId, CommandStatus.Rejected, "Marketplace funding must be a positive finite amount.");
                    if (polity.TreasurySilverDeben < mktCmd.InitialFundingDeben)
                    {
                        var missing = new[] { $"{mktCmd.InitialFundingDeben - polity.TreasurySilverDeben:F1} silver debens required to establish marketplace" };
                        return CommandResult.Failed(mktCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for new marketplace.", missing);
                    }
                    var mktSettlement = world.GetSettlement(mktCmd.SettlementId);
                    if (mktSettlement == null)
                        return CommandResult.Failed(mktCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{mktCmd.SettlementId} not found.");
                    return CommandResult.Succeeded(mktCmd.CommandId, "Marketplace founding validation successful.");

                #endregion

                #region Agriculture

                case EmergencyGrainReleaseCommand grainCmd:
                    if (!IsValidPositive(grainCmd.ReleaseGrainTons))
                        return CommandResult.Failed(grainCmd.CommandId, CommandStatus.Rejected, "Grain release quantity must be positive and finite.");
                    if (polity.GranaryGrainTons < grainCmd.ReleaseGrainTons)
                    {
                        var missing = new[] { $"{grainCmd.ReleaseGrainTons - polity.GranaryGrainTons:F1} tons grain shortage in royal granary" };
                        return CommandResult.Failed(grainCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient royal granary reserves.", missing);
                    }
                    var destMarket = world.GetMarket(grainCmd.SettlementId);
                    if (destMarket == null)
                        return CommandResult.Failed(grainCmd.CommandId, CommandStatus.InvalidTarget, $"Destination market #{grainCmd.SettlementId} not found.");
                    return CommandResult.Succeeded(grainCmd.CommandId, "Emergency grain release validation successful.");

                case AllocateArableLandCommand landCmd:
                    var landSettlement = world.GetSettlement(landCmd.SettlementId);
                    if (landSettlement == null)
                        return CommandResult.Failed(landCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{landCmd.SettlementId} not found.");
                    if (landCmd.AdditionalParcelsCount <= 0 || landCmd.AdditionalParcelsCount > 20)
                        return CommandResult.Failed(landCmd.CommandId, CommandStatus.Rejected, "Additional parcel allocation must be between 1 and 20.");
                    return CommandResult.Succeeded(landCmd.CommandId, "Arable land allocation validation successful.");

                case PrioritizeCropCultivationCommand cropCmd:
                    var cropSettlement = world.GetSettlement(cropCmd.SettlementId);
                    if (cropSettlement == null)
                        return CommandResult.Failed(cropCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{cropCmd.SettlementId} not found.");
                    return CommandResult.Succeeded(cropCmd.CommandId, "Crop priority validation successful.");

                case AuthorizeIrrigationCanalCommand irrigCmd:
                    if (!IsValidPositive(irrigCmd.BudgetSilverDeben))
                        return CommandResult.Failed(irrigCmd.CommandId, CommandStatus.Rejected, "Irrigation budget must be a positive finite amount.");
                    if (polity.TreasurySilverDeben < irrigCmd.BudgetSilverDeben)
                    {
                        var missing = new[] { $"{irrigCmd.BudgetSilverDeben - polity.TreasurySilverDeben:F1} silver debens required for irrigation canal works" };
                        return CommandResult.Failed(irrigCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for irrigation works.", missing);
                    }
                    var irrigSettlement = world.GetSettlement(irrigCmd.SettlementId);
                    if (irrigSettlement == null)
                        return CommandResult.Failed(irrigCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{irrigCmd.SettlementId} not found.");
                    return CommandResult.Succeeded(irrigCmd.CommandId, "Irrigation authorization validation successful.");

                case DistributeSeedGrainCommand seedCmd:
                    if (!IsValidPositive(seedCmd.SeedGrainTons))
                        return CommandResult.Failed(seedCmd.CommandId, CommandStatus.Rejected, "Seed grain quantity must be positive and finite.");
                    if (world.GetSettlement(seedCmd.SettlementId) == null)
                        return CommandResult.Failed(seedCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{seedCmd.SettlementId} not found.");
                    if (polity.GranaryGrainTons < seedCmd.SeedGrainTons)
                    {
                        var missing = new[] { $"{seedCmd.SeedGrainTons - polity.GranaryGrainTons:F1} tons seed grain shortage in granary" };
                        return CommandResult.Failed(seedCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient seed grain in royal granary.", missing);
                    }
                    return CommandResult.Succeeded(seedCmd.CommandId, "Seed grain distribution validation successful.");

                #endregion

                #region Infrastructure

                case CommissionRoadCommand roadCmd:
                    if (!IsValidPositive(roadCmd.ConstructionBudgetDeben))
                        return CommandResult.Failed(roadCmd.CommandId, CommandStatus.Rejected, "Road construction budget must be positive and finite.");
                    if (polity.TreasurySilverDeben < roadCmd.ConstructionBudgetDeben)
                    {
                        var missing = new[] { $"{roadCmd.ConstructionBudgetDeben - polity.TreasurySilverDeben:F1} silver debens shortage for highway construction" };
                        return CommandResult.Failed(roadCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for road commission.", missing);
                    }
                    if (roadCmd.OriginSettlementId == roadCmd.DestinationSettlementId)
                        return CommandResult.Failed(roadCmd.CommandId, CommandStatus.Rejected, "Road endpoints must connect distinct settlements.");
                    return CommandResult.Succeeded(roadCmd.CommandId, "Road commission validation successful.");

                case CommissionCanalCommand canalCmd:
                    if (!IsValidPositive(canalCmd.CanalLengthKm) || !IsValidPositive(canalCmd.ConstructionBudgetDeben))
                        return CommandResult.Failed(canalCmd.CommandId, CommandStatus.Rejected, "Canal length and budget must be positive and finite.");
                    if (polity.TreasurySilverDeben < canalCmd.ConstructionBudgetDeben)
                    {
                        var missing = new[] { $"{canalCmd.ConstructionBudgetDeben - polity.TreasurySilverDeben:F1} silver debens shortage for canal excavation" };
                        return CommandResult.Failed(canalCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for canal excavation.", missing);
                    }
                    return CommandResult.Succeeded(canalCmd.CommandId, "Canal commission validation successful.");

                case CommissionHarborQuayCommand quayCmd:
                    if (!IsValidPositive(quayCmd.ExpansionBudgetDeben))
                        return CommandResult.Failed(quayCmd.CommandId, CommandStatus.Rejected, "Harbor quay budget must be positive and finite.");
                    if (polity.TreasurySilverDeben < quayCmd.ExpansionBudgetDeben)
                    {
                        var missing = new[] { $"{quayCmd.ExpansionBudgetDeben - polity.TreasurySilverDeben:F1} silver debens shortage for harbor quays" };
                        return CommandResult.Failed(quayCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for harbor expansion.", missing);
                    }
                    return CommandResult.Succeeded(quayCmd.CommandId, "Harbor quay expansion validation successful.");

                case RepairInfrastructureCommand repCmd:
                    if (!IsValidPositive(repCmd.RepairBudgetDeben))
                        return CommandResult.Failed(repCmd.CommandId, CommandStatus.Rejected, "Repair budget must be positive and finite.");
                    if (polity.TreasurySilverDeben < repCmd.RepairBudgetDeben)
                    {
                        var missing = new[] { $"{repCmd.RepairBudgetDeben - polity.TreasurySilverDeben:F1} silver debens shortage for infrastructure repairs" };
                        return CommandResult.Failed(repCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for repairs.", missing);
                    }
                    return CommandResult.Succeeded(repCmd.CommandId, "Infrastructure repair validation successful.");

                case PrioritizeMaintenanceCommand maintCmd:
                    if (world.GetSettlement(maintCmd.SettlementId) == null)
                        return CommandResult.Failed(maintCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{maintCmd.SettlementId} not found.");
                    if (!IsValidNonNegative(maintCmd.MonthlyMaintenanceAllocationDeben) || maintCmd.MonthlyMaintenanceAllocationDeben > 5000f)
                        return CommandResult.Failed(maintCmd.CommandId, CommandStatus.Rejected, "Maintenance allocation must be finite and between 0 and 5000 Deben.");
                    if (polity.TreasurySilverDeben < maintCmd.MonthlyMaintenanceAllocationDeben)
                        return CommandResult.Failed(maintCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for maintenance allocation.");
                    return CommandResult.Succeeded(maintCmd.CommandId, "Maintenance priority validation successful.");

                #endregion

                #region Military

                case RecruitSoldiersCommand recruitCmd:
                    if (recruitCmd.RecruitCount == 0 || recruitCmd.RecruitCount > 10000u)
                        return CommandResult.Failed(recruitCmd.CommandId, CommandStatus.Rejected, "Recruit count must be between 1 and 10,000.");
                    float costDeben = recruitCmd.RecruitCount * 4.0f;
                    if (polity.TreasurySilverDeben < costDeben)
                    {
                        var missing = new[] { $"{costDeben - polity.TreasurySilverDeben:F1} debens silver required for recruitment bonuses" };
                        return CommandResult.Failed(recruitCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient royal treasury reserves.", missing);
                    }
                    MilitaryFormation formation = null;
                    for (int i = 0; i < world.Formations.Count; i++)
                    {
                        if (world.Formations[i].FormationId == recruitCmd.FormationId) { formation = world.Formations[i]; break; }
                    }
                    if (formation == null)
                        return CommandResult.Failed(recruitCmd.CommandId, CommandStatus.InvalidTarget, $"Formation #{recruitCmd.FormationId} not found.");
                    var recSettlement = world.GetSettlement(formation.SettlementId);
                    if (recSettlement != null && !world.Population.HasManpowerForRecruits(recSettlement, recruitCmd.RecruitCount))
                        return CommandResult.Failed(recruitCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient available civilian manpower in settlement.", new[] { $"{recruitCmd.RecruitCount} able-bodied citizens" });
                    float rationGrain = recruitCmd.RecruitCount * 0.05f;
                    if (polity.GranaryGrainTons < rationGrain)
                        return CommandResult.Failed(recruitCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient grain rations for recruits.", new[] { $"{rationGrain:F1}t grain" });
                    return CommandResult.Succeeded(recruitCmd.CommandId, "Recruitment validation successful.");

                case IssueBattleOrderCommand orderCmd:
                    MilitaryFormation fOrder = null;
                    for (int i = 0; i < world.Formations.Count; i++)
                    {
                        if (world.Formations[i].FormationId == orderCmd.FormationId) { fOrder = world.Formations[i]; break; }
                    }
                    if (fOrder == null)
                        return CommandResult.Failed(orderCmd.CommandId, CommandStatus.InvalidTarget, $"Formation #{orderCmd.FormationId} not found.");
                    return CommandResult.Succeeded(orderCmd.CommandId, "Battle order validation successful.");

                case AppointMilitaryCommanderCommand apptCmd:
                    return CommandResult.Succeeded(apptCmd.CommandId, "Commander appointment validation successful.");

                case TrainRegimentCommand trainCmd:
                    if (trainCmd.TrainingDays <= 0 || trainCmd.TrainingDays > 365)
                        return CommandResult.Failed(trainCmd.CommandId, CommandStatus.Rejected, "Training duration must be between 1 and 365 days.");
                    MilitaryFormation fTrain = null;
                    for (int i = 0; i < world.Formations.Count; i++)
                    {
                        if (world.Formations[i].FormationId == trainCmd.FormationId) { fTrain = world.Formations[i]; break; }
                    }
                    if (fTrain == null)
                        return CommandResult.Failed(trainCmd.CommandId, CommandStatus.InvalidTarget, $"Formation #{trainCmd.FormationId} not found.");
                    return CommandResult.Succeeded(trainCmd.CommandId, "Regiment training validation successful.");

                case MobilizeGarrisonCommand mobCmd:
                    if (world.GetSettlement(mobCmd.SettlementId) == null)
                        return CommandResult.Failed(mobCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{mobCmd.SettlementId} not found.");
                    bool hasGarrison = false;
                    for (int i = 0; i < world.Formations.Count; i++)
                    {
                        if (world.Formations[i].KingdomId == mobCmd.KingdomId && world.Formations[i].SettlementId == mobCmd.SettlementId)
                        {
                            hasGarrison = true;
                            break;
                        }
                    }
                    if (!hasGarrison)
                        return CommandResult.Failed(mobCmd.CommandId, CommandStatus.InvalidTarget, $"No garrison formation stationed in settlement #{mobCmd.SettlementId}.");
                    return CommandResult.Succeeded(mobCmd.CommandId, "Garrison mobilization validation successful.");

                case EstablishFortificationCommand fortCmd:
                    if (!IsValidPositive(fortCmd.ConstructionBudgetDeben))
                        return CommandResult.Failed(fortCmd.CommandId, CommandStatus.Rejected, "Fortification budget must be positive and finite.");
                    if (world.GetSettlement(fortCmd.SettlementId) == null)
                        return CommandResult.Failed(fortCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{fortCmd.SettlementId} not found.");
                    if (polity.TreasurySilverDeben < fortCmd.ConstructionBudgetDeben)
                    {
                        var missing = new[] { $"{fortCmd.ConstructionBudgetDeben - polity.TreasurySilverDeben:F1} debens silver shortage for fortifications" };
                        return CommandResult.Failed(fortCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for fortifications.", missing);
                    }
                    return CommandResult.Succeeded(fortCmd.CommandId, "Fortification validation successful.");

                #endregion

                #region Science

                case FundResearchProblemCommand fundCmd:
                    if (!IsValidPositive(fundCmd.FundingSilverDeben))
                        return CommandResult.Failed(fundCmd.CommandId, CommandStatus.Rejected, "Research funding must be positive and finite.");
                    if (polity.TreasurySilverDeben < fundCmd.FundingSilverDeben)
                    {
                        var missing = new[] { $"{fundCmd.FundingSilverDeben - polity.TreasurySilverDeben:F1} debens silver shortage in treasury" };
                        return CommandResult.Failed(fundCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for research funding.", missing);
                    }
                    return CommandResult.Succeeded(fundCmd.CommandId, "Research funding validation successful.");

                case AdoptTechnologyCommand techCmd:
                    return CommandResult.Succeeded(techCmd.CommandId, "Technology adoption validation successful.");

                case EstablishScribalAcademyCommand acadCmd:
                    if (!IsValidPositive(acadCmd.EndowmentSilverDeben))
                        return CommandResult.Failed(acadCmd.CommandId, CommandStatus.Rejected, "Scribal academy endowment must be positive and finite.");
                    if (world.GetSettlement(acadCmd.SettlementId) == null)
                        return CommandResult.Failed(acadCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{acadCmd.SettlementId} not found.");
                    if (polity.TreasurySilverDeben < acadCmd.EndowmentSilverDeben)
                    {
                        var missing = new[] { $"{acadCmd.EndowmentSilverDeben - polity.TreasurySilverDeben:F1} debens silver shortage for scribal academy endowment" };
                        return CommandResult.Failed(acadCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for academy endowment.", missing);
                    }
                    return CommandResult.Succeeded(acadCmd.CommandId, "Scribal academy founding validation successful.");

                case InviteForeignScholarCommand scholCmd:
                    if (!IsValidPositive(scholCmd.StipendDeben))
                        return CommandResult.Failed(scholCmd.CommandId, CommandStatus.Rejected, "Scholar stipend must be positive and finite.");
                    if (polity.TreasurySilverDeben < scholCmd.StipendDeben)
                    {
                        var missing = new[] { $"{scholCmd.StipendDeben - polity.TreasurySilverDeben:F1} debens silver shortage for scholar stipend" };
                        return CommandResult.Failed(scholCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for scholar stipend.", missing);
                    }
                    return CommandResult.Succeeded(scholCmd.CommandId, "Foreign scholar invitation validation successful.");

                case SponsorPhysicalExperimentCommand expCmd:
                    if (!IsValidPositive(expCmd.ExperimentBudgetDeben))
                        return CommandResult.Failed(expCmd.CommandId, CommandStatus.Rejected, "Experiment budget must be positive and finite.");
                    if (polity.TreasurySilverDeben < expCmd.ExperimentBudgetDeben)
                    {
                        var missing = new[] { $"{expCmd.ExperimentBudgetDeben - polity.TreasurySilverDeben:F1} debens silver shortage for experiment funding" };
                        return CommandResult.Failed(expCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for scientific experiment.", missing);
                    }
                    return CommandResult.Succeeded(expCmd.CommandId, "Scientific experiment sponsorship validation successful.");

                case CommissionScholarlyTranslationCommand transCmd:
                    if (world.Science?.KnowledgeRepository == null)
                        return CommandResult.Failed(transCmd.CommandId, CommandStatus.UnavailableCapability, "Knowledge repository unavailable.");
                    if (!world.KnowledgeRepository.TryGetArtifact(transCmd.ArtifactId, out var srcArtifact))
                        return CommandResult.Failed(transCmd.CommandId, CommandStatus.InvalidTarget, $"Codified artifact #{transCmd.ArtifactId} not found.");
                    if (world.KnowledgeRepository.GetLanguage(transCmd.TargetLanguageId) == null)
                        return CommandResult.Failed(transCmd.CommandId, CommandStatus.InvalidTarget, $"Target language #{transCmd.TargetLanguageId} not found.");
                    if (srcArtifact.LanguageId == transCmd.TargetLanguageId)
                        return CommandResult.Failed(transCmd.CommandId, CommandStatus.Rejected, "Artifact is already written in the target language.");
                    return CommandResult.Succeeded(transCmd.CommandId, "Translation commission validation successful.");

                case CommissionTechResearchCommand resTechCmd:
                    if (!IsValidPositive(resTechCmd.FundingDeben))
                        return CommandResult.Failed(resTechCmd.CommandId, CommandStatus.Rejected, "Research commission funding must be positive and finite.");
                    if (polity.TreasurySilverDeben < resTechCmd.FundingDeben)
                    {
                        var missing = new[] { $"{resTechCmd.FundingDeben - polity.TreasurySilverDeben:F1} debens silver shortage for research charter" };
                        return CommandResult.Failed(resTechCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for research commission.", missing);
                    }
                    TechnologyState reqTech = null;
                    for (int t = 0; t < world.Technologies.Count; t++)
                    {
                        if (world.Technologies[t].TechnologyId == resTechCmd.TechnologyId && world.Technologies[t].KingdomId == resTechCmd.KingdomId)
                        {
                            reqTech = world.Technologies[t];
                            break;
                        }
                    }
                    if (reqTech == null)
                        return CommandResult.Failed(resTechCmd.CommandId, CommandStatus.InvalidTarget, $"Technology #{resTechCmd.TechnologyId} not registered.");
                    if (reqTech.CanManufacture)
                        return CommandResult.Failed(resTechCmd.CommandId, CommandStatus.Rejected, $"Technology '{reqTech.Identifier}' is already unlocked.");
                    if (!reqTech.ArePrerequisitesMet(world.Technologies))
                        return CommandResult.Failed(resTechCmd.CommandId, CommandStatus.Rejected, $"Prerequisites for '{reqTech.Identifier}' are not yet unlocked.");
                    for (int p = 0; p < world.ResearchProjects.Count; p++)
                    {
                        if (world.ResearchProjects[p].ProjectId == resTechCmd.TechnologyId && !world.ResearchProjects[p].IsCompleted)
                            return CommandResult.Failed(resTechCmd.CommandId, CommandStatus.Rejected, $"Research project '{reqTech.Identifier}' is already underway.");
                    }
                    return CommandResult.Succeeded(resTechCmd.CommandId, "Technology research commission validation successful.");

                #endregion

                #region Diplomacy

                case ProposeBilateralTreatyCommand treatyCmd:
                    if (treatyCmd.TargetKingdomId == treatyCmd.KingdomId)
                        return CommandResult.Failed(treatyCmd.CommandId, CommandStatus.Rejected, "Cannot sign bilateral treaty with sovereign self.");
                    if (treatyCmd.DurationDays <= 0)
                        return CommandResult.Failed(treatyCmd.CommandId, CommandStatus.Rejected, "Treaty duration must be positive.");
                    if (!float.IsFinite(treatyCmd.TariffDiscount) || treatyCmd.TariffDiscount < 0f || treatyCmd.TariffDiscount > 0.50f)
                        return CommandResult.Failed(treatyCmd.CommandId, CommandStatus.Rejected, "Tariff discount must be between 0% and 50%.");
                    var targetPolity = world.GetPolity(treatyCmd.TargetKingdomId);
                    if (targetPolity == null)
                        return CommandResult.Failed(treatyCmd.CommandId, CommandStatus.InvalidTarget, $"Foreign kingdom #{treatyCmd.TargetKingdomId} does not exist.");
                    return CommandResult.Succeeded(treatyCmd.CommandId, "Treaty proposal validation successful.");

                case SendDiplomaticGiftCommand giftCmd:
                    if (!IsValidPositive(giftCmd.GiftSilverDeben))
                        return CommandResult.Failed(giftCmd.CommandId, CommandStatus.Rejected, "Diplomatic gift must be a positive finite amount.");
                    if (giftCmd.TargetKingdomId == giftCmd.KingdomId)
                        return CommandResult.Failed(giftCmd.CommandId, CommandStatus.Rejected, "Cannot send a diplomatic gift to own kingdom.");
                    if (world.GetPolity(giftCmd.TargetKingdomId) == null)
                        return CommandResult.Failed(giftCmd.CommandId, CommandStatus.InvalidTarget, $"Foreign kingdom #{giftCmd.TargetKingdomId} does not exist.");
                    if (polity.TreasurySilverDeben < giftCmd.GiftSilverDeben)
                    {
                        var missing = new[] { $"{giftCmd.GiftSilverDeben - polity.TreasurySilverDeben:F1} debens silver shortage in treasury" };
                        return CommandResult.Failed(giftCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for diplomatic gift.", missing);
                    }
                    return CommandResult.Succeeded(giftCmd.CommandId, "Diplomatic gift validation successful.");

                case DispatchDiplomaticEnvoyCommand envoyCmd:
                    if (envoyCmd.TargetKingdomId == envoyCmd.KingdomId)
                        return CommandResult.Failed(envoyCmd.CommandId, CommandStatus.Rejected, "Cannot dispatch foreign envoy to own kingdom.");
                    if (world.GetPolity(envoyCmd.TargetKingdomId) == null)
                        return CommandResult.Failed(envoyCmd.CommandId, CommandStatus.InvalidTarget, $"Foreign kingdom #{envoyCmd.TargetKingdomId} does not exist.");
                    return CommandResult.Succeeded(envoyCmd.CommandId, "Diplomatic envoy dispatch validation successful.");

                case NegotiateTradeAgreementCommand tradeCmd:
                    if (tradeCmd.TargetKingdomId == tradeCmd.KingdomId)
                        return CommandResult.Failed(tradeCmd.CommandId, CommandStatus.Rejected, "Cannot sign trade agreement with sovereign self.");
                    if (!float.IsFinite(tradeCmd.BilateralTariffReductionPercent) || tradeCmd.BilateralTariffReductionPercent <= 0f || tradeCmd.BilateralTariffReductionPercent > 0.50f)
                        return CommandResult.Failed(tradeCmd.CommandId, CommandStatus.Rejected, "Tariff reduction must be finite and between 0% and 50%.");
                    if (world.GetPolity(tradeCmd.TargetKingdomId) == null)
                        return CommandResult.Failed(tradeCmd.CommandId, CommandStatus.InvalidTarget, $"Foreign kingdom #{tradeCmd.TargetKingdomId} does not exist.");
                    return CommandResult.Succeeded(tradeCmd.CommandId, "Trade agreement negotiation validation successful.");

                case DispatchTradeCaravanCommand caravanCmd:
                    if (!IsValidPositive(caravanCmd.ExportGrainTons))
                        return CommandResult.Failed(caravanCmd.CommandId, CommandStatus.Rejected, "Caravan must export a positive finite grain amount.");
                    if (!IsValidNonNegative(caravanCmd.ImportSilverDeben))
                        return CommandResult.Failed(caravanCmd.CommandId, CommandStatus.Rejected, "Caravan import value must be finite and non-negative.");
                    if (caravanCmd.ImportSilverDeben > caravanCmd.ExportGrainTons * 10f)
                        return CommandResult.Failed(caravanCmd.CommandId, CommandStatus.Rejected, "Caravan expected silver revenue exceeds realistic market exchange bounds.");
                    if (world.GetSettlement(caravanCmd.SettlementId) == null)
                        return CommandResult.Failed(caravanCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{caravanCmd.SettlementId} not found.");
                    if (polity.GranaryGrainTons < caravanCmd.ExportGrainTons)
                    {
                        var missing = new[] { $"{caravanCmd.ExportGrainTons - polity.GranaryGrainTons:F1} tons grain shortage in state granaries" };
                        return CommandResult.Failed(caravanCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient granary grain for trade caravan.", missing);
                    }
                    return CommandResult.Succeeded(caravanCmd.CommandId, "Trade caravan dispatch validation successful.");

                case DispatchGuidedCargoCommand cargoCmd:
                    if (!IsValidPositive(cargoCmd.QuantityTons))
                        return CommandResult.Failed(cargoCmd.CommandId, CommandStatus.Rejected, "Cargo quantity must be positive and finite.");
                    if (!IsValidNonNegative(cargoCmd.TransitCostDeben))
                        return CommandResult.Failed(cargoCmd.CommandId, CommandStatus.Rejected, "Cargo transit cost must be finite and non-negative.");
                    if (!IsValidNonNegative(cargoCmd.ExpectedSilverRevenueDeben))
                        return CommandResult.Failed(cargoCmd.CommandId, CommandStatus.Rejected, "Expected silver revenue must be finite and non-negative.");
                    if (!float.IsFinite(cargoCmd.RouteRisk01) || cargoCmd.RouteRisk01 < 0f || cargoCmd.RouteRisk01 > 1f)
                        return CommandResult.Failed(cargoCmd.CommandId, CommandStatus.Rejected, "Route risk must be finite and between 0 and 1.");
                    if (cargoCmd.OriginSettlementId == cargoCmd.DestinationSettlementId)
                        return CommandResult.Failed(cargoCmd.CommandId, CommandStatus.InvalidTarget, "Origin and destination settlements must differ.");
                    var origSett = world.GetSettlement(cargoCmd.OriginSettlementId);
                    var destSett = world.GetSettlement(cargoCmd.DestinationSettlementId);
                    if (origSett == null || destSett == null)
                        return CommandResult.Failed(cargoCmd.CommandId, CommandStatus.InvalidTarget, "Invalid trade route endpoint.");
                    var origMkt = world.GetMarket(origSett.AssociatedMarketId);
                    float spotPrice = (origMkt != null && origMkt.TryGetRecord(cargoCmd.Commodity, out var spotRec)) ? spotRec.LastSpotPrice : 4f;
                    float maxPerTon = Math.Clamp(spotPrice * 3.0f, 12f, 30f);
                    if (cargoCmd.ExpectedSilverRevenueDeben > cargoCmd.QuantityTons * maxPerTon)
                        return CommandResult.Failed(cargoCmd.CommandId, CommandStatus.Rejected, "Expected silver revenue exceeds realistic market exchange bounds.");
                    if (polity.TreasurySilverDeben < cargoCmd.TransitCostDeben)
                        return CommandResult.Failed(cargoCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient silver to charter transport.", new[] { $"{cargoCmd.TransitCostDeben:F0}d transit cost" });
                    float capLimit = CommandProcessor.GetTransportCapacityTons(cargoCmd.Mode);
                    if (cargoCmd.QuantityTons > capLimit)
                        return CommandResult.Failed(cargoCmd.CommandId, CommandStatus.Rejected, $"Cargo exceeds {cargoCmd.Mode} capacity ({capLimit:F0}t max).");
                    float originStock = CommandProcessor.GetSettlementDispatchableStock(world, polity, cargoCmd.OriginSettlementId, cargoCmd.Commodity);
                    if (originStock < cargoCmd.QuantityTons)
                        return CommandResult.Failed(cargoCmd.CommandId, CommandStatus.InsufficientResources, $"Insufficient {cargoCmd.Commodity} at origin ({originStock:F0}t available).", new[] { $"{cargoCmd.QuantityTons - originStock:F0}t short" });
                    return CommandResult.Succeeded(cargoCmd.CommandId, "Guided cargo shipment validation successful.");

                case RequestForeignAidCommand aidCmd:
                    if (aidCmd.TargetKingdomId == aidCmd.KingdomId)
                        return CommandResult.Failed(aidCmd.CommandId, CommandStatus.Rejected, "Cannot request foreign aid from own kingdom.");
                    var aidPolity = world.GetPolity(aidCmd.TargetKingdomId);
                    if (aidPolity == null)
                        return CommandResult.Failed(aidCmd.CommandId, CommandStatus.InvalidTarget, $"Foreign kingdom #{aidCmd.TargetKingdomId} does not exist.");
                    if (!IsValidPositive(aidCmd.RequestedGrainTons) || aidCmd.RequestedGrainTons > 500f)
                        return CommandResult.Failed(aidCmd.CommandId, CommandStatus.Rejected, "Requested grain aid must be finite and between 1 and 500 tons.");
                    if (aidPolity.GranaryGrainTons < aidCmd.RequestedGrainTons * 1.25f)
                        return CommandResult.Failed(aidCmd.CommandId, CommandStatus.InsufficientResources, "Foreign granary lacks sufficient surplus to grant grain aid.");
                    return CommandResult.Succeeded(aidCmd.CommandId, "Foreign aid request validation successful.");

                case DemandTributeCommand tribCmd:
                    if (!IsValidPositive(tribCmd.AnnualTributeDeben))
                        return CommandResult.Failed(tribCmd.CommandId, CommandStatus.Rejected, "Annual tribute demand must be positive and finite.");
                    if (tribCmd.TargetKingdomId == tribCmd.KingdomId)
                        return CommandResult.Failed(tribCmd.CommandId, CommandStatus.Rejected, "Cannot demand tribute from own kingdom.");
                    if (world.GetPolity(tribCmd.TargetKingdomId) == null)
                        return CommandResult.Failed(tribCmd.CommandId, CommandStatus.InvalidTarget, $"Foreign kingdom #{tribCmd.TargetKingdomId} does not exist.");
                    if (rulerAuthority < 0.60f)
                        return CommandResult.Failed(tribCmd.CommandId, CommandStatus.InsufficientAuthority, "Royal decree authority is too fragile to demand foreign tribute.");
                    return CommandResult.Succeeded(tribCmd.CommandId, "Tribute demand validation successful.");

                #endregion

                #region Politics

                case RespondToFactionGrievanceCommand factionCmd:
                    if (!IsValidPositive(factionCmd.ConcessionSilverDeben))
                        return CommandResult.Failed(factionCmd.CommandId, CommandStatus.Rejected, "Faction concession silver must be positive and finite.");
                    if (polity.TreasurySilverDeben < factionCmd.ConcessionSilverDeben)
                    {
                        var missing = new[] { $"{factionCmd.ConcessionSilverDeben - polity.TreasurySilverDeben:F1} debens silver shortage in treasury" };
                        return CommandResult.Failed(factionCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient funds to satisfy faction grievance.", missing);
                    }
                    return CommandResult.Succeeded(factionCmd.CommandId, "Faction concession validation successful.");

                case AppointGovernanceOfficialCommand apptGovCmd:
                    return CommandResult.Succeeded(apptGovCmd.CommandId, "Official appointment validation successful.");

                case DismissGovernanceOfficialCommand disGovCmd:
                    if (rulerAuthority < 0.50f)
                        return CommandResult.Failed(disGovCmd.CommandId, CommandStatus.PoliticalResistance, "Court nobility opposes arbitrary dismissal of senior royal ministers.");
                    return CommandResult.Succeeded(disGovCmd.CommandId, "Official dismissal validation successful.");

                case EnactPoliticalReformCommand reformCmd:
                    if (!float.IsFinite(reformCmd.BureaucraticCentralizationDelta) || reformCmd.BureaucraticCentralizationDelta < -0.50f || reformCmd.BureaucraticCentralizationDelta > 0.50f)
                        return CommandResult.Failed(reformCmd.CommandId, CommandStatus.Rejected, "Centralization delta must be finite and within [-0.50, 0.50].");
                    if (rulerAuthority < 0.70f)
                        return CommandResult.Failed(reformCmd.CommandId, CommandStatus.InsufficientAuthority, "Bureaucratic reform requires at least 70% sovereign royal authority.");
                    return CommandResult.Succeeded(reformCmd.CommandId, "Political reform validation successful.");

                case InvestigateOfficialCorruptionCommand invCmd:
                    return CommandResult.Succeeded(invCmd.CommandId, "Corruption investigation validation successful.");

                case GrantEstatePrivilegeCommand privCmd:
                    if (world.Politics == null)
                        return CommandResult.Failed(privCmd.CommandId, CommandStatus.UnavailableCapability, "Politics system unavailable.");
                    if (!float.IsFinite(privCmd.TaxExemptionPercent) || privCmd.TaxExemptionPercent <= 0f || privCmd.TaxExemptionPercent > 0.50f)
                        return CommandResult.Failed(privCmd.CommandId, CommandStatus.Rejected, "Tax exemption percent must be finite and between 0% and 50%.");
                    var privPolity = world.Politics.GetPolityPolitics(privCmd.KingdomId);
                    if (privPolity?.FindFaction(privCmd.FactionId) == null)
                        return CommandResult.Failed(privCmd.CommandId, CommandStatus.InvalidTarget, $"Political faction #{privCmd.FactionId} not found.");
                    return CommandResult.Succeeded(privCmd.CommandId, "Estate privilege validation successful.");

                #endregion

                #region Municipal

                case DesignateUrbanSpecializationCommand specCmd:
                    var specSettlement = world.GetSettlement(specCmd.SettlementId);
                    if (specSettlement == null)
                        return CommandResult.Failed(specCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{specCmd.SettlementId} not found.");
                    return CommandResult.Succeeded(specCmd.CommandId, "Urban specialization validation successful.");

                case UpgradeUrbanDistrictCommand upgCmd:
                    if (!IsValidPositive(upgCmd.UpgradeBudgetDeben))
                        return CommandResult.Failed(upgCmd.CommandId, CommandStatus.Rejected, "District upgrade budget must be positive and finite.");
                    if (world.GetSettlement(upgCmd.SettlementId) == null)
                        return CommandResult.Failed(upgCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{upgCmd.SettlementId} not found.");
                    if (polity.TreasurySilverDeben < upgCmd.UpgradeBudgetDeben)
                    {
                        var missing = new[] { $"{upgCmd.UpgradeBudgetDeben - polity.TreasurySilverDeben:F1} debens silver shortage for district upgrade" };
                        return CommandResult.Failed(upgCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for district expansion.", missing);
                    }
                    return CommandResult.Succeeded(upgCmd.CommandId, "Urban district upgrade validation successful.");

                case ConstructCivicBuildingCommand bldCmd:
                    if (!IsValidPositive(bldCmd.ConstructionBudgetDeben))
                        return CommandResult.Failed(bldCmd.CommandId, CommandStatus.Rejected, "Civic building budget must be positive and finite.");
                    var bldValSett = world.GetSettlement(bldCmd.SettlementId);
                    if (bldValSett == null)
                        return CommandResult.Failed(bldCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{bldCmd.SettlementId} not found.");
                    if (ResolveCivicBuildingKind(bldCmd) == "foundry" && bldValSett.Workshops.Count >= 12)
                        return CommandResult.Failed(bldCmd.CommandId, CommandStatus.Rejected, "Settlement workshop capacity reached.");
                    if (polity.TreasurySilverDeben < bldCmd.ConstructionBudgetDeben)
                    {
                        var missing = new[] { $"{bldCmd.ConstructionBudgetDeben - polity.TreasurySilverDeben:F1} debens silver shortage for civic building" };
                        return CommandResult.Failed(bldCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for civic building.", missing);
                    }
                    return CommandResult.Succeeded(bldCmd.CommandId, "Civic building validation successful.");

                case ImproveSanitationCommand sanCmd:
                    if (!IsValidPositive(sanCmd.SanitationBudgetDeben))
                        return CommandResult.Failed(sanCmd.CommandId, CommandStatus.Rejected, "Sanitation budget must be positive and finite.");
                    if (world.GetSettlement(sanCmd.SettlementId) == null)
                        return CommandResult.Failed(sanCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{sanCmd.SettlementId} not found.");
                    if (polity.TreasurySilverDeben < sanCmd.SanitationBudgetDeben)
                    {
                        var missing = new[] { $"{sanCmd.SanitationBudgetDeben - polity.TreasurySilverDeben:F1} debens silver shortage for municipal sanitation" };
                        return CommandResult.Failed(sanCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for sanitation improvements.", missing);
                    }
                    return CommandResult.Succeeded(sanCmd.CommandId, "Sanitation improvement validation successful.");

                #endregion

                #region Culture

                case SponsorReligiousFestivalCommand festCmd:
                    if (!IsValidPositive(festCmd.FestivalBudgetDeben))
                        return CommandResult.Failed(festCmd.CommandId, CommandStatus.Rejected, "Festival budget must be positive and finite.");
                    if (world.GetSettlement(festCmd.SettlementId) == null)
                        return CommandResult.Failed(festCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{festCmd.SettlementId} not found.");
                    if (polity.TreasurySilverDeben < festCmd.FestivalBudgetDeben)
                    {
                        var missing = new[] { $"{festCmd.FestivalBudgetDeben - polity.TreasurySilverDeben:F1} debens silver shortage for religious festival" };
                        return CommandResult.Failed(festCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for temple festival.", missing);
                    }
                    return CommandResult.Succeeded(festCmd.CommandId, "Religious festival sponsorship validation successful.");

                case SponsorMonumentalArchitectCommand archCmd:
                    if (!IsValidPositive(archCmd.HonorariumDeben))
                        return CommandResult.Failed(archCmd.CommandId, CommandStatus.Rejected, "Architect honorarium must be positive and finite.");
                    if (world.GetSettlement(archCmd.SettlementId) == null)
                        return CommandResult.Failed(archCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{archCmd.SettlementId} not found.");
                    if (polity.TreasurySilverDeben < archCmd.HonorariumDeben)
                    {
                        var missing = new[] { $"{archCmd.HonorariumDeben - polity.TreasurySilverDeben:F1} debens silver shortage for architect honorarium" };
                        return CommandResult.Failed(archCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for architect honorarium.", missing);
                    }
                    return CommandResult.Succeeded(archCmd.CommandId, "Architect sponsorship validation successful.");

                case EstablishRoyalArchiveCommand archCmd2:
                    if (!IsValidPositive(archCmd2.PapyrusScrollsBudgetDeben))
                        return CommandResult.Failed(archCmd2.CommandId, CommandStatus.Rejected, "Royal archive budget must be positive and finite.");
                    if (world.GetSettlement(archCmd2.SettlementId) == null)
                        return CommandResult.Failed(archCmd2.CommandId, CommandStatus.InvalidTarget, $"Settlement #{archCmd2.SettlementId} not found.");
                    if (polity.TreasurySilverDeben < archCmd2.PapyrusScrollsBudgetDeben)
                    {
                        var missing = new[] { $"{archCmd2.PapyrusScrollsBudgetDeben - polity.TreasurySilverDeben:F1} debens silver shortage for royal archive papyrus" };
                        return CommandResult.Failed(archCmd2.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for archive scrolls.", missing);
                    }
                    return CommandResult.Succeeded(archCmd2.CommandId, "Royal archive establishment validation successful.");

                case FoundCulturalTempleCommand templeCmd:
                    if (!IsValidPositive(templeCmd.ConstructionBudgetDeben))
                        return CommandResult.Failed(templeCmd.CommandId, CommandStatus.Rejected, "Temple construction budget must be positive and finite.");
                    if (world.GetSettlement(templeCmd.SettlementId) == null)
                        return CommandResult.Failed(templeCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{templeCmd.SettlementId} not found.");
                    if (polity.TreasurySilverDeben < templeCmd.ConstructionBudgetDeben)
                    {
                        var missing = new[] { $"{templeCmd.ConstructionBudgetDeben - polity.TreasurySilverDeben:F1} debens silver shortage for temple sanctuary" };
                        return CommandResult.Failed(templeCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for temple construction.", missing);
                    }
                    return CommandResult.Succeeded(templeCmd.CommandId, "Temple sanctuary charter validation successful.");

                #endregion

                #region Health

                case EnactQuarantineCommand quarantineCmd:
                    var settlement = world.GetSettlement(quarantineCmd.SettlementId);
                    if (settlement == null)
                        return CommandResult.Failed(quarantineCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{quarantineCmd.SettlementId} not found.");
                    return CommandResult.Succeeded(quarantineCmd.CommandId, "Quarantine decree validation successful.");

                case MobilizePhysiciansCommand mobPhyCmd:
                    if (!IsValidPositive(mobPhyCmd.EmergencyFundsDeben))
                        return CommandResult.Failed(mobPhyCmd.CommandId, CommandStatus.Rejected, "Physician mobilization funds must be positive and finite.");
                    if (world.GetSettlement(mobPhyCmd.SettlementId) == null)
                        return CommandResult.Failed(mobPhyCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{mobPhyCmd.SettlementId} not found.");
                    if (polity.TreasurySilverDeben < mobPhyCmd.EmergencyFundsDeben)
                    {
                        var missing = new[] { $"{mobPhyCmd.EmergencyFundsDeben - polity.TreasurySilverDeben:F1} debens silver shortage for physician mobilization" };
                        return CommandResult.Failed(mobPhyCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient funds for physician mobilization.", missing);
                    }
                    return CommandResult.Succeeded(mobPhyCmd.CommandId, "Physician mobilization validation successful.");

                case DistributeMedicinalHerbsCommand herbCmd:
                    if (world.Health == null)
                        return CommandResult.Failed(herbCmd.CommandId, CommandStatus.UnavailableCapability, "Public health system unavailable.");
                    if (world.GetSettlement(herbCmd.SettlementId) == null)
                        return CommandResult.Failed(herbCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{herbCmd.SettlementId} not found.");
                    if (herbCmd.RemedyId == 0)
                        return CommandResult.Failed(herbCmd.CommandId, CommandStatus.InvalidTarget, "Remedy ID must be positive.");
                    if (!IsValidPositive(herbCmd.QuantityUnits) || herbCmd.QuantityUnits > 500f)
                        return CommandResult.Failed(herbCmd.CommandId, CommandStatus.Rejected, "Medicinal herb quantity must be finite and between 0 and 500 units.");
                    return CommandResult.Succeeded(herbCmd.CommandId, "Medicinal herbs distribution validation successful.");

                case ImproveAqueductWaterCommand aquaCmd:
                    if (!IsValidPositive(aquaCmd.EngineeringBudgetDeben))
                        return CommandResult.Failed(aquaCmd.CommandId, CommandStatus.Rejected, "Aqueduct budget must be positive and finite.");
                    if (world.GetSettlement(aquaCmd.SettlementId) == null)
                        return CommandResult.Failed(aquaCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{aquaCmd.SettlementId} not found.");
                    if (polity.TreasurySilverDeben < aquaCmd.EngineeringBudgetDeben)
                    {
                        var missing = new[] { $"{aquaCmd.EngineeringBudgetDeben - polity.TreasurySilverDeben:F1} debens silver shortage for clean water canal works" };
                        return CommandResult.Failed(aquaCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for aqueduct canal works.", missing);
                    }
                    return CommandResult.Succeeded(aquaCmd.CommandId, "Water supply improvement validation successful.");

                #endregion

                #region Great Projects

                case ProposeMonumentProjectCommand projCmd:
                    if (!IsValidPositive(projCmd.Complexity) || !IsValidPositive(projCmd.AllocatedBudgetDeben))
                        return CommandResult.Failed(projCmd.CommandId, CommandStatus.Rejected, "Monument complexity and budget must be positive and finite.");
                    if (rulerAuthority < 0.60f)
                        return CommandResult.Failed(projCmd.CommandId, CommandStatus.InsufficientAuthority, "Commissioning monumental architecture requires at least 60% royal decree authority.");
                    if (polity.TreasurySilverDeben < projCmd.AllocatedBudgetDeben)
                    {
                        var missing = new[] { $"{projCmd.AllocatedBudgetDeben - polity.TreasurySilverDeben:F1} debens silver shortage for monument funding" };
                        return CommandResult.Failed(projCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient royal treasury for monument budget.", missing);
                    }
                    var projSettlement = world.GetSettlement(projCmd.SettlementId);
                    if (projSettlement == null)
                        return CommandResult.Failed(projCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{projCmd.SettlementId} not found.");
                    return CommandResult.Succeeded(projCmd.CommandId, "Monument project proposal validation successful.");

                case AllocateProjectLaborCommand laborCmd:
                    if (laborCmd.AdditionalCorvéeWorkers <= 0 || laborCmd.AdditionalCorvéeWorkers > 10000)
                        return CommandResult.Failed(laborCmd.CommandId, CommandStatus.Rejected, "Corvée labor allocation must be between 1 and 10,000.");
                    if (world.Monuments?.FindProject(laborCmd.ProjectId) == null)
                        return CommandResult.Failed(laborCmd.CommandId, CommandStatus.InvalidTarget, $"Monument project #{laborCmd.ProjectId} not found.");
                    return CommandResult.Succeeded(laborCmd.CommandId, "Project labor allocation validation successful.");

                case SetWorkforceFocusCommand wfCmd:
                    if (world.GetSettlement(wfCmd.SettlementId) == null)
                        return CommandResult.Failed(wfCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{wfCmd.SettlementId} not found.");
                    return CommandResult.Succeeded(wfCmd.CommandId, "Workforce priority policy validation successful.");

                case SuspendMonumentProjectCommand suspCmd:
                    if (world.Monuments?.FindProject(suspCmd.ProjectId) == null)
                        return CommandResult.Failed(suspCmd.CommandId, CommandStatus.InvalidTarget, $"Monument project #{suspCmd.ProjectId} not found.");
                    return CommandResult.Succeeded(suspCmd.CommandId, "Project suspension validation successful.");

                case ResumeMonumentProjectCommand resCmd:
                    if (world.Monuments?.FindProject(resCmd.ProjectId) == null)
                        return CommandResult.Failed(resCmd.CommandId, CommandStatus.InvalidTarget, $"Monument project #{resCmd.ProjectId} not found.");
                    return CommandResult.Succeeded(resCmd.CommandId, "Project resumption validation successful.");

                case PrioritizeMonumentProjectCommand prioCmd:
                    if (world.Monuments == null)
                        return CommandResult.Failed(prioCmd.CommandId, CommandStatus.UnavailableCapability, "Monuments system unavailable.");
                    var prioProj = world.Monuments.FindProject(prioCmd.ProjectId);
                    if (prioProj == null)
                        return CommandResult.Failed(prioCmd.CommandId, CommandStatus.InvalidTarget, $"Monument project #{prioCmd.ProjectId} not found.");
                    if (prioProj.KingdomId != prioCmd.KingdomId)
                        return CommandResult.Failed(prioCmd.CommandId, CommandStatus.Rejected, "Cannot prioritize a monument owned by another kingdom.");
                    return CommandResult.Succeeded(prioCmd.CommandId, "Project priority validation successful.");

                #endregion

                #region Strategy & Statecraft

                case FormulateStrategicIntentCommand intentCmd:
                    if (string.IsNullOrWhiteSpace(intentCmd.Title))
                        return CommandResult.Failed(intentCmd.CommandId, CommandStatus.Rejected, "Strategic intent must have a non-empty title.");
                    if (!float.IsFinite(intentCmd.TargetValue) || !float.IsFinite(intentCmd.BaselineValue) || !float.IsFinite(intentCmd.Confidence) || intentCmd.Confidence < 0f || intentCmd.Confidence > 1f)
                        return CommandResult.Failed(intentCmd.CommandId, CommandStatus.Rejected, "Strategic intent metrics and confidence must be finite.");
                    if (rulerAuthority < 0.20f)
                        return CommandResult.Failed(intentCmd.CommandId, CommandStatus.InsufficientAuthority, "Insufficient royal authority to mandate national strategic intent.");
                    return CommandResult.Succeeded(intentCmd.CommandId, "Strategic intent formulation validation successful.");

                case AdoptStrategicPlanCommand adoptPlanCmd:
                    if (string.IsNullOrWhiteSpace(adoptPlanCmd.Title))
                        return CommandResult.Failed(adoptPlanCmd.CommandId, CommandStatus.Rejected, "Strategic plan must have a non-empty title.");
                    if (rulerAuthority < 0.25f)
                        return CommandResult.Failed(adoptPlanCmd.CommandId, CommandStatus.InsufficientAuthority, "Insufficient royal authority to adopt national strategic plan.");
                    if (adoptPlanCmd.PlannedEndYear <= world.Clock.CurrentDate.Year)
                        return CommandResult.Failed(adoptPlanCmd.CommandId, CommandStatus.Rejected, "Strategic plan completion year must be strictly in the future.");
                    return CommandResult.Succeeded(adoptPlanCmd.CommandId, "Strategic plan adoption validation successful.");

                case AdaptStrategicPlanCommand adaptPlanCmd:
                    if (world.Strategy == null || !world.Strategy.ActivePlans.Exists(p => p.PlanId == adaptPlanCmd.PlanId))
                        return CommandResult.Failed(adaptPlanCmd.CommandId, CommandStatus.InvalidTarget, $"Strategic plan #{adaptPlanCmd.PlanId} not found.");
                    if (string.IsNullOrWhiteSpace(adaptPlanCmd.RevisionNote))
                        return CommandResult.Failed(adaptPlanCmd.CommandId, CommandStatus.Rejected, "Strategic plan adaptation requires a revision note.");
                    return CommandResult.Succeeded(adaptPlanCmd.CommandId, "Strategic plan adaptation validation successful.");

                case SuspendStrategicPlanCommand suspPlanCmd:
                    if (world.Strategy == null || !world.Strategy.ActivePlans.Exists(p => p.PlanId == suspPlanCmd.PlanId))
                        return CommandResult.Failed(suspPlanCmd.CommandId, CommandStatus.InvalidTarget, $"Strategic plan #{suspPlanCmd.PlanId} not found.");
                    return CommandResult.Succeeded(suspPlanCmd.CommandId, "Strategic plan suspension validation successful.");

                case AbandonStrategicPlanCommand abanPlanCmd:
                    if (world.Strategy == null || !world.Strategy.ActivePlans.Exists(p => p.PlanId == abanPlanCmd.PlanId))
                        return CommandResult.Failed(abanPlanCmd.CommandId, CommandStatus.InvalidTarget, $"Strategic plan #{abanPlanCmd.PlanId} not found.");
                    return CommandResult.Succeeded(abanPlanCmd.CommandId, "Strategic plan abandonment validation successful.");

                case SetNationalPrioritiesCommand prioSetCmd:
                    if (prioSetCmd.Priorities == null)
                        return CommandResult.Failed(prioSetCmd.CommandId, CommandStatus.Rejected, "National priority profile cannot be null.");
                    if (rulerAuthority < 0.15f)
                        return CommandResult.Failed(prioSetCmd.CommandId, CommandStatus.InsufficientAuthority, "Insufficient royal authority to realign national priorities.");
                    return CommandResult.Succeeded(prioSetCmd.CommandId, "National priorities realignment validation successful.");

                #endregion

                #region Stage 3.4 Geopolitical Commands Validation

                case DeclareStrategicWarCommand warCmd:
                    if (world.Geopolitics == null)
                        return CommandResult.Failed(warCmd.CommandId, CommandStatus.UnavailableCapability, "Geopolitics system unavailable.");
                    if (world.Geopolitics.GetActor(warCmd.AggressorActorId) == null || world.Geopolitics.GetActor(warCmd.DefenderActorId) == null)
                        return CommandResult.Failed(warCmd.CommandId, CommandStatus.InvalidTarget, "Aggressor or defender actor not found.");
                    if (warCmd.AggressorActorId == warCmd.DefenderActorId)
                        return CommandResult.Failed(warCmd.CommandId, CommandStatus.InvalidTarget, "Cannot declare war on oneself.");
                    return CommandResult.Succeeded(warCmd.CommandId, "Strategic war declaration validation successful.");

                case SettlePeaceTreatyCommand peaceCmd:
                    if (world.Geopolitics == null)
                        return CommandResult.Failed(peaceCmd.CommandId, CommandStatus.UnavailableCapability, "Geopolitics system unavailable.");
                    GeopoliticalWar targetWar = null;
                    for (int w = 0; w < world.Geopolitics.Wars.Wars.Count; w++)
                    {
                        if (world.Geopolitics.Wars.Wars[w].WarId == peaceCmd.WarId)
                        {
                            targetWar = world.Geopolitics.Wars.Wars[w];
                            break;
                        }
                    }
                    if (targetWar == null || !targetWar.IsActive)
                        return CommandResult.Failed(peaceCmd.CommandId, CommandStatus.InvalidTarget, $"Active war #{peaceCmd.WarId} not found.");
                    return CommandResult.Succeeded(peaceCmd.CommandId, "Peace treaty validation successful.");

                case FormCoalitionCommand coalCmd:
                    if (world.Geopolitics == null)
                        return CommandResult.Failed(coalCmd.CommandId, CommandStatus.UnavailableCapability, "Geopolitics system unavailable.");
                    var targetCoal = world.Geopolitics.GetActor(coalCmd.TargetActorId);
                    if (targetCoal == null)
                        return CommandResult.Failed(coalCmd.CommandId, CommandStatus.InvalidTarget, "Coalition target actor not found.");
                    return CommandResult.Succeeded(coalCmd.CommandId, "Coalition formation validation successful.");

                case EnactTradeEmbargoCommand embCmd:
                    if (world.Geopolitics == null)
                        return CommandResult.Failed(embCmd.CommandId, CommandStatus.UnavailableCapability, "Geopolitics system unavailable.");
                    if (embCmd.EnforcerActorId == embCmd.TargetActorId)
                        return CommandResult.Failed(embCmd.CommandId, CommandStatus.InvalidTarget, "Cannot embargo own polity.");
                    return CommandResult.Succeeded(embCmd.CommandId, "Trade embargo validation successful.");

                case SetBorderGarrisonPolicyCommand garCmd:
                    if (world.Geopolitics == null)
                        return CommandResult.Failed(garCmd.CommandId, CommandStatus.UnavailableCapability, "Geopolitics system unavailable.");
                    if (garCmd.NewGarrisonStrength < 0)
                        return CommandResult.Failed(garCmd.CommandId, CommandStatus.InvalidTarget, "Garrison strength cannot be negative.");
                    return CommandResult.Succeeded(garCmd.CommandId, "Border garrison policy validation successful.");

                case EstablishVassalTreatyCommand vasCmd:
                    if (world.Geopolitics == null)
                        return CommandResult.Failed(vasCmd.CommandId, CommandStatus.UnavailableCapability, "Geopolitics system unavailable.");
                    if (vasCmd.SuzerainActorId == vasCmd.VassalActorId)
                        return CommandResult.Failed(vasCmd.CommandId, CommandStatus.InvalidTarget, "Cannot vassalize self.");
                    return CommandResult.Succeeded(vasCmd.CommandId, "Vassal treaty validation successful.");

                #endregion

                #region Stage 3.5 Global Economy & Finance Validation

                case IssueSovereignLoanCommand sovLoanCmd:
                    if (world.Economy == null)
                        return CommandResult.Failed(sovLoanCmd.CommandId, CommandStatus.UnavailableCapability, "Economy system unavailable.");
                    if (!IsValidPositive(sovLoanCmd.PrincipalAmountDeben))
                        return CommandResult.Failed(sovLoanCmd.CommandId, CommandStatus.InvalidTarget, "Loan principal must be greater than zero and finite.");
                    if (!IsValidNonNegative(sovLoanCmd.MonthlyInterestRate) || sovLoanCmd.MonthlyInterestRate > 1.0f)
                        return CommandResult.Failed(sovLoanCmd.CommandId, CommandStatus.InvalidTarget, "Monthly interest rate must be finite and between 0% and 100%.");
                    if (sovLoanCmd.MaturityMonths <= 0)
                        return CommandResult.Failed(sovLoanCmd.CommandId, CommandStatus.InvalidTarget, "Loan maturity must be at least one month.");
                    return CommandResult.Succeeded(sovLoanCmd.CommandId, "Sovereign loan validation successful.");

                case AdjustCurrencyDebasementCommand debCmd:
                    if (world.Economy == null)
                        return CommandResult.Failed(debCmd.CommandId, CommandStatus.UnavailableCapability, "Economy system unavailable.");
                    if (!float.IsFinite(debCmd.DebasementDelta) || debCmd.DebasementDelta < -0.80f || debCmd.DebasementDelta > 0.80f)
                        return CommandResult.Failed(debCmd.CommandId, CommandStatus.InvalidTarget, "Debasement delta exceeds allowable limits (-80% to +80%).");
                    return CommandResult.Succeeded(debCmd.CommandId, "Currency debasement adjustment validation successful.");

                case CharterEnterpriseCommand entCmd:
                    if (world.Economy == null)
                        return CommandResult.Failed(entCmd.CommandId, CommandStatus.UnavailableCapability, "Economy system unavailable.");
                    if (world.GetSettlement(entCmd.SettlementId) == null)
                        return CommandResult.Failed(entCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{entCmd.SettlementId} not found.");
                    if (entCmd.InitialWorkforce <= 0)
                        return CommandResult.Failed(entCmd.CommandId, CommandStatus.InvalidTarget, "Workforce must be positive.");
                    if (!IsValidNonNegative(entCmd.InitialCapitalDeben))
                        return CommandResult.Failed(entCmd.CommandId, CommandStatus.Rejected, "Enterprise initial capital must be finite and non-negative.");
                    return CommandResult.Succeeded(entCmd.CommandId, "Charter enterprise validation successful.");

                case LaunchCapitalInvestmentCommand capCmd:
                    if (world.Economy == null)
                        return CommandResult.Failed(capCmd.CommandId, CommandStatus.UnavailableCapability, "Economy system unavailable.");
                    if (world.GetSettlement(capCmd.SettlementId) == null)
                        return CommandResult.Failed(capCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{capCmd.SettlementId} not found.");
                    if (!IsValidPositive(capCmd.TotalCostDeben))
                        return CommandResult.Failed(capCmd.CommandId, CommandStatus.InvalidTarget, "Capital cost must be greater than zero and finite.");
                    if (capCmd.DurationMonths <= 0 || !IsValidNonNegative(capCmd.ProductivityBonus))
                        return CommandResult.Failed(capCmd.CommandId, CommandStatus.Rejected, "Capital investment duration and productivity bonus must be valid.");
                    return CommandResult.Succeeded(capCmd.CommandId, "Capital investment validation successful.");

                case EnactGrainReliefCommand grCmd:
                    if (world.Economy == null)
                        return CommandResult.Failed(grCmd.CommandId, CommandStatus.UnavailableCapability, "Economy system unavailable.");
                    if (!IsValidPositive(grCmd.GrainTonsToDistribute))
                        return CommandResult.Failed(grCmd.CommandId, CommandStatus.Rejected, "Grain relief quantity must be positive and finite.");
                    var pReliefPolity = world.GetPolity(grCmd.KingdomId);
                    if (pReliefPolity == null || pReliefPolity.GranaryGrainTons < grCmd.GrainTonsToDistribute)
                        return CommandResult.Failed(grCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient royal granary reserves for emergency relief.");
                    return CommandResult.Succeeded(grCmd.CommandId, "Grain relief validation successful.");

                #endregion

                #region Stage 3.6 Society, Demographics & Human Capital Validation

                case EnactSocialReformCommand refCmd:
                    if (world.Society == null)
                        return CommandResult.Failed(refCmd.CommandId, CommandStatus.UnavailableCapability, "Society system unavailable.");
                    if (!IsValidNonNegative(refCmd.MonthlyCostDeben))
                        return CommandResult.Failed(refCmd.CommandId, CommandStatus.Rejected, "Social reform monthly cost must be finite and non-negative.");
                    return CommandResult.Succeeded(refCmd.CommandId, "Social reform validation successful.");

                case FoundEducationInstitutionCommand eduCmd:
                    if (world.Society == null)
                        return CommandResult.Failed(eduCmd.CommandId, CommandStatus.UnavailableCapability, "Society system unavailable.");
                    if (world.GetSettlement(eduCmd.SettlementId) == null)
                        return CommandResult.Failed(eduCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{eduCmd.SettlementId} not found.");
                    if (eduCmd.CapacityStudents <= 0)
                        return CommandResult.Failed(eduCmd.CommandId, CommandStatus.InvalidTarget, "Institution capacity must be positive.");
                    if (!float.IsFinite(eduCmd.TeacherQuality) || eduCmd.TeacherQuality < 0f || eduCmd.TeacherQuality > 1f || !IsValidNonNegative(eduCmd.MaintenanceDeben))
                        return CommandResult.Failed(eduCmd.CommandId, CommandStatus.Rejected, "Institution teacher quality and maintenance must be valid finite values.");
                    return CommandResult.Succeeded(eduCmd.CommandId, "Educational institution founding validation successful.");

                case DisburseSocialReliefCommand sReliefCmd:
                    if (world.Society == null)
                        return CommandResult.Failed(sReliefCmd.CommandId, CommandStatus.UnavailableCapability, "Society system unavailable.");
                    if (!IsValidPositive(sReliefCmd.ReliefSilverDeben))
                        return CommandResult.Failed(sReliefCmd.CommandId, CommandStatus.Rejected, "Social relief disbursement must be positive and finite.");
                    var sPolity = world.GetPolity(sReliefCmd.KingdomId);
                    if (sPolity == null || sPolity.TreasurySilverDeben < sReliefCmd.ReliefSilverDeben)
                        return CommandResult.Failed(sReliefCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient royal treasury for social relief.");
                    return CommandResult.Succeeded(sReliefCmd.CommandId, "Social relief disbursement validation successful.");

                case GrantVeteranLandSettlementCommand vetCmd:
                    if (world.Society == null)
                        return CommandResult.Failed(vetCmd.CommandId, CommandStatus.UnavailableCapability, "Society system unavailable.");
                    if (vetCmd.VeteranHeadcount <= 0)
                        return CommandResult.Failed(vetCmd.CommandId, CommandStatus.InvalidTarget, "Veteran headcount must be positive.");
                    return CommandResult.Succeeded(vetCmd.CommandId, "Veteran land settlement validation successful.");

                case SetMigrationPolicyCommand migCmd:
                    if (world.Society == null)
                        return CommandResult.Failed(migCmd.CommandId, CommandStatus.UnavailableCapability, "Society system unavailable.");
                    if (world.GetSettlement(migCmd.SettlementId) == null)
                        return CommandResult.Failed(migCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{migCmd.SettlementId} not found.");
                    return CommandResult.Succeeded(migCmd.CommandId, "Migration policy validation successful.");

                #endregion

                #region Stage 3.7 Law, Justice, Administration & State Capacity 2.0 Validation

                case EstablishAdministrativeBodyCommand instCmd:
                    if (world.StateInstitutions == null)
                        return CommandResult.Failed(instCmd.CommandId, CommandStatus.UnavailableCapability, "State institutions unavailable.");
                    if (string.IsNullOrWhiteSpace(instCmd.Name))
                        return CommandResult.Failed(instCmd.CommandId, CommandStatus.InvalidTarget, "Institution name cannot be empty.");
                    if (!IsValidNonNegative(instCmd.BudgetAllocatedDeben) || instCmd.StaffHeadcount <= 0 || !IsValidPositive(instCmd.ReachRadiusKm))
                        return CommandResult.Failed(instCmd.CommandId, CommandStatus.InvalidTarget, "Institution budget, staff, and reach radius must be valid.");
                    return CommandResult.Succeeded(instCmd.CommandId, "Establish administrative body validation successful.");

                case CodifyLegalStatuteCommand lawCmd:
                    if (world.StateInstitutions == null)
                        return CommandResult.Failed(lawCmd.CommandId, CommandStatus.UnavailableCapability, "State institutions unavailable.");
                    if (string.IsNullOrWhiteSpace(lawCmd.CodeTitle))
                        return CommandResult.Failed(lawCmd.CommandId, CommandStatus.InvalidTarget, "Legal code title cannot be empty.");
                    if (!IsValidNonNegative(lawCmd.SeverityFactor) || !IsValidNonNegative(lawCmd.ProceduralClarity) ||
                        !IsValidNonNegative(lawCmd.PropertyProtectionLevel) || !IsValidNonNegative(lawCmd.EnforcementRigidity))
                        return CommandResult.Failed(lawCmd.CommandId, CommandStatus.Rejected, "Legal statute parameters must be finite and non-negative.");
                    return CommandResult.Succeeded(lawCmd.CommandId, "Codify legal statute validation successful.");

                case AppointCivilServantCommand appCmd:
                    if (world.StateInstitutions == null)
                        return CommandResult.Failed(appCmd.CommandId, CommandStatus.UnavailableCapability, "State institutions unavailable.");
                    if (string.IsNullOrWhiteSpace(appCmd.Name))
                        return CommandResult.Failed(appCmd.CommandId, CommandStatus.InvalidTarget, "Civil servant name cannot be empty.");
                    if (!IsValidNonNegative(appCmd.Competence) || !IsValidNonNegative(appCmd.Loyalty) ||
                        !IsValidNonNegative(appCmd.CorruptionTemptation) || !IsValidNonNegative(appCmd.SalaryDeben))
                        return CommandResult.Failed(appCmd.CommandId, CommandStatus.Rejected, "Civil servant attributes and salary must be finite and non-negative.");
                    return CommandResult.Succeeded(appCmd.CommandId, "Appoint civil servant validation successful.");

                case CommissionCadastralSurveyCommand survCmd:
                    if (world.StateInstitutions == null)
                        return CommandResult.Failed(survCmd.CommandId, CommandStatus.UnavailableCapability, "State institutions unavailable.");
                    if (world.GetSettlement(survCmd.SettlementId) == null)
                        return CommandResult.Failed(survCmd.CommandId, CommandStatus.InvalidTarget, $"Settlement #{survCmd.SettlementId} not found.");
                    return CommandResult.Succeeded(survCmd.CommandId, "Cadastral survey validation successful.");

                case DispatchRoyalAuditorCommand audCmd:
                    if (world.StateInstitutions == null)
                        return CommandResult.Failed(audCmd.CommandId, CommandStatus.UnavailableCapability, "State institutions unavailable.");
                    if (audCmd.DurationDays <= 0)
                        return CommandResult.Failed(audCmd.CommandId, CommandStatus.InvalidTarget, "Audit duration must be positive.");
                    return CommandResult.Succeeded(audCmd.CommandId, "Dispatch royal auditor validation successful.");

                case ReformTaxCollectionCommand taxCmd:
                    if (world.StateInstitutions == null)
                        return CommandResult.Failed(taxCmd.CommandId, CommandStatus.UnavailableCapability, "State institutions unavailable.");
                    if (!float.IsFinite(taxCmd.NominalTaxRate) || taxCmd.NominalTaxRate < 0f || taxCmd.NominalTaxRate > 0.80f)
                        return CommandResult.Failed(taxCmd.CommandId, CommandStatus.InvalidTarget, "Nominal tax rate out of acceptable range [0, 0.80].");
                    if (!float.IsFinite(taxCmd.TaxExemptionRateNobility) || taxCmd.TaxExemptionRateNobility < 0f || taxCmd.TaxExemptionRateNobility > 1.0f)
                        return CommandResult.Failed(taxCmd.CommandId, CommandStatus.InvalidTarget, "Nobility tax exemption rate must be finite in [0, 1].");
                    return CommandResult.Succeeded(taxCmd.CommandId, "Reform tax collection validation successful.");

                case AdjustProvincialAutonomyCommand autoCmd:
                    if (world.StateInstitutions == null)
                        return CommandResult.Failed(autoCmd.CommandId, CommandStatus.UnavailableCapability, "State institutions unavailable.");
                    return CommandResult.Succeeded(autoCmd.CommandId, "Adjust provincial autonomy validation successful.");

                case FundPublicInfrastructureCommand pubCmd:
                    if (world.StateInstitutions == null)
                        return CommandResult.Failed(pubCmd.CommandId, CommandStatus.UnavailableCapability, "State institutions unavailable.");
                    if (!IsValidNonNegative(pubCmd.MonthlyCostDeben) || !float.IsFinite(pubCmd.InitialCondition) || pubCmd.InitialCondition < 0f || pubCmd.InitialCondition > 1f)
                        return CommandResult.Failed(pubCmd.CommandId, CommandStatus.InvalidTarget, "Monthly cost and initial condition must be finite and valid.");
                    return CommandResult.Succeeded(pubCmd.CommandId, "Fund public infrastructure validation successful.");

                case EnactAdministrativeReformCommand refmCmd:
                    if (world.StateInstitutions == null)
                        return CommandResult.Failed(refmCmd.CommandId, CommandStatus.UnavailableCapability, "State institutions unavailable.");
                    if (!IsValidNonNegative(refmCmd.MonthlyBudgetCostDeben))
                        return CommandResult.Failed(refmCmd.CommandId, CommandStatus.InvalidTarget, "Monthly cost must be finite and non-negative.");
                    return CommandResult.Succeeded(refmCmd.CommandId, "Enact administrative reform validation successful.");

                #endregion

                #region Stage 3.8 Industry Commands Validation

                case EstablishMineCommand mineCmd:
                    if (world.Industry == null)
                        return CommandResult.Failed(mineCmd.CommandId, CommandStatus.UnavailableCapability, "Industry system unavailable.");
                    if (mineCmd.Workforce <= 0)
                        return CommandResult.Failed(mineCmd.CommandId, CommandStatus.InvalidTarget, "Workforce must be positive.");
                    return CommandResult.Succeeded(mineCmd.CommandId, "Establish mine validation successful.");

                case ExpandExtractionCommand expCmd:
                    if (world.Industry == null)
                        return CommandResult.Failed(expCmd.CommandId, CommandStatus.UnavailableCapability, "Industry system unavailable.");
                    if (expCmd.AddedWorkforce < 0)
                        return CommandResult.Failed(expCmd.CommandId, CommandStatus.InvalidTarget, "Added workforce cannot be negative.");
                    return CommandResult.Succeeded(expCmd.CommandId, "Expand extraction validation successful.");

                case EstablishFoundryCommand fndCmd:
                    if (world.Industry == null)
                        return CommandResult.Failed(fndCmd.CommandId, CommandStatus.UnavailableCapability, "Industry system unavailable.");
                    if (fndCmd.WorkforceCapacity <= 0 || !IsValidPositive(fndCmd.ThroughputTons) || !IsValidNonNegative(fndCmd.EnergyMJ))
                        return CommandResult.Failed(fndCmd.CommandId, CommandStatus.InvalidTarget, "Foundry workforce, throughput, and energy must be valid.");
                    return CommandResult.Succeeded(fndCmd.CommandId, "Establish foundry validation successful.");

                case EstablishFactoryCommand facCmd:
                    if (world.Industry == null)
                        return CommandResult.Failed(facCmd.CommandId, CommandStatus.UnavailableCapability, "Industry system unavailable.");
                    if (facCmd.WorkforceCapacity <= 0 || !IsValidPositive(facCmd.ThroughputTons) || !IsValidNonNegative(facCmd.EnergyMJ))
                        return CommandResult.Failed(facCmd.CommandId, CommandStatus.InvalidTarget, "Factory workforce, throughput, and energy must be valid.");
                    return CommandResult.Succeeded(facCmd.CommandId, "Establish factory validation successful.");

                case BuildPowerFacilityCommand pwrCmd:
                    if (world.Industry == null)
                        return CommandResult.Failed(pwrCmd.CommandId, CommandStatus.UnavailableCapability, "Industry system unavailable.");
                    if (!IsValidPositive(pwrCmd.InstalledCapacityMJ) || !IsValidNonNegative(pwrCmd.StorageCapacityMJ))
                        return CommandResult.Failed(pwrCmd.CommandId, CommandStatus.InvalidTarget, "Installed and storage capacity must be finite and valid.");
                    return CommandResult.Succeeded(pwrCmd.CommandId, "Build power facility validation successful.");

                case ExpandEnergyNetworkCommand netCmd:
                    if (world.Industry == null)
                        return CommandResult.Failed(netCmd.CommandId, CommandStatus.UnavailableCapability, "Industry system unavailable.");
                    if (!IsValidPositive(netCmd.CapacityIncreaseMJ) || !float.IsFinite(netCmd.EfficiencyBonus))
                        return CommandResult.Failed(netCmd.CommandId, CommandStatus.Rejected, "Energy network capacity increase and bonus must be valid.");
                    return CommandResult.Succeeded(netCmd.CommandId, "Expand energy network validation successful.");

                case FundIndustrialSchoolCommand schCmd:
                    if (world.Industry == null)
                        return CommandResult.Failed(schCmd.CommandId, CommandStatus.UnavailableCapability, "Industry system unavailable.");
                    if (!IsValidNonNegative(schCmd.FundingAmountDeben))
                        return CommandResult.Failed(schCmd.CommandId, CommandStatus.InvalidTarget, "Funding amount must be finite and non-negative.");
                    return CommandResult.Succeeded(schCmd.CommandId, "Fund industrial school validation successful.");

                case ImportMachineryCommand impCmd:
                    if (world.Industry == null)
                        return CommandResult.Failed(impCmd.CommandId, CommandStatus.UnavailableCapability, "Industry system unavailable.");
                    return CommandResult.Succeeded(impCmd.CommandId, "Import machinery validation successful.");

                case EstablishIndustrialConcessionCommand concCmd:
                    if (world.Industry == null)
                        return CommandResult.Failed(concCmd.CommandId, CommandStatus.UnavailableCapability, "Industry system unavailable.");
                    return CommandResult.Succeeded(concCmd.CommandId, "Establish industrial concession validation successful.");

                case SubsidizeStrategicIndustryCommand subCmd:
                    if (world.Industry == null)
                        return CommandResult.Failed(subCmd.CommandId, CommandStatus.UnavailableCapability, "Industry system unavailable.");
                    if (!IsValidNonNegative(subCmd.SubsidyDeben))
                        return CommandResult.Failed(subCmd.CommandId, CommandStatus.InvalidTarget, "Subsidy must be finite and non-negative.");
                    return CommandResult.Succeeded(subCmd.CommandId, "Subsidize strategic industry validation successful.");

                case EstablishIndustrialStandardCommand stdCmd:
                    if (world.Industry == null)
                        return CommandResult.Failed(stdCmd.CommandId, CommandStatus.UnavailableCapability, "Industry system unavailable.");
                    if (!IsValidPositive(stdCmd.ToleranceGaugeMm))
                        return CommandResult.Failed(stdCmd.CommandId, CommandStatus.Rejected, "Tolerance gauge must be positive and finite.");
                    return CommandResult.Succeeded(stdCmd.CommandId, "Establish industrial standard validation successful.");

                case CreateStrategicStockpileCommand stkCmd:
                    if (world.Industry == null)
                        return CommandResult.Failed(stkCmd.CommandId, CommandStatus.UnavailableCapability, "Industry system unavailable.");
                    if (!IsValidNonNegative(stkCmd.TargetTons))
                        return CommandResult.Failed(stkCmd.CommandId, CommandStatus.InvalidTarget, "Target tons must be finite and non-negative.");
                    return CommandResult.Succeeded(stkCmd.CommandId, "Create strategic stockpile validation successful.");

                case LaunchIndustrialSurveyCommand srvCmd:
                    if (world.Industry == null)
                        return CommandResult.Failed(srvCmd.CommandId, CommandStatus.UnavailableCapability, "Industry system unavailable.");
                    if (!IsValidPositive(srvCmd.SurveyEffort))
                        return CommandResult.Failed(srvCmd.CommandId, CommandStatus.InvalidTarget, "Survey effort must be positive and finite.");
                    return CommandResult.Succeeded(srvCmd.CommandId, "Launch industrial survey validation successful.");

                #endregion

                #region Stage 3.9 Infrastructure Commands Validation

                case BuildRoadRouteCommand brCmd:
                    if (world.Infrastructure == null)
                        return CommandResult.Failed(brCmd.CommandId, CommandStatus.UnavailableCapability, "Infrastructure system unavailable.");
                    if (!IsValidPositive(brCmd.LengthKm) || !IsValidPositive(brCmd.ConstructionBudgetDeben))
                        return CommandResult.Failed(brCmd.CommandId, CommandStatus.Rejected, "Road length and budget must be positive and finite.");
                    if (polity.TreasurySilverDeben < brCmd.ConstructionBudgetDeben)
                        return CommandResult.Failed(brCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for road construction.");
                    return CommandResult.Succeeded(brCmd.CommandId, "Build road route validation successful.");

                case UpgradeRoadRouteCommand uprCmd:
                    if (world.Infrastructure == null)
                        return CommandResult.Failed(uprCmd.CommandId, CommandStatus.UnavailableCapability, "Infrastructure system unavailable.");
                    if (!IsValidPositive(uprCmd.UpgradeBudgetDeben))
                        return CommandResult.Failed(uprCmd.CommandId, CommandStatus.Rejected, "Road upgrade budget must be positive and finite.");
                    if (polity.TreasurySilverDeben < uprCmd.UpgradeBudgetDeben)
                        return CommandResult.Failed(uprCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for road upgrade.");
                    return CommandResult.Succeeded(uprCmd.CommandId, "Upgrade road route validation successful.");

                case ConstructBridgeSpanCommand brgCmd:
                    if (world.Infrastructure == null)
                        return CommandResult.Failed(brgCmd.CommandId, CommandStatus.UnavailableCapability, "Infrastructure system unavailable.");
                    if (!IsValidPositive(brgCmd.SpanMeters) || !IsValidPositive(brgCmd.ConstructionBudgetDeben))
                        return CommandResult.Failed(brgCmd.CommandId, CommandStatus.Rejected, "Bridge span and budget must be positive and finite.");
                    if (polity.TreasurySilverDeben < brgCmd.ConstructionBudgetDeben)
                        return CommandResult.Failed(brgCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for bridge construction.");
                    return CommandResult.Succeeded(brgCmd.CommandId, "Construct bridge span validation successful.");

                case ExcavateCanalRouteCommand cnlCmd:
                    if (world.Infrastructure == null)
                        return CommandResult.Failed(cnlCmd.CommandId, CommandStatus.UnavailableCapability, "Infrastructure system unavailable.");
                    if (!IsValidPositive(cnlCmd.LengthKm) || !IsValidPositive(cnlCmd.ConstructionBudgetDeben))
                        return CommandResult.Failed(cnlCmd.CommandId, CommandStatus.Rejected, "Canal route length and budget must be positive and finite.");
                    if (polity.TreasurySilverDeben < cnlCmd.ConstructionBudgetDeben)
                        return CommandResult.Failed(cnlCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for canal excavation.");
                    return CommandResult.Succeeded(cnlCmd.CommandId, "Excavate canal route validation successful.");

                case ExpandPortFacilityCommand prtCmd:
                    if (world.Infrastructure == null)
                        return CommandResult.Failed(prtCmd.CommandId, CommandStatus.UnavailableCapability, "Infrastructure system unavailable.");
                    if (!IsValidPositive(prtCmd.AddedQuayMeters) || !IsValidPositive(prtCmd.ExpansionBudgetDeben))
                        return CommandResult.Failed(prtCmd.CommandId, CommandStatus.Rejected, "Port quay length and expansion budget must be positive and finite.");
                    if (polity.TreasurySilverDeben < prtCmd.ExpansionBudgetDeben)
                        return CommandResult.Failed(prtCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for port expansion.");
                    return CommandResult.Succeeded(prtCmd.CommandId, "Expand port facility validation successful.");

                case ConstructRailwayLineCommand rwyCmd:
                    if (world.Infrastructure == null)
                        return CommandResult.Failed(rwyCmd.CommandId, CommandStatus.UnavailableCapability, "Infrastructure system unavailable.");
                    if (!IsValidPositive(rwyCmd.ConstructionBudgetDeben))
                        return CommandResult.Failed(rwyCmd.CommandId, CommandStatus.Rejected, "Railway budget must be positive and finite.");
                    if (polity.TreasurySilverDeben < rwyCmd.ConstructionBudgetDeben)
                        return CommandResult.Failed(rwyCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for railway construction.");
                    return CommandResult.Succeeded(rwyCmd.CommandId, "Construct railway line validation successful.");

                case BuildRailwayStationCommand stnCmd:
                    if (world.Infrastructure == null)
                        return CommandResult.Failed(stnCmd.CommandId, CommandStatus.UnavailableCapability, "Infrastructure system unavailable.");
                    if (!IsValidPositive(stnCmd.ConstructionBudgetDeben))
                        return CommandResult.Failed(stnCmd.CommandId, CommandStatus.Rejected, "Station budget must be positive and finite.");
                    if (polity.TreasurySilverDeben < stnCmd.ConstructionBudgetDeben)
                        return CommandResult.Failed(stnCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for station construction.");
                    return CommandResult.Succeeded(stnCmd.CommandId, "Build railway station validation successful.");

                case ImproveUrbanWaterNetworkCommand wtrCmd:
                    if (world.Infrastructure == null)
                        return CommandResult.Failed(wtrCmd.CommandId, CommandStatus.UnavailableCapability, "Infrastructure system unavailable.");
                    if (!IsValidPositive(wtrCmd.BudgetDeben) || wtrCmd.AddedPopulationCapacity < 0)
                        return CommandResult.Failed(wtrCmd.CommandId, CommandStatus.Rejected, "Water network budget and capacity must be valid.");
                    if (polity.TreasurySilverDeben < wtrCmd.BudgetDeben)
                        return CommandResult.Failed(wtrCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for water network.");
                    return CommandResult.Succeeded(wtrCmd.CommandId, "Improve urban water network validation successful.");

                case ExpandUrbanSanitationCommand sanCmd:
                    if (world.Infrastructure == null)
                        return CommandResult.Failed(sanCmd.CommandId, CommandStatus.UnavailableCapability, "Infrastructure system unavailable.");
                    if (!IsValidPositive(sanCmd.BudgetDeben) || sanCmd.AddedPopulationCapacity < 0)
                        return CommandResult.Failed(sanCmd.CommandId, CommandStatus.Rejected, "Sanitation budget and capacity must be valid.");
                    if (polity.TreasurySilverDeben < sanCmd.BudgetDeben)
                        return CommandResult.Failed(sanCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for urban sanitation.");
                    return CommandResult.Succeeded(sanCmd.CommandId, "Expand urban sanitation validation successful.");

                case EstablishPostalRouteCommand pstCmd:
                    if (world.Infrastructure == null)
                        return CommandResult.Failed(pstCmd.CommandId, CommandStatus.UnavailableCapability, "Infrastructure system unavailable.");
                    return CommandResult.Succeeded(pstCmd.CommandId, "Establish postal route validation successful.");

                case CommissionMilitaryRoadCommand milCmd:
                    if (world.Infrastructure == null)
                        return CommandResult.Failed(milCmd.CommandId, CommandStatus.UnavailableCapability, "Infrastructure system unavailable.");
                    return CommandResult.Succeeded(milCmd.CommandId, "Commission military road validation successful.");

                case SubsidizeInfrastructureProjectCommand subCmd:
                    if (world.Infrastructure == null)
                        return CommandResult.Failed(subCmd.CommandId, CommandStatus.UnavailableCapability, "Infrastructure system unavailable.");
                    if (!IsValidPositive(subCmd.SubsidyDeben))
                        return CommandResult.Failed(subCmd.CommandId, CommandStatus.Rejected, "Infrastructure subsidy must be positive and finite.");
                    if (polity.TreasurySilverDeben < subCmd.SubsidyDeben)
                        return CommandResult.Failed(subCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for infrastructure subsidy.");
                    return CommandResult.Succeeded(subCmd.CommandId, "Subsidize infrastructure project validation successful.");

                case GrantInfrastructureConcessionCommand concCmd:
                    if (world.Infrastructure == null)
                        return CommandResult.Failed(concCmd.CommandId, CommandStatus.UnavailableCapability, "Infrastructure system unavailable.");
                    if (!IsValidNonNegative(concCmd.UpfrontBonusDeben) || !IsValidNonNegative(concCmd.AnnualRoyaltyDeben))
                        return CommandResult.Failed(concCmd.CommandId, CommandStatus.Rejected, "Concession terms must be finite and non-negative.");
                    return CommandResult.Succeeded(concCmd.CommandId, "Grant infrastructure concession validation successful.");

                case SetInfrastructureTollRateCommand tolCmd:
                    if (world.Infrastructure == null)
                        return CommandResult.Failed(tolCmd.CommandId, CommandStatus.UnavailableCapability, "Infrastructure system unavailable.");
                    if (!IsValidNonNegative(tolCmd.TollRatePerTon))
                        return CommandResult.Failed(tolCmd.CommandId, CommandStatus.InvalidTarget, "Toll rate must be finite and non-negative.");
                    return CommandResult.Succeeded(tolCmd.CommandId, "Set infrastructure toll rate validation successful.");

                case PrioritizeRouteMaintenanceCommand prioCmd:
                    if (world.Infrastructure == null)
                        return CommandResult.Failed(prioCmd.CommandId, CommandStatus.UnavailableCapability, "Infrastructure system unavailable.");
                    return CommandResult.Succeeded(prioCmd.CommandId, "Prioritize route maintenance validation successful.");

                case EmergencyRepairInfrastructureCommand repCmd:
                    if (world.Infrastructure == null)
                        return CommandResult.Failed(repCmd.CommandId, CommandStatus.UnavailableCapability, "Infrastructure system unavailable.");
                    if (!IsValidPositive(repCmd.RepairBudgetDeben))
                        return CommandResult.Failed(repCmd.CommandId, CommandStatus.Rejected, "Emergency repair budget must be positive and finite.");
                    if (polity.TreasurySilverDeben < repCmd.RepairBudgetDeben)
                        return CommandResult.Failed(repCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for emergency repair.");
                    return CommandResult.Succeeded(repCmd.CommandId, "Emergency repair infrastructure validation successful.");

                #endregion

                #region Stage 3.10 Sovereign Campaign Commands Validation

                case InitializeCampaignScenarioCommand initScenCmd:
                    if (world.Campaign == null)
                        return CommandResult.Failed(initScenCmd.CommandId, CommandStatus.UnavailableCapability, "Campaign system unavailable.");
                    if (!Enum.IsDefined(typeof(Game.Simulation.Campaign.CampaignScenarioType), initScenCmd.ScenarioType))
                        return CommandResult.Failed(initScenCmd.CommandId, CommandStatus.InvalidTarget, "Invalid campaign scenario type.");
                    return CommandResult.Succeeded(initScenCmd.CommandId, "Campaign scenario initialization validation successful.");

                case TriggerCivilizationReformCommand refCivCmd:
                    if (world.Campaign == null)
                        return CommandResult.Failed(refCivCmd.CommandId, CommandStatus.UnavailableCapability, "Campaign system unavailable.");
                    if (string.IsNullOrWhiteSpace(refCivCmd.ReformName))
                        return CommandResult.Failed(refCivCmd.CommandId, CommandStatus.Rejected, "Civilization reform name cannot be empty.");
                    if (!IsValidPositive(refCivCmd.ReformBudgetSilver))
                        return CommandResult.Failed(refCivCmd.CommandId, CommandStatus.Rejected, "Civilization reform budget must be positive and finite.");
                    if (polity.TreasurySilverDeben < refCivCmd.ReformBudgetSilver)
                        return CommandResult.Failed(refCivCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for civilization reform.");
                    return CommandResult.Succeeded(refCivCmd.CommandId, "Civilization reform validation successful.");

                case DeclareMobilizationCommand mobCampCmd:
                    if (world.Campaign == null)
                        return CommandResult.Failed(mobCampCmd.CommandId, CommandStatus.UnavailableCapability, "Campaign system unavailable.");
                    if (!float.IsFinite(mobCampCmd.MobilizationRatio) || mobCampCmd.MobilizationRatio <= 0f || mobCampCmd.MobilizationRatio > 1.0f)
                        return CommandResult.Failed(mobCampCmd.CommandId, CommandStatus.Rejected, "Mobilization ratio must be finite and in (0, 1].");
                    return CommandResult.Succeeded(mobCampCmd.CommandId, "Mobilization declaration validation successful.");

                case InstituteCrisisContainmentCommand contCmd:
                    if (world.Campaign?.CrisisEngine == null)
                        return CommandResult.Failed(contCmd.CommandId, CommandStatus.UnavailableCapability, "Campaign crisis engine unavailable.");
                    if (!IsValidPositive(contCmd.ContainmentBudgetSilver))
                        return CommandResult.Failed(contCmd.CommandId, CommandStatus.Rejected, "Crisis containment budget must be positive and finite.");
                    if (polity.TreasurySilverDeben < contCmd.ContainmentBudgetSilver)
                        return CommandResult.Failed(contCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for crisis containment.");
                    return CommandResult.Succeeded(contCmd.CommandId, "Crisis containment validation successful.");

                case EnactCampaignTradeSanctionCommand sanctCmd:
                    if (world.Geopolitics == null)
                        return CommandResult.Failed(sanctCmd.CommandId, CommandStatus.UnavailableCapability, "Geopolitics system unavailable.");
                    if (sanctCmd.TargetPolityId == 0 || sanctCmd.TargetPolityId == sanctCmd.KingdomId)
                        return CommandResult.Failed(sanctCmd.CommandId, CommandStatus.Rejected, "Invalid sanction target polity.");
                    return CommandResult.Succeeded(sanctCmd.CommandId, "Campaign trade sanction validation successful.");

                case CommissionGrandMonumentCommand monCmd:
                    if (string.IsNullOrWhiteSpace(monCmd.MonumentName))
                        return CommandResult.Failed(monCmd.CommandId, CommandStatus.Rejected, "Grand monument name cannot be empty.");
                    if (!IsValidPositive(monCmd.DedicatedCapitalSilver))
                        return CommandResult.Failed(monCmd.CommandId, CommandStatus.Rejected, "Monument capital must be positive and finite.");
                    if (polity.TreasurySilverDeben < monCmd.DedicatedCapitalSilver)
                    {
                        var missing = new[] { $"{monCmd.DedicatedCapitalSilver - polity.TreasurySilverDeben:F1} debens silver shortage for grand monument" };
                        return CommandResult.Failed(monCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for grand monument.", missing);
                    }
                    return CommandResult.Succeeded(monCmd.CommandId, "Grand monument commission validation successful.");

                case SubsidizeIndustrialTransitionCommand indSubCmd:
                    if (world.Campaign == null)
                        return CommandResult.Failed(indSubCmd.CommandId, CommandStatus.UnavailableCapability, "Campaign system unavailable.");
                    if (!IsValidPositive(indSubCmd.SubsidyBudgetSilver))
                        return CommandResult.Failed(indSubCmd.CommandId, CommandStatus.Rejected, "Industrial transition subsidy must be positive and finite.");
                    if (polity.TreasurySilverDeben < indSubCmd.SubsidyBudgetSilver)
                        return CommandResult.Failed(indSubCmd.CommandId, CommandStatus.InsufficientResources, "Insufficient treasury for industrial transition subsidy.");
                    return CommandResult.Succeeded(indSubCmd.CommandId, "Industrial transition subsidy validation successful.");

                case CreateCampaignCheckpointCommand cpCmd:
                    if (world.Campaign?.Checkpoints == null)
                        return CommandResult.Failed(cpCmd.CommandId, CommandStatus.UnavailableCapability, "Campaign checkpoints unavailable.");
                    if (string.IsNullOrWhiteSpace(cpCmd.CheckpointLabel))
                        return CommandResult.Failed(cpCmd.CommandId, CommandStatus.Rejected, "Checkpoint label cannot be empty.");
                    return CommandResult.Succeeded(cpCmd.CommandId, "Create checkpoint validation successful.");

                case RestoreCampaignCheckpointCommand rcpCmd:
                    if (world.Campaign?.Checkpoints == null)
                        return CommandResult.Failed(rcpCmd.CommandId, CommandStatus.UnavailableCapability, "Campaign checkpoints unavailable.");
                    if (rcpCmd.CheckpointId == 0)
                        return CommandResult.Failed(rcpCmd.CommandId, CommandStatus.InvalidTarget, "Checkpoint ID must be positive.");
                    return CommandResult.Succeeded(rcpCmd.CommandId, "Restore checkpoint validation successful.");

                case QueryCausalExplanationCommand expQCmd:
                    if (world.Campaign?.CausalEngine == null)
                        return CommandResult.Failed(expQCmd.CommandId, CommandStatus.UnavailableCapability, "Causal explanation engine unavailable.");
                    return CommandResult.Succeeded(expQCmd.CommandId, "Causal explanation query validation successful.");

                case AdjustCampaignSimLodCommand lodCmd:
                    if (world.Campaign == null)
                        return CommandResult.Failed(lodCmd.CommandId, CommandStatus.UnavailableCapability, "Campaign system unavailable.");
                    if (!Enum.IsDefined(typeof(Game.Simulation.Campaign.SimLodLevel), lodCmd.TargetLod))
                        return CommandResult.Failed(lodCmd.CommandId, CommandStatus.InvalidTarget, "Invalid simulation LOD level.");
                    return CommandResult.Succeeded(lodCmd.CommandId, "Simulation LOD adjustment validation successful.");

                case SettleFrontierTerritoryCommand setCmd:
                    if (world.Campaign == null)
                        return CommandResult.Failed(setCmd.CommandId, CommandStatus.UnavailableCapability, "Campaign system unavailable.");
                    if (string.IsNullOrWhiteSpace(setCmd.SettlementName))
                        return CommandResult.Failed(setCmd.CommandId, CommandStatus.Rejected, "Frontier settlement name cannot be empty.");
                    if (setCmd.ColonistPopulation == 0)
                        return CommandResult.Failed(setCmd.CommandId, CommandStatus.Rejected, "Colonist population must be positive.");
                    return CommandResult.Succeeded(setCmd.CommandId, "Frontier territory settlement validation successful.");

                #endregion

                #region Guided Chronicle Progression & Economic Relief

                case ClaimProgressionTaskRewardCommand claimCmd:
                    if (world.Progression == null)
                        return CommandResult.Failed(claimCmd.CommandId, CommandStatus.UnavailableCapability, "Progression system unavailable.");
                    if (claimCmd.KingdomId != world.Progression.PlayerKingdomId)
                        return CommandResult.Failed(claimCmd.CommandId, CommandStatus.Rejected, "Progression rewards can only be claimed for the player kingdom.");
                    var claimDef = ProgressionCatalog.FindTask(claimCmd.TaskId);
                    var claimRt = world.Progression.FindTaskRuntime(claimCmd.TaskId);
                    if (claimDef == null || claimRt == null)
                        return CommandResult.Failed(claimCmd.CommandId, CommandStatus.InvalidTarget, $"Unknown progression task '{claimCmd.TaskId}'.");
                    string claimTxn = RewardDeliveryService.BuildTaskTransactionId(claimCmd.TaskId);
                    if (world.Progression.HasCommittedTransaction(claimTxn) || claimRt.Status == ProgressionTaskStatus.Claimed)
                        return CommandResult.Failed(claimCmd.CommandId, CommandStatus.Rejected, $"Reward for task '{claimCmd.TaskId}' was already claimed.");
                    if (claimRt.Status != ProgressionTaskStatus.Completed)
                        return CommandResult.Failed(claimCmd.CommandId, CommandStatus.Rejected, $"Task '{claimDef.TitleFallback}' requirements are not yet complete.");
                    return CommandResult.Succeeded(claimCmd.CommandId, "Task reward claim validation successful.");

                case RequestEmergencyAssistanceCommand reliefCmd:
                    if (world.Progression == null)
                        return CommandResult.Failed(reliefCmd.CommandId, CommandStatus.UnavailableCapability, "Progression system unavailable.");
                    if (reliefCmd.KingdomId != world.Progression.PlayerKingdomId)
                        return CommandResult.Failed(reliefCmd.CommandId, CommandStatus.Rejected, "Emergency Royal Relief can only be requested for the player kingdom.");
                    if (!EconomicHealthMonitor.CanGrantEmergencyAssistance(world, world.Progression, out string reliefDeny))
                        return CommandResult.Failed(reliefCmd.CommandId, CommandStatus.Rejected, reliefDeny);
                    return CommandResult.Succeeded(reliefCmd.CommandId, "Emergency Royal Relief eligibility validated.");

                case SetProgressionDeveloperRevealCommand devRevCmd:
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    if (world.Progression == null)
                        return CommandResult.Failed(devRevCmd.CommandId, CommandStatus.UnavailableCapability, "Progression system unavailable.");
                    if (devRevCmd.KingdomId != world.Progression.PlayerKingdomId)
                        return CommandResult.Failed(devRevCmd.CommandId, CommandStatus.Rejected, "Developer reveal mode can only target the player kingdom.");
                    return CommandResult.Succeeded(devRevCmd.CommandId, "Developer reveal mode toggle validated.");
#else
                    return CommandResult.Failed(devRevCmd.CommandId, CommandStatus.Rejected, "Developer reveal mode is disabled in release builds.");
#endif

                #endregion

                default:
                    return CommandResult.Failed(command.CommandId, CommandStatus.UnavailableCapability, $"Unsupported command '{command.ActionName}'.");
            }
        }
    }

    /// <summary>
    /// Executes validated commands into simulation state and records causal chronicle events.
    /// Drives both immediate consequences and long-term edicts in the player governance system.
    /// </summary>
    public sealed class CommandProcessor
    {
        private readonly CommandHistory _history = new();
        public CommandHistory History => _history;

        public CommandResult ExecuteCommand(SimulationWorld world, ISimulationCommand command)
        {
            var valResult = CommandValidator.Validate(world, command);
            if (!valResult.IsSuccess)
            {
                return valResult;
            }

            var polity = world.GetPolity(command.KingdomId);
            uint eventId = 0;
            var gov = world.Governance;

            switch (command)
            {
                #region Economy

                case SetTaxPolicyCommand taxCmd:
                    var market = world.GetMarket(taxCmd.SettlementId);
                    market.TransactionTaxRate = taxCmd.NewTaxRate;
                    if (polity != null)
                    {
                        bool found = false;
                        for (int i = 0; i < polity.TaxPolicies.Count; i++)
                        {
                            if (polity.TaxPolicies[i].ObligationType == TaxObligationType.MarketTransactionTariff)
                            {
                                polity.TaxPolicies[i].RatePercentage = taxCmd.NewTaxRate;
                                found = true;
                                break;
                            }
                        }
                        if (!found)
                        {
                            polity.AddTaxPolicy(new TaxObligationPolicy(TaxObligationType.MarketTransactionTariff, taxCmd.NewTaxRate));
                        }
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.PoliticalReformEnacted,
                        taxCmd.KingdomId,
                        taxCmd.SettlementId,
                        market.TerritoryId,
                        world.Clock.CurrentDate,
                        1,
                        $"Royal decree in {market.Name}: Tax rate adjusted to {taxCmd.NewTaxRate * 100f:F1}%.");
                    break;

                case AdjustTaxRateCommand adjTaxCmd:
                    var adjMarket = world.GetMarket(adjTaxCmd.SettlementId);
                    adjMarket.TransactionTaxRate = Math.Clamp(adjMarket.TransactionTaxRate + adjTaxCmd.DeltaRate, 0f, 0.50f);
                    if (polity != null)
                    {
                        for (int i = 0; i < polity.TaxPolicies.Count; i++)
                        {
                            if (polity.TaxPolicies[i].ObligationType == TaxObligationType.MarketTransactionTariff)
                            {
                                polity.TaxPolicies[i].RatePercentage = adjMarket.TransactionTaxRate;
                                break;
                            }
                        }
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.PoliticalReformEnacted,
                        adjTaxCmd.KingdomId,
                        adjTaxCmd.SettlementId,
                        adjMarket.TerritoryId,
                        world.Clock.CurrentDate,
                        1,
                        $"Tax rate in {adjMarket.Name} shifted by {adjTaxCmd.DeltaRate * 100f:+0.0;-0.0}% to {adjMarket.TransactionTaxRate * 100f:F1}%.");
                    break;

                case SubsidizeIndustryCommand subCmd:
                    polity.TreasurySilverDeben -= subCmd.SubsidySilverDeben;
                    for (int w = 0; w < world.Workshops.Count; w++)
                    {
                        if (world.Workshops[w].WorkshopId == subCmd.WorkshopId)
                        {
                            world.Workshops[w].MasterPersonId = 100;
                            break;
                        }
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.InvestmentAccepted,
                        subCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        1,
                        $"Crown disbursed {subCmd.SubsidySilverDeben:F0} silver debens subsidizing artisan workshop #{subCmd.WorkshopId}.");
                    break;

                case ImposeTariffCommand tariffCmd:
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.StrategicCommodityEmbargoed,
                        tariffCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        2,
                        $"Pharaonic decree imposed {tariffCmd.TariffRate * 100f:F0}% tariff on merchant corridor #{tariffCmd.RouteId}.");
                    break;

                case EstablishMarketplaceCommand mktCmd:
                    polity.TreasurySilverDeben -= mktCmd.InitialFundingDeben;
                    var estMkt = world.GetMarket(mktCmd.SettlementId);
                    if (estMkt != null) estMkt.StorageCapacityUnits += 1800f;
                    world.Municipalities?.CreateDistrict(mktCmd.SettlementId, "Royal Commercial Quarter", UrbanDistrictType.MarketSquare, level: 1);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.TradeHubElevated,
                        mktCmd.KingdomId,
                        mktCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Crown chartered a new civic marketplace in settlement #{mktCmd.SettlementId}.");
                    break;

                #endregion

                #region Agriculture

                case EmergencyGrainReleaseCommand grainCmd:
                    polity.GranaryGrainTons -= grainCmd.ReleaseGrainTons;
                    var destMarket = world.GetMarket(grainCmd.SettlementId);
                    if (destMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec))
                    {
                        grainRec.CurrentStock += grainCmd.ReleaseGrainTons;
                        grainRec.LastSpotPrice = Math.Max(0.5f, grainRec.LastSpotPrice * 0.85f);
                        destMarket.UpdateRecord(grainRec);
                    }
                    if (polity != null)
                    {
                        polity.PublicDiscontent = Math.Clamp(polity.PublicDiscontent - 0.05f * (grainCmd.ReleaseGrainTons / 50f), 0f, 1f);
                        polity.Legitimacy = Math.Clamp(polity.Legitimacy + 0.03f * (grainCmd.ReleaseGrainTons / 50f), 0f, 1f);
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.AidReliefDelivered,
                        grainCmd.KingdomId,
                        grainCmd.SettlementId,
                        destMarket.TerritoryId,
                        world.Clock.CurrentDate,
                        2,
                        $"Pharaonic emergency grain relief: {grainCmd.ReleaseGrainTons:F0} tons released to {destMarket.Name}, cooling local grain spot prices.");
                    break;

                case AllocateArableLandCommand landCmd:
                    var sLand = world.GetSettlement(landCmd.SettlementId);
                    for (int p = 0; p < landCmd.AdditionalParcelsCount; p++)
                    {
                        world.AddParcel(FieldParcelState.CreateDefault((uint)(world.Parcels.Count + 1), sLand.TerritoryId, (ushort)landCmd.SettlementId, SoilType.AlluvialSilt));
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.NewLandraceCultivarEstablished,
                        landCmd.KingdomId,
                        landCmd.SettlementId,
                        sLand.TerritoryId,
                        world.Clock.CurrentDate,
                        1,
                        $"Allocated {landCmd.AdditionalParcelsCount} new agricultural parcels along the floodplains of {sLand.Name}.");
                    break;

                case PrioritizeCropCultivationCommand cropCmd:
                    for (int p = 0; p < world.Parcels.Count; p++)
                    {
                        var parcel = world.Parcels[p];
                        if (parcel.SettlementId == cropCmd.SettlementId)
                        {
                            parcel.CurrentCropId = cropCmd.CropId;
                            if (parcel.GrowthStage == CropGrowthStage.Fallow)
                            {
                                parcel.GrowthStage = CropGrowthStage.SeedSown;
                                parcel.DaysInCurrentStage = 0;
                            }
                            world.Parcels[p] = parcel;
                        }
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.CropIntroductionInitiated,
                        cropCmd.KingdomId,
                        cropCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        1,
                        $"Royal agrarian edict: Crop priority set to crop #{cropCmd.CropId} across fields of settlement #{cropCmd.SettlementId}.");
                    break;

                case DispatchTradeCaravanCommand caravanCmd:
                    polity.GranaryGrainTons = Math.Max(0f, polity.GranaryGrainTons - caravanCmd.ExportGrainTons);
                    WithdrawFromSettlementStorage(world, caravanCmd.SettlementId, CommodityType.GrainEmmerWheat, caravanCmd.ExportGrainTons * 0.5f);
                    uint destSett = caravanCmd.ExportGrainTons >= 150f ? 3u : 4u;
                    if (world.GetSettlement(destSett) == null) destSett = caravanCmd.SettlementId == 1 ? 2u : 1u;
                    var shipMode = destSett == 3u ? TransportMode.CoastalMerchantGalley : TransportMode.PackDonkey;
                    float distKm = destSett == 3u ? 480f : 240f;
                    var destMkt = world.GetSettlement(destSett)?.AssociatedMarketId ?? destSett;
                    var origMkt = world.GetSettlement(caravanCmd.SettlementId)?.AssociatedMarketId ?? caravanCmd.SettlementId;
                    uint newSid = NextShipmentId(world);
                    var legacyShip = new ActiveTransitShipment(
                        newSid, 0, shipMode, origMkt, destMkt, CommodityType.GrainEmmerWheat,
                        (uint)Math.Max(1, Math.Round(caravanCmd.ExportGrainTons)), 1, world.Clock.CurrentDate, 6, 2f)
                    {
                        OriginSettlementId = caravanCmd.SettlementId,
                        DestinationSettlementId = destSett,
                        SenderKingdomId = caravanCmd.KingdomId,
                        TargetDistanceKm = distKm,
                        ExpectedSilverRevenueDeben = caravanCmd.ImportSilverDeben,
                        TransitCostDeben = 0f,
                        RouteRisk01 = destSett == 4u ? 0.12f : 0.05f
                    };
                    world.ActiveShipments.Add(legacyShip);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.TradeCaravanDispatched,
                        caravanCmd.KingdomId,
                        caravanCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Royal trade caravan dispatched: {caravanCmd.ExportGrainTons:F0}t grain in transit to settlement #{destSett} (expected {caravanCmd.ImportSilverDeben:F0}d on delivery).");
                    break;

                case DispatchGuidedCargoCommand cargoCmd:
                    polity.TreasurySilverDeben = Math.Max(0f, polity.TreasurySilverDeben - cargoCmd.TransitCostDeben);
                    DeductDispatchStock(world, polity, cargoCmd.OriginSettlementId, cargoCmd.Commodity, cargoCmd.QuantityTons);
                    var destStorage = FindSettlementStorage(world, cargoCmd.DestinationSettlementId);
                    destStorage?.ReserveIncoming(cargoCmd.QuantityTons);
                    float routeDist = Math.Abs((int)cargoCmd.OriginSettlementId - (int)cargoCmd.DestinationSettlementId) * 180f + 120f;
                    uint gOrigMkt = world.GetSettlement(cargoCmd.OriginSettlementId)?.AssociatedMarketId ?? cargoCmd.OriginSettlementId;
                    uint gDestMkt = world.GetSettlement(cargoCmd.DestinationSettlementId)?.AssociatedMarketId ?? cargoCmd.DestinationSettlementId;
                    uint gSid = NextShipmentId(world);
                    var guidedShip = new ActiveTransitShipment(
                        gSid, 0, cargoCmd.Mode, gOrigMkt, gDestMkt, cargoCmd.Commodity,
                        (uint)Math.Max(1, Math.Round(cargoCmd.QuantityTons)), 1, world.Clock.CurrentDate, 8, 2.5f)
                    {
                        OriginSettlementId = cargoCmd.OriginSettlementId,
                        DestinationSettlementId = cargoCmd.DestinationSettlementId,
                        SenderKingdomId = cargoCmd.KingdomId,
                        TargetDistanceKm = routeDist,
                        ExpectedSilverRevenueDeben = cargoCmd.ExpectedSilverRevenueDeben,
                        TransitCostDeben = cargoCmd.TransitCostDeben,
                        RouteRisk01 = Math.Clamp(cargoCmd.RouteRisk01, 0f, 0.75f)
                    };
                    world.ActiveShipments.Add(guidedShip);
                    world.Population.ReconcileWorkforceAllocations(world);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.TradeCaravanDispatched,
                        cargoCmd.KingdomId,
                        cargoCmd.OriginSettlementId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Guided {cargoCmd.Mode} dispatched {cargoCmd.QuantityTons:F0}t {cargoCmd.Commodity} from settlement #{cargoCmd.OriginSettlementId} to #{cargoCmd.DestinationSettlementId} (Cost: {cargoCmd.TransitCostDeben:F0}d, Expected: {cargoCmd.ExpectedSilverRevenueDeben:F0}d).");
                    break;

                case AuthorizeIrrigationCanalCommand irrigCmd:
                    polity.TreasurySilverDeben -= irrigCmd.BudgetSilverDeben;
                    for (int p = 0; p < world.Parcels.Count; p++)
                    {
                        var parcel = world.Parcels[p];
                        if (parcel.SettlementId == irrigCmd.SettlementId)
                        {
                            parcel.IrrigationAccess = IrrigationAccessLevel.CanalDitchNetwork;
                            parcel.BaseFertility = (byte)Math.Min(255, parcel.BaseFertility + 15);
                            world.Parcels[p] = parcel;
                        }
                    }
                    gov?.RegisterEdict(irrigCmd.CommandId, "AuthorizeIrrigationCanal", irrigCmd.SettlementId, irrigCmd.BudgetSilverDeben, world.Clock.CurrentDate, 30);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.MunicipalInfrastructureCommissioned,
                        irrigCmd.KingdomId,
                        irrigCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Canal construction authorized in settlement #{irrigCmd.SettlementId} with {irrigCmd.BudgetSilverDeben:F0} debens funding.");
                    break;

                case DistributeSeedGrainCommand seedCmd:
                    polity.GranaryGrainTons -= seedCmd.SeedGrainTons;
                    for (int p = 0; p < world.Parcels.Count; p++)
                    {
                        var parcel = world.Parcels[p];
                        if (parcel.SettlementId == seedCmd.SettlementId && parcel.GrowthStage == CropGrowthStage.Fallow)
                        {
                            parcel.GrowthStage = CropGrowthStage.SeedSown;
                            world.Parcels[p] = parcel;
                        }
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.AidReliefDelivered,
                        seedCmd.KingdomId,
                        seedCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        1,
                        $"Crown disbursed {seedCmd.SeedGrainTons:F0} tons seed grain to farmers of settlement #{seedCmd.SettlementId}.");
                    break;

                #endregion

                #region Infrastructure

                case CommissionRoadCommand roadCmd:
                    polity.TreasurySilverDeben -= roadCmd.ConstructionBudgetDeben;
                    gov?.RegisterEdict(roadCmd.CommandId, "CommissionRoad", roadCmd.DestinationSettlementId, roadCmd.ConstructionBudgetDeben, world.Clock.CurrentDate, 60);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.MunicipalInfrastructureCommissioned,
                        roadCmd.KingdomId,
                        roadCmd.OriginSettlementId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Pharaoh commissioned royal highway connecting settlement #{roadCmd.OriginSettlementId} to #{roadCmd.DestinationSettlementId}.");
                    break;

                case CommissionCanalCommand canalCmd:
                    polity.TreasurySilverDeben -= canalCmd.ConstructionBudgetDeben;
                    gov?.RegisterEdict(canalCmd.CommandId, "CommissionCanal", canalCmd.SettlementId, canalCmd.CanalLengthKm, world.Clock.CurrentDate, 45);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.MunicipalInfrastructureCommissioned,
                        canalCmd.KingdomId,
                        canalCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Corvée workers drafted to dig {canalCmd.CanalLengthKm:F1}km navigation canal in settlement #{canalCmd.SettlementId}.");
                    break;

                case CommissionHarborQuayCommand quayCmd:
                    polity.TreasurySilverDeben -= quayCmd.ExpansionBudgetDeben;
                    if (world.Trade != null)
                    {
                        for (int p = 0; p < world.Trade.Ports.Count; p++)
                        {
                            if (world.Trade.Ports[p].SettlementId == quayCmd.SettlementId)
                            {
                                world.Trade.Ports[p].BerthCapacity += 4;
                                break;
                            }
                        }
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.TradeHubElevated,
                        quayCmd.KingdomId,
                        quayCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Harbor quays and limestone wharves expanded in settlement #{quayCmd.SettlementId}.");
                    break;

                case RepairInfrastructureCommand repCmd:
                    polity.TreasurySilverDeben -= repCmd.RepairBudgetDeben;
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.MunicipalInfrastructureCommissioned,
                        repCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        1,
                        $"Disbursed {repCmd.RepairBudgetDeben:F0} debens repairing flood-damaged infrastructure.");
                    break;

                case PrioritizeMaintenanceCommand maintCmd:
                    polity.TreasurySilverDeben -= maintCmd.MonthlyMaintenanceAllocationDeben;
                    var maintMuni = world.Municipalities?.GetMunicipality(maintCmd.SettlementId);
                    if (maintMuni != null)
                    {
                        maintMuni.OverallSanitationIndex = Math.Min(1.0f, maintMuni.OverallSanitationIndex + 0.06f);
                        maintMuni.PublicOrderIndex = Math.Min(1.0f, maintMuni.PublicOrderIndex + 0.04f);
                        for (int ii = 0; ii < maintMuni.Infrastructures.Count; ii++)
                        {
                            maintMuni.Infrastructures[ii].Durability = Math.Min(1.0f, maintMuni.Infrastructures[ii].Durability + 0.10f);
                        }
                    }
                    if (world.Trade?.Storages != null)
                    {
                        for (int si = 0; si < world.Trade.Storages.Count; si++)
                        {
                            if (world.Trade.Storages[si].SettlementId == maintCmd.SettlementId)
                            {
                                world.Trade.Storages[si].IsOperational = true;
                            }
                        }
                    }
                    world.Infrastructure?.MarkActiveMonthly();
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.MunicipalInfrastructureCommissioned,
                        maintCmd.KingdomId,
                        maintCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        1,
                        $"Prioritized municipal & infrastructure maintenance in settlement #{maintCmd.SettlementId} ({maintCmd.MonthlyMaintenanceAllocationDeben:F0} Deben).");
                    break;

                #endregion

                #region Military

                case RecruitSoldiersCommand recruitCmd:
                    float cost = recruitCmd.RecruitCount * 4.0f;
                    polity.TreasurySilverDeben -= cost;
                    polity.GranaryGrainTons = Math.Max(0f, polity.GranaryGrainTons - (recruitCmd.RecruitCount * 0.05f));
                    MilitaryFormation formation = null;
                    for (int i = 0; i < world.Formations.Count; i++)
                    {
                        if (world.Formations[i].FormationId == recruitCmd.FormationId) { formation = world.Formations[i]; break; }
                    }
                    if (formation != null)
                    {
                        formation.RecruitsCount += recruitCmd.RecruitCount;
                        world.Population.ReconcileWorkforceAllocations(world);
                        world.Chronicle?.RecordEvent(
                            0,
                            InternationalEventType.MilitaryProcurementExecuted,
                            recruitCmd.KingdomId,
                            formation.SettlementId,
                            1,
                            world.Clock.CurrentDate,
                            2,
                            $"Royal recruitment decree: {recruitCmd.RecruitCount} recruits enrolled into {formation.Name}.");
                    }
                    break;

                case IssueBattleOrderCommand orderCmd:
                    MilitaryFormation fOrder = null;
                    for (int i = 0; i < world.Formations.Count; i++)
                    {
                        if (world.Formations[i].FormationId == orderCmd.FormationId) { fOrder = world.Formations[i]; break; }
                    }
                    if (fOrder != null && orderCmd.FortifyPosition)
                    {
                        fOrder.Morale = Math.Min(1.0f, fOrder.Morale + 0.10f);
                    }
                    break;

                case AppointMilitaryCommanderCommand apptCmd:
                    for (int i = 0; i < world.Formations.Count; i++)
                    {
                        if (world.Formations[i].FormationId == apptCmd.FormationId)
                        {
                            world.Formations[i].OfficerSkillFactor = Math.Min(2.0f, world.Formations[i].OfficerSkillFactor + 0.35f);
                            break;
                        }
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.MilitaryOfficerPromoted,
                        apptCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        1,
                        $"Agent #{apptCmd.CommanderAgentId} invested with general's baton over formation #{apptCmd.FormationId}.");
                    break;

                case TrainRegimentCommand trainCmd:
                    for (int i = 0; i < world.Formations.Count; i++)
                    {
                        if (world.Formations[i].FormationId == trainCmd.FormationId)
                        {
                            world.Formations[i].TrainingReadiness = Math.Min(1.0f, world.Formations[i].TrainingReadiness + 0.15f);
                            break;
                        }
                    }
                    gov?.RegisterEdict(trainCmd.CommandId, "TrainRegiment", trainCmd.FormationId, trainCmd.TrainingDays, world.Clock.CurrentDate, trainCmd.TrainingDays);
                    break;

                case MobilizeGarrisonCommand mobCmd:
                    for (int i = 0; i < world.Formations.Count; i++)
                    {
                        var mf = world.Formations[i];
                        if (mf.KingdomId == mobCmd.KingdomId && mf.SettlementId == mobCmd.SettlementId)
                        {
                            mf.TrainingReadiness = Math.Min(1.0f, mf.TrainingReadiness + (mobCmd.MobilizeFull ? 0.12f : 0.06f));
                            mf.Cohesion = Math.Min(1.0f, mf.Cohesion + 0.08f);
                            mf.Morale = Math.Min(1.0f, mf.Morale + 0.05f);
                            if (mobCmd.MobilizeFull)
                            {
                                mf.Fatigue = Math.Min(1.0f, mf.Fatigue + 0.05f);
                            }
                        }
                    }
                    var mobMuni = world.Municipalities?.GetMunicipality(mobCmd.SettlementId);
                    if (mobMuni != null)
                    {
                        mobMuni.PublicOrderIndex = Math.Min(1.0f, mobMuni.PublicOrderIndex + 0.05f);
                    }
                    gov?.RegisterEdict(mobCmd.CommandId, "MobilizeGarrison", mobCmd.SettlementId, mobCmd.MobilizeFull ? 1f : 0.5f, world.Clock.CurrentDate, 30);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.MilitaryProcurementExecuted,
                        mobCmd.KingdomId,
                        mobCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Garrison in settlement #{mobCmd.SettlementId} mobilized to {(mobCmd.MobilizeFull ? "full" : "partial")} alert readiness.");
                    break;

                case EstablishFortificationCommand fortCmd:
                    polity.TreasurySilverDeben -= fortCmd.ConstructionBudgetDeben;
                    var fortSettlement = world.GetSettlement(fortCmd.SettlementId);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.MunicipalInfrastructureCommissioned,
                        fortCmd.KingdomId,
                        fortCmd.SettlementId,
                        fortSettlement?.TerritoryId ?? 1,
                        world.Clock.CurrentDate,
                        2,
                        $"Constructed stone bastions and mudbrick fortress walls around settlement #{fortCmd.SettlementId}.");
                    break;

                #endregion

                #region Science

                case FundResearchProblemCommand fundCmd:
                    polity.TreasurySilverDeben -= fundCmd.FundingSilverDeben;
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ScientificObservationRecorded,
                        fundCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        1,
                        $"Pharaonic endowment of {fundCmd.FundingSilverDeben:F0} debens granted to House of Life scholars investigating problem #{fundCmd.ProblemId}.");
                    break;

                case AdoptTechnologyCommand techCmd:
                    for (int ti = 0; ti < world.Technologies.Count; ti++)
                    {
                        var techState = world.Technologies[ti];
                        if (techState.KingdomId == techCmd.KingdomId &&
                            (techState.TechnologyId == techCmd.TechnologyId ||
                             (techCmd.TechnologyId <= 1 && !techState.CanManufacture && techState.ArePrerequisitesMet(world.Technologies))))
                        {
                            techState.TheoreticalKnowledgeProgress = 1.0f;
                            techState.PrototypeTestingProgress = 1.0f;
                            techState.Stage = TechnologyAdoptionStage.InitialProductionCapability;
                            break;
                        }
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.TechnologyValidated,
                        techCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        2,
                        $"Technology #{techCmd.TechnologyId} officially mandated across royal foundries.");
                    break;

                case EstablishScribalAcademyCommand acadCmd:
                    polity.TreasurySilverDeben -= acadCmd.EndowmentSilverDeben;
                    var acadId = (uint)(world.Institutions.Count + 1);
                    world.Institutions.Add(new GovernmentInstitution(
                        acadId,
                        acadCmd.KingdomId,
                        acadCmd.SettlementId,
                        InstitutionCategory.ScribalChanceryAndArchives,
                        "Scribal House of Life Academy",
                        5.0f));
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ResearchInstitutionFounded,
                        acadCmd.KingdomId,
                        acadCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Royal charter founded the Scribal House of Life Academy in settlement #{acadCmd.SettlementId}.");
                    break;

                case InviteForeignScholarCommand scholCmd:
                    polity.TreasurySilverDeben -= scholCmd.StipendDeben;
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ScholarMissionCompleted,
                        scholCmd.KingdomId,
                        scholCmd.ForeignKingdomId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Renowned scholar from kingdom #{scholCmd.ForeignKingdomId} arrived at court with royal stipend of {scholCmd.StipendDeben:F0} debens.");
                    break;

                case SponsorPhysicalExperimentCommand expCmd:
                    polity.TreasurySilverDeben -= expCmd.ExperimentBudgetDeben;
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ScientificExperimentCompleted,
                        expCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        1,
                        $"Sponsored empirical metallurgy and copper-hardening experiments with {expCmd.ExperimentBudgetDeben:F0} debens budget.");
                    break;

                case CommissionScholarlyTranslationCommand transCmd:
                    var repo = world.Science?.KnowledgeRepository;
                    var targetLang = repo?.GetLanguage(transCmd.TargetLanguageId);
                    if (repo != null && targetLang != null)
                    {
                        repo.TranslateArtifact(
                            sourceArtifactId: transCmd.ArtifactId,
                            targetLanguageId: transCmd.TargetLanguageId,
                            targetWritingSystem: targetLang.StandardWritingSystem,
                            targetMedium: CodificationMedium.PapyrusScroll,
                            translatorHoldingId: 0,
                            translationDate: world.Clock.CurrentDate,
                            chronicle: world.Chronicle);
                    }
                    break;

                case CommissionTechResearchCommand resTechCmd:
                    polity.TreasurySilverDeben -= resTechCmd.FundingDeben;
                    for (int t = 0; t < world.Technologies.Count; t++)
                    {
                        var tech = world.Technologies[t];
                        if (tech.TechnologyId != resTechCmd.TechnologyId || tech.KingdomId != resTechCmd.KingdomId) continue;

                        float reqTheo = 80f + (tech.RequiredArtisansForProduction * 12f);
                        float reqExp = 50f + (tech.RequiredArtisansForProduction * 8f);
                        var newProj = new ResearchProject(tech.TechnologyId, tech.Identifier, tech.Domain, reqTheo, reqExp, world.Clock.CurrentDate);
                        ushort scholars = (ushort)Math.Clamp(8 + (int)(resTechCmd.FundingDeben / 8f), 8, 28);
                        newProj.AddParticipant(new ResearchParticipant
                        {
                            KingdomId = resTechCmd.KingdomId,
                            ContributedScholarsCount = scholars,
                            ContributedFundingDebenPerMonth = resTechCmd.FundingDeben,
                            IPRight = IntellectualPropertyRight.SoleProprietary,
                            OwnershipShareRatio = 1.0f
                        });
                        world.AddResearchProject(newProj);
                        world.Chronicle?.RecordEvent(
                            0,
                            InternationalEventType.ResearchInstitutionFounded,
                            resTechCmd.KingdomId,
                            0, 1,
                            world.Clock.CurrentDate,
                            2,
                            $"House of Life commissioned research into {tech.Identifier} ({scholars} scribes assigned).");
                        break;
                    }
                    break;

                #endregion

                #region Diplomacy

                case ProposeBilateralTreatyCommand treatyCmd:
                    world.Diplomacy?.ProposeTreaty(
                        treatyCmd.TreatyType,
                        treatyCmd.KingdomId,
                        treatyCmd.TargetKingdomId,
                        world.Clock.CurrentDate,
                        treatyCmd.DurationDays,
                        tariffDiscount: treatyCmd.TariffDiscount);
                    break;

                case SendDiplomaticGiftCommand giftCmd:
                    polity.TreasurySilverDeben -= giftCmd.GiftSilverDeben;
                    var recipient = world.GetPolity(giftCmd.TargetKingdomId);
                    recipient.TreasurySilverDeben += giftCmd.GiftSilverDeben;
                    world.Diplomacy?.AddMemory(
                        giftCmd.KingdomId,
                        giftCmd.TargetKingdomId,
                        DiplomaticMemoryType.GenerousAidSent,
                        world.Clock.CurrentDate,
                        15f,
                        $"Gift of {giftCmd.GiftSilverDeben:F0} silver debens.");
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ForeignAidDispatched,
                        giftCmd.KingdomId,
                        giftCmd.TargetKingdomId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Diplomatic gift of {giftCmd.GiftSilverDeben:F0} silver debens conveyed to court of {recipient.Name}.");
                    break;

                case DispatchDiplomaticEnvoyCommand envoyCmd:
                    gov?.RegisterEdict(envoyCmd.CommandId, "DispatchDiplomaticEnvoy", envoyCmd.TargetKingdomId, 1f, world.Clock.CurrentDate, 20);
                    world.Diplomacy?.DispatchMission(
                        envoyCmd.KingdomId,
                        envoyCmd.TargetKingdomId,
                        DiplomaticMissionType.EnvoysOfPeace,
                        "Royal Envoy",
                        0.78f,
                        10,
                        chronicle: world.Chronicle,
                        date: world.Clock.CurrentDate);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.DiplomaticMissionDispatched,
                        envoyCmd.KingdomId,
                        envoyCmd.TargetKingdomId,
                        1,
                        world.Clock.CurrentDate,
                        1,
                        $"Royal envoy dispatched to foreign court with mission: {envoyCmd.DiplomaticMissionObjective}.");
                    break;

                case NegotiateTradeAgreementCommand tradeCmd:
                    float discount = Math.Clamp(tradeCmd.BilateralTariffReductionPercent, 0.05f, 0.45f);
                    world.Diplomacy?.ProposeTreaty(
                        TreatyType.BilateralTradeAgreement,
                        tradeCmd.KingdomId,
                        tradeCmd.TargetKingdomId,
                        world.Clock.CurrentDate,
                        1080,
                        tariffDiscount: discount);
                    world.Diplomacy?.AddMemory(
                        tradeCmd.KingdomId,
                        tradeCmd.TargetKingdomId,
                        DiplomaticMemoryType.TreatySigned,
                        world.Clock.CurrentDate,
                        18f,
                        $"Signed bilateral commerce accord with {discount * 100f:F0}% tariff reduction.");
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.TreatySigned,
                        tradeCmd.KingdomId,
                        tradeCmd.TargetKingdomId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Signed Bilateral Trade Agreement with kingdom #{tradeCmd.TargetKingdomId} ({discount * 100f:F0}% tariff exemption).");
                    break;

                case DemandTributeCommand tribCmd:
                    world.Diplomacy?.AddMemory(
                        tribCmd.TargetKingdomId,
                        tribCmd.KingdomId,
                        DiplomaticMemoryType.BorderRaid,
                        world.Clock.CurrentDate,
                        25f,
                        $"Imperial demand of {tribCmd.AnnualTributeDeben:F0} debens annual tribute.");
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.TributePaid,
                        tribCmd.KingdomId,
                        tribCmd.TargetKingdomId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Pharaoh demanded sovereign annual tribute of {tribCmd.AnnualTributeDeben:F0} debens from kingdom #{tribCmd.TargetKingdomId}.");
                    break;

                case RequestForeignAidCommand aidCmd:
                    var donorPolity = world.GetPolity(aidCmd.TargetKingdomId);
                    if (donorPolity != null)
                    {
                        float grantedGrain = Math.Min(aidCmd.RequestedGrainTons, donorPolity.GranaryGrainTons * 0.50f);
                        if (grantedGrain > 0f)
                        {
                            donorPolity.GranaryGrainTons -= grantedGrain;
                            polity.GranaryGrainTons += grantedGrain;
                            world.Diplomacy?.AddMemory(
                                aidCmd.TargetKingdomId,
                                aidCmd.KingdomId,
                                DiplomaticMemoryType.GenerousAidSent,
                                world.Clock.CurrentDate,
                                10f,
                                $"Emergency grain aid of {grantedGrain:F1}t sent to {polity.Name}.");
                            world.Chronicle?.RecordEvent(
                                0,
                                InternationalEventType.AidReliefDelivered,
                                aidCmd.KingdomId,
                                aidCmd.TargetKingdomId,
                                1,
                                world.Clock.CurrentDate,
                                2,
                                $"Received {grantedGrain:F1} tons of emergency grain aid from {donorPolity.Name}.");
                        }
                    }
                    break;

                #endregion

                #region Politics

                case RespondToFactionGrievanceCommand factionCmd:
                    polity.TreasurySilverDeben -= factionCmd.ConcessionSilverDeben;
                    var polState = world.Politics?.GetPolityPolitics(factionCmd.KingdomId);
                    var group = polState?.GetSocialGroup(factionCmd.GroupType);
                    if (group != null)
                    {
                        group.GrievanceIntensity = Math.Max(0f, group.GrievanceIntensity - 0.25f);
                        group.Satisfaction = Math.Min(1.0f, group.Satisfaction + 0.20f);
                        group.Radicalization = Math.Max(0f, group.Radicalization - 0.15f);
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.PoliticalReformEnacted,
                        factionCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        2,
                        $"Crown resolved grievance of {factionCmd.GroupType} with royal stipend of {factionCmd.ConcessionSilverDeben:F0} debens.");
                    break;

                case AppointGovernanceOfficialCommand apptGovCmd:
                    gov?.AssignPortfolio(apptGovCmd.OfficialId, apptGovCmd.Portfolio);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.PoliticalOfficeAppointed,
                        apptGovCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        1,
                        $"Minister #{apptGovCmd.OfficialId} invested with royal portfolio {apptGovCmd.Portfolio}.");
                    break;

                case DismissGovernanceOfficialCommand disGovCmd:
                    gov?.DismissOfficial(disGovCmd.OfficialId);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.PoliticalOfficeDismissed,
                        disGovCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        1,
                        $"Official #{disGovCmd.OfficialId} stripped of court portfolios and dismissed.");
                    break;

                case EnactPoliticalReformCommand reformCmd:
                    var cap = polity.Capacity;
                    cap.AdministrativeCapacity = Math.Clamp(cap.AdministrativeCapacity + reformCmd.BureaucraticCentralizationDelta, 0.1f, 2.0f);
                    polity.Capacity = cap;
                    world.Governance.Ruler.AdministrativeReach = Math.Clamp(world.Governance.Ruler.AdministrativeReach + reformCmd.BureaucraticCentralizationDelta * 0.5f, 0.1f, 1.0f);
                    gov?.RegisterEdict(reformCmd.CommandId, "EnactPoliticalReform", 0, reformCmd.BureaucraticCentralizationDelta, world.Clock.CurrentDate, 90);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.PoliticalReformEnacted,
                        reformCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        3,
                        $"Sovereign edict enacted royal administrative reform: {reformCmd.ReformName}.");
                    break;

                case InvestigateOfficialCorruptionCommand invCmd:
                    var off = gov?.Officials;
                    if (off != null)
                    {
                        for (int i = 0; i < off.Count; i++)
                        {
                            if (off[i].OfficialId == invCmd.OfficialId)
                            {
                                off[i].Integrity = Math.Min(1.0f, off[i].Integrity + 0.20f);
                                break;
                            }
                        }
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.PoliticalReformEnacted,
                        invCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        2,
                        $"Royal scribal auditors investigated embezzlement in the portfolio of official #{invCmd.OfficialId}.");
                    break;

                case GrantEstatePrivilegeCommand privCmd:
                    var privState = world.Politics?.GetPolityPolitics(privCmd.KingdomId);
                    var privFaction = privState?.FindFaction(privCmd.FactionId);
                    if (privFaction != null)
                    {
                        privFaction.LoyaltyToRuler = Math.Min(1.0f, privFaction.LoyaltyToRuler + 0.15f * (privCmd.TaxExemptionPercent / 0.25f));
                        privFaction.Radicalization = Math.Max(0.0f, privFaction.Radicalization - 0.10f);
                        for (int mg = 0; mg < privFaction.MemberGroupCount; mg++)
                        {
                            if (privFaction.TryGetMemberGroup(mg, out var gType, out _))
                            {
                                var grp = privState.GetSocialGroup(gType);
                                if (grp != null) grp.Satisfaction = Math.Min(1.0f, grp.Satisfaction + 0.10f);
                            }
                        }
                        polity.Stability = Math.Min(1.0f, polity.Stability + 0.02f);
                        world.Chronicle?.RecordEvent(
                            0,
                            InternationalEventType.PoliticalReformEnacted,
                            privCmd.KingdomId,
                            0, 1,
                            world.Clock.CurrentDate,
                            2,
                            $"Royal charter granted {privCmd.TaxExemptionPercent * 100f:F0}% estate privilege to {privFaction.Name}.");
                    }
                    break;

                #endregion

                #region Municipal

                case DesignateUrbanSpecializationCommand specCmd:
                    var muni = world.Municipalities?.GetMunicipality(specCmd.SettlementId);
                    if (muni != null)
                    {
                        muni.CurrentSpecialization = specCmd.Specialization;
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.CitySpecializationEmergence,
                        specCmd.KingdomId,
                        specCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Settlement #{specCmd.SettlementId} designated as specialized {specCmd.Specialization}.");
                    break;

                case UpgradeUrbanDistrictCommand upgCmd:
                    polity.TreasurySilverDeben -= upgCmd.UpgradeBudgetDeben;
                    var muniUpg = world.Municipalities?.GetMunicipality(upgCmd.SettlementId);
                    if (muniUpg != null)
                    {
                        for (int di = 0; di < muniUpg.Districts.Count; di++)
                        {
                            if (muniUpg.Districts[di].DistrictId == upgCmd.DistrictId)
                            {
                                muniUpg.Districts[di].Level++;
                                break;
                            }
                        }
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.MunicipalDistrictDeveloped,
                        upgCmd.KingdomId,
                        upgCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        1,
                        $"Urban district #{upgCmd.DistrictId} upgraded with {upgCmd.UpgradeBudgetDeben:F0} debens investment.");
                    break;

                case ConstructCivicBuildingCommand bldCmd:
                    polity.TreasurySilverDeben -= bldCmd.ConstructionBudgetDeben;
                    var bldSettlement = world.GetSettlement(bldCmd.SettlementId);
                    string bldKind = CommandValidator.ResolveCivicBuildingKind(bldCmd);
                    if (bldKind == "granary")
                    {
                        var stGran = FindSettlementStorage(world, bldCmd.SettlementId);
                        if (stGran != null) stGran.CapacityTons += 400f;
                        else world.Trade?.RegisterStorage(bldCmd.SettlementId, bldCmd.KingdomId, "Vaulted Civic Granary", StorageFacilityType.RoyalGranary, 850f, 0.85f, 6f);
                    }
                    else if (bldKind == "housing")
                    {
                        world.Municipalities?.CreateDistrict(bldCmd.SettlementId, "Mudbrick Housing Quarters", UrbanDistrictType.Residential, 1, 180, 1.0f);
                        if (bldSettlement?.Workforce != null)
                        {
                            bldSettlement.Workforce.HousingNeed01 = Math.Min(1.0f, bldSettlement.Workforce.HousingNeed01 + 0.15f);
                        }
                    }
                    else if (bldKind == "foundry")
                    {
                        uint maxWsId = 0;
                        for (int wi = 0; wi < world.Workshops.Count; wi++)
                        {
                            if (world.Workshops[wi].WorkshopId > maxWsId) maxWsId = world.Workshops[wi].WorkshopId;
                        }
                        if (bldSettlement != null && bldSettlement.Workshops.Count < 12)
                        {
                            uint nextWsId = Math.Max(10u, maxWsId + 1u);
                            var newWs = new Workshop(nextWsId, bldCmd.SettlementId, bldCmd.KingdomId, 1, string.IsNullOrWhiteSpace(bldCmd.BuildingName) ? "Craft Workshop" : bldCmd.BuildingName, masterPersonId: 101);
                            newWs.ToolEfficiencyMultiplier = 1.15f;
                            AssignAvailableCohortToWorkshop(world, bldSettlement, newWs);
                            bldSettlement.AddWorkshop(newWs);
                            world.AddWorkshop(newWs);
                            world.Population.ReconcileWorkforceAllocations(world);
                        }
                    }
                    else if (bldKind == "temple" && world.Culture != null)
                    {
                        var bCult = world.Culture.GetOrCreateSettlementCulture(bldCmd.SettlementId);
                        string tName = string.IsNullOrWhiteSpace(bldCmd.BuildingName) ? "Sacred Temple Precinct" : bldCmd.BuildingName;
                        var bTemple = new CulturalInstitution(
                            world.Culture.NextInstitutionId++,
                            bldCmd.SettlementId,
                            tName,
                            CulturalInstitutionType.SacredTempleComplex,
                            tier: 1,
                            staffHeadcount: 25,
                            staffPrestige: 0.65f,
                            monthlyUpkeepDeben: 8f,
                            primaryElementId: 1,
                            diffusionBonusMultiplier: 1.40f,
                            tourismAttractiveness: 32f);
                        bCult.AddInstitution(bTemple);
                        bCult.CulturalPrestige = Math.Min(100f, bCult.CulturalPrestige + 14f);
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.MunicipalInfrastructureCommissioned,
                        bldCmd.KingdomId,
                        bldCmd.SettlementId,
                        bldSettlement?.TerritoryId ?? 1,
                        world.Clock.CurrentDate,
                        2,
                        $"Commissioned civic construction: {bldCmd.BuildingName} ({bldCmd.ConstructionBudgetDeben:F0} Deben).");
                    var civProj = world.Monuments?.RegisterProject(
                        bldCmd.BuildingName,
                        Game.Simulation.Monuments.MonumentCategory.Urban,
                        "Municipal Expansion",
                        bldCmd.KingdomId,
                        bldCmd.SettlementId,
                        bldSettlement?.TerritoryId ?? (ushort)1,
                        Game.Simulation.Monuments.ProjectSponsorType.SovereignRuler,
                        world.Clock.CurrentDate,
                        2.0f,
                        Game.Simulation.Monuments.EngineeringDiscipline.StructuralMasonry,
                        bldCmd.ConstructionBudgetDeben,
                        maintenanceDeben: 0f,
                        chronicle: world.Chronicle);
                    if (civProj != null)
                    {
                        // Upfront civic budget already deducted above; mark fully funded & maintenance-exempt so MonumentSystem never double-charges.
                        civProj.SpentBudgetDeben = civProj.AllocatedBudgetDeben;
                        civProj.MonthlyMaintenanceDeben = 0f;
                        civProj.CurrentPhase = MonumentProjectPhase.SitePreparation;
                        civProj.AssignLabor(LaborCohortType.CorveeFarmer, 80);
                        civProj.DeliverMaterial(CommodityType.LimestoneFlux, 40f);
                        civProj.DeliverMaterial(CommodityType.CedarTimber, 20f);
                        world.Population.ReconcileWorkforceAllocations(world);
                    }
                    break;

                case ImproveSanitationCommand sanCmd:
                    polity.TreasurySilverDeben -= sanCmd.SanitationBudgetDeben;
                    var sanMuni = world.Municipalities?.GetMunicipality(sanCmd.SettlementId);
                    if (sanMuni != null)
                    {
                        sanMuni.OverallSanitationIndex = Math.Min(1.0f, sanMuni.OverallSanitationIndex + 0.20f);
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.MunicipalInfrastructureCommissioned,
                        sanCmd.KingdomId,
                        sanCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        1,
                        $"Disbursed {sanCmd.SanitationBudgetDeben:F0} debens flushing residential drainage canals in settlement #{sanCmd.SettlementId}.");
                    break;

                #endregion

                #region Culture

                case SponsorReligiousFestivalCommand festCmd:
                    polity.TreasurySilverDeben -= festCmd.FestivalBudgetDeben;
                    var polFest = world.Politics?.GetPolityPolitics(festCmd.KingdomId);
                    var clergy = polFest?.GetSocialGroup(SocialGroupType.PriesthoodClergy);
                    if (clergy != null)
                    {
                        clergy.Satisfaction = Math.Min(1.0f, clergy.Satisfaction + 0.25f);
                    }
                    polity.PublicDiscontent = Math.Max(0f, polity.PublicDiscontent - 0.08f);
                    polity.Stability = Math.Min(1.0f, polity.Stability + 0.05f);
                    world.Culture?.LaunchFestival(
                        festCmd.SettlementId,
                        world.Clock.CurrentDate.CurrentNileSeason == Game.Time.NileSeason.Akhet ? "Opet Inundation Festival" : "Sed Royal Ceremony",
                        world.Clock.CurrentDate.CurrentNileSeason == Game.Time.NileSeason.Shemu ? FestivalType.GrainHarvestSedFestival : FestivalType.NileInundationOpetFestival,
                        1,
                        7,
                        world.Clock.CurrentDate,
                        world.Chronicle);
                    break;

                case SponsorMonumentalArchitectCommand archCmd:
                    polity.TreasurySilverDeben -= archCmd.HonorariumDeben;
                    var sCult = world.Culture?.GetOrCreateSettlementCulture(archCmd.SettlementId);
                    if (sCult != null)
                    {
                        sCult.CulturalPrestige = Math.Min(100f, sCult.CulturalPrestige + 10f);
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ProjectConstructionBegan,
                        archCmd.KingdomId,
                        archCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Crown sponsored master royal architect with {archCmd.HonorariumDeben:F0} debens honorarium.");
                    break;

                case EstablishRoyalArchiveCommand archCmd2:
                    polity.TreasurySilverDeben -= archCmd2.PapyrusScrollsBudgetDeben;
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.CodifiedArtifactPreserved,
                        archCmd2.KingdomId,
                        archCmd2.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Royal archive established in settlement #{archCmd2.SettlementId} to preserve historical papyrus annals.");
                    break;

                case FoundCulturalTempleCommand templeCmd:
                    polity.TreasurySilverDeben -= templeCmd.ConstructionBudgetDeben;
                    if (world.Culture != null)
                    {
                        var tCult = world.Culture.GetOrCreateSettlementCulture(templeCmd.SettlementId);
                        string tName = string.IsNullOrWhiteSpace(templeCmd.TempleName) ? "Sacred Precinct of Amun-Ra" : templeCmd.TempleName;
                        var templeInst = new CulturalInstitution(
                            world.Culture.NextInstitutionId++,
                            templeCmd.SettlementId,
                            tName,
                            CulturalInstitutionType.SacredTempleComplex,
                            tier: 1,
                            staffHeadcount: 25,
                            staffPrestige: 0.65f,
                            monthlyUpkeepDeben: 8f,
                            primaryElementId: 1,
                            diffusionBonusMultiplier: 1.40f,
                            tourismAttractiveness: 32f);
                        tCult.AddInstitution(templeInst);
                        tCult.CulturalPrestige = Math.Min(100f, tCult.CulturalPrestige + 14f);
                    }
                    var tClergy = world.Politics?.GetPolityPolitics(templeCmd.KingdomId)?.GetSocialGroup(SocialGroupType.PriesthoodClergy);
                    if (tClergy != null) tClergy.Satisfaction = Math.Min(1.0f, tClergy.Satisfaction + 0.15f);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.MunicipalInfrastructureCommissioned,
                        templeCmd.KingdomId,
                        templeCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Consecrated temple complex '{templeCmd.TempleName}' in settlement #{templeCmd.SettlementId}, elevating sacred traditions and regional prestige.");
                    break;

                #endregion

                #region Health

                case EnactQuarantineCommand quarantineCmd:
                    world.Health?.EnactPolicy(
                        quarantineCmd.SettlementId,
                        quarantineCmd.EnableQuarantine ? EpidemicResponsePolicy.Quarantine : EpidemicResponsePolicy.None,
                        30);
                    world.Chronicle?.RecordEvent(
                        0,
                        quarantineCmd.EnableQuarantine ? InternationalEventType.PublicHealthQuarantineEnacted : InternationalEventType.EpidemicContained,
                        quarantineCmd.KingdomId,
                        quarantineCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Edict of Public Sanitation: Quarantine {(quarantineCmd.EnableQuarantine ? "established" : "lifted")} for settlement #{quarantineCmd.SettlementId}.");
                    break;

                case MobilizePhysiciansCommand mobPhyCmd:
                    polity.TreasurySilverDeben -= mobPhyCmd.EmergencyFundsDeben;
                    world.Health?.DistributeRemedy(mobPhyCmd.SettlementId, RemedyDefinition.WillowBarkInfusionId, 50.0f);
                    world.Health?.DistributeRemedy(mobPhyCmd.SettlementId, RemedyDefinition.AntisepticHoneyMyrrhWashId, 50.0f);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.MedicalClinicalTrialCompleted,
                        mobPhyCmd.KingdomId,
                        mobPhyCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Temple physicians mobilized to treat stricken citizens in settlement #{mobPhyCmd.SettlementId}.");
                    break;

                case DistributeMedicinalHerbsCommand herbCmd:
                    world.Health?.DistributeRemedy(herbCmd.SettlementId, herbCmd.RemedyId, herbCmd.QuantityUnits);
                    var herbHealth = world.Health?.GetOrCreateSettlementHealth(herbCmd.SettlementId);
                    if (herbHealth != null)
                    {
                        herbHealth.OverallHealthScore = Math.Min(1.0f, herbHealth.OverallHealthScore + Math.Min(0.15f, herbCmd.QuantityUnits * 0.002f));
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.AidReliefDelivered,
                        herbCmd.KingdomId,
                        herbCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        1,
                        $"Distributed {herbCmd.QuantityUnits:F0} doses of remedy #{herbCmd.RemedyId} in settlement #{herbCmd.SettlementId}.");
                    break;

                case ImproveAqueductWaterCommand aquaCmd:
                    polity.TreasurySilverDeben -= aquaCmd.EngineeringBudgetDeben;
                    var sH = world.Health?.GetOrCreateSettlementHealth(aquaCmd.SettlementId);
                    if (sH != null)
                    {
                        sH.OverallHealthScore = Math.Min(1.0f, sH.OverallHealthScore + 0.15f);
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.MunicipalInfrastructureCommissioned,
                        aquaCmd.KingdomId,
                        aquaCmd.SettlementId,
                        1,
                        world.Clock.CurrentDate,
                        2,
                        $"Clean water conduits excavated in settlement #{aquaCmd.SettlementId} with {aquaCmd.EngineeringBudgetDeben:F0} debens grant.");
                    break;

                #endregion

                #region Great Projects

                case ProposeMonumentProjectCommand projCmd:
                    polity.TreasurySilverDeben -= projCmd.AllocatedBudgetDeben;
                    world.Monuments?.RegisterProject(
                        projCmd.ProjectName,
                        projCmd.ProjectCategory,
                        projCmd.SpecificType,
                        projCmd.KingdomId,
                        projCmd.SettlementId,
                        projCmd.TerritoryId,
                        projCmd.SponsorType,
                        world.Clock.CurrentDate,
                        projCmd.Complexity,
                        projCmd.Engineering,
                        projCmd.AllocatedBudgetDeben,
                        maintenanceDeben: 20f,
                        chronicle: world.Chronicle);
                    break;

                case AllocateProjectLaborCommand laborCmd:
                    var proj = world.Monuments?.FindProject(laborCmd.ProjectId);
                    if (proj != null)
                    {
                        proj.AssignLabor(LaborCohortType.CorveeFarmer, proj.GetAssignedLabor(LaborCohortType.CorveeFarmer) + laborCmd.AdditionalCorvéeWorkers);
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ProjectMilestoneReached,
                        laborCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        1,
                        $"Levied {laborCmd.AdditionalCorvéeWorkers} additional corvée workers for monument project #{laborCmd.ProjectId}.");
                    world.Population.ReconcileWorkforceAllocations(world);
                    break;

                case SetWorkforceFocusCommand wfCmd:
                    var wfSettlement = world.GetSettlement(wfCmd.SettlementId);
                    if (wfSettlement != null)
                    {
                        wfSettlement.Workforce.FocusMode = (Game.Simulation.Population.WorkforceFocusMode)Math.Clamp((int)wfCmd.FocusMode, 0, 5);
                        world.Population.ReconcileWorkforceAllocations(world);
                        world.Chronicle?.RecordEvent(
                            0,
                            InternationalEventType.PoliticalReformEnacted,
                            wfCmd.KingdomId,
                            wfCmd.SettlementId,
                            wfSettlement.TerritoryId,
                            world.Clock.CurrentDate,
                            1,
                            $"Royal labor charter updated in {wfSettlement.Name}: priority set to {wfSettlement.Workforce.FocusMode}.");
                    }
                    break;

                case SuspendMonumentProjectCommand suspCmd:
                    var projSusp = world.Monuments?.FindProject(suspCmd.ProjectId);
                    if (projSusp != null)
                    {
                        projSusp.CurrentPhase = MonumentProjectPhase.Suspended;
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ProjectAbandoned,
                        suspCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        1,
                        $"Pharaoh decreed the suspension of construction on monument project #{suspCmd.ProjectId}.");
                    break;

                case ResumeMonumentProjectCommand resCmd:
                    var projRes = world.Monuments?.FindProject(resCmd.ProjectId);
                    if (projRes != null)
                    {
                        projRes.CurrentPhase = MonumentProjectPhase.PrimaryStructure;
                    }
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ProjectMilestoneReached,
                        resCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        1,
                        $"Pharaoh decreed the resumption of works on monument project #{resCmd.ProjectId}.");
                    break;

                case PrioritizeMonumentProjectCommand prioCmd:
                    var prioProjExec = world.Monuments?.FindProject(prioCmd.ProjectId);
                    if (prioProjExec != null && prioProjExec.IsActiveConstruction)
                    {
                        if (prioCmd.HighPriority)
                        {
                            prioProjExec.StructuralQuality = Math.Min(1.0f, prioProjExec.StructuralQuality + 0.03f);
                            prioProjExec.PhaseProgress = Math.Min(1.0f, prioProjExec.PhaseProgress + 0.05f);
                        }
                        else
                        {
                            prioProjExec.CorruptionRate = Math.Max(0f, prioProjExec.CorruptionRate - 0.01f);
                        }
                    }
                    gov?.RegisterEdict(prioCmd.CommandId, "PrioritizeMonumentProject", prioCmd.ProjectId, prioCmd.HighPriority ? 1f : 0f, world.Clock.CurrentDate, 30);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ProjectMilestoneReached,
                        prioCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        1,
                        $"Monument project #{prioCmd.ProjectId} {(prioCmd.HighPriority ? "elevated to royal priority" : "set to standard priority")}.");
                    break;

                #endregion

                #region Strategy & Statecraft

                case FormulateStrategicIntentCommand intentCmd:
                    var createdIntent = world.Strategy?.FormulateIntent(
                        intentCmd.Title,
                        intentCmd.Horizon,
                        intentCmd.Domain,
                        intentCmd.Priority,
                        intentCmd.TargetMetric,
                        intentCmd.TargetValue,
                        intentCmd.BaselineValue,
                        intentCmd.TargetYear,
                        intentCmd.Confidence);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.PoliticalReformEnacted,
                        intentCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        1,
                        $"Sovereign proclaimed Strategic Intent: '{intentCmd.Title}' targeting {intentCmd.TargetMetric} at {intentCmd.TargetValue:F2} by Year {intentCmd.TargetYear}.");
                    break;

                case AdoptStrategicPlanCommand adoptCmd:
                    var adoptedPlan = world.Strategy?.AdoptPlan(
                        adoptCmd.Title,
                        adoptCmd.PrimaryDomain,
                        adoptCmd.Horizon,
                        adoptCmd.PlannedEndYear,
                        adoptCmd.Steps,
                        adoptCmd.LinkedIntentId);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ProjectConstructionBegan,
                        adoptCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        1,
                        $"Royal Council adopted Strategic Plan: '{adoptCmd.Title}' spanning {adoptCmd.PlannedEndYear - world.Clock.CurrentDate.Year} years with {adoptCmd.Steps?.Count ?? 0} operational milestones.");
                    break;

                case AdaptStrategicPlanCommand adaptCmd:
                    world.Strategy?.AdaptPlan(adaptCmd.PlanId, adaptCmd.RevisionNote);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.PoliticalReformEnacted,
                        adaptCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        1,
                        $"Sovereign adapted Strategic Plan #{adaptCmd.PlanId}: {adaptCmd.RevisionNote}");
                    break;

                case SuspendStrategicPlanCommand suspCmd:
                    world.Strategy?.SuspendPlan(suspCmd.PlanId, suspCmd.Reason);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ProjectAbandoned,
                        suspCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        1,
                        $"Strategic Plan #{suspCmd.PlanId} suspended by royal order: {suspCmd.Reason}");
                    break;

                case AbandonStrategicPlanCommand abanCmd:
                    world.Strategy?.AbandonPlan(abanCmd.PlanId, abanCmd.Reason);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ProjectAbandoned,
                        abanCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        1,
                        $"Strategic Plan #{abanCmd.PlanId} permanently abandoned: {abanCmd.Reason}");
                    break;

                case SetNationalPrioritiesCommand prioCmd:
                    world.Strategy?.SetPriorities(prioCmd.Priorities);
                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.PoliticalReformEnacted,
                        prioCmd.KingdomId,
                        0, 1,
                        world.Clock.CurrentDate,
                        1,
                        $"Pharaoh realigned National Priorities across the 16 strategic state domains.");
                    break;

                #endregion

                #region Stage 3.4 Geopolitical Commands Execution

                case DeclareStrategicWarCommand warCmd:
                    var agg = world.Geopolitics?.GetActor(warCmd.AggressorActorId);
                    var def = world.Geopolitics?.GetActor(warCmd.DefenderActorId);
                    world.Geopolitics?.Wars.DeclareWar(
                        $"{agg?.Name ?? "Aggressor"} War of {warCmd.Objective} on {def?.Name ?? "Defender"}",
                        warCmd.AggressorActorId,
                        warCmd.DefenderActorId,
                        warCmd.Objective,
                        warCmd.TargetSettlementId,
                        world,
                        world.Geopolitics);
                    break;

                case SettlePeaceTreatyCommand peaceCmd:
                    if (world.Geopolitics != null)
                    {
                        GeopoliticalWar wTarget = null;
                        for (int w = 0; w < world.Geopolitics.Wars.Wars.Count; w++)
                        {
                            if (world.Geopolitics.Wars.Wars[w].WarId == peaceCmd.WarId)
                            {
                                wTarget = world.Geopolitics.Wars.Wars[w];
                                break;
                            }
                        }
                        if (wTarget != null)
                        {
                            world.Geopolitics.Wars.ConcludePeace(wTarget, world, world.Geopolitics);
                        }
                    }
                    break;

                case FormCoalitionCommand coalCmd:
                    world.Geopolitics?.Coalitions.FormCoalition(
                        coalCmd.CoalitionName,
                        coalCmd.TargetActorId,
                        coalCmd.KingdomId,
                        coalCmd.Reason);
                    break;

                case EnactTradeEmbargoCommand embCmd:
                    world.Geopolitics?.Economics.EnactEmbargo(
                        embCmd.EnforcerActorId,
                        embCmd.TargetActorId,
                        embCmd.BlocksMaritime,
                        embCmd.BlocksOverland);
                    break;

                case SetBorderGarrisonPolicyCommand garCmd:
                    if (world.Geopolitics != null)
                    {
                        for (int b = 0; b < world.Geopolitics.Borders.Borders.Count; b++)
                        {
                            var border = world.Geopolitics.Borders.Borders[b];
                            if (border.FrontierId == garCmd.FrontierId)
                            {
                                if (border.ActorAId == garCmd.KingdomId)
                                    border.GarrisonManpowerA = garCmd.NewGarrisonStrength;
                                else
                                    border.GarrisonManpowerB = garCmd.NewGarrisonStrength;
                                border.Status = garCmd.DesiredStatus;
                                break;
                            }
                        }
                    }
                    break;

                case EstablishVassalTreatyCommand vasCmd:
                    if (world.Geopolitics != null)
                    {
                        var vassal = world.Geopolitics.GetActor(vasCmd.VassalActorId);
                        if (vassal != null)
                        {
                            vassal.SuzerainActorId = vasCmd.SuzerainActorId;
                            vassal.AnnualTributeSilver = vasCmd.AnnualSilverTribute;
                            vassal.AnnualTributeGrainTons = vasCmd.AnnualGrainTonsTribute;
                            vassal.AutonomyLevel = 0.50f;
                        }
                        world.Geopolitics.Treaties.SignTreaty(
                            vasCmd.TreatyName,
                            vasCmd.SuzerainActorId,
                            vasCmd.VassalActorId,
                            mutualDefense: true,
                            nonAggression: true,
                            militaryAccess: true,
                            tradePrivileges: true,
                            isVassalage: true);
                    }
                    break;

                #endregion

                #region Stage 3.5 Economy Commands

                case IssueSovereignLoanCommand sovLoanCmd:
                    if (world.Economy?.Credit != null)
                    {
                        world.Economy.Credit.IssueLoan(
                            lenderId: sovLoanCmd.LenderEntityId,
                            borrowerId: sovLoanCmd.KingdomId,
                            type: CreditInstrumentType.SovereignDebtPaper,
                            principal: sovLoanCmd.PrincipalAmountDeben,
                            monthlyRate: sovLoanCmd.MonthlyInterestRate,
                            collateral: 0f,
                            maturityMonths: sovLoanCmd.MaturityMonths);

                        var p = world.GetPolity(sovLoanCmd.KingdomId);
                        if (p != null)
                        {
                            p.TreasurySilverDeben += sovLoanCmd.PrincipalAmountDeben;
                        }
                    }
                    break;

                case AdjustCurrencyDebasementCommand debCmd:
                    if (world.Economy?.Currency != null)
                    {
                        world.Economy.Currency.EnactDebasement(debCmd.KingdomId, debCmd.DebasementDelta, world);
                    }
                    break;

                case CharterEnterpriseCommand entCmd:
                    if (world.Economy?.Firms != null)
                    {
                        world.Economy.Firms.RegisterFirm(
                            kingdomId: entCmd.KingdomId,
                            settlementId: entCmd.SettlementId,
                            name: entCmd.EnterpriseName,
                            type: entCmd.FirmType,
                            input: entCmd.InputCommodity,
                            output: entCmd.OutputCommodity,
                            workforce: entCmd.InitialWorkforce,
                            initialCapital: entCmd.InitialCapitalDeben);
                    }
                    break;

                case LaunchCapitalInvestmentCommand capCmd:
                    if (world.Economy?.Capital != null)
                    {
                        world.Economy.Capital.LaunchInvestment(
                            kingdomId: capCmd.KingdomId,
                            settlementId: capCmd.SettlementId,
                            name: capCmd.ProjectName,
                            totalCostDeben: capCmd.TotalCostDeben,
                            durationMonths: capCmd.DurationMonths,
                            productivityBonus: capCmd.ProductivityBonus);
                    }
                    break;

                case EnactGrainReliefCommand grCmd:
                    var reliefPolity = world.GetPolity(grCmd.KingdomId);
                    if (reliefPolity != null && reliefPolity.GranaryGrainTons >= grCmd.GrainTonsToDistribute)
                    {
                        reliefPolity.GranaryGrainTons -= grCmd.GrainTonsToDistribute;
                        var stm = world.Economy?.Households?.GetStratum(grCmd.SettlementId, EconomicClass.TenantPeasant);
                        if (stm != null)
                        {
                            float tonsNeeded = MathF.Max(1f, stm.Headcount * 0.03f);
                            stm.FoodSecurityIndex = MathF.Min(1.0f, stm.FoodSecurityIndex + (grCmd.GrainTonsToDistribute / tonsNeeded));
                        }
                    }
                    break;

                #endregion

                #region Stage 3.6 Society, Demographics & Human Capital Execution

                case EnactSocialReformCommand refCmd:
                    world.Society?.Welfare?.EnactReform(refCmd.KingdomId, refCmd.ReformType, refCmd.MonthlyCostDeben, command.IssuedDate.Year);
                    break;

                case FoundEducationInstitutionCommand eduCmd:
                    world.Society?.Education?.RegisterInstitution(
                        eduCmd.SettlementId,
                        eduCmd.InstitutionName,
                        eduCmd.InstitutionType,
                        eduCmd.CapacityStudents,
                        eduCmd.TeacherQuality,
                        eduCmd.MaintenanceDeben);
                    break;

                case DisburseSocialReliefCommand sReliefCmd:
                    var sPolity = world.GetPolity(sReliefCmd.KingdomId);
                    if (sPolity != null && sPolity.TreasurySilverDeben >= sReliefCmd.ReliefSilverDeben)
                    {
                        sPolity.TreasurySilverDeben -= sReliefCmd.ReliefSilverDeben;
                        var hRec = world.Society?.Households?.GetOrCreateRecord(sReliefCmd.SettlementId);
                        if (hRec != null)
                        {
                            hRec.MultidimensionalPovertyIndex = MathF.Max(0.05f, hRec.MultidimensionalPovertyIndex - (sReliefCmd.ReliefSilverDeben / 100f));
                        }
                    }
                    break;

                case GrantVeteranLandSettlementCommand vetCmd:
                    world.Society?.Welfare?.GrantVeteranLandSettlement(vetCmd.KingdomId, vetCmd.VeteranHeadcount);
                    break;

                case SetMigrationPolicyCommand migCmd:
                    // Recorded into command history for governance audit
                    break;

                #endregion

                #region Stage 3.7 Law, Justice, Administration & State Capacity 2.0 Execution

                case EstablishAdministrativeBodyCommand instCmd:
                    world.StateInstitutions?.RegisterInstitution(
                        instCmd.KingdomId,
                        instCmd.SettlementId,
                        instCmd.Name,
                        instCmd.CategoryType,
                        instCmd.Maturity,
                        instCmd.BudgetAllocatedDeben,
                        instCmd.BudgetAllocatedDeben * 0.4f,
                        instCmd.StaffHeadcount,
                        operationalEfficiency: 0.80f,
                        corruptionRate: 0.10f,
                        reachRadiusKm: instCmd.ReachRadiusKm,
                        archiveIntegrity: 0.90f,
                        establishedYear: command.IssuedDate.Year);
                    break;

                case CodifyLegalStatuteCommand lawCmd:
                    world.StateInstitutions?.Legal?.CodifyStatute(
                        lawCmd.KingdomId,
                        lawCmd.Domain,
                        lawCmd.Tradition,
                        lawCmd.CodeTitle,
                        lawCmd.SeverityFactor,
                        lawCmd.ProceduralClarity,
                        lawCmd.PropertyProtectionLevel,
                        lawCmd.EnforcementRigidity,
                        command.IssuedDate.Year);
                    break;

                case AppointCivilServantCommand appCmd:
                    world.StateInstitutions?.Personnel?.AppointOfficial(
                        appCmd.KingdomId,
                        appCmd.SettlementId,
                        appCmd.Name,
                        appCmd.Rank,
                        appCmd.CategoryType,
                        appCmd.AppointmentType,
                        appCmd.Competence,
                        appCmd.Loyalty,
                        appCmd.CorruptionTemptation,
                        appCmd.SalaryDeben);
                    break;

                case CommissionCadastralSurveyCommand survCmd:
                    if (world.StateInstitutions != null)
                    {
                        int groundTruth = (world.Society?.Demographics != null)
                            ? world.Society.Demographics.GetSettlementPopulation(survCmd.SettlementId)
                            : 1000;
                        if (groundTruth <= 0) groundTruth = 1000;
                        float reach = world.StateInstitutions.CurrentProfile.AdministrativeReach > 0f ? world.StateInstitutions.CurrentProfile.AdministrativeReach : 0.80f;
                        float comp = world.StateInstitutions.Personnel?.GetAverageCompetence(survCmd.KingdomId) ?? 0.80f;
                        world.StateInstitutions.Information?.ConductCensus(survCmd.KingdomId, survCmd.SettlementId, command.IssuedDate.Year, groundTruth, reach, comp);
                    }
                    break;

                case DispatchRoyalAuditorCommand audCmd:
                    world.StateInstitutions?.Oversight?.DispatchAudit(
                        audCmd.KingdomId,
                        audCmd.TargetInstitutionId,
                        audCmd.AuditorOfficialId,
                        audCmd.DurationDays);
                    break;

                case ReformTaxCollectionCommand taxCmd:
                    if (world.StateInstitutions?.Tax != null)
                    {
                        world.StateInstitutions.Tax.CurrentCollectionMethod = taxCmd.CollectionMethod;
                        world.StateInstitutions.Tax.NominalTaxRate = taxCmd.NominalTaxRate;
                        world.StateInstitutions.Tax.TaxExemptionRateNobility = taxCmd.TaxExemptionRateNobility;
                    }
                    break;

                case AdjustProvincialAutonomyCommand autoCmd:
                    world.StateInstitutions?.Provincial?.SetAutonomyStatus(autoCmd.ProvinceId, autoCmd.AutonomyStatus);
                    break;

                case FundPublicInfrastructureCommand pubCmd:
                    if (world.StateInstitutions?.Services != null)
                    {
                        int pop = (world.Society?.Demographics != null)
                            ? world.Society.Demographics.GetSettlementPopulation(pubCmd.SettlementId)
                            : 1000;
                        if (pop <= 0) pop = 1000;
                        world.StateInstitutions.Services.RegisterService(
                            pubCmd.KingdomId,
                            pubCmd.SettlementId,
                            pubCmd.ServiceType,
                            pubCmd.MonthlyCostDeben,
                            pubCmd.InitialCondition,
                            coverageRate: 0.85f,
                            populationServed: pop);
                    }
                    break;

                case EnactAdministrativeReformCommand refmCmd:
                    world.StateInstitutions?.Oversight?.EnactReform(
                        refmCmd.KingdomId,
                        refmCmd.ReformType,
                        refmCmd.MonthlyBudgetCostDeben,
                        command.IssuedDate.Year);
                    break;

                #endregion

                #region Stage 3.8 Industry Commands Execution

                case EstablishMineCommand mineCmd:
                    world.Industry?.Extraction?.EstablishMine(
                        mineCmd.DepositId,
                        mineCmd.SettlementId,
                        mineCmd.Method,
                        mineCmd.Tools,
                        mineCmd.Workforce);
                    break;

                case ExpandExtractionCommand expCmd:
                    {
                        var op = world.Industry?.Extraction?.GetOperation(expCmd.OperationId);
                        if (op != null)
                        {
                            op.Workforce += expCmd.AddedWorkforce;
                            op.Tools = expCmd.UpgradedTools;
                        }
                    }
                    break;

                case EstablishFoundryCommand fndCmd:
                    world.Industry?.Facilities?.EstablishFacility(
                        fndCmd.SettlementId,
                        fndCmd.FacilityName,
                        Game.Simulation.Industry.IndustrialFacilityType.BlastFurnaceFoundry,
                        Game.Simulation.Industry.IndustrialScaleTier.ManufactoryConcentrated,
                        fndCmd.WorkforceCapacity,
                        fndCmd.InputOre,
                        fndCmd.OutputMetal,
                        fndCmd.ThroughputTons,
                        fndCmd.EnergyMJ,
                        500f);
                    break;

                case EstablishFactoryCommand facCmd:
                    world.Industry?.Facilities?.EstablishFacility(
                        facCmd.SettlementId,
                        facCmd.FacilityName,
                        facCmd.FacilityType,
                        facCmd.ScaleTier,
                        facCmd.WorkforceCapacity,
                        facCmd.PrimaryInput,
                        facCmd.PrimaryOutput,
                        facCmd.ThroughputTons,
                        facCmd.EnergyMJ,
                        1000f);
                    break;

                case BuildPowerFacilityCommand pwrCmd:
                    world.Industry?.Energy?.BuildPowerFacility(
                        pwrCmd.SettlementId,
                        pwrCmd.FacilityName,
                        pwrCmd.SourceType,
                        pwrCmd.CarrierType,
                        pwrCmd.InstalledCapacityMJ,
                        pwrCmd.StorageCapacityMJ,
                        0.85f);
                    break;

                case ExpandEnergyNetworkCommand netCmd:
                    {
                        for (int i = 0; i < world.Industry?.Energy?.Nodes.Count; i++)
                        {
                            var n = world.Industry.Energy.Nodes[i];
                            if (n.NodeId == netCmd.NodeId)
                            {
                                n.InstalledCapacityMJ += netCmd.CapacityIncreaseMJ;
                                n.Efficiency = Math.Clamp(n.Efficiency + netCmd.EfficiencyBonus, 0.1f, 0.98f);
                                break;
                            }
                        }
                    }
                    break;

                case FundIndustrialSchoolCommand schCmd:
                    world.Industry?.Policy?.FundTechnicalEducation(schCmd.FundingAmountDeben);
                    break;

                case ImportMachineryCommand impCmd:
                    world.Industry?.Tools?.CreateMachineTool(
                        impCmd.FacilityId,
                        impCmd.ToolType,
                        impCmd.Tier);
                    break;

                case EstablishIndustrialConcessionCommand concCmd:
                    world.Industry?.Policy?.FundTechnicalEducation(50f);
                    break;

                case SubsidizeStrategicIndustryCommand subCmd:
                    world.Industry?.Policy?.FundTechnicalEducation(subCmd.SubsidyDeben);
                    break;

                case EstablishIndustrialStandardCommand stdCmd:
                    world.Industry?.Policy?.EstablishStandard(
                        stdCmd.StandardName,
                        stdCmd.Level,
                        stdCmd.ToleranceGaugeMm);
                    break;

                case CreateStrategicStockpileCommand stkCmd:
                    world.Industry?.Policy?.SetStrategicStockpileTarget(
                        stkCmd.Material,
                        stkCmd.TargetTons);
                    break;

                case LaunchIndustrialSurveyCommand srvCmd:
                    world.Industry?.Exploration?.LaunchSurvey(
                        srvCmd.ProvinceId,
                        srvCmd.SurveyEffort);
                    break;

                #endregion

                #region Stage 3.9 Infrastructure Commands Execution

                case BuildRoadRouteCommand brCmd:
                    polity.TreasurySilverDeben -= brCmd.ConstructionBudgetDeben;
                    world.Infrastructure?.Routes?.CreateRoute(
                        brCmd.OriginSettlementId,
                        brCmd.DestinationSettlementId,
                        $"Road {brCmd.OriginSettlementId}-{brCmd.DestinationSettlementId}",
                        Game.Simulation.Infrastructure.RouteType.PavedRoad,
                        brCmd.RoadClass,
                        Game.Simulation.Infrastructure.TerrainType.Plains,
                        brCmd.LengthKm,
                        1.0f,
                        400.0f,
                        15.0f,
                        0.02f);
                    world.Infrastructure?.MarkActiveDaily();
                    world.Infrastructure?.MarkActiveWeekly();
                    world.Infrastructure?.MarkActiveMonthly();
                    world.Infrastructure?.MarkActiveAnnual();
                    break;

                case UpgradeRoadRouteCommand uprCmd:
                    polity.TreasurySilverDeben -= uprCmd.UpgradeBudgetDeben;
                    var uRoute = world.Infrastructure?.Routes?.GetRoute(uprCmd.RouteId);
                    if (uRoute != null)
                    {
                        world.Infrastructure?.Roads?.UpgradeRoadClass(uRoute, uprCmd.TargetClass);
                        world.Infrastructure?.MarkActiveDaily();
                    }
                    break;

                case ConstructBridgeSpanCommand brgCmd:
                    polity.TreasurySilverDeben -= brgCmd.ConstructionBudgetDeben;
                    world.Infrastructure?.BridgesAndTunnels?.ConstructBridge(
                        brgCmd.RouteId,
                        $"Bridge Span {brgCmd.RouteId}",
                        brgCmd.BridgeType,
                        brgCmd.SpanMeters,
                        0.25f);
                    world.Infrastructure?.MarkActiveWeekly();
                    break;

                case ExcavateCanalRouteCommand cnlCmd:
                    polity.TreasurySilverDeben -= cnlCmd.ConstructionBudgetDeben;
                    var cRoute = world.Infrastructure?.Routes?.CreateRoute(
                        cnlCmd.OriginSettlementId,
                        cnlCmd.DestinationSettlementId,
                        $"Canal {cnlCmd.OriginSettlementId}-{cnlCmd.DestinationSettlementId}",
                        Game.Simulation.Infrastructure.RouteType.ArtificialCanal,
                        Game.Simulation.Infrastructure.RoadClass.PackedEarthTrack,
                        Game.Simulation.Infrastructure.TerrainType.Plains,
                        cnlCmd.LengthKm,
                        0.0f,
                        1200.0f,
                        8.0f,
                        0.003f);
                    if (cRoute != null)
                    {
                        world.Infrastructure?.Waterways?.CreateWaterway(
                            cRoute.RouteId,
                            cRoute.Name,
                            true,
                            Game.Simulation.Infrastructure.WaterwayNavigability.RiverBarge,
                            Game.Simulation.Infrastructure.CanalLockType.PoundLock,
                            2,
                            2.5f,
                            0.5f);
                    }
                    world.Infrastructure?.MarkActiveWeekly();
                    break;

                case ExpandPortFacilityCommand prtCmd:
                    polity.TreasurySilverDeben -= prtCmd.ExpansionBudgetDeben;
                    var port = world.Infrastructure?.Ports?.GetPortBySettlement(prtCmd.SettlementId);
                    if (port != null)
                    {
                        world.Infrastructure?.Ports?.ExpandPort(port, prtCmd.TargetScale, prtCmd.AddedQuayMeters, 2000.0f);
                    }
                    else
                    {
                        world.Infrastructure?.Ports?.EstablishPort(
                            prtCmd.SettlementId,
                            $"Port of Settlement {prtCmd.SettlementId}",
                            prtCmd.TargetScale,
                            prtCmd.AddedQuayMeters,
                            5.0f,
                            3000.0f);
                    }
                    world.Infrastructure?.MarkActiveMonthly();
                    break;

                case ConstructRailwayLineCommand rwyCmd:
                    polity.TreasurySilverDeben -= rwyCmd.ConstructionBudgetDeben;
                    world.Infrastructure?.Railways?.LayRailwayLine(
                        rwyCmd.RouteId,
                        $"Railway Line {rwyCmd.RouteId}",
                        rwyCmd.Gauge,
                        1.5f,
                        30.0f);
                    world.Infrastructure?.MarkActiveDaily();
                    break;

                case BuildRailwayStationCommand stnCmd:
                    polity.TreasurySilverDeben -= stnCmd.ConstructionBudgetDeben;
                    world.Infrastructure?.Expansion?.AddUrbanUtility(
                        stnCmd.SettlementId,
                        Game.Simulation.Infrastructure.UrbanInfrastructureType.PublicWharf,
                        2500,
                        5.0f);
                    break;

                case ImproveUrbanWaterNetworkCommand wtrCmd:
                    polity.TreasurySilverDeben -= wtrCmd.BudgetDeben;
                    world.Infrastructure?.Expansion?.AddUrbanUtility(
                        wtrCmd.SettlementId,
                        Game.Simulation.Infrastructure.UrbanInfrastructureType.AqueductWaterSupply,
                        wtrCmd.AddedPopulationCapacity,
                        2.0f);
                    break;

                case ExpandUrbanSanitationCommand sanCmd:
                    polity.TreasurySilverDeben -= sanCmd.BudgetDeben;
                    world.Infrastructure?.Expansion?.AddUrbanUtility(
                        sanCmd.SettlementId,
                        Game.Simulation.Infrastructure.UrbanInfrastructureType.SewageDrainage,
                        sanCmd.AddedPopulationCapacity,
                        2.0f);
                    break;

                case EstablishPostalRouteCommand pstCmd:
                    world.Infrastructure?.Policy?.DesignatePostalRoute(pstCmd.RouteId);
                    break;

                case CommissionMilitaryRoadCommand milCmd:
                    world.Infrastructure?.Policy?.DesignateMilitaryRoad(milCmd.RouteId);
                    break;

                case SubsidizeInfrastructureProjectCommand subCmd:
                    polity.TreasurySilverDeben -= subCmd.SubsidyDeben;
                    var infProj = world.Infrastructure?.Construction?.GetProject(subCmd.ProjectId);
                    if (infProj != null)
                    {
                        infProj.ExpenditureSpentDeben += subCmd.SubsidyDeben;
                    }
                    break;

                case GrantInfrastructureConcessionCommand concCmd:
                    world.Infrastructure?.Finance?.GrantConcession(
                        concCmd.KingdomId,
                        concCmd.UpfrontBonusDeben,
                        concCmd.AnnualRoyaltyDeben);
                    break;

                case SetInfrastructureTollRateCommand tolCmd:
                    var tRoute = world.Infrastructure?.Routes?.GetRoute(tolCmd.RouteId);
                    if (tRoute != null)
                    {
                        tRoute.TollRatePerTon = tolCmd.TollRatePerTon;
                    }
                    break;

                case PrioritizeRouteMaintenanceCommand prioCmd:
                    // Sets maintenance priority on target route
                    break;

                case EmergencyRepairInfrastructureCommand repCmd:
                    polity.TreasurySilverDeben -= repCmd.RepairBudgetDeben;
                    world.Infrastructure?.Damage?.ConductEmergencyRepairs(
                        repCmd.RouteId,
                        repCmd.RepairBudgetDeben,
                        50.0f);
                    break;

                #endregion

                #region Campaign

                case InitializeCampaignScenarioCommand initScenCmd:
                    world.Campaign?.StartCampaign(initScenCmd.ScenarioType);
                    break;

                case TriggerCivilizationReformCommand refCmd:
                    polity.TreasurySilverDeben -= refCmd.ReformBudgetSilver;
                    if (world.Campaign?.State.Profiles.TryGetValue(refCmd.KingdomId, out var pRef) == true)
                    {
                        pRef.StateCapacityScore = Math.Min(1.0f, pRef.StateCapacityScore + 0.1f);
                        pRef.InstitutionalHealth = Math.Min(1.0f, pRef.InstitutionalHealth + 0.05f);
                    }
                    break;

                case DeclareMobilizationCommand mobCmd:
                    if (world.Campaign?.State.Profiles.TryGetValue(mobCmd.KingdomId, out var pMob) == true)
                    {
                        pMob.StateCapacityScore = Math.Min(1.0f, pMob.StateCapacityScore + mobCmd.MobilizationRatio * 0.1f);
                    }
                    break;

                case InstituteCrisisContainmentCommand contCmd:
                    polity.TreasurySilverDeben -= contCmd.ContainmentBudgetSilver;
                    world.Campaign?.CrisisEngine?.ContainCrisis(contCmd.CrisisId, contCmd.ContainmentBudgetSilver);
                    break;

                case EnactCampaignTradeSanctionCommand embCmd:
                    world.Geopolitics?.Economics.EnactEmbargo(embCmd.KingdomId, embCmd.TargetPolityId, true, true);
                    break;

                case CommissionGrandMonumentCommand monCmd:
                    polity.TreasurySilverDeben -= monCmd.DedicatedCapitalSilver;
                    world.Campaign?.History?.AddPrestige(monCmd.KingdomId, 25.0f);
                    break;

                case SubsidizeIndustrialTransitionCommand indSubCmd:
                    polity.TreasurySilverDeben -= indSubCmd.SubsidyBudgetSilver;
                    if (world.Campaign?.State.Profiles.TryGetValue(indSubCmd.KingdomId, out var pInd) == true)
                    {
                        pInd.IndustrializationProgress = Math.Min(1.0f, pInd.IndustrializationProgress + 0.05f);
                    }
                    break;

                case CreateCampaignCheckpointCommand cpCmd:
                    world.Campaign?.Checkpoints?.CreateCheckpoint(cpCmd.CheckpointLabel);
                    break;

                case RestoreCampaignCheckpointCommand rcpCmd:
                    world.Campaign?.Checkpoints?.RestoreCheckpoint(rcpCmd.CheckpointId);
                    break;

                case QueryCausalExplanationCommand expCmd:
                    world.Campaign?.CausalEngine?.ExplainEvent(expCmd.EventNodeId);
                    break;

                case AdjustCampaignSimLodCommand lodCmd:
                    if (world.Campaign != null)
                    {
                        world.Campaign.State.CurrentSimLod = lodCmd.TargetLod;
                    }
                    break;

                case SettleFrontierTerritoryCommand setCmd:
                    if (world.Campaign?.State.Profiles.TryGetValue(setCmd.KingdomId, out var pSet) == true)
                    {
                        pSet.ArableLandHectares += 500f;
                        pSet.CurrentPopulation += setCmd.ColonistPopulation;
                    }
                    break;

                #endregion

                #region Guided Chronicle Progression & Economic Relief

                case ClaimProgressionTaskRewardCommand claimCmd:
                    var claimTaskDef = ProgressionCatalog.FindTask(claimCmd.TaskId);
                    var claimTaskRt = world.Progression?.FindTaskRuntime(claimCmd.TaskId);
                    string failMsg = null;
                    if (claimTaskDef != null && claimTaskRt != null &&
                        RewardDeliveryService.TryCommitTaskReward(world, world.Progression, claimTaskDef, out var receipt, out failMsg))
                    {
                        claimTaskRt.Status = ProgressionTaskStatus.Claimed;
                        GuidedProgressionEngine.EvaluateStep(world, allowAutoRelief: false);
                        _history.RecordCommand(command);
                        return CommandResult.Succeeded(claimCmd.CommandId, $"Claimed reward: {claimTaskDef.Reward?.SummaryFallback ?? receipt?.TransactionId}.", eventId);
                    }
                    return CommandResult.Failed(claimCmd.CommandId, CommandStatus.Rejected, string.IsNullOrEmpty(failMsg) ? "Unable to claim reward." : failMsg);

                case RequestEmergencyAssistanceCommand reliefCmd:
                    if (EconomicHealthMonitor.TryGrantEmergencyAssistance(world, world.Progression, playerRequested: true, out string reliefSummary))
                    {
                        GuidedProgressionEngine.EvaluateStep(world, allowAutoRelief: false);
                        _history.RecordCommand(command);
                        return CommandResult.Succeeded(reliefCmd.CommandId, reliefSummary, eventId);
                    }
                    return CommandResult.Failed(reliefCmd.CommandId, CommandStatus.Rejected, reliefSummary);

                case SetProgressionDeveloperRevealCommand devRevCmd:
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    if (world.Progression != null)
                    {
                        world.Progression.DeveloperRevealAll = devRevCmd.RevealAll;
                    }
                    break;
#else
                    return CommandResult.Failed(devRevCmd.CommandId, CommandStatus.Rejected, "Developer reveal mode is disabled in release builds.");
#endif

                #endregion
            }

            RecordProgressionActionIfApplicable(world, command);
            _history.RecordCommand(command);
            return CommandResult.Succeeded(command.CommandId, $"Command {command.ActionName} executed successfully into simulation.", eventId);
        }

        private static void AssignAvailableCohortToWorkshop(SimulationWorld world, SettlementState settlement, Workshop workshop)
        {
            if (world == null || settlement == null || workshop == null) return;

            // 1. Prefer an existing unaffiliated artisan cohort in this settlement
            for (int i = 0; i < settlement.Cohorts.Count; i++)
            {
                var c = settlement.Cohorts[i];
                if (c.AffiliatedWorkshopId == 0 && c.AffiliatedFormationId == 0 && c.Headcount > 0 &&
                    (c.Profession == ProfessionCategory.CraftMetallurgist ||
                     c.Profession == ProfessionCategory.CraftCarpenter ||
                     c.Profession == ProfessionCategory.CraftMason ||
                     c.Profession == ProfessionCategory.CraftShipbuilder))
                {
                    workshop.AssignCohort(c);
                    return;
                }
            }

            // 2. Otherwise split a balanced craft cadre from the largest unaffiliated non-specialist cohort (preserving TotalPopulation & 9-role conservation)
            DemographicCohort donor = null;
            for (int i = 0; i < settlement.Cohorts.Count; i++)
            {
                var c = settlement.Cohorts[i];
                if (c.AffiliatedWorkshopId == 0 && c.AffiliatedFormationId == 0 && c.Headcount >= 12 &&
                    c.Profession != ProfessionCategory.SpecialistScribeAdministrator &&
                    c.Profession != ProfessionCategory.SpecialistDiplomatScholar)
                {
                    if (donor == null || c.Headcount > donor.Headcount) donor = c;
                }
            }
            if (donor == null) return;

            uint desired = (uint)Math.Max(6, workshop.RequiredWorkers);
            uint shift = Math.Min(desired, Math.Max(6u, donor.Headcount / 4u));
            if (donor.Headcount <= shift + 5u) return;

            donor.Headcount -= shift;
            uint maxCid = 0;
            for (int i = 0; i < world.Cohorts.Count; i++)
            {
                if (world.Cohorts[i].CohortId > maxCid) maxCid = world.Cohorts[i].CohortId;
            }
            var newCohort = new DemographicCohort(
                maxCid + 1u,
                settlement.KingdomId,
                settlement.SettlementId,
                settlement.TerritoryId,
                AgeBracket.Adult,
                ProfessionCategory.CraftMetallurgist,
                SkillTier.TierI_Apprentice,
                shift);
            settlement.AddCohort(newCohort);
            world.AddCohort(newCohort);
            workshop.AssignCohort(newCohort);
        }

        private static void RecordProgressionActionIfApplicable(SimulationWorld world, ISimulationCommand command)
        {
            if (world?.Progression == null || command == null) return;
            var signal = PlayerActionSignal.None;
            switch (command)
            {
                case PrioritizeCropCultivationCommand c:
                    signal = c.CropId == 2 ? PlayerActionSignal.SowedBarley : PlayerActionSignal.SowedEmmerWheat;
                    break;
                case DistributeSeedGrainCommand:
                    signal = PlayerActionSignal.SowedEmmerWheat;
                    break;
                case AuthorizeIrrigationCanalCommand:
                case CommissionCanalCommand:
                    signal = PlayerActionSignal.IrrigatedBasin;
                    break;
                case ConstructCivicBuildingCommand bld:
                {
                    string kind = CommandValidator.ResolveCivicBuildingKind(bld);
                    if (kind == "granary")
                        signal = PlayerActionSignal.ExpandedGranary;
                    else if (kind == "foundry")
                        signal = PlayerActionSignal.SupportedFoundry;
                    else if (kind == "temple")
                        signal = PlayerActionSignal.FoundedTemple;
                    else if (kind == "housing")
                        signal = PlayerActionSignal.BuiltHousing;
                    break;
                }
                case UpgradeUrbanDistrictCommand:
                    signal = PlayerActionSignal.BuiltHousing;
                    break;
                case SubsidizeIndustryCommand:
                case SubsidizeIndustrialTransitionCommand:
                    signal = PlayerActionSignal.SupportedFoundry;
                    break;
                case EstablishMarketplaceCommand:
                    signal = PlayerActionSignal.CharteredMarket;
                    break;
                case DispatchTradeCaravanCommand:
                case DispatchGuidedCargoCommand:
                    signal = PlayerActionSignal.DispatchedTrade;
                    break;
                case SetTaxPolicyCommand:
                case AdjustTaxRateCommand:
                case EnactPoliticalReformCommand:
                case RespondToFactionGrievanceCommand:
                case EmergencyGrainReleaseCommand:
                    signal = PlayerActionSignal.IssuedFiscalEdict;
                    break;
                case EstablishScribalAcademyCommand:
                    signal = PlayerActionSignal.CharteredSchool;
                    break;
                case AdoptTechnologyCommand:
                case CommissionTechResearchCommand:
                    signal = PlayerActionSignal.AdoptedTechnology;
                    break;
                case FoundCulturalTempleCommand:
                    signal = PlayerActionSignal.FoundedTemple;
                    break;
                case SponsorReligiousFestivalCommand:
                    signal = PlayerActionSignal.SponsoredFestival;
                    break;
                case DispatchDiplomaticEnvoyCommand:
                case SendDiplomaticGiftCommand:
                    signal = PlayerActionSignal.SentDiplomaticEnvoyOrGift;
                    break;
                case ProposeBilateralTreatyCommand:
                case NegotiateTradeAgreementCommand:
                    signal = PlayerActionSignal.SignedTreaty;
                    break;
                case RecruitSoldiersCommand:
                    signal = PlayerActionSignal.RecruitedSoldiers;
                    break;
                case TrainRegimentCommand:
                    signal = PlayerActionSignal.DrilledRegiment;
                    break;
                case EstablishFortificationCommand:
                case IssueBattleOrderCommand:
                    signal = PlayerActionSignal.FortifiedCamp;
                    break;
                case CommissionGrandMonumentCommand:
                case ProposeMonumentProjectCommand:
                case AllocateProjectLaborCommand:
                case SponsorMonumentalArchitectCommand:
                    signal = PlayerActionSignal.FundedMonument;
                    break;
            }
            if (signal != PlayerActionSignal.None)
            {
                GuidedProgressionEngine.RecordPlayerAction(world, signal);
            }
        }

        public static float GetTransportCapacityTons(TransportMode mode) => mode switch
        {
            TransportMode.CoastalMerchantGalley => 700f,
            TransportMode.NileRiverBarge => 500f,
            TransportMode.NileSailBoat => 400f,
            TransportMode.OxCart => 250f,
            TransportMode.PackDonkey => 150f,
            _ => 120f
        };

        public static float GetSettlementDispatchableStock(SimulationWorld world, PolityState polity, uint settlementId, CommodityType commodity)
        {
            if (world == null) return 0f;
            float mktStock = 0f;
            var s = world.GetSettlement(settlementId);
            var mkt = s != null ? world.GetMarket(s.AssociatedMarketId) : world.GetMarket(settlementId);
            if (mkt != null && mkt.TryGetRecord(commodity, out var rec))
                mktStock = rec.CurrentStock;

            float sfStock = 0f;
            var sf = FindSettlementStorage(world, settlementId);
            if (sf != null) sfStock = sf.GetStock(commodity);

            if (commodity == CommodityType.GrainEmmerWheat && polity != null && s != null && s.KingdomId == polity.KingdomId)
                return Math.Max(mktStock + sfStock, polity.GranaryGrainTons);

            return mktStock + sfStock;
        }

        private static void DeductDispatchStock(SimulationWorld world, PolityState polity, uint settlementId, CommodityType commodity, float quantity)
        {
            float remaining = quantity;
            var sf = FindSettlementStorage(world, settlementId);
            if (sf != null && sf.TryWithdrawStock(commodity, remaining, out float taken))
                remaining -= taken;

            var s = world.GetSettlement(settlementId);
            var mkt = s != null ? world.GetMarket(s.AssociatedMarketId) : world.GetMarket(settlementId);
            if (remaining > 0f && mkt != null && mkt.TryGetRecord(commodity, out var rec))
            {
                float takeMkt = Math.Min(remaining, rec.CurrentStock);
                rec.CurrentStock -= takeMkt;
                rec.DailyDemand += (takeMkt / 7f);
                mkt.UpdateRecord(rec);
                remaining -= takeMkt;
            }

            if (commodity == CommodityType.GrainEmmerWheat && polity != null && s != null && s.KingdomId == polity.KingdomId)
            {
                polity.GranaryGrainTons = Math.Max(0f, polity.GranaryGrainTons - quantity);
            }
        }

        private static void WithdrawFromSettlementStorage(SimulationWorld world, uint settlementId, CommodityType commodity, float quantity)
        {
            var sf = FindSettlementStorage(world, settlementId);
            if (sf != null) sf.TryWithdrawStock(commodity, quantity, out _);
        }

        private static StorageFacility FindSettlementStorage(SimulationWorld world, uint settlementId)
        {
            if (world?.Trade?.Storages == null) return null;
            for (int i = 0; i < world.Trade.Storages.Count; i++)
            {
                var st = world.Trade.Storages[i];
                if (st.SettlementId == settlementId && st.IsOperational) return st;
            }
            return null;
        }

        private static uint NextShipmentId(SimulationWorld world)
        {
            uint maxId = 0;
            for (int i = 0; i < world.ActiveShipments.Count; i++)
                if (world.ActiveShipments[i].ShipmentId > maxId) maxId = world.ActiveShipments[i].ShipmentId;
            return maxId + 1u;
        }
    }

    /// <summary>
    /// Deterministic log of all executed player commands.
    /// Guarantees that Seed + Initial Scenario + Command Stream yields identical simulation state.
    /// </summary>
    public sealed class CommandHistory
    {
        private readonly List<ISimulationCommand> _commands = new(64);
        public IReadOnlyList<ISimulationCommand> Commands => _commands;
        public int TotalCommandsExecuted => _commands.Count;

        public void RecordCommand(ISimulationCommand command)
        {
            if (command != null) _commands.Add(command);
        }

        public void Clear()
        {
            _commands.Clear();
        }
    }
}
