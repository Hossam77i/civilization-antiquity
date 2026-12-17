using Game.Time;

namespace Game.Science.Events
{
    public readonly struct ObservationCreatedEvent
    {
        public readonly uint ObservationId;
        public readonly uint ObserverAgentId;
        public readonly ScientificDomain Domain;
        public readonly string PhenomenonTag;
        public readonly float Quality;
        public readonly HistoricalDate Date;
        public readonly uint ParentExperimentId;

        public ObservationCreatedEvent(
            uint observationId,
            uint observerAgentId,
            ScientificDomain domain,
            string phenomenonTag,
            float quality,
            HistoricalDate date,
            uint parentExperimentId)
        {
            ObservationId = observationId;
            ObserverAgentId = observerAgentId;
            Domain = domain;
            PhenomenonTag = phenomenonTag;
            Quality = quality;
            Date = date;
            ParentExperimentId = parentExperimentId;
        }
    }

    public readonly struct HypothesisProposedEvent
    {
        public readonly uint HypothesisId;
        public readonly uint ProposerAgentId;
        public readonly ScientificDomain Domain;
        public readonly string PropositionTag;
        public readonly float InitialConfidence;
        public readonly HistoricalDate Date;

        public HypothesisProposedEvent(
            uint hypothesisId,
            uint proposerAgentId,
            ScientificDomain domain,
            string propositionTag,
            float initialConfidence,
            HistoricalDate date)
        {
            HypothesisId = hypothesisId;
            ProposerAgentId = proposerAgentId;
            Domain = domain;
            PropositionTag = propositionTag;
            InitialConfidence = initialConfidence;
            Date = date;
        }
    }

    public readonly struct ExperimentStartedEvent
    {
        public readonly uint ExperimentId;
        public readonly uint LeadResearcherId;
        public readonly uint InstitutionId;
        public readonly uint HypothesisId;
        public readonly ScientificDomain Domain;
        public readonly HistoricalDate Date;

        public ExperimentStartedEvent(
            uint experimentId,
            uint leadResearcherId,
            uint institutionId,
            uint hypothesisId,
            ScientificDomain domain,
            HistoricalDate date)
        {
            ExperimentId = experimentId;
            LeadResearcherId = leadResearcherId;
            InstitutionId = institutionId;
            HypothesisId = hypothesisId;
            Domain = domain;
            Date = date;
        }
    }

    public readonly struct ExperimentCompletedEvent
    {
        public readonly uint ExperimentId;
        public readonly uint HypothesisId;
        public readonly ExperimentOutcome Outcome;
        public readonly float KnowledgeDelta;
        public readonly HistoricalDate Date;

        public ExperimentCompletedEvent(
            uint experimentId,
            uint hypothesisId,
            ExperimentOutcome outcome,
            float knowledgeDelta,
            HistoricalDate date)
        {
            ExperimentId = experimentId;
            HypothesisId = hypothesisId;
            Outcome = outcome;
            KnowledgeDelta = knowledgeDelta;
            Date = date;
        }
    }

    public readonly struct ScientificKnowledgeCreatedEvent
    {
        public readonly uint KnowledgeId;
        public readonly ScientificDomain Domain;
        public readonly string CanonicalTag;
        public readonly uint PrimaryDiscovererId;
        public readonly uint OriginInstitutionId;
        public readonly HistoricalDate Date;

        public ScientificKnowledgeCreatedEvent(
            uint knowledgeId,
            ScientificDomain domain,
            string canonicalTag,
            uint primaryDiscovererId,
            uint originInstitutionId,
            HistoricalDate date)
        {
            KnowledgeId = knowledgeId;
            Domain = domain;
            CanonicalTag = canonicalTag;
            PrimaryDiscovererId = primaryDiscovererId;
            OriginInstitutionId = originInstitutionId;
            Date = date;
        }
    }

    public readonly struct KnowledgeUpdatedEvent
    {
        public readonly uint KnowledgeId;
        public readonly EpistemologicalTier Tier;
        public readonly float Confidence;
        public readonly QualityVector Quality;
        public readonly HistoricalDate Date;

        public KnowledgeUpdatedEvent(
            uint knowledgeId,
            EpistemologicalTier tier,
            float confidence,
            QualityVector quality,
            HistoricalDate date)
        {
            KnowledgeId = knowledgeId;
            Tier = tier;
            Confidence = confidence;
            Quality = quality;
            Date = date;
        }
    }

