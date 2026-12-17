using System;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Immutable record of an explicit translation operation between languages and writing systems (Stage 2.1-C-G-E).
    /// Tracks epistemic fidelity, terminology friction, measurement mismatch, and conceptual compatibility.
    /// </summary>
    public readonly struct TranslationRecord : IEquatable<TranslationRecord>
    {
        public readonly uint TranslationId;
        public readonly uint SourceArtifactId;
        public readonly uint TranslatedArtifactId;
        public readonly uint SourceLanguageId;
        public readonly uint TargetLanguageId;
        public readonly WritingSystemType SourceWritingSystem;
        public readonly WritingSystemType TargetWritingSystem;
        public readonly KnowledgeHolderRef Translator;

        public readonly float TranslatorExplicitUnderstanding;
        public readonly float TranslatorPracticalMastery;
        public readonly float TerminologyCoverage;
        public readonly float ConceptualCompatibility;
        public readonly float MeasurementMismatch;
        public readonly float FidelityScore;
        public readonly TranslationFrictionType DominantFriction;
        public readonly string LimitationNotes;

        public readonly HistoricalDate TranslationDate;
        public readonly uint ParentRecordId;

        public TranslationRecord(
            uint translationId,
            uint sourceArtifactId,
            uint translatedArtifactId,
            uint sourceLanguageId,
            uint targetLanguageId,
            WritingSystemType sourceWritingSystem,
            WritingSystemType targetWritingSystem,
            KnowledgeHolderRef translator,
            float translatorExplicit,
            float translatorMastery,
            float terminologyCoverage,
            float conceptualCompatibility,
            float measurementMismatch,
            float fidelityScore,
            TranslationFrictionType dominantFriction,
            HistoricalDate translationDate,
            string limitationNotes = "",
            uint parentRecordId = 0)
        {
            TranslationId = translationId;
            SourceArtifactId = sourceArtifactId;
            TranslatedArtifactId = translatedArtifactId;
            SourceLanguageId = sourceLanguageId;
            TargetLanguageId = targetLanguageId;
            SourceWritingSystem = sourceWritingSystem;
            TargetWritingSystem = targetWritingSystem;
            Translator = translator;

            TranslatorExplicitUnderstanding = Math.Clamp(translatorExplicit, 0.0f, 1.0f);
            TranslatorPracticalMastery = Math.Clamp(translatorMastery, 0.0f, 1.0f);
            TerminologyCoverage = Math.Clamp(terminologyCoverage, 0.0f, 1.0f);
            ConceptualCompatibility = Math.Clamp(conceptualCompatibility, 0.0f, 1.0f);
            MeasurementMismatch = Math.Clamp(measurementMismatch, 0.0f, 1.0f);
            FidelityScore = Math.Clamp(fidelityScore, 0.01f, 1.0f);
            DominantFriction = dominantFriction;
            LimitationNotes = limitationNotes ?? string.Empty;

            TranslationDate = translationDate;
            ParentRecordId = parentRecordId;
        }

        public bool Equals(TranslationRecord other)
        {
            return TranslationId == other.TranslationId &&
                   SourceArtifactId == other.SourceArtifactId &&
                   TranslatedArtifactId == other.TranslatedArtifactId &&
                   SourceLanguageId == other.SourceLanguageId &&
                   TargetLanguageId == other.TargetLanguageId &&
                   MathF.Abs(FidelityScore - other.FidelityScore) < 0.001f;
        }

        public override bool Equals(object obj) => obj is TranslationRecord other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(TranslationId, SourceArtifactId, TranslatedArtifactId, SourceLanguageId, TargetLanguageId);

        public static bool operator ==(in TranslationRecord left, in TranslationRecord right) => left.Equals(right);
        public static bool operator !=(in TranslationRecord left, in TranslationRecord right) => !left.Equals(right);
    }
}
