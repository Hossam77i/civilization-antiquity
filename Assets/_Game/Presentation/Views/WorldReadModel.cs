using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Immutable projection of global simulation state for high-level world overview.
    /// Strictly read-only. Never mutates simulation state.
    /// </summary>
    public sealed class WorldReadModel
    {
        public HistoricalDate CurrentDate { get; init; }
        public PresentationSeason Season { get; init; }
        public PresentationInundationPhase InundationPhase { get; init; }
        public uint TotalWorldSouls { get; init; }
        public float GlobalGrainStockTons { get; init; }
        public float GlobalTreasurySilverDeben { get; init; }
        public int ActivePolitiesCount { get; init; }
        public int ActiveWarsCount { get; init; }
        public int ActiveTradeRoutesCount { get; init; }
        public int ActiveOutbreaksCount { get; init; }
        public int ActiveMonumentsCount { get; init; }
        public IReadOnlyList<uint> ActiveKingdomIds { get; init; }
    }

    /// <summary>
    /// Immutable projection of a civilization polity / kingdom for the ruler dashboard.
    /// </summary>
    public sealed class PolityReadModel
    {
        public uint KingdomId { get; init; }
        public string Name { get; init; }
        public uint CapitalSettlementId { get; init; }
        public string CapitalSettlementName { get; init; }
        public float RoyalTreasurySilverDeben { get; init; }
        public float GranaryGrainTons { get; init; }
        public uint TotalPopulation { get; init; }

        // Sovereign Ruler State
        public string RulerName { get; init; }
        public int RulerAgeYears { get; init; }
        public float CompositeLegitimacy { get; init; }
        public float ExecutionCapability { get; init; }
        public float AdministrativeSkill { get; init; }
        public float MilitaryCompetence { get; init; }
        public float DiplomaticFinesse { get; init; }

        // Political State
        public float PoliticalStability { get; init; }
        public float AverageFactionLoyalty { get; init; }
        public bool IsInCivilWar { get; init; }
        public bool IsInRebellion { get; init; }
        public int FactionCount { get; init; }

        // Military & International
        public int FormationsCount { get; init; }
        public uint TotalArmedPersonnel { get; init; }
        public float AverageArmamentRatio { get; init; }
        public int ActiveTreatiesCount { get; init; }
        public int ActiveWarsCount { get; init; }
    }
}
