#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.Campaign;
using Game.Simulation.World;

namespace Game.Presentation.Campaign
{
    /// <summary>
    /// Presenter managing UI state, filtering, and data flow for the Grand Campaign overview dashboard.
    /// </summary>
    public sealed class CampaignDashboardPresenter
    {
        private readonly SimulationWorld _world;
        private readonly CampaignProjectionEngine _projection;

        public CampaignSummaryViewModel CurrentSummary { get; private set; }
        public IReadOnlyList<PolitySummaryViewModel> Polities { get; private set; } = Array.Empty<PolitySummaryViewModel>();
        public IReadOnlyList<CrisisSummaryViewModel> ActiveCrises { get; private set; } = Array.Empty<CrisisSummaryViewModel>();
        public IReadOnlyList<ChronicleNodeViewModel> RecentEvents { get; private set; } = Array.Empty<ChronicleNodeViewModel>();

        public uint SelectedPolityId { get; set; } = 1;
        public uint SelectedCrisisId { get; set; } = 0;
        public string ActiveCausalExplanation { get; private set; } = string.Empty;

        public CampaignDashboardPresenter(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _projection = new CampaignProjectionEngine();
        }

        public void Refresh()
        {
            if (_world.Campaign == null) return;

            int year = _world.Clock.CurrentDate.Year;
            CurrentSummary = _projection.ProjectCampaignSummary(_world.Campaign, year);
            Polities = _projection.ProjectPolities(_world.Campaign);
            ActiveCrises = _projection.ProjectActiveCrises(_world.Campaign);
            RecentEvents = _projection.ProjectRecentChronicle(_world.Campaign, 25);

            if (SelectedPolityId > 0)
            {
                ActiveCausalExplanation = _world.Campaign.CausalEngine.ExplainCivilizationTrajectory(SelectedPolityId);
            }
        }

        public string QueryEventExplanation(uint eventNodeId)
        {
            if (_world.Campaign == null) return "Campaign not initialized.";
            var trace = _world.Campaign.CausalEngine.ExplainEvent(eventNodeId);
            return trace.NarrativeSummary;
        }
    }
}
