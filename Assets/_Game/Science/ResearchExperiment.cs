using System;
using System.Collections.Generic;
using Game.Science.Experiments;
using Game.Time;

namespace Game.Science
{
    /// <summary>
    /// Discrete controlled experimental project testing a scientific hypothesis or CapabilityCandidate.
    /// Progresses through the lifecycle: Proposed -> Designed -> ResourceChecked -> Scheduled -> Running -> Completed -> Observed -> Analyzed.
    /// Tracks physical inputs, process conditions, apparatus precision, measurements, controls, and empirical outcomes.
    /// Free of UnityEngine dependencies; strictly deterministic.
    /// </summary>
    public sealed class ResearchExperiment
    {
        public uint ExperimentId { get; init; }
        public uint CandidateId { get; init; }
        public uint ProblemId { get; init; }
        public uint LeadResearcherId { get; set; }
        public List<uint> AssistingResearcherIds { get; }
        public uint InstitutionId { get; set; }
        public uint HypothesisId { get; init; }
        public ScientificDomain TargetDomain { get; init; }
        public ExperimentType ExperimentType { get; init; }
        public string ExperimentalProcedure { get; init; }
        public ExperimentDesign Design { get; set; }
        public IReadOnlyList<ExperimentInputRequirement> Inputs { get; set; }
        public IReadOnlyList<string> EquipmentTags { get; set; }
        public ExperimentProcessConditions ProcessConditions { get; set; }
        public ExperimentControl Controls { get; set; }
        public List<ExperimentMeasurement> Measurements { get; }
        public float AllocatedFundingSilver { get; set; }
        public float AllocatedLaborHours { get; set; }
        public ushort DurationDays { get; init; }
        public ushort ElapsedDays { get; private set; }
        public ExperimentLifecycle Lifecycle { get; private set; }
        public ExperimentLifecycleState Status { get; private set; }
        public ExperimentOutcome Outcome { get; private set; }
        public ExperimentTerminalOutcome TerminalOutcome { get; private set; }
        public ExperimentFailureMode FailureMode { get; private set; }
        public float ApparatusTier { get; set; }
        public float ExpectedObservationValue { get; init; }
        public float ActualObservationValue { get; private set; }
        public QualityVector ObservationQuality { get; set; }
        public List<uint> ProducedObservationIds { get; }
        public List<uint> ResultingKnowledgeRecordIds { get; }
        public float ResultingKnowledgeDelta { get; private set; }
        public uint ResultingTechniqueId { get; set; }
        public uint LinkedMaterialProcessId { get; init; }
        public uint ParentRecordId { get; init; }
        public ReplicationTier ReplicationLevel { get; set; }
        public int PriorReplications { get; set; }
        public string FailureDiagnostics { get; set; }
        public bool SufficientEvidenceForFutureValidation { get; set; }
        public HistoricalDate StartDate { get; init; }
        public HistoricalDate CompletionDate { get; private set; }

