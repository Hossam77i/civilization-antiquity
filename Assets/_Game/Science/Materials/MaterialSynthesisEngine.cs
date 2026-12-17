using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Simulation.Chronicle;
using Game.Simulation.Population;
using Game.Time;

namespace Game.Science.Materials
{
    /// <summary>
    /// Audit result for an attempted material transformation.
    /// Provides full mass conservation balance sheet and quality metrics.
    /// </summary>
    public sealed class MaterialTransformationResult
    {
        public MaterialTransformationOutcome Outcome { get; set; }
        public float TotalInputMassKg { get; set; }
        public float TotalOutputMassKg { get; set; }
        public float PrimaryOutputMassKg { get; set; }
        public float ByproductMassKg { get; set; }
        public float SlagWasteMassKg { get; set; }
        public float GaseousLossMassKg { get; set; }
        public float ConsumedFuelMassKg { get; set; }
        public MaterialPropertyVector ResultingProperties { get; set; }
        public float ResultingPurity { get; set; }
        public float ResultingQuality { get; set; }
        public List<MaterialBatch> OutputBatches { get; } = new List<MaterialBatch>(4);
        public string AuditNotes { get; set; }
        public bool WasSubstituted { get; set; }
        public uint SubstitutedMaterialId { get; set; }

        public bool IsConserved => MathF.Abs(TotalInputMassKg - TotalOutputMassKg) < 0.001f;
    }

    /// <summary>
    /// Authoritative physical engine for material transformations, pyrotechnic energetics,
    /// and stoichiometric mass balance calculations.
    /// Free of UnityEngine dependencies; strictly deterministic.
    /// </summary>
    public sealed class MaterialSynthesisEngine
    {
        private readonly Dictionary<uint, MaterialDefinition> _materialsById;
        private readonly Dictionary<uint, TransformationProcess> _processesById;
        private uint _nextBatchId = 1;

        public IReadOnlyDictionary<uint, MaterialDefinition> Materials => _materialsById;
        public IReadOnlyDictionary<uint, TransformationProcess> Processes => _processesById;

        public MaterialSynthesisEngine()
        {
            _materialsById = new Dictionary<uint, MaterialDefinition>(64);
            _processesById = new Dictionary<uint, TransformationProcess>(32);
        }

        public void RegisterMaterial(MaterialDefinition material)
        {
            if (material == null) return;
            _materialsById[material.MaterialId] = material;
        }

        public void RegisterProcess(TransformationProcess process)
        {
            if (process == null) return;
            _processesById[process.ProcessId] = process;
        }

        public bool TryGetMaterial(uint materialId, out MaterialDefinition def)
        {
            return _materialsById.TryGetValue(materialId, out def);
        }

        public bool TryGetProcess(uint processId, out TransformationProcess process)
        {
            return _processesById.TryGetValue(processId, out process);
        }

        public void RestoreNextBatchId(uint nextId)
        {
            _nextBatchId = Math.Max(1, nextId);
        }

        public uint PeekNextBatchId() => _nextBatchId;

        /// <summary>
        /// Evaluates physical and operational feasibility of a process under workshop conditions.
        /// </summary>
        public bool CheckFeasibility(
            TransformationProcess process,
            FuelType availableFuel,
            bool hasForcedDraft,
            float furnaceTier,
            IndividualAgentState operatorAgent,
            out string failureReason)
        {
            if (process == null)
            {
                failureReason = "Null process definition.";
                return false;
            }

            // 1. Skill Tier Gate
            if (operatorAgent != null && operatorAgent.SkillTier < process.MinimumOperatorSkill)
            {
                failureReason = $"Operator skill {operatorAgent.SkillTier} is insufficient for {process.MinimumOperatorSkill}.";
                return false;
            }

            // 2. Furnace Tier Gate
            if (furnaceTier < process.MinimumFurnaceTier)
            {
                failureReason = $"Furnace apparatus tier {furnaceTier:F2} is below required {process.MinimumFurnaceTier:F2}.";
                return false;
            }

            // 3. Thermodynamic Feasibility
            float operatorSkillRatio = operatorAgent != null ? (byte)operatorAgent.SkillTier / 5.0f : 0.40f;
            if (!process.Thermal.IsFeasible(availableFuel, hasForcedDraft, furnaceTier, operatorSkillRatio, out float achievable, out failureReason))
            {
                return false;
            }

            failureReason = null;
            return true;
        }

