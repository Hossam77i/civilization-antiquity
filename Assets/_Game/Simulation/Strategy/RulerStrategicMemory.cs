using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Simulation.Strategy
{
    /// <summary>
    /// Individual strategic deed, decree, or crisis weathered by a mortal ruler.
    /// </summary>
    public sealed class RulerDeedRecord
    {
        public uint DeedId { get; init; }
        public uint RulerId { get; init; }
        public HistoricalDate Date { get; init; }
        public StrategicDomain Domain { get; init; }
        public string Title { get; init; }
        public string Narrative { get; init; }
        public float LegitimacyDelta { get; init; }
        public bool IsGlorious { get; init; }

        public RulerDeedRecord(
            uint deedId,
            uint rulerId,
            HistoricalDate date,
            StrategicDomain domain,
            string title,
            string narrative,
            float legitimacyDelta,
            bool isGlorious = true)
        {
            DeedId = deedId;
            RulerId = rulerId;
            Date = date;
            Domain = domain;
            Title = title ?? "Sovereign Act";
            Narrative = narrative ?? string.Empty;
            LegitimacyDelta = legitimacyDelta;
            IsGlorious = isGlorious;
        }
    }

    /// <summary>
    /// Tracks the lifetime strategic decision history and reputational legacy of reigning and past monarchs.
    /// Informs faction respect, dynastic stability, and succession inheritance.
    /// </summary>
    public sealed class RulerStrategicMemory
    {
        private readonly List<RulerDeedRecord> _deeds = new(32);
        private uint _nextDeedId = 1;

        public IReadOnlyList<RulerDeedRecord> Deeds => _deeds;
        public uint NextDeedId { get => _nextDeedId; set => _nextDeedId = value; }

        public void RecordDeed(
            uint rulerId,
            HistoricalDate date,
            StrategicDomain domain,
            string title,
            string narrative,
            float legitimacyDelta,
            bool isGlorious = true)
        {
            var deed = new RulerDeedRecord(
                _nextDeedId++,
                rulerId,
                date,
                domain,
                title,
                narrative,
                legitimacyDelta,
                isGlorious
            );
            _deeds.Add(deed);
        }

        public List<RulerDeedRecord> GetDeedsForRuler(uint rulerId)
        {
            var list = new List<RulerDeedRecord>(8);
            for (int i = 0; i < _deeds.Count; i++)
            {
                if (_deeds[i].RulerId == rulerId)
                {
                    list.Add(_deeds[i]);
                }
            }
            return list;
        }

        /// <summary>
        /// Calculates dynastic succession inheritance bonus based on the predecessor's cumulative strategic glory.
        /// </summary>
        public float CalculateDynasticInheritanceModifier(uint predecessorRulerId)
        {
            float bonus = 0f;
            for (int i = 0; i < _deeds.Count; i++)
            {
                if (_deeds[i].RulerId == predecessorRulerId)
                {
                    bonus += _deeds[i].LegitimacyDelta;
                }
            }
            return Math.Clamp(bonus, -0.40f, 0.40f);
        }

        public void Clear() => _deeds.Clear();

        public void AddDirect(RulerDeedRecord deed)
        {
            if (deed != null) _deeds.Add(deed);
        }
    }
}
