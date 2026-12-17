using System;
using Game.Economy.Agriculture;
using Game.Presentation.Map;

namespace Game.Presentation.World.Agriculture
{
    public sealed class FieldParcelVisualData
    {
        public uint ParcelId { get; init; }
        public ushort SettlementId { get; init; }
        public MapPoint2D CenterPosition { get; init; }
        public float WidthMeters { get; init; }
        public float LengthMeters { get; init; }
        public CropGrowthStage GrowthStage { get; set; }
        public CropVisualPalette VisualPalette { get; set; }
        public IrrigationCanalVisualTier CanalTier { get; set; }
        public bool IsFloodedBasin { get; set; }
        public float HealthNormalized { get; set; }
    }

    public sealed class AgriculturalBasinVisualData
    {
        public ushort SettlementId { get; init; }
        public int ActiveParcelsCount { get; set; }
        public float AverageCropHealth { get; set; }
        public CropVisualPalette DominantPalette { get; set; }
        public float BasinWaterCoverage { get; set; } // 0.0 to 1.0
    }
}
