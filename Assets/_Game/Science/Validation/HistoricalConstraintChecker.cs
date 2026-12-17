using System;
using System.Collections.Generic;
using Game.Science.Candidates;

namespace Game.Science.Validation
{
    /// <summary>
    /// Validates historical and physical era plausibility constraints.
    /// Prevents Bronze Age civilizations from validating modern anachronisms (e.g. electrical instrumentation,
    /// industrial machine tooling, synthetic polymer chemistry) unless required foundational knowledge and apparatus exist.
    /// </summary>
    public static class HistoricalConstraintChecker
    {
        // Anachronistic equipment tags strictly impossible in ancient/bronze/classical eras without precursors
        private static readonly HashSet<string> AnachronisticEquipmentTags = new(StringComparer.OrdinalIgnoreCase)
        {
            "semiconductor_lithography",
            "electrical_dynamo",
            "internal_combustion_cylinder",
            "vacuum_tube",
            "mass_spectrometer",
            "steam_boiler_high_pressure",
            "laser_optics"
        };

        public static bool ValidateHistoricalPlausibility(
            CapabilityCandidate candidate,
            IReadOnlyList<string> requiredEquipmentTags,
            out string blockerDescription)
        {
            // 1. Check anachronistic equipment tags
            if (requiredEquipmentTags != null)
            {
                for (int i = 0; i < requiredEquipmentTags.Count; i++)
                {
                    string tag = requiredEquipmentTags[i];
                    if (AnachronisticEquipmentTags.Contains(tag))
                    {
                        blockerDescription = $"Historical era violation: Equipment '{tag}' exceeds civilization technological capability.";
                        return false;
                    }
                }
            }

            // 2. Check thermal upper ceiling for ancient pyrotechnics without industrial refractory bricks (> 1500°C)
            if (candidate != null && candidate.Process != null && candidate.Process.ProposedTemperatureC > 1500f)
            {
                blockerDescription = $"Thermodynamic era violation: Temperature {candidate.Process.ProposedTemperatureC:F0}°C exceeds pre-industrial refractory limits.";
                return false;
            }

            blockerDescription = string.Empty;
            return true;
        }

        public static bool ValidateHistoricalEquipment(
            IReadOnlyList<string> requiredEquipmentTags,
            float operatingTemperatureC,
            out string blockerDescription)
        {
            if (requiredEquipmentTags != null)
            {
                for (int i = 0; i < requiredEquipmentTags.Count; i++)
                {
                    string tag = requiredEquipmentTags[i];
                    if (AnachronisticEquipmentTags.Contains(tag))
                    {
                        blockerDescription = $"Historical era violation: Equipment '{tag}' exceeds civilization technological capability.";
                        return false;
                    }
                }
            }

            if (operatingTemperatureC > 1500f)
            {
                blockerDescription = $"Thermodynamic era violation: Temperature {operatingTemperatureC:F0}°C exceeds pre-industrial refractory limits.";
                return false;
            }

            blockerDescription = string.Empty;
            return true;
        }
    }
}
