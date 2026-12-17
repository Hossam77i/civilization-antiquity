using System;
using Game.Science.Materials;

namespace Game.Science.Experiments
{
    /// <summary>
    /// Value-type capturing real physical thermodynamic and operational process conditions
    /// achieved during an empirical trial.
    /// </summary>
    public readonly struct ExperimentProcessConditions : IEquatable<ExperimentProcessConditions>
    {
        public readonly float RequiredTemperatureC;
        public readonly float AchievedTemperatureC;
        public readonly float RequiredDurationHours;
        public readonly float ActualDurationHours;
        public readonly FuelType Fuel;
        public readonly float ConsumedFuelKg;
        public readonly AtmosphereType Atmosphere;
        public readonly bool ForcedDraft;
        public readonly float FurnaceTier;
        public readonly float EnvironmentalContamination;

        public bool ThermalRequirementSatisfied => AchievedTemperatureC >= RequiredTemperatureC;

        public ExperimentProcessConditions(
            float requiredTempC,
            float achievedTempC,
            float requiredDurationHours,
            float actualDurationHours,
            FuelType fuel,
            float consumedFuelKg,
            AtmosphereType atmosphere,
            bool forcedDraft,
            float furnaceTier,
            float environmentalContamination = 0.05f)
        {
            RequiredTemperatureC = requiredTempC;
            AchievedTemperatureC = achievedTempC;
            RequiredDurationHours = requiredDurationHours;
            ActualDurationHours = actualDurationHours;
            Fuel = fuel;
            ConsumedFuelKg = MathF.Max(0f, consumedFuelKg);
            Atmosphere = atmosphere;
            ForcedDraft = forcedDraft;
            FurnaceTier = Math.Clamp(furnaceTier, 0.05f, 1.0f);
            EnvironmentalContamination = Math.Clamp(environmentalContamination, 0.0f, 1.0f);
        }

        public bool Equals(ExperimentProcessConditions other)
        {
            return MathF.Abs(RequiredTemperatureC - other.RequiredTemperatureC) < 0.1f &&
                   MathF.Abs(AchievedTemperatureC - other.AchievedTemperatureC) < 0.1f &&
                   MathF.Abs(RequiredDurationHours - other.RequiredDurationHours) < 0.1f &&
                   MathF.Abs(ActualDurationHours - other.ActualDurationHours) < 0.1f &&
                   Fuel == other.Fuel &&
                   MathF.Abs(ConsumedFuelKg - other.ConsumedFuelKg) < 0.01f &&
                   Atmosphere == other.Atmosphere &&
                   ForcedDraft == other.ForcedDraft &&
                   MathF.Abs(FurnaceTier - other.FurnaceTier) < 0.01f &&
                   MathF.Abs(EnvironmentalContamination - other.EnvironmentalContamination) < 0.01f;
        }

        public override bool Equals(object obj) => obj is ExperimentProcessConditions other && Equals(other);

        public override int GetHashCode()
        {
            HashCode hash = new HashCode();
            hash.Add(RequiredTemperatureC);
            hash.Add(AchievedTemperatureC);
            hash.Add(RequiredDurationHours);
            hash.Add(ActualDurationHours);
            hash.Add((int)Fuel);
            hash.Add(ConsumedFuelKg);
            hash.Add((int)Atmosphere);
            hash.Add(ForcedDraft);
            hash.Add(FurnaceTier);
            hash.Add(EnvironmentalContamination);
            return hash.ToHashCode();
        }

        public static bool operator ==(ExperimentProcessConditions left, ExperimentProcessConditions right) => left.Equals(right);
        public static bool operator !=(ExperimentProcessConditions left, ExperimentProcessConditions right) => !left.Equals(right);
    }
}