        /// <summary>
        /// Executes an auditable, mass-conserving material transformation.
        /// Adjusts yields, slag inclusion, and emissions based on artisan skill and apparatus precision.
        /// Guarantees: Total Inputs == Total Outputs (including explicitly modeled slag and emissions).
        /// </summary>
        public MaterialTransformationResult ExecuteTransformation(
            TransformationProcess process,
            IDictionary<uint, float> availableInputMassesKg,
            FuelType availableFuel,
            float availableFuelMassKg,
            bool hasForcedDraft,
            float furnaceApparatusTier,
            IndividualAgentState leadOperator,
            HistoricalDate currentDate,
            IRandomStream random,
            MaterialSubstitutionEngine substitutionEngine = null,
            SimulationChronicle chronicle = null,
            uint parentEventId = 0)
        {
            var result = new MaterialTransformationResult();
            if (process == null || availableInputMassesKg == null)
            {
                result.Outcome = MaterialTransformationOutcome.EquipmentFailure;
                result.AuditNotes = "Invalid null process or input arguments.";
                return result;
            }

            // 1. Thermodynamic & Thermal Assessment
            float operatorSkillRatio = leadOperator != null ? (byte)leadOperator.SkillTier / 5.0f : 0.40f;
            if (!process.Thermal.IsFeasible(availableFuel, hasForcedDraft, furnaceApparatusTier, operatorSkillRatio, out float achievableTemp, out string thermalError))
            {
                result.Outcome = MaterialTransformationOutcome.ThermalDeficitFailure;
                result.AuditNotes = thermalError;

                if (chronicle != null)
                {
                    chronicle.RecordEvent(
                        parentEventId,
                        InternationalEventType.MaterialProcessFailed,
                        1, 1, 1, currentDate, 2,
                        $"Thermal deficit in '{process.DisplayName}': achieved {achievableTemp:F0}°C vs required {process.Thermal.RequiredTemperatureCelsius:F0}°C.");
                }
                return result;
            }

            // 2. Audit Input Masses & Evaluate Substitutions
            bool wasSubstituted = false;
            uint subIdUsed = 0;
            float totalInputMass = 0f;
            float qualityPenaltyFromSub = 0f;
            float additionalSlagFromSub = 0f;
            MaterialPropertyVector adjustedBaseProperties = process.BaseResultingProperties;

            // Buffer to hold actual consumed input masses by material ID
            var consumedInputs = new Dictionary<uint, float>(process.Inputs.Count);

            for (int i = 0; i < process.Inputs.Count; i++)
            {
                var inputComp = process.Inputs[i];
                uint matId = inputComp.MaterialId;
                float neededMass = inputComp.MassKg;

                availableInputMassesKg.TryGetValue(matId, out float availMass);

                if (availMass >= neededMass)
                {
                    consumedInputs[matId] = neededMass;
                    totalInputMass += neededMass;
                }
                else
                {
                    // Attempt substitution if permitted
                    if (inputComp.AllowSubstitution && substitutionEngine != null)
                    {
                        var availList = new List<uint>(availableInputMassesKg.Keys);
                        if (substitutionEngine.FindBestSubstitute(matId, availList, _materialsById, out var subRule, out uint candidateSubId))
                        {
                            availableInputMassesKg.TryGetValue(candidateSubId, out float availSubMass);
                            _materialsById.TryGetValue(matId, out var origDef);
                            _materialsById.TryGetValue(candidateSubId, out var subDef);

                            substitutionEngine.CalculateSubstitutedOutcome(
                                subRule,
                                neededMass,
                                origDef?.BaseProperties ?? process.BaseResultingProperties,
                                subDef?.BaseProperties ?? process.BaseResultingProperties,
                                out float neededSubMass,
                                out float extraSlag,
                                out float fuelMult,
                                out MaterialPropertyVector blendedProps,
                                out float qualPenalty);

                            if (availSubMass >= neededSubMass)
                            {
                                consumedInputs[candidateSubId] = neededSubMass;
                                totalInputMass += neededSubMass;
                                wasSubstituted = true;
                                subIdUsed = candidateSubId;
                                qualityPenaltyFromSub += qualPenalty;
                                additionalSlagFromSub += extraSlag;
                                adjustedBaseProperties = blendedProps;

                                if (chronicle != null)
                                {
                                    chronicle.RecordEvent(
                                        parentEventId,
                                        InternationalEventType.MaterialSubstituted,
                                        1, 1, 1, currentDate, 1,
                                        $"Substituted {neededSubMass:F2}kg of '{subDef?.DisplayName}' for '{origDef?.DisplayName}' in process '{process.DisplayName}'.");
                                }
                                continue;
                            }
                        }
                    }

                    // Insufficient inputs and no viable substitute
                    result.Outcome = MaterialTransformationOutcome.EquipmentFailure;
                    result.AuditNotes = $"Missing required input material ID {matId}: needed {neededMass:F2}kg, available {availMass:F2}kg.";
                    return result;
                }
            }

            // 3. Deduct consumed inputs from available stocks
            foreach (var kvp in consumedInputs)
            {
                availableInputMassesKg[kvp.Key] = Math.Max(0f, availableInputMassesKg[kvp.Key] - kvp.Value);
            }

            // 4. Fuel Consumption & Heat Recovery
            float fuelConsumedKg = Math.Min(process.RequiredFuelMassKg, availableFuelMassKg);
            result.ConsumedFuelMassKg = fuelConsumedKg;

            // 5. Calculate Physical Yields & Partitioning (Skill & Apparatus Modifiers)
            // Master artisan recovers more primary material into the ingot mold;
            // Apprentice leaves more metal trapped in slag or lost to oxidation.
            float skillYieldRecovery = 0.88f + (operatorSkillRatio * 0.10f); // 0.92 to 0.98 recovery
            float apparatusFactor = Math.Clamp(furnaceApparatusTier, 0.5f, 1.2f);
            float finalYieldFactor = Math.Clamp(skillYieldRecovery * apparatusFactor, 0.80f, 1.0f);

            float primaryOutputMass = 0f;
            float byproductMass = 0f;
            float slagWasteMass = additionalSlagFromSub;
            float gaseousLossMass = 0f;

            // Scale outputs proportionally if substitution altered total reacting charge mass
            float massScale = wasSubstituted && process.TotalInputMassKg > 0f
                ? totalInputMass / process.TotalInputMassKg
                : 1.0f;

            // Partition outputs
            for (int i = 0; i < process.Outputs.Count; i++)
            {
                var outComp = process.Outputs[i];
                float targetMass = outComp.MassKg * massScale;

                if (outComp.IsPrimaryTarget)
                {
                    float actualPrimary = targetMass * finalYieldFactor;
                    float unrecoveredPrimary = targetMass - actualPrimary;

                    primaryOutputMass += actualPrimary;
                    // Unrecovered primary metal is trapped in silicate slag matrix (strictly conserved)
                    slagWasteMass += unrecoveredPrimary;

                    _materialsById.TryGetValue(outComp.MaterialId, out var matDef);
                    var primaryBatch = new MaterialBatch(
                        _nextBatchId++,
                        outComp.MaterialId,
                        actualPrimary,
                        matDef?.DefaultState ?? MaterialState.Solid,
                        adjustedBaseProperties,
                        temperatureCelsius: 35f,
                        purity: Math.Clamp(outComp.ExpectedPurity * finalYieldFactor, 0.50f, 1.0f),
                        quality: Math.Clamp((operatorSkillRatio * 0.60f) + (apparatusFactor * 0.40f) - qualityPenaltyFromSub, 0.10f, 1.0f),
                        provenance: $"Process:{process.CanonicalTag}",
                        impurities: null);

                    result.OutputBatches.Add(primaryBatch);
                }
                else if (outComp.IsSlagWaste)
                {
                    slagWasteMass += targetMass;
                    _materialsById.TryGetValue(outComp.MaterialId, out var slagDef);
                    var slagBatch = new MaterialBatch(
                        _nextBatchId++,
                        outComp.MaterialId,
                        targetMass,
                        MaterialState.Vitreous,
                        slagDef?.BaseProperties ?? default,
                        temperatureCelsius: 100f,
                        purity: 0.30f,
                        quality: 0.10f,
                        provenance: $"Slag:{process.CanonicalTag}");
                    result.OutputBatches.Add(slagBatch);
                }
                else if (outComp.IsGaseousLoss)
                {
                    gaseousLossMass += targetMass;
                }
                else if (outComp.IsByproduct)
                {
                    byproductMass += targetMass;
                    _materialsById.TryGetValue(outComp.MaterialId, out var bypDef);
                    var bypBatch = new MaterialBatch(
                        _nextBatchId++,
                        outComp.MaterialId,
                        targetMass,
                        bypDef?.DefaultState ?? MaterialState.Solid,
                        bypDef?.BaseProperties ?? default,
                        temperatureCelsius: 30f,
                        purity: outComp.ExpectedPurity,
                        quality: 0.70f,
                        provenance: $"Byproduct:{process.CanonicalTag}");
                    result.OutputBatches.Add(bypBatch);
                }
                else
                {
                    primaryOutputMass += targetMass;
                }
            }

            // 6. Strict Physical Mass Balance Audit
            float totalOutputMass = primaryOutputMass + byproductMass + slagWasteMass + gaseousLossMass;

            result.Outcome = MaterialTransformationOutcome.Success;
            result.TotalInputMassKg = totalInputMass;
            result.TotalOutputMassKg = totalOutputMass;
            result.PrimaryOutputMassKg = primaryOutputMass;
            result.ByproductMassKg = byproductMass;
            result.SlagWasteMassKg = slagWasteMass;
            result.GaseousLossMassKg = gaseousLossMass;
            result.WasSubstituted = wasSubstituted;
            result.SubstitutedMaterialId = subIdUsed;
            result.ResultingProperties = adjustedBaseProperties;
            result.ResultingPurity = Math.Clamp(0.95f * finalYieldFactor, 0.50f, 1.0f);
            result.ResultingQuality = Math.Clamp((operatorSkillRatio * 0.50f) + (apparatusFactor * 0.50f) - qualityPenaltyFromSub, 0.10f, 1.0f);
            result.AuditNotes = $"Transformed {totalInputMass:F2}kg inputs into {primaryOutputMass:F2}kg primary, {slagWasteMass:F2}kg slag, {gaseousLossMass:F2}kg emissions. Conserved: {result.IsConserved}.";

            // Verify strict conservation invariant
            if (!result.IsConserved)
            {
                throw new InvalidOperationException(
                    $"Critical Physical Invariant Violation: Transformation '{process.CanonicalTag}' produced mass imbalance! " +
                    $"In: {totalInputMass:F4} kg != Out: {totalOutputMass:F4} kg. Delta: {MathF.Abs(totalInputMass - totalOutputMass):F5} kg.");
            }

            // 7. Chronicle Logging
            if (chronicle != null)
            {
                chronicle.RecordEvent(
                    parentEventId,
                    InternationalEventType.MaterialTransformed,
                    1, 1, 1, currentDate, 1,
                    $"Completed '{process.DisplayName}': produced {primaryOutputMass:F2}kg product, {slagWasteMass:F2}kg slag/waste.");
            }

            return result;
        }
    }
}