        public ResearchExperiment(
            uint experimentId,
            uint leadResearcherId,
            IReadOnlyCollection<uint> assistingResearcherIds,
            uint institutionId,
            uint hypothesisId,
            ScientificDomain targetDomain,
            string procedure,
            HistoricalDate startDate,
            ushort durationDays = 30,
            float fundingSilver = 20f,
            float laborHours = 120f,
            float apparatusTier = 0.5f,
            float expectedObservationValue = 1.0f,
            uint linkedMaterialProcessId = 0,
            uint candidateId = 0,
            uint problemId = 0,
            ExperimentType experimentType = ExperimentType.HypothesisValidation,
            ExperimentDesign design = null,
            IReadOnlyList<ExperimentInputRequirement> inputs = null,
            IReadOnlyList<string> equipmentTags = null,
            uint parentRecordId = 0,
            ReplicationTier replicationLevel = ReplicationTier.InitialTrial,
            int priorReplications = 0)
        {
            ExperimentId = experimentId;
            LeadResearcherId = leadResearcherId;
            AssistingResearcherIds = new List<uint>(assistingResearcherIds ?? Array.Empty<uint>());
            InstitutionId = institutionId;
            HypothesisId = hypothesisId;
            TargetDomain = targetDomain;
            ExperimentalProcedure = procedure ?? throw new ArgumentNullException(nameof(procedure));
            StartDate = startDate;
            DurationDays = Math.Max((ushort)1, durationDays);
            ElapsedDays = 0;
            Lifecycle = ExperimentLifecycle.Proposed;
            Status = ExperimentLifecycleState.Proposed;
            Outcome = ExperimentOutcome.None;
            TerminalOutcome = ExperimentTerminalOutcome.None;
            FailureMode = ExperimentFailureMode.None;
            AllocatedFundingSilver = fundingSilver;
            AllocatedLaborHours = laborHours;
            ApparatusTier = Math.Clamp(apparatusTier, 0.05f, 1.0f);
            ExpectedObservationValue = expectedObservationValue;
            LinkedMaterialProcessId = linkedMaterialProcessId;
            ActualObservationValue = 0f;
            ProducedObservationIds = new List<uint>(4);
            ResultingKnowledgeRecordIds = new List<uint>(4);
            Measurements = new List<ExperimentMeasurement>(8);
            ResultingKnowledgeDelta = 0f;
            ResultingTechniqueId = 0;
            CompletionDate = startDate;

            CandidateId = candidateId;
            ProblemId = problemId;
            ExperimentType = experimentType;
            Design = design;
            Inputs = inputs ?? Array.Empty<ExperimentInputRequirement>();
            EquipmentTags = equipmentTags ?? Array.Empty<string>();
            ProcessConditions = default;
            Controls = ExperimentControl.None;
            ObservationQuality = QualityVector.Baseline;
            ParentRecordId = parentRecordId;
            ReplicationLevel = replicationLevel;
            PriorReplications = priorReplications;
            FailureDiagnostics = string.Empty;
            SufficientEvidenceForFutureValidation = false;
        }

        public void TransitionLifecycle(ExperimentLifecycle newStage)
        {
            if (newStage > Lifecycle)
            {
                Lifecycle = newStage;
                switch (newStage)
                {
                    case ExperimentLifecycle.Prepared:
                        Status = ExperimentLifecycleState.ResourceChecked;
                        break;
                    case ExperimentLifecycle.Running:
                        Status = ExperimentLifecycleState.Running;
                        break;
                    case ExperimentLifecycle.Observation:
                        Status = ExperimentLifecycleState.Observed;
                        break;
                    case ExperimentLifecycle.Analysis:
                        Status = ExperimentLifecycleState.Analyzed;
                        break;
                    case ExperimentLifecycle.Completed:
                        Status = ExperimentLifecycleState.Completed;
                        break;
                }
            }
        }

        public void TransitionStatus(ExperimentLifecycleState newStatus)
        {
            if (newStatus > Status)
            {
                Status = newStatus;
                switch (newStatus)
                {
                    case ExperimentLifecycleState.Designed:
                    case ExperimentLifecycleState.ResourceChecked:
                        if (Lifecycle < ExperimentLifecycle.Prepared) Lifecycle = ExperimentLifecycle.Prepared;
                        break;
                    case ExperimentLifecycleState.Scheduled:
                    case ExperimentLifecycleState.Running:
                        if (Lifecycle < ExperimentLifecycle.Running) Lifecycle = ExperimentLifecycle.Running;
                        break;
                    case ExperimentLifecycleState.Observed:
                        if (Lifecycle < ExperimentLifecycle.Observation) Lifecycle = ExperimentLifecycle.Observation;
                        break;
                    case ExperimentLifecycleState.Analyzed:
                        if (Lifecycle < ExperimentLifecycle.Analysis) Lifecycle = ExperimentLifecycle.Analysis;
                        break;
                    case ExperimentLifecycleState.Completed:
                        Lifecycle = ExperimentLifecycle.Completed;
                        break;
                }
            }
        }

        public void RestoreElapsedDays(ushort days)
        {
            ElapsedDays = days;
        }

