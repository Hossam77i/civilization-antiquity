using System;
using System.Text;
using Game.Presentation.UI;
using Game.Presentation.World;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Interactive controller for the Settlement Inspector card.
    /// Exposes all civic dimensions: Population, Growth, Food, Water, Health, Housing,
    /// Employment, Primary Industries, Agriculture, Infrastructure, Education, Military, Administration, Market.
    /// </summary>
    public sealed class SettlementInspectorViewController : MonoBehaviour
    {
        private CivilizationPresentationRoot _presentation;
        public uint InspectedSettlementId => _presentation?.SettlementInspector?.SelectedSettlementId ?? 0;
        public bool IsVisible { get; private set; }

        public string SettlementName { get; private set; } = "";
        public string OverviewText { get; private set; } = "";
        public string PopulationText { get; private set; } = "";
        public string EconomyText { get; private set; } = "";
        public string InfrastructureText { get; private set; } = "";

        public event Action OnInspectorUpdated;

        public void Initialize(CivilizationPresentationRoot presentation)
        {
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            _presentation.SettlementInspector.OnInspectorUpdated += Refresh;
        }

        public void Show(uint settlementId)
        {
            if (_presentation == null || settlementId == 0) return;
            IsVisible = true;
            _presentation.Selection.Select(Game.Presentation.Selection.SelectionEntityType.Settlement, settlementId);
            Refresh();
        }

        public void Hide()
        {
            IsVisible = false;
            _presentation?.SettlementInspector?.Close();
            OnInspectorUpdated?.Invoke();
        }

        public void Toggle()
        {
            if (IsVisible) Hide();
            else Show(1); // Default to capital
        }

        public void Refresh()
        {
            if (!IsVisible || _presentation == null) return;

            var inspector = _presentation.SettlementInspector;
            var s = inspector.CurrentSettlement;
            if (s == null)
            {
                SettlementName = "No Settlement Selected";
                OverviewText = "Select a settlement on the map to inspect civic metrics.";
                OnInspectorUpdated?.Invoke();
                return;
            }

            SettlementName = s.Name;

            var sbOverview = new StringBuilder(256);
            sbOverview.AppendLine($"Specialization: {s.Specialization} | Kingdom: {s.KingdomId}");
            sbOverview.AppendLine($"Population: {s.TotalPopulation:N0} citizens ({s.AdultLaborersCount:N0} laborers)");
            sbOverview.AppendLine($"Sanitation: {s.SanitationRating * 100f:F1}% | Public Health: {s.PublicHealthScore * 100f:F1}%");
            sbOverview.AppendLine($"Granary: {s.GranaryGrainStockTons:F1} Tons | Spot Price: {s.GrainSpotPriceDeben:F2} Silver");
            OverviewText = sbOverview.ToString();

            var sbEcon = new StringBuilder(256);
            sbEcon.AppendLine($"Active Workshops: {s.ActiveWorkshopsCount} | Output: {s.TotalIndustrialOutputUnits:F1} Units");
            sbEcon.AppendLine($"Active Projects: {s.ActiveProjectsCount} | Local Garrisons: {inspector.LocalGarrisons.Count}");
            sbEcon.AppendLine($"Grievance: {s.AverageGrievance * 100f:F1}% | Satisfaction: {s.AverageSatisfaction * 100f:F1}%");
            EconomyText = sbEcon.ToString();

            OnInspectorUpdated?.Invoke();
        }
    }
}
