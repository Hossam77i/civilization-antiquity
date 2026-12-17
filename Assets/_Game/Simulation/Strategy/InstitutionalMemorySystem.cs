using System;
using System.Collections.Generic;
using Game.Simulation.Government;
using Game.Time;

namespace Game.Simulation.Strategy
{
    /// <summary>
    /// Permanent record of an administrative, economic, or military lesson preserved within state institutions.
    /// In accordance with core principles, state memory outlasts individual mortal rulers.
    /// </summary>
    public sealed class InstitutionalMemoryRecord
    {
        public uint RecordId { get; init; }
        public uint KingdomId { get; init; }
        public InstitutionCategory Category { get; init; }
        public HistoricalDate DateRecorded { get; init; }
        public string Topic { get; init; }
        public string Summary { get; init; }
        public bool WasSuccessful { get; init; }
        public float CapacityImpact { get; init; }

        public InstitutionalMemoryRecord(
            uint recordId,
            uint kingdomId,
            InstitutionCategory category,
            HistoricalDate date,
            string topic,
            string summary,
            bool wasSuccessful,
            float capacityImpact)
        {
            RecordId = recordId;
            KingdomId = kingdomId;
            Category = category;
            DateRecorded = date;
            Topic = topic ?? "Institutional Precedent";
            Summary = summary ?? string.Empty;
            WasSuccessful = wasSuccessful;
            CapacityImpact = capacityImpact;
        }
    }

    /// <summary>
    /// Manages persistent institutional memory across generations of chancelleries and bureaus.
    /// When succeeding rulers take the throne, active institutions preserve established traditions,
    /// lessons learned from past famines, and proven logistical protocols.
    /// </summary>
    public sealed class InstitutionalMemorySystem
    {
        private readonly List<InstitutionalMemoryRecord> _records = new(32);
        private uint _nextRecordId = 1;

        public IReadOnlyList<InstitutionalMemoryRecord> Records => _records;
        public uint NextRecordId { get => _nextRecordId; set => _nextRecordId = value; }

        public void RecordMemory(
            uint kingdomId,
            InstitutionCategory category,
            HistoricalDate date,
            string topic,
            string summary,
            bool wasSuccessful,
            float capacityImpact)
        {
            var record = new InstitutionalMemoryRecord(
                _nextRecordId++,
                kingdomId,
                category,
                date,
                topic,
                summary,
                wasSuccessful,
                capacityImpact
            );
            _records.Add(record);
        }

        public List<InstitutionalMemoryRecord> GetMemoriesForKingdom(uint kingdomId)
        {
            var list = new List<InstitutionalMemoryRecord>(8);
            for (int i = 0; i < _records.Count; i++)
            {
                if (_records[i].KingdomId == kingdomId)
                {
                    list.Add(_records[i]);
                }
            }
            return list;
        }

        /// <summary>
        /// Computes cumulative institutional wisdom bonus for a given administrative department.
        /// Reflects generational learning from both successful precedents and survived crises.
        /// </summary>
        public float CalculateInstitutionalWisdom(uint kingdomId, InstitutionCategory category)
        {
            float wisdom = 0f;
            for (int i = 0; i < _records.Count; i++)
            {
                var r = _records[i];
                if (r.KingdomId == kingdomId && r.Category == category)
                {
                    wisdom += r.CapacityImpact;
                }
            }
            return Math.Clamp(wisdom, -0.30f, 0.40f);
        }

        public void Clear() => _records.Clear();

        public void AddDirect(InstitutionalMemoryRecord record)
        {
            if (record != null) _records.Add(record);
        }
    }
}
