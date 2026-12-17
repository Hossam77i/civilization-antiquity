#nullable enable
using System;

namespace Game.Simulation.Campaign
{
    /// <summary>
    /// Master configuration tuning parameters for the Grand Campaign Simulation Engine.
    /// </summary>
    public sealed class CampaignConfiguration
    {
        public SimLodLevel DefaultSimLod { get; set; } = SimLodLevel.MicroDaily;
        public bool EnableCrossDomainCascades { get; set; } = true;
        public float CascadeDampingFactor { get; set; } = 0.85f;
        public float CrisisContagionBaseRate { get; set; } = 0.04f;
        public int MaxChronicleDagNodes { get; set; } = 10000;
        public CheckpointCadence AutoCheckpointCadence { get; set; } = CheckpointCadence.Decadal;
        public int ConservationAuditIntervalDays { get; set; } = 30;
        public bool EnableAdaptiveSimLod { get; set; } = true;

        public static CampaignConfiguration Default => new();
    }
}
