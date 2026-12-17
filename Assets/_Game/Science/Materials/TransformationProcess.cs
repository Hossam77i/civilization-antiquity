using System;
using System.Collections.Generic;
using Game.International.Labor;

namespace Game.Science.Materials
{
    /// <summary>
    /// Scalable physical transformation recipe representing smelting, alloying, calcination,
    /// firing, sintering, or chemical refining.
    /// Strictly enforces physical mass conservation:
    /// Sum(Inputs) == Sum(Outputs) + Sum(Byproducts) + Sum(Losses/Emissions).
    /// </summary>
    public sealed class TransformationProcess
    {
        public uint ProcessId { get; }
        public string CanonicalTag { get; }
        public string DisplayName { get; }
        public ScientificDomain Domain { get; }
        public ThermalConditions Thermal { get; }
        public float MinimumFurnaceTier { get; }
        public float RequiredLaborHours { get; }
        public FuelType RequiredFuelType { get; }
        public float RequiredFuelMassKg { get; }
        public IReadOnlyList<string> RequiredEquipmentTags { get; }
        public SkillTier MinimumOperatorSkill { get; }
        public uint RequiredKnowledgeId { get; }

        public IReadOnlyList<MassInputComponent> Inputs { get; }
        public IReadOnlyList<MassOutputComponent> Outputs { get; }
        public MaterialPropertyVector BaseResultingProperties { get; }

        public float TotalInputMassKg { get; }
        public float TotalOutputMassKg { get; }

        public TransformationProcess(
            uint processId,
            string canonicalTag,
            string displayName,
            ScientificDomain domain,
            ThermalConditions thermal,
            float minFurnaceTier,
            float laborHours,
            FuelType fuelType,
            float fuelMassKg,
            IReadOnlyList<MassInputComponent> inputs,
            IReadOnlyList<MassOutputComponent> outputs,
            MaterialPropertyVector baseResultingProperties,
            IReadOnlyList<string> requiredEquipmentTags = null,
            SkillTier minSkill = SkillTier.TierI_Apprentice,
            uint requiredKnowledgeId = 0)
        {
            ProcessId = processId;
            CanonicalTag = canonicalTag ?? throw new ArgumentNullException(nameof(canonicalTag));
            DisplayName = displayName ?? canonicalTag;
            Domain = domain;
            Thermal = thermal;
            MinimumFurnaceTier = Math.Max(0f, minFurnaceTier);
            RequiredLaborHours = Math.Max(0.1f, laborHours);
            RequiredFuelType = fuelType;
            RequiredFuelMassKg = Math.Max(0f, fuelMassKg);
            Inputs = inputs ?? Array.Empty<MassInputComponent>();
            Outputs = outputs ?? Array.Empty<MassOutputComponent>();
            BaseResultingProperties = baseResultingProperties;
            RequiredEquipmentTags = requiredEquipmentTags ?? Array.Empty<string>();
            MinimumOperatorSkill = minSkill;
            RequiredKnowledgeId = requiredKnowledgeId;

            // Compute total mass sums
            float totalIn = 0f;
            for (int i = 0; i < Inputs.Count; i++) totalIn += Inputs[i].MassKg;

            float totalOut = 0f;
            for (int i = 0; i < Outputs.Count; i++) totalOut += Outputs[i].MassKg;

            TotalInputMassKg = totalIn;
            TotalOutputMassKg = totalOut;

            ValidateConservation();
        }

        /// <summary>
        /// Audits strict physical mass conservation across the transformation.
        /// Throws if any mass discrepancy exceeding 0.001 kg is detected.
        /// </summary>
        public void ValidateConservation()
        {
            if (Inputs.Count == 0 || Outputs.Count == 0)
            {
                throw new InvalidOperationException($"Process '{CanonicalTag}' must define non-empty inputs and outputs.");
            }

            float delta = MathF.Abs(TotalInputMassKg - TotalOutputMassKg);
            if (delta > 0.001f)
            {
                throw new InvalidOperationException(
                    $"TransformationProcess '{CanonicalTag}' violates mass conservation! " +
                    $"Total Inputs ({TotalInputMassKg:F4} kg) != Total Outputs + Losses ({TotalOutputMassKg:F4} kg). Delta: {delta:F5} kg.");
            }
        }

        public bool HasPrimaryOutput(out MassOutputComponent primary)
        {
            for (int i = 0; i < Outputs.Count; i++)
            {
                if (Outputs[i].IsPrimaryTarget)
                {
                    primary = Outputs[i];
                    return true;
                }
            }
            primary = default;
            return false;
        }
    }
}
