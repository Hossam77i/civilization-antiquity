using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Explicit linguistic entity representing historical languages and writing systems (Stage 2.1-C-G-E).
    /// Used to calculate terminology friction, conceptual mismatch, and translation fidelity.
    /// </summary>
    public sealed class LanguageDefinition
    {
        public uint LanguageId { get; init; }
        public string LanguageTag { get; init; }
        public string Name { get; init; }
        public LanguageFamilyType Family { get; init; }
        public WritingSystemType StandardWritingSystem { get; init; }
        public HistoricalDate EarliestHistoricalDate { get; init; }
        public HistoricalDate LatestHistoricalDate { get; init; }

        public LanguageDefinition(
            uint languageId,
            string languageTag,
            string name,
            LanguageFamilyType family,
            WritingSystemType standardWritingSystem,
            HistoricalDate earliestDate = default,
            HistoricalDate latestDate = default)
        {
            LanguageId = languageId;
            LanguageTag = languageTag ?? $"lang.{languageId}";
            Name = name ?? LanguageTag;
            Family = family;
            StandardWritingSystem = standardWritingSystem;
            EarliestHistoricalDate = earliestDate;
            LatestHistoricalDate = latestDate != default ? latestDate : new HistoricalDate(2100, 1, 1);
        }

        public float CalculateLinguisticSimilarity(LanguageDefinition other)
        {
            if (other == null) return 0.2f;
            if (LanguageId == other.LanguageId) return 1.0f;
            if (Family == other.Family) return 0.75f;
            return 0.40f;
        }

        public bool IsAnachronisticFor(HistoricalDate currentDate, bool isSandboxMode = false)
        {
            if (isSandboxMode) return false;
            if (EarliestHistoricalDate == default) return false;
            return currentDate < EarliestHistoricalDate;
        }

        public static IReadOnlyList<LanguageDefinition> CreateStandardHistoricalLanguages()
        {
            return new List<LanguageDefinition>
            {
                new(1, "egyptian.ancient", "Ancient Egyptian", LanguageFamilyType.Afroasiatic, WritingSystemType.EgyptianHieratic, new HistoricalDate(-3100, 1, 1)),
                new(2, "akkadian.babylonian", "Akkadian (Babylonian)", LanguageFamilyType.Afroasiatic, WritingSystemType.MesopotamianCuneiform, new HistoricalDate(-2500, 1, 1)),
                new(3, "sumerian", "Sumerian", LanguageFamilyType.LanguageIsolate, WritingSystemType.MesopotamianCuneiform, new HistoricalDate(-3200, 1, 1)),
                new(4, "greek.mycenaean", "Mycenaean Greek", LanguageFamilyType.IndoEuropean, WritingSystemType.LinearB, new HistoricalDate(-1450, 1, 1)),
                new(5, "minoan", "Minoan", LanguageFamilyType.LanguageIsolate, WritingSystemType.LinearA, new HistoricalDate(-1800, 1, 1)),
                new(6, "hittite", "Hittite", LanguageFamilyType.IndoEuropean, WritingSystemType.MesopotamianCuneiform, new HistoricalDate(-1700, 1, 1)),
                new(7, "phoenician", "Phoenician", LanguageFamilyType.Afroasiatic, WritingSystemType.PhoenicianAbjad, new HistoricalDate(-1200, 1, 1)),
                new(8, "ugaritic", "Ugaritic", LanguageFamilyType.Afroasiatic, WritingSystemType.UgariticCuneiform, new HistoricalDate(-1400, 1, 1))
            };
        }
    }
}
