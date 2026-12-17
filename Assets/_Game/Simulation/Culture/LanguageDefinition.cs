using System.Collections.Generic;

namespace Game.Simulation.Culture
{
    /// <summary>
    /// Represents a distinct historical language with family lineage, writing status, and prestige.
    /// Governs diplomatic comprehension, trade communication friction, and knowledge diffusion.
    /// </summary>
    public sealed class LanguageDefinition
    {
        public const uint MiddleEgyptianId = 1;
        public const uint LateEgyptianId = 2;
        public const uint ByblianPhoenicianId = 3;
        public const uint DiplomaticAkkadianId = 4;
        public const uint ShasuProtoCanaaniteId = 5;

        public uint LanguageId { get; init; }
        public string Name { get; init; }
        public LanguageFamily Family { get; init; }
        public WritingSystemType WritingSystem { get; init; }
        public float Prestige { get; init; } // 0.0 to 1.0 (elevates diplomatic prestige and chancery adoption)

        public LanguageDefinition(
            uint languageId,
            string name,
            LanguageFamily family,
            WritingSystemType writingSystem,
            float prestige)
        {
            LanguageId = languageId;
            Name = name;
            Family = family;
            WritingSystem = writingSystem;
            Prestige = prestige;
        }

        /// <summary>
        /// Calculates mutual linguistic intelligibility and communication compatibility between two languages.
        /// Returns 1.0 for identical languages, ~0.70 for sibling languages within the same family,
        /// and ~0.15 for unrelated linguistic families.
        /// </summary>
        public float CalculateIntelligibility(LanguageDefinition other)
        {
            if (other == null) return 0f;
            if (LanguageId == other.LanguageId) return 1.0f;
            if (Family == other.Family) return 0.70f;

            // Shared Semitic root affinity across Northwest Semitic and East Semitic (Akkadian)
            bool isSelfSemitic = Family == LanguageFamily.SemiticNorthwest || Family == LanguageFamily.SemiticEastAkkadian;
            bool isOtherSemitic = other.Family == LanguageFamily.SemiticNorthwest || other.Family == LanguageFamily.SemiticEastAkkadian;
            if (isSelfSemitic && isOtherSemitic) return 0.50f;

            return 0.15f;
        }

        public static List<LanguageDefinition> GetStandardHistoricalLanguages()
        {
            return new List<LanguageDefinition>(5)
            {
                new(
                    MiddleEgyptianId,
                    "Middle Egyptian (Classical)",
                    LanguageFamily.AfroasiaticEgyptian,
                    WritingSystemType.HieroglyphicLogographic,
                    prestige: 0.95f),

                new(
                    LateEgyptianId,
                    "Late Egyptian (Vernacular / Chancery)",
                    LanguageFamily.AfroasiaticEgyptian,
                    WritingSystemType.HieraticCursiveScript,
                    prestige: 0.85f),

                new(
                    ByblianPhoenicianId,
                    "Byblian Phoenician",
                    LanguageFamily.SemiticNorthwest,
                    WritingSystemType.ProtoSinaiticAlphabetic,
                    prestige: 0.75f),

                new(
                    DiplomaticAkkadianId,
                    "Diplomatic Akkadian (Amarna Cuneiform)",
                    LanguageFamily.SemiticEastAkkadian,
                    WritingSystemType.CuneiformSyllabic,
                    prestige: 0.90f),

                new(
                    ShasuProtoCanaaniteId,
                    "Shasu Pastoral Canaanite",
                    LanguageFamily.SemiticNorthwest,
                    WritingSystemType.NoneOralTradition,
                    prestige: 0.30f)
            };
        }
    }
}
