using System;

namespace Game.Science.Experiments
{
    /// <summary>
    /// Classification of physical empirical experiment types.
    /// Extensible beyond metallurgy to agronomy, thermal mechanics, tooling, and chemistry.
    /// </summary>
    public enum ExperimentType : byte
    {
        HypothesisValidation = 0,
        MaterialTransformation = 1,
        MaterialSubstitution = 2,
        ProcessOptimization = 3,
        ThermalExperiment = 4,
        ToolExperiment = 5,
        EquipmentExperiment = 6,
        AgriculturalExperiment = 7
    }

    /// <summary>
    /// Deterministic 8-stage lifecycle for an empirical experiment.
    /// Proposed -> Designed -> ResourceChecked -> Scheduled -> Running -> Completed -> Observed -> Analyzed.
    /// </summary>
    public enum ExperimentLifecycleState : byte
    {
        Proposed = 0,
        Designed = 1,
        ResourceChecked = 2,
        Scheduled = 3,
        Running = 4,
        Completed = 5,
        Observed = 6,
        Analyzed = 7,
        Cancelled = 8
    }

    /// <summary>
    /// Discrete terminal outcome of a controlled empirical experiment.
    /// </summary>
    public enum ExperimentTerminalOutcome : byte
    {
        None = 0,
        Successful = 1,
        PartiallySuccessful = 2,
        Failed = 3,
        Inconclusive = 4,
        UnexpectedDiscovery = 5
    }

    /// <summary>
    /// Concrete physical or operational failure modes explaining why a trial failed.
    /// Every failure is a valid scientific event that generates negative boundary knowledge.
    /// </summary>
    public enum ExperimentFailureMode : byte
    {
        None = 0,
        ThermalFailure = 1,
        MaterialFailure = 2,
        ProcessFailure = 3,
        EquipmentFailure = 4,
        HumanError = 5,
        MeasurementFailure = 6,
        EnvironmentalInterference = 7,
        BiologicalFailure = 8,
        ResourceDepletion = 9
    }

    /// <summary>
    /// Multi-scale replication tier measuring experimental reproducibility.
    /// Independent evidence carries higher epistemic weight than simple repeated self-trials.
    /// </summary>
    public enum ReplicationTier : byte
    {
        InitialTrial = 0,
        SameResearcherReplication = 1,
        IndependentReplication = 2,
        CrossEnvironmentReplication = 3
    }
}
