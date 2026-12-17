using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Science.Candidates;
using Game.Science.Engines;
using Game.Science.Materials;
using Game.Science.Problems;
using Game.Simulation.Chronicle;
using Game.Simulation.Population;
using Game.Time;

namespace Game.Science.Experiments
{
    /// <summary>
    /// Master execution engine for controlled physical experiments and empirical trials.
    /// Orchestrates candidate translation to experimental designs, physical resource consumption,
    /// mass-conserving transformations, causal failure mode resolution, observational measurements,
    /// Bayesian quality calculation, replication tracking, and epistemic knowledge updates.
    /// Free of UnityEngine dependencies; strictly deterministic.
    /// </summary>
    public sealed class ExperimentExecutionEngine
    {
        private uint _nextExperimentId;

        public uint NextExperimentId => _nextExperimentId;

        public ExperimentExecutionEngine(uint initialExperimentId = 1)
        {
            _nextExperimentId = Math.Max(1, initialExperimentId);
        }

        public void RestoreNextId(uint nextId)
        {
            _nextExperimentId = Math.Max(_nextExperimentId, nextId);
        }

        #region 1. Experiment Design Formulation

        /// <summary>
        /// Derives a formal ExperimentDesign and schedules a ResearchExperiment entity from a CapabilityCandidate.
        /// </summary>
        public ResearchExperiment DesignExperiment(
            CapabilityCandidate candidate,
            ResearchProblem problem,
            ResearchInstitution institution,
            IndividualAgentState leadResearcher,
            IReadOnlyCollection<IndividualAgentState> assistants,
            HistoricalDate startDate,
            bool includeControl = true,
            float fundingSilver = 25f)
        {
            if (candidate == null) throw new ArgumentNullException(nameof(candidate));
            if (problem == null) throw new ArgumentNullException(nameof(problem));

            uint expId = _nextExperimentId++;

            // 1. Determine Experiment Type from Candidate Type
            ExperimentType expType = MapCandidateToExperimentType(candidate.Type);

            // 2. Build Input Requirements from Candidate Inputs
            var inputReqs = new List<ExperimentInputRequirement>(candidate.Inputs.Count);
            for (int i = 0; i < candidate.Inputs.Count; i++)
            {
                var cin = candidate.Inputs[i];
                inputReqs.Add(new ExperimentInputRequirement(
                    cin.MaterialId,
                    cin.MassKg,
                    cin.MinPurity,
                    cin.IsSubstitute,
                    cin.SubstitutedMaterialId));
            }

            // 3. Planned Measurements
            var measurementTypes = GetPlannedMeasurements(expType);

            // 4. Equipment Tags
            var equipTags = new List<string>(candidate.Process.RequiredEquipmentTags.Count);
            for (int i = 0; i < candidate.Process.RequiredEquipmentTags.Count; i++)
            {
                equipTags.Add(candidate.Process.RequiredEquipmentTags[i]);
            }

            // 5. Build Experiment Design
            uint primaryOutputId = candidate.Outputs != null && candidate.Outputs.Count > 0 
                ? candidate.Outputs[0].MaterialId 
                : StandardHistoricalMaterials.SilicateSlagId;

            var design = new ExperimentDesign(
                candidate.CandidateId,
                problem.ProblemId,
                expType,
                $"Empirical Trial: {candidate.Title}",
                inputReqs,
                equipTags,
                candidate.Process.ProposedTemperatureC,
                candidate.Process.ProposedDurationHours,
                candidate.Process.ProposedFuel,
                candidate.Process.ProposedFuelMassKg,
                candidate.Process.ProposedAtmosphere,
                candidate.Process.RequiresForcedDraft,
                candidate.Process.RequiredMinSkill,
                hasControl: includeControl && candidate.Process.BaseProcessId > 0,
                controlProcessId: candidate.Process.BaseProcessId,
                measurementTypes: measurementTypes,
                primaryOutputMaterialId: primaryOutputId);

            // 6. Gather Assistant IDs
            var assistantIds = new List<uint>();
            if (assistants != null)
            {
                foreach (var a in assistants)
                {
                    if (a != null) assistantIds.Add(a.AgentId);
                }
            }

            ushort durationDays = (ushort)Math.Clamp((int)MathF.Ceiling(candidate.Process.ProposedDurationHours / 8f), 1, 120);

            var experiment = new ResearchExperiment(
                expId,
                leadResearcher?.AgentId ?? 0,
                assistantIds,
                institution?.InstitutionId ?? 0,
                hypothesisId: 0,
                targetDomain: MapDomain(candidate.Type),
                procedure: candidate.Process.CanonicalTag,
                startDate: startDate,
                durationDays: durationDays,
                fundingSilver: fundingSilver,
                laborHours: candidate.Process.ProposedDurationHours * 2f,
                apparatusTier: institution?.ApparatusTier ?? 0.5f,
                expectedObservationValue: candidate.ExpectedBenefit,
                linkedMaterialProcessId: candidate.Process.BaseProcessId,
                candidateId: candidate.CandidateId,
                problemId: problem.ProblemId,
                experimentType: expType,
                design: design,
                inputs: inputReqs,
                equipmentTags: equipTags,
                parentRecordId: problem.ProblemId,
                replicationLevel: ReplicationTier.InitialTrial,
                priorReplications: 0);

            experiment.TransitionStatus(ExperimentLifecycleState.Designed);
            return experiment;
        }

