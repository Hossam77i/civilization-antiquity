using System;

namespace Game.Science.Candidates
{
    /// <summary>
    /// Explicit quantitative and diagnostic result produced by the PhysicalFeasibilityEngine.
    /// Pure readonly struct; zero heap allocations.
    /// Preserves critical epistemic distinction: Unknown != Infeasible.
    /// </summary>
    public readonly struct PhysicalFeasibilityResult : IEquatable<PhysicalFeasibilityResult>
    {
        public readonly FeasibilityStatus Status;
        public readonly FeasibilityDiagnosticReason Diagnostics;
        public readonly float FeasibilityScore;
        public readonly float RequiredTemperatureC;
        public readonly float MaxAchievableTemperatureC;
        public readonly string PrimaryBlockerDescription;

        public bool IsFeasible => Status == FeasibilityStatus.Feasible || Status == FeasibilityStatus.ConditionallyFeasible;
        public bool IsInfeasible => Status == FeasibilityStatus.Infeasible;
        public bool IsUnknown => Status == FeasibilityStatus.Unknown;
        public bool IsConditionallyFeasible => Status == FeasibilityStatus.ConditionallyFeasible;

        public PhysicalFeasibilityResult(
            FeasibilityStatus status,
            FeasibilityDiagnosticReason diagnostics,
            float score,
            float requiredTempC = 0f,
            float maxAchievableTempC = 0f,
            string blocker = null)
        {
            Status = status;
            Diagnostics = diagnostics;
            FeasibilityScore = Math.Clamp(score, 0f, 1.0f);
            RequiredTemperatureC = requiredTempC;
            MaxAchievableTemperatureC = maxAchievableTempC;
            PrimaryBlockerDescription = blocker ?? string.Empty;
        }

        public bool Equals(PhysicalFeasibilityResult other)
        {
            return Status == other.Status &&
                   Diagnostics == other.Diagnostics &&
                   MathF.Abs(FeasibilityScore - other.FeasibilityScore) < 0.001f &&
                   MathF.Abs(RequiredTemperatureC - other.RequiredTemperatureC) < 0.1f &&
                   MathF.Abs(MaxAchievableTemperatureC - other.MaxAchievableTemperatureC) < 0.1f &&
                   PrimaryBlockerDescription == other.PrimaryBlockerDescription;
        }

        public override bool Equals(object obj) => obj is PhysicalFeasibilityResult other && Equals(other);

        public override int GetHashCode()
        {
            return HashCode.Combine(Status, Diagnostics, FeasibilityScore, RequiredTemperatureC, MaxAchievableTemperatureC);
        }

        public static bool operator ==(PhysicalFeasibilityResult left, PhysicalFeasibilityResult right) => left.Equals(right);
        public static bool operator !=(PhysicalFeasibilityResult left, PhysicalFeasibilityResult right) => !left.Equals(right);
    }
}
