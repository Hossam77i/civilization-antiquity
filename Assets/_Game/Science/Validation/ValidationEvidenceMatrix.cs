using System;

namespace Game.Science.Validation
{
    /// <summary>
    /// Multi-dimensional evidence matrix evaluating empirical rigor across ten scientific axes.
    /// Replaces monolithic "QualityScore > 0.80" checks with a comprehensive Bayesian epistemic audit.
    /// Immutable value type; zero heap allocation.
    /// </summary>
    public readonly struct ValidationEvidenceMatrix : IEquatable<ValidationEvidenceMatrix>
    {
        public readonly float Consistency;
        public readonly float Accuracy;
        public readonly float Specificity;
        public readonly float Reproducibility;
        public readonly float Independence;
        public readonly float EnvironmentalCoverage;
        public readonly float BoundaryCoverage;
        public readonly float ProcessStability;
        public readonly float MeasurementConfidence;
        public readonly float CompositeEvidenceScore;

        public readonly ushort TotalTrialsCount;
        public readonly ushort SuccessfulTrialsCount;
        public readonly ushort FailedTrialsCount;
        public readonly ushort IndependentReplicationsCount;
        public readonly ushort DistinctInstitutionsCount;

        public float SuccessRatio => TotalTrialsCount == 0 ? 0f : (float)SuccessfulTrialsCount / TotalTrialsCount;
        public float FailureRatio => TotalTrialsCount == 0 ? 0f : (float)FailedTrialsCount / TotalTrialsCount;

        public static readonly ValidationEvidenceMatrix Empty = new(
            consistency: 0f,
            accuracy: 0f,
            specificity: 0f,
            reproducibility: 0f,
            independence: 0f,
            environmentalCoverage: 0f,
            boundaryCoverage: 0f,
            processStability: 0f,
            measurementConfidence: 0f,
            totalTrials: 0,
            successfulTrials: 0,
            failedTrials: 0,
            independentReplications: 0,
            distinctInstitutions: 0);

        public ValidationEvidenceMatrix(
            float consistency,
            float accuracy,
            float specificity,
            float reproducibility,
            float independence,
            float environmentalCoverage,
            float boundaryCoverage,
            float processStability,
            float measurementConfidence,
            ushort totalTrials,
            ushort successfulTrials,
            ushort failedTrials,
            ushort independentReplications,
            ushort distinctInstitutions)
        {
            Consistency = Math.Clamp(consistency, 0f, 1f);
            Accuracy = Math.Clamp(accuracy, 0f, 1f);
            Specificity = Math.Clamp(specificity, 0f, 1f);
            Reproducibility = Math.Clamp(reproducibility, 0f, 1f);
            Independence = Math.Clamp(independence, 0f, 1f);
            EnvironmentalCoverage = Math.Clamp(environmentalCoverage, 0f, 1f);
            BoundaryCoverage = Math.Clamp(boundaryCoverage, 0f, 1f);
            ProcessStability = Math.Clamp(processStability, 0f, 1f);
            MeasurementConfidence = Math.Clamp(measurementConfidence, 0f, 1f);

            TotalTrialsCount = totalTrials;
            SuccessfulTrialsCount = successfulTrials;
            FailedTrialsCount = failedTrials;
            IndependentReplicationsCount = independentReplications;
            DistinctInstitutionsCount = distinctInstitutions;

            // Composite weighted epistemic score:
            // High weight on Reproducibility, ProcessStability, Accuracy, and Independence
            CompositeEvidenceScore = Math.Clamp(
                (Consistency * 0.12f) +
                (Accuracy * 0.12f) +
                (Specificity * 0.10f) +
                (Reproducibility * 0.20f) +
                (Independence * 0.14f) +
                (EnvironmentalCoverage * 0.08f) +
                (BoundaryCoverage * 0.08f) +
                (ProcessStability * 0.10f) +
                (MeasurementConfidence * 0.06f),
                0f, 1f);
        }

        public bool Equals(ValidationEvidenceMatrix other)
        {
            return MathF.Abs(Consistency - other.Consistency) < 0.0001f &&
                   MathF.Abs(Accuracy - other.Accuracy) < 0.0001f &&
                   MathF.Abs(Specificity - other.Specificity) < 0.0001f &&
                   MathF.Abs(Reproducibility - other.Reproducibility) < 0.0001f &&
                   MathF.Abs(Independence - other.Independence) < 0.0001f &&
                   MathF.Abs(EnvironmentalCoverage - other.EnvironmentalCoverage) < 0.0001f &&
                   MathF.Abs(BoundaryCoverage - other.BoundaryCoverage) < 0.0001f &&
                   MathF.Abs(ProcessStability - other.ProcessStability) < 0.0001f &&
                   MathF.Abs(MeasurementConfidence - other.MeasurementConfidence) < 0.0001f &&
                   TotalTrialsCount == other.TotalTrialsCount &&
                   SuccessfulTrialsCount == other.SuccessfulTrialsCount &&
                   FailedTrialsCount == other.FailedTrialsCount &&
                   IndependentReplicationsCount == other.IndependentReplicationsCount &&
                   DistinctInstitutionsCount == other.DistinctInstitutionsCount;
        }

        public override bool Equals(object obj) => obj is ValidationEvidenceMatrix other && Equals(other);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(Consistency);
            hash.Add(Accuracy);
            hash.Add(Reproducibility);
            hash.Add(Independence);
            hash.Add(TotalTrialsCount);
            hash.Add(SuccessfulTrialsCount);
            return hash.ToHashCode();
        }

        public static bool operator ==(in ValidationEvidenceMatrix left, in ValidationEvidenceMatrix right) => left.Equals(right);
        public static bool operator !=(in ValidationEvidenceMatrix left, in ValidationEvidenceMatrix right) => !left.Equals(right);
    }
}
