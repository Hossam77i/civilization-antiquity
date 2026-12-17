using System;
using Game.Presentation.Map;

namespace Game.Presentation.World.Destruction
{
    public sealed class DisasterImpactVisualData
    {
        public uint DisasterId { get; init; }
        public uint SettlementId { get; init; }
        public DisasterVisualType DisasterType { get; init; }
        public MapPoint2D CenterPosition { get; init; }
        public float ImpactRadiusMeters { get; init; }
        public byte SeverityTier { get; init; } // 1 to 4
        public DisasterRecoveryStage RecoveryStage { get; set; }
        public int DamagedStructuresCount { get; set; }
        public float RubbleCoveragePercentage { get; set; }
        public bool IsActiveCrisis { get; set; }
    }
}
