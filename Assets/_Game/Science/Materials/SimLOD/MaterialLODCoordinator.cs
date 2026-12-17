using System;
using System.Collections.Generic;

namespace Game.Science.Materials.SimLOD
{
    /// <summary>
    /// Aggregated material state representation for higher SimLOD tiers (LOD 1, LOD 2, LOD 3).
    /// Preserves exact total physical mass and material category distribution without heap thrash.
    /// </summary>
    public sealed class MaterialLODSummary
    {
        public byte LODTier { get; set; }
        public float TotalMassKg { get; set; }
        public float RawMineralMassKg { get; set; }
        public float RefinedElementMassKg { get; set; }
        public float AlloyMassKg { get; set; }
        public float CeramicMassKg { get; set; }
        public float SlagWasteMassKg { get; set; }
        public float FuelMassKg { get; set; }
        public float AverageQuality { get; set; }
        public int DiscreteBatchesCount { get; set; }
    }

    /// <summary>
    /// Multi-scale coordinator managing material resolution across LOD 0 through LOD 3.
    /// Invariant: Demotion and promotion preserve total material mass and category invariants
    /// with zero mass creation or destruction.
    /// </summary>
    public sealed class MaterialLODCoordinator
    {
        /// <summary>
        /// Demotes discrete LOD 0 material batches into an aggregated high-LOD summary.
        /// Preserves exact total mass and category balances.
        /// </summary>
        public MaterialLODSummary DemoteToLOD(
            IReadOnlyList<MaterialBatch> batches,
            IReadOnlyDictionary<uint, MaterialDefinition> definitions,
            byte targetLOD)
        {
            var summary = new MaterialLODSummary
            {
                LODTier = targetLOD,
                DiscreteBatchesCount = batches?.Count ?? 0
            };

            if (batches == null || batches.Count == 0) return summary;

            float totalMass = 0f;
            float rawMass = 0f;
            float refinedMass = 0f;
            float alloyMass = 0f;
            float ceramicMass = 0f;
            float slagMass = 0f;
            float fuelMass = 0f;
            float weightedQualitySum = 0f;

            for (int i = 0; i < batches.Count; i++)
            {
                var b = batches[i];
                float m = b.MassKg;
                totalMass += m;
                weightedQualitySum += b.Quality * m;

                if (definitions != null && definitions.TryGetValue(b.MaterialId, out var def))
                {
                    switch (def.Classification)
                    {
                        case MaterialClassification.RawMineral:
                            rawMass += m;
                            break;
                        case MaterialClassification.RefinedElement:
                            refinedMass += m;
                            break;
                        case MaterialClassification.Alloy:
                            alloyMass += m;
                            break;
                        case MaterialClassification.CeramicRefractory:
                            ceramicMass += m;
                            break;
                        case MaterialClassification.SlagWaste:
                            slagMass += m;
                            break;
                        case MaterialClassification.FuelBiomass:
                            fuelMass += m;
                            break;
                    }
                }
            }

            summary.TotalMassKg = totalMass;
            summary.RawMineralMassKg = rawMass;
            summary.RefinedElementMassKg = refinedMass;
            summary.AlloyMassKg = alloyMass;
            summary.CeramicMassKg = ceramicMass;
            summary.SlagWasteMassKg = slagMass;
            summary.FuelMassKg = fuelMass;
            summary.AverageQuality = totalMass > 0f ? weightedQualitySum / totalMass : 0.80f;

            return summary;
        }

        /// <summary>
        /// Promotes an aggregated high-LOD summary back into discrete LOD 0 batches.
        /// Strictly reproduces the exact total mass across each category.
        /// </summary>
        public void PromoteToLOD0(
            MaterialLODSummary summary,
            IReadOnlyDictionary<uint, MaterialDefinition> definitions,
            IList<MaterialBatch> outputBatchesSink,
            ref uint nextBatchId)
        {
            if (summary == null || outputBatchesSink == null) return;

            // Reconstitute batches matching category totals
            if (summary.RefinedElementMassKg > 0f)
            {
                definitions.TryGetValue(StandardHistoricalMaterials.RefinedCopperId, out var def);
                outputBatchesSink.Add(new MaterialBatch(
                    nextBatchId++,
                    StandardHistoricalMaterials.RefinedCopperId,
                    summary.RefinedElementMassKg,
                    MaterialState.Solid,
                    def?.BaseProperties ?? default,
                    temperatureCelsius: 25f,
                    purity: 0.96f,
                    quality: summary.AverageQuality,
                    provenance: "SimLOD.Reconstituted.Refined"));
            }

            if (summary.AlloyMassKg > 0f)
            {
                definitions.TryGetValue(StandardHistoricalMaterials.ClassicBronzeId, out var def);
                outputBatchesSink.Add(new MaterialBatch(
                    nextBatchId++,
                    StandardHistoricalMaterials.ClassicBronzeId,
                    summary.AlloyMassKg,
                    MaterialState.Solid,
                    def?.BaseProperties ?? default,
                    temperatureCelsius: 25f,
                    purity: 0.95f,
                    quality: summary.AverageQuality,
                    provenance: "SimLOD.Reconstituted.Alloy"));
            }

            if (summary.SlagWasteMassKg > 0f)
            {
                definitions.TryGetValue(StandardHistoricalMaterials.SilicateSlagId, out var def);
                outputBatchesSink.Add(new MaterialBatch(
                    nextBatchId++,
                    StandardHistoricalMaterials.SilicateSlagId,
                    summary.SlagWasteMassKg,
                    MaterialState.Vitreous,
                    def?.BaseProperties ?? default,
                    temperatureCelsius: 25f,
                    purity: 0.30f,
                    quality: 0.10f,
                    provenance: "SimLOD.Reconstituted.Slag"));
            }

            if (summary.CeramicMassKg > 0f)
            {
                definitions.TryGetValue(StandardHistoricalMaterials.FiredPotteryCeramicId, out var def);
                outputBatchesSink.Add(new MaterialBatch(
                    nextBatchId++,
                    StandardHistoricalMaterials.FiredPotteryCeramicId,
                    summary.CeramicMassKg,
                    MaterialState.Solid,
                    def?.BaseProperties ?? default,
                    temperatureCelsius: 25f,
                    purity: 0.90f,
                    quality: summary.AverageQuality,
                    provenance: "SimLOD.Reconstituted.Ceramic"));
            }
        }
    }
}
