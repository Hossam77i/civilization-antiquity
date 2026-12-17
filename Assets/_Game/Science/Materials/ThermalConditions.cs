using System;

namespace Game.Science.Materials
{
    /// <summary>
    /// Encapsulates the thermodynamic reaction conditions required for thermal material transformation.
    /// Evaluates achievable reaction temperatures based on fuel combustion energetics,
    /// furnace thermal insulation, forced air draught (bellows), and artisan skill.
    /// Pure struct; zero managed heap allocations.
    /// </summary>
    public readonly struct ThermalConditions : IEquatable<ThermalConditions>
    {
        public readonly float RequiredTemperatureCelsius;
        public readonly float MaximumAllowableTemperatureCelsius;
        public readonly float SustainedDurationHours;
        public readonly AtmosphereType RequiredAtmosphere;
        public readonly bool RequiresForcedDraft;

        public ThermalConditions(
            float requiredTempCelsius,
            float maxTempCelsius,
            float durationHours,
            AtmosphereType atmosphere = AtmosphereType.UncontrolledOxidizing,
            bool requiresForcedDraft = false)
        {
            RequiredTemperatureCelsius = requiredTempCelsius;
            MaximumAllowableTemperatureCelsius = Math.Max(requiredTempCelsius, maxTempCelsius);
            SustainedDurationHours = Math.Max(0.1f, durationHours);
            RequiredAtmosphere = atmosphere;
            RequiresForcedDraft = requiresForcedDraft;
        }

        /// <summary>
        /// Calculates the actual sustained temperature achievable by a workshop given its fuel,
        /// draught equipment (e.g. leather tuyère bellows), furnace insulation tier, and artisan skill.
        /// </summary>
        public static float CalculateAchievableTemperature(
            FuelType fuel,
            bool hasForcedDraftBellows,
            float furnaceApparatusTier,
            float operatorSkillRatio)
        {
            float baseCombustionTemp = fuel switch
            {
                FuelType.GreenWood => 650f,
                FuelType.DryHardwood => 800f,
                FuelType.Charcoal => 1050f,
                FuelType.MineralCoal => 1150f,
                FuelType.Coke => 1300f,
                _ => 250f // Human/animal low heat
            };

            // Forced draught (bellows) dramatically increases oxygen delivery and peak flame temp
            float draftBonus = hasForcedDraftBellows ? 220f : 0f;

            // Furnace insulation and refractory lining retain radiant heat
            float insulationBonus = Math.Clamp(furnaceApparatusTier, 0f, 1.5f) * 120f;

            // Operator skill: skilled stoker optimizes air-to-fuel ratio, dampers, and tuyère placement
            float skillBonus = Math.Clamp(operatorSkillRatio, 0f, 1.0f) * 60f;

            return baseCombustionTemp + draftBonus + insulationBonus + skillBonus;
        }

        public bool IsFeasible(
            FuelType availableFuel,
            bool hasForcedDraft,
            float furnaceTier,
            float operatorSkillRatio,
            out float achievableTemp,
            out string failureReason)
        {
            achievableTemp = CalculateAchievableTemperature(availableFuel, hasForcedDraft, furnaceTier, operatorSkillRatio);

            if (RequiresForcedDraft && !hasForcedDraft)
            {
                failureReason = "Process requires forced draught (tuyère bellows) to inject pressurized oxygen.";
                return false;
            }

            if (achievableTemp < RequiredTemperatureCelsius)
            {
                failureReason = $"Thermal deficit: process requires {RequiredTemperatureCelsius:F0}°C, but achievable temperature is only {achievableTemp:F0}°C.";
                return false;
            }

            failureReason = null;
            return true;
        }

        public bool Equals(ThermalConditions other)
        {
            return MathF.Abs(RequiredTemperatureCelsius - other.RequiredTemperatureCelsius) < 0.1f &&
                   MathF.Abs(MaximumAllowableTemperatureCelsius - other.MaximumAllowableTemperatureCelsius) < 0.1f &&
                   MathF.Abs(SustainedDurationHours - other.SustainedDurationHours) < 0.01f &&
                   RequiredAtmosphere == other.RequiredAtmosphere &&
                   RequiresForcedDraft == other.RequiresForcedDraft;
        }

        public override bool Equals(object obj) => obj is ThermalConditions other && Equals(other);

        public override int GetHashCode()
        {
            return HashCode.Combine(
                RequiredTemperatureCelsius,
                MaximumAllowableTemperatureCelsius,
                SustainedDurationHours,
                (byte)RequiredAtmosphere,
                RequiresForcedDraft);
        }

        public static bool operator ==(ThermalConditions left, ThermalConditions right) => left.Equals(right);
        public static bool operator !=(ThermalConditions left, ThermalConditions right) => !left.Equals(right);
    }
}
