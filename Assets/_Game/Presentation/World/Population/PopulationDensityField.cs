using System;
using Game.Presentation.Map;

namespace Game.Presentation.World.Population
{
    public sealed class SettlementCrowdDensityData
    {
        public uint SettlementId { get; init; }
        public uint TotalSouls { get; set; }
        public CrowdDensityTier DensityTier { get; set; }
        public DiurnalActivityCycle CurrentActivityCycle { get; set; }
        public float MarketBustleFactor { get; set; } // 0.0 to 1.0
        public float FieldLaborDensity { get; set; } // 0.0 to 1.0
        public float WorkshopLaborDensity { get; set; } // 0.0 to 1.0
        public float HarborBustleFactor { get; set; } // 0.0 to 1.0
        public float EpidemicSuppressionFactor { get; set; } // Drops crowd activity during disease/quarantine

        // Aggregated Occupational Distribution
        public float FarmerRatio { get; set; }
        public float ArtisanRatio { get; set; }
        public float MerchantRatio { get; set; }
        public float GarrisonRatio { get; set; }
    }
}
