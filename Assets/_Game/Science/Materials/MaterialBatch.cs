using System;
using System.Collections.Generic;

namespace Game.Science.Materials
{
    /// <summary>
    /// Physical instance of material situated in a workshop, furnace crucible, or warehouse.
    /// Tracks discrete physical mass (in kg), purity, temperature, impurities, and processing provenance.
    /// Strictly conserves physical mass across operations.
    /// </summary>
    public sealed class MaterialBatch
    {
        public uint BatchId { get; }
        public uint MaterialId { get; }
        public float MassKg { get; private set; }
        public MaterialState State { get; set; }
        public float TemperatureCelsius { get; set; }
        public float Purity { get; private set; } // 0.0 (Unrefined) to 1.0 (Pure)
        public float Quality { get; set; }        // 0.0 to 1.0 composite craft quality

        private readonly List<MaterialImpurity> _impurities;
        public IReadOnlyList<MaterialImpurity> Impurities => _impurities;

        public MaterialPropertyVector Properties { get; private set; }
        public string Provenance { get; set; }
        public ushort ProcessingStepsCount { get; private set; }

        public MaterialBatch(
            uint batchId,
            uint materialId,
            float massKg,
            MaterialState state,
            MaterialPropertyVector baseProperties,
            float temperatureCelsius = 25f,
            float purity = 0.95f,
            float quality = 0.80f,
            string provenance = "NativeExtraction",
            IEnumerable<MaterialImpurity> impurities = null)
        {
            BatchId = batchId;
            MaterialId = materialId;
            MassKg = Math.Max(0f, massKg);
            State = state;
            TemperatureCelsius = temperatureCelsius;
            Purity = Math.Clamp(purity, 0.01f, 1.0f);
            Quality = Math.Clamp(quality, 0f, 1.0f);
            Provenance = provenance ?? "Unknown";
            ProcessingStepsCount = 0;

            _impurities = new List<MaterialImpurity>(4);
            if (impurities != null)
            {
                foreach (var imp in impurities)
                {
                    _impurities.Add(imp);
                }
            }

            RecalculateProperties(baseProperties);
        }

        public void AddMass(float additionalKg)
        {
            if (additionalKg <= 0f) return;
            MassKg += additionalKg;
        }

        public float DeductMass(float desiredKg)
        {
            if (desiredKg <= 0f) return 0f;
            float extracted = Math.Min(MassKg, desiredKg);
            MassKg -= extracted;
            return extracted;
        }

        public void AddImpurity(MaterialImpurity impurity, MaterialPropertyVector baseProperties)
        {
            _impurities.Add(impurity);
            RecalculateProperties(baseProperties);
        }

        public void SetPurity(float newPurity, MaterialPropertyVector baseProperties)
        {
            Purity = Math.Clamp(newPurity, 0.01f, 1.0f);
            RecalculateProperties(baseProperties);
        }

        public void SetProperties(MaterialPropertyVector updatedProperties)
        {
            Properties = updatedProperties;
        }

        public void IncrementProcessingStep(string stepDescription)
        {
            ProcessingStepsCount++;
            if (!string.IsNullOrEmpty(stepDescription))
            {
                Provenance = $"{Provenance} > {stepDescription}";
            }
        }

        private void RecalculateProperties(MaterialPropertyVector baseProperties)
        {
            // Calculate aggregate impurity penalty
            float totalPenalty = (1.0f - Purity) * 0.50f;
            for (int i = 0; i < _impurities.Count; i++)
            {
                totalPenalty += _impurities[i].Concentration * _impurities[i].Harmfulness;
            }

            Properties = baseProperties.WithImpurityPenalty(Math.Clamp(totalPenalty, 0f, 0.85f));
        }
    }
}
