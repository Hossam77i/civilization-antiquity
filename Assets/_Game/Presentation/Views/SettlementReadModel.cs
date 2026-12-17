using System;
using System.Collections.Generic;
using Game.Economy.Commerce;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Immutable projection of a municipality or settlement for the city inspector.
    /// </summary>
    public sealed class SettlementReadModel
    {
        public uint SettlementId { get; init; }
        public uint KingdomId { get; init; }
        public ushort TerritoryId { get; init; }
        public string Name { get; init; }
        public SpecializationVisualType Specialization { get; init; }

        // Demographics
        public uint TotalPopulation { get; init; }
        public uint AdultLaborersCount { get; init; }
        public uint MasterCraftsmenCount { get; init; }
        public uint FarmersCount { get; init; }
        public uint GarrisonPersonnelCount { get; init; }

        // Public Health & Sanitation
        public float PublicHealthScore { get; init; }
        public float SanitationRating { get; init; }
        public int ActiveOutbreaksCount { get; init; }
        public bool IsQuarantined { get; init; }

        // Economy & Industry
        public float GranaryGrainStockTons { get; init; }
        public float GrainSpotPriceDeben { get; init; }
        public int ActiveWorkshopsCount { get; init; }
        public float TotalIndustrialOutputUnits { get; init; }

        // Civic & Projects
        public int ActiveProjectsCount { get; init; }
        public float AverageGrievance { get; init; }
        public float AverageSatisfaction { get; init; }
    }

    /// <summary>
    /// Commodity price and inventory snapshot within a market.
    /// </summary>
    public sealed class CommodityReadModel
    {
        public CommodityType Commodity { get; init; }
        public string CommodityName { get; init; }
        public float CurrentStock { get; init; }
        public float LastSpotPrice { get; init; }
        public float BaselinePrice { get; init; }
        public float DailySupply { get; init; }
        public float DailyDemand { get; init; }
        public float PriceRatio => BaselinePrice > 0f ? LastSpotPrice / BaselinePrice : 1.0f;
    }

    /// <summary>
    /// Immutable projection of a decentralized market for economic inspection.
    /// </summary>
    public sealed class MarketReadModel
    {
        public uint SettlementId { get; init; }
        public ushort TerritoryId { get; init; }
        public string Name { get; init; }
        public float TaxRate { get; init; }
        public float SecurityRisk { get; init; }
        public float StorageCapacityTons { get; init; }
        public IReadOnlyList<CommodityReadModel> Commodities { get; init; }
    }
}
