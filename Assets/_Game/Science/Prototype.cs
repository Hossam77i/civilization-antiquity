using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Science
{
    /// <summary>
    /// Physical experimental specimen or implementation constructed according to a technique (Tier 5).
    /// Evaluated for physical durability, tolerances, performance metrics, and defect rates.
    /// </summary>
    public sealed class Prototype
    {
        public uint PrototypeId { get; init; }
        public uint TechniqueId { get; init; }
        public string ArtifactDesignation { get; init; }
        public List<uint> CreatorAgentIds { get; }
        public uint InstitutionId { get; init; }
        public float PerformanceMetric { get; private set; }
        public ushort DefectCount { get; private set; }
        public ushort IterationCount { get; private set; }
        public PrototypeValidationState ValidationState { get; private set; }
        public HistoricalDate CreatedDate { get; init; }
        public List<string> MaterialComponentReferences { get; }

        public Prototype(
            uint prototypeId,
            uint techniqueId,
            string artifactDesignation,
            IReadOnlyCollection<uint> creatorAgentIds,
            uint institutionId,
            HistoricalDate createdDate,
            float initialPerformance = 0.50f,
            IReadOnlyCollection<string> materialReferences = null)
        {
            PrototypeId = prototypeId;
            TechniqueId = techniqueId;
            ArtifactDesignation = artifactDesignation ?? throw new ArgumentNullException(nameof(artifactDesignation));
            CreatorAgentIds = new List<uint>(creatorAgentIds ?? Array.Empty<uint>());
            InstitutionId = institutionId;
            CreatedDate = createdDate;
            PerformanceMetric = Math.Clamp(initialPerformance, 0.05f, 1.0f);
            DefectCount = 0;
            IterationCount = 1;
            ValidationState = PrototypeValidationState.Unvalidated;
            MaterialComponentReferences = new List<string>(materialReferences ?? Array.Empty<string>());
        }

        public void RecordTest(float measuredPerformance, bool hadDefect)
        {
            IterationCount++;
            if (hadDefect)
            {
                DefectCount++;
            }

            // Weighted rolling average of performance
            PerformanceMetric = PerformanceMetric * 0.7f + measuredPerformance * 0.3f;

            if (IterationCount >= 3 && ValidationState == PrototypeValidationState.Unvalidated)
            {
                ValidationState = PrototypeValidationState.InTesting;
            }

            if (IterationCount >= 5 && (float)DefectCount / IterationCount > 0.60f)
            {
                ValidationState = PrototypeValidationState.Defective;
            }
            else if (IterationCount >= 5 && (float)DefectCount / IterationCount < 0.25f && PerformanceMetric >= 0.70f)
            {
                ValidationState = PrototypeValidationState.Validated;
            }
        }

        public void SetValidationState(PrototypeValidationState state)
        {
            ValidationState = state;
        }
    }
}
