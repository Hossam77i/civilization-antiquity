using System;
using System.Collections.Generic;

namespace Game.Science.Retooling
{
    /// <summary>
    /// Explicit physical capital apparatus installed in a workshop.
    /// Dictates thermodynamic, draft, volumetric, and precision boundaries for crafting recipes.
    /// Free of UnityEngine dependencies; strictly deterministic.
    /// </summary>
    public sealed class WorkshopEquipment
    {
        public uint EquipmentId { get; init; }
        public string Name { get; init; }
        public ApparatusSubsystemType Subsystem { get; init; }
        public float MaxTemperatureC { get; init; }
        public float ThermalStability { get; init; }
        public float CapacityKg { get; init; }
        public float PrecisionRating { get; init; }
        public bool DraftCapability { get; init; }
        public float PressureTolerance { get; init; }
        public float Durability { get; private set; } // 0.0 to 1.0 (1.0 = pristine)
        public float WearRate { get; init; }
        public float MeasurementCapability { get; init; }
        public IReadOnlyList<string> EquipmentTags { get; init; }
        public bool IsOperational => Durability > 0.15f;

        public WorkshopEquipment(
            uint equipmentId,
            string name,
            ApparatusSubsystemType subsystem,
            float maxTempC,
            float thermalStability,
            float capacityKg,
            float precisionRating,
            bool draftCapability,
            float pressureTolerance,
            float durability = 1.0f,
            float wearRate = 0.01f,
            float measurementCapability = 0.50f,
            IReadOnlyList<string> equipmentTags = null)
        {
            EquipmentId = equipmentId;
            Name = name ?? "Standard Workshop Apparatus";
            Subsystem = subsystem;
            MaxTemperatureC = MathF.Max(0f, maxTempC);
            ThermalStability = Math.Clamp(thermalStability, 0.05f, 1.0f);
            CapacityKg = MathF.Max(0.1f, capacityKg);
            PrecisionRating = Math.Clamp(precisionRating, 0.01f, 1.0f);
            DraftCapability = draftCapability;
            PressureTolerance = MathF.Max(1.0f, pressureTolerance);
            Durability = Math.Clamp(durability, 0.0f, 1.0f);
            WearRate = Math.Clamp(wearRate, 0.0001f, 0.20f);
            MeasurementCapability = Math.Clamp(measurementCapability, 0.05f, 1.0f);
            EquipmentTags = equipmentTags ?? Array.Empty<string>();
        }

        public bool HasTag(string tag)
        {
            if (string.IsNullOrEmpty(tag) || EquipmentTags == null) return false;
            for (int i = 0; i < EquipmentTags.Count; i++)
            {
                if (string.Equals(EquipmentTags[i], tag, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public bool CanSupportProcess(float requiredTempC, float batchMassKg, bool requiresForcedDraft, IReadOnlyList<string> requiredTags)
        {
            if (!IsOperational) return false;
            if (requiredTempC > MaxTemperatureC) return false;
            if (batchMassKg > CapacityKg) return false;
            if (requiresForcedDraft && !DraftCapability) return false;

            if (requiredTags != null)
            {
                for (int i = 0; i < requiredTags.Count; i++)
                {
                    if (!HasTag(requiredTags[i]))
                        return false;
                }
            }

            return true;
        }

        public void ApplyWear(float batchCount = 1f)
        {
            Durability = Math.Clamp(Durability - (WearRate * batchCount), 0.0f, 1.0f);
        }

        public void Repair(float amount)
        {
            Durability = Math.Clamp(Durability + MathF.Max(0f, amount), 0.0f, 1.0f);
        }
    }
}
