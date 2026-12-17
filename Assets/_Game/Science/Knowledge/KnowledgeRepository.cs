using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Master coordinator and authoritative repository for Stage 2.1-C-G-A Knowledge Representation.
    /// Manages the canonical KnowledgeDefinition entities and multi-holder KnowledgeHoldings.
    /// Strictly maintains the invariant: 1 KnowledgeDefinition + N KnowledgeHoldings.
    /// Does NOT perform knowledge diffusion, transfer, or transmission (deferred to C-G-B..I).
    /// </summary>
    public sealed class KnowledgeRepository
    {
        private readonly List<KnowledgeDefinition> _definitions = new(64);
        private readonly Dictionary<uint, KnowledgeDefinition> _definitionsById = new(64);

        private readonly List<KnowledgeHolding> _holdings = new(128);
        private readonly Dictionary<uint, KnowledgeHolding> _holdingsById = new(128);

        // Indexed lookups for O(1) query performance
        private readonly Dictionary<(byte HolderType, uint HolderId), List<KnowledgeHolding>> _holdingsByHolder = new(64);
        private readonly Dictionary<uint, List<KnowledgeHolding>> _holdingsByKnowledgeId = new(64);
        private readonly Dictionary<(byte HolderType, uint HolderId, uint KnowledgeId), KnowledgeHolding> _holdingsByExactKey = new(128);

        // Stage 2.1-C-G-C Codified Knowledge Artifacts
        private readonly List<CodifiedKnowledgeArtifact> _artifacts = new(64);
        private readonly Dictionary<uint, CodifiedKnowledgeArtifact> _artifactsById = new(64);
        private readonly Dictionary<uint, List<CodifiedKnowledgeArtifact>> _artifactsByKnowledgeId = new(64);
        private readonly Dictionary<(byte HolderType, uint HolderId), List<CodifiedKnowledgeArtifact>> _artifactsByHolder = new(64);

        // Stage 2.1-C-G-E Language & Script Registries
        private readonly Dictionary<uint, LanguageDefinition> _languagesById = new(16);
        private readonly Dictionary<string, LanguageDefinition> _languagesByTag = new(16, StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<WritingSystemType, WritingSystemDefinition> _writingSystemsByType = new(16);

        private uint _nextKnowledgeId;
        private uint _nextHoldingId;
        private uint _nextArtifactId;

        public IReadOnlyList<KnowledgeDefinition> Definitions => _definitions;
        public IReadOnlyList<KnowledgeHolding> Holdings => _holdings;
        public IReadOnlyList<CodifiedKnowledgeArtifact> Artifacts => _artifacts;
        public IReadOnlyList<TranslationRecord> Translations => Translation.Translations;

        public KnowledgeNetworkGraph Network { get; } = new();
        public TranslationEngine Translation { get; } = new();
        public KnowledgeDiffusionEngine Diffusion { get; } = new();
        public KnowledgeLifecycleEngine Lifecycle { get; } = new();

        public uint NextKnowledgeId => _nextKnowledgeId;
        public uint NextHoldingId => _nextHoldingId;
        public uint NextArtifactId => _nextArtifactId;
        public uint NextTranslationId => Translation.NextTranslationId;

        public KnowledgeRepository(uint initialKnowledgeId = 1, uint initialHoldingId = 1, uint initialArtifactId = 1)
        {
            _nextKnowledgeId = initialKnowledgeId;
            _nextHoldingId = initialHoldingId;
            _nextArtifactId = initialArtifactId;

            // Seed standard historical languages and scripts
            var standardLanguages = LanguageDefinition.CreateStandardHistoricalLanguages();
            for (int i = 0; i < standardLanguages.Count; i++)
            {
                var lang = standardLanguages[i];
                _languagesById[lang.LanguageId] = lang;
                _languagesByTag[lang.LanguageTag] = lang;
            }

            var standardScripts = WritingSystemDefinition.CreateStandardHistoricalWritingSystems();
            for (int i = 0; i < standardScripts.Count; i++)
            {
                var ws = standardScripts[i];
                _writingSystemsByType[ws.Type] = ws;
            }
        }

        #region 1. Knowledge Definition Management

        public void RegisterDefinition(KnowledgeDefinition definition, SimulationChronicle chronicle = null)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));

            if (_definitionsById.ContainsKey(definition.KnowledgeId))
            {
                // Update existing definition
                _definitionsById[definition.KnowledgeId] = definition;
                int idx = _definitions.FindIndex(d => d.KnowledgeId == definition.KnowledgeId);
                if (idx >= 0) _definitions[idx] = definition;
                return;
            }

            _definitions.Add(definition);
            _definitionsById[definition.KnowledgeId] = definition;

            if (definition.KnowledgeId >= _nextKnowledgeId)
                _nextKnowledgeId = definition.KnowledgeId + 1;

            if (chronicle != null)
            {
                chronicle.RecordEvent(
                    definition.Provenance.ParentRecordId,
                    InternationalEventType.KnowledgeRecordCreated,
                    definition.Provenance.OriginKingdomId,
                    0,
                    (ushort)definition.Provenance.OriginSettlementId,
                    definition.Provenance.DiscoveryDate,
                    1,
                    $"Knowledge definition '{definition.Name}' [{definition.CanonicalTag}] registered in domain '{definition.Domain}'.");
            }
        }

        public bool TryGetDefinition(uint knowledgeId, out KnowledgeDefinition definition)
        {
            return _definitionsById.TryGetValue(knowledgeId, out definition);
        }

        public KnowledgeDefinition GetDefinition(uint knowledgeId)
        {
            if (_definitionsById.TryGetValue(knowledgeId, out var def))
                return def;
            throw new KeyNotFoundException($"KnowledgeDefinition with ID #{knowledgeId} not found.");
        }

        public void UpdateDefinitionFromEvidence(uint knowledgeId, in QualityVector evidenceQuality, float evidenceConfidence)
        {
            var def = GetDefinition(knowledgeId);
            var blendedQuality = def.Quality.Blend(evidenceQuality, 0.5f);
            float blendedConfidence = (def.Confidence + evidenceConfidence) * 0.5f;
            def.UpdateQualityAndConfidence(blendedQuality, blendedConfidence);
        }

        public static KnowledgeMaturity DeriveMaturityFromEvidence(int replicationsCount, int distinctInstitutionsCount, bool isValidated, bool isStandardized)
        {
            if (isStandardized && isValidated && replicationsCount >= 5)
                return KnowledgeMaturity.Standardized;
            if (isValidated)
                return KnowledgeMaturity.Validated;
            if (replicationsCount >= 2)
                return KnowledgeMaturity.Replicated;
            if (replicationsCount == 1 || distinctInstitutionsCount >= 1)
                return KnowledgeMaturity.Supported;
            return KnowledgeMaturity.Hypothesized;
        }

        public bool ContainsDefinition(uint knowledgeId) => _definitionsById.ContainsKey(knowledgeId);

        /// <summary>
        /// Derives a formal canonical knowledge definition from experimental evidence and observations.
        /// </summary>
        public KnowledgeDefinition CreateDerivedKnowledgeFromEvidence(
            KnowledgeDomain domain,
            KnowledgeForm form,
            string canonicalTag,
            string name,
            string description,
            in KnowledgeSubject subject,
            in QualityVector quality,
            float confidence,
            in KnowledgeProvenance provenance,
            in KnowledgeLineage lineage,
            IEnumerable<KnowledgeDependency> dependencies = null,
            IEnumerable<uint> supportedTechnologyIds = null,
            KnowledgeApplicationCategory applications = KnowledgeApplicationCategory.Research,
            HistoricalDate earliestDate = default,
            SimulationChronicle chronicle = null)
        {
            uint kId = _nextKnowledgeId++;

            var def = new KnowledgeDefinition(
                knowledgeId: kId,
                canonicalTag: canonicalTag,
                name: name,
                description: description,
                domain: domain,
                form: form,
                maturity: KnowledgeMaturity.Validated,
                epistemicTier: EpistemicOntologyTier.ScientificKnowledge,
                subject: subject,
                quality: quality,
                confidence: confidence,
                provenance: provenance,
                lineage: lineage,
                dependencies: dependencies,
                supportedTechnologyIds: supportedTechnologyIds,
                applications: applications,
                earliestDate: earliestDate != default ? earliestDate : provenance.DiscoveryDate);

            RegisterDefinition(def, chronicle);

            if (chronicle != null)
            {
                chronicle.RecordEvent(
                    provenance.ParentRecordId,
                    InternationalEventType.KnowledgeDerivedFromEvidence,
                    provenance.OriginKingdomId,
                    0,
                    (ushort)provenance.OriginSettlementId,
                    provenance.DiscoveryDate,
                    2,
                    $"Derived scientific knowledge '{def.Name}' synthesized from experimental evidence (Experiment #{lineage.ExperimentId}).");
            }

            return def;
        }

        /// <summary>
        /// Creates a new historical version of an existing knowledge definition, preserving full causal lineage.
        /// </summary>
        public KnowledgeDefinition CreateNewVersion(
            KnowledgeDefinition predecessor,
            string updatedDescription,
            in QualityVector updatedQuality,
            float updatedConfidence,
            HistoricalDate versionDate,
            SimulationChronicle chronicle = null)
        {
            if (predecessor == null) throw new ArgumentNullException(nameof(predecessor));

            uint kId = _nextKnowledgeId++;
            uint newVersion = predecessor.Version + 1;

            var newLineage = new KnowledgeLineage(
                predecessor.Lineage.ProblemId,
                predecessor.Lineage.CandidateId,
                predecessor.Lineage.ExperimentId,
                predecessor.Lineage.ObservationId,
                predecessor.Lineage.ReplicationId,
                predecessor.Lineage.ValidationRecordId,
                predecessor.Lineage.ValidatedProcessId,
                predecessor.Lineage.StandardProcessId,
                predecessor.Lineage.TechnologyId,
                predecessorKnowledgeId: predecessor.KnowledgeId);

            var newDef = new KnowledgeDefinition(
                knowledgeId: kId,
                canonicalTag: $"{predecessor.CanonicalTag}.v{newVersion}",
                name: $"{predecessor.Name} (v{newVersion})",
                description: updatedDescription ?? predecessor.Description,
                domain: predecessor.Domain,
                form: predecessor.Form,
                maturity: predecessor.Maturity,
                epistemicTier: predecessor.EpistemicTier,
                subject: predecessor.Subject,
                quality: updatedQuality,
                confidence: updatedConfidence,
                provenance: predecessor.Provenance,
                lineage: newLineage,
                dependencies: predecessor.Dependencies,
                supportedTechnologyIds: predecessor.SupportedTechnologyIds,
                applications: predecessor.Applications,
                earliestDate: predecessor.EarliestHistoricalDate,
                latestDate: predecessor.LatestHistoricalDate,
                version: newVersion,
                predecessorId: predecessor.KnowledgeId,
                equivalenceSignature: predecessor.EquivalenceSignature);

            predecessor.SupersedeWith(kId);
            RegisterDefinition(newDef, chronicle);

            if (chronicle != null)
            {
                chronicle.RecordEvent(
                    predecessor.KnowledgeId,
                    InternationalEventType.KnowledgeVersionCreated,
                    predecessor.Provenance.OriginKingdomId,
                    0,
                    (ushort)predecessor.Provenance.OriginSettlementId,
                    versionDate,
                    1,
                    $"Knowledge record '{predecessor.Name}' updated to v{newVersion} (#{kId}). Predecessor superseded.");
            }

            return newDef;
        }

        #endregion

        #region 2. Knowledge Holding Management (Multi-Holder Invariant)

        public void RegisterHolding(KnowledgeHolding holding, SimulationChronicle chronicle = null)
        {
            if (holding == null) throw new ArgumentNullException(nameof(holding));

            var exactKey = ((byte)holding.Holder.HolderType, holding.Holder.HolderId, holding.KnowledgeId);
            if (_holdingsByExactKey.TryGetValue(exactKey, out var existing))
            {
                // Update existing holding in-place
                existing.SetAccessLevel(holding.AccessLevel);
                existing.UpdateMastery(holding.PracticalMastery, holding.TheoreticalUnderstanding);
                existing.UpdateDepths(holding.TacitDepth, holding.ExplicitDepth, holding.CodificationLevel);
                existing.UpdateConfidence(holding.Confidence);
                existing.SetCondition(holding.Condition);
                existing.SetActive(holding.IsActive);
                return;
            }

            _holdings.Add(holding);
            _holdingsById[holding.HoldingId] = holding;
            _holdingsByExactKey[exactKey] = holding;

            var holderKey = ((byte)holding.Holder.HolderType, holding.Holder.HolderId);
            if (!_holdingsByHolder.TryGetValue(holderKey, out var holderList))
            {
                holderList = new List<KnowledgeHolding>(8);
                _holdingsByHolder[holderKey] = holderList;
            }
            holderList.Add(holding);

            if (!_holdingsByKnowledgeId.TryGetValue(holding.KnowledgeId, out var kList))
            {
                kList = new List<KnowledgeHolding>(8);
                _holdingsByKnowledgeId[holding.KnowledgeId] = kList;
            }
            kList.Add(holding);

            if (holding.HoldingId >= _nextHoldingId)
                _nextHoldingId = holding.HoldingId + 1;

            if (chronicle != null)
            {
                chronicle.RecordEvent(
                    holding.KnowledgeId,
                    InternationalEventType.KnowledgeHoldingCreated,
                    holding.Holder.KingdomId,
                    0,
                    (ushort)holding.Holder.SettlementId,
                    holding.AcquisitionDate,
                    1,
                    $"Holder {holding.Holder.HolderType} #{holding.Holder.HolderId} acquired knowledge holding for #{holding.KnowledgeId} (Access: {holding.AccessLevel}).");
            }
        }

        public KnowledgeHolding CreateHolding(
            uint knowledgeId,
            in KnowledgeHolderRef holder,
            HistoricalDate acquisitionDate,
            KnowledgeAccessLevel accessLevel = KnowledgeAccessLevel.Understood,
            float confidence = 0.50f,
            float practicalMastery = 0.0f,
            float theoreticalUnderstanding = 0.50f,
            float codificationLevel = 0.20f,
            float tacitDepth = 0.30f,
            float explicitDepth = 0.20f,
            SimulationChronicle chronicle = null)
        {
            uint hId = _nextHoldingId++;
            var holding = new KnowledgeHolding(
                holdingId: hId,
                knowledgeId: knowledgeId,
                holder: holder,
                acquisitionDate: acquisitionDate,
                accessLevel: accessLevel,
                confidence: confidence,
                practicalMastery: practicalMastery,
                theoreticalUnderstanding: theoreticalUnderstanding,
                codificationLevel: codificationLevel,
                tacitDepth: tacitDepth,
                explicitDepth: explicitDepth);

            RegisterHolding(holding, chronicle);
            return holding;
        }

        public bool HasHolding(KnowledgeHolderType type, uint holderId, uint knowledgeId)
        {
            return _holdingsByExactKey.ContainsKey(((byte)type, holderId, knowledgeId));
        }

        public bool TryGetHolding(KnowledgeHolderType type, uint holderId, uint knowledgeId, out KnowledgeHolding holding)
        {
            return _holdingsByExactKey.TryGetValue(((byte)type, holderId, knowledgeId), out holding);
        }

        public bool TryGetHolding(KnowledgeHolderRef holder, uint knowledgeId, out KnowledgeHolding holding)
        {
            return TryGetHolding(holder.HolderType, holder.HolderId, knowledgeId, out holding);
        }

        public bool TryGetHolding(uint holdingId, out KnowledgeHolding holding)
        {
            return _holdingsById.TryGetValue(holdingId, out holding);
        }

        public KnowledgeHolding GetHolding(uint holdingId)
        {
            if (_holdingsById.TryGetValue(holdingId, out var h)) return h;
            throw new KeyNotFoundException($"KnowledgeHolding with ID #{holdingId} not found.");
        }

        public IReadOnlyList<KnowledgeHolding> GetHoldingsForHolder(KnowledgeHolderType type, uint holderId)
        {
            if (_holdingsByHolder.TryGetValue(((byte)type, holderId), out var list))
                return list;
            return Array.Empty<KnowledgeHolding>();
        }

        public IReadOnlyList<KnowledgeHolding> GetHoldingsForKnowledge(uint knowledgeId)
        {
            if (_holdingsByKnowledgeId.TryGetValue(knowledgeId, out var list))
                return list;
            return Array.Empty<KnowledgeHolding>();
        }

        #endregion

        #region 3. Knowledge Relationships & Boundary Integrity

        public bool AreFunctionallyEquivalent(uint knowledgeIdA, uint knowledgeIdB)
        {
            if (knowledgeIdA == knowledgeIdB) return true;
            if (!TryGetDefinition(knowledgeIdA, out var defA) || !TryGetDefinition(knowledgeIdB, out var defB))
                return false;

            return defA.IsFunctionallyEquivalentTo(defB);
        }

        public void LinkTechnology(uint knowledgeId, uint technologyId, SimulationChronicle chronicle = null)
        {
            if (TryGetDefinition(knowledgeId, out var def))
            {
                def.LinkSupportedTechnology(technologyId);

                if (chronicle != null)
                {
                    chronicle.RecordEvent(
                        knowledgeId,
                        InternationalEventType.KnowledgeTechnologyLinkCreated,
                        def.Provenance.OriginKingdomId,
                        0,
                        (ushort)def.Provenance.OriginSettlementId,
                        def.Provenance.DiscoveryDate,
                        1,
                        $"Knowledge #{knowledgeId} linked as prerequisite for Technology #{technologyId}.");
                }
            }
        }

        public bool ValidateHistoricalAvailability(KnowledgeDefinition def, HistoricalDate currentDate, bool isSandboxMode = false)
        {
            if (def == null) return false;
            return !def.IsAnachronisticFor(currentDate, isSandboxMode);
        }

        #endregion

        #region 3.1 Tacit Expertise Advancement (Stage 2.1-C-G-B)

        public void AdvanceHoldingPractice(
            uint holdingId,
            float amount,
            int trials = 1,
            SimulationChronicle chronicle = null,
            HistoricalDate currentDate = default)
        {
            var holding = GetHolding(holdingId);
            holding.AdvancePracticalExperience(amount, trials);
            if (currentDate != default)
                holding.RecordPractice(currentDate);

            if (chronicle != null)
            {
                chronicle.RecordEvent(
                    holding.KnowledgeId,
                    InternationalEventType.ExpertiseGainedFromPractice,
                    holding.Holder.KingdomId,
                    0,
                    (ushort)holding.Holder.SettlementId,
                    currentDate,
                    1,
                    $"Holder {holding.Holder.HolderType} #{holding.Holder.HolderId} gained practical mastery (+{amount:F2}) on #{holding.KnowledgeId}. Current mastery: {holding.PracticalMastery:F2}.");
            }
        }

        public void AdvanceHoldingResearch(
            uint holdingId,
            float amount,
            SimulationChronicle chronicle = null,
            HistoricalDate currentDate = default)
        {
            var holding = GetHolding(holdingId);
            holding.AdvanceTheoreticalStudy(amount);
            if (currentDate != default)
                holding.RecordVerification(currentDate);

            if (chronicle != null)
            {
                chronicle.RecordEvent(
                    holding.KnowledgeId,
                    InternationalEventType.ExpertiseGainedFromResearch,
                    holding.Holder.KingdomId,
                    0,
                    (ushort)holding.Holder.SettlementId,
                    currentDate,
                    1,
                    $"Holder {holding.Holder.HolderType} #{holding.Holder.HolderId} advanced theoretical understanding (+{amount:F2}) on #{holding.KnowledgeId}. Current understanding: {holding.TheoreticalUnderstanding:F2}.");
            }
        }

        #endregion

        #region 3.2 Codified Knowledge Artifacts (Stage 2.1-C-G-C)

        public void RegisterArtifact(CodifiedKnowledgeArtifact artifact, SimulationChronicle chronicle = null)
        {
            if (artifact == null) throw new ArgumentNullException(nameof(artifact));

            if (_artifactsById.ContainsKey(artifact.ArtifactId))
            {
                _artifactsById[artifact.ArtifactId] = artifact;
                int idx = _artifacts.FindIndex(a => a.ArtifactId == artifact.ArtifactId);
                if (idx >= 0) _artifacts[idx] = artifact;
                return;
            }

            _artifacts.Add(artifact);
            _artifactsById[artifact.ArtifactId] = artifact;

            if (!_artifactsByKnowledgeId.TryGetValue(artifact.KnowledgeId, out var kList))
            {
                kList = new List<CodifiedKnowledgeArtifact>(4);
                _artifactsByKnowledgeId[artifact.KnowledgeId] = kList;
            }
            kList.Add(artifact);

            var holderKey = ((byte)artifact.Creator.HolderType, artifact.Creator.HolderId);
            if (!_artifactsByHolder.TryGetValue(holderKey, out var hList))
            {
                hList = new List<CodifiedKnowledgeArtifact>(4);
                _artifactsByHolder[holderKey] = hList;
            }
            hList.Add(artifact);

            if (artifact.ArtifactId >= _nextArtifactId)
                _nextArtifactId = artifact.ArtifactId + 1;

            if (chronicle != null)
            {
                chronicle.RecordEvent(
                    artifact.ArtifactId,
                    InternationalEventType.CodifiedArtifactCreated,
                    artifact.Creator.KingdomId,
                    0,
                    (ushort)artifact.Creator.SettlementId,
                    artifact.CreationDate,
                    1,
                    $"Codified artifact '{artifact.Title}' created using {artifact.Medium} with {artifact.WritingSystem}.");
            }
        }

        public CodifiedKnowledgeArtifact CreateArtifact(
            uint knowledgeId,
            KnowledgeHolderRef creator,
            uint institutionId,
            HistoricalDate creationDate,
            uint languageId,
            WritingSystemType writingSystem,
            CodificationMedium medium,
            string title,
            string summary = "",
            float abstractionLevel = 0.5f,
            float proceduralCompleteness = 0.5f,
            float measurementPrecision = 0.5f,
            float diagrammaticCompleteness = 0.0f,
            string knownLimitations = "",
            uint version = 1,
            uint parentArtifactId = 0,
            SimulationChronicle chronicle = null)
        {
            var def = GetDefinition(knowledgeId);
            uint artId = _nextArtifactId++;

            var artifact = new CodifiedKnowledgeArtifact(
                artifactId: artId,
                knowledgeId: knowledgeId,
                creator: creator,
                institutionId: institutionId,
                creationDate: creationDate,
                languageId: languageId,
                writingSystem: writingSystem,
                medium: medium,
                domain: def.Domain,
                title: title,
                summary: summary,
                abstractionLevel: abstractionLevel,
                proceduralCompleteness: proceduralCompleteness,
                measurementPrecision: measurementPrecision,
                diagrammaticCompleteness: diagrammaticCompleteness,
                preservationQuality: 1.0f,
                knownLimitations: knownLimitations,
                version: version,
                parentArtifactId: parentArtifactId,
                parentRecordId: def.Provenance.ParentRecordId,
                earliestDate: def.EarliestHistoricalDate);

            RegisterArtifact(artifact, chronicle);
            return artifact;
        }

        public bool TryGetArtifact(uint artifactId, out CodifiedKnowledgeArtifact artifact) =>
            _artifactsById.TryGetValue(artifactId, out artifact);

        public CodifiedKnowledgeArtifact GetArtifact(uint artifactId)
        {
            if (_artifactsById.TryGetValue(artifactId, out var art)) return art;
            throw new KeyNotFoundException($"CodifiedKnowledgeArtifact with ID #{artifactId} not found.");
        }

        public IReadOnlyList<CodifiedKnowledgeArtifact> GetArtifactsForKnowledge(uint knowledgeId) =>
            _artifactsByKnowledgeId.TryGetValue(knowledgeId, out var list) ? list : Array.Empty<CodifiedKnowledgeArtifact>();

        public IReadOnlyList<CodifiedKnowledgeArtifact> GetArtifactsForHolder(KnowledgeHolderType holderType, uint holderId) =>
            _artifactsByHolder.TryGetValue(((byte)holderType, holderId), out var list) ? list : Array.Empty<CodifiedKnowledgeArtifact>();

        #endregion

        #region 3.3 Language & Script Registries (Stage 2.1-C-G-E)

        public LanguageDefinition GetLanguage(uint languageId) =>
            _languagesById.TryGetValue(languageId, out var l) ? l : null;

        public LanguageDefinition GetLanguage(string languageTag) =>
            !string.IsNullOrEmpty(languageTag) && _languagesByTag.TryGetValue(languageTag, out var l) ? l : null;

        public WritingSystemDefinition GetWritingSystem(WritingSystemType type) =>
            _writingSystemsByType.TryGetValue(type, out var ws) ? ws : null;

        public void RegisterLanguage(LanguageDefinition lang)
        {
            if (lang == null) return;
            _languagesById[lang.LanguageId] = lang;
            _languagesByTag[lang.LanguageTag] = lang;
        }

        public void RegisterWritingSystem(WritingSystemDefinition ws)
        {
            if (ws == null) return;
            _writingSystemsByType[ws.Type] = ws;
        }

        #endregion

        #region 3.4 Translation System (Stage 2.1-C-G-E)

        public (CodifiedKnowledgeArtifact translatedArtifact, TranslationRecord record) TranslateArtifact(
            uint sourceArtifactId,
            uint targetLanguageId,
            WritingSystemType targetWritingSystem,
            CodificationMedium targetMedium,
            uint translatorHoldingId,
            HistoricalDate translationDate,
            SimulationChronicle chronicle = null)
        {
            var sourceArtifact = GetArtifact(sourceArtifactId);
            var sourceLang = GetLanguage(sourceArtifact.LanguageId) ??
                             new LanguageDefinition(sourceArtifact.LanguageId, "unknown", "Unknown", LanguageFamilyType.LanguageIsolate, sourceArtifact.WritingSystem);
            var targetLang = GetLanguage(targetLanguageId) ??
                             new LanguageDefinition(targetLanguageId, "target", "Target", LanguageFamilyType.LanguageIsolate, targetWritingSystem);
            var wsDef = GetWritingSystem(targetWritingSystem) ??
                        new WritingSystemDefinition(1, targetWritingSystem, targetWritingSystem.ToString(), 0.7f, 0.7f, 0.3f);

            KnowledgeHolding translatorHolding = null;
            if (translatorHoldingId > 0)
            {
                TryGetHolding(translatorHoldingId, out translatorHolding);
            }

            uint newArtId = _nextArtifactId++;
            var result = Translation.Translate(
                newArtifactId: newArtId,
                sourceArtifact: sourceArtifact,
                sourceLang: sourceLang,
                targetLang: targetLang,
                targetWritingSystem: wsDef,
                targetMedium: targetMedium,
                translatorHolding: translatorHolding,
                translationDate: translationDate,
                chronicle: chronicle);

            RegisterArtifact(result.translatedArtifact, chronicle);
            return result;
        }

        #endregion

        #region 4. SimLOD Multi-Scale Aggregation

        public RegionalKnowledgeSummary ComputeRegionalSummary(uint settlementId, ushort territoryId) => GetRegionalSummary(territoryId, settlementId);
        public PolityKnowledgeSummary ComputePolitySummary(uint kingdomId) => GetPolitySummary(kingdomId);
        public CivilizationKnowledgeSummary ComputeCivilizationSummary() => GetCivilizationSummary();

        public RegionalKnowledgeSummary GetRegionalSummary(ushort territoryId, uint settlementId = 0)
        {
            int totalActiveHoldings = 0;
            int individualCount = 0;
            int institutionalCount = 0;
            float totalConfidence = 0f;
            float totalMastery = 0f;
            float totalTacit = 0f;
            var domainCounts = new int[16];
            var uniqueDefs = new HashSet<uint>();

            for (int i = 0; i < _holdings.Count; i++)
            {
                var h = _holdings[i];
                if (!h.IsActive) continue;
                if (settlementId > 0 && h.Holder.SettlementId != settlementId) continue;
                if (settlementId == 0 && territoryId > 0 && h.Holder.SettlementId != territoryId) continue;

                totalActiveHoldings++;
                uniqueDefs.Add(h.KnowledgeId);
                totalConfidence += h.Confidence;
                totalMastery += h.PracticalMastery;
                totalTacit += h.TacitDepth;

                if (h.Holder.HolderType == KnowledgeHolderType.IndividualAgent)
                    individualCount++;
                else if (h.Holder.HolderType == KnowledgeHolderType.ResearchInstitution || h.Holder.HolderType == KnowledgeHolderType.LibraryArchive)
                    institutionalCount++;

                if (TryGetDefinition(h.KnowledgeId, out var def))
                {
                    domainCounts[(byte)def.Domain]++;
                }
            }

            KnowledgeDomain dominantDomain = KnowledgeDomain.Metallurgy;
            int maxCount = -1;
            for (int d = 0; d < domainCounts.Length; d++)
            {
                if (domainCounts[d] > maxCount)
                {
                    maxCount = domainCounts[d];
                    dominantDomain = (KnowledgeDomain)d;
                }
            }

            float avgConf = totalActiveHoldings > 0 ? totalConfidence / totalActiveHoldings : 0f;
            float avgMastery = totalActiveHoldings > 0 ? totalMastery / totalActiveHoldings : 0f;
            float avgTacit = totalActiveHoldings > 0 ? totalTacit / totalActiveHoldings : 0f;

            int totalArtifacts = 0;
            for (int i = 0; i < _artifacts.Count; i++)
            {
                var a = _artifacts[i];
                if (settlementId > 0 && a.Creator.SettlementId == settlementId) totalArtifacts++;
                else if (settlementId == 0 && territoryId > 0 && a.Creator.SettlementId == territoryId) totalArtifacts++;
            }

            int networkNodes = 0;
            for (int i = 0; i < Network.Nodes.Count; i++)
            {
                var n = Network.Nodes[i];
                if (settlementId > 0 && n.SettlementId == settlementId) networkNodes++;
                else if (settlementId == 0 && territoryId > 0 && (n.SettlementId == territoryId || n.TerritoryId == territoryId)) networkNodes++;
            }

            return new RegionalKnowledgeSummary(
                territoryId,
                uniqueDefs.Count,
                totalActiveHoldings,
                individualCount,
                institutionalCount,
                dominantDomain,
                avgConf,
                avgMastery,
                totalArtifacts,
                networkNodes,
                avgTacit);
        }

        public PolityKnowledgeSummary GetPolitySummary(uint kingdomId)
        {
            var uniqueDefs = new HashSet<uint>();
            int totalHoldings = 0;
            int techSupporting = 0;
            ushort domainMask = 0;
            uint leadInstitutionId = 0;
            int maxInstHoldings = 0;
            float totalCodification = 0f;
            float totalMastery = 0f;

            for (int i = 0; i < _holdings.Count; i++)
            {
                var h = _holdings[i];
                if (!h.IsActive || h.Holder.KingdomId != kingdomId) continue;

                totalHoldings++;
                uniqueDefs.Add(h.KnowledgeId);
                totalCodification += h.CodificationLevel;
                totalMastery += h.PracticalMastery;

                if (h.Holder.HolderType == KnowledgeHolderType.ResearchInstitution)
                {
                    var instHoldings = GetHoldingsForHolder(KnowledgeHolderType.ResearchInstitution, h.Holder.HolderId);
                    if (instHoldings.Count > maxInstHoldings)
                    {
                        maxInstHoldings = instHoldings.Count;
                        leadInstitutionId = h.Holder.HolderId;
                    }
                }

                if (TryGetDefinition(h.KnowledgeId, out var def))
                {
                    domainMask |= (ushort)(1 << (byte)def.Domain);
                    if (def.SupportedTechnologyIds.Count > 0)
                        techSupporting++;
                }
            }

            float avgCodification = totalHoldings > 0 ? totalCodification / totalHoldings : 0f;
            float avgMastery = totalHoldings > 0 ? totalMastery / totalHoldings : 0f;

            int kingdomArtifacts = 0;
            for (int i = 0; i < _artifacts.Count; i++)
            {
                if (_artifacts[i].Creator.KingdomId == kingdomId) kingdomArtifacts++;
            }

            int kingdomEdges = 0;
            for (int i = 0; i < Network.Edges.Count; i++)
            {
                var edge = Network.Edges[i];
                if (Network.TryGetNode(edge.SourceNodeId, out var sNode) && sNode.KingdomId == kingdomId)
                    kingdomEdges++;
                else if (Network.TryGetNode(edge.TargetNodeId, out var tNode) && tNode.KingdomId == kingdomId)
                    kingdomEdges++;
            }

            return new PolityKnowledgeSummary(
                kingdomId,
                uniqueDefs.Count,
                totalHoldings,
                techSupporting,
                domainMask,
                leadInstitutionId,
                avgCodification,
                kingdomArtifacts,
                kingdomEdges,
                avgMastery);
        }

        public CivilizationKnowledgeSummary GetCivilizationSummary()
        {
            int totalActiveDefs = 0;
            int totalHoldings = _holdings.Count;
            var centers = new HashSet<uint>();
            ushort globalMask = 0;
            var domainCounts = new int[16];
            float totalConfidence = 0f;

            for (int i = 0; i < _definitions.Count; i++)
            {
                var d = _definitions[i];
                totalActiveDefs++;
                globalMask |= (ushort)(1 << (byte)d.Domain);
                domainCounts[(byte)d.Domain]++;
                totalConfidence += d.Confidence;
            }

            for (int i = 0; i < _holdings.Count; i++)
            {
                var h = _holdings[i];
                if (h.Holder.HolderType == KnowledgeHolderType.ResearchInstitution ||
                    h.Holder.HolderType == KnowledgeHolderType.LibraryArchive ||
                    h.Holder.HolderType == KnowledgeHolderType.University)
                {
                    centers.Add(h.Holder.HolderId);
                }
            }

            KnowledgeDomain dominantDomain = KnowledgeDomain.Metallurgy;
            int maxCount = -1;
            for (int d = 0; d < domainCounts.Length; d++)
            {
                if (domainCounts[d] > maxCount)
                {
                    maxCount = domainCounts[d];
                    dominantDomain = (KnowledgeDomain)d;
                }
            }

            float avgConfidence = totalActiveDefs > 0 ? totalConfidence / totalActiveDefs : 0f;

            return new CivilizationKnowledgeSummary(
                totalActiveDefs,
                totalHoldings,
                centers.Count,
                globalMask,
                dominantDomain,
                avgConfidence,
                _artifacts.Count,
                Network.Edges.Count,
                Translation.Translations.Count);
        }

        #endregion

        #region 5. Serialization & State Restore

        public void RestoreState(
            uint nextKnowledgeId,
            uint nextHoldingId,
            IEnumerable<KnowledgeDefinition> definitions,
            IEnumerable<KnowledgeHolding> holdings,
            uint nextArtifactId = 1,
            IEnumerable<CodifiedKnowledgeArtifact> artifacts = null,
            uint nextNodeId = 1,
            uint nextEdgeId = 1,
            IEnumerable<KnowledgeNetworkNode> networkNodes = null,
            IEnumerable<KnowledgeNetworkEdge> networkEdges = null,
            uint nextTranslationId = 1,
            IEnumerable<TranslationRecord> translationRecords = null)
        {
            _nextKnowledgeId = Math.Max(1, nextKnowledgeId);
            _nextHoldingId = Math.Max(1, nextHoldingId);
            _nextArtifactId = Math.Max(1, nextArtifactId);

            _definitions.Clear();
            _definitionsById.Clear();
            _holdings.Clear();
            _holdingsById.Clear();
            _holdingsByHolder.Clear();
            _holdingsByKnowledgeId.Clear();
            _holdingsByExactKey.Clear();

            _artifacts.Clear();
            _artifactsById.Clear();
            _artifactsByKnowledgeId.Clear();
            _artifactsByHolder.Clear();

            if (definitions != null)
            {
                foreach (var def in definitions)
                    RegisterDefinition(def);
            }

            if (holdings != null)
            {
                foreach (var h in holdings)
                    RegisterHolding(h);
            }

            if (artifacts != null)
            {
                foreach (var a in artifacts)
                    RegisterArtifact(a);
            }

            Network.RestoreState(nextNodeId, nextEdgeId, networkNodes, networkEdges);
            Translation.RestoreState(nextTranslationId, translationRecords);
        }

        public SecrecyRegime CreateSecrecyRegime(uint knowledgeId, KnowledgeHolderRef authority, KnowledgeAccessPolicy policy, SecurityClearanceLevel clearance = SecurityClearanceLevel.Unclassified, float enforcement = 0.85f, float leakProb = 0.05f, HistoricalDate date = default, SimulationChronicle chronicle = null)
            => Diffusion.CreateSecrecyRegime(knowledgeId, authority, policy, clearance, enforcement, leakProb, date, chronicle);

        public InstitutionalTrustRelation EstablishTrust(KnowledgeHolderRef holderA, KnowledgeHolderRef holderB, float initialTrust = 0.50f, HistoricalDate date = default, SimulationChronicle chronicle = null)
            => Diffusion.EstablishTrust(holderA, holderB, initialTrust, date, chronicle);

        public ApprenticeshipContract CreateApprenticeship(uint knowledgeId, KnowledgeHolderRef master, KnowledgeHolderRef apprentice, HistoricalDate date, int requiredTrials = 12, SimulationChronicle chronicle = null)
            => Diffusion.CreateApprenticeship(knowledgeId, master, apprentice, date, requiredTrials, chronicle);

        public ScholarMission DispatchScholarMission(uint originNodeId, uint destinationNodeId, uint scholarAgentId, uint targetKnowledgeId, uint targetArtifactId, float distanceKm, int travelDays, int studyDays, float languageComp, HistoricalDate date, SimulationChronicle chronicle = null)
            => Diffusion.DispatchScholarMission(originNodeId, destinationNodeId, scholarAgentId, targetKnowledgeId, targetArtifactId, distanceKm, travelDays, studyDays, languageComp, date, chronicle);

        public LocalAssimilationProject StartLocalAssimilation(uint knowledgeId, uint workshopId, uint settlementId, float materialSuitability, float climateComp, float instReadiness, int requiredTrials, HistoricalDate date, SimulationChronicle chronicle = null)
            => Diffusion.StartLocalAssimilation(knowledgeId, workshopId, settlementId, materialSuitability, climateComp, instReadiness, requiredTrials, date, chronicle);

        public void StepWeeklyDiffusion(HistoricalDate currentDate, SimulationChronicle chronicle = null)
            => Diffusion.StepWeeklyDiffusion(this, currentDate, chronicle);

        public void StepAnnualLifecycle(HistoricalDate currentDate, SimulationChronicle chronicle = null)
            => Lifecycle.StepAnnualLifecycle(this, currentDate, chronicle);

        public bool CanAccessKnowledge(KnowledgeHolderRef requester, uint knowledgeId, SecurityClearanceLevel clearance = SecurityClearanceLevel.Unclassified)
        {
            for (int i = 0; i < Diffusion.SecrecyRegimes.Count; i++)
            {
                var regime = Diffusion.SecrecyRegimes[i];
                if (regime.KnowledgeId == knowledgeId && regime.IsActive)
                {
                    float bilateralTrust = 0f;
                    for (int t = 0; t < Diffusion.TrustRelations.Count; t++)
                    {
                        if (Diffusion.TrustRelations[t].Involves(requester, regime.AuthorityHolder))
                        {
                            bilateralTrust = Diffusion.TrustRelations[t].TrustScore;
                            break;
                        }
                    }
                    return regime.CanAccess(requester, clearance, bilateralTrust);
                }
            }
            return true;
        }

        public void ClearAll()
        {
            _definitions.Clear();
            _definitionsById.Clear();
            _holdings.Clear();
            _holdingsById.Clear();
            _holdingsByHolder.Clear();
            _holdingsByKnowledgeId.Clear();
            _holdingsByExactKey.Clear();

            _artifacts.Clear();
            _artifactsById.Clear();
            _artifactsByKnowledgeId.Clear();
            _artifactsByHolder.Clear();

            _nextKnowledgeId = 1;
            _nextHoldingId = 1;
            _nextArtifactId = 1;

            Network.ClearAll();
            Translation.ClearAll();
        }

        #endregion
    }
}
