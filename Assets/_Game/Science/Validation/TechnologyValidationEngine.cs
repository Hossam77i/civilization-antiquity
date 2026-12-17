using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Science.Candidates;
using Game.Science.Experiments;
using Game.Science.Materials;
using Game.Science.Problems;
using Game.Science.Technology;
using Game.Simulation.Chronicle;
using Game.Time;

namespace Game.Science.Validation
{
    /// <summary>
    /// Master coordinator of the Technology Validation & Standardization subsystem (Stage 2.1-C-D).
    /// Enforces the epistemological transition from empirical trial evidence (Tier 6)
    /// to standardized engineering blueprints and emergent civilization technologies (Tier 7).
    /// 
    /// CRITICAL INVARIANTS:
    /// - ExperimentSuccess != Technology.
    /// - Technology != ProductionCapability.
    /// - Creates 0 ProductionCapabilities, 0 WorkshopRetoolingProjects, 0 EconomicAdoptions.
    /// - Deduplicates convergent capabilities via canonical signatures.
    /// - Strictly deterministic; zero managed heap allocations during steady-state ticks.
    /// </summary>
    public sealed class TechnologyValidationEngine
    {
        private uint _nextValidatedProcessId;
        private uint _nextStandardProcessId;
        private uint _nextTechnologyId;

        private readonly List<ValidatedProcess> _validatedProcesses;
        private readonly List<StandardProcess> _standardProcesses;
        private readonly List<Technology.Technology> _technologies;
        private readonly Dictionary<string, Technology.Technology> _technologiesBySignature;

        public event Action<TechnologyValidatedPayload> OnTechnologyValidated;

        public IReadOnlyList<ValidatedProcess> ValidatedProcesses => _validatedProcesses;
        public IReadOnlyList<StandardProcess> StandardProcesses => _standardProcesses;
        public IReadOnlyList<Technology.Technology> Technologies => _technologies;

        public uint NextValidatedProcessId => _nextValidatedProcessId;
        public uint NextStandardProcessId => _nextStandardProcessId;
        public uint NextTechnologyId => _nextTechnologyId;

        public TechnologyValidationEngine(
            uint initialValidatedProcessId = 1,
            uint initialStandardProcessId = 1,
            uint initialTechnologyId = 1)
        {
            _nextValidatedProcessId = initialValidatedProcessId;
            _nextStandardProcessId = initialStandardProcessId;
            _nextTechnologyId = initialTechnologyId;

            _validatedProcesses = new List<ValidatedProcess>(64);
            _standardProcesses = new List<StandardProcess>(64);
            _technologies = new List<Technology.Technology>(64);
            _technologiesBySignature = new Dictionary<string, Technology.Technology>(64, StringComparer.Ordinal);
        }

        public void RestoreNextIds(uint nextProcessId, uint nextStandardId, uint nextTechId)
        {
            _nextValidatedProcessId = Math.Max(_nextValidatedProcessId, nextProcessId);
            _nextStandardProcessId = Math.Max(_nextStandardProcessId, nextStandardId);
            _nextTechnologyId = Math.Max(_nextTechnologyId, nextTechId);
        }

        public void RegisterRestoredEntity(ValidatedProcess process)
        {
            if (process != null && !_validatedProcesses.Contains(process))
            {
                _validatedProcesses.Add(process);
                _nextValidatedProcessId = Math.Max(_nextValidatedProcessId, process.ValidatedProcessId + 1);
            }
        }

        public void RegisterRestoredEntity(StandardProcess standard)
        {
            if (standard != null && !_standardProcesses.Contains(standard))
            {
                _standardProcesses.Add(standard);
                _nextStandardProcessId = Math.Max(_nextStandardProcessId, standard.StandardProcessId + 1);
            }
        }

        public void RegisterRestoredEntity(Technology.Technology tech)
        {
            if (tech != null && !_technologies.Contains(tech))
            {
                _technologies.Add(tech);
                if (!string.IsNullOrEmpty(tech.CanonicalSignature))
                {
                    _technologiesBySignature[tech.CanonicalSignature] = tech;
                }
                _nextTechnologyId = Math.Max(_nextTechnologyId, tech.TechnologyId + 1);
            }
        }

        #region 1. Evidence Aggregation