    public readonly struct TechniqueDevelopedEvent
    {
        public readonly uint TechniqueId;
        public readonly uint OriginatingKnowledgeId;
        public readonly string ProcedureTag;
        public readonly float Reproducibility;
        public readonly HistoricalDate Date;

        public TechniqueDevelopedEvent(
            uint techniqueId,
            uint originatingKnowledgeId,
            string procedureTag,
            float reproducibility,
            HistoricalDate date)
        {
            TechniqueId = techniqueId;
            OriginatingKnowledgeId = originatingKnowledgeId;
            ProcedureTag = procedureTag;
            Reproducibility = reproducibility;
            Date = date;
        }
    }

    public readonly struct PrototypeCreatedEvent
    {
        public readonly uint PrototypeId;
        public readonly uint TechniqueId;
        public readonly string ArtifactDesignation;
        public readonly uint CreatorAgentId;
        public readonly HistoricalDate Date;

        public PrototypeCreatedEvent(
            uint prototypeId,
            uint techniqueId,
            string artifactDesignation,
            uint creatorAgentId,
            HistoricalDate date)
        {
            PrototypeId = prototypeId;
            TechniqueId = techniqueId;
            ArtifactDesignation = artifactDesignation;
            CreatorAgentId = creatorAgentId;
            Date = date;
        }
    }

    public readonly struct PrototypeTestedEvent
    {
        public readonly uint PrototypeId;
        public readonly float PerformanceMetric;
        public readonly bool HadDefect;
        public readonly PrototypeValidationState ValidationState;
        public readonly HistoricalDate Date;

        public PrototypeTestedEvent(
            uint prototypeId,
            float performanceMetric,
            bool hadDefect,
            PrototypeValidationState validationState,
            HistoricalDate date)
        {
            PrototypeId = prototypeId;
            PerformanceMetric = performanceMetric;
            HadDefect = hadDefect;
            ValidationState = validationState;
            Date = date;
        }
    }

    public readonly struct ValidationCompletedEvent
    {
        public readonly uint ValidationId;
        public readonly uint PrototypeId;
        public readonly uint TechniqueId;
        public readonly float SuccessRate;
        public readonly float Confidence;
        public readonly HistoricalDate Date;

        public ValidationCompletedEvent(
            uint validationId,
            uint prototypeId,
            uint techniqueId,
            float successRate,
            float confidence,
            HistoricalDate date)
        {
            ValidationId = validationId;
            PrototypeId = prototypeId;
            TechniqueId = techniqueId;
            SuccessRate = successRate;
            Confidence = confidence;
            Date = date;
        }
    }

    public readonly struct KnowledgeTransferredEvent
    {
        public readonly uint KnowledgeId;
        public readonly uint SourceAgentId;
        public readonly uint TargetAgentId;
        public readonly uint TargetInstitutionId;
        public readonly float TransferFidelity;
        public readonly HistoricalDate Date;

        public KnowledgeTransferredEvent(
            uint knowledgeId,
            uint sourceAgentId,
            uint targetAgentId,
            uint targetInstitutionId,
            float transferFidelity,
            HistoricalDate date)
        {
            KnowledgeId = knowledgeId;
            SourceAgentId = sourceAgentId;
            TargetAgentId = targetAgentId;
            TargetInstitutionId = targetInstitutionId;
            TransferFidelity = transferFidelity;
            Date = date;
        }
    }

    public readonly struct ResearchInstitutionFoundedEvent
    {
        public readonly uint InstitutionId;
        public readonly uint SettlementId;
        public readonly uint PolityId;
        public readonly string Name;
        public readonly ResearchInstitutionCategory Category;
        public readonly HistoricalDate Date;

        public ResearchInstitutionFoundedEvent(
            uint institutionId,
            uint settlementId,
            uint polityId,
            string name,
            ResearchInstitutionCategory category,
            HistoricalDate date)
        {
            InstitutionId = institutionId;
            SettlementId = settlementId;
            PolityId = polityId;
            Name = name;
            Category = category;
            Date = date;
        }
    }
}
