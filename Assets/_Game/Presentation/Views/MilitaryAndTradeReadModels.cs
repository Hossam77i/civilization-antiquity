using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Simulation.Monuments;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Immutable projection of a military formation for army and battle inspection.
    /// </summary>
    public sealed class FormationReadModel
    {
        public uint FormationId { get; init; }
        public uint KingdomId { get; init; }
        public uint SettlementId { get; init; }
        public string Name { get; init; }
        public uint TotalHeadcount { get; init; }
        public uint EquippedWeaponsCount { get; init; }
        public float EquipmentRatio => TotalHeadcount > 0 ? (float)EquippedWeaponsCount / TotalHeadcount : 0f;
        public float Morale { get; init; }
        public float Fatigue { get; init; }
        public float CombatPower { get; init; }
        public bool IsFortified { get; init; }
    }

    /// <summary>
    /// Immutable projection of a trade route for trade network visualization.
    /// </summary>
    public sealed class TradeRouteReadModel
    {
        public uint RouteId { get; init; }
        public uint SourceNodeId { get; init; }
        public uint DestNodeId { get; init; }
        public float DistanceKm { get; init; }
        public string TransportModeName { get; init; }
        public float SpeedKmPerDay { get; init; }
        public float LossRiskPer100Km { get; init; }
        public float SecurityInsecurityFactor { get; init; }
        public float CapacityTonsPerMonth { get; init; }
    }

    /// <summary>
    /// Immutable projection of a monumental project or great wonder for construction management.
    /// </summary>
    public sealed class MonumentProjectReadModel
    {
        public uint ProjectId { get; init; }
        public string Name { get; init; }
        public MonumentCategory Category { get; init; }
        public string SpecificType { get; init; }
        public uint KingdomId { get; init; }
        public uint SettlementId { get; init; }
        public MonumentProjectPhase CurrentPhase { get; init; }
        public float PhaseProgress { get; init; }
        public float TotalProgress { get; init; }
        public float StructuralCondition { get; init; }
        public float StructuralQuality { get; init; }
        public float AllocatedBudgetDeben { get; init; }
        public float SpentBudgetDeben { get; init; }
        public bool IsWonder { get; init; }
        public int HistoricalLayersCount { get; init; }
        public EngineeringDiscipline RequiredEngineering { get; init; }
    }
}
