using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Labor;
using Game.Science.Materials;
using Game.Science.Problems;

namespace Game.Science.Candidates
{
    /// <summary>
    /// Pure contract for data-driven candidate generation rules.
    /// Eliminates hardcoded historical technologies and provides generic heuristic synthesis.
    /// </summary>
    public interface ICandidateGenerationRule
    {
        uint RuleId { get; }
        string RuleName { get; }
        CandidateType SupportedType { get; }
        bool CanApply(CandidateGenerationContext context);
        void GenerateCandidates(
            CandidateGenerationContext context,
            CandidateSearchBudget budget,
            List<CapabilityCandidate> sink,
            Func<uint> idGenerator,
            MaterialSubstitutionEngine substitutionEngine,
            IReadOnlyDictionary<uint, MaterialDefinition> materialDefs);
    }

    /// <summary>
    /// Rule 101: Material Substitution Rule.
    /// Proposes alternative raw or intermediate materials to bypass resource scarcities or embargoes.
    /// Integrates with MaterialSubstitutionEngine without duplicating physical transformation logic.
    /// </summary>
    public sealed class MaterialSubstitutionCandidateRule : ICandidateGenerationRule
    {
        public uint RuleId => 101;
        public string RuleName => "Rule.MaterialSubstitution";
        public CandidateType SupportedType => CandidateType.MaterialSubstitution;

        public bool CanApply(CandidateGenerationContext context)
        {
            if (context == null || context.Problem == null) return false;

            return context.Problem.Category == ProblemCategory.ResourceScarcity ||
                   context.Problem.Category == ProblemCategory.ProductionBottleneck ||
                   context.Problem.Category == ProblemCategory.MilitaryRequirement ||
                   (context.Problem.Domains & ProblemDomain.Materials) != 0 ||
                   (context.Problem.Domains & ProblemDomain.Economy) != 0;
        }

