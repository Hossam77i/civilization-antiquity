using System;

namespace Game.Science.Validation
{
    /// <summary>
    /// Data-driven validation policy establishing domain-specific evidence standards.
    /// Eliminates universal magic thresholds by calibrating requirements to the physical
    /// and thermodynamic hazards of each scientific discipline.
    /// </summary>
    public sealed class ValidationPolicy
    {
        public ScientificDomain Domain { get; init; }
        public ushort MinimumTotalTrials { get; init; }
        public ushort MinimumIndependentReplications { get; init; }
        public float MinimumCompositeEvidenceScore { get; init; }
        public float MinimumReproducibility { get; init; }
        public float MaximumFailureRatio { get; init; }
        public float RequiredBoundaryCoverage { get; init; }
        public float RequiredMeasurementConfidence { get; init; }
        public float MinimumProcessStability { get; init; }
        public bool RequireDistinctInstitutions { get; init; }
        public bool RequireDistinctEnvironments { get; init; }

        public ValidationPolicy(
            ScientificDomain domain,
            ushort minTotalTrials = 3,
            ushort minIndependentReps = 2,
            float minCompositeScore = 0.65f,
            float minReproducibility = 0.60f,
            float maxFailureRatio = 0.35f,
            float reqBoundaryCoverage = 0.30f,
            float reqMeasurementConfidence = 0.65f,
            float minProcessStability = 0.60f,
            bool requireDistinctInstitutions = false,
            bool requireDistinctEnvironments = false)
        {
            Domain = domain;
            MinimumTotalTrials = Math.Max((ushort)1, minTotalTrials);
            MinimumIndependentReplications = minIndependentReps;
            MinimumCompositeEvidenceScore = Math.Clamp(minCompositeScore, 0.10f, 0.99f);
            MinimumReproducibility = Math.Clamp(minReproducibility, 0.10f, 0.99f);
            MaximumFailureRatio = Math.Clamp(maxFailureRatio, 0.05f, 0.90f);
            RequiredBoundaryCoverage = Math.Clamp(reqBoundaryCoverage, 0f, 0.90f);
            RequiredMeasurementConfidence = Math.Clamp(reqMeasurementConfidence, 0.10f, 0.99f);
            MinimumProcessStability = Math.Clamp(minProcessStability, 0.10f, 0.99f);
            RequireDistinctInstitutions = requireDistinctInstitutions;
            RequireDistinctEnvironments = requireDistinctEnvironments;
        }

        /// <summary>
        /// Evaluates an evidence matrix against policy standards to produce an objective validation verdict.
        /// </summary>
        public ValidationStatus Evaluate(in ValidationEvidenceMatrix matrix, out ValidationBlockerReason blockers)
        {
            blockers = ValidationBlockerReason.None;

            if (matrix.TotalTrialsCount < MinimumTotalTrials)
                blockers |= ValidationBlockerReason.InsufficientTrials;

            if (matrix.IndependentReplicationsCount < MinimumIndependentReplications)
                blockers |= ValidationBlockerReason.LowReproducibility;

            if (matrix.Reproducibility < MinimumReproducibility)
                blockers |= ValidationBlockerReason.LowReproducibility;

            if (matrix.FailureRatio > MaximumFailureRatio)
                blockers |= ValidationBlockerReason.ContradictoryReplicationResults;

            if (matrix.BoundaryCoverage < RequiredBoundaryCoverage)
                blockers |= ValidationBlockerReason.MissingBoundaryEvidence;

            if (matrix.MeasurementConfidence < RequiredMeasurementConfidence)
                blockers |= ValidationBlockerReason.LowMeasurementConfidence;

            if (matrix.ProcessStability < MinimumProcessStability)
                blockers |= ValidationBlockerReason.UnstableProcess;

            if (RequireDistinctInstitutions && matrix.DistinctInstitutionsCount < 2)
                blockers |= ValidationBlockerReason.LowReproducibility;

            // Full validation: All standards satisfied
            if (blockers == ValidationBlockerReason.None && matrix.CompositeEvidenceScore >= MinimumCompositeEvidenceScore)
            {
                return ValidationStatus.Validated;
            }

            // Severe failure rates, contradictory replication results, or unstable processes disqualify even conditional validation
            if (matrix.FailureRatio > MaximumFailureRatio ||
                blockers.HasFlag(ValidationBlockerReason.ContradictoryReplicationResults) ||
                blockers.HasFlag(ValidationBlockerReason.UnstableProcess))
            {
                return ValidationStatus.InsufficientEvidence;
            }

            // Conditional validation: Process works reliably under tested conditions, but lacks full independent
            // cross-institution replication or boundary coverage, or exhibits narrow operational tolerances.
            bool hasViableCore = matrix.SuccessfulTrialsCount >= 2 &&
                                matrix.SuccessRatio >= 0.70f &&
                                matrix.ProcessStability >= (MinimumProcessStability * 0.70f) &&
                                matrix.Accuracy >= 0.40f;

            if (hasViableCore && matrix.CompositeEvidenceScore >= (MinimumCompositeEvidenceScore * 0.65f))
            {
                return ValidationStatus.ConditionallyValidated;
            }

            return ValidationStatus.InsufficientEvidence;
        }

        #region Domain Presets

        public static ValidationPolicy CreateMetallurgyPolicy()
        {
            return new ValidationPolicy(
                ScientificDomain.Metallurgy,
                minTotalTrials: 3,
                minIndependentReps: 2,
                minCompositeScore: 0.65f,
                minReproducibility: 0.60f,
                maxFailureRatio: 0.35f,
                reqBoundaryCoverage: 0.35f,
                reqMeasurementConfidence: 0.65f,
                minProcessStability: 0.60f,
                requireDistinctInstitutions: false);
        }

        public static ValidationPolicy CreateAgronomyPolicy()
        {
            return new ValidationPolicy(
                ScientificDomain.AgronomyAndBotany,
                minTotalTrials: 2,
                minIndependentReps: 1,
                minCompositeScore: 0.55f,
                minReproducibility: 0.50f,
                maxFailureRatio: 0.45f,
                reqBoundaryCoverage: 0.20f,
                reqMeasurementConfidence: 0.55f,
                minProcessStability: 0.50f,
                requireDistinctEnvironments: false);
        }

        public static ValidationPolicy CreateCeramicsPolicy()
        {
            return new ValidationPolicy(
                ScientificDomain.CeramicsAndRefractories,
                minTotalTrials: 3,
                minIndependentReps: 1,
                minCompositeScore: 0.60f,
                minReproducibility: 0.55f,
                maxFailureRatio: 0.40f,
                reqBoundaryCoverage: 0.25f,
                reqMeasurementConfidence: 0.60f,
                minProcessStability: 0.55f);
        }

        public static ValidationPolicy CreateDefaultPolicy(ScientificDomain domain)
        {
            return domain switch
            {
                ScientificDomain.Metallurgy => CreateMetallurgyPolicy(),
                ScientificDomain.AgronomyAndBotany => CreateAgronomyPolicy(),
                ScientificDomain.CeramicsAndRefractories => CreateCeramicsPolicy(),
                _ => new ValidationPolicy(domain)
            };
        }

        #endregion
    }
}
