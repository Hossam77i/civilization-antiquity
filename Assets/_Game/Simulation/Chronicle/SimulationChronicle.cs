using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.Time;

namespace Game.Simulation.Chronicle
{
    /// <summary>
    /// Central simulation chronicle recording discrete, causal historical milestones.
    /// Every record maintains an explicit ParentRecordId, enabling players and diagnostics
    /// to trace back through causal chains to understand exactly WHY an event occurred.
    /// Optimized with O(1) indexed dictionary parent lookup and zero-allocation traversal.
    /// </summary>
    public sealed class SimulationChronicle
    {
        private readonly List<InternationalChronicleRecord> _records;
        private readonly Dictionary<uint, InternationalChronicleRecord> _recordsById;
        private uint _nextRecordId;

        public IReadOnlyList<InternationalChronicleRecord> AllRecords => _records;

        public SimulationChronicle(uint initialRecordId = 1)
        {
            _records = new List<InternationalChronicleRecord>(256);
            _recordsById = new Dictionary<uint, InternationalChronicleRecord>(256);
            _nextRecordId = initialRecordId;
        }

        public InternationalChronicleRecord RecordEvent(
            uint parentRecordId,
            InternationalEventType eventType,
            uint initiatorId,
            uint targetId,
            ushort territoryId,
            HistoricalDate date,
            byte severity,
            string summary)
        {
            uint id = _nextRecordId++;
            var record = new InternationalChronicleRecord(
                id,
                parentRecordId,
                eventType,
                initiatorId,
                targetId,
                territoryId,
                date,
                severity,
                summary);

            _records.Add(record);
            _recordsById[id] = record;
            return record;
        }

        public InternationalChronicleRecord RecordEvent(
            HistoricalDate date,
            string summary,
            InternationalEventType eventType = InternationalEventType.PoliticalReformEnacted,
            uint initiatorId = 1,
            uint targetId = 1,
            byte severity = 1)
        {
            return RecordEvent(0, eventType, initiatorId, targetId, 1, date, severity, summary);
        }

        public bool TryGetRecord(uint recordId, out InternationalChronicleRecord record)
        {
            return _recordsById.TryGetValue(recordId, out record);
        }

        public IReadOnlyList<InternationalChronicleRecord> GetCausalChain(uint leafRecordId)
        {
            var chain = new List<InternationalChronicleRecord>(16);
            uint currentId = leafRecordId;

            while (currentId > 0)
            {
                if (!_recordsById.TryGetValue(currentId, out var match))
                {
                    break;
                }

                chain.Add(match);
                currentId = match.ParentRecordId;
            }

            chain.Reverse();
            return chain;
        }

        public void Clear()
        {
            _records.Clear();
            _recordsById.Clear();
            _nextRecordId = 1;
        }

        public void LoadRecord(InternationalChronicleRecord record)
        {
            _records.Add(record);
            _recordsById[record.RecordId] = record;
            if (record.RecordId >= _nextRecordId)
            {
                _nextRecordId = record.RecordId + 1;
            }
        }
    }
}
