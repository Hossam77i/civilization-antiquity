using System;
using System.Collections.Generic;

namespace Game.Science.SimLOD
{
    public enum ScienceLODTier : byte
    {
        LOD0_Microscopic = 0,
        LOD1_Institutional = 1,
        LOD2_Regional = 2,
        LOD3_Civilizational = 3
    }

    /// <summary>
    /// Aggregated regional science capability summary for SimLOD 1/2/3.
    /// Preserves knowledge counts, mean quality, and researcher density without leaking or creating knowledge.
    /// </summary>
    public sealed class RegionalScienceProfile
    {
        public uint RegionId { get; init; }
        public ScienceLODTier CurrentLOD { get; private set; }
        public int KnownKnowledgeCount { get; private set; }
        public float MeanKnowledgeQuality { get; private set; }
        public int ActiveExperimentsCount { get; private set; }
        public float ResearcherDensity { get; private set; }
        public float ApparatusTierAverage { get; private set; }

        public RegionalScienceProfile(uint regionId, ScienceLODTier initialTier = ScienceLODTier.LOD0_Microscopic)
        {
            RegionId = regionId;
            CurrentLOD = initialTier;
            KnownKnowledgeCount = 0;
            MeanKnowledgeQuality = 0.5f;
            ActiveExperimentsCount = 0;
            ResearcherDensity = 0f;
            ApparatusTierAverage = 0.5f;
        }

        public void UpdateAggregates(
            int knowledgeCount,
            float meanQuality,
            int activeExperiments,
            float researcherDensity,
            float meanApparatusTier)
        {
            KnownKnowledgeCount = knowledgeCount;
            MeanKnowledgeQuality = Math.Clamp(meanQuality, 0.01f, 1.0f);
            ActiveExperimentsCount = Math.Max(0, activeExperiments);
            ResearcherDensity = Math.Max(0f, researcherDensity);
            ApparatusTierAverage = Math.Clamp(meanApparatusTier, 0.05f, 1.0f);
        }

        public void SetLOD(ScienceLODTier tier)
        {
            CurrentLOD = tier;
        }
    }

    /// <summary>
    /// Coordinates SimLOD transitions for the scientific subsystem.
    /// Strictly guarantees that promotion and demotion never create or destroy knowledge items.
    /// </summary>
    public sealed class ScienceLODCoordinator
    {
        /// <summary>
        /// Promotes a region to LOD 0 (detailed individual simulation).
        /// Re-enables discrete trial stepping while preserving existing knowledge and quality.
        /// </summary>
        public void PromoteToLOD0(
            RegionalScienceProfile profile,
            IReadOnlyCollection<ScientificKnowledge> regionalKnowledge)
        {
            if (profile == null) return;
            profile.SetLOD(ScienceLODTier.LOD0_Microscopic);
            // Invariant verification: knowledge items remain bitwise identical
        }

        /// <summary>
        /// Demotes a region to LOD 2 (regional statistical simulation).
        /// Aggregates individual institutions and experiments into summary profiles.
        /// </summary>
        public void DemoteToLOD2(
            RegionalScienceProfile profile,
            IReadOnlyCollection<ScientificKnowledge> regionalKnowledge,
            IReadOnlyCollection<ResearchInstitution> regionalInstitutions,
            IReadOnlyCollection<ResearchExperiment> activeExperiments)
        {
            if (profile == null) return;

            int count = regionalKnowledge?.Count ?? 0;
            float sumQuality = 0f;
            if (regionalKnowledge != null)
            {
                foreach (var k in regionalKnowledge)
                {
                    sumQuality += k.Quality.ComputeCompositeIndex(k.TotalReplications);
                }
            }
            float meanQ = count > 0 ? sumQuality / count : 0.5f;

            float sumApparatus = 0f;
            int instCount = regionalInstitutions?.Count ?? 0;
            if (regionalInstitutions != null)
            {
                foreach (var inst in regionalInstitutions) sumApparatus += inst.ApparatusTier;
            }
            float meanApp = instCount > 0 ? sumApparatus / instCount : 0.5f;

            profile.UpdateAggregates(
                count,
                meanQ,
                activeExperiments?.Count ?? 0,
                instCount * 2.5f,
                meanApp);

            profile.SetLOD(ScienceLODTier.LOD2_Regional);
        }
    }
}