        #endregion

        #region 2. Resource Checking & Reservation

        /// <summary>
        /// Audits physical resource availability in the settlement stock or warehouse.
        /// If all inputs and fuel are present, marks the experiment as ResourceChecked.
        /// </summary>
        public bool CheckAndReserveResources(
            ResearchExperiment experiment,
            IDictionary<uint, float> availableStock,
            out string blockerDescription)
        {
            if (experiment == null || availableStock == null)
            {
                blockerDescription = "Null experiment or inventory stock.";
                return false;
            }

            for (int i = 0; i < experiment.Inputs.Count; i++)
            {
                var req = experiment.Inputs[i];
                availableStock.TryGetValue(req.MaterialId, out float currentStock);

                if (currentStock < req.RequiredMassKg - 0.0001f)
                {
                    blockerDescription = $"Insufficient material ID {req.MaterialId}: available {currentStock:F1} kg vs required {req.RequiredMassKg:F1} kg.";
                    return false;
                }
            }

            // Check fuel if specified
            if (experiment.Design != null && experiment.Design.EstimatedFuelMassKg > 0.001f)
            {
                uint fuelMatId = MapFuelToMaterialId(experiment.Design.Fuel);
                if (fuelMatId > 0)
                {
                    availableStock.TryGetValue(fuelMatId, out float fuelStock);
                    if (fuelStock < experiment.Design.EstimatedFuelMassKg - 0.0001f)
                    {
                        blockerDescription = $"Insufficient fuel ID {fuelMatId}: available {fuelStock:F1} kg vs required {experiment.Design.EstimatedFuelMassKg:F1} kg.";
                        return false;
                    }
                }
            }

            blockerDescription = string.Empty;
            experiment.TransitionStatus(ExperimentLifecycleState.ResourceChecked);
            return true;
        }

        #endregion

        #region 3. Physical Trial Execution & Causal Resolution

