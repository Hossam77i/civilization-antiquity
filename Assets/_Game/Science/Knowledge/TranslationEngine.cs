using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Executes explicit translation operations between historical languages and writing systems (Stage 2.1-C-G-E).
    /// Models cultural friction, terminology gaps, conceptual mismatch, and quantitative distortion.
    /// Strictly maintains the invariant that translation does NOT create technology or grant mastery for free.
    /// </summary>
    public sealed class TranslationEngine
    {
        private readonly List<TranslationRecord> _translations = new(32);
        private readonly Dictionary<uint, TranslationRecord> _translationsById = new(32);
        private uint _nextTranslationId = 1;

        public IReadOnlyList<TranslationRecord> Translations => _translations;
        public uint NextTranslationId => _nextTranslationId;

        public TranslationEngine(uint initialId = 1)
        {
            _nextTranslationId = initialId;
        }

        public (CodifiedKnowledgeArtifact translatedArtifact, TranslationRecord record) Translate(
            uint newArtifactId,
            CodifiedKnowledgeArtifact sourceArtifact,
            LanguageDefinition sourceLang,
            LanguageDefinition targetLang,
            WritingSystemDefinition targetWritingSystem,
            CodificationMedium targetMedium,
            KnowledgeHolding translatorHolding,
            HistoricalDate translationDate,
            SimulationChronicle chronicle = null)
        {
            if (sourceArtifact == null) throw new ArgumentNullException(nameof(sourceArtifact));
            if (sourceLang == null) throw new ArgumentNullException(nameof(sourceLang));
            if (targetLang == null) throw new ArgumentNullException(nameof(targetLang));
            if (targetWritingSystem == null) throw new ArgumentNullException(nameof(targetWritingSystem));

            uint tId = _nextTranslationId++;

            if (chronicle != null)
            {
                chronicle.RecordEvent(
                    sourceArtifact.ArtifactId,
                    InternationalEventType.TranslationAttempted,
                    translatorHolding?.Holder.KingdomId ?? 1,
                    0,
                    (ushort)(translatorHolding?.Holder.SettlementId ?? 1),
                    translationDate,
                    1,
                    $"Translation initiated for artifact '{sourceArtifact.Title}' from {sourceLang.Name} into {targetLang.Name}.");
            }

            // 1. Linguistic similarity
            float similarity = sourceLang.CalculateLinguisticSimilarity(targetLang);

            // 2. Translator expertise factor
            float translatorExplicit = translatorHolding != null ? translatorHolding.ExplicitDepth : 0.40f;
            float translatorMastery = translatorHolding != null ? translatorHolding.PracticalMastery : 0.20f;
            float translatorFactor = Math.Clamp(translatorExplicit * 0.65f + (translatorHolding?.TheoreticalUnderstanding ?? 0.3f) * 0.35f, 0.15f, 1.0f);

            // 3. Terminology coverage
            float baseCoverage = similarity >= 0.75f ? 0.85f : 0.55f;
            float terminologyCoverage = Math.Clamp(baseCoverage * (0.5f + translatorExplicit * 0.5f), 0.20f, 0.98f);

            // 4. Conceptual compatibility
            float conceptualComp = similarity >= 0.75f ? 0.90f : 0.60f;

            // 5. Measurement system mismatch (higher when moving across distinct language families)
            float measurementMismatch = sourceLang.LanguageId == targetLang.LanguageId
                ? 0.0f
                : (sourceLang.Family == targetLang.Family ? 0.15f : 0.35f);

            // 6. Writing system constraint on precision
            float scriptFactor = targetWritingSystem.ExpressivePrecision;

            // 7. Composite translation fidelity
            float rawFidelity = (similarity * 0.25f +
                                 terminologyCoverage * 0.35f +
                                 conceptualComp * 0.20f +
                                 (1.0f - measurementMismatch) * 0.20f) * translatorFactor * scriptFactor;

            float fidelity = Math.Clamp(rawFidelity, 0.05f, 0.98f);

            // 8. Determine dominant friction type
            TranslationFrictionType dominantFriction = TranslationFrictionType.None;
            if (measurementMismatch > 0.30f)
                dominantFriction = TranslationFrictionType.MeasurementSystemMismatch;
            else if (terminologyCoverage < 0.60f)
                dominantFriction = TranslationFrictionType.TerminologyGap;
            else if (conceptualComp < 0.70f)
                dominantFriction = TranslationFrictionType.ConceptualModelMismatch;
            else if (scriptFactor < 0.70f)
                dominantFriction = TranslationFrictionType.WritingSystemConstraint;

            // 9. Generate notes on known limitations
            string limitations = string.Empty;
            if (dominantFriction == TranslationFrictionType.TerminologyGap)
                limitations = "Terminology gaps: several technical craft terms translated via approximation.";
            else if (dominantFriction == TranslationFrictionType.MeasurementSystemMismatch)
                limitations = "Measurement mismatch: ratios converted with rounding error across local weight units.";
            else if (dominantFriction == TranslationFrictionType.ConceptualModelMismatch)
                limitations = "Conceptual divergence: physical explanation translated through divergent cosmological model.";

            // 10. Construct translated CodifiedKnowledgeArtifact
            float translatedProcedural = Math.Clamp(sourceArtifact.ProceduralCompleteness * fidelity, 0.05f, 1.0f);
            float translatedMeasurement = Math.Clamp(sourceArtifact.MeasurementPrecision * (1.0f - measurementMismatch * 0.4f), 0.05f, 1.0f);
            float translatedDiagrammatic = Math.Clamp(sourceArtifact.DiagrammaticCompleteness * targetWritingSystem.DiagrammaticCapability, 0.0f, 1.0f);

            var translatedArtifact = new CodifiedKnowledgeArtifact(
                artifactId: newArtifactId,
                knowledgeId: sourceArtifact.KnowledgeId,
                creator: translatorHolding?.Holder ?? sourceArtifact.Creator,
                institutionId: translatorHolding?.Holder.HolderId ?? sourceArtifact.InstitutionId,
                creationDate: translationDate,
                languageId: targetLang.LanguageId,
                writingSystem: targetWritingSystem.Type,
                medium: targetMedium,
                domain: sourceArtifact.Domain,
                title: $"{sourceArtifact.Title} ({targetLang.Name} Translation)",
                summary: $"Translated from {sourceLang.Name}. Fidelity score: {fidelity:F2}.",
                abstractionLevel: sourceArtifact.AbstractionLevel,
                proceduralCompleteness: translatedProcedural,
                measurementPrecision: translatedMeasurement,
                diagrammaticCompleteness: translatedDiagrammatic,
                preservationQuality: 1.0f,
                knownLimitations: limitations,
                version: 1,
                parentArtifactId: sourceArtifact.ArtifactId,
                parentRecordId: tId,
                earliestDate: translationDate);

            // 11. Record translation record
            var record = new TranslationRecord(
                translationId: tId,
                sourceArtifactId: sourceArtifact.ArtifactId,
                translatedArtifactId: newArtifactId,
                sourceLanguageId: sourceLang.LanguageId,
                targetLanguageId: targetLang.LanguageId,
                sourceWritingSystem: sourceArtifact.WritingSystem,
                targetWritingSystem: targetWritingSystem.Type,
                translator: translatorHolding?.Holder ?? sourceArtifact.Creator,
                translatorExplicit: translatorExplicit,
                translatorMastery: translatorMastery,
                terminologyCoverage: terminologyCoverage,
                conceptualCompatibility: conceptualComp,
                measurementMismatch: measurementMismatch,
                fidelityScore: fidelity,
                dominantFriction: dominantFriction,
                translationDate: translationDate,
                limitationNotes: limitations,
                parentRecordId: sourceArtifact.ArtifactId);

            _translations.Add(record);
            _translationsById[tId] = record;

            if (chronicle != null)
            {
                var eventType = fidelity < 0.60f
                    ? InternationalEventType.TranslationImpairedByFriction
                    : InternationalEventType.TranslationCompleted;

                chronicle.RecordEvent(
                    sourceArtifact.ArtifactId,
                    eventType,
                    translatorHolding?.Holder.KingdomId ?? 1,
                    0,
                    (ushort)(translatorHolding?.Holder.SettlementId ?? 1),
                    translationDate,
                    fidelity < 0.60f ? (byte)2 : (byte)1,
                    $"Translation completed for '{sourceArtifact.Title}' into {targetLang.Name} with fidelity {fidelity:F2} (Friction: {dominantFriction}).");
            }

            return (translatedArtifact, record);
        }

        public void RegisterRecord(in TranslationRecord record)
        {
            _translations.Add(record);
            _translationsById[record.TranslationId] = record;
            if (record.TranslationId >= _nextTranslationId)
                _nextTranslationId = record.TranslationId + 1;
        }

        public void RestoreState(uint nextId, IEnumerable<TranslationRecord> records)
        {
            _nextTranslationId = Math.Max(1, nextId);
            _translations.Clear();
            _translationsById.Clear();

            if (records != null)
            {
                foreach (var r in records)
                    RegisterRecord(r);
            }
        }

        public void ClearAll()
        {
            _translations.Clear();
            _translationsById.Clear();
            _nextTranslationId = 1;
        }
    }
}
