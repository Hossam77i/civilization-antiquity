using System;
using System.Text;
using Game.Economy.Commerce;
using Game.Presentation.UI;
using Game.Presentation.World;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Interactive controller for the "WHY?" Causal Explanation Modal.
    /// When major shifts or crises occur, inspects the Chronicle DAG and reveals the causal chain.
    /// </summary>
    public sealed class CausalExplanationViewController : MonoBehaviour
    {
        private CivilizationPresentationRoot _presentation;
        public bool IsVisible { get; private set; }

        public string MetricTitle { get; private set; } = "Causal Investigation";
        public string ExplanationTitle => MetricTitle;
        public string NarrativeText { get; private set; } = "";
        public string FactorsText { get; private set; } = "";

        public event Action OnExplanationUpdated;

        public void Initialize(CivilizationPresentationRoot presentation)
        {
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            _presentation.CausalExplainer.OnExplanationUpdated += Refresh;
        }

        public void Show(uint settlementId = 1, CommodityType commodity = CommodityType.GrainEmmerWheat)
        {
            if (_presentation == null) return;
            IsVisible = true;

            // Trigger causal explanation on presenter
            _presentation.CausalExplainer.ExplainCommodityPriceChange(_presentation.AuthoritativeWorld, settlementId, commodity);
            Refresh();
        }

        public void Hide()
        {
            IsVisible = false;
            OnExplanationUpdated?.Invoke();
        }

        public void Refresh()
        {
            if (!IsVisible || _presentation == null) return;

            var explainer = _presentation.CausalExplainer;
            MetricTitle = explainer.MetricTitle ?? "Causal Analysis";
            NarrativeText = explainer.DetailedNarrativeExplanation ?? "No major causal deviation detected.";

            var sb = new StringBuilder(256);
            for (int i = 0; i < explainer.Factors.Count; i++)
            {
                var f = explainer.Factors[i];
                sb.AppendLine($"• {f.Description} ({f.ImpactPercentage:+0.0;-0.0}%)");
            }
            FactorsText = sb.ToString();

            OnExplanationUpdated?.Invoke();
        }
    }
}
