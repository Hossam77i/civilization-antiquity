using Game.Economy.Commerce;
using Game.Time;

namespace Game.Simulation.Culture
{
    /// <summary>
    /// Materialized cultural masterpiece, votive dedication, or architectural monument
    /// produced by workshops, artisans, or civic monument projects.
    /// Generates prestige, tourism attraction, and historical significance.
    /// </summary>
    public sealed class CulturalArtifact
    {
        public uint ArtifactId { get; init; }
        public uint WorkshopId { get; init; }
        public uint SettlementId { get; init; }
        public string Name { get; init; }
        public CulturalCategory Category { get; init; }
        public uint AssociatedElementId { get; init; }
        public float QualityScore { get; set; }           // 0.0 to 100.0 (artisan skill and material grade)
        public float HistoricalPrestige { get; set; }     // 0.0 to 100.0 (accrues over centuries)
        public CommodityType PhysicalMedium { get; init; } // e.g. CedarTimber, BronzeTools, LimestoneFlux, Gold
        public HistoricalDate CreationDate { get; init; }
        public bool IsMonumental { get; init; }

        public CulturalArtifact(
            uint artifactId,
            uint workshopId,
            uint settlementId,
            string name,
            CulturalCategory category,
            uint associatedElementId,
            float qualityScore,
            float historicalPrestige,
            CommodityType physicalMedium,
            HistoricalDate creationDate,
            bool isMonumental = false)
        {
            ArtifactId = artifactId;
            WorkshopId = workshopId;
            SettlementId = settlementId;
            Name = name;
            Category = category;
            AssociatedElementId = associatedElementId;
            QualityScore = qualityScore;
            HistoricalPrestige = historicalPrestige;
            PhysicalMedium = physicalMedium;
            CreationDate = creationDate;
            IsMonumental = isMonumental;
        }

        public void AgeCentury()
        {
            // Historical prestige steadily rises with venerable antiquity
            HistoricalPrestige += 5.0f;
        }
    }
}
