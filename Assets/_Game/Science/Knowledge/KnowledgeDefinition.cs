using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Canonical scientific or technical knowledge definition entity.
    /// Represents the immutable truth/concept/technique definition; actual possession across
    /// people, workshops, and institutions is tracked via KnowledgeHolding instances.
    /// Invariant: 1 KnowledgeDefinition + N KnowledgeHoldings.
    /// </summary>
    public sealed class KnowledgeDefinition
    {
        private readonly List<uint> _supportedTechnologyIds = new(4);
        private readonly List<uint> _competingKnowledgeIds = new(2);
        private readonly List<KnowledgeDependency> _dependencies = new(4);

        public uint KnowledgeId { get; init; }
        public string CanonicalTag { get; init; }
        public string Name { get; init; }
        public string Description { get; init; }
        public KnowledgeDomain Domain { get; init; }
        public KnowledgeForm Form { get; init; }
        public KnowledgeMaturity Maturity { get; private set; }
        public EpistemicOntologyTier EpistemicTier { get; private set; }
        public KnowledgeSubject Subject { get; init; }
        public QualityVector Quality { get; private set; }
        public float Confidence { get; private set; }
        public KnowledgeProvenance Provenance { get; init; }
        public KnowledgeLineage Lineage { get; init; }

        public IReadOnlyList<KnowledgeDependency> Dependencies => _dependencies;
        public IReadOnlyList<uint> SupportedTechnologyIds => _supportedTechnologyIds;
        public IReadOnlyList<uint> CompetingKnowledgeIds => _competingKnowledgeIds;
        public KnowledgeApplicationCategory Applications { get; init; }

        public HistoricalDate EarliestHistoricalDate { get; init; }
        public HistoricalDate LatestHistoricalDate { get; init; }

        public uint Version { get; private set; }
        public uint PredecessorKnowledgeId { get; init; }
        public uint SupersededByKnowledgeId { get; private set; }
        public string EquivalenceSignature { get; init; }

        // Metadata fields prepared for future language/cultural (C-G-E) and secrecy (C-G-F) systems
        public uint LanguageId { get; init; }
        public uint ScriptId { get; init; }
        public uint TerminologySetId { get; init; }
        public KnowledgeAccessPolicy AccessPolicy { get; private set; }

        public KnowledgeDefinition(
            uint knowledgeId,
            string canonicalTag,
            string name,
            string description,
            KnowledgeDomain domain,
            KnowledgeForm form,
            KnowledgeMaturity maturity,
            EpistemicOntologyTier epistemicTier,
            in KnowledgeSubject subject,
            in QualityVector quality,
            float confidence,
            in KnowledgeProvenance provenance,
            in KnowledgeLineage lineage,
            IEnumerable<KnowledgeDependency> dependencies = null,
            IEnumerable<uint> supportedTechnologyIds = null,
            KnowledgeApplicationCategory applications = KnowledgeApplicationCategory.Research,
            HistoricalDate earliestDate = default,
            HistoricalDate latestDate = default,
            uint version = 1,
            uint predecessorId = 0,
            uint supersededById = 0,
            IEnumerable<uint> competingKnowledgeIds = null,
            string equivalenceSignature = "",
            uint languageId = 0,
            uint scriptId = 0,
            uint terminologySetId = 0,
            KnowledgeAccessPolicy accessPolicy = KnowledgeAccessPolicy.Open)
        {
            KnowledgeId = knowledgeId;
            CanonicalTag = canonicalTag ?? $"knowledge.{domain}.{knowledgeId}";
            Name = name ?? CanonicalTag;
            Description = description ?? string.Empty;
            Domain = domain;
            Form = form;
            Maturity = maturity;
            EpistemicTier = epistemicTier;
            Subject = subject;
            Quality = quality;
            Confidence = Math.Clamp(confidence, 0.05f, 1.0f);
            Provenance = provenance;
            Lineage = lineage;
            Applications = applications;

            EarliestHistoricalDate = earliestDate;
            LatestHistoricalDate = latestDate != default ? latestDate : new HistoricalDate(2100, 1, 1);

            Version = Math.Max(1u, version);
            PredecessorKnowledgeId = predecessorId;
            SupersededByKnowledgeId = supersededById;

            EquivalenceSignature = !string.IsNullOrEmpty(equivalenceSignature)
                ? equivalenceSignature
                : $"{Domain}:{Form}:{Subject.GenerateSubjectSignature()}";

            LanguageId = languageId;
            ScriptId = scriptId;
            TerminologySetId = terminologySetId;
            AccessPolicy = accessPolicy;

            if (dependencies != null)
                _dependencies.AddRange(dependencies);

            if (supportedTechnologyIds != null)
                _supportedTechnologyIds.AddRange(supportedTechnologyIds);

            if (competingKnowledgeIds != null)
                _competingKnowledgeIds.AddRange(competingKnowledgeIds);
        }

        public bool IsFunctionallyEquivalentTo(KnowledgeDefinition other)
        {
            if (other == null) return false;
            if (KnowledgeId == other.KnowledgeId) return true;

            return string.Equals(EquivalenceSignature, other.EquivalenceSignature, StringComparison.OrdinalIgnoreCase);
        }

        public bool IsAnachronisticFor(HistoricalDate currentDate, bool isSandboxMode = false)
        {
            if (isSandboxMode) return false;
            if (EarliestHistoricalDate == default) return false;

            return currentDate < EarliestHistoricalDate;
        }

        public void LinkSupportedTechnology(uint technologyId)
        {
            if (technologyId > 0 && !_supportedTechnologyIds.Contains(technologyId))
            {
                _supportedTechnologyIds.Add(technologyId);
            }
        }

        public void AddDependency(in KnowledgeDependency dependency)
        {
            _dependencies.Add(dependency);
        }

        public void AdvanceMaturity(KnowledgeMaturity newMaturity)
        {
            if (newMaturity > Maturity)
            {
                Maturity = newMaturity;
            }
        }

        public void AdvanceEpistemicTier(EpistemicOntologyTier newTier)
        {
            if (newTier > EpistemicTier)
            {
                EpistemicTier = newTier;
            }
        }

        public void UpdateQualityAndConfidence(in QualityVector newQuality, float newConfidence)
        {
            Quality = newQuality;
            Confidence = Math.Clamp(newConfidence, 0.05f, 1.0f);
        }

        public void SupersedeWith(uint newerKnowledgeId)
        {
            SupersededByKnowledgeId = newerKnowledgeId;
        }

        public void SetAccessPolicy(KnowledgeAccessPolicy policy)
        {
            AccessPolicy = policy;
        }

        public bool HasApplication(KnowledgeApplicationCategory app) => (Applications & app) != 0;

        /// <summary>
        /// Evaluates whether all prerequisite knowledge dependencies are satisfied by a given set of available knowledge IDs.
        /// Accounts for alternative prerequisite paths via AlternativeGroupId.
        /// </summary>
        public bool AreDependenciesSatisfiedBy(IEnumerable<uint> availableKnowledgeIds)
        {
            if (_dependencies.Count == 0) return true;
            if (availableKnowledgeIds == null) return false;

            var availableSet = new HashSet<uint>(availableKnowledgeIds);

            // Group alternative dependencies
            var alternativeGroups = new Dictionary<uint, bool>();

            for (int i = 0; i < _dependencies.Count; i++)
            {
                var dep = _dependencies[i];
                bool isTargetAvailable = availableSet.Contains(dep.TargetKnowledgeId);

                if (dep.DependencyType == KnowledgeDependencyType.DirectRequired || dep.AlternativeGroupId == 0)
                {
                    if (!isTargetAvailable) return false;
                }
                else if (dep.DependencyType == KnowledgeDependencyType.AlternativePath)
                {
                    uint gId = dep.AlternativeGroupId;
                    if (!alternativeGroups.ContainsKey(gId))
                        alternativeGroups[gId] = false;

                    if (isTargetAvailable)
                        alternativeGroups[gId] = true;
                }
            }

            foreach (var kvp in alternativeGroups)
            {
                if (!kvp.Value) return false; // At least one dependency in the alternative group must be satisfied
            }

            return true;
        }
    }
}
