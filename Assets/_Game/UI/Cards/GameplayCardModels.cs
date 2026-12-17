using System;
using Game.Presentation.UI;
using UnityEngine;

namespace Game.UI.Cards
{
    public enum CardBarTone
    {
        Green = 0,
        Blue = 1,
        Yellow = 2,
        Red = 3
    }

    public struct CardMetricItem
    {
        public string Label;
        public string ValueText;
        public float Progress01;
        public CardBarTone Tone;
    }

    public sealed class GameplayCardAction
    {
        public string ButtonLabel;
        public bool Interactable = true;
        public bool IsPrimary = true;
        public Action Execute;
        public Func<ActionPreviewData> PreviewFactory;
    }

    /// <summary>
    /// Reusable data contract driving a 3-level visual gameplay card (Grid Tile -> Selected Detail -> Real Actions).
    /// All numbers and states come strictly from authoritative simulation read models.
    /// </summary>
    public sealed class GameplayCardItem
    {
        public string Id = string.Empty;
        public string PortraitKey = string.Empty;
        public string Title = string.Empty;
        public string StatusText = string.Empty;
        public Color StatusColor = new(0.24f, 0.45f, 0.22f, 1f);
        public string CostOrTag = string.Empty;
        public string Description = string.Empty;

        public bool ShowProgress;
        public float Progress01;
        public CardBarTone ProgressTone = CardBarTone.Green;

        public bool IsLocked;
        public bool CanAfford = true;
        public string LockOrCostReason = string.Empty;

        public readonly CardMetricItem[] Metrics = new CardMetricItem[3];
        public int MetricCount;

        public GameplayCardAction PrimaryAction;
        public GameplayCardAction SecondaryAction;

        public void SetMetrics(CardMetricItem m0)
        {
            Metrics[0] = m0;
            MetricCount = 1;
        }

        public void SetMetrics(CardMetricItem m0, CardMetricItem m1)
        {
            Metrics[0] = m0;
            Metrics[1] = m1;
            MetricCount = 2;
        }

        public void SetMetrics(CardMetricItem m0, CardMetricItem m1, CardMetricItem m2)
        {
            Metrics[0] = m0;
            Metrics[1] = m1;
            Metrics[2] = m2;
            MetricCount = 3;
        }
    }
}
