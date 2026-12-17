using System;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// SimLOD Level 1: Regional knowledge aggregation.
    /// Summarizes knowledge prevalence, active holder counts, and local domain coverage within a territory.
    /// </summary>
    public readonly struct RegionalKnowledgeSummary
    {
        public readonly ushort TerritoryId;
        public readonly int TotalUniqueDefinitions;
        public readonly int TotalActiveHoldings;
        public readonly int IndividualHoldersCount;
        public readonly int InstitutionalHoldersCount;
        public readonly KnowledgeDomain DominantDomain;
        public readonly float AverageConfidence;
        public readonly float AveragePracticalMastery;
        public readonly int TotalCodifiedArtifacts;
        public readonly int NetworkNodeCount;
        public readonly float AverageTacitDepth;

        public RegionalKnowledgeSummary(
            ushort territoryId,
            int totalUniqueDefinitions,
            int totalActiveHoldings,
            int individualHoldersCount,
            int institutionalHoldersCount,
            KnowledgeDomain dominantDomain,
            float averageConfidence,
            float averagePracticalMastery,
            int totalCodifiedArtifacts = 0,
            int networkNodeCount = 0,
            float averageTacitDepth = 0.0f)
        {
            TerritoryId = territoryId;
            TotalUniqueDefinitions = Math.Max(0, totalUniqueDefinitions);
            TotalActiveHoldings = Math.Max(0, totalActiveHoldings);
            IndividualHoldersCount = Math.Max(0, individualHoldersCount);
            InstitutionalHoldersCount = Math.Max(0, institutionalHoldersCount);
            DominantDomain = dominantDomain;
            AverageConfidence = Math.Clamp(averageConfidence, 0.0f, 1.0f);
            AveragePracticalMastery = Math.Clamp(averagePracticalMastery, 0.0f, 1.0f);
            TotalCodifiedArtifacts = Math.Max(0, totalCodifiedArtifacts);
            NetworkNodeCount = Math.Max(0, networkNodeCount);
            AverageTacitDepth = Math.Clamp(averageTacitDepth, 0.0f, 1.0f);
        }

        public bool IsDomainPresent(KnowledgeDomain domain) => DominantDomain == domain;
    }

    /// <summary>
    /// SimLOD Level 2: Polity-scale knowledge aggregation.
    /// Evaluates kingdom-wide technical domain coverage, technology-supporting knowledge, and institutional archives.
    /// </summary>
    public readonly struct PolityKnowledgeSummary
    {
        public readonly uint KingdomId;
        public readonly int UniqueKnowledgeCount;
        public readonly int TotalHoldingsCount;
        public readonly int TechnologySupportingKnowledgeCount;
        public readonly ushort DomainCoverageMask; // Bitmask of active KnowledgeDomain entries
        public readonly uint LeadInstitutionId;
        public readonly float AverageCodificationLevel;
        public readonly int TotalCodifiedArtifacts;
        public readonly int NetworkEdgeCount;
        public readonly float AveragePracticalMastery;

        public PolityKnowledgeSummary(
            uint kingdomId,
            int uniqueKnowledgeCount,
            int totalHoldingsCount,
            int technologySupportingCount,
            ushort domainCoverageMask,
            uint leadInstitutionId,
            float averageCodification,
            int totalCodifiedArtifacts = 0,
            int networkEdgeCount = 0,
            float averagePracticalMastery = 0.0f)
        {
            KingdomId = kingdomId;
            UniqueKnowledgeCount = Math.Max(0, uniqueKnowledgeCount);
            TotalHoldingsCount = Math.Max(0, totalHoldingsCount);
            TechnologySupportingKnowledgeCount = Math.Max(0, technologySupportingCount);
            DomainCoverageMask = domainCoverageMask;
            LeadInstitutionId = leadInstitutionId;
            AverageCodificationLevel = Math.Clamp(averageCodification, 0.0f, 1.0f);
            TotalCodifiedArtifacts = Math.Max(0, totalCodifiedArtifacts);
            NetworkEdgeCount = Math.Max(0, networkEdgeCount);
            AveragePracticalMastery = Math.Clamp(averagePracticalMastery, 0.0f, 1.0f);
        }

        public bool IsDomainPresent(KnowledgeDomain domain) => (DomainCoverageMask & (ushort)(1 << (byte)domain)) != 0;
    }

    /// <summary>
    /// SimLOD Level 3: Civilization-wide knowledge prevalence.
    /// Summarizes macroeconomic knowledge density, global active definitions, and major technical centers.
    /// </summary>
    public readonly struct CivilizationKnowledgeSummary
    {
        public readonly int TotalActiveDefinitions;
        public readonly int TotalHoldingsAcrossCivilization;
        public readonly int TotalKnowledgeCenters;
        public readonly ushort GlobalDomainCoverageMask;
        public readonly KnowledgeDomain MostPrevalentDomain;
        public readonly float AverageCivilizationConfidence;
        public readonly int TotalCivilizationArtifacts;
        public readonly int TotalNetworkEdges;
        public readonly int ActiveTranslationsCount;

        public CivilizationKnowledgeSummary(
            int totalDefinitions,
            int totalHoldings,
            int totalCenters,
            ushort globalMask,
            KnowledgeDomain prevalentDomain,
            float avgConfidence,
            int totalCivilizationArtifacts = 0,
            int totalNetworkEdges = 0,
            int activeTranslationsCount = 0)
        {
            TotalActiveDefinitions = Math.Max(0, totalDefinitions);
            TotalHoldingsAcrossCivilization = Math.Max(0, totalHoldings);
            TotalKnowledgeCenters = Math.Max(0, totalCenters);
            GlobalDomainCoverageMask = globalMask;
            MostPrevalentDomain = prevalentDomain;
            AverageCivilizationConfidence = Math.Clamp(avgConfidence, 0.0f, 1.0f);
            TotalCivilizationArtifacts = Math.Max(0, totalCivilizationArtifacts);
            TotalNetworkEdges = Math.Max(0, totalNetworkEdges);
            ActiveTranslationsCount = Math.Max(0, activeTranslationsCount);
        }

        public bool IsDomainPresent(KnowledgeDomain domain) => (GlobalDomainCoverageMask & (ushort)(1 << (byte)domain)) != 0;
    }
}
