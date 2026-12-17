using System;

namespace Game.Science.Experiments
{
    /// <summary>
    /// Value-type capturing experimental control benchmarks vs candidate treatment.
    /// Allows the scientific simulation to measure empirical differential effects (yield, fuel, defect rate).
    /// </summary>
    public readonly struct ExperimentControl : IEquatable<ExperimentControl>
    {
        public readonly bool HasControl;
        public readonly uint ControlProcessId;
        public readonly float ControlYieldRatio;
        public readonly float ControlFuelConsumedKg;
        public readonly float ControlDefectRate;
        public readonly float TreatmentYieldRatio;
        public readonly float TreatmentFuelConsumedKg;
        public readonly float TreatmentDefectRate;

        public float YieldDifference => TreatmentYieldRatio - ControlYieldRatio;

        public float FuelSavingsRatio => ControlFuelConsumedKg > 0.001f
            ? (ControlFuelConsumedKg - TreatmentFuelConsumedKg) / ControlFuelConsumedKg
            : 0f;

        public float DefectReductionRatio => ControlDefectRate > 0.001f
            ? (ControlDefectRate - TreatmentDefectRate) / ControlDefectRate
            : 0f;

        public ExperimentControl(
            bool hasControl,
            uint controlProcessId,
            float controlYield,
            float controlFuelKg,
            float controlDefectRate,
            float treatmentYield,
            float treatmentFuelKg,
            float treatmentDefectRate)
        {
            HasControl = hasControl;
            ControlProcessId = controlProcessId;
            ControlYieldRatio = controlYield;
            ControlFuelConsumedKg = controlFuelKg;
            ControlDefectRate = controlDefectRate;
            TreatmentYieldRatio = treatmentYield;
            TreatmentFuelConsumedKg = treatmentFuelKg;
            TreatmentDefectRate = treatmentDefectRate;
        }

        public static ExperimentControl None => new ExperimentControl(false, 0, 0f, 0f, 0f, 0f, 0f, 0f);

        public bool Equals(ExperimentControl other)
        {
            return HasControl == other.HasControl &&
                   ControlProcessId == other.ControlProcessId &&
                   MathF.Abs(ControlYieldRatio - other.ControlYieldRatio) < 0.001f &&
                   MathF.Abs(ControlFuelConsumedKg - other.ControlFuelConsumedKg) < 0.001f &&
                   MathF.Abs(ControlDefectRate - other.ControlDefectRate) < 0.001f &&
                   MathF.Abs(TreatmentYieldRatio - other.TreatmentYieldRatio) < 0.001f &&
                   MathF.Abs(TreatmentFuelConsumedKg - other.TreatmentFuelConsumedKg) < 0.001f &&
                   MathF.Abs(TreatmentDefectRate - other.TreatmentDefectRate) < 0.001f;
        }

        public override bool Equals(object obj) => obj is ExperimentControl other && Equals(other);

        public override int GetHashCode()
        {
            return HashCode.Combine(HasControl, ControlProcessId, ControlYieldRatio, ControlFuelConsumedKg, TreatmentYieldRatio, TreatmentFuelConsumedKg, TreatmentDefectRate);
        }

        public static bool operator ==(ExperimentControl left, ExperimentControl right) => left.Equals(right);
        public static bool operator !=(ExperimentControl left, ExperimentControl right) => !left.Equals(right);
    }
}
