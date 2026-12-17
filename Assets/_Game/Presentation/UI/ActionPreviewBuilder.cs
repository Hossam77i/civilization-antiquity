using System;
using Game.Economy.Commerce;
using Game.Presentation.Commands;
using Game.Presentation.Governance;
using Game.Simulation.World;

namespace Game.Presentation.UI
{
    /// <summary>
    /// Normalized pre-execution action preview rendered inside the unified card confirmation panel.
    /// Wraps authoritative CommandValidator + DecisionPreviewService so costs, remaining resources,
    /// authority checks, completion times, guaranteed effects, and estimates/risks never diverge.
    /// </summary>
    public sealed class ActionPreviewData
    {
        public string ActionTitle = string.Empty;
        public string CommandKey = string.Empty;
        public float SilverCost;
        public float SilverGain;
        public float GrainCost;
        public float AvailableSilver;
        public float RemainingSilver;
        public float AvailableGrain;
        public float RemainingGrain;
        public string RequirementLine = string.Empty;
        public string TimeEstimate = string.Empty;
        public string GuaranteedOutcome = string.Empty;
        public string EstimateOrRisk = string.Empty;
        public bool IsValid = true;
        public string BlockReason = string.Empty;
    }

    public static class ActionPreviewBuilder
    {
        public static ActionPreviewData Build(
            SimulationWorld world,
            uint kingdomId,
            ISimulationCommand sampleCommand,
            string title,
            string guaranteedOutcome,
            string estimateOrRisk,
            string timeEstimate,
            float silverGain = 0f,
            bool isRtl = false,
            DecisionPreviewService previewService = null)
        {
            var data = new ActionPreviewData
            {
                ActionTitle = title ?? string.Empty,
                GuaranteedOutcome = guaranteedOutcome ?? string.Empty,
                EstimateOrRisk = estimateOrRisk ?? string.Empty,
                TimeEstimate = timeEstimate ?? (isRtl ? "فوري" : "Immediate"),
                SilverGain = silverGain
            };

            if (world == null || sampleCommand == null)
            {
                data.IsValid = false;
                data.BlockReason = isRtl ? "العالم غير مهيأ" : "Simulation not ready.";
                return data;
            }

            var polity = world.GetPolity(kingdomId);
            data.AvailableSilver = polity?.TreasurySilverDeben ?? 0f;
            data.AvailableGrain = polity?.GranaryGrainTons ?? 0f;

            // Extract real command resource costs
            switch (sampleCommand)
            {
                case AuthorizeIrrigationCanalCommand canal:
                    data.SilverCost = canal.BudgetSilverDeben;
                    break;
                case ConstructCivicBuildingCommand civic:
                    data.SilverCost = civic.ConstructionBudgetDeben;
                    break;
                case CommissionGrandMonumentCommand mon:
                    data.SilverCost = mon.DedicatedCapitalSilver;
                    break;
                case EstablishMarketplaceCommand mkt:
                    data.SilverCost = mkt.InitialFundingDeben;
                    break;
                case EmergencyGrainReleaseCommand rel:
                    data.GrainCost = rel.ReleaseGrainTons;
                    break;
                case EstablishScribalAcademyCommand acad:
                    data.SilverCost = acad.EndowmentSilverDeben;
                    break;
                case FundResearchProblemCommand res:
                    data.SilverCost = res.FundingSilverDeben;
                    break;
                case RecruitSoldiersCommand rec:
                    data.SilverCost = rec.RecruitCount * 4.0f;
                    break;
                case EstablishFortificationCommand fort:
                    data.SilverCost = fort.ConstructionBudgetDeben;
                    break;
                case DispatchTradeCaravanCommand car:
                    data.GrainCost = car.ExportGrainTons;
                    data.SilverGain = car.ImportSilverDeben;
                    break;
                case DispatchGuidedCargoCommand cargo:
                    data.SilverCost = cargo.TransitCostDeben;
                    data.SilverGain = cargo.ExpectedSilverRevenueDeben;
                    if (cargo.Commodity == CommodityType.GrainEmmerWheat)
                    {
                        data.GrainCost = cargo.QuantityTons;
                    }
                    break;
                case FoundCulturalTempleCommand temple:
                    data.SilverCost = temple.ConstructionBudgetDeben;
                    break;
                case SponsorReligiousFestivalCommand fest:
                    data.SilverCost = fest.FestivalBudgetDeben;
                    break;
                case CommissionTechResearchCommand techRes:
                    data.SilverCost = techRes.FundingDeben;
                    break;
                case SubsidizeIndustryCommand subInd:
                    data.SilverCost = subInd.SubsidySilverDeben;
                    break;
                case ImproveSanitationCommand san:
                    data.SilverCost = san.SanitationBudgetDeben;
                    break;
                case UpgradeUrbanDistrictCommand upg:
                    data.SilverCost = upg.UpgradeBudgetDeben;
                    break;
                case ProposeMonumentProjectCommand monProp:
                    data.SilverCost = monProp.AllocatedBudgetDeben;
                    break;
                case SponsorMonumentalArchitectCommand arch:
                    data.SilverCost = arch.HonorariumDeben;
                    break;
                case EstablishRoyalArchiveCommand archive:
                    data.SilverCost = archive.PapyrusScrollsBudgetDeben;
                    break;
                case MobilizePhysiciansCommand phy:
                    data.SilverCost = phy.EmergencyFundsDeben;
                    break;
                case ImproveAqueductWaterCommand aqua:
                    data.SilverCost = aqua.EngineeringBudgetDeben;
                    break;
                case CommissionCanalCommand comCanal:
                    data.SilverCost = comCanal.ConstructionBudgetDeben;
                    break;
                case CommissionRoadCommand comRoad:
                    data.SilverCost = comRoad.ConstructionBudgetDeben;
                    break;
                case CommissionHarborQuayCommand quay:
                    data.SilverCost = quay.ExpansionBudgetDeben;
                    break;
                case SendDiplomaticGiftCommand gift:
                    data.SilverCost = gift.GiftSilverDeben;
                    break;
            }

            data.RemainingSilver = data.AvailableSilver - data.SilverCost + data.SilverGain;
            data.RemainingGrain = data.AvailableGrain - data.GrainCost;

            var validation = CommandValidator.Validate(world, sampleCommand);
            data.IsValid = validation.IsSuccess;
            data.BlockReason = validation.IsSuccess ? string.Empty : (validation.Message ?? "Rejected");

            float authPct = (world.Governance?.Ruler?.RoyalDecreeAuthority ?? 0.80f) * 100f;
            if (sampleCommand is EnactPoliticalReformCommand)
            {
                data.RequirementLine = isRtl
                    ? $"يتطلب نفوذاً ملكياً 70٪ (المتاح: {authPct:F0}٪)"
                    : $"Requires >= 70% Royal Authority (Current: {authPct:F0}%)";
            }
            else if (data.SilverCost > 0f && data.GrainCost > 0f)
            {
                string plusSilver = data.SilverGain > 0f ? (isRtl ? $" (+{data.SilverGain:F0} دبن)" : $" (+{data.SilverGain:F0}d)") : "";
                data.RequirementLine = isRtl
                    ? $"التكلفة: {data.SilverCost:F0} دبن + {data.GrainCost:F0} طن{plusSilver}"
                    : $"Cost: {data.SilverCost:F0} Deben + {data.GrainCost:F0}t Grain{plusSilver}";
            }
            else if (data.SilverCost > 0f)
            {
                data.RequirementLine = isRtl
                    ? $"التكلفة: {data.SilverCost:F0} دبن (المتاح: {data.AvailableSilver:F0} ← المتبقي: {data.RemainingSilver:F0} دبن)"
                    : $"Treasury: {data.AvailableSilver:F0} -> {data.RemainingSilver:F0} Deben (-{data.SilverCost:F0}d)";
            }
            else if (data.GrainCost > 0f)
            {
                string plusSilver = data.SilverGain > 0f ? (isRtl ? $" (+{data.SilverGain:F0} دبن)" : $" (+{data.SilverGain:F0}d)") : "";
                data.RequirementLine = isRtl
                    ? $"الصومعة: {data.AvailableGrain:F0} ← {data.RemainingGrain:F0} طن (-{data.GrainCost:F0} طن){plusSilver}"
                    : $"Granary: {data.AvailableGrain:F0} -> {data.RemainingGrain:F0}t (-{data.GrainCost:F0}t){plusSilver}";
            }
            else
            {
                data.RequirementLine = isRtl ? "مرسوم ملكي بلا كلفة فضة مباشرة" : "Royal Edict — 0 Deben direct cost";
            }

            // Enrich risk estimate using DecisionPreviewService when available
            if (previewService != null && sampleCommand is EnactPoliticalReformCommand)
            {
                var pDec = new PlayerDecision
                {
                    DecisionId = "PREVIEW_REFORM",
                    Title = data.ActionTitle,
                    Category = CommandCategory.Politics,
                    RequiredAuthority = 0.70f,
                    TargetEntityId = 1,
                    RequiredPortfolio = Game.Simulation.Governance.GovernancePortfolioType.TreasuryAndTaxation,
                    EstimatedDaysToComplete = 14
                };
                var res = previewService.EvaluateDecision(world, pDec);
                if (res.IdentifiedRisks.Count > 0 && !isRtl)
                {
                    data.EstimateOrRisk = $"{data.EstimateOrRisk} ({res.IdentifiedRisks[0]})";
                }
            }

            return data;
        }
    }
}