        public bool AdvanceDay()
        {
            if (Lifecycle == ExperimentLifecycle.Completed || Status == ExperimentLifecycleState.Completed)
                return false;

            ElapsedDays++;
            if (Lifecycle == ExperimentLifecycle.Prepared && ElapsedDays >= DurationDays / 4)
            {
                Lifecycle = ExperimentLifecycle.Running;
                Status = ExperimentLifecycleState.Running;
            }
            if (Lifecycle == ExperimentLifecycle.Running && ElapsedDays >= (DurationDays * 3) / 4)
            {
                Lifecycle = ExperimentLifecycle.Observation;
                Status = ExperimentLifecycleState.Observed;
            }
            if (ElapsedDays >= DurationDays)
            {
                Lifecycle = ExperimentLifecycle.Analysis;
                Status = ExperimentLifecycleState.Analyzed;
                return true; // Ready for completion resolution
            }

            return false;
        }

        public void Complete(
            ExperimentOutcome outcome,
            float actualValue,
            float knowledgeDelta,
            HistoricalDate completionDate)
        {
            Lifecycle = ExperimentLifecycle.Completed;
            Status = ExperimentLifecycleState.Completed;
            Outcome = outcome;
            switch (outcome)
            {
                case ExperimentOutcome.Success:
                    TerminalOutcome = ExperimentTerminalOutcome.Successful;
                    break;
                case ExperimentOutcome.PartialSuccess:
                    TerminalOutcome = ExperimentTerminalOutcome.PartiallySuccessful;
                    break;
                case ExperimentOutcome.Failure:
                    TerminalOutcome = ExperimentTerminalOutcome.Failed;
                    break;
                case ExperimentOutcome.Inconclusive:
                    TerminalOutcome = ExperimentTerminalOutcome.Inconclusive;
                    break;
                case ExperimentOutcome.UnexpectedResult:
                    TerminalOutcome = ExperimentTerminalOutcome.UnexpectedDiscovery;
                    break;
                default:
                    TerminalOutcome = ExperimentTerminalOutcome.None;
                    break;
            }
            ActualObservationValue = actualValue;
            ResultingKnowledgeDelta = knowledgeDelta;
            CompletionDate = completionDate;
        }

        public void CompleteEmpirical(
            ExperimentTerminalOutcome terminalOutcome,
            ExperimentFailureMode failureMode,
            ExperimentProcessConditions conditions,
            ExperimentControl controls,
            IReadOnlyList<ExperimentMeasurement> measurements,
            in QualityVector quality,
            float knowledgeDelta,
            HistoricalDate completionDate,
            string diagnostics = null)
        {
            Lifecycle = ExperimentLifecycle.Completed;
            Status = ExperimentLifecycleState.Completed;
            TerminalOutcome = terminalOutcome;
            FailureMode = failureMode;
            ProcessConditions = conditions;
            Controls = controls;
            ObservationQuality = quality;
            ResultingKnowledgeDelta = knowledgeDelta;
            CompletionDate = completionDate;
            FailureDiagnostics = diagnostics ?? string.Empty;

            if (measurements != null && !ReferenceEquals(measurements, Measurements))
            {
                Measurements.Clear();
                for (int i = 0; i < measurements.Count; i++)
                {
                    Measurements.Add(measurements[i]);
                }
            }
            else if (measurements == null)
            {
                Measurements.Clear();
            }

            switch (terminalOutcome)
            {
                case ExperimentTerminalOutcome.Successful:
                    Outcome = ExperimentOutcome.Success;
                    break;
                case ExperimentTerminalOutcome.PartiallySuccessful:
                    Outcome = ExperimentOutcome.PartialSuccess;
                    break;
                case ExperimentTerminalOutcome.Failed:
                    Outcome = ExperimentOutcome.Failure;
                    break;
                case ExperimentTerminalOutcome.Inconclusive:
                    Outcome = ExperimentOutcome.Inconclusive;
                    break;
                case ExperimentTerminalOutcome.UnexpectedDiscovery:
                    Outcome = ExperimentOutcome.UnexpectedResult;
                    break;
                default:
                    Outcome = ExperimentOutcome.None;
                    break;
            }
        }

        public void AddObservation(uint observationId)
        {
            if (!ProducedObservationIds.Contains(observationId))
            {
                ProducedObservationIds.Add(observationId);
            }
        }

        public void AddKnowledgeRecord(uint knowledgeId)
        {
            if (!ResultingKnowledgeRecordIds.Contains(knowledgeId))
            {
                ResultingKnowledgeRecordIds.Add(knowledgeId);
            }
        }

        public void AddMeasurement(in ExperimentMeasurement measurement)
        {
            Measurements.Add(measurement);
        }
    }
}
