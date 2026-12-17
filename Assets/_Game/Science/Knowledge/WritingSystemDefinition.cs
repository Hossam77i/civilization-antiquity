using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Explicit definition of historical writing systems, script types, and notation constraints (Stage 2.1-C-G-C / C-G-E).
    /// Bounds quantitative parameterization, numeric notation, and diagrammatic fidelity.
    /// </summary>
    public sealed class WritingSystemDefinition
    {
        public uint WritingSystemId { get; init; }
        public WritingSystemType Type { get; init; }
        public string Name { get; init; }
        public float ExpressivePrecision { get; init; }
        public float NumericPrecision { get; init; }
        public float DiagrammaticCapability { get; init; }
        public HistoricalDate EarliestHistoricalDate { get; init; }
        public HistoricalDate LatestHistoricalDate { get; init; }

        public WritingSystemDefinition(
            uint writingSystemId,
            WritingSystemType type,
            string name,
            float expressivePrecision,
            float numericPrecision,
            float diagrammaticCapability,
            HistoricalDate earliestDate = default,
            HistoricalDate latestDate = default)
        {
            WritingSystemId = writingSystemId;
            Type = type;
            Name = name ?? type.ToString();
            ExpressivePrecision = Math.Clamp(expressivePrecision, 0.1f, 1.0f);
            NumericPrecision = Math.Clamp(numericPrecision, 0.1f, 1.0f);
            DiagrammaticCapability = Math.Clamp(diagrammaticCapability, 0.0f, 1.0f);
            EarliestHistoricalDate = earliestDate;
            LatestHistoricalDate = latestDate != default ? latestDate : new HistoricalDate(2100, 1, 1);
        }

        public bool IsAnachronisticFor(HistoricalDate currentDate, bool isSandboxMode = false)
        {
            if (isSandboxMode) return false;
            if (EarliestHistoricalDate == default) return false;
            return currentDate < EarliestHistoricalDate;
        }

        public static IReadOnlyList<WritingSystemDefinition> CreateStandardHistoricalWritingSystems()
        {
            return new List<WritingSystemDefinition>
            {
                new(1, WritingSystemType.EgyptianHieroglyphic, "Egyptian Hieroglyphic", 0.70f, 0.75f, 0.85f, new HistoricalDate(-3100, 1, 1)),
                new(2, WritingSystemType.EgyptianHieratic, "Egyptian Hieratic (Cursive)", 0.85f, 0.85f, 0.60f, new HistoricalDate(-3000, 1, 1)),
                new(3, WritingSystemType.MesopotamianCuneiform, "Mesopotamian Cuneiform", 0.88f, 0.90f, 0.40f, new HistoricalDate(-3200, 1, 1)),
                new(4, WritingSystemType.LinearA, "Linear A", 0.50f, 0.65f, 0.20f, new HistoricalDate(-1800, 1, 1)),
                new(5, WritingSystemType.LinearB, "Linear B", 0.65f, 0.75f, 0.25f, new HistoricalDate(-1450, 1, 1)),
                new(6, WritingSystemType.UgariticCuneiform, "Ugaritic Cuneiform Alphabet", 0.82f, 0.80f, 0.30f, new HistoricalDate(-1400, 1, 1)),
                new(7, WritingSystemType.PhoenicianAbjad, "Phoenician Abjad", 0.90f, 0.85f, 0.35f, new HistoricalDate(-1200, 1, 1)),
                new(8, WritingSystemType.ProtoSinaitic, "Proto-Sinaitic Script", 0.55f, 0.50f, 0.30f, new HistoricalDate(-1850, 1, 1)),
                new(9, WritingSystemType.ArchaicGreekAlphabet, "Archaic Greek Alphabet", 0.92f, 0.88f, 0.50f, new HistoricalDate(-800, 1, 1)),
                new(10, WritingSystemType.EgyptianDemotic, "Egyptian Demotic", 0.80f, 0.80f, 0.40f, new HistoricalDate(-650, 1, 1))
            };
        }
    }
}