        public void GenerateCandidates(
            CandidateGenerationContext context,
            CandidateSearchBudget budget,
            List<CapabilityCandidate> sink,
            Func<uint> idGenerator,
            MaterialSubstitutionEngine substitutionEngine,
            IReadOnlyDictionary<uint, MaterialDefinition> materialDefs)
        {
            if (budget.BudgetExhausted || substitutionEngine == null || materialDefs == null) return;

            // Target materials from problem commodity, relevant materials, and relevant process inputs
            var targetMaterialIds = new List<uint>(4);
            if (context.Problem.Context.TargetCommodityId > 0)
            {
                foreach (var kvp in materialDefs)
                {
                    if ((uint)kvp.Value.AssociatedCommodity == context.Problem.Context.TargetCommodityId)
                    {
                        targetMaterialIds.Add(kvp.Key);
                        break;
                    }
                }
            }

            for (int pIdx = 0; pIdx < context.RelevantProcesses.Count; pIdx++)
            {
                var proc = context.RelevantProcesses[pIdx];
                for (int inIdx = 0; inIdx < proc.Inputs.Count; inIdx++)
                {
                    if (proc.Inputs[inIdx].AllowSubstitution && !targetMaterialIds.Contains(proc.Inputs[inIdx].MaterialId))
                    {
                        targetMaterialIds.Add(proc.Inputs[inIdx].MaterialId);
                    }
                }
            }

            if (targetMaterialIds.Count == 0)
            {
                for (int rIdx = 0; rIdx < context.RelevantMaterialIds.Count; rIdx++)
                {
                    uint rMat = context.RelevantMaterialIds[rIdx];
                    if (!targetMaterialIds.Contains(rMat))
                    {
                        targetMaterialIds.Add(rMat);
                    }
                }
            }

            if (targetMaterialIds.Count == 0) return;

            int candidatesGeneratedThisRule = 0;

            for (int tIdx = 0; tIdx < targetMaterialIds.Count; tIdx++)
            {
                if (budget.BudgetExhausted || candidatesGeneratedThisRule >= budget.MaxCandidatesPerRule)
                    break;

                uint targetMaterialId = targetMaterialIds[tIdx];

                // Search among available materials in context for registered substitution rules
                for (int i = 0; i < context.AvailableMaterialIds.Count; i++)
                {
                    if (budget.BudgetExhausted || candidatesGeneratedThisRule >= budget.MaxCandidatesPerRule)
                        break;

                    uint substituteId = context.AvailableMaterialIds[i];
                    if (substituteId == targetMaterialId) continue;

                    budget.RecordOperation();

                    if (substitutionEngine.TryGetRule(targetMaterialId, substituteId, out var subRule))
                    {
                        materialDefs.TryGetValue(targetMaterialId, out var origDef);
                        materialDefs.TryGetValue(substituteId, out var subDef);

                        float compat = subRule.CalculateCompatibility(
                            origDef?.BaseProperties ?? default,
                            subDef?.BaseProperties ?? default);

                        if (compat >= subRule.MinRequiredCompatibility)
                        {
                            uint candidateId = idGenerator();
                            var keyStruct = new CandidateDeduplicationKey(
                                context.Problem.ProblemId,
                                (byte)CandidateType.MaterialSubstitution,
                                RuleId,
                                0,
                                targetMaterialId,
                                substituteId,
                                targetMaterialId,
                                (uint)(subRule.MassRatio * 1000f));

                            var inputs = new[]
                            {
                                new CandidateInput(substituteId, 10f * subRule.MassRatio, minPurity: 0.70f, isSubstitute: true, substitutedMaterialId: targetMaterialId)
                            };

                            var outputs = new[]
                            {
                                new CandidateOutput(targetMaterialId, 10f, isPrimaryTarget: true, expectedPurity: 0.90f)
                            };

                            float proposedTemp = origDef != null ? MathF.Max(950f, origDef.BaseProperties.MeltingPointCelsius + 40f) : 1000f;
                            if (subRule.AdditionalFuelMultiplier > 1f) proposedTemp += 30f;

                            var proc = new CandidateProcess(
                                0,
                                $"Process.Substitute.{subDef?.CanonicalTag ?? substituteId.ToString()}",
                                proposedTemp,
                                4f * (1f + subRule.EfficiencyPenalty),
                                FuelType.Charcoal,
                                10f * subRule.AdditionalFuelMultiplier,
                                AtmosphereType.VariableDraft,
                                requiresForcedDraft: true,
                                new[] { "furnace", "crucible" },
                                SkillTier.TierII_Journeyman,
                                origDef?.BaseProperties.Blend(subDef?.BaseProperties ?? default, 0.70f, 0.30f) ?? default);

                            var prereqs = new CandidatePrerequisites(
                                new[] { substituteId },
                                Array.Empty<uint>(),
                                Array.Empty<uint>(),
                                new[] { "furnace", "crucible" },
                                SkillTier.TierII_Journeyman,
                                proc.ProposedTemperatureC);

                            var prov = new CandidateProvenance(
                                context.Problem.ProblemId,
                                RuleId,
                                RuleName,
                                subRule.Rationale,
                                context.Problem.ParentRecordId,
                                context.Problem.LastUpdatedDate,
                                Array.Empty<uint>(),
                                new[] { substituteId });

                            float expectedBenefit = Math.Clamp(1.0f - subRule.QualityPenalty, 0.30f, 0.95f);
                            float risk = Math.Clamp(subRule.QualityPenalty + (subRule.EfficiencyPenalty * 0.5f), 0.10f, 0.80f);
                            float costDeben = 15f * subRule.AdditionalFuelMultiplier;

                            var candidate = new CapabilityCandidate(
                                candidateId,
                                context.Problem.ProblemId,
                                $"Substitute {origDef?.DisplayName ?? "Material"} with {subDef?.DisplayName ?? "Alternative"}",
                                CandidateType.MaterialSubstitution,
                                keyStruct,
                                inputs,
                                outputs,
                                proc,
                                prereqs,
                                prov,
                                default,
                                expectedBenefit,
                                risk,
                                costDeben,
                                context.Problem.LastUpdatedDate);

                            sink.Add(candidate);
                            candidatesGeneratedThisRule++;
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Rule 102: Thermal Process Optimization Rule.
    /// Proposes insulation improvements, draft bellows enhancements, or alternative fuels to solve fuel crises.
    /// </summary>
    public sealed class ProcessThermalModificationCandidateRule : ICandidateGenerationRule
    {
        public uint RuleId => 102;
        public string RuleName => "Rule.ThermalProcessOptimization";
        public CandidateType SupportedType => CandidateType.ThermalProcessModification;

        public bool CanApply(CandidateGenerationContext context)
        {
            if (context == null || context.Problem == null) return false;

            return context.Problem.Category == ProblemCategory.ResourceScarcity ||
                   context.Problem.Category == ProblemCategory.ProductionBottleneck ||
                   (context.Problem.Domains & ProblemDomain.Energy) != 0 ||
                   (context.Problem.Domains & ProblemDomain.Materials) != 0;
        }

        public void GenerateCandidates(
            CandidateGenerationContext context,
            CandidateSearchBudget budget,
            List<CapabilityCandidate> sink,
            Func<uint> idGenerator,
            MaterialSubstitutionEngine substitutionEngine,
            IReadOnlyDictionary<uint, MaterialDefinition> materialDefs)
        {
            if (budget.BudgetExhausted || context.RelevantProcesses.Count == 0) return;

            int candidatesGeneratedThisRule = 0;

            for (int pIdx = 0; pIdx < context.RelevantProcesses.Count; pIdx++)
            {
                if (budget.BudgetExhausted || candidatesGeneratedThisRule >= budget.MaxCandidatesPerRule)
                    break;

                var baseProc = context.RelevantProcesses[pIdx];
                budget.RecordOperation();

                // Proposal 1: Refractory Insulation (Fuel Reduction)
                uint candidateId = idGenerator();
                var keyStruct = new CandidateDeduplicationKey(
                    context.Problem.ProblemId,
                    (byte)CandidateType.ThermalProcessModification,
                    RuleId,
                    baseProc.ProcessId,
                    0,
                    0,
                    0,
                    101);

                var inputs = new List<CandidateInput>(baseProc.Inputs.Count);
                for (int i = 0; i < baseProc.Inputs.Count; i++)
                {
                    inputs.Add(new CandidateInput(baseProc.Inputs[i].MaterialId, baseProc.Inputs[i].MassKg, baseProc.Inputs[i].MinPurity));
                }

                var outputs = new List<CandidateOutput>(baseProc.Outputs.Count);
                for (int i = 0; i < baseProc.Outputs.Count; i++)
                {
                    outputs.Add(new CandidateOutput(baseProc.Outputs[i].MaterialId, baseProc.Outputs[i].MassKg, baseProc.Outputs[i].IsPrimaryTarget, baseProc.Outputs[i].IsByproduct, baseProc.Outputs[i].ExpectedPurity));
                }

                var proc = new CandidateProcess(
                    baseProc.ProcessId,
                    $"{baseProc.CanonicalTag}.Insulated",
                    baseProc.Thermal.RequiredTemperatureCelsius,
                    baseProc.RequiredLaborHours * 1.10f,
                    baseProc.RequiredFuelType,
                    baseProc.RequiredFuelMassKg * 0.75f, // 25% fuel savings
                    baseProc.Thermal.RequiredAtmosphere,
                    baseProc.Thermal.RequiresForcedDraft,
                    baseProc.RequiredEquipmentTags,
                    baseProc.MinimumOperatorSkill,
                    baseProc.BaseResultingProperties);

                var prereqs = new CandidatePrerequisites(
                    Array.Empty<uint>(),
                    Array.Empty<uint>(),
                    Array.Empty<uint>(),
                    baseProc.RequiredEquipmentTags,
                    baseProc.MinimumOperatorSkill,
                    proc.ProposedTemperatureC);

                var prov = new CandidateProvenance(
                    context.Problem.ProblemId,
                    RuleId,
                    RuleName,
                    $"Enhanced furnace refractory lining reduces fuel consumption by ~25% for {baseProc.DisplayName}.",
                    context.Problem.ParentRecordId,
                    context.Problem.LastUpdatedDate);

                var candidate = new CapabilityCandidate(
                    candidateId,
                    context.Problem.ProblemId,
                    $"Thermal Insulation for {baseProc.DisplayName}",
                    CandidateType.ThermalProcessModification,
                    keyStruct,
                    inputs,
                    outputs,
                    proc,
                    prereqs,
                    prov,
                    default,
                    expectedBenefit: 0.75f,
                    risk: 0.15f,
                    estimatedCostDeben: 8f,
                    context.Problem.LastUpdatedDate);

                sink.Add(candidate);
                candidatesGeneratedThisRule++;
            }
        }
    }

    /// <summary>
    /// Rule 103: Agricultural Technique Candidate Rule.
    /// Proposes varietal screening, furrow irrigation alterations, or soil salinity mitigation techniques.
    /// </summary>
    public sealed class AgriculturalTechniqueCandidateRule : ICandidateGenerationRule
    {
        public uint RuleId => 103;
        public string RuleName => "Rule.AgriculturalTechnique";
        public CandidateType SupportedType => CandidateType.AgriculturalTechnique;

        public bool CanApply(CandidateGenerationContext context)
        {
            if (context == null || context.Problem == null) return false;

            return context.Problem.Category == ProblemCategory.AgriculturalConstraint ||
                   (context.Problem.Domains & ProblemDomain.Agronomy) != 0;
        }

        public void GenerateCandidates(
            CandidateGenerationContext context,
            CandidateSearchBudget budget,
            List<CapabilityCandidate> sink,
            Func<uint> idGenerator,
            MaterialSubstitutionEngine substitutionEngine,
            IReadOnlyDictionary<uint, MaterialDefinition> materialDefs)
        {
            if (budget.BudgetExhausted) return;

            budget.RecordOperation();

            uint candidateId = idGenerator();
            var keyStruct = new CandidateDeduplicationKey(
                context.Problem.ProblemId,
                (byte)CandidateType.AgriculturalTechnique,
                RuleId,
                0,
                0,
                0,
                context.Problem.Context.TargetCommodityId,
                201);

            var proc = new CandidateProcess(
                0,
                "Technique.Agronomy.SalinityMitigation",
                0f,
                40f,
                FuelType.None,
                0f,
                AtmosphereType.VariableDraft,
                requiresForcedDraft: false,
                new[] { "irrigation_canal", "drainage_furrow" },
                SkillTier.TierII_Journeyman);

            var prereqs = new CandidatePrerequisites(
                Array.Empty<uint>(),
                Array.Empty<uint>(),
                Array.Empty<uint>(),
                new[] { "irrigation_canal" },
                SkillTier.TierII_Journeyman);

            var prov = new CandidateProvenance(
                context.Problem.ProblemId,
                RuleId,
                RuleName,
                "Deep-furrow leaching and seed selection mitigate soil salinization and stabilize harvest yields.",
                context.Problem.ParentRecordId,
                context.Problem.LastUpdatedDate);

            var candidate = new CapabilityCandidate(
                candidateId,
                context.Problem.ProblemId,
                "Salinity-Resistant Tillage & Furrow Leaching",
                CandidateType.AgriculturalTechnique,
                keyStruct,
                Array.Empty<CandidateInput>(),
                Array.Empty<CandidateOutput>(),
                proc,
                prereqs,
                prov,
                default,
                expectedBenefit: 0.80f,
                risk: 0.20f,
                estimatedCostDeben: 5f,
                context.Problem.LastUpdatedDate);

            sink.Add(candidate);
        }
    }

    /// <summary>
    /// Rule 104: Material Combination Rule.
    /// Proposes combining complementary materials (e.g. fluxes, grog, alloying elements) to satisfy property deficits.
    /// </summary>
    public sealed class MaterialCombinationCandidateRule : ICandidateGenerationRule
    {
        public uint RuleId => 104;
        public string RuleName => "Rule.MaterialCombination";
        public CandidateType SupportedType => CandidateType.MaterialCombination;

        public bool CanApply(CandidateGenerationContext context)
        {
            if (context == null || context.Problem == null) return false;

            return context.Problem.Category == ProblemCategory.ProductionBottleneck ||
                   context.Problem.Category == ProblemCategory.MilitaryRequirement ||
                   (context.Problem.Domains & ProblemDomain.Materials) != 0 ||
                   (context.Problem.Domains & ProblemDomain.Craft) != 0;
        }

        public void GenerateCandidates(
            CandidateGenerationContext context,
            CandidateSearchBudget budget,
            List<CapabilityCandidate> sink,
            Func<uint> idGenerator,
            MaterialSubstitutionEngine substitutionEngine,
            IReadOnlyDictionary<uint, MaterialDefinition> materialDefs)
        {
            if (budget.BudgetExhausted || context.RelevantMaterialIds.Count < 2) return;

            budget.RecordOperation();

            uint matA = context.RelevantMaterialIds[0];
            uint matB = context.RelevantMaterialIds[1];

            materialDefs.TryGetValue(matA, out var defA);
            materialDefs.TryGetValue(matB, out var defB);

            uint candidateId = idGenerator();
            var keyStruct = new CandidateDeduplicationKey(
                context.Problem.ProblemId,
                (byte)CandidateType.MaterialCombination,
                RuleId,
                0,
                matA,
                matB,
                matA,
                301);

            var inputs = new[]
            {
                new CandidateInput(matA, 85f, minPurity: 0.80f),
                new CandidateInput(matB, 15f, minPurity: 0.80f)
            };

            var outputs = new[]
            {
                new CandidateOutput(matA, 95f, isPrimaryTarget: true, expectedPurity: 0.90f)
            };

            var proc = new CandidateProcess(
                0,
                $"Process.Combine.{defA?.CanonicalTag ?? matA.ToString()}.{defB?.CanonicalTag ?? matB.ToString()}",
                1050f,
                6f,
                FuelType.Charcoal,
                15f,
                AtmosphereType.VariableDraft,
                requiresForcedDraft: true,
                new[] { "furnace", "crucible" },
                SkillTier.TierIII_Craftsman);

            var prereqs = new CandidatePrerequisites(
                new[] { matA, matB },
                Array.Empty<uint>(),
                Array.Empty<uint>(),
                new[] { "furnace", "crucible" },
                SkillTier.TierIII_Craftsman,
                1050f);

            var prov = new CandidateProvenance(
                context.Problem.ProblemId,
                RuleId,
                RuleName,
                $"Combining {defA?.DisplayName ?? "Material A"} with {defB?.DisplayName ?? "Material B"} enhances composite toughness and wear resistance.",
                context.Problem.ParentRecordId,
                context.Problem.LastUpdatedDate,
                Array.Empty<uint>(),
                new[] { matA, matB });

            var candidate = new CapabilityCandidate(
                candidateId,
                context.Problem.ProblemId,
                $"Binary Combination: {defA?.DisplayName ?? "Material A"} + {defB?.DisplayName ?? "Material B"}",
                CandidateType.MaterialCombination,
                keyStruct,
                inputs,
                outputs,
                proc,
                prereqs,
                prov,
                default,
                expectedBenefit: 0.85f,
                risk: 0.25f,
                estimatedCostDeben: 12f,
                context.Problem.LastUpdatedDate);

            sink.Add(candidate);
        }
    }

    /// <summary>
    /// Rule 105: Equipment & Tooling Modification Rule.
    /// Proposes workshop apparatus upgrades (crucibles, bellows, molds) to overcome defect or capacity bottlenecks.
    /// </summary>
    public sealed class EquipmentModificationCandidateRule : ICandidateGenerationRule
    {
        public uint RuleId => 105;
        public string RuleName => "Rule.EquipmentModification";
        public CandidateType SupportedType => CandidateType.EquipmentModification;

        public bool CanApply(CandidateGenerationContext context)
        {
            if (context == null || context.Problem == null) return false;

            return context.Problem.Category == ProblemCategory.ProductionBottleneck ||
                   context.Problem.Category == ProblemCategory.MilitaryRequirement ||
                   (context.Problem.Domains & ProblemDomain.Craft) != 0;
        }

        public void GenerateCandidates(
            CandidateGenerationContext context,
            CandidateSearchBudget budget,
            List<CapabilityCandidate> sink,
            Func<uint> idGenerator,
            MaterialSubstitutionEngine substitutionEngine,
            IReadOnlyDictionary<uint, MaterialDefinition> materialDefs)
        {
            if (budget.BudgetExhausted) return;

            budget.RecordOperation();

            uint candidateId = idGenerator();
            var keyStruct = new CandidateDeduplicationKey(
                context.Problem.ProblemId,
                (byte)CandidateType.EquipmentModification,
                RuleId,
                0,
                0,
                0,
                0,
                401);

            var proc = new CandidateProcess(
                0,
                "Modification.Tooling.RefractoryCrucible",
                950f,
                8f,
                FuelType.DryHardwood,
                10f,
                AtmosphereType.VariableDraft,
                requiresForcedDraft: false,
                new[] { "kiln" },
                SkillTier.TierII_Journeyman);

            var prereqs = new CandidatePrerequisites(
                Array.Empty<uint>(),
                Array.Empty<uint>(),
                Array.Empty<uint>(),
                new[] { "kiln" },
                SkillTier.TierII_Journeyman);

            var prov = new CandidateProvenance(
                context.Problem.ProblemId,
                RuleId,
                RuleName,
                "Upgraded high-alumina refractory crucibles reduce thermal fracture defects by up to 50%.",
                context.Problem.ParentRecordId,
                context.Problem.LastUpdatedDate);

            var candidate = new CapabilityCandidate(
                candidateId,
                context.Problem.ProblemId,
                "High-Alumina Refractory Crucible Tooling",
                CandidateType.EquipmentModification,
                keyStruct,
                Array.Empty<CandidateInput>(),
                Array.Empty<CandidateOutput>(),
                proc,
                prereqs,
                prov,
                default,
                expectedBenefit: 0.70f,
                risk: 0.10f,
                estimatedCostDeben: 6f,
                context.Problem.LastUpdatedDate);

            sink.Add(candidate);
        }
    }
}
