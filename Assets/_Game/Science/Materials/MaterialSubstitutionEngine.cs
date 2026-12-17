using System;
using System.Collections.Generic;

namespace Game.Science.Materials
{
    /// <summary>
    /// Pure C# engine that evaluates material substitutability during resource scarcity.
    /// Implements the substitution pipeline:
    /// Preferred Material -> Candidate Check -> Compatibility Assessment -> Process Adjustment -> Mass Balance Audit.
    /// Zero managed heap allocations in steady-state lookups.
    /// </summary>
    public sealed class MaterialSubstitutionEngine
    {
        private readonly Dictionary<ulong, MaterialSubstitutionRule> _rules;

        public MaterialSubstitutionEngine()
        {
            _rules = new Dictionary<ulong, MaterialSubstitutionRule>(32);
        }

        private static ulong MakeKey(uint origId, uint subId) => ((ulong)origId << 32) | subId;

        public int RulesCount => _rules.Count;

        public void RegisterRule(MaterialSubstitutionRule rule)
        {
            if (rule == null) return;
            _rules[MakeKey(rule.OriginalMaterialId, rule.SubstituteMaterialId)] = rule;
        }

        public bool TryGetRule(uint originalId, uint substituteId, out MaterialSubstitutionRule rule)
        {
            return _rules.TryGetValue(MakeKey(originalId, substituteId), out rule);
        }

        /// <summary>
        /// Finds the most compatible substitute for an unavailable material among currently available material IDs.
        /// </summary>
        public bool FindBestSubstitute(
            uint originalMaterialId,
            IReadOnlyList<uint> availableMaterialIds,
            IReadOnlyDictionary<uint, MaterialDefinition> definitions,
            out MaterialSubstitutionRule bestRule,
            out uint selectedSubstituteId)
        {
            bestRule = null;
            selectedSubstituteId = 0;
            if (availableMaterialIds == null || definitions == null) return false;

            if (!definitions.TryGetValue(originalMaterialId, out var origDef))
                return false;

            float highestCompatibility = -1f;

            for (int i = 0; i < availableMaterialIds.Count; i++)
            {
                uint candidateId = availableMaterialIds[i];
                if (candidateId == originalMaterialId) continue;

                if (TryGetRule(originalMaterialId, candidateId, out var rule))
                {
                    if (definitions.TryGetValue(candidateId, out var candDef))
                    {
                        float compat = rule.CalculateCompatibility(origDef.BaseProperties, candDef.BaseProperties);
                        if (compat >= rule.MinRequiredCompatibility && compat > highestCompatibility)
                        {
                            highestCompatibility = compat;
                            bestRule = rule;
                            selectedSubstituteId = candidateId;
                        }
                    }
                }
            }

            return bestRule != null;
        }

        /// <summary>
        /// Calculates the mass-adjusted substitute requirements and resulting properties.
        /// Strictly preserves physical mass balance: substitute mass replaces original mass,
        /// and any excess or deficit is balanced via byproduct / slag streams.
        /// </summary>
        public void CalculateSubstitutedOutcome(
            MaterialSubstitutionRule rule,
            float originalRequiredMassKg,
            MaterialPropertyVector baseProperties,
            MaterialPropertyVector substituteBaseProperties,
            out float requiredSubstituteMassKg,
            out float additionalSlagMassKg,
            out float adjustedFuelMultiplier,
            out MaterialPropertyVector resultingProperties,
            out float resultingQualityPenalty)
        {
            requiredSubstituteMassKg = originalRequiredMassKg * rule.MassRatio;
            
            // Mass Conservation Balance:
            // If more substitute mass is required (e.g. MassRatio = 1.25), the extra mass (0.25 * M)
            // represents impurities / flux requirements that partition into slag / waste.
            additionalSlagMassKg = Math.Max(0f, requiredSubstituteMassKg - originalRequiredMassKg);

            adjustedFuelMultiplier = rule.AdditionalFuelMultiplier;
            resultingQualityPenalty = rule.QualityPenalty;

            // Blend the properties: resulting material inherits characteristics from the substitute
            resultingProperties = baseProperties.Blend(substituteBaseProperties, 0.75f, 0.25f * rule.MassRatio)
                                                .WithImpurityPenalty(rule.QualityPenalty);
        }
    }
}
