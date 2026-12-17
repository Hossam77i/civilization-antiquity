using System;
using System.Collections.Generic;
using Game.Presentation.Commands;
using Game.Presentation.Governance;
using Game.Simulation.Governance;
using Game.Simulation.World;

namespace Game.Presentation.UI
{
    /// <summary>
    /// Presenter for the Imperial Situation Center.
    /// Surfaces emerging crises, systemic bottlenecks, and realm opportunities discovered by the SituationScanner.
    /// Provides context-specific decision choices linking problem root causes to actionable simulation commands.
    /// </summary>
    public sealed class SituationCenterPresenter
    {
        public uint PlayerKingdomId { get; set; } = 1;

        public IReadOnlyList<EmergentSituation> ActiveSituations { get; private set; } = Array.Empty<EmergentSituation>();
        public EmergentSituation SelectedSituation { get; private set; }
        public uint SelectedSituationId { get; private set; }

        public event Action OnSituationsUpdated;
        public event Action<EmergentSituation> OnSituationSelected;

        public void Refresh(SimulationWorld world)
        {
            if (world == null || world.Governance == null) return;

            ActiveSituations = world.Governance.ActiveSituations;

            if (SelectedSituationId > 0)
            {
                SelectedSituation = null;
                for (int i = 0; i < ActiveSituations.Count; i++)
                {
                    if (ActiveSituations[i].SituationId == SelectedSituationId)
                    {
                        SelectedSituation = ActiveSituations[i];
                        break;
                    }
                }
            }

            if (SelectedSituation == null && ActiveSituations.Count > 0)
            {
                SelectSituation(ActiveSituations[0].SituationId);
            }

            OnSituationsUpdated?.Invoke();
        }

        public void SelectSituation(uint situationId)
        {
            SelectedSituationId = situationId;
            SelectedSituation = null;
            for (int i = 0; i < ActiveSituations.Count; i++)
            {
                if (ActiveSituations[i].SituationId == situationId)
                {
                    SelectedSituation = ActiveSituations[i];
                    break;
                }
            }
            OnSituationSelected?.Invoke(SelectedSituation);
        }

        public string GetSeverityBadge(SituationSeverity severity) => severity switch
        {
            SituationSeverity.CatastrophicEmergency => "CATASTROPHIC EMERGENCY",
            SituationSeverity.SevereCrisis => "SEVERE CRISIS",
            SituationSeverity.ModerateConcern => "MODERATE CONCERN",
            _ => "OPPORTUNITY"
        };