        /// <summary>
        /// Executes the empirical trial, consuming physical inputs, evaluating thermodynamic laws,
        /// resolving failure modes or successes, recording measurements, computing quality vectors,
        /// and updating scientific knowledge without creating production capabilities.
        /// </summary>
        public void ExecuteTrial(
            ResearchExperiment experiment,
            ResearchInstitution institution,
            IndividualAgentState leadResearcher,
            IDictionary<uint, float> availableStock,
            MaterialSynthesisEngine materialEngine,
            ObservationEngine observationEngine,
            KnowledgeEngine knowledgeEngine,
            HistoricalDate currentDate,
            IRandomStream randomStream,
            SimulationChronicle chronicle = null,
            uint parentChronicleId = 0,
            ReplicationRecord? priorReplication = null)
        {
            if (experiment == null) return;
            if (experiment.Status == ExperimentLifecycleState.Completed) return;

            experiment.TransitionStatus(ExperimentLifecycleState.Running);

            if (chronicle != null)
            {
                chronicle.RecordEvent(
                    parentChronicleId > 0 ? parentChronicleId : experiment.ParentRecordId,
                    InternationalEventType.CandidateExperimentStarted,
                    institution?.PolityId ?? 1,
                    institution?.SettlementId ?? 1,
                    1,
                    currentDate,
                    1,
                    $"Empirical trial started for Experiment #{experiment.ExperimentId} ('{experiment.ExperimentalProcedure}').");
            }

            // 1. Causal Precondition: Lead Researcher Availability & Health
            if (leadResearcher == null || leadResearcher.Health < 0.10f)
            {
                experiment.CompleteEmpirical(
                    ExperimentTerminalOutcome.Failed,
                    ExperimentFailureMode.HumanError,
                    default,
                    ExperimentControl.None,
                    Array.Empty<ExperimentMeasurement>(),
                    QualityVector.Baseline,
                    knowledgeDelta: 0.01f,
                    completionDate: currentDate,
                    diagnostics: "Lead researcher was incapacitated or absent during experimental trial.");

                if (chronicle != null)
                {
                    chronicle.RecordEvent(
                        experiment.ExperimentId,
                        InternationalEventType.CandidateExperimentFailed,
                        institution?.PolityId ?? 1,
                        institution?.SettlementId ?? 1,
                        1,
                        currentDate,
                        1,
                        $"Experiment #{experiment.ExperimentId} failed due to researcher incapacitation.");
                }
                return;
            }

            // 2. Physical Resource Consumption (Mandatory: World Stock Depleted)
            float totalInputMassKg = 0f;
            if (availableStock != null)
            {
                for (int i = 0; i < experiment.Inputs.Count; i++)
                {
                    var inputReq = experiment.Inputs[i];
                    availableStock.TryGetValue(inputReq.MaterialId, out float stock);
                    float consumed = MathF.Min(stock, inputReq.RequiredMassKg);
                    availableStock[inputReq.MaterialId] = MathF.Max(0f, stock - consumed);
                    totalInputMassKg += consumed;
                }

                // Deduct fuel
                if (experiment.Design != null && experiment.Design.EstimatedFuelMassKg > 0f)
                {
                    uint fuelId = MapFuelToMaterialId(experiment.Design.Fuel);
                    if (fuelId > 0 && availableStock.TryGetValue(fuelId, out float fStock))
                    {
                        availableStock[fuelId] = MathF.Max(0f, fStock - experiment.Design.EstimatedFuelMassKg);
                    }
                }
            }

            // 3. Physical Transformation Execution & Mass Conservation
            float achievableTempC = 0f;
            float apparatusTier = institution?.ApparatusTier ?? experiment.ApparatusTier;
            float researcherSkillRatio = (byte)leadResearcher.SkillTier / 5.0f;

            if (experiment.Design != null)
            {
                // Thermal achievability check:
                achievableTempC = CalculateAchievableTemperature(
                    experiment.Design.Fuel,
                    experiment.Design.RequiresForcedDraft,
                    apparatusTier,
                    researcherSkillRatio);
            }

            float requiredTempC = experiment.Design?.TargetTemperatureC ?? 0f;
            float fuelConsumedKg = experiment.Design?.EstimatedFuelMassKg ?? 0f;
            float actualDurationHours = experiment.Design?.DurationHours ?? 8f;

            var conditions = new ExperimentProcessConditions(
                requiredTempC,
                achievableTempC,
                experiment.Design?.DurationHours ?? 8f,
                actualDurationHours,
                experiment.Design?.Fuel ?? FuelType.None,
                fuelConsumedKg,
                experiment.Design?.Atmosphere ?? AtmosphereType.VariableDraft,
                experiment.Design?.RequiresForcedDraft ?? false,
                apparatusTier,
                environmentalContamination: 0.05f);

            // 4. Physical Failure Mode Assessment
            ExperimentFailureMode failureMode = ExperimentFailureMode.None;
            string failureDiag = string.Empty;

            // Thermal check
            if (requiredTempC > 0f && achievableTempC < (requiredTempC - 15f))
            {
                failureMode = ExperimentFailureMode.ThermalFailure;
                failureDiag = $"Thermal deficit: Achieved {achievableTempC:F0}°C vs Required {requiredTempC:F0}°C.";
            }
            // Equipment check
            else if (apparatusTier < 0.15f && (apparatusTier <= 0.10f || randomStream.NextDouble() < 0.70))
            {
                failureMode = ExperimentFailureMode.EquipmentFailure;
                failureDiag = "Apparatus containment failure: crucible fractured under thermal gradient.";
            }
            // Skill check
            else if (experiment.Design != null && leadResearcher.SkillTier < (experiment.Design.RequiredMinSkill - 1) && randomStream.NextDouble() < 0.50)
            {
                failureMode = ExperimentFailureMode.HumanError;
                failureDiag = $"Operator skill deficit: {leadResearcher.SkillTier} was unable to control complex pyrotechnic reaction.";
            }
            // Agronomic biological check
            else if (experiment.ExperimentType == ExperimentType.AgriculturalExperiment && 
                     (experiment.ExperimentalProcedure.IndexOf("Saline", StringComparison.OrdinalIgnoreCase) >= 0 ||
                      (experiment.Design?.Title.IndexOf("Saline", StringComparison.OrdinalIgnoreCase) ?? -1) >= 0 ||
                      randomStream.NextDouble() < 0.35))
            {
                failureMode = ExperimentFailureMode.BiologicalFailure;
                failureDiag = "High soil osmotic stress caused poor seedling emergence in experimental parcel.";
            }

            // 5. Causal Outcome Determination (No RPG RNG)
            ExperimentTerminalOutcome terminalOutcome;
            float primaryYieldKg = 0f;
            float defectRate = 0.05f;

            if (failureMode != ExperimentFailureMode.None)
            {
                terminalOutcome = ExperimentTerminalOutcome.Failed;
                primaryYieldKg = totalInputMassKg * 0.10f; // Minimal unseparated gangue
                defectRate = 0.85f;
            }
            else
            {
                double roll = randomStream.NextDouble();

                if (roll > 0.95 && researcherSkillRatio >= 0.60f)
                {
                    // Serendipitous Unexpected Discovery
                    terminalOutcome = ExperimentTerminalOutcome.UnexpectedDiscovery;
                    primaryYieldKg = totalInputMassKg * 0.95f;
                    defectRate = 0.03f;
                }
                else
                {
                    float causalQuality = (researcherSkillRatio * 0.38f) + (apparatusTier * 0.35f) + (experiment.ExpectedObservationValue * 0.17f) + (float)(roll * 0.10);

                    if (causalQuality >= 0.70f)
                    {
                        terminalOutcome = ExperimentTerminalOutcome.Successful;
                        primaryYieldKg = totalInputMassKg * 0.85f;
                        defectRate = 0.04f;
                    }
                    else if (causalQuality >= 0.42f)
                    {
                        terminalOutcome = ExperimentTerminalOutcome.PartiallySuccessful;
                        primaryYieldKg = totalInputMassKg * 0.60f;
                        defectRate = 0.25f;
                    }
                    else if (causalQuality >= 0.25f)
                    {
                        terminalOutcome = ExperimentTerminalOutcome.Inconclusive;
                        primaryYieldKg = totalInputMassKg * 0.35f;
                        defectRate = 0.50f;
                    }
                    else
                    {
                        terminalOutcome = ExperimentTerminalOutcome.Failed;
                        failureMode = ExperimentFailureMode.ProcessFailure;
                        failureDiag = "Reaction kinetics unoptimized; excessive oxidation and incomplete phase separation.";
                        primaryYieldKg = totalInputMassKg * 0.15f;
                        defectRate = 0.75f;
                    }
                }
            }

            // 6. Deposit Conserved Output Mass back to Inventory
            if (availableStock != null && totalInputMassKg > 0.001f)
            {
                // Output mass distribution: Primary Output + Byproduct/Slag = Total Input Mass (Mass Conserved)
                float byproductSlagKg = MathF.Max(0f, totalInputMassKg - primaryYieldKg);

                uint primaryOutputMatId = experiment.Design?.PrimaryOutputMaterialId ?? 0;
                if (primaryOutputMatId == 0)
                {
                    primaryOutputMatId = experiment.Inputs.Count > 0 ? experiment.Inputs[0].MaterialId : 1;
                }
                availableStock.TryGetValue(primaryOutputMatId, out float pStock);
                availableStock[primaryOutputMatId] = pStock + primaryYieldKg;

                // Slag / Waste
                uint slagId = StandardHistoricalMaterials.SilicateSlagId;
                availableStock.TryGetValue(slagId, out float sStock);
                availableStock[slagId] = sStock + byproductSlagKg;
            }

            // 7. Measure Physical Observables
            var measurements = new List<ExperimentMeasurement>(4);
            measurements.Add(new ExperimentMeasurement("YieldMass", totalInputMassKg * 0.80f, primaryYieldKg, "kg", 0.05f, apparatusTier));
            measurements.Add(new ExperimentMeasurement("Temperature", requiredTempC, achievableTempC, "°C", 10f, 0.85f));
            measurements.Add(new ExperimentMeasurement("FuelConsumed", fuelConsumedKg, fuelConsumedKg, "kg", 0.20f, 0.90f));
            measurements.Add(new ExperimentMeasurement("DefectRate", 0.05f, defectRate, "ratio", 0.02f, researcherSkillRatio));

            // 8. Experimental Controls Evaluation
            ExperimentControl controls = ExperimentControl.None;
            if (experiment.Design != null && experiment.Design.HasControl)
            {
                float controlYield = totalInputMassKg * 0.70f;
                float controlFuel = fuelConsumedKg * 1.30f;
                float controlDefect = 0.12f;

                controls = new ExperimentControl(
                    hasControl: true,
                    controlProcessId: experiment.Design.ControlProcessId,
                    controlYield: controlYield,
                    controlFuelKg: controlFuel,
                    controlDefectRate: controlDefect,
                    treatmentYield: primaryYieldKg,
                    treatmentFuelKg: fuelConsumedKg,
                    treatmentDefectRate: defectRate);
            }

            // 9. Calculate 4-Dimensional Quality Vector <C, A, S, R>
            int repCount = priorReplication.HasValue ? priorReplication.Value.TrialIndex : 1;
            bool isIndependent = priorReplication.HasValue &&
                                 (priorReplication.Value.LeadResearcherId != leadResearcher.AgentId ||
                                  priorReplication.Value.InstitutionId != (institution?.InstitutionId ?? 0));

            float consistency = terminalOutcome == ExperimentTerminalOutcome.Successful ? 0.90f :
                                terminalOutcome == ExperimentTerminalOutcome.PartiallySuccessful ? 0.70f : 0.30f;
            float accuracy = Math.Clamp(researcherSkillRatio * 0.50f + apparatusTier * 0.50f, 0.10f, 0.99f);
            float specificity = Math.Clamp(0.35f + apparatusTier * 0.45f + (controls.HasControl ? 0.15f : 0f), 0.10f, 0.99f);
            float reproducibility = priorReplication.HasValue
                ? (isIndependent ? 0.85f : 0.65f)
                : 0.30f;

            var quality = new QualityVector(consistency, accuracy, specificity, reproducibility);

            // 10. Failure to Knowledge & Epistemic Updates
            float knowledgeDelta;
            if (terminalOutcome == ExperimentTerminalOutcome.Successful)
            {
                knowledgeDelta = 0.20f + (researcherSkillRatio * 0.15f);
            }
            else if (terminalOutcome == ExperimentTerminalOutcome.PartiallySuccessful)
            {
                knowledgeDelta = 0.10f + (researcherSkillRatio * 0.08f);
            }
            else if (terminalOutcome == ExperimentTerminalOutcome.Failed)
            {
                // Failure Knowledge Scaling:
                // Delta Q_neg = K_fail * (0.50 + 0.50 * S_investigator) * E_apparatus
                float kFail = 0.08f;
                knowledgeDelta = kFail * (0.50f + 0.50f * researcherSkillRatio) * apparatusTier;
            }
            else if (terminalOutcome == ExperimentTerminalOutcome.UnexpectedDiscovery)
            {
                knowledgeDelta = 0.25f + (researcherSkillRatio * 0.15f);
            }
            else
            {
                knowledgeDelta = 0.03f;
            }

            // 11. Record Empirical Observation
            if (observationEngine != null)
            {
                string phenomenonTag = terminalOutcome == ExperimentTerminalOutcome.Failed
                    ? $"{experiment.ExperimentalProcedure}.NegativeBoundary"
                    : $"{experiment.ExperimentalProcedure}.TrialResult";

                var obs = observationEngine.RecordObservation(
                    leadResearcher,
                    experiment.TargetDomain,
                    institution?.SettlementId ?? 1,
                    1,
                    currentDate,
                    phenomenonTag,
                    measuredValue: primaryYieldKg,
                    expectedValue: totalInputMassKg * 0.80f,
                    apparatusTier: apparatusTier,
                    environmentalContext: 0.5f,
                    documentationQuality: institution?.ArchiveScrollCount > 10 ? 0.85f : 0.50f,
                    provenance: $"Experiment#{experiment.ExperimentId}.{terminalOutcome}",
                    parentExperimentId: experiment.ExperimentId);

                obs.ObservationQuality = quality.ComputeCompositeIndex(repCount);
                experiment.AddObservation(obs.ObservationId);

                if (chronicle != null)
                {
                    chronicle.RecordEvent(
                        experiment.ExperimentId,
                        InternationalEventType.EmpiricalObservationRecorded,
                        institution?.PolityId ?? 1,
                        institution?.SettlementId ?? 1,
                        1,
                        currentDate,
                        1,
                        $"Empirical observation recorded from Experiment #{experiment.ExperimentId} in {experiment.TargetDomain}.");
                }
            }

            // 12. Update Scientific Knowledge if Applicable
            if (knowledgeEngine != null && experiment.HypothesisId > 0)
            {
                // Existing hypothesis pathway
            }
            else if (knowledgeEngine != null && (terminalOutcome == ExperimentTerminalOutcome.Successful || terminalOutcome == ExperimentTerminalOutcome.UnexpectedDiscovery))
            {
                // Formalize or update empirical knowledge
                var kRecord = knowledgeEngine.SynthesizeEmpiricalKnowledge(
                    experiment.TargetDomain,
                    $"Empirical.{experiment.ExperimentalProcedure}",
                    leadResearcher.AgentId,
                    institution?.InstitutionId ?? 0,
                    currentDate,
                    experiment.ProducedObservationIds,
                    quality,
                    initialConfidence: 0.60f);

                experiment.AddKnowledgeRecord(kRecord.KnowledgeId);

                if (chronicle != null)
                {
                    chronicle.RecordEvent(
                        experiment.ExperimentId,
                        InternationalEventType.ScientificKnowledgeUpdatedByExperiment,
                        institution?.PolityId ?? 1,
                        institution?.SettlementId ?? 1,
                        1,
                        currentDate,
                        2,
                        $"Scientific knowledge updated: '{kRecord.CanonicalTag}' through empirical experiment #{experiment.ExperimentId}.");
                }
            }

            // 13. Threshold Check for Future Technology Validation (Evidence Readiness, NOT Tech Unlock!)
            if (terminalOutcome == ExperimentTerminalOutcome.Successful && quality.ComputeCompositeIndex(repCount) >= 0.70f && repCount >= 2)
            {
                // Evidence is rigorously established for Stage 2.1-C-D validation evaluation.
                // Strict rule: 0 Technologies created here!
                experiment.SufficientEvidenceForFutureValidation = true;
            }

            // 14. Apparatus Wear
            institution?.DegradeApparatus(0.015f);

            // 15. Complete Experiment State
            experiment.CompleteEmpirical(
                terminalOutcome,
                failureMode,
                conditions,
                controls,
                measurements,
                quality,
                knowledgeDelta,
                currentDate,
                failureDiag);

            if (chronicle != null)
            {
                var eventType = terminalOutcome == ExperimentTerminalOutcome.Successful ? InternationalEventType.CandidateExperimentCompleted :
                                terminalOutcome == ExperimentTerminalOutcome.Failed ? InternationalEventType.CandidateExperimentFailed :
                                terminalOutcome == ExperimentTerminalOutcome.UnexpectedDiscovery ? InternationalEventType.UnexpectedDiscoveryObserved :
                                InternationalEventType.CandidateExperimentCompleted;

                chronicle.RecordEvent(
                    experiment.ExperimentId,
                    eventType,
                    institution?.PolityId ?? 1,
                    institution?.SettlementId ?? 1,
                    1,
                    currentDate,
                    terminalOutcome == ExperimentTerminalOutcome.Successful ? (byte)2 : (byte)1,
                    $"Experiment #{experiment.ExperimentId} concluded: {terminalOutcome}. FailureMode: {failureMode}. Knowledge Delta: {knowledgeDelta:F3}.");
            }
        }

