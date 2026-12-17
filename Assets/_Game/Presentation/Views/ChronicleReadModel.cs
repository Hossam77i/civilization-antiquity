using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.Simulation.History;
using Game.Time;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Immutable projection of a historical event record with causal links.
    /// </summary>
    public sealed class ChronicleEventReadModel
    {
        public uint RecordId { get; init; }
        public uint AntecedentRecordId { get; init; }
        public InternationalEventType EventType { get; init; }
        public uint PrimaryActorId { get; init; }
        public uint SecondaryActorId { get; init; }
        public ushort TerritoryId { get; init; }
        public HistoricalDate OccurrenceDate { get; init; }
        public byte SeverityTier { get; init; }
        public string NarrativeSummary { get; init; }
        public bool HasAntecedent => AntecedentRecordId > 0;
    }

    /// <summary>
    /// Immutable projection of an emergent macro-historical epoch.
    /// </summary>
    public sealed class MacroArcReadModel
    {
        public uint ArcId { get; init; }
        public MacroHistoricalArcType ArcType { get; init; }
        public uint PrimaryPolityId { get; init; }
        public uint PrimarySettlementId { get; init; }
        public HistoricalDate StartDate { get; init; }
        public HistoricalDate EndDate { get; init; }
        public float HistoricalSignificance { get; init; }
        public string NarrativeSummary { get; init; }
        public bool IsActive { get; init; }
        public IReadOnlyList<uint> MilestoneEventIds { get; init; }
    }
}
