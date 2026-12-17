using System;
using Game.Presentation.World;
using Game.Runtime;
using Game.Time;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Interactive controller for the Main HUD Top Bar and Time Controls.
    /// Sourced directly from authoritative Read Models.
    /// </summary>
    public sealed class MainHudViewController : MonoBehaviour
    {
        private CivilizationPresentationRoot _presentation;
        private RuntimeTimeController _time;

        // Cached UI Readouts
        public string DateString { get; private set; } = "";
        public string SeasonString { get; private set; } = "";
        public string NileSeasonText => SeasonString;
        public string PopulationString { get; private set; } = "";
        public string TreasuryString { get; private set; } = "";
        public string FoodString { get; private set; } = "";
        public string StabilityString { get; private set; } = "";
        public string MilitaryString { get; private set; } = "";
        public string ActiveObjectiveSummary { get; private set; } = "";
        public string CampaignStatusString { get; private set; } = "Active";
        public SimulationSpeed CurrentSpeed => _time?.CurrentSpeed ?? SimulationSpeed.Paused;

        public event Action OnHudRefreshed;

        public void Initialize(CivilizationPresentationRoot presentation, RuntimeTimeController time)
        {
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            _time = time ?? throw new ArgumentNullException(nameof(time));

            _presentation.Dashboard.OnDashboardUpdated += Refresh;
            _time.OnSpeedChanged += _ => Refresh();

            Refresh();
        }

        public void Refresh()
        {
            if (_presentation == null) return;

            var dash = _presentation.Dashboard;
            DateString = dash.GetFormattedDateString();
            SeasonString = dash.CurrentWorld?.Season.ToString() ?? "Inundation (Akhet)";
            PopulationString = dash.CurrentPolity != null ? $"{dash.CurrentPolity.TotalPopulation:N0}" : "0";
            TreasuryString = dash.GetTreasuryStatus();
            FoodString = dash.GetFoodSecurityStatus();
            StabilityString = dash.GetStabilityStatus();
            MilitaryString = dash.CurrentPolity != null ? $"{dash.CurrentPolity.TotalArmedPersonnel} Troops ({dash.CurrentPolity.AverageArmamentRatio * 100f:F0}% Armed)" : "0 Troops";

            var camp = _presentation?.Campaign?.CampaignState;
            if (camp != null)
            {
                CampaignStatusString = camp.Status.ToString();
                if (camp.Objectives.Count > 0)
                {
                    var primary = camp.Objectives.Find(o => o.Class == Game.Gameplay.Campaign.ObjectiveClass.Primary && o.Status != Game.Gameplay.Campaign.ObjectiveStatus.Completed);
                    ActiveObjectiveSummary = primary != null ? $"{primary.Title}: {primary.ProgressSummary}" : "All Primary Objectives Completed";
                }
            }

            OnHudRefreshed?.Invoke();
        }

        // Time Control Handlers
        public void OnClickPause() => _time?.Pause();
        public void OnClickPlay1x() => _time?.SetSpeed1X();
        public void OnClickPlay2x() => _time?.SetSpeed2X();
        public void OnClickPlay5x() => _time?.SetSpeed5X();
        public void OnClickPlay10x() => _time?.SetSpeed10X();
        public void OnClickStepDay() => _time?.StepSingleDay();
        public void OnClickStepMonth() => _time?.StepMonth();
    }
}
