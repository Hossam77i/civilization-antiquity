using System;
using System.Collections.Generic;
using Game.Science.Candidates;
using Game.Science.Experiments;
using Game.Science.Materials;
using Game.Science.Validation;

namespace Game.Science.Technology
{
    /// <summary>
    /// Generates historically and physically grounded technological identities.
    /// Derives names deterministically from physical inputs, thermal conditions, and process tags,
    /// rejecting arbitrary tech-tree labels.
    /// </summary>
    public static class TechnologyNamingHelper
    {
        public static string GenerateTechnologyName(
            ValidatedProcess process,
            CapabilityCandidate candidate)
        {
            if (process == null) return "Generic Technological Capability";

            // 1. Domain-specific contextual naming
            if (process.Domain == ScientificDomain.Metallurgy)
            {
                uint primaryOut = process.OutputMaterials.Count > 0 ? process.OutputMaterials[0].MaterialId : 0;
                bool hasArsenic = false;
                bool hasCopper = false;

                for (int i = 0; i < process.InputMaterials.Count; i++)
                {
                    uint inId = process.InputMaterials[i].MaterialId;
                    if (inId == StandardHistoricalMaterials.ArsenicMineralOreId) hasArsenic = true;
                    if (inId == StandardHistoricalMaterials.RefinedCopperId || inId == StandardHistoricalMaterials.MalachiteCopperOreId) hasCopper = true;
                }

                if (hasCopper && hasArsenic)
                {
                    return "Arsenical Bronze Co-Smelted Alloying Process";
                }
                if (process.OperatingTemperatureMaxC >= 1150f && process.RequiresForcedDraft)
                {
                    return "High-Draft Refractory Tuyere Smelting";
                }
                if (process.RequiresForcedDraft)
                {
                    return "Forced-Draft Blast Tuyere Pyrotechnic Smelting";
                }
                return $"High-Temperature {candidate?.Title ?? "Metallurgical"} Smelting Process";
            }

            if (process.Domain == ScientificDomain.AgronomyAndBotany)
            {
                if (process.Title.IndexOf("Saline", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    process.EnvironmentalConstraints.IndexOf("Salin", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return "Furrow Salt-Leaching & Alluvial Drainage Technique";
                }
                return $"Agricultural {candidate?.Title ?? "Field Crop Adaptation"} Technique";
            }

            if (process.Domain == ScientificDomain.CeramicsAndRefractories)
            {
                if (process.OperatingTemperatureMaxC >= 1200f)
                {
                    return "High-Alumina Refractory Crucible Lining";
                }
                return "Insulated Kiln Refractory Construction";
            }

            // Fallback: candidate title + standardized specification
            return candidate != null ? $"{candidate.Title} Specification" : $"{process.Title} Standard";
        }

        public static string ComputeCapabilitySignature(
            ScientificDomain domain,
            uint primaryOutputMaterialId,
            IReadOnlyList<string> equipmentTags,
            TechnologyScalabilityTier scalability)
        {
            // Deterministic canonical signature for deduplicating convergent technological pathways
            var tagsList = equipmentTags != null ? new System.Collections.Generic.List<string>(equipmentTags) : new System.Collections.Generic.List<string>();
            tagsList.Sort(StringComparer.Ordinal);
            string joinedTags = string.Join(",", tagsList);

            return $"{domain}:{primaryOutputMaterialId}:{joinedTags}:{(byte)scalability}";
        }
    }
}