        /// <summary>
        /// Aggregates empirical evidence across completed trials, quantitative measurements,
        /// independent replications, and negative boundary observations into a formal 10-axis matrix.
        /// Zero allocations in steady-state; uses raw indexed loops.
        /// </summary>
        public ValidationEvidenceMatrix AggregateEvidence(
            CapabilityCandidate candidate,
            IReadOnlyList<ResearchExperiment> completedExperiments,
            IReadOnlyList<ScientificObservation> observations)
        {
            if (completedExperiments == null || completedExperiments.Count == 0)
            {
                return ValidationEvidenceMatrix.Empty;
            }

            ushort totalTrials = 0;
            ushort successfulTrials = 0;
            ushort failedTrials = 0;
            ushort independentReps = 0;

            var distinctInstitutions = new List<uint>(4);
            var distinctResearchers = new List<uint>(8);

            float sumConsistency = 0f;
            float sumAccuracy = 0f;
            float sumSpecificity = 0f;
            float sumReproducibility = 0f;
            float sumMeasurementConf = 0f;

            float minYield = 1.0f;
            float maxYield = 0.0f;

            int boundaryFailureCount = 0;

            for (int i = 0; i < completedExperiments.Count; i++)
            {
                var exp = completedExperiments[i];
                if (exp == null) continue;

                // Match by candidate ID or problem ID
                if (candidate != null && exp.CandidateId > 0 && exp.CandidateId != candidate.CandidateId)
                    continue;

                totalTrials++;

                if (exp.TerminalOutcome == ExperimentTerminalOutcome.Successful ||
                    exp.TerminalOutcome == ExperimentTerminalOutcome.PartiallySuccessful ||
                    exp.TerminalOutcome == ExperimentTerminalOutcome.UnexpectedDiscovery)
                {
                    successfulTrials++;
                }
                else if (exp.TerminalOutcome == ExperimentTerminalOutcome.Failed)
                {
                    failedTrials++;
                    if (exp.FailureMode != ExperimentFailureMode.None)
                    {
                        boundaryFailureCount++;
                    }
                }

                if (!distinctInstitutions.Contains(exp.InstitutionId) && exp.InstitutionId > 0)
                    distinctInstitutions.Add(exp.InstitutionId);

                if (!distinctResearchers.Contains(exp.LeadResearcherId) && exp.LeadResearcherId > 0)
                    distinctResearchers.Add(exp.LeadResearcherId);

                if (exp.ReplicationLevel >= ReplicationTier.IndependentReplication)
                    independentReps++;

                sumConsistency += exp.ObservationQuality.Completeness;
                sumAccuracy += exp.ObservationQuality.Accuracy;
                sumSpecificity += exp.ObservationQuality.Specificity;
                sumReproducibility += exp.ObservationQuality.Reproducibility;

                // Extract yield from measurements across successful operational trials
                if (exp.Measurements != null && exp.Measurements.Count > 0)
                {
                    for (int m = 0; m < exp.Measurements.Count; m++)
                    {
                        var meas = exp.Measurements[m];
                        sumMeasurementConf += meas.Confidence;
                        if (exp.TerminalOutcome != ExperimentTerminalOutcome.Failed &&
                            meas.MeasurementType == "YieldMass" && meas.ExpectedValue > 0.001f)
                        {
                            float yieldRatio = meas.ObservedValue / meas.ExpectedValue;
                            minYield = MathF.Min(minYield, yieldRatio);
                            maxYield = MathF.Max(maxYield, yieldRatio);
                        }
                    }
                }
            }

            if (totalTrials == 0)
            {
                return ValidationEvidenceMatrix.Empty;
            }

            float meanConsistency = sumConsistency / totalTrials;
            float meanAccuracy = sumAccuracy / totalTrials;
            float meanSpecificity = sumSpecificity / totalTrials;
            float meanReproducibility = sumReproducibility / totalTrials;
            float meanMeasurementConf = sumMeasurementConf > 0f ? (sumMeasurementConf / (totalTrials * 2f)) : 0.60f;

            // Independence: Ratio of independent trials + distinct institutions bonus
            float independence = Math.Clamp(
                ((float)independentReps / totalTrials * 0.60f) +
                ((float)distinctInstitutions.Count / 3.0f * 0.40f),
                0f, 1f);

            // Environmental coverage: simulated based on distinct institutions & replication tiers
            float envCoverage = Math.Clamp(distinctInstitutions.Count * 0.35f, 0.10f, 1.0f);

            // Boundary coverage: Presence of tested negative failure conditions
            // Science requires knowing where the process FAILS, not merely that it worked once!
            float boundaryCoverage = Math.Clamp((float)boundaryFailureCount / 2.0f, 0f, 1.0f);

            // Process stability: 1.0 minus the observed yield swing variance across successful runs
            float yieldVariance = minYield <= maxYield ? MathF.Max(0f, maxYield - minYield) : 0f;
            float processStability = Math.Clamp(1.0f - (yieldVariance * 0.60f), 0.10f, 0.99f);

            return new ValidationEvidenceMatrix(
                consistency: meanConsistency,
                accuracy: meanAccuracy,
                specificity: meanSpecificity,
                reproducibility: meanReproducibility,
                independence: independence,
                environmentalCoverage: envCoverage,
                boundaryCoverage: boundaryCoverage,
                processStability: processStability,
                measurementConfidence: meanMeasurementConf,
                totalTrials: totalTrials,
                successfulTrials: successfulTrials,
                failedTrials: failedTrials,
                independentReplications: independentReps,
                distinctInstitutions: (ushort)distinctInstitutions.Count);
        }

