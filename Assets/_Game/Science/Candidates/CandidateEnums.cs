using System;

namespace Game.Science.Candidates
{
    /// <summary>
    /// Generic technological candidate categories representing proposed hypotheses or pathways
    /// to resolve an active ResearchProblem.
    /// Strictly non-teleological; does not imply technology validation or instant capability unlock.
    /// </summary>
    public enum CandidateType : byte
    {
        MaterialSubstitution = 1,
        MaterialCombination = 2,
        ProcessModification = 3,
        ToolModification = 4,
        EquipmentModification = 5,
        ThermalProcessModification = 6,
        MechanicalProcessModification = 7,
        AgriculturalTechnique = 8,
        ProductionOptimization = 9,
        ResourceSubstitution = 10,
        EnergySubstitution = 11,
        LogisticsOptimization = 12,
        MilitaryEquipmentModification = 13,
        InfrastructureTechnique = 14
    }

    /// <summary>
    /// Discrete physical feasibility status of a candidate under current simulation conditions.
    /// Crucial invariant: Unknown != Infeasible.
    /// </summary>
    public enum FeasibilityStatus : byte
    {
        Infeasible = 0,
        Unknown = 1,
        ConditionallyFeasible = 2,
        Feasible = 3
    }

    /// <summary>
    /// Granular diagnostic reasons emitted by the PhysicalFeasibilityEngine.
    /// Bitwise flags allowing multi-barrier reporting.
    /// </summary>
    [Flags]
    public enum FeasibilityDiagnosticReason : ushort
    {
        None = 0,
        TemperatureInsufficient = 1 << 0,
        MissingMaterial = 1 << 1,
        MissingEquipment = 1 << 2,
        InsufficientSkill = 1 << 3,
        InsufficientEnergy = 1 << 4,
        UnknownMaterialProperty = 1 << 5,
        ProcessIncompatible = 1 << 6,
        ScaleImpossible = 1 << 7,
        ThermodynamicViolation = 1 << 8,
        MassConservationViolation = 1 << 9
    }

    /// <summary>
    /// Immutable 32-byte value-type key for candidate deduplication and canonical identity.
    /// Completely eliminates heap string allocations in hot generation paths.
    /// </summary>
    public readonly struct CandidateDeduplicationKey : IEquatable<CandidateDeduplicationKey>
    {
        public readonly uint ProblemId;
        public readonly byte CandidateType;
        public readonly uint GenerationRuleId;
        public readonly uint ProcessId;
        public readonly uint PrimaryInputMaterialId;
        public readonly uint SecondaryInputMaterialId;
        public readonly uint PrimaryOutputMaterialId;
        public readonly uint ParameterHash;

        public CandidateDeduplicationKey(
            uint problemId,
            byte candidateType,
            uint ruleId,
            uint processId,
            uint primaryInput,
            uint secondaryInput,
            uint primaryOutput,
            uint paramHash)
        {
            ProblemId = problemId;
            CandidateType = candidateType;
            GenerationRuleId = ruleId;
            ProcessId = processId;
            PrimaryInputMaterialId = primaryInput;
            SecondaryInputMaterialId = secondaryInput;
            PrimaryOutputMaterialId = primaryOutput;
            ParameterHash = paramHash;
        }

        public bool Equals(CandidateDeduplicationKey other)
        {
            return ProblemId == other.ProblemId &&
                   CandidateType == other.CandidateType &&
                   GenerationRuleId == other.GenerationRuleId &&
                   ProcessId == other.ProcessId &&
                   PrimaryInputMaterialId == other.PrimaryInputMaterialId &&
                   SecondaryInputMaterialId == other.SecondaryInputMaterialId &&
                   PrimaryOutputMaterialId == other.PrimaryOutputMaterialId &&
                   ParameterHash == other.ParameterHash;
        }

        public override bool Equals(object obj) => obj is CandidateDeduplicationKey other && Equals(other);

        public override int GetHashCode()
        {
            HashCode hash = new HashCode();
            hash.Add(ProblemId);
            hash.Add(CandidateType);
            hash.Add(GenerationRuleId);
            hash.Add(ProcessId);
            hash.Add(PrimaryInputMaterialId);
            hash.Add(SecondaryInputMaterialId);
            hash.Add(PrimaryOutputMaterialId);
            hash.Add(ParameterHash);
            return hash.ToHashCode();
        }

        public static bool operator ==(CandidateDeduplicationKey left, CandidateDeduplicationKey right) => left.Equals(right);
        public static bool operator !=(CandidateDeduplicationKey left, CandidateDeduplicationKey right) => !left.Equals(right);
    }
}