        #endregion

        #region Helper Utilities

        private static ExperimentType MapCandidateToExperimentType(CandidateType cType)
        {
            switch (cType)
            {
                case CandidateType.MaterialSubstitution:
                case CandidateType.ResourceSubstitution:
                    return ExperimentType.MaterialSubstitution;
                case CandidateType.MaterialCombination:
                    return ExperimentType.MaterialTransformation;
                case CandidateType.ThermalProcessModification:
                case CandidateType.EnergySubstitution:
                    return ExperimentType.ThermalExperiment;
                case CandidateType.ProcessModification:
                case CandidateType.MechanicalProcessModification:
                case CandidateType.ProductionOptimization:
                    return ExperimentType.ProcessOptimization;
                case CandidateType.EquipmentModification:
                    return ExperimentType.EquipmentExperiment;
                case CandidateType.ToolModification:
                    return ExperimentType.ToolExperiment;
                case CandidateType.AgriculturalTechnique:
                    return ExperimentType.AgriculturalExperiment;
                default:
                    return ExperimentType.MaterialTransformation;
            }
        }

        private static ScientificDomain MapDomain(CandidateType cType)
        {
            if (cType == CandidateType.AgriculturalTechnique) return ScientificDomain.AgronomyAndBotany;
            if (cType == CandidateType.ThermalProcessModification) return ScientificDomain.CeramicsAndRefractories;
            return ScientificDomain.Metallurgy;
        }

