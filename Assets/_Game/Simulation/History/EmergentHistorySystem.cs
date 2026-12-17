using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Simulation.Culture;
using Game.Simulation.Diplomacy;
using Game.Simulation.Government;
using Game.Simulation.Health;
using Game.Simulation.Engines;
using Game.Simulation.Military;
using Game.Simulation.Politics;
using Game.Simulation.Population;
using Game.Simulation.Trade;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.History
{
    /// <summary>
    /// Master coordinator for Emergent History, Causal World Continuity, and Simulation Validation.
    /// Integrates 6 focused architectural sub-engines without forming a monolithic God Object.
    /// Operates with 0 bytes of managed heap allocations in steady-state execution.
    /// </summary>
    public sealed class EmergentHistorySystem
    {
        private readonly List<MacroHistoricalArc> _arcs = new(32);
        private uint _nextArcId = 1;

        // Sub-Engines
        public HistoricalSignificanceEngine Significance { get; } = new();
        public EmergentMacroEventEngine MacroEvents { get; } = new();
        public HistoricalMemoryEngine Memory { get; } = new();
        public MacroMigrationEngine Migration { get; } = new();
        public ConservationAuditEngine Conservation { get; } = new();
        public CausalWorldNarrator Narrator { get; } = new();

        #region Public Accessors

        public IReadOnlyList<MacroHistoricalArc> Arcs => _arcs;
        public List<MacroHistoricalArc> ArcsDirect => _arcs;
        public uint NextArcId { get => _nextArcId; set => _nextArcId = value; }

        public void RestoreArc(MacroHistoricalArc arc)
        {
            if (arc != null)
            {
                _arcs.Add(arc);
                if (arc.ArcId >= _nextArcId) _nextArcId = arc.ArcId + 1;
            }
        }

        public void ClearAll()
        {
            _arcs.Clear();
            _nextArcId = 1;
            Memory.Clear();
            Migration.Clear();
            MacroEvents.Clear();
        }

        #endregion

        #region Simulation Steps

        /// <summary>
        /// Daily step: continuous physical migration transit and active flow progression.
        /// Zero allocations.
        /// </summary>
        public void StepDaily(
            HistoricalDate currentDate,
            Dictionary<uint, SettlementState> settlements,
            CultureEngine culture,
            HealthEngine health,
            SimulationChronicle chronicle)
        {
            Migration.StepDailyTransit(settlements, culture, health, chronicle, currentDate);
        }

        /// <summary>
        /// Weekly step: famine detection, food shortage radicalization, and economic stress checks.
        /// Zero allocations.
        /// </summary>
        public void StepWeekly(
            HistoricalDate currentDate,
            Dictionary<uint, SettlementState> settlements,
            Dictionary<uint, MarketState> markets,
            PoliticsEngine politics,
            SimulationChronicle chronicle)
        {
            MacroEvents.StepWeeklyFamineEvaluation(
                settlements,
                markets,
                politics,
                Migration,
                chronicle,
                currentDate);
        }

        /// <summary>
        /// Monthly step: historical memory salience decay and collective commemoration.
        /// Zero allocations.
        /// </summary>
        public void StepMonthly(
            HistoricalDate currentDate,
            SimulationChronicle chronicle)
        {
            Memory.StepMonthlySalienceDecay();
        }

        /// <summary>
        /// Annual step: evaluates macro-civilizational states (Golden Ages, Dark Ages, Imperial Transformations).
        /// Zero allocations.
        /// </summary>
        public void StepAnnual(
            HistoricalDate currentDate,
            Dictionary<uint, PolityState> polities,
            PoliticsEngine politics,
            CultureEngine culture,
            DiplomacyEngine diplomacy,
            SimulationChronicle chronicle)
        {
            MacroEvents.StepAnnualMacroEvaluation(
                polities,
                politics,
                culture,
                diplomacy,
                _arcs,
                chronicle,
                currentDate);
        }

        #endregion
    }
}