        /// <summary>
        /// Generates actionable player decisions tailored to the specified emergent situation.
        /// </summary>
        public List<PlayerDecision> GenerateDecisionsForSituation(EmergentSituation situation, SimulationWorld world)
        {
            var decisions = new List<PlayerDecision>(4);
            if (situation == null || world == null) return decisions;

            uint targetSettlementId = situation.SettlementId;

            switch (situation.Category)
            {
                case SituationCategory.FamineAndSubsistence:
                    decisions.Add(new PlayerDecision
                    {
                        DecisionId = $"DEC_GRAIN_RELIEF_{targetSettlementId}",
                        Title = "Authorize Emergency Grain Dispersal",
                        Description = "Release 50 tons of reserve grain from royal silos to stabilize local flour prices and prevent famine deaths.",
                        Category = CommandCategory.Agriculture,
                        RequiredAuthority = 0.20f,
                        ImmediateCostDeben = 0f,
                        ImmediateCostGrain = 50f,
                        TargetEntityId = targetSettlementId,
                        RequiredPortfolio = GovernancePortfolioType.AgricultureAndIrrigation,
                        AssociatedSituationId = situation.SituationId,
                        EstimatedDaysToComplete = 5,
                        CommandFactory = (cmdId, date) => new EmergencyGrainReleaseCommand(
                            cmdId, 1, PlayerKingdomId, date, targetSettlementId, 50f)
                    });

                    decisions.Add(new PlayerDecision
                    {
                        DecisionId = $"DEC_IRRIG_CANAL_{targetSettlementId}",
                        Title = "Excavate Relief Irrigation Canal",
                        Description = "Draft peasant corvée labor to cut a secondary canal feeder from the Nile, expanding alluvial inundation.",
                        Category = CommandCategory.Agriculture,
                        RequiredAuthority = 0.35f,
                        ImmediateCostDeben = 40f,
                        ImmediateCostGrain = 10f,
                        TargetEntityId = targetSettlementId,
                        RequiredPortfolio = GovernancePortfolioType.PublicWorksAndInfrastructure,
                        AssociatedSituationId = situation.SituationId,
                        EstimatedDaysToComplete = 30,
                        CommandFactory = (cmdId, date) => new AuthorizeIrrigationCanalCommand(
                            cmdId, 1, PlayerKingdomId, date, targetSettlementId, 40f)
                    });
                    break;

                case SituationCategory.EpidemicAndSanitation:
                    decisions.Add(new PlayerDecision
                    {
                        DecisionId = $"DEC_QUARANTINE_{targetSettlementId}",
                        Title = "Decree Royal Cordon Sanitaire",
                        Description = "Station palace guards at city gates to inspect travelers and quarantine infected river quarters.",
                        Category = CommandCategory.Health,
                        RequiredAuthority = 0.30f,
                        ImmediateCostDeben = 15f,
                        ImmediateCostGrain = 0f,
                        TargetEntityId = targetSettlementId,
                        RequiredPortfolio = GovernancePortfolioType.PublicHealthAndSanitation,
                        AssociatedSituationId = situation.SituationId,
                        EstimatedDaysToComplete = 10,
                        CommandFactory = (cmdId, date) => new EnactQuarantineCommand(
                            cmdId, 1, PlayerKingdomId, date, targetSettlementId, true)
                    });

                    decisions.Add(new PlayerDecision
                    {
                        DecisionId = $"DEC_MOBILIZE_PHYSICIANS_{targetSettlementId}",
                        Title = "Mobilize Temple Physicians & Herbalists",
                        Description = "Disburse honey, myrrh, and willow bark remedies from palace storehouses to treat feverish citizens.",
                        Category = CommandCategory.Health,
                        RequiredAuthority = 0.25f,
                        ImmediateCostDeben = 30f,
                        ImmediateCostGrain = 0f,
                        TargetEntityId = targetSettlementId,
                        RequiredPortfolio = GovernancePortfolioType.PublicHealthAndSanitation,
                        AssociatedSituationId = situation.SituationId,
                        EstimatedDaysToComplete = 15,
                        CommandFactory = (cmdId, date) => new MobilizePhysiciansCommand(
                            cmdId, 1, PlayerKingdomId, date, targetSettlementId, 30f)
                    });
                    break;

                case SituationCategory.MilitaryInsecurity:
                    decisions.Add(new PlayerDecision
                    {
                        DecisionId = $"DEC_FORTIFY_{targetSettlementId}",
                        Title = "Reinforce Frontier Mudbrick Bastions",
                        Description = "Commission fortification work to protect merchant trade routes against desert nomad raids.",
                        Category = CommandCategory.Military,
                        RequiredAuthority = 0.40f,
                        ImmediateCostDeben = 60f,
                        ImmediateCostGrain = 0f,
                        TargetEntityId = targetSettlementId,
                        RequiredPortfolio = GovernancePortfolioType.MilitaryAndDefense,
                        AssociatedSituationId = situation.SituationId,
                        EstimatedDaysToComplete = 45,
                        CommandFactory = (cmdId, date) => new EstablishFortificationCommand(
                            cmdId, 1, PlayerKingdomId, date, targetSettlementId, 60f)
                    });
                    break;

                case SituationCategory.FactionalDiscord:
                    decisions.Add(new PlayerDecision
                    {
                        DecisionId = $"DEC_APPEASE_FACTION_{targetSettlementId}",
                        Title = "Disburse Royal Stipend to Ameliorate Grievances",
                        Description = "Allocate royal silver to conciliate aggrieved social groups and reduce radicalization.",
                        Category = CommandCategory.Politics,
                        RequiredAuthority = 0.25f,
                        ImmediateCostDeben = 50f,
                        ImmediateCostGrain = 0f,
                        TargetEntityId = targetSettlementId,
                        RequiredPortfolio = GovernancePortfolioType.TreasuryAndTaxation,
                        AssociatedSituationId = situation.SituationId,
                        EstimatedDaysToComplete = 7,
                        CommandFactory = (cmdId, date) => new RespondToFactionGrievanceCommand(
                            cmdId, 1, PlayerKingdomId, date, Game.Simulation.Politics.SocialGroupType.PriesthoodClergy, 50f)
                    });
                    break;
            }

            return decisions;
        }
    }
}
