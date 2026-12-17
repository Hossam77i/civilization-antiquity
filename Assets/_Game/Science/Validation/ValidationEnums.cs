using System;

namespace Game.Science.Validation
{
    /// <summary>
    /// Discrete multi-tier empirical validation status of a candidate process (Tier 6 -> Tier 7 transition).
    /// Prevents simplistic boolean unlocks; distinguishes between unverified, unstable, conditional, and robustly proven methods.
    /// </summary>
    public enum ValidationStatus : byte
    {
        /// <summary>No formal validation has been performed or insufficient data exists.</summary>
        NotValidated = 0,

        /// <summary>Evidence was evaluated but found insufficient, contradictory, or below statistical rigor thresholds.</summary>
        InsufficientEvidence = 1,

        /// <summary>
        /// Validated only under strict operational boundaries (e.g. narrow temperature window, specific ore purity, dry climate).
        /// Not yet considered a general, unconstrained technology.
        /// </summary>
        ConditionallyValidated = 2,

        /// <summary>Statistically robust validation with confirmed independent replications across distinct researchers/institutions.</summary>
        Validated = 3
    }

    /// <summary>
    /// Epistemic weight and scope of a replication trial.
    /// Independent trials across distinct researchers and environments carry strictly higher epistemic value.
    /// </summary>
    public enum ReplicationScope : byte
    {
        /// <summary>Repeated by the original researcher in the same workshop (Weight = 0.50).</summary>
        SameResearcherSameInstitution = 0,

        /// <summary>Repeated by a different researcher in the same institution (Weight = 0.75).</summary>
        DifferentResearcherSameInstitution = 1,

        /// <summary>Repeated independently by an external researcher at a different institution (Weight = 1.00).</summary>
        IndependentResearcherDifferentInstitution = 2,

        /// <summary>Repeated in a different geographic, environmental, or climatic context (Weight = 1.25).</summary>
        CrossEnvironmentDifferentSettlement = 3
    }

    /// <summary>
    /// Diagnostic flags identifying specific physical or epistemic deficiencies preventing complete validation.
    /// </summary>
    [Flags]
    public enum ValidationBlockerReason : ushort
    {
        None = 0,
        InsufficientTrials = 1 << 0,
        LowReproducibility = 1 << 1,
        HighObservedVariance = 1 << 2,
        MissingBoundaryEvidence = 1 << 3,
        LowMeasurementConfidence = 1 << 4,
        UnstableProcess = 1 << 5,
        MissingPrerequisiteKnowledge = 1 << 6,
        MissingEquipmentInfrastructure = 1 << 7,
        HistoricalEraViolation = 1 << 8,
        ContradictoryReplicationResults = 1 << 9
    }
}