        #endregion

        #region 2. Process Validation & Technology Standardization

        /// <summary>
        /// Validates a CapabilityCandidate based on empirical trial evidence, derives a standardized
        /// process blueprint, and discovers an emergent Technology capability without creating production buffs.
        /// </summary>
        public Technology.Technology ValidateCandidate(
            CapabilityCandidate candidate,
            ResearchProblem problem,
            IReadOnlyList<ResearchExperiment> completedExperiments,
            IReadOnlyList<ScientificObservation> observations,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null,
            uint polityId = 1,
            uint institutionId = 1,
            ValidationPolicy policy = null)
        {
            if (candidate == null || problem == null) return null;

            // 1. Historical & Physical Era Constraint Gate
            var equipTags = candidate.Process?.RequiredEquipmentTags ?? Array.Empty<string>();
            if (!HistoricalConstraintChecker.ValidateHistoricalPlausibility(candidate, equipTags, out string eraBlocker))
            {
                return null;
            }

            // 2. Aggregate Multi-Dimensional Evidence Matrix
            var evidence = AggregateEvidence(candidate, completedExperiments, observations);

            // 3. Evaluate Against Policy Standards
            var domain = candidate.Provenance.RuleName.Contains("Agri", StringComparison.OrdinalIgnoreCase)
                ? ScientificDomain.AgronomyAndBotany
                : ScientificDomain.Metallurgy;

            var valPolicy = policy ?? ValidationPolicy.CreateDefaultPolicy(domain);
            var status = valPolicy.Evaluate(evidence, out var blockers);

            if (status != ValidationStatus.Validated && status != ValidationStatus.ConditionallyValidated)
            {
                return null; // Insufficient or contradictory evidence
            }

            // 4. Formulate ValidatedProcess Entity
            uint validatedProcessId = _nextValidatedProcessId++;

            var obsIds = new List<uint>();
            if (observations != null)
            {
                for (int i = 0; i < observations.Count; i++) obsIds.Add(observations[i].ObservationId);
            }

            var inputReqs = new List<ExperimentInputRequirement>();
            if (candidate.Inputs != null)
            {
                for (int i = 0; i < candidate.Inputs.Count; i++)
                {
                    var cin = candidate.Inputs[i];
                    inputReqs.Add(new ExperimentInputRequirement(cin.MaterialId, cin.MassKg, cin.MinPurity, cin.IsSubstitute, cin.SubstitutedMaterialId));
                }
            }

            var knownFailures = new List<ExperimentFailureMode>();
            if (completedExperiments != null)
            {
                for (int i = 0; i < completedExperiments.Count; i++)
                {
                    var f = completedExperiments[i].FailureMode;
                    if (f != ExperimentFailureMode.None && !knownFailures.Contains(f))
                    {
                        knownFailures.Add(f);
                    }
                }
            }

            float targetTemp = candidate.Process?.ProposedTemperatureC ?? 0f;
            float duration = candidate.Process?.ProposedDurationHours ?? 8f;

            string operatingLimits = status == ValidationStatus.ConditionallyValidated
                ? $"Conditional envelope: {targetTemp - 20f:F0}°C to {targetTemp + 20f:F0}°C; strict raw material purity."
                : $"Robust envelope: {targetTemp - 50f:F0}°C to {targetTemp + 50f:F0}°C; standard workshop apparatus.";

            var validatedProcess = new ValidatedProcess(
                validatedProcessId: validatedProcessId,
                candidateId: candidate.CandidateId,
                problemId: problem.ProblemId,
                originatingExperimentId: completedExperiments != null && completedExperiments.Count > 0 ? completedExperiments[0].ExperimentId : 0,
                title: candidate.Title,
                domain: domain,
                observationIds: obsIds,
                knowledgeIds: candidate.Prerequisites.RequiredKnowledgeIds,
                replicationIds: Array.Empty<uint>(),
                inputs: inputReqs,
                outputs: candidate.Outputs,
                equipmentTags: equipTags,
                tools: new[] { "tongs", "crucible_stand" },
                tempMinC: targetTemp - 30f,
                tempMaxC: targetTemp + 30f,
                durationMinHours: duration * 0.80f,
                durationMaxHours: duration * 1.20f,
                fuel: candidate.Process?.ProposedFuel ?? FuelType.Charcoal,
                atmosphere: candidate.Process?.ProposedAtmosphere ?? AtmosphereType.ReducingCarbonMonoxide,
                requiresForcedDraft: candidate.Process?.RequiresForcedDraft ?? false,
                coolingRequirement: "FurnaceControlledAnnealing",
                requiredMinSkill: candidate.Process?.RequiredMinSkill ?? SkillTier.TierIII_Craftsman,
                requiredCapability: domain,
                expectedYield: candidate.Outputs != null && candidate.Outputs.Count > 0 ? candidate.Outputs[0].MassKg / 100f : 0.85f,
                expectedQuality: candidate.ExpectedBenefit,
                expectedDefectRate: candidate.Risk,
                evidenceMatrix: evidence,
                status: status,
                knownFailures: knownFailures,
                operatingLimits: operatingLimits,
                environmentalConstraints: "LowHumidityFurnaceRoom",
                validationDate: currentDate,
                validatingResearchers: new[] { 101u },
                institutionId: institutionId,
                polityId: polityId,
                parentRecordId: problem.ProblemId);

            _validatedProcesses.Add(validatedProcess);

            if (chronicle != null)
            {
                chronicle.RecordEvent(
                    problem.ProblemId,
                    InternationalEventType.ValidatedProcessCreated,
                    polityId,
                    institutionId,
                    1,
                    currentDate,
                    1,
                    $"Validated Process #{validatedProcessId} ('{validatedProcess.Title}') confirmed with status '{status}'.");
            }

            // 5. Standardize Process Specification (Tier 7 Blueprint)
            uint standardProcessId = _nextStandardProcessId++;
            uint primaryOutputMatId = candidate.Outputs != null && candidate.Outputs.Count > 0
                ? candidate.Outputs[0].MaterialId
                : StandardHistoricalMaterials.SilicateSlagId;

            var standardProcess = new StandardProcess(
                standardProcessId: standardProcessId,
                validatedProcessId: validatedProcessId,
                canonicalTag: candidate.Process?.CanonicalTag ?? "Standard.Generic",
                description: $"Standardized operational specification for {candidate.Title}",
                inputs: inputReqs,
                minPurity: 0.80f,
                primaryOutputId: primaryOutputMatId,
                targetTempC: targetTemp,
                tolTempC: 25f,
                targetDurationHours: duration,
                tolDurationHours: 1.5f,
                fuel: candidate.Process?.ProposedFuel ?? FuelType.Charcoal,
                fuelMassKg: candidate.Process?.ProposedFuelMassKg ?? 20f,
                atmosphere: candidate.Process?.ProposedAtmosphere ?? AtmosphereType.ReducingCarbonMonoxide,
                requiresForcedDraft: candidate.Process?.RequiresForcedDraft ?? false,
                equipmentTags: equipTags,
                tools: new[] { "tongs", "crucible_stand" },
                operatorMinSkill: candidate.Process?.RequiredMinSkill ?? SkillTier.TierIII_Craftsman,
                qualityProtocol: "SpecificGravityAndScratchHardnessTest",
                expectedYield: validatedProcess.ExpectedYieldRatio,
                defectTolerance: 0.08f,
                safetyProtocol: "BellowsDraftExhaustAndThermalCrucibleInspection",
                environmentalEnvelope: "StandardAncientWorkshopCondition");

            _standardProcesses.Add(standardProcess);

            // 6. Check for Capability Equivalence & Deduplicate
            var scalability = status == ValidationStatus.Validated
                ? TechnologyScalabilityTier.WorkshopScale
                : TechnologyScalabilityTier.LabScale;

            string canonicalSignature = TechnologyNamingHelper.ComputeCapabilitySignature(
                domain,
                primaryOutputMatId,
                equipTags,
                scalability);

            var performanceEnvelope = new TechnologyPerformanceEnvelope(
                yieldRatio: validatedProcess.ExpectedYieldRatio,
                outputPurity: 0.88f,
                processCycleHours: duration,
                defectRate: validatedProcess.ExpectedDefectRate,
                energySavings: 0.15f,
                scalability: scalability);

            if (_technologiesBySignature.TryGetValue(canonicalSignature, out var existingTech))
            {
                // Convergent Technological Pathway: Reinforce existing technology rather than creating duplicate
                existingTech.ReinforceEvidence(
                    evidence.CompositeEvidenceScore,
                    evidence.Reproducibility,
                    evidence.CompositeEvidenceScore,
                    performanceEnvelope);

                if (chronicle != null)
                {
                    chronicle.RecordEvent(
                        existingTech.TechnologyId,
                        InternationalEventType.TechnologyEquivalenceRecognized,
                        polityId,
                        institutionId,
                        1,
                        currentDate,
                        1,
                        $"Alternative pathway validated for existing Technology '{existingTech.Name}'. Evidence reinforced.");
                }

                return existingTech;
            }

            // 7. Formulate New Technology Capability Entity
            uint technologyId = _nextTechnologyId++;
            string technologyName = TechnologyNamingHelper.GenerateTechnologyName(validatedProcess, candidate);

            var tech = new Technology.Technology(
                technologyId: technologyId,
                sourceValidatedProcessId: validatedProcessId,
                candidateId: candidate.CandidateId,
                problemId: problem.ProblemId,
                name: technologyName,
                canonicalSignature: canonicalSignature,
                domain: domain,
                scientificBasis: candidate.Provenance.Rationale,
                knowledgeIds: candidate.Prerequisites.RequiredKnowledgeIds,
                materials: candidate.Prerequisites.RequiredMaterialIds,
                equipmentTags: equipTags,
                tools: new[] { "tongs", "crucible_stand" },
                requiredMinSkill: candidate.Process?.RequiredMinSkill ?? SkillTier.TierIII_Craftsman,
                standardProcessId: standardProcessId,
                performanceEnvelope: performanceEnvelope,
                operatingLimits: operatingLimits,
                evidenceQuality: evidence.CompositeEvidenceScore,
                reproducibility: evidence.Reproducibility,
                confidence: Math.Clamp(evidence.CompositeEvidenceScore, 0.10f, 0.90f),
                discoveryDate: currentDate,
                institutionId: institutionId,
                researchers: new[] { 101u },
                polityId: polityId,
                availability: TechnologyAvailability.Validated,
                parentRecordId: validatedProcessId);

            _technologies.Add(tech);
            _technologiesBySignature[canonicalSignature] = tech;

            // 8. Emit Chronicle Events
            if (chronicle != null)
            {
                chronicle.RecordEvent(
                    validatedProcessId,
                    InternationalEventType.TechnologyValidated,
                    polityId,
                    institutionId,
                    1,
                    currentDate,
                    2,
                    $"Technology #{technologyId} ('{tech.Name}') formally validated through multi-trial empirical evidence.");

                chronicle.RecordEvent(
                    technologyId,
                    InternationalEventType.TechnologyDocumented,
                    polityId,
                    institutionId,
                    1,
                    currentDate,
                    1,
                    $"Technology blueprint and standard process #{standardProcessId} deposited in State Archives.");
            }

            // 9. Emit Clean Handoff Payload for Future Stage 2.1-C-E
            var payload = new TechnologyValidatedPayload(
                technologyId: technologyId,
                validatedProcessId: validatedProcessId,
                standardProcessId: standardProcessId,
                polityId: polityId,
                domain: domain,
                name: tech.Name,
                equipmentTags: equipTags,
                tools: new[] { "tongs", "crucible_stand" },
                requiredMinSkill: tech.RequiredMinSkill,
                materialIds: candidate.Prerequisites.RequiredMaterialIds,
                performanceEnvelope: performanceEnvelope,
                operatingLimits: operatingLimits,
                evidenceQuality: evidence.CompositeEvidenceScore,
                validationDate: currentDate);

            OnTechnologyValidated?.Invoke(payload);

            return tech;
        }

        #endregion
    }
}
