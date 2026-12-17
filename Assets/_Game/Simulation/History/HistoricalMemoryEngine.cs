using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Simulation.History
{
    /// <summary>
    /// Manages multi-perspective historical memory across individual, settlement, state, and cultural tiers.
    /// Captures subjective interpretations of identical historical events.
    /// Governs memory salience retention and generational decay.
    /// Allocation-free in steady-state execution.
    /// </summary>
    public sealed class HistoricalMemoryEngine
    {
        private readonly List<HistoricalMemoryRecord> _memories = new(64);
        private uint _nextMemoryId = 1;

        public IReadOnlyList<HistoricalMemoryRecord> Memories => _memories;
        public List<HistoricalMemoryRecord> MemoriesDirect => _memories;
        public uint NextMemoryId { get => _nextMemoryId; set => _nextMemoryId = value; }

        public void RestoreMemory(HistoricalMemoryRecord record)
        {
            if (record != null)
            {
                _memories.Add(record);
                if (record.MemoryId >= _nextMemoryId) _nextMemoryId = record.MemoryId + 1;
            }
        }

        public void Clear()
        {
            _memories.Clear();
            _nextMemoryId = 1;
        }

        public HistoricalMemoryRecord RecordMemory(
            uint originEventId,
            HistoricalDate date,
            uint settlementId,
            ushort territoryId,
            uint kingdomId,
            string perspectiveTitle,
            string narrative,
            float sentiment,
            float salience,
            HistoricalMemoryTier tier)
        {
            var memory = new HistoricalMemoryRecord(
                _nextMemoryId++,
                originEventId,
                date,
                settlementId,
                territoryId,
                kingdomId,
                perspectiveTitle,
                narrative,
                sentiment,
                salience,
                tier);

            _memories.Add(memory);
            return memory;
        }

        /// <summary>
        /// Records contrasting subjective interpretations of the same historical event
        /// (e.g. victor's triumph vs conquered subject's trauma).
        /// </summary>
        public void RecordDualPerspectiveMemory(
            uint originEventId,
            HistoricalDate date,
            uint settlementId,
            ushort territoryId,
            uint victorKingdomId,
            string victorNarrative,
            uint defeatedKingdomId,
            string defeatedNarrative)
        {
            // Victor's State Memory
            RecordMemory(
                originEventId,
                date,
                settlementId,
                territoryId,
                victorKingdomId,
                "Glorious Victory & Territorial Expansion",
                victorNarrative,
                sentiment: +0.85f,
                salience: 0.90f,
                tier: HistoricalMemoryTier.State);

            // Defeated's Communal Memory
            RecordMemory(
                originEventId,
                date,
                settlementId,
                territoryId,
                defeatedKingdomId,
                "Tragic Defeat & Foreign Occupation",
                defeatedNarrative,
                sentiment: -0.90f,
                salience: 0.95f,
                tier: HistoricalMemoryTier.Settlement);
        }

        public void StepMonthlySalienceDecay()
        {
            for (int i = 0; i < _memories.Count; i++)
            {
                // Uncommemorated memories gradually fade from public salience
                _memories[i].DecaySalience(0.002f);
            }
        }

        public void Commemorate(uint memoryId, float boost = 0.25f)
        {
            for (int i = 0; i < _memories.Count; i++)
            {
                if (_memories[i].MemoryId == memoryId)
                {
                    _memories[i].Commemorate(boost);
                    break;
                }
            }
        }
    }
}
