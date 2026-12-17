using System;

namespace Game.Science.Experiments
{
    /// <summary>
    /// Discrete physical measurement recorded during an experiment.
    /// Captures expected target, actual observed value, measurement error, and confidence.
    /// Free of heap allocations.
    /// </summary>
    public readonly struct ExperimentMeasurement : IEquatable<ExperimentMeasurement>
    {
        public readonly string MeasurementType;
        public readonly float ExpectedValue;
        public readonly float ObservedValue;
        public readonly string Unit;
        public readonly float MeasurementError;
        public readonly float Confidence;

        public float Deviation => ObservedValue - ExpectedValue;

        public float DeviationRatio => MathF.Abs(ExpectedValue) > 0.0001f
            ? (ObservedValue - ExpectedValue) / ExpectedValue
            : 0f;

        public ExperimentMeasurement(
            string measurementType,
            float expectedValue,
            float observedValue,
            string unit = "units",
            float measurementError = 0.05f,
            float confidence = 0.80f)
        {
            MeasurementType = measurementType ?? "GenericMeasurement";
            ExpectedValue = expectedValue;
            ObservedValue = observedValue;
            Unit = unit ?? "units";
            MeasurementError = Math.Max(0f, measurementError);
            Confidence = Math.Clamp(confidence, 0.01f, 1.0f);
        }

        public bool Equals(ExperimentMeasurement other)
        {
            return string.Equals(MeasurementType, other.MeasurementType, StringComparison.Ordinal) &&
                   MathF.Abs(ExpectedValue - other.ExpectedValue) < 0.001f &&
                   MathF.Abs(ObservedValue - other.ObservedValue) < 0.001f &&
                   string.Equals(Unit, other.Unit, StringComparison.Ordinal) &&
                   MathF.Abs(MeasurementError - other.MeasurementError) < 0.001f &&
                   MathF.Abs(Confidence - other.Confidence) < 0.001f;
        }

        public override bool Equals(object obj) => obj is ExperimentMeasurement other && Equals(other);

        public override int GetHashCode()
        {
            return HashCode.Combine(MeasurementType, ExpectedValue, ObservedValue, Unit, MeasurementError, Confidence);
        }

        public static bool operator ==(ExperimentMeasurement left, ExperimentMeasurement right) => left.Equals(right);
        public static bool operator !=(ExperimentMeasurement left, ExperimentMeasurement right) => !left.Equals(right);
    }
}