        private static IReadOnlyList<string> GetPlannedMeasurements(ExperimentType type)
        {
            switch (type)
            {
                case ExperimentType.AgriculturalExperiment:
                    return new[] { "CropYield", "GerminationRate", "SalinityTolerance", "WaterConsumption" };
                case ExperimentType.ThermalExperiment:
                    return new[] { "PeakTemperature", "FuelConsumptionRate", "ThermalGradient", "RefractorySpalling" };
                case ExperimentType.MaterialSubstitution:
                    return new[] { "YieldMass", "AlloyPurity", "HardnessMohs", "SlagRatio" };
                default:
                    return new[] { "YieldMass", "Temperature", "FuelConsumed", "DefectRate" };
            }
        }

        private static float CalculateAchievableTemperature(
            FuelType fuel,
            bool forcedDraft,
            float apparatusTier,
            float operatorSkillRatio)
        {
            float baseTemp = fuel switch
            {
                FuelType.None => 20f,
                FuelType.GreenWood => 650f,
                FuelType.DryHardwood => 850f,
                FuelType.Charcoal => 1050f,
                FuelType.MineralCoal => 1250f,
                FuelType.Coke => 1350f,
                _ => 800f
            };

            if (forcedDraft)
            {
                baseTemp += 200f;
            }

            baseTemp += apparatusTier * 150f;
            baseTemp += operatorSkillRatio * 50f;

            return baseTemp;
        }

        private static uint MapFuelToMaterialId(FuelType fuel)
        {
            switch (fuel)
            {
                case FuelType.Charcoal:
                    return StandardHistoricalMaterials.HardwoodCharcoalId;
                case FuelType.DryHardwood:
                    return StandardHistoricalMaterials.DryHardwoodId;
                case FuelType.GreenWood:
                    return StandardHistoricalMaterials.GreenWoodId;
                default:
                    return 0;
            }
        }

        #endregion
    }
}
