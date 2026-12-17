using System;
using Game.Presentation.Map;
using Game.Simulation.Military;
using Game.Time;

namespace Game.Presentation.World.Military
{
    public sealed class FormationVisualDescriptor
    {
        public uint FormationId { get; init; }
        public uint KingdomId { get; init; }
        public uint SettlementId { get; set; }
        public string Name { get; init; }
        public FormationType FormationType { get; init; }
        public MilitaryBranch Branch { get; init; }
        public uint TotalHeadcount { get; set; }
        public float CombatPower { get; set; }
        public FormationVisualStance Stance { get; set; }
        public MapPoint2D Position { get; set; }
        public string BannerStyleKey { get; init; }
        public bool IsFortifiedCamp { get; set; }
    }

    public sealed class BattlefieldMarkerData
    {
        public uint BattleRecordId { get; init; }
        public MapPoint2D Position { get; init; }
        public HistoricalDate BattleDate { get; init; }
        public string Summary { get; init; }
        public uint TotalCasualties { get; init; }
        public BattlefieldOutcomeVisual Outcome { get; init; }
    }
}
