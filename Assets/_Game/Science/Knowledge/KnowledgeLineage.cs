using System;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Explicit causal lineage connecting a knowledge record through the scientific discovery pipeline:
    /// ResearchProblem -> Candidate -> Experiment -> Observation -> Replication -> ValidatedProcess -> StandardProcess -> Technology -> Knowledge.
    /// </summary>
    public readonly struct KnowledgeLineage : IEquatable<KnowledgeLineage>
    {
        public readonly uint ProblemId;
        public readonly uint CandidateId;
        public readonly uint ExperimentId;
        public readonly uint ObservationId;
        public readonly uint ReplicationId;
        public readonly uint ValidationRecordId;
        public readonly uint ValidatedProcessId;
        public readonly uint StandardProcessId;
        public readonly uint TechnologyId;
        public readonly uint PredecessorKnowledgeId;
        public readonly string LineageSummary;

        public KnowledgeLineage(
            uint problemId = 0,
            uint candidateId = 0,
            uint experimentId = 0,
            uint observationId = 0,
            uint replicationId = 0,
            uint validationRecordId = 0,
            uint validatedProcessId = 0,
            uint standardProcessId = 0,
            uint technologyId = 0,
            uint predecessorKnowledgeId = 0,
            string lineageSummary = "")
        {
            ProblemId = problemId;
            CandidateId = candidateId;
            ExperimentId = experimentId;
            ObservationId = observationId;
            ReplicationId = replicationId;
            ValidationRecordId = validationRecordId;
            ValidatedProcessId = validatedProcessId;
            StandardProcessId = standardProcessId;
            TechnologyId = technologyId;
            PredecessorKnowledgeId = predecessorKnowledgeId;
            LineageSummary = lineageSummary ?? string.Empty;
        }

        public bool HasProblemOrigin => ProblemId > 0;
        public bool HasExperimentOrigin => ExperimentId > 0;
        public bool HasValidationOrigin => ValidatedProcessId > 0 || StandardProcessId > 0;
        public bool HasTechnologyLink => TechnologyId > 0;

        public bool Equals(KnowledgeLineage other)
        {
            return ProblemId == other.ProblemId &&
                   CandidateId == other.CandidateId &&
                   ExperimentId == other.ExperimentId &&
                   ObservationId == other.ObservationId &&
                   ReplicationId == other.ReplicationId &&
                   ValidationRecordId == other.ValidationRecordId &&
                   ValidatedProcessId == other.ValidatedProcessId &&
                   StandardProcessId == other.StandardProcessId &&
                   TechnologyId == other.TechnologyId &&
                   PredecessorKnowledgeId == other.PredecessorKnowledgeId;
        }

        public override bool Equals(object obj) => obj is KnowledgeLineage other && Equals(other);

        public override int GetHashCode()
        {
            return HashCode.Combine(ProblemId, ExperimentId, ValidatedProcessId, TechnologyId);
        }

        public static bool operator ==(in KnowledgeLineage left, in KnowledgeLineage right) => left.Equals(right);
        public static bool operator !=(in KnowledgeLineage left, in KnowledgeLineage right) => !left.Equals(right);
    }
}
