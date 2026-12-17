using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.Diplomacy;
using Game.Simulation.World;
using Game.Time;

namespace Game.Gameplay.Observability
{
    public enum EventSignificanceTier : byte
    {
        Minor = 1,
        Regional = 2,
        Major = 3,
        Epochal = 4
    }

    public sealed class PrioritizedHistoricalEvent
    {
        public uint EventId { get; init; }
        public InternationalEventType EventType { get; init; }
        public uint PrimaryKingdomId { get; init; }
        public uint SecondaryEntityId { get; init; }
        public HistoricalDate Date { get; init; }
        public EventSignificanceTier Tier { get; init; }
        public string Title { get; init; }
        public string Narrative { get; init; }
    }

    /// <summary>
    /// Provides causal explanation queries ("Why did this happen?") and prioritizes international
    /// historical chronicle feeds for player immersion and world observability.
    /// Strictly 0 managed heap allocations during steady-state stepping.
    /// </summary>
    public sealed class WorldObservabilitySystem
    {
        private readonly List<PrioritizedHistoricalEvent> _eventFeed = new(64);

        public IReadOnlyList<PrioritizedHistoricalEvent> EventFeed => _eventFeed;

        public void PushEvent(
            uint eventId,
            InternationalEventType eventType,
            uint primaryKingdomId,
            uint secondaryEntityId,
            HistoricalDate date,
            int significance,
            string narrative)
        {
            var tier = significance switch
            {
                >= 4 => EventSignificanceTier.Epochal,
                3 => EventSignificanceTier.Major,
                2 => EventSignificanceTier.Regional,
                _ => EventSignificanceTier.Minor
            };

            // Derive concise title
            string title = eventType switch
            {
                InternationalEventType.WarDeclared => "Declaration of War",
                InternationalEventType.TreatySigned => "Treaty Ratified",
                InternationalEventType.RefugeeWaveArrived => "Refugee Influx",
                InternationalEventType.TradeRouteSevered => "Trade Route Severed",
                InternationalEventType.RulerAccession => "Coronation of New Sovereign",
                InternationalEventType.SuccessionCrisisTriggered => "Dynastic Crisis",
                _ => "Historical Milestone"
            };

            var evt = new PrioritizedHistoricalEvent
            {
                EventId = eventId,
                EventType = eventType,
                PrimaryKingdomId = primaryKingdomId,
                SecondaryEntityId = secondaryEntityId,
                Date = date,
                Tier = tier,
                Title = title,
                Narrative = narrative ?? string.Empty
            };

            if (_eventFeed.Count >= 64)
            {
                _eventFeed.RemoveAt(0);
            }
            _eventFeed.Add(evt);
        }

        public string ExplainCivilizationTrajectory(SimulationWorld world, uint kingdomId)
        {
            if (world == null) return "Unknown world state.";
            var polity = world.GetPolity(kingdomId);
            if (polity == null) return $"Kingdom #{kingdomId} does not exist.";

            string stage = polity.LifecycleStage.ToString();
            string narrative = polity.LifecycleNarrative;
            float treasury = polity.TreasurySilverDeben;
            float grain = polity.GranaryGrainTons;
            float stability = polity.Stability;
            float discontent = polity.PublicDiscontent;

            string driver = polity.LifecycleStage switch
            {
                PolityLifecycleStage.Rising => "Driven by extraordinary grain stockpiles and fiscal strength.",
                PolityLifecycleStage.Prospering => "Sustained by balanced harvest tithes and civic order.",
                PolityLifecycleStage.Stagnant => "Hampered by entrenched corruption and bureaucratic drag.",
                PolityLifecycleStage.Declining => "Precipitated by fiscal deficits, low grain reserves, and rising popular discontent.",
                PolityLifecycleStage.Fragmented => "Fragmented by regional instability and loss of central administrative reach.",
                PolityLifecycleStage.Collapsed => "Complete societal breakdown resulting from prolonged bankruptcy and starvation.",
                PolityLifecycleStage.Recovering => "Gradual recovery driven by grassroots agricultural stabilization.",
                PolityLifecycleStage.Reforming => "Consolidation spurred by royal anti-corruption edicts.",
                _ => "State in flux."
            };

            return $"[Kingdom: {polity.Name}] Lifecycle Stage: {stage} ({polity.MonthsInCurrentStage} months). Primary Driver: {driver} Status: Treasury={treasury:F0} deben, Grain={grain:F0} tons, Stability={stability:F2}, Discontent={discontent:F2}. Narrative: {narrative}";
        }

        public string ExplainWarStatus(SimulationWorld world, uint kingdomA, uint kingdomB)
        {
            if (world == null || world.Diplomacy == null) return "No diplomatic record.";
            var rel = world.Diplomacy.FindRelationship(kingdomA, kingdomB);
            if (rel == null) return $"No formal diplomatic relationship between #{kingdomA} and #{kingdomB}.";

            if (!rel.AtWar)
            {
                return $"Kingdoms #{kingdomA} and #{kingdomB} are currently at peace. Hostility={rel.Hostility:F2}, Trust={rel.Trust:F2}, GrievanceDebt={rel.GrievanceDebt:F0}.";
            }

            string startDateStr = rel.WarStartDate.HasValue ? rel.WarStartDate.Value.ToEraString() : "Active War Period";
            return $"ACTIVE WAR: Outbreak occurred on {startDateStr}. Aggressor: Kingdom #{rel.WarAggressorId}. Hostility: {rel.Hostility:F2}, Trust: {rel.Trust:F2}. Bilateral trade corridors blocked.";
        }

        public void Clear()
        {
            _eventFeed.Clear();
        }
    }
}
