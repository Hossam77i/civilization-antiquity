using System;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Represents an explicit, material knowledge artifact (clay tablet, papyrus scroll, inscription, codex).
    /// Stores codified technical instructions, diagrams, mathematical proofs, or administrative procedures.
    /// Strictly references canonical KnowledgeDefinition without duplicating conceptual definitions.
    /// Stage 2.1-C-G-C Codified Knowledge.
    /// </summary>
    public sealed class CodifiedKnowledgeArtifact
    {
        public uint ArtifactId { get; init; }
        public uint KnowledgeId { get; init; }
        public KnowledgeHolderRef Creator { get; init; }
        public uint InstitutionId { get; init; }
        public HistoricalDate CreationDate { get; init; }

        public uint LanguageId { get; init; }
        public WritingSystemType WritingSystem { get; init; }
        public CodificationMedium Medium { get; init; }
        public KnowledgeDomain Domain { get; init; }

        public string Title { get; init; }
        public string Summary { get; init; }

        public float AbstractionLevel { get; private set; }
        public float ProceduralCompleteness { get; private set; }
        public float MeasurementPrecision { get; private set; }
        public float DiagrammaticCompleteness { get; private set; }
        public float PreservationQuality { get; private set; }

        public string KnownLimitations { get; private set; }
        public uint Version { get; private set; }
        public uint ParentArtifactId { get; init; }
        public uint ParentRecordId { get; init; }
        public HistoricalDate EarliestHistoricalDate { get; init; }

        public CodifiedKnowledgeArtifact(
            uint artifactId,
            uint knowledgeId,
            KnowledgeHolderRef creator,
            uint institutionId,
            HistoricalDate creationDate,
            uint languageId,
            WritingSystemType writingSystem,
            CodificationMedium medium,
            KnowledgeDomain domain,
            string title,
            string summary = "",
            float abstractionLevel = 0.5f,
            float proceduralCompleteness = 0.5f,
            float measurementPrecision = 0.5f,
            float diagrammaticCompleteness = 0.0f,
            float preservationQuality = 1.0f,
            string knownLimitations = "",
            uint version = 1,
            uint parentArtifactId = 0,
            uint parentRecordId = 0,
            HistoricalDate earliestDate = default)
        {
            ArtifactId = artifactId;
            KnowledgeId = knowledgeId;
            Creator = creator;
            InstitutionId = institutionId;
            CreationDate = creationDate;
            LanguageId = languageId;
            WritingSystem = writingSystem;
            Medium = medium;
            Domain = domain;
            Title = !string.IsNullOrEmpty(title) ? title : $"Artifact #{artifactId}";
            Summary = summary ?? string.Empty;

            AbstractionLevel = Math.Clamp(abstractionLevel, 0.0f, 1.0f);
            ProceduralCompleteness = Math.Clamp(proceduralCompleteness, 0.0f, 1.0f);
            MeasurementPrecision = Math.Clamp(measurementPrecision, 0.0f, 1.0f);
            DiagrammaticCompleteness = Math.Clamp(diagrammaticCompleteness, 0.0f, 1.0f);
            PreservationQuality = Math.Clamp(preservationQuality, 0.0f, 1.0f);

            KnownLimitations = knownLimitations ?? string.Empty;
            Version = Math.Max(1u, version);
            ParentArtifactId = parentArtifactId;
            ParentRecordId = parentRecordId;
            EarliestHistoricalDate = earliestDate != default ? earliestDate : creationDate;
        }

        /// <summary>
        /// Computes composite codification fidelity, reflecting how comprehensively
        /// the artifact communicates the practical and quantitative reality of the process.
        /// </summary>
        public float CalculateCompositeCodificationFidelity()
        {
            float baseScore = ProceduralCompleteness * 0.40f +
                              MeasurementPrecision * 0.30f +
                              DiagrammaticCompleteness * 0.20f +
                              AbstractionLevel * 0.10f;
            return Math.Clamp(baseScore * PreservationQuality, 0.0f, 1.0f);
        }

        public void DecayPreservation(float amount)
        {
            if (amount <= 0f) return;
            PreservationQuality = Math.Clamp(PreservationQuality - amount, 0.0f, 1.0f);
        }

        public void RestorePreservation(float amount)
        {
            if (amount <= 0f) return;
            PreservationQuality = Math.Clamp(PreservationQuality + amount, 0.0f, 1.0f);
        }

        public void UpdateCompleteness(float procedural, float measurement, float diagrammatic)
        {
            ProceduralCompleteness = Math.Clamp(procedural, 0.0f, 1.0f);
            MeasurementPrecision = Math.Clamp(measurement, 0.0f, 1.0f);
            DiagrammaticCompleteness = Math.Clamp(diagrammatic, 0.0f, 1.0f);
        }

        public void SetKnownLimitations(string limitations)
        {
            KnownLimitations = limitations ?? string.Empty;
        }

        public bool IsAnachronisticFor(HistoricalDate currentDate, bool isSandboxMode = false)
        {
            if (isSandboxMode) return false;
            if (EarliestHistoricalDate == default) return false;
            return currentDate < EarliestHistoricalDate;
        }
    }
}
