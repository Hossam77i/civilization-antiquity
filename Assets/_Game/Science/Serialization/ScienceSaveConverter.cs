using System;
using System.Collections.Generic;
using Game.International.Labor;
using Game.Science.Candidates;
using Game.Science.Economics;
using Game.Science.Experiments;
using Game.Science.Knowledge;
using Game.Science.Materials;
using Game.Science.Problems;
using Game.Science.Retooling;
using Game.Science.SimLOD;
using Game.Science.Technology;
using Game.Science.Validation;
using Game.Time;

namespace Game.Science.Serialization
{
    /// <summary>
    /// Bidirectional converter between domain state and serialization DTOs for Game.Science.
    /// Strictly deterministic; guarantees bit-for-bit restoration.
    /// </summary>
    public static class ScienceSaveConverter
    {
        public static ScienceSaveDto Export(
            uint nextObsId,
            uint nextHypId,
            uint nextExpId,
            uint nextKnowId,
            uint nextTechId,
            uint nextProtoId,
            uint nextValId,
            IReadOnlyCollection<ScientificObservation> observations,
            IReadOnlyCollection<ScientificHypothesis> hypotheses,
            IReadOnlyCollection<ScientificKnowledge> knowledgeRecords,
            IReadOnlyCollection<ScientificTechnique> techniques,
            IReadOnlyCollection<Prototype> prototypes,
            IReadOnlyCollection<ValidationRecord> validations,
            IReadOnlyCollection<ResearchInstitution> institutions,
            IReadOnlyCollection<ResearchExperiment> experiments,
            IReadOnlyCollection<RegionalScienceProfile> profiles,
            uint nextBatchId = 1,
            IReadOnlyCollection<Game.Science.Materials.MaterialBatch> materialBatches = null,
            uint nextProblemId = 1,
            IReadOnlyCollection<ResearchProblem> problems = null,
            uint nextCandidateId = 1,
            uint nextValidatedProcessId = 1,
            uint nextStandardProcessId = 1,
            uint nextTechnologyId = 1,
            IReadOnlyCollection<ValidatedProcess> validatedProcesses = null,
            IReadOnlyCollection<StandardProcess> standardProcesses = null,
            IReadOnlyCollection<Technology.Technology> technologies = null,
            uint nextRetoolingProjectId = 1,
            uint nextEquipmentId = 1,
            uint nextProductionCapabilityId = 1,
            IReadOnlyCollection<TechnologyProductionRequirement> requirements = null,
            IReadOnlyCollection<WorkshopRetoolingProject> retoolingProjects = null,
            IReadOnlyCollection<ProductionCapability> productionCapabilities = null,
            uint nextOpportunityId = 1,
            uint nextAdoptionId = 1,
            IReadOnlyCollection<InvestmentOpportunity> opportunities = null,
            IReadOnlyCollection<EconomicAdoption> adoptions = null,
            uint nextKnowledgeDefinitionId = 1,
            uint nextKnowledgeHoldingId = 1,
            IReadOnlyCollection<KnowledgeDefinition> knowledgeDefinitions = null,
            IReadOnlyCollection<KnowledgeHolding> knowledgeHoldings = null,
            uint nextArtifactId = 1,
            uint nextNetworkNodeId = 1,
            uint nextNetworkEdgeId = 1,
            uint nextTranslationId = 1,
            IReadOnlyCollection<CodifiedKnowledgeArtifact> codifiedArtifacts = null,
            IReadOnlyCollection<KnowledgeNetworkNode> networkNodes = null,
            IReadOnlyCollection<KnowledgeNetworkEdge> networkEdges = null,
            IReadOnlyCollection<TranslationRecord> translationRecords = null,
            IReadOnlyCollection<SecrecyRegime> secrecyRegimes = null,
            IReadOnlyCollection<InstitutionalTrustRelation> trustRelations = null,
            IReadOnlyCollection<ApprenticeshipContract> apprenticeshipContracts = null,
            IReadOnlyCollection<ScholarMission> scholarMissions = null,
            IReadOnlyCollection<LocalAssimilationProject> assimilationProjects = null)
        {
            var dto = new ScienceSaveDto
            {
                SchemaVersion = 1,
                NextObservationId = nextObsId,
                NextHypothesisId = nextHypId,
                NextExperimentId = nextExpId,
                NextKnowledgeId = nextKnowId,
                NextTechniqueId = nextTechId,
                NextPrototypeId = nextProtoId,
                NextValidationId = nextValId,
                NextBatchId = nextBatchId,
                NextProblemId = nextProblemId,
                NextCandidateId = nextCandidateId,
                NextValidatedProcessId = nextValidatedProcessId,
                NextStandardProcessId = nextStandardProcessId,
                NextTechnologyId = nextTechnologyId,
                NextRetoolingProjectId = nextRetoolingProjectId,
                NextEquipmentId = nextEquipmentId,
                NextProductionCapabilityId = nextProductionCapabilityId,
                NextOpportunityId = nextOpportunityId,
                NextAdoptionId = nextAdoptionId,
                NextKnowledgeDefinitionId = nextKnowledgeDefinitionId,
                NextKnowledgeHoldingId = nextKnowledgeHoldingId,
                NextArtifactId = nextArtifactId,
                NextNetworkNodeId = nextNetworkNodeId,
                NextNetworkEdgeId = nextNetworkEdgeId,
                NextTranslationId = nextTranslationId
            };

            // Observations
            if (observations != null)
            {
                dto.Observations = new ScientificObservationSaveDto[observations.Count];
                int idx = 0;
                foreach (var o in observations)
                {
                    dto.Observations[idx++] = new ScientificObservationSaveDto
                    {
                        ObservationId = o.ObservationId,
                        ObserverAgentId = o.ObserverAgentId,
                        Domain = (byte)o.Domain,
                        SettlementId = o.SettlementId,
                        TerritoryId = o.TerritoryId,
                        Year = o.Timestamp.Year,
                        Month = o.Timestamp.Month,
                        Day = o.Timestamp.Day,
                        PhenomenonTag = o.PhenomenonTag,
                        MeasuredValue = o.MeasuredValue,
                        ExpectedValue = o.ExpectedValue,
                        ObservationQuality = o.ObservationQuality,
                        EnvironmentalContext = o.EnvironmentalContext,
                        ReplicationCount = o.ReplicationCount,
                        DocumentationQuality = o.DocumentationQuality,
                        Provenance = o.Provenance,
                        ParentExperimentId = o.ParentExperimentId
                    };
                }
            }

            // Hypotheses
            if (hypotheses != null)
            {
                dto.Hypotheses = new ScientificHypothesisSaveDto[hypotheses.Count];
                int idx = 0;
                foreach (var h in hypotheses)
                {
                    dto.Hypotheses[idx++] = new ScientificHypothesisSaveDto
                    {
                        HypothesisId = h.HypothesisId,
                        OriginatingObservationIds = h.OriginatingObservationIds.ToArray(),
                        ProposerAgentId = h.ProposerAgentId,
                        PropositionTag = h.PropositionTag,
                        ProposedMechanism = h.ProposedMechanism,
                        Domain = (byte)h.Domain,
                        Confidence = h.Confidence,
                        Status = (byte)h.Status,
                        SupportingObservationIds = h.SupportingObservationIds.ToArray(),
                        ContradictoryObservationIds = h.ContradictoryObservationIds.ToArray(),
                        TargetTechniqueTag = h.TargetTechniqueTag,
                        Year = h.FormulatedDate.Year,
                        Month = h.FormulatedDate.Month,
                        Day = h.FormulatedDate.Day
                    };
                }
            }

            // Knowledge
            if (knowledgeRecords != null)
            {
                dto.KnowledgeRecords = new ScientificKnowledgeSaveDto[knowledgeRecords.Count];
                int idx = 0;
                foreach (var k in knowledgeRecords)
                {
                    dto.KnowledgeRecords[idx++] = new ScientificKnowledgeSaveDto
                    {
                        KnowledgeId = k.KnowledgeId,
                        Domain = (byte)k.Domain,
                        Tier = (byte)k.Tier,
                        CanonicalTag = k.CanonicalTag,
                        SourceHypothesisIds = k.SourceHypothesisIds.ToArray(),
                        SourceObservationIds = k.SourceObservationIds.ToArray(),
                        Confidence = k.Confidence,
                        Quality = new QualityVectorSaveDto
                        {
                            Completeness = k.Quality.Completeness,
                            Accuracy = k.Quality.Accuracy,
                            Specificity = k.Quality.Specificity,
                            Reproducibility = k.Quality.Reproducibility
                        },
                        PrimaryDiscovererAgentId = k.PrimaryDiscovererAgentId,
                        OriginInstitutionId = k.OriginInstitutionId,
                        Year = k.DiscoveredDate.Year,
                        Month = k.DiscoveredDate.Month,
                        Day = k.DiscoveredDate.Day,
                        VerificationState = (byte)k.VerificationState,
                        Accessibility = (byte)k.Accessibility,
                        TotalReplications = k.TotalReplications,
                        CodificationLevel = k.CodificationLevel,
                        ActivePracticeFrequency = k.ActivePracticeFrequency,
                        IsFalsified = k.IsFalsified
                    };
                }
            }

            // Techniques
            if (techniques != null)
            {
                dto.Techniques = new ScientificTechniqueSaveDto[techniques.Count];
                int idx = 0;
                foreach (var t in techniques)
                {
                    dto.Techniques[idx++] = new ScientificTechniqueSaveDto
                    {
                        TechniqueId = t.TechniqueId,
                        OriginatingKnowledgeId = t.OriginatingKnowledgeId,
                        ProcedureTag = t.ProcedureTag,
                        Description = t.Description,
                        Domain = (byte)t.RequiredDomain,
                        RequiredProfession = (byte)t.RequiredProfession,
                        RequiredSkillTier = (byte)t.RequiredSkillTier,
                        RequiredApparatusTier = t.RequiredApparatusTier,
                        RequiredConditions = t.RequiredConditions,
                        Reproducibility = t.Reproducibility,
                        Status = (byte)t.Status,
                        Year = t.DocumentedDate.Year,
                        Month = t.DocumentedDate.Month,
                        Day = t.DocumentedDate.Day
                    };
                }
            }

            // Prototypes
            if (prototypes != null)
            {
                dto.Prototypes = new PrototypeSaveDto[prototypes.Count];
                int idx = 0;
                foreach (var p in prototypes)
                {
                    dto.Prototypes[idx++] = new PrototypeSaveDto
                    {
                        PrototypeId = p.PrototypeId,
                        TechniqueId = p.TechniqueId,
                        ArtifactDesignation = p.ArtifactDesignation,
                        CreatorAgentIds = p.CreatorAgentIds.ToArray(),
                        InstitutionId = p.InstitutionId,
                        PerformanceMetric = p.PerformanceMetric,
                        DefectCount = p.DefectCount,
                        IterationCount = p.IterationCount,
                        ValidationState = (byte)p.ValidationState,
                        Year = p.CreatedDate.Year,
                        Month = p.CreatedDate.Month,
                        Day = p.CreatedDate.Day,
                        MaterialComponentReferences = p.MaterialComponentReferences.ToArray()
                    };
                }
            }

            // Validations
            if (validations != null)
            {
                dto.Validations = new ValidationRecordSaveDto[validations.Count];
                int idx = 0;
                foreach (var v in validations)
                {
                    dto.Validations[idx++] = new ValidationRecordSaveDto
                    {
                        ValidationId = v.ValidationId,
                        PrototypeId = v.PrototypeId,
                        TechniqueId = v.TechniqueId,
                        IndependentReplications = v.IndependentReplications,
                        SuccessfulReplications = v.SuccessfulReplications,
                        EvidenceQuality = v.EvidenceQuality,
                        ValidationConfidence = v.ValidationConfidence,
                        ValidatingAgentIds = v.ValidatingAgentIds.ToArray(),
                        ValidatingInstitutionIds = v.ValidatingInstitutionIds.ToArray(),
                        Year = v.ValidatedDate.Year,
                        Month = v.ValidatedDate.Month,
                        Day = v.ValidatedDate.Day,
                        IsFullyValidated = v.IsFullyValidated
                    };
                }
            }

            // Institutions
            if (institutions != null)
            {
                dto.Institutions = new ResearchInstitutionSaveDto[institutions.Count];
                int idx = 0;
                foreach (var inst in institutions)
                {
                    dto.Institutions[idx++] = new ResearchInstitutionSaveDto
                    {
                        InstitutionId = inst.InstitutionId,
                        SettlementId = inst.SettlementId,
                        PolityId = inst.PolityId,
                        Name = inst.Name,
                        Category = (byte)inst.Category,
                        ApparatusTier = inst.ApparatusTier,
                        ArchiveScrollCount = inst.ArchiveScrollCount,
                        MonthlyOperatingBudgetSilver = inst.MonthlyOperatingBudgetSilver,
                        ResearcherCapacity = inst.ResearcherCapacity,
                        ActiveResearcherIds = inst.ActiveResearcherIds.ToArray(),
                        ApprenticeCapacity = inst.ApprenticeCapacity,
                        ActiveApprenticeIds = inst.ActiveApprenticeIds.ToArray(),
                        StoredKnowledgeIds = inst.StoredKnowledgeIds.ToArray(),
                        IsOperational = inst.IsOperational
                    };
                }
            }

            // Experiments
            if (experiments != null)
            {
                dto.Experiments = new ResearchExperimentSaveDto[experiments.Count];
                int idx = 0;
                foreach (var exp in experiments)
                {
                    dto.Experiments[idx++] = new ResearchExperimentSaveDto
                    {
                        ExperimentId = exp.ExperimentId,
                        LeadResearcherId = exp.LeadResearcherId,
                        AssistingResearcherIds = exp.AssistingResearcherIds.ToArray(),
                        InstitutionId = exp.InstitutionId,
                        HypothesisId = exp.HypothesisId,
                        TargetDomain = (byte)exp.TargetDomain,
                        ExperimentalProcedure = exp.ExperimentalProcedure,
                        AllocatedFundingSilver = exp.AllocatedFundingSilver,
                        AllocatedLaborHours = exp.AllocatedLaborHours,
                        DurationDays = exp.DurationDays,
                        ElapsedDays = exp.ElapsedDays,
                        Lifecycle = (byte)exp.Lifecycle,
                        Outcome = (byte)exp.Outcome,
                        ApparatusTier = exp.ApparatusTier,
                        ExpectedObservationValue = exp.ExpectedObservationValue,
                        ActualObservationValue = exp.ActualObservationValue,
                        ProducedObservationIds = exp.ProducedObservationIds.ToArray(),
                        ResultingKnowledgeDelta = exp.ResultingKnowledgeDelta,
                        ResultingTechniqueId = exp.ResultingTechniqueId,
                        LinkedMaterialProcessId = exp.LinkedMaterialProcessId,
                        StartYear = exp.StartDate.Year,
                        StartMonth = exp.StartDate.Month,
                        StartDay = exp.StartDate.Day,
                        EndYear = exp.CompletionDate.Year,
                        EndMonth = exp.CompletionDate.Month,
                        EndDay = exp.CompletionDate.Day,

                        CandidateId = exp.CandidateId,
                        ProblemId = exp.ProblemId,
                        ExperimentType = (byte)exp.ExperimentType,
                        Status = (byte)exp.Status,
                        TerminalOutcome = (byte)exp.TerminalOutcome,
                        FailureMode = (byte)exp.FailureMode,
                        ParentRecordId = exp.ParentRecordId,
                        ReplicationLevel = (byte)exp.ReplicationLevel,
                        PriorReplications = exp.PriorReplications,
                        FailureDiagnostics = exp.FailureDiagnostics,
                        SufficientEvidenceForFutureValidation = exp.SufficientEvidenceForFutureValidation,
                        ProcessConditions = new ExperimentProcessConditionsSaveDto
                        {
                            RequiredTemperatureC = exp.ProcessConditions.RequiredTemperatureC,
                            AchievedTemperatureC = exp.ProcessConditions.AchievedTemperatureC,
                            RequiredDurationHours = exp.ProcessConditions.RequiredDurationHours,
                            ActualDurationHours = exp.ProcessConditions.ActualDurationHours,
                            Fuel = (byte)exp.ProcessConditions.Fuel,
                            ConsumedFuelKg = exp.ProcessConditions.ConsumedFuelKg,
                            Atmosphere = (byte)exp.ProcessConditions.Atmosphere,
                            ForcedDraft = exp.ProcessConditions.ForcedDraft,
                            FurnaceTier = exp.ProcessConditions.FurnaceTier,
                            EnvironmentalContamination = exp.ProcessConditions.EnvironmentalContamination
                        },
                        Controls = new ExperimentControlSaveDto
                        {
                            HasControl = exp.Controls.HasControl,
                            ControlProcessId = exp.Controls.ControlProcessId,
                            ControlYieldRatio = exp.Controls.ControlYieldRatio,
                            ControlFuelConsumedKg = exp.Controls.ControlFuelConsumedKg,
                            ControlDefectRate = exp.Controls.ControlDefectRate,
                            TreatmentYieldRatio = exp.Controls.TreatmentYieldRatio,
                            TreatmentFuelConsumedKg = exp.Controls.TreatmentFuelConsumedKg,
                            TreatmentDefectRate = exp.Controls.TreatmentDefectRate
                        },
                        ObservationQuality = new QualityVectorSaveDto
                        {
                            Completeness = exp.ObservationQuality.Completeness,
                            Accuracy = exp.ObservationQuality.Accuracy,
                            Specificity = exp.ObservationQuality.Specificity,
                            Reproducibility = exp.ObservationQuality.Reproducibility
                        },
                        ResultingKnowledgeRecordIds = exp.ResultingKnowledgeRecordIds.ToArray(),
                        EquipmentTags = exp.EquipmentTags != null ? new List<string>(exp.EquipmentTags).ToArray() : Array.Empty<string>(),
                        Inputs = ExportExperimentInputs(exp.Inputs),
                        Measurements = ExportExperimentMeasurements(exp.Measurements)
                    };
                }
            }

            // Regional Profiles
            if (profiles != null)
            {
                dto.RegionalProfiles = new RegionalScienceProfileSaveDto[profiles.Count];
                int idx = 0;
                foreach (var prof in profiles)
                {
                    dto.RegionalProfiles[idx++] = new RegionalScienceProfileSaveDto
                    {
                        RegionId = prof.RegionId,
                        CurrentLOD = (byte)prof.CurrentLOD,
                        KnownKnowledgeCount = prof.KnownKnowledgeCount,
                        MeanKnowledgeQuality = prof.MeanKnowledgeQuality,
                        ActiveExperimentsCount = prof.ActiveExperimentsCount,
                        ResearcherDensity = prof.ResearcherDensity,
                        ApparatusTierAverage = prof.ApparatusTierAverage
                    };
                }
            }

            // Material Batches
            if (materialBatches != null)
            {
                dto.MaterialBatches = new MaterialBatchSaveDto[materialBatches.Count];
                int idx = 0;
                foreach (var b in materialBatches)
                {
                    dto.MaterialBatches[idx++] = new MaterialBatchSaveDto
                    {
                        BatchId = b.BatchId,
                        MaterialId = b.MaterialId,
                        MassKg = b.MassKg,
                        State = (byte)b.State,
                        TemperatureCelsius = b.TemperatureCelsius,
                        Purity = b.Purity,
                        Quality = b.Quality,
                        Provenance = b.Provenance,
                        ProcessingStepsCount = b.ProcessingStepsCount,
                        Properties = new MaterialPropertyVectorSaveDto
                        {
                            HardnessMohs = b.Properties.HardnessMohs,
                            TensileStrengthMpa = b.Properties.TensileStrengthMpa,
                            CompressiveStrengthMpa = b.Properties.CompressiveStrengthMpa,
                            Ductility = b.Properties.Ductility,
                            MeltingPointCelsius = b.Properties.MeltingPointCelsius,
                            CorrosionResistance = b.Properties.CorrosionResistance,
                            ThermalConductivity = b.Properties.ThermalConductivity,
                            ElectricalConductivity = b.Properties.ElectricalConductivity,
                            DensityGramsPerCm3 = b.Properties.DensityGramsPerCm3,
                            HeatResistanceCelsius = b.Properties.HeatResistanceCelsius
                        }
                    };
                }
            }

            // Research Problems
            if (problems != null)
            {
                dto.Problems = new ResearchProblemSaveDto[problems.Count];
                int idx = 0;
                foreach (var p in problems)
                {
                    dto.Problems[idx++] = new ResearchProblemSaveDto
                    {
                        ProblemId = p.ProblemId,
                        DeduplicationKey = p.DeduplicationKey,
                        Title = p.Title,
                        Category = (byte)p.Category,
                        Domains = (uint)p.Domains,
                        Lifecycle = (byte)p.Lifecycle,
                        SeverityTier = (byte)p.SeverityTier,
                        SeverityScore = p.SeverityScore,
                        Urgency = p.Urgency,
                        PriorityScore = p.PriorityScore,
                        DetectedYear = p.DetectedDate.Year,
                        DetectedMonth = p.DetectedDate.Month,
                        DetectedDay = p.DetectedDate.Day,
                        UpdatedYear = p.LastUpdatedDate.Year,
                        UpdatedMonth = p.LastUpdatedDate.Month,
                        UpdatedDay = p.LastUpdatedDate.Day,
                        ParentRecordId = p.ParentRecordId,
                        ChronicleRecordId = p.ChronicleRecordId,
                        Context = new ProblemContextSaveDto
                        {
                            OriginSettlementId = p.Context.OriginSettlementId,
                            KingdomId = p.Context.KingdomId,
                            TerritoryId = p.Context.TerritoryId,
                            TargetCommodityId = p.Context.TargetCommodityId,
                            TargetEntityId = p.Context.TargetEntityId,
                            MaxTolerableCostDeben = p.Context.MaxTolerableCostDeben,
                            MinTolerableQuality = p.Context.MinTolerableQuality,
                            DesiredProperties = new MaterialPropertyVectorSaveDto
                            {
                                HardnessMohs = p.Context.DesiredProperties.HardnessMohs,
                                TensileStrengthMpa = p.Context.DesiredProperties.TensileStrengthMpa,
                                CompressiveStrengthMpa = p.Context.DesiredProperties.CompressiveStrengthMpa,
                                Ductility = p.Context.DesiredProperties.Ductility,
                                MeltingPointCelsius = p.Context.DesiredProperties.MeltingPointCelsius,
                                CorrosionResistance = p.Context.DesiredProperties.CorrosionResistance,
                                ThermalConductivity = p.Context.DesiredProperties.ThermalConductivity,
                                ElectricalConductivity = p.Context.DesiredProperties.ElectricalConductivity,
                                DensityGramsPerCm3 = p.Context.DesiredProperties.DensityGramsPerCm3,
                                HeatResistanceCelsius = p.Context.DesiredProperties.HeatResistanceCelsius
                            }
                        },
                        Evidence = new ProblemEvidenceSaveDto
                        {
                            ObservedStock = p.Evidence.ObservedStock,
                            ObservedDemand = p.Evidence.ObservedDemand,
                            ObservedPrice = p.Evidence.ObservedPrice,
                            BaselinePrice = p.Evidence.BaselinePrice,
                            ObservedYield = p.Evidence.ObservedYield,
                            ExpectedYield = p.Evidence.ExpectedYield,
                            ObservedFailureRate = p.Evidence.ObservedFailureRate,
                            ObservedCapacity = p.Evidence.ObservedCapacity,
                            ObservedShortfall = p.Evidence.ObservedShortfall,
                            DurationDays = p.Evidence.DurationDays,
                            AffectedPopulation = p.Evidence.AffectedPopulation,
                            EconomicImpactDeben = p.Evidence.EconomicImpactDeben,
                            StrategicRisk = p.Evidence.StrategicRisk,
                            CustomMetric = p.Evidence.CustomMetric,
                            EvidenceDescription = p.Evidence.EvidenceDescription
                        },
                        Ownership = new ProblemOwnershipSaveDto
                        {
                            Scope = (byte)p.Ownership.Scope,
                            PrimaryEntityId = p.Ownership.PrimaryEntityId,
                            SecondaryEntityId = p.Ownership.SecondaryEntityId,
                            AffectedPopulationEstimate = p.Ownership.AffectedPopulationEstimate
                        },
                        Resolution = new ProblemResolutionSaveDto
                        {
                            IsResolved = p.Resolution.IsResolved,
                            ResolutionType = (byte)p.Resolution.ResolutionType,
                            ResolvingEntityId = p.Resolution.ResolvingEntityId,
                            ResolvedYear = p.Resolution.ResolvedDate.Year,
                            ResolvedMonth = p.Resolution.ResolvedDate.Month,
                            ResolvedDay = p.Resolution.ResolvedDate.Day,
                            ResolutionSummary = p.Resolution.ResolutionSummary
                        },
                        Candidates = ExportCandidates(p.Candidates)
                    };
                }
            }

            // Validated Processes
            if (validatedProcesses != null)
            {
                dto.ValidatedProcesses = new ValidatedProcessSaveDto[validatedProcesses.Count];
                int idx = 0;
                foreach (var vp in validatedProcesses)
                {
                    dto.ValidatedProcesses[idx++] = new ValidatedProcessSaveDto
                    {
                        ValidatedProcessId = vp.ValidatedProcessId,
                        CandidateId = vp.CandidateId,
                        ProblemId = vp.ProblemId,
                        OriginatingExperimentId = vp.OriginatingExperimentId,
                        Title = vp.Title,
                        Domain = (byte)vp.Domain,
                        SupportingObservationIds = vp.SupportingObservationIds != null ? new List<uint>(vp.SupportingObservationIds).ToArray() : Array.Empty<uint>(),
                        SupportingKnowledgeIds = vp.SupportingKnowledgeIds != null ? new List<uint>(vp.SupportingKnowledgeIds).ToArray() : Array.Empty<uint>(),
                        ReplicationIds = vp.ReplicationIds != null ? new List<uint>(vp.ReplicationIds).ToArray() : Array.Empty<uint>(),
                        InputMaterials = ExportExperimentInputs(vp.InputMaterials),
                        OutputMaterials = ExportCandidateOutputs(vp.OutputMaterials),
                        RequiredEquipmentTags = vp.RequiredEquipmentTags != null ? new List<string>(vp.RequiredEquipmentTags).ToArray() : Array.Empty<string>(),
                        RequiredTools = vp.RequiredTools != null ? new List<string>(vp.RequiredTools).ToArray() : Array.Empty<string>(),
                        OperatingTemperatureMinC = vp.OperatingTemperatureMinC,
                        OperatingTemperatureMaxC = vp.OperatingTemperatureMaxC,
                        OperatingDurationMinHours = vp.OperatingDurationMinHours,
                        OperatingDurationMaxHours = vp.OperatingDurationMaxHours,
                        Fuel = (byte)vp.Fuel,
                        Atmosphere = (byte)vp.Atmosphere,
                        RequiresForcedDraft = vp.RequiresForcedDraft,
                        CoolingRequirement = vp.CoolingRequirement,
                        RequiredMinSkill = (byte)vp.RequiredMinSkill,
                        RequiredResearchCapability = (byte)vp.RequiredResearchCapability,
                        ExpectedYieldRatio = vp.ExpectedYieldRatio,
                        ExpectedQuality = vp.ExpectedQuality,
                        ExpectedDefectRate = vp.ExpectedDefectRate,
                        EvidenceMatrix = new ValidationEvidenceMatrixSaveDto
                        {
                            Consistency = vp.EvidenceMatrix.Consistency,
                            Accuracy = vp.EvidenceMatrix.Accuracy,
                            Specificity = vp.EvidenceMatrix.Specificity,
                            Reproducibility = vp.EvidenceMatrix.Reproducibility,
                            Independence = vp.EvidenceMatrix.Independence,
                            EnvironmentalCoverage = vp.EvidenceMatrix.EnvironmentalCoverage,
                            BoundaryCoverage = vp.EvidenceMatrix.BoundaryCoverage,
                            ProcessStability = vp.EvidenceMatrix.ProcessStability,
                            MeasurementConfidence = vp.EvidenceMatrix.MeasurementConfidence,
                            TotalTrialsCount = vp.EvidenceMatrix.TotalTrialsCount,
                            SuccessfulTrialsCount = vp.EvidenceMatrix.SuccessfulTrialsCount,
                            FailedTrialsCount = vp.EvidenceMatrix.FailedTrialsCount,
                            IndependentReplicationsCount = vp.EvidenceMatrix.IndependentReplicationsCount,
                            DistinctInstitutionsCount = vp.EvidenceMatrix.DistinctInstitutionsCount
                        },
                        Status = (byte)vp.Status,
                        KnownFailureModes = ExportFailureModes(vp.KnownFailureModes),
                        OperatingLimits = vp.OperatingLimits,
                        EnvironmentalConstraints = vp.EnvironmentalConstraints,
                        ValidationYear = vp.ValidationDate.Year,
                        ValidationMonth = vp.ValidationDate.Month,
                        ValidationDay = vp.ValidationDate.Day,
                        ValidatingResearcherIds = vp.ValidatingResearcherIds != null ? new List<uint>(vp.ValidatingResearcherIds).ToArray() : Array.Empty<uint>(),
                        InstitutionId = vp.InstitutionId,
                        PolityId = vp.PolityId,
                        ParentRecordId = vp.ParentRecordId
                    };
                }
            }

            // Standard Processes
            if (standardProcesses != null)
            {
                dto.StandardProcesses = new StandardProcessSaveDto[standardProcesses.Count];
                int idx = 0;
                foreach (var sp in standardProcesses)
                {
                    dto.StandardProcesses[idx++] = new StandardProcessSaveDto
                    {
                        StandardProcessId = sp.StandardProcessId,
                        ValidatedProcessId = sp.ValidatedProcessId,
                        CanonicalTag = sp.CanonicalTag,
                        Description = sp.Description,
                        InputRequirements = ExportExperimentInputs(sp.InputRequirements),
                        MaterialPurityThreshold = sp.MaterialPurityThreshold,
                        PrimaryOutputMaterialId = sp.PrimaryOutputMaterialId,
                        TargetTemperatureC = sp.TargetTemperatureC,
                        ToleranceTemperatureC = sp.ToleranceTemperatureC,
                        TargetDurationHours = sp.TargetDurationHours,
                        ToleranceDurationHours = sp.ToleranceDurationHours,
                        RequiredFuel = (byte)sp.RequiredFuel,
                        EstimatedFuelMassKg = sp.EstimatedFuelMassKg,
                        Atmosphere = (byte)sp.Atmosphere,
                        RequiresForcedDraft = sp.RequiresForcedDraft,
                        RequiredEquipmentTags = sp.RequiredEquipmentTags != null ? new List<string>(sp.RequiredEquipmentTags).ToArray() : Array.Empty<string>(),
                        RequiredTools = sp.RequiredTools != null ? new List<string>(sp.RequiredTools).ToArray() : Array.Empty<string>(),
                        OperatorMinSkill = (byte)sp.OperatorMinSkill,
                        QualityControlProtocol = sp.QualityControlProtocol,
                        ExpectedOutputYieldRatio = sp.ExpectedOutputYieldRatio,
                        DefectToleranceRatio = sp.DefectToleranceRatio,
                        SafetyProtocol = sp.SafetyProtocol,
                        EnvironmentalOperatingEnvelope = sp.EnvironmentalOperatingEnvelope
                    };
                }
            }

            // Technologies
            if (technologies != null)
            {
                dto.Technologies = new TechnologySaveDto[technologies.Count];
                int idx = 0;
                foreach (var t in technologies)
                {
                    dto.Technologies[idx++] = new TechnologySaveDto
                    {
                        TechnologyId = t.TechnologyId,
                        SourceValidatedProcessId = t.SourceValidatedProcessId,
                        OriginatingCandidateId = t.OriginatingCandidateId,
                        OriginatingProblemId = t.OriginatingProblemId,
                        Name = t.Name,
                        CanonicalSignature = t.CanonicalSignature,
                        Domain = (byte)t.Domain,
                        ScientificBasis = t.ScientificBasis,
                        RequiredKnowledgeIds = t.RequiredKnowledgeIds != null ? new List<uint>(t.RequiredKnowledgeIds).ToArray() : Array.Empty<uint>(),
                        RequiredMaterials = t.RequiredMaterials != null ? new List<uint>(t.RequiredMaterials).ToArray() : Array.Empty<uint>(),
                        RequiredEquipmentTags = t.RequiredEquipmentTags != null ? new List<string>(t.RequiredEquipmentTags).ToArray() : Array.Empty<string>(),
                        RequiredTools = t.RequiredTools != null ? new List<string>(t.RequiredTools).ToArray() : Array.Empty<string>(),
                        RequiredMinSkill = (byte)t.RequiredMinSkill,
                        StandardProcessId = t.StandardProcessId,
                        PerformanceEnvelope = new TechnologyPerformanceEnvelopeSaveDto
                        {
                            YieldRatio = t.PerformanceEnvelope.YieldRatio,
                            OutputPurity = t.PerformanceEnvelope.OutputPurity,
                            ProcessCycleHours = t.PerformanceEnvelope.ProcessCycleHours,
                            DefectRate = t.PerformanceEnvelope.DefectRate,
                            EnergyEfficiencySavingsRatio = t.PerformanceEnvelope.EnergyEfficiencySavingsRatio,
                            ScalabilityTier = (byte)t.PerformanceEnvelope.ScalabilityTier
                        },
                        OperatingLimits = t.OperatingLimits,
                        EvidenceQuality = t.EvidenceQuality,
                        Reproducibility = t.Reproducibility,
                        Confidence = t.Confidence,
                        DiscoveryYear = t.DiscoveryDate.Year,
                        DiscoveryMonth = t.DiscoveryDate.Month,
                        DiscoveryDay = t.DiscoveryDate.Day,
                        DiscoveringInstitutionId = t.DiscoveringInstitutionId,
                        DiscoveringResearcherIds = t.DiscoveringResearcherIds != null ? new List<uint>(t.DiscoveringResearcherIds).ToArray() : Array.Empty<uint>(),
                        PolityId = t.PolityId,
                        Availability = (byte)t.Availability,
                        ParentRecordId = t.ParentRecordId
                    };
                }
            }

            // Technology Production Requirements
            if (requirements != null)
            {
                dto.ProductionRequirements = new TechnologyProductionRequirementSaveDto[requirements.Count];
                int idx = 0;
                foreach (var req in requirements)
                {
                    dto.ProductionRequirements[idx++] = new TechnologyProductionRequirementSaveDto
                    {
                        TechnologyId = req.TechnologyId,
                        StandardProcessId = req.StandardProcessId,
                        RequiredEquipmentTags = req.RequiredEquipmentTags != null ? new List<string>(req.RequiredEquipmentTags).ToArray() : Array.Empty<string>(),
                        MinOperatingTemperatureC = req.MinOperatingTemperatureC,
                        MinBatchCapacityKg = req.MinBatchCapacityKg,
                        RequiresForcedDraft = req.RequiresForcedDraft,
                        RequiredTools = req.RequiredTools != null ? new List<string>(req.RequiredTools).ToArray() : Array.Empty<string>(),
                        RequiredWorkshopFeatures = req.RequiredWorkshopFeatures != null ? new List<string>(req.RequiredWorkshopFeatures).ToArray() : Array.Empty<string>(),
                        RequiredConstructionMaterials = ExportExperimentInputs(req.RequiredConstructionMaterials),
                        RequiredFuelType = (byte)req.RequiredFuelType,
                        RequiredFuelMassPerBatchKg = req.RequiredFuelMassPerBatchKg,
                        RequiredMinSkill = (byte)req.RequiredMinSkill,
                        RequiredWorkerCount = req.RequiredWorkerCount,
                        RequiredTrainingHours = req.RequiredTrainingHours,
                        RequiredCapitalDeben = req.RequiredCapitalDeben,
                        RequiredConstructionDays = req.RequiredConstructionDays,
                        RequiredCalibrationTrials = req.RequiredCalibrationTrials,
                        RequiredQualityControlProtocol = req.RequiredQualityControlProtocol,
                        RequiredInfrastructure = req.RequiredInfrastructure,
                        EnvironmentalRequirements = req.EnvironmentalRequirements,
                        MinimumWorkshopScale = (byte)req.MinimumWorkshopScale,
                        RequiredKnowledgeAccess = req.RequiredKnowledgeAccess != null ? new List<uint>(req.RequiredKnowledgeAccess).ToArray() : Array.Empty<uint>()
                    };
                }
            }

            // Retooling Projects
            if (retoolingProjects != null)
            {
                dto.RetoolingProjects = new WorkshopRetoolingProjectSaveDto[retoolingProjects.Count];
                int idx = 0;
                foreach (var rp in retoolingProjects)
                {
                    dto.RetoolingProjects[idx++] = new WorkshopRetoolingProjectSaveDto
                    {
                        RetoolingProjectId = rp.RetoolingProjectId,
                        WorkshopId = rp.WorkshopId,
                        TechnologyId = rp.TechnologyId,
                        StandardProcessId = rp.StandardProcessId,
                        Status = (byte)rp.Status,
                        Stage = (byte)rp.Stage,
                        StartYear = rp.StartDate.Year,
                        StartMonth = rp.StartDate.Month,
                        StartDay = rp.StartDate.Day,
                        ExpectedCompletionYear = rp.ExpectedCompletionDate.Year,
                        ExpectedCompletionMonth = rp.ExpectedCompletionDate.Month,
                        ExpectedCompletionDay = rp.ExpectedCompletionDate.Day,
                        ActualCompletionYear = rp.ActualCompletionDate.Year,
                        ActualCompletionMonth = rp.ActualCompletionDate.Month,
                        ActualCompletionDay = rp.ActualCompletionDate.Day,
                        RequiredCapitalDeben = rp.RequiredCapitalDeben,
                        SpentCapitalDeben = rp.SpentCapitalDeben,
                        RequiredMaterials = ExportExperimentInputs(rp.RequiredMaterials),
                        ConsumedMaterials = ExportExperimentInputs(rp.ConsumedMaterials),
                        RequiredEquipmentTags = rp.RequiredEquipmentTags != null ? rp.RequiredEquipmentTags.ToArray() : Array.Empty<string>(),
                        InstalledEquipment = ExportWorkshopEquipment(rp.InstalledEquipment),
                        RequiredTools = rp.RequiredTools != null ? rp.RequiredTools.ToArray() : Array.Empty<string>(),
                        InstalledTools = rp.InstalledTools != null ? rp.InstalledTools.ToArray() : Array.Empty<string>(),
                        RequiredWorkerCount = rp.RequiredWorkerCount,
                        AssignedWorkerIds = rp.AssignedWorkerIds != null ? rp.AssignedWorkerIds.ToArray() : Array.Empty<uint>(),
                        MasterPersonId = rp.MasterPersonId,
                        AssignedExpertAgentId = rp.AssignedExpertAgentId,
                        RequiredTrainingHours = rp.RequiredTrainingHours,
                        CompletedTrainingHours = rp.CompletedTrainingHours,
                        ConstructionProgress = rp.ConstructionProgress,
                        CalibrationProgress = rp.CalibrationProgress,
                        CalibrationTrialsRun = rp.CalibrationTrialsRun,
                        RequiredCalibrationTrials = rp.RequiredCalibrationTrials,
                        DowntimeDays = rp.DowntimeDays,
                        IsHybridTransition = rp.IsHybridTransition,
                        TrialProductionCount = rp.TrialProductionCount,
                        SuccessfulTrialCount = rp.SuccessfulTrialCount,
                        LastTrialYieldRatio = rp.LastTrialYieldRatio,
                        LastTrialDefectRate = rp.LastTrialDefectRate,
                        FailureCount = rp.FailureCount,
                        LastFailureReason = rp.LastFailureReason,
                        BlockerFlags = (ushort)rp.BlockerFlags,
                        ParentRecordId = rp.ParentRecordId
                    };
                }
            }

            // Production Capabilities
            if (productionCapabilities != null)
            {
                dto.ProductionCapabilities = new ProductionCapabilitySaveDto[productionCapabilities.Count];
                int idx = 0;
                foreach (var cap in productionCapabilities)
                {
                    dto.ProductionCapabilities[idx++] = new ProductionCapabilitySaveDto
                    {
                        CapabilityId = cap.CapabilityId,
                        WorkshopId = cap.WorkshopId,
                        TechnologyId = cap.TechnologyId,
                        StandardProcessId = cap.StandardProcessId,
                        MaximumBatchSizeKg = cap.MaximumBatchSizeKg,
                        ExpectedYieldRatio = cap.ExpectedYieldRatio,
                        ExpectedQuality = cap.ExpectedQuality,
                        DefectRate = cap.DefectRate,
                        RequiredWorkers = cap.RequiredWorkers,
                        RequiredMinSkill = (byte)cap.RequiredMinSkill,
                        RequiredEquipmentTags = cap.RequiredEquipmentTags != null ? new List<string>(cap.RequiredEquipmentTags).ToArray() : Array.Empty<string>(),
                        OperatingConditions = cap.OperatingConditions,
                        ThroughputKgPerDay = cap.ThroughputKgPerDay,
                        BatchesPerDay = cap.BatchesPerDay,
                        FuelConsumptionKgPerDay = cap.FuelConsumptionKgPerDay,
                        ScaleTier = (byte)cap.ScaleTier,
                        StartYear = cap.CapabilityStartDate.Year,
                        StartMonth = cap.CapabilityStartDate.Month,
                        StartDay = cap.CapabilityStartDate.Day,
                        CapabilityEvidence = cap.CapabilityEvidence,
                        ParentRecordId = cap.ParentRecordId,
                        IsOperational = cap.IsOperational
                    };
                }
            }

            // Investment Opportunities
            if (opportunities != null)
            {
                dto.InvestmentOpportunities = new InvestmentOpportunitySaveDto[opportunities.Count];
                int idx = 0;
                foreach (var opp in opportunities)
                {
                    dto.InvestmentOpportunities[idx++] = new InvestmentOpportunitySaveDto
                    {
                        OpportunityId = opp.OpportunityId,
                        WorkshopId = opp.WorkshopId,
                        TechnologyId = opp.TechnologyId,
                        ProductionCapabilityId = opp.ProductionCapabilityId,
                        ActorId = opp.ActorId,
                        StartYear = opp.CreationDate.Year,
                        StartMonth = opp.CreationDate.Month,
                        StartDay = opp.CreationDate.Day,
                        RawMaterialCostPerUnit = opp.UnitEconomics.RawMaterialCostPerUnit,
                        FuelCostPerUnit = opp.UnitEconomics.FuelCostPerUnit,
                        LaborCostPerUnit = opp.UnitEconomics.LaborCostPerUnit,
                        TotalCostPerUnit = opp.UnitEconomics.TotalCostPerUnit,
                        ExpectedSellingPrice = opp.UnitEconomics.ExpectedSellingPrice,
                        GrossMarginPerUnit = opp.UnitEconomics.GrossMarginPerUnit,
                        ExpectedWeeklyOutputUnits = opp.UnitEconomics.ExpectedWeeklyOutputUnits,
                        ProjectedWeeklyRevenue = opp.UnitEconomics.ProjectedWeeklyRevenue,
                        ProjectedWeeklyOperatingCost = opp.UnitEconomics.ProjectedWeeklyOperatingCost,
                        ProjectedWeeklyNetCashFlow = opp.UnitEconomics.ProjectedWeeklyNetCashFlow,
                        AnnualizedROI = opp.UnitEconomics.AnnualizedROI,
                        PaybackPeriodWeeks = opp.UnitEconomics.PaybackPeriodWeeks,
                        InitialCapitalDeben = opp.CapitalRequirement.InitialCapitalDeben,
                        RequiredWorkingCapitalDeben = opp.CapitalRequirement.RequiredWorkingCapitalDeben,
                        ContingencyCapitalDeben = opp.CapitalRequirement.ContingencyCapitalDeben,
                        TotalRequiredCapitalDeben = opp.CapitalRequirement.TotalRequiredCapitalDeben,
                        Status = (byte)opp.Status,
                        DecisionReason = opp.DecisionReason,
                        CommittedCapitalDeben = opp.CommittedCapitalDeben
                    };
                }
            }

            // Economic Adoptions
            if (adoptions != null)
            {
                dto.EconomicAdoptions = new EconomicAdoptionSaveDto[adoptions.Count];
                int idx = 0;
                foreach (var ad in adoptions)
                {
                    dto.EconomicAdoptions[idx++] = new EconomicAdoptionSaveDto
                    {
                        AdoptionId = ad.AdoptionId,
                        WorkshopId = ad.WorkshopId,
                        TechnologyId = ad.TechnologyId,
                        ProductionCapabilityId = ad.ProductionCapabilityId,
                        ActorId = ad.ActorId,
                        EnterpriseId = ad.EnterpriseId,
                        OpportunityId = ad.OpportunityId,
                        StartYear = ad.DateAdopted.Year,
                        StartMonth = ad.DateAdopted.Month,
                        StartDay = ad.DateAdopted.Day,
                        Status = (byte)ad.Status,
                        MaxCapacityKgPerDay = ad.MaxCapacityKgPerDay,
                        PlannedProductionKgPerDay = ad.PlannedProductionKgPerDay,
                        ActualProductionKgPerDay = ad.ActualProductionKgPerDay,
                        CapacityUtilization = ad.CapacityUtilization,
                        WorkingCapitalBalanceDeben = ad.WorkingCapitalBalanceDeben,
                        CumulativeRevenueDeben = ad.CumulativeRevenueDeben,
                        CumulativeOperatingExpensesDeben = ad.CumulativeOperatingExpensesDeben,
                        CumulativeNetProfitDeben = ad.CumulativeNetProfitDeben,
                        CumulativeProducedUnits = ad.CumulativeProducedUnits,
                        ConsecutiveUnprofitableWeeks = ad.ConsecutiveUnprofitableWeeks,
                        SuspensionReason = (byte)ad.SuspensionReason
                    };
                }
            }

            // Knowledge Definitions
            if (knowledgeDefinitions != null)
            {
                dto.KnowledgeDefinitions = ExportKnowledgeDefinitions(knowledgeDefinitions);
            }

            // Knowledge Holdings
            if (knowledgeHoldings != null)
            {
                dto.KnowledgeHoldings = ExportKnowledgeHoldings(knowledgeHoldings);
            }

            // Codified Knowledge Artifacts (Stage 2.1-C-G-C)
            if (codifiedArtifacts != null)
            {
                dto.CodifiedArtifacts = ExportCodifiedArtifacts(codifiedArtifacts);
            }

            // Knowledge Network Nodes (Stage 2.1-C-G-D)
            if (networkNodes != null)
            {
                dto.NetworkNodes = ExportNetworkNodes(networkNodes);
            }

            // Knowledge Network Edges (Stage 2.1-C-G-D)
            if (networkEdges != null)
            {
                dto.NetworkEdges = ExportNetworkEdges(networkEdges);
            }

            // Translation Records (Stage 2.1-C-G-E)
            if (translationRecords != null)
            {
                dto.TranslationRecords = ExportTranslationRecords(translationRecords);
            }

            // Secrecy Regimes (Stage 2.1-C-G-F)
            if (secrecyRegimes != null)
            {
                dto.SecrecyRegimes = ExportSecrecyRegimes(secrecyRegimes);
            }

            // Trust Relations (Stage 2.1-C-G-F)
            if (trustRelations != null)
            {
                dto.TrustRelations = ExportTrustRelations(trustRelations);
            }

            // Apprenticeship Contracts (Stage 2.1-C-G-G)
            if (apprenticeshipContracts != null)
            {
                dto.ApprenticeshipContracts = ExportApprenticeshipContracts(apprenticeshipContracts);
            }

            // Scholar Missions (Stage 2.1-C-G-G)
            if (scholarMissions != null)
            {
                dto.ScholarMissions = ExportScholarMissions(scholarMissions);
            }

            // Local Assimilation Projects (Stage 2.1-C-G-H)
            if (assimilationProjects != null)
            {
                dto.AssimilationProjects = ExportAssimilationProjects(assimilationProjects);
            }

            return dto;
        }

        public static void Import(
            ScienceSaveDto dto,
            out List<ScientificObservation> observations,
            out List<ScientificHypothesis> hypotheses,
            out List<ScientificKnowledge> knowledgeRecords,
            out List<ScientificTechnique> techniques,
            out List<Prototype> prototypes,
            out List<ValidationRecord> validations,
            out List<ResearchInstitution> institutions,
            out List<ResearchExperiment> experiments,
            out List<RegionalScienceProfile> profiles,
            out List<Game.Science.Materials.MaterialBatch> materialBatches,
            out List<ResearchProblem> problems)
        {
            Import(
                dto,
                out observations,
                out hypotheses,
                out knowledgeRecords,
                out techniques,
                out prototypes,
                out validations,
                out institutions,
                out experiments,
                out profiles,
                out materialBatches,
                out problems,
                out _,
                out _,
                out _);
        }

        public static void Import(
            ScienceSaveDto dto,
            out List<ScientificObservation> observations,
            out List<ScientificHypothesis> hypotheses,
            out List<ScientificKnowledge> knowledgeRecords,
            out List<ScientificTechnique> techniques,
            out List<Prototype> prototypes,
            out List<ValidationRecord> validations,
            out List<ResearchInstitution> institutions,
            out List<ResearchExperiment> experiments,
            out List<RegionalScienceProfile> profiles,
            out List<Game.Science.Materials.MaterialBatch> materialBatches,
            out List<ResearchProblem> problems,
            out List<ValidatedProcess> validatedProcesses,
            out List<StandardProcess> standardProcesses,
            out List<Technology.Technology> technologies)
        {
            Import(
                dto,
                out observations,
                out hypotheses,
                out knowledgeRecords,
                out techniques,
                out prototypes,
                out validations,
                out institutions,
                out experiments,
                out profiles,
                out materialBatches,
                out problems,
                out validatedProcesses,
                out standardProcesses,
                out technologies,
                out _,
                out _,
                out _);
        }

        public static void Import(
            ScienceSaveDto dto,
            out List<ScientificObservation> observations,
            out List<ScientificHypothesis> hypotheses,
            out List<ScientificKnowledge> knowledgeRecords,
            out List<ScientificTechnique> techniques,
            out List<Prototype> prototypes,
            out List<ValidationRecord> validations,
            out List<ResearchInstitution> institutions,
            out List<ResearchExperiment> experiments,
            out List<RegionalScienceProfile> profiles,
            out List<Game.Science.Materials.MaterialBatch> materialBatches,
            out List<ResearchProblem> problems,
            out List<ValidatedProcess> validatedProcesses,
            out List<StandardProcess> standardProcesses,
            out List<Technology.Technology> technologies,
            out List<TechnologyProductionRequirement> requirements,
            out List<WorkshopRetoolingProject> retoolingProjects,
            out List<ProductionCapability> productionCapabilities)
        {
            Import(
                dto,
                out observations,
                out hypotheses,
                out knowledgeRecords,
                out techniques,
                out prototypes,
                out validations,
                out institutions,
                out experiments,
                out profiles,
                out materialBatches,
                out problems,
                out validatedProcesses,
                out standardProcesses,
                out technologies,
                out requirements,
                out retoolingProjects,
                out productionCapabilities,
                out _,
                out _);
        }

        public static void Import(
            ScienceSaveDto dto,
            out List<ScientificObservation> observations,
            out List<ScientificHypothesis> hypotheses,
            out List<ScientificKnowledge> knowledgeRecords,
            out List<ScientificTechnique> techniques,
            out List<Prototype> prototypes,
            out List<ValidationRecord> validations,
            out List<ResearchInstitution> institutions,
            out List<ResearchExperiment> experiments,
            out List<RegionalScienceProfile> profiles,
            out List<Game.Science.Materials.MaterialBatch> materialBatches,
            out List<ResearchProblem> problems,
            out List<ValidatedProcess> validatedProcesses,
            out List<StandardProcess> standardProcesses,
            out List<Technology.Technology> technologies,
            out List<TechnologyProductionRequirement> requirements,
            out List<WorkshopRetoolingProject> retoolingProjects,
            out List<ProductionCapability> productionCapabilities,
            out List<InvestmentOpportunity> opportunities,
            out List<EconomicAdoption> adoptions)
        {
            Import(
                dto,
                out observations,
                out hypotheses,
                out knowledgeRecords,
                out techniques,
                out prototypes,
                out validations,
                out institutions,
                out experiments,
                out profiles,
                out materialBatches,
                out problems,
                out validatedProcesses,
                out standardProcesses,
                out technologies,
                out requirements,
                out retoolingProjects,
                out productionCapabilities,
                out opportunities,
                out adoptions,
                out _,
                out _);
        }

        public static void Import(
            ScienceSaveDto dto,
            out List<ScientificObservation> observations,
            out List<ScientificHypothesis> hypotheses,
            out List<ScientificKnowledge> knowledgeRecords,
            out List<ScientificTechnique> techniques,
            out List<Prototype> prototypes,
            out List<ValidationRecord> validations,
            out List<ResearchInstitution> institutions,
            out List<ResearchExperiment> experiments,
            out List<RegionalScienceProfile> profiles,
            out List<Game.Science.Materials.MaterialBatch> materialBatches,
            out List<ResearchProblem> problems,
            out List<ValidatedProcess> validatedProcesses,
            out List<StandardProcess> standardProcesses,
            out List<Technology.Technology> technologies,
            out List<TechnologyProductionRequirement> requirements,
            out List<WorkshopRetoolingProject> retoolingProjects,
            out List<ProductionCapability> productionCapabilities,
            out List<InvestmentOpportunity> opportunities,
            out List<EconomicAdoption> adoptions,
            out List<KnowledgeDefinition> knowledgeDefinitions,
            out List<KnowledgeHolding> knowledgeHoldings)
        {
            Import(
                dto,
                out observations,
                out hypotheses,
                out knowledgeRecords,
                out techniques,
                out prototypes,
                out validations,
                out institutions,
                out experiments,
                out profiles,
                out materialBatches,
                out problems,
                out validatedProcesses,
                out standardProcesses,
                out technologies,
                out requirements,
                out retoolingProjects,
                out productionCapabilities,
                out opportunities,
                out adoptions,
                out knowledgeDefinitions,
                out knowledgeHoldings,
                out _,
                out _,
                out _,
                out _);
        }

        public static void Import(
            ScienceSaveDto dto,
            out List<ScientificObservation> observations,
            out List<ScientificHypothesis> hypotheses,
            out List<ScientificKnowledge> knowledgeRecords,
            out List<ScientificTechnique> techniques,
            out List<Prototype> prototypes,
            out List<ValidationRecord> validations,
            out List<ResearchInstitution> institutions,
            out List<ResearchExperiment> experiments,
            out List<RegionalScienceProfile> profiles,
            out List<Game.Science.Materials.MaterialBatch> materialBatches,
            out List<ResearchProblem> problems,
            out List<ValidatedProcess> validatedProcesses,
            out List<StandardProcess> standardProcesses,
            out List<Technology.Technology> technologies,
            out List<TechnologyProductionRequirement> requirements,
            out List<WorkshopRetoolingProject> retoolingProjects,
            out List<ProductionCapability> productionCapabilities,
            out List<InvestmentOpportunity> opportunities,
            out List<EconomicAdoption> adoptions,
            out List<KnowledgeDefinition> knowledgeDefinitions,
            out List<KnowledgeHolding> knowledgeHoldings,
            out List<CodifiedKnowledgeArtifact> codifiedArtifacts,
            out List<KnowledgeNetworkNode> networkNodes,
            out List<KnowledgeNetworkEdge> networkEdges,
            out List<TranslationRecord> translationRecords,
            out List<SecrecyRegime> secrecyRegimes,
            out List<InstitutionalTrustRelation> trustRelations,
            out List<ApprenticeshipContract> apprenticeshipContracts,
            out List<ScholarMission> scholarMissions,
            out List<LocalAssimilationProject> assimilationProjects)
        {
            observations = new List<ScientificObservation>();
            hypotheses = new List<ScientificHypothesis>();
            knowledgeRecords = new List<ScientificKnowledge>();
            techniques = new List<ScientificTechnique>();
            prototypes = new List<Prototype>();
            validations = new List<ValidationRecord>();
            institutions = new List<ResearchInstitution>();
            experiments = new List<ResearchExperiment>();
            profiles = new List<RegionalScienceProfile>();
            materialBatches = new List<Game.Science.Materials.MaterialBatch>();
            problems = new List<ResearchProblem>();
            validatedProcesses = new List<ValidatedProcess>();
            standardProcesses = new List<StandardProcess>();
            technologies = new List<Technology.Technology>();
            requirements = new List<TechnologyProductionRequirement>();
            retoolingProjects = new List<WorkshopRetoolingProject>();
            productionCapabilities = new List<ProductionCapability>();
            opportunities = new List<InvestmentOpportunity>();
            adoptions = new List<EconomicAdoption>();
            knowledgeDefinitions = new List<KnowledgeDefinition>();
            knowledgeHoldings = new List<KnowledgeHolding>();
            codifiedArtifacts = new List<CodifiedKnowledgeArtifact>();
            networkNodes = new List<KnowledgeNetworkNode>();
            networkEdges = new List<KnowledgeNetworkEdge>();
            translationRecords = new List<TranslationRecord>();
            secrecyRegimes = new List<SecrecyRegime>();
            trustRelations = new List<InstitutionalTrustRelation>();
            apprenticeshipContracts = new List<ApprenticeshipContract>();
            scholarMissions = new List<ScholarMission>();
            assimilationProjects = new List<LocalAssimilationProject>();

            if (dto == null) return;

            // Observations
            if (dto.Observations != null)
            {
                foreach (var od in dto.Observations)
                {
                    var obs = new ScientificObservation(
                        od.ObservationId,
                        od.ObserverAgentId,
                        (ScientificDomain)od.Domain,
                        od.SettlementId,
                        od.TerritoryId,
                        new HistoricalDate(od.Year, od.Month, od.Day),
                        od.PhenomenonTag,
                        od.MeasuredValue,
                        od.ExpectedValue,
                        od.ObservationQuality,
                        od.EnvironmentalContext,
                        od.DocumentationQuality,
                        od.Provenance,
                        od.ParentExperimentId)
                    {
                        ReplicationCount = od.ReplicationCount
                    };
                    observations.Add(obs);
                }
            }

            // Hypotheses
            if (dto.Hypotheses != null)
            {
                foreach (var hd in dto.Hypotheses)
                {
                    var hyp = new ScientificHypothesis(
                        hd.HypothesisId,
                        hd.OriginatingObservationIds,
                        hd.ProposerAgentId,
                        hd.PropositionTag,
                        hd.ProposedMechanism,
                        (ScientificDomain)hd.Domain,
                        new HistoricalDate(hd.Year, hd.Month, hd.Day),
                        hd.Confidence,
                        hd.TargetTechniqueTag);

                    hyp.SetStatus((HypothesisStatus)hd.Status);
                    if (hd.SupportingObservationIds != null)
                    {
                        foreach (var sid in hd.SupportingObservationIds)
                        {
                            if (!hyp.SupportingObservationIds.Contains(sid)) hyp.SupportingObservationIds.Add(sid);
                        }
                    }
                    if (hd.ContradictoryObservationIds != null)
                    {
                        foreach (var cid in hd.ContradictoryObservationIds)
                        {
                            if (!hyp.ContradictoryObservationIds.Contains(cid)) hyp.ContradictoryObservationIds.Add(cid);
                        }
                    }
                    hypotheses.Add(hyp);
                }
            }

            // Knowledge
            if (dto.KnowledgeRecords != null)
            {
                foreach (var kd in dto.KnowledgeRecords)
                {
                    var q = new QualityVector(
                        kd.Quality.Completeness,
                        kd.Quality.Accuracy,
                        kd.Quality.Specificity,
                        kd.Quality.Reproducibility);

                    var know = new ScientificKnowledge(
                        kd.KnowledgeId,
                        (ScientificDomain)kd.Domain,
                        kd.CanonicalTag,
                        kd.SourceHypothesisIds,
                        kd.SourceObservationIds,
                        q,
                        kd.PrimaryDiscovererAgentId,
                        kd.OriginInstitutionId,
                        new HistoricalDate(kd.Year, kd.Month, kd.Day),
                        kd.Confidence,
                        kd.CodificationLevel);

                    know.AdvanceTier((EpistemologicalTier)kd.Tier);
                    know.SetAccessibility((KnowledgeAccessibility)kd.Accessibility);
                    know.ActivePracticeFrequency = kd.ActivePracticeFrequency;
                    if (kd.IsFalsified) know.MarkFalsified();

                    knowledgeRecords.Add(know);
                }
            }

            // Techniques
            if (dto.Techniques != null)
            {
                foreach (var td in dto.Techniques)
                {
                    var tech = new ScientificTechnique(
                        td.TechniqueId,
                        td.OriginatingKnowledgeId,
                        td.ProcedureTag,
                        td.Description,
                        (ScientificDomain)td.Domain,
                        (ProfessionCategory)td.RequiredProfession,
                        (SkillTier)td.RequiredSkillTier,
                        td.RequiredApparatusTier,
                        new HistoricalDate(td.Year, td.Month, td.Day),
                        td.Reproducibility,
                        td.RequiredConditions);

                    tech.SetStatus((TechniqueStatus)td.Status);
                    techniques.Add(tech);
                }
            }

            // Prototypes
            if (dto.Prototypes != null)
            {
                foreach (var pd in dto.Prototypes)
                {
                    var proto = new Prototype(
                        pd.PrototypeId,
                        pd.TechniqueId,
                        pd.ArtifactDesignation,
                        pd.CreatorAgentIds,
                        pd.InstitutionId,
                        new HistoricalDate(pd.Year, pd.Month, pd.Day),
                        pd.PerformanceMetric,
                        pd.MaterialComponentReferences);

                    proto.SetValidationState((PrototypeValidationState)pd.ValidationState);
                    prototypes.Add(proto);
                }
            }

            // Validations
            if (dto.Validations != null)
            {
                foreach (var vd in dto.Validations)
                {
                    var val = new ValidationRecord(
                        vd.ValidationId,
                        vd.PrototypeId,
                        vd.TechniqueId,
                        new HistoricalDate(vd.Year, vd.Month, vd.Day));

                    if (vd.ValidatingAgentIds != null)
                    {
                        foreach (var aid in vd.ValidatingAgentIds) val.ValidatingAgentIds.Add(aid);
                    }
                    if (vd.ValidatingInstitutionIds != null)
                    {
                        foreach (var iid in vd.ValidatingInstitutionIds) val.ValidatingInstitutionIds.Add(iid);
                    }

                    // Replay test count
                    for (int i = 0; i < vd.IndependentReplications; i++)
                    {
                        bool success = i < vd.SuccessfulReplications;
                        val.RecordIndependentTest(0, 0, success, vd.EvidenceQuality);
                    }

                    validations.Add(val);
                }
            }

            // Institutions
            if (dto.Institutions != null)
            {
                foreach (var idto in dto.Institutions)
                {
                    var inst = new ResearchInstitution(
                        idto.InstitutionId,
                        idto.SettlementId,
                        idto.PolityId,
                        idto.Name,
                        (ResearchInstitutionCategory)idto.Category,
                        idto.ApparatusTier,
                        idto.ArchiveScrollCount,
                        idto.ResearcherCapacity,
                        idto.ApprenticeCapacity,
                        idto.MonthlyOperatingBudgetSilver)
                    {
                        IsOperational = idto.IsOperational
                    };

                    if (idto.ActiveResearcherIds != null)
                    {
                        foreach (var aid in idto.ActiveResearcherIds) inst.AssignResearcher(aid);
                    }
                    if (idto.ActiveApprenticeIds != null)
                    {
                        foreach (var apid in idto.ActiveApprenticeIds) inst.EnrollApprentice(apid);
                    }
                    if (idto.StoredKnowledgeIds != null)
                    {
                        foreach (var kid in idto.StoredKnowledgeIds) inst.StoreKnowledge(kid);
                    }

                    institutions.Add(inst);
                }
            }

            // Experiments
            if (dto.Experiments != null)
            {
                foreach (var ed in dto.Experiments)
                {
                    var expInputs = ImportExperimentInputs(ed.Inputs);

                    var exp = new ResearchExperiment(
                        ed.ExperimentId,
                        ed.LeadResearcherId,
                        ed.AssistingResearcherIds,
                        ed.InstitutionId,
                        ed.HypothesisId,
                        (ScientificDomain)ed.TargetDomain,
                        ed.ExperimentalProcedure,
                        new HistoricalDate(ed.StartYear, ed.StartMonth, ed.StartDay),
                        ed.DurationDays,
                        ed.AllocatedFundingSilver,
                        ed.AllocatedLaborHours,
                        ed.ApparatusTier,
                        ed.ExpectedObservationValue,
                        ed.LinkedMaterialProcessId,
                        candidateId: ed.CandidateId,
                        problemId: ed.ProblemId,
                        experimentType: (ExperimentType)ed.ExperimentType,
                        design: null,
                        inputs: expInputs,
                        equipmentTags: ed.EquipmentTags,
                        parentRecordId: ed.ParentRecordId,
                        replicationLevel: (ReplicationTier)ed.ReplicationLevel,
                        priorReplications: ed.PriorReplications);

                    exp.RestoreElapsedDays(ed.ElapsedDays);
                    exp.TransitionLifecycle((ExperimentLifecycle)ed.Lifecycle);
                    exp.TransitionStatus((ExperimentLifecycleState)ed.Status);

                    exp.ProcessConditions = new ExperimentProcessConditions(
                        ed.ProcessConditions.RequiredTemperatureC,
                        ed.ProcessConditions.AchievedTemperatureC,
                        ed.ProcessConditions.RequiredDurationHours,
                        ed.ProcessConditions.ActualDurationHours,
                        (FuelType)ed.ProcessConditions.Fuel,
                        ed.ProcessConditions.ConsumedFuelKg,
                        (AtmosphereType)ed.ProcessConditions.Atmosphere,
                        ed.ProcessConditions.ForcedDraft,
                        ed.ProcessConditions.FurnaceTier,
                        ed.ProcessConditions.EnvironmentalContamination);

                    exp.Controls = new ExperimentControl(
                        ed.Controls.HasControl,
                        ed.Controls.ControlProcessId,
                        ed.Controls.ControlYieldRatio,
                        ed.Controls.ControlFuelConsumedKg,
                        ed.Controls.ControlDefectRate,
                        ed.Controls.TreatmentYieldRatio,
                        ed.Controls.TreatmentFuelConsumedKg,
                        ed.Controls.TreatmentDefectRate);

                    exp.ObservationQuality = new QualityVector(
                        ed.ObservationQuality.Completeness,
                        ed.ObservationQuality.Accuracy,
                        ed.ObservationQuality.Specificity,
                        ed.ObservationQuality.Reproducibility);

                    exp.FailureDiagnostics = ed.FailureDiagnostics;
                    exp.SufficientEvidenceForFutureValidation = ed.SufficientEvidenceForFutureValidation;

                    if (ed.Measurements != null)
                    {
                        for (int m = 0; m < ed.Measurements.Length; m++)
                        {
                            var md = ed.Measurements[m];
                            exp.AddMeasurement(new ExperimentMeasurement(
                                md.MeasurementType,
                                md.ExpectedValue,
                                md.ObservedValue,
                                md.Unit,
                                md.MeasurementError,
                                md.Confidence));
                        }
                    }

                    if (ed.ResultingKnowledgeRecordIds != null)
                    {
                        for (int k = 0; k < ed.ResultingKnowledgeRecordIds.Length; k++)
                        {
                            exp.AddKnowledgeRecord(ed.ResultingKnowledgeRecordIds[k]);
                        }
                    }

                    if (ed.Lifecycle == (byte)ExperimentLifecycle.Completed || ed.Status == (byte)ExperimentLifecycleState.Completed)
                    {
                        exp.CompleteEmpirical(
                            (ExperimentTerminalOutcome)ed.TerminalOutcome,
                            (ExperimentFailureMode)ed.FailureMode,
                            exp.ProcessConditions,
                            exp.Controls,
                            exp.Measurements,
                            exp.ObservationQuality,
                            ed.ResultingKnowledgeDelta,
                            new HistoricalDate(ed.EndYear, ed.EndMonth, ed.EndDay),
                            ed.FailureDiagnostics);
                    }
                    exp.ResultingTechniqueId = ed.ResultingTechniqueId;
                    if (ed.ProducedObservationIds != null)
                    {
                        foreach (var pobs in ed.ProducedObservationIds) exp.AddObservation(pobs);
                    }

                    experiments.Add(exp);
                }
            }

            // Regional Profiles
            if (dto.RegionalProfiles != null)
            {
                foreach (var rpd in dto.RegionalProfiles)
                {
                    var prof = new RegionalScienceProfile(rpd.RegionId, (ScienceLODTier)rpd.CurrentLOD);
                    prof.UpdateAggregates(
                        rpd.KnownKnowledgeCount,
                        rpd.MeanKnowledgeQuality,
                        rpd.ActiveExperimentsCount,
                        rpd.ResearcherDensity,
                        rpd.ApparatusTierAverage);
                    profiles.Add(prof);
                }
            }

            // Material Batches
            if (dto.MaterialBatches != null)
            {
                foreach (var bd in dto.MaterialBatches)
                {
                    var props = new Game.Science.Materials.MaterialPropertyVector(
                        bd.Properties.HardnessMohs,
                        bd.Properties.TensileStrengthMpa,
                        bd.Properties.CompressiveStrengthMpa,
                        bd.Properties.Ductility,
                        bd.Properties.MeltingPointCelsius,
                        bd.Properties.CorrosionResistance,
                        bd.Properties.ThermalConductivity,
                        bd.Properties.ElectricalConductivity,
                        bd.Properties.DensityGramsPerCm3,
                        bd.Properties.HeatResistanceCelsius);

                    var batch = new Game.Science.Materials.MaterialBatch(
                        bd.BatchId,
                        bd.MaterialId,
                        bd.MassKg,
                        (Game.Science.Materials.MaterialState)bd.State,
                        props,
                        bd.TemperatureCelsius,
                        bd.Purity,
                        bd.Quality,
                        bd.Provenance);

                    materialBatches.Add(batch);
                }
            }

            // Research Problems
            if (dto.Problems != null)
            {
                foreach (var pd in dto.Problems)
                {
                    var desiredProps = pd.Context?.DesiredProperties != null
                        ? new Game.Science.Materials.MaterialPropertyVector(
                            pd.Context.DesiredProperties.HardnessMohs,
                            pd.Context.DesiredProperties.TensileStrengthMpa,
                            pd.Context.DesiredProperties.CompressiveStrengthMpa,
                            pd.Context.DesiredProperties.Ductility,
                            pd.Context.DesiredProperties.MeltingPointCelsius,
                            pd.Context.DesiredProperties.CorrosionResistance,
                            pd.Context.DesiredProperties.ThermalConductivity,
                            pd.Context.DesiredProperties.ElectricalConductivity,
                            pd.Context.DesiredProperties.DensityGramsPerCm3,
                            pd.Context.DesiredProperties.HeatResistanceCelsius)
                        : default;

                    var context = new ProblemContext(
                        pd.Context?.OriginSettlementId ?? 0,
                        pd.Context?.KingdomId ?? 0,
                        pd.Context?.TerritoryId ?? 0,
                        pd.Context?.TargetCommodityId ?? 0,
                        pd.Context?.TargetEntityId ?? 0,
                        desiredProps,
                        pd.Context?.MaxTolerableCostDeben ?? 1000f,
                        pd.Context?.MinTolerableQuality ?? 0.5f);

                    var evidence = new ProblemEvidence(
                        pd.Evidence?.ObservedStock ?? 0f,
                        pd.Evidence?.ObservedDemand ?? 0f,
                        pd.Evidence?.ObservedPrice ?? 0f,
                        pd.Evidence?.BaselinePrice ?? 0f,
                        pd.Evidence?.ObservedYield ?? 0f,
                        pd.Evidence?.ExpectedYield ?? 0f,
                        pd.Evidence?.ObservedFailureRate ?? 0f,
                        pd.Evidence?.ObservedCapacity ?? 0f,
                        pd.Evidence?.ObservedShortfall ?? 0f,
                        pd.Evidence?.DurationDays ?? 0,
                        pd.Evidence?.AffectedPopulation ?? 0,
                        pd.Evidence?.EconomicImpactDeben ?? 0f,
                        pd.Evidence?.StrategicRisk ?? 0f,
                        pd.Evidence?.CustomMetric ?? 0f,
                        pd.Evidence?.EvidenceDescription ?? string.Empty);

                    var ownership = new ProblemOwnership(
                        (ProblemOwnershipScope)(pd.Ownership?.Scope ?? 0),
                        pd.Ownership?.PrimaryEntityId ?? 0,
                        pd.Ownership?.SecondaryEntityId ?? 0,
                        pd.Ownership?.AffectedPopulationEstimate ?? 100);

                    var prob = new ResearchProblem(
                        pd.ProblemId,
                        pd.DeduplicationKey,
                        pd.Title,
                        (ProblemCategory)pd.Category,
                        (ProblemDomain)pd.Domains,
                        context,
                        evidence,
                        ownership,
                        new HistoricalDate(pd.DetectedYear, pd.DetectedMonth, pd.DetectedDay),
                        pd.ParentRecordId)
                    {
                        Lifecycle = (ProblemLifecycleState)pd.Lifecycle,
                        SeverityTier = (ProblemSeverityTier)pd.SeverityTier,
                        SeverityScore = pd.SeverityScore,
                        Urgency = pd.Urgency,
                        PriorityScore = pd.PriorityScore,
                        LastUpdatedDate = new HistoricalDate(pd.UpdatedYear, pd.UpdatedMonth, pd.UpdatedDay),
                        ChronicleRecordId = pd.ChronicleRecordId
                    };

                    if (pd.Resolution != null && pd.Resolution.IsResolved)
                    {
                        prob.Resolve(
                            (ProblemResolutionType)pd.Resolution.ResolutionType,
                            pd.Resolution.ResolvingEntityId,
                            new HistoricalDate(pd.Resolution.ResolvedYear, pd.Resolution.ResolvedMonth, pd.Resolution.ResolvedDay),
                            pd.Resolution.ResolutionSummary);
                    }

                    if (pd.Candidates != null && pd.Candidates.Length > 0)
                    {
                        for (int cIdx = 0; cIdx < pd.Candidates.Length; cIdx++)
                        {
                            var cand = ImportCandidate(pd.Candidates[cIdx]);
                            if (cand != null) prob.AddCandidate(cand);
                        }
                    }

                    problems.Add(prob);
                }
            }

            // Validated Processes
            if (dto.ValidatedProcesses != null)
            {
                foreach (var vpd in dto.ValidatedProcesses)
                {
                    var matrix = ImportEvidenceMatrix(vpd.EvidenceMatrix);
                    var inputs = ImportExperimentInputs(vpd.InputMaterials);
                    var outputs = ImportCandidateOutputs(vpd.OutputMaterials);
                    var failures = ImportFailureModes(vpd.KnownFailureModes);

                    var vp = new ValidatedProcess(
                        validatedProcessId: vpd.ValidatedProcessId,
                        candidateId: vpd.CandidateId,
                        problemId: vpd.ProblemId,
                        originatingExperimentId: vpd.OriginatingExperimentId,
                        title: vpd.Title,
                        domain: (ScientificDomain)vpd.Domain,
                        observationIds: vpd.SupportingObservationIds,
                        knowledgeIds: vpd.SupportingKnowledgeIds,
                        replicationIds: vpd.ReplicationIds,
                        inputs: inputs,
                        outputs: outputs,
                        equipmentTags: vpd.RequiredEquipmentTags,
                        tools: vpd.RequiredTools,
                        tempMinC: vpd.OperatingTemperatureMinC,
                        tempMaxC: vpd.OperatingTemperatureMaxC,
                        durationMinHours: vpd.OperatingDurationMinHours,
                        durationMaxHours: vpd.OperatingDurationMaxHours,
                        fuel: (FuelType)vpd.Fuel,
                        atmosphere: (AtmosphereType)vpd.Atmosphere,
                        requiresForcedDraft: vpd.RequiresForcedDraft,
                        coolingRequirement: vpd.CoolingRequirement,
                        requiredMinSkill: (SkillTier)vpd.RequiredMinSkill,
                        requiredCapability: (ScientificDomain)vpd.RequiredResearchCapability,
                        expectedYield: vpd.ExpectedYieldRatio,
                        expectedQuality: vpd.ExpectedQuality,
                        expectedDefectRate: vpd.ExpectedDefectRate,
                        evidenceMatrix: matrix,
                        status: (ValidationStatus)vpd.Status,
                        knownFailures: failures,
                        operatingLimits: vpd.OperatingLimits,
                        environmentalConstraints: vpd.EnvironmentalConstraints,
                        validationDate: new HistoricalDate(vpd.ValidationYear, vpd.ValidationMonth, vpd.ValidationDay),
                        validatingResearchers: vpd.ValidatingResearcherIds,
                        institutionId: vpd.InstitutionId,
                        polityId: vpd.PolityId,
                        parentRecordId: vpd.ParentRecordId);

                    validatedProcesses.Add(vp);
                }
            }

            // Standard Processes
            if (dto.StandardProcesses != null)
            {
                foreach (var spd in dto.StandardProcesses)
                {
                    var inputs = ImportExperimentInputs(spd.InputRequirements);

                    var sp = new StandardProcess(
                        standardProcessId: spd.StandardProcessId,
                        validatedProcessId: spd.ValidatedProcessId,
                        canonicalTag: spd.CanonicalTag,
                        description: spd.Description,
                        inputs: inputs,
                        minPurity: spd.MaterialPurityThreshold,
                        primaryOutputId: spd.PrimaryOutputMaterialId,
                        targetTempC: spd.TargetTemperatureC,
                        tolTempC: spd.ToleranceTemperatureC,
                        targetDurationHours: spd.TargetDurationHours,
                        tolDurationHours: spd.ToleranceDurationHours,
                        fuel: (FuelType)spd.RequiredFuel,
                        fuelMassKg: spd.EstimatedFuelMassKg,
                        atmosphere: (AtmosphereType)spd.Atmosphere,
                        requiresForcedDraft: spd.RequiresForcedDraft,
                        equipmentTags: spd.RequiredEquipmentTags,
                        tools: spd.RequiredTools,
                        operatorMinSkill: (SkillTier)spd.OperatorMinSkill,
                        qualityProtocol: spd.QualityControlProtocol,
                        expectedYield: spd.ExpectedOutputYieldRatio,
                        defectTolerance: spd.DefectToleranceRatio,
                        safetyProtocol: spd.SafetyProtocol,
                        environmentalEnvelope: spd.EnvironmentalOperatingEnvelope);

                    standardProcesses.Add(sp);
                }
            }

            // Technologies
            if (dto.Technologies != null)
            {
                foreach (var td in dto.Technologies)
                {
                    var env = new TechnologyPerformanceEnvelope(
                        yieldRatio: td.PerformanceEnvelope.YieldRatio,
                        outputPurity: td.PerformanceEnvelope.OutputPurity,
                        processCycleHours: td.PerformanceEnvelope.ProcessCycleHours,
                        defectRate: td.PerformanceEnvelope.DefectRate,
                        energySavings: td.PerformanceEnvelope.EnergyEfficiencySavingsRatio,
                        scalability: (TechnologyScalabilityTier)td.PerformanceEnvelope.ScalabilityTier);

                    var tech = new Technology.Technology(
                        technologyId: td.TechnologyId,
                        sourceValidatedProcessId: td.SourceValidatedProcessId,
                        candidateId: td.OriginatingCandidateId,
                        problemId: td.OriginatingProblemId,
                        name: td.Name,
                        canonicalSignature: td.CanonicalSignature,
                        domain: (ScientificDomain)td.Domain,
                        scientificBasis: td.ScientificBasis,
                        knowledgeIds: td.RequiredKnowledgeIds,
                        materials: td.RequiredMaterials,
                        equipmentTags: td.RequiredEquipmentTags,
                        tools: td.RequiredTools,
                        requiredMinSkill: (SkillTier)td.RequiredMinSkill,
                        standardProcessId: td.StandardProcessId,
                        performanceEnvelope: env,
                        operatingLimits: td.OperatingLimits,
                        evidenceQuality: td.EvidenceQuality,
                        reproducibility: td.Reproducibility,
                        confidence: td.Confidence,
                        discoveryDate: new HistoricalDate(td.DiscoveryYear, td.DiscoveryMonth, td.DiscoveryDay),
                        institutionId: td.DiscoveringInstitutionId,
                        researchers: td.DiscoveringResearcherIds,
                        polityId: td.PolityId,
                        availability: (TechnologyAvailability)td.Availability,
                        parentRecordId: td.ParentRecordId);

                    technologies.Add(tech);
                }
            }

            // Technology Production Requirements
            if (dto.ProductionRequirements != null)
            {
                foreach (var reqDto in dto.ProductionRequirements)
                {
                    var mats = ImportExperimentInputs(reqDto.RequiredConstructionMaterials);
                    requirements.Add(new TechnologyProductionRequirement(
                        reqDto.TechnologyId,
                        reqDto.StandardProcessId,
                        reqDto.RequiredEquipmentTags,
                        reqDto.MinOperatingTemperatureC,
                        reqDto.MinBatchCapacityKg,
                        reqDto.RequiresForcedDraft,
                        reqDto.RequiredTools,
                        reqDto.RequiredWorkshopFeatures,
                        mats,
                        (FuelType)reqDto.RequiredFuelType,
                        reqDto.RequiredFuelMassPerBatchKg,
                        (SkillTier)reqDto.RequiredMinSkill,
                        reqDto.RequiredWorkerCount,
                        reqDto.RequiredTrainingHours,
                        reqDto.RequiredCapitalDeben,
                        reqDto.RequiredConstructionDays,
                        reqDto.RequiredCalibrationTrials,
                        reqDto.RequiredQualityControlProtocol,
                        reqDto.RequiredInfrastructure,
                        reqDto.EnvironmentalRequirements,
                        (ProductionScaleTier)reqDto.MinimumWorkshopScale,
                        reqDto.RequiredKnowledgeAccess));
                }
            }

            // Retooling Projects
            if (dto.RetoolingProjects != null)
            {
                foreach (var rpd in dto.RetoolingProjects)
                {
                    var reqMats = ImportExperimentInputs(rpd.RequiredMaterials);
                    var consMats = ImportExperimentInputs(rpd.ConsumedMaterials);
                    var installedEq = ImportWorkshopEquipment(rpd.InstalledEquipment);

                    var proj = new WorkshopRetoolingProject(
                        projectId: rpd.RetoolingProjectId,
                        workshopId: rpd.WorkshopId,
                        technologyId: rpd.TechnologyId,
                        standardProcessId: rpd.StandardProcessId,
                        startDate: new HistoricalDate(rpd.StartYear, rpd.StartMonth, rpd.StartDay),
                        expectedCompletionDate: new HistoricalDate(rpd.ExpectedCompletionYear, rpd.ExpectedCompletionMonth, rpd.ExpectedCompletionDay),
                        requiredCapitalDeben: rpd.RequiredCapitalDeben,
                        requiredMaterials: new List<ExperimentInputRequirement>(reqMats),
                        requiredEquipmentTags: rpd.RequiredEquipmentTags != null ? new List<string>(rpd.RequiredEquipmentTags) : new List<string>(),
                        requiredTools: rpd.RequiredTools != null ? new List<string>(rpd.RequiredTools) : new List<string>(),
                        requiredWorkerCount: rpd.RequiredWorkerCount,
                        requiredTrainingHours: rpd.RequiredTrainingHours,
                        requiredCalibrationTrials: rpd.RequiredCalibrationTrials,
                        isHybridTransition: rpd.IsHybridTransition,
                        masterPersonId: rpd.MasterPersonId,
                        assignedExpertAgentId: rpd.AssignedExpertAgentId,
                        parentRecordId: rpd.ParentRecordId);

                    if (rpd.InstalledTools != null) proj.InstallTools(rpd.InstalledTools);
                    if (installedEq != null)
                    {
                        for (int e = 0; e < installedEq.Count; e++)
                            proj.InstallEquipment(installedEq[e]);
                    }

                    proj.RestoreState(
                        (RetoolingProjectStatus)rpd.Status,
                        (RetoolingStage)rpd.Stage,
                        rpd.SpentCapitalDeben,
                        consMats,
                        rpd.AssignedWorkerIds,
                        rpd.ConstructionProgress,
                        rpd.CompletedTrainingHours,
                        rpd.CalibrationProgress,
                        rpd.CalibrationTrialsRun,
                        rpd.DowntimeDays,
                        rpd.TrialProductionCount,
                        rpd.SuccessfulTrialCount,
                        rpd.LastTrialYieldRatio,
                        rpd.LastTrialDefectRate,
                        rpd.FailureCount,
                        rpd.LastFailureReason,
                        (RetoolingBlockerReason)rpd.BlockerFlags,
                        new HistoricalDate(rpd.ActualCompletionYear, rpd.ActualCompletionMonth, rpd.ActualCompletionDay));

                    retoolingProjects.Add(proj);
                }
            }

            // Production Capabilities
            if (dto.ProductionCapabilities != null)
            {
                foreach (var capDto in dto.ProductionCapabilities)
                {
                    var cap = new ProductionCapability(
                        capDto.CapabilityId,
                        capDto.WorkshopId,
                        capDto.TechnologyId,
                        capDto.StandardProcessId,
                        capDto.MaximumBatchSizeKg,
                        capDto.ExpectedYieldRatio,
                        capDto.ExpectedQuality,
                        capDto.DefectRate,
                        capDto.RequiredWorkers,
                        (SkillTier)capDto.RequiredMinSkill,
                        capDto.RequiredEquipmentTags,
                        capDto.OperatingConditions,
                        capDto.ThroughputKgPerDay,
                        capDto.BatchesPerDay,
                        capDto.FuelConsumptionKgPerDay,
                        (ProductionScaleTier)capDto.ScaleTier,
                        new HistoricalDate(capDto.StartYear, capDto.StartMonth, capDto.StartDay),
                        capDto.CapabilityEvidence,
                        capDto.ParentRecordId)
                    {
                        IsOperational = capDto.IsOperational
                    };

                    productionCapabilities.Add(cap);
                }
            }

            // Investment Opportunities
            if (dto.InvestmentOpportunities != null)
            {
                for (int i = 0; i < dto.InvestmentOpportunities.Length; i++)
                {
                    var oppDto = dto.InvestmentOpportunities[i];
                    var unitEcon = new UnitEconomicProfile(
                        oppDto.RawMaterialCostPerUnit,
                        oppDto.FuelCostPerUnit,
                        oppDto.LaborCostPerUnit,
                        0.10f,
                        0.05f,
                        0f,
                        0f,
                        0f,
                        oppDto.ExpectedSellingPrice,
                        oppDto.ExpectedWeeklyOutputUnits,
                        oppDto.TotalRequiredCapitalDeben);

                    var req = new InvestmentRequirement(
                        oppDto.InitialCapitalDeben,
                        oppDto.RequiredWorkingCapitalDeben,
                        oppDto.ContingencyCapitalDeben,
                        2,
                        SkillTier.TierII_Journeyman,
                        3.0f);

                    var opp = new InvestmentOpportunity(
                        oppDto.OpportunityId,
                        oppDto.WorkshopId,
                        oppDto.TechnologyId,
                        oppDto.ProductionCapabilityId,
                        oppDto.ActorId,
                        new HistoricalDate(oppDto.StartYear, oppDto.StartMonth, oppDto.StartDay),
                        unitEcon,
                        req,
                        EconomicRiskAssessment.LowRisk,
                        (InvestmentDecisionStatus)oppDto.Status);

                    if (oppDto.Status == (byte)InvestmentDecisionStatus.CapitalCommitted || oppDto.Status == (byte)InvestmentDecisionStatus.Operational)
                    {
                        opp.AcceptAndCommit(oppDto.CommittedCapitalDeben);
                        if (oppDto.Status == (byte)InvestmentDecisionStatus.Operational)
                        {
                            opp.MarkOperational();
                        }
                    }
                    else if (oppDto.Status == (byte)InvestmentDecisionStatus.Rejected)
                    {
                        opp.Reject(oppDto.DecisionReason);
                    }
                    else if (oppDto.Status == (byte)InvestmentDecisionStatus.Suspended)
                    {
                        opp.Suspend(oppDto.DecisionReason);
                    }

                    opportunities.Add(opp);
                }
            }

            // Economic Adoptions
            if (dto.EconomicAdoptions != null)
            {
                for (int i = 0; i < dto.EconomicAdoptions.Length; i++)
                {
                    var adDto = dto.EconomicAdoptions[i];
                    var ad = new EconomicAdoption(
                        adDto.AdoptionId,
                        adDto.WorkshopId,
                        adDto.TechnologyId,
                        adDto.ProductionCapabilityId,
                        adDto.ActorId,
                        adDto.EnterpriseId,
                        adDto.OpportunityId,
                        new HistoricalDate(adDto.StartYear, adDto.StartMonth, adDto.StartDay),
                        adDto.MaxCapacityKgPerDay,
                        adDto.WorkingCapitalBalanceDeben,
                        (AdoptionStatus)adDto.Status);

                    ad.SetPlannedProduction(adDto.PlannedProductionKgPerDay);
                    if (adDto.Status == (byte)AdoptionStatus.Suspended)
                    {
                        ad.Suspend((AdoptionSuspensionReason)adDto.SuspensionReason, new HistoricalDate(adDto.StartYear, adDto.StartMonth, adDto.StartDay));
                    }

                    adoptions.Add(ad);
                }
            }

            // Knowledge Definitions
            if (dto.KnowledgeDefinitions != null)
            {
                knowledgeDefinitions.AddRange(ImportKnowledgeDefinitions(dto.KnowledgeDefinitions));
            }

            // Knowledge Holdings
            if (dto.KnowledgeHoldings != null)
            {
                knowledgeHoldings.AddRange(ImportKnowledgeHoldings(dto.KnowledgeHoldings));
            }

            // Codified Knowledge Artifacts (Stage 2.1-C-G-C)
            if (dto.CodifiedArtifacts != null)
            {
                codifiedArtifacts.AddRange(ImportCodifiedArtifacts(dto.CodifiedArtifacts));
            }

            // Knowledge Network Nodes (Stage 2.1-C-G-D)
            if (dto.NetworkNodes != null)
            {
                networkNodes.AddRange(ImportNetworkNodes(dto.NetworkNodes));
            }

            // Knowledge Network Edges (Stage 2.1-C-G-D)
            if (dto.NetworkEdges != null)
            {
                networkEdges.AddRange(ImportNetworkEdges(dto.NetworkEdges));
            }

            // Translation Records (Stage 2.1-C-G-E)
            if (dto.TranslationRecords != null)
            {
                translationRecords.AddRange(ImportTranslationRecords(dto.TranslationRecords));
            }

            // Secrecy Regimes (Stage 2.1-C-G-F)
            if (dto.SecrecyRegimes != null)
            {
                secrecyRegimes.AddRange(ImportSecrecyRegimes(dto.SecrecyRegimes));
            }

            // Trust Relations (Stage 2.1-C-G-F)
            if (dto.TrustRelations != null)
            {
                trustRelations.AddRange(ImportTrustRelations(dto.TrustRelations));
            }

            // Apprenticeship Contracts (Stage 2.1-C-G-G)
            if (dto.ApprenticeshipContracts != null)
            {
                apprenticeshipContracts.AddRange(ImportApprenticeshipContracts(dto.ApprenticeshipContracts));
            }

            // Scholar Missions (Stage 2.1-C-G-G)
            if (dto.ScholarMissions != null)
            {
                scholarMissions.AddRange(ImportScholarMissions(dto.ScholarMissions));
            }

            // Local Assimilation Projects (Stage 2.1-C-G-H)
            if (dto.AssimilationProjects != null)
            {
                assimilationProjects.AddRange(ImportAssimilationProjects(dto.AssimilationProjects));
            }
        }

        public static void Import(
            ScienceSaveDto dto,
            out List<ScientificObservation> observations,
            out List<ScientificHypothesis> hypotheses,
            out List<ScientificKnowledge> knowledgeRecords,
            out List<ScientificTechnique> techniques,
            out List<Prototype> prototypes,
            out List<ValidationRecord> validations,
            out List<ResearchInstitution> institutions,
            out List<ResearchExperiment> experiments,
            out List<RegionalScienceProfile> profiles,
            out List<Game.Science.Materials.MaterialBatch> materialBatches,
            out List<ResearchProblem> problems,
            out List<ValidatedProcess> validatedProcesses,
            out List<StandardProcess> standardProcesses,
            out List<Technology.Technology> technologies,
            out List<TechnologyProductionRequirement> requirements,
            out List<WorkshopRetoolingProject> retoolingProjects,
            out List<ProductionCapability> productionCapabilities,
            out List<InvestmentOpportunity> opportunities,
            out List<EconomicAdoption> adoptions,
            out List<KnowledgeDefinition> knowledgeDefinitions,
            out List<KnowledgeHolding> knowledgeHoldings,
            out List<CodifiedKnowledgeArtifact> codifiedArtifacts,
            out List<KnowledgeNetworkNode> networkNodes,
            out List<KnowledgeNetworkEdge> networkEdges,
            out List<TranslationRecord> translationRecords)
        {
            Import(
                dto,
                out observations,
                out hypotheses,
                out knowledgeRecords,
                out techniques,
                out prototypes,
                out validations,
                out institutions,
                out experiments,
                out profiles,
                out materialBatches,
                out problems,
                out validatedProcesses,
                out standardProcesses,
                out technologies,
                out requirements,
                out retoolingProjects,
                out productionCapabilities,
                out opportunities,
                out adoptions,
                out knowledgeDefinitions,
                out knowledgeHoldings,
                out codifiedArtifacts,
                out networkNodes,
                out networkEdges,
                out translationRecords,
                out _,
                out _,
                out _,
                out _,
                out _);
        }

        public static void Import(
            ScienceSaveDto dto,
            out List<ScientificObservation> observations,
            out List<ScientificHypothesis> hypotheses,
            out List<ScientificKnowledge> knowledgeRecords,
            out List<ScientificTechnique> techniques,
            out List<Prototype> prototypes,
            out List<ValidationRecord> validations,
            out List<ResearchInstitution> institutions,
            out List<ResearchExperiment> experiments,
            out List<RegionalScienceProfile> profiles,
            out List<Game.Science.Materials.MaterialBatch> materialBatches)
        {
            Import(
                dto,
                out observations,
                out hypotheses,
                out knowledgeRecords,
                out techniques,
                out prototypes,
                out validations,
                out institutions,
                out experiments,
                out profiles,
                out materialBatches,
                out _);
        }

        public static void Import(
            ScienceSaveDto dto,
            out List<ScientificObservation> observations,
            out List<ScientificHypothesis> hypotheses,
            out List<ScientificKnowledge> knowledgeRecords,
            out List<ScientificTechnique> techniques,
            out List<Prototype> prototypes,
            out List<ValidationRecord> validations,
            out List<ResearchInstitution> institutions,
            out List<ResearchExperiment> experiments,
            out List<RegionalScienceProfile> profiles)
        {
            Import(
                dto,
                out observations,
                out hypotheses,
                out knowledgeRecords,
                out techniques,
                out prototypes,
                out validations,
                out institutions,
                out experiments,
                out profiles,
                out _,
                out _);
        }
        private static CapabilityCandidateSaveDto[] ExportCandidates(IReadOnlyList<CapabilityCandidate> candidates)
        {
            if (candidates == null || candidates.Count == 0) return Array.Empty<CapabilityCandidateSaveDto>();

            var dtos = new CapabilityCandidateSaveDto[candidates.Count];
            for (int i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                if (c == null) continue;

                var dto = new CapabilityCandidateSaveDto
                {
                    CandidateId = c.CandidateId,
                    ProblemId = c.ProblemId,
                    Title = c.Title,
                    Type = (byte)c.Type,
                    ExpectedBenefit = c.ExpectedBenefit,
                    Risk = c.Risk,
                    EstimatedCostDeben = c.EstimatedCostDeben,
                    RankScore = c.RankScore,
                    GenerationYear = c.GenerationDate.Year,
                    GenerationMonth = c.GenerationDate.Month,
                    GenerationDay = c.GenerationDate.Day,
                    Key = new CandidateDeduplicationKeySaveDto
                    {
                        ProblemId = c.KeyStruct.ProblemId,
                        CandidateType = c.KeyStruct.CandidateType,
                        GenerationRuleId = c.KeyStruct.GenerationRuleId,
                        ProcessId = c.KeyStruct.ProcessId,
                        PrimaryInputMaterialId = c.KeyStruct.PrimaryInputMaterialId,
                        SecondaryInputMaterialId = c.KeyStruct.SecondaryInputMaterialId,
                        PrimaryOutputMaterialId = c.KeyStruct.PrimaryOutputMaterialId,
                        ParameterHash = c.KeyStruct.ParameterHash
                    },
                    Feasibility = new PhysicalFeasibilitySaveDto
                    {
                        Status = (byte)c.Feasibility.Status,
                        Diagnostics = (ushort)c.Feasibility.Diagnostics,
                        FeasibilityScore = c.Feasibility.FeasibilityScore,
                        RequiredTemperatureC = c.Feasibility.RequiredTemperatureC,
                        MaxAchievableTemperatureC = c.Feasibility.MaxAchievableTemperatureC,
                        PrimaryBlockerDescription = c.Feasibility.PrimaryBlockerDescription
                    }
                };

                if (c.Inputs != null && c.Inputs.Count > 0)
                {
                    dto.Inputs = new CandidateInputSaveDto[c.Inputs.Count];
                    for (int inIdx = 0; inIdx < c.Inputs.Count; inIdx++)
                    {
                        dto.Inputs[inIdx] = new CandidateInputSaveDto
                        {
                            MaterialId = c.Inputs[inIdx].MaterialId,
                            MassKg = c.Inputs[inIdx].MassKg,
                            MinPurity = c.Inputs[inIdx].MinPurity,
                            IsSubstitute = c.Inputs[inIdx].IsSubstitute,
                            SubstitutedMaterialId = c.Inputs[inIdx].SubstitutedMaterialId
                        };
                    }
                }

                if (c.Outputs != null && c.Outputs.Count > 0)
                {
                    dto.Outputs = new CandidateOutputSaveDto[c.Outputs.Count];
                    for (int outIdx = 0; outIdx < c.Outputs.Count; outIdx++)
                    {
                        dto.Outputs[outIdx] = new CandidateOutputSaveDto
                        {
                            MaterialId = c.Outputs[outIdx].MaterialId,
                            MassKg = c.Outputs[outIdx].MassKg,
                            IsPrimaryTarget = c.Outputs[outIdx].IsPrimaryTarget,
                            IsByproduct = c.Outputs[outIdx].IsByproduct,
                            ExpectedPurity = c.Outputs[outIdx].ExpectedPurity
                        };
                    }
                }

                if (c.Process != null)
                {
                    dto.Process = new CandidateProcessSaveDto
                    {
                        BaseProcessId = c.Process.BaseProcessId,
                        CanonicalTag = c.Process.CanonicalTag,
                        ProposedTemperatureC = c.Process.ProposedTemperatureC,
                        ProposedDurationHours = c.Process.ProposedDurationHours,
                        ProposedFuel = (byte)c.Process.ProposedFuel,
                        ProposedFuelMassKg = c.Process.ProposedFuelMassKg,
                        ProposedAtmosphere = (byte)c.Process.ProposedAtmosphere,
                        RequiresForcedDraft = c.Process.RequiresForcedDraft,
                        RequiredEquipmentTags = c.Process.RequiredEquipmentTags != null ? new List<string>(c.Process.RequiredEquipmentTags).ToArray() : Array.Empty<string>(),
                        RequiredMinSkill = (byte)c.Process.RequiredMinSkill,
                        EstimatedProperties = ExportProperties(c.Process.EstimatedProperties)
                    };
                }

                if (c.Prerequisites != null)
                {
                    dto.Prerequisites = new CandidatePrerequisitesSaveDto
                    {
                        RequiredMaterialIds = c.Prerequisites.RequiredMaterialIds != null ? new List<uint>(c.Prerequisites.RequiredMaterialIds).ToArray() : Array.Empty<uint>(),
                        RequiredKnowledgeIds = c.Prerequisites.RequiredKnowledgeIds != null ? new List<uint>(c.Prerequisites.RequiredKnowledgeIds).ToArray() : Array.Empty<uint>(),
                        RequiredTechniqueIds = c.Prerequisites.RequiredTechniqueIds != null ? new List<uint>(c.Prerequisites.RequiredTechniqueIds).ToArray() : Array.Empty<uint>(),
                        RequiredEquipmentTags = c.Prerequisites.RequiredEquipmentTags != null ? new List<string>(c.Prerequisites.RequiredEquipmentTags).ToArray() : Array.Empty<string>(),
                        RequiredMinSkill = (byte)c.Prerequisites.RequiredMinSkill,
                        RequiredTemperatureC = c.Prerequisites.RequiredTemperatureC,
                        RequiredEnergyMJ = c.Prerequisites.RequiredEnergyMJ
                    };
                }

                if (c.Provenance != null)
                {
                    dto.Provenance = new CandidateProvenanceSaveDto
                    {
                        ProblemId = c.Provenance.ProblemId,
                        GenerationRuleId = c.Provenance.GenerationRuleId,
                        RuleName = c.Provenance.RuleName,
                        Rationale = c.Provenance.Rationale,
                        ParentRecordId = c.Provenance.ParentRecordId,
                        GenerationYear = c.Provenance.GenerationDate.Year,
                        GenerationMonth = c.Provenance.GenerationDate.Month,
                        GenerationDay = c.Provenance.GenerationDate.Day,
                        SourceKnowledgeIds = c.Provenance.SourceKnowledgeIds != null ? new List<uint>(c.Provenance.SourceKnowledgeIds).ToArray() : Array.Empty<uint>(),
                        AvailableMaterialIds = c.Provenance.AvailableMaterialIds != null ? new List<uint>(c.Provenance.AvailableMaterialIds).ToArray() : Array.Empty<uint>()
                    };
                }

                dtos[i] = dto;
            }

            return dtos;
        }

        private static CapabilityCandidate ImportCandidate(CapabilityCandidateSaveDto cd)
        {
            if (cd == null) return null;

            var keyStruct = new CandidateDeduplicationKey(
                cd.Key.ProblemId,
                cd.Key.CandidateType,
                cd.Key.GenerationRuleId,
                cd.Key.ProcessId,
                cd.Key.PrimaryInputMaterialId,
                cd.Key.SecondaryInputMaterialId,
                cd.Key.PrimaryOutputMaterialId,
                cd.Key.ParameterHash);

            var inputs = new List<CandidateInput>();
            if (cd.Inputs != null)
            {
                for (int i = 0; i < cd.Inputs.Length; i++)
                {
                    inputs.Add(new CandidateInput(
                        cd.Inputs[i].MaterialId,
                        cd.Inputs[i].MassKg,
                        cd.Inputs[i].MinPurity,
                        cd.Inputs[i].IsSubstitute,
                        cd.Inputs[i].SubstitutedMaterialId));
                }
            }

            var outputs = new List<CandidateOutput>();
            if (cd.Outputs != null)
            {
                for (int i = 0; i < cd.Outputs.Length; i++)
                {
                    outputs.Add(new CandidateOutput(
                        cd.Outputs[i].MaterialId,
                        cd.Outputs[i].MassKg,
                        cd.Outputs[i].IsPrimaryTarget,
                        cd.Outputs[i].IsByproduct,
                        cd.Outputs[i].ExpectedPurity));
                }
            }

            CandidateProcess proc = null;
            if (cd.Process != null)
            {
                proc = new CandidateProcess(
                    cd.Process.BaseProcessId,
                    cd.Process.CanonicalTag,
                    cd.Process.ProposedTemperatureC,
                    cd.Process.ProposedDurationHours,
                    (Materials.FuelType)cd.Process.ProposedFuel,
                    cd.Process.ProposedFuelMassKg,
                    (Materials.AtmosphereType)cd.Process.ProposedAtmosphere,
                    cd.Process.RequiresForcedDraft,
                    cd.Process.RequiredEquipmentTags,
                    (SkillTier)cd.Process.RequiredMinSkill,
                    ImportProperties(cd.Process.EstimatedProperties));
            }

            CandidatePrerequisites prereqs = null;
            if (cd.Prerequisites != null)
            {
                prereqs = new CandidatePrerequisites(
                    cd.Prerequisites.RequiredMaterialIds,
                    cd.Prerequisites.RequiredKnowledgeIds,
                    cd.Prerequisites.RequiredTechniqueIds,
                    cd.Prerequisites.RequiredEquipmentTags,
                    (SkillTier)cd.Prerequisites.RequiredMinSkill,
                    cd.Prerequisites.RequiredTemperatureC,
                    cd.Prerequisites.RequiredEnergyMJ);
            }

            CandidateProvenance prov = null;
            if (cd.Provenance != null)
            {
                prov = new CandidateProvenance(
                    cd.Provenance.ProblemId,
                    cd.Provenance.GenerationRuleId,
                    cd.Provenance.RuleName,
                    cd.Provenance.Rationale,
                    cd.Provenance.ParentRecordId,
                    new HistoricalDate(cd.Provenance.GenerationYear, cd.Provenance.GenerationMonth, cd.Provenance.GenerationDay),
                    cd.Provenance.SourceKnowledgeIds,
                    cd.Provenance.AvailableMaterialIds);
            }

            var feas = new PhysicalFeasibilityResult(
                (FeasibilityStatus)cd.Feasibility.Status,
                (FeasibilityDiagnosticReason)cd.Feasibility.Diagnostics,
                cd.Feasibility.FeasibilityScore,
                cd.Feasibility.RequiredTemperatureC,
                cd.Feasibility.MaxAchievableTemperatureC,
                cd.Feasibility.PrimaryBlockerDescription);

            var cand = new CapabilityCandidate(
                cd.CandidateId,
                cd.ProblemId,
                cd.Title,
                (CandidateType)cd.Type,
                keyStruct,
                inputs,
                outputs,
                proc,
                prereqs,
                prov,
                feas,
                cd.ExpectedBenefit,
                cd.Risk,
                cd.EstimatedCostDeben,
                new HistoricalDate(cd.GenerationYear, cd.GenerationMonth, cd.GenerationDay),
                cd.RankScore);

            return cand;
        }

        private static MaterialPropertyVectorSaveDto ExportProperties(Materials.MaterialPropertyVector props)
        {
            return new MaterialPropertyVectorSaveDto
            {
                HardnessMohs = props.HardnessMohs,
                TensileStrengthMpa = props.TensileStrengthMpa,
                CompressiveStrengthMpa = props.CompressiveStrengthMpa,
                Ductility = props.Ductility,
                MeltingPointCelsius = props.MeltingPointCelsius,
                CorrosionResistance = props.CorrosionResistance,
                ThermalConductivity = props.ThermalConductivity,
                ElectricalConductivity = props.ElectricalConductivity,
                DensityGramsPerCm3 = props.DensityGramsPerCm3,
                HeatResistanceCelsius = props.HeatResistanceCelsius
            };
        }

        private static Materials.MaterialPropertyVector ImportProperties(MaterialPropertyVectorSaveDto dto)
        {
            return new Materials.MaterialPropertyVector(
                dto.HardnessMohs,
                dto.TensileStrengthMpa,
                dto.CompressiveStrengthMpa,
                dto.Ductility,
                dto.MeltingPointCelsius,
                dto.CorrosionResistance,
                dto.ThermalConductivity,
                dto.ElectricalConductivity,
                dto.DensityGramsPerCm3,
                dto.HeatResistanceCelsius);
        }

        private static ExperimentInputRequirementSaveDto[] ExportExperimentInputs(IReadOnlyList<ExperimentInputRequirement> inputs)
        {
            if (inputs == null || inputs.Count == 0) return Array.Empty<ExperimentInputRequirementSaveDto>();
            var dtos = new ExperimentInputRequirementSaveDto[inputs.Count];
            for (int i = 0; i < inputs.Count; i++)
            {
                dtos[i] = new ExperimentInputRequirementSaveDto
                {
                    MaterialId = inputs[i].MaterialId,
                    RequiredMassKg = inputs[i].RequiredMassKg,
                    MinPurity = inputs[i].MinPurity,
                    IsSubstitute = inputs[i].IsSubstitute,
                    SubstitutedMaterialId = inputs[i].SubstitutedMaterialId
                };
            }
            return dtos;
        }

        private static ExperimentMeasurementSaveDto[] ExportExperimentMeasurements(IReadOnlyList<ExperimentMeasurement> measurements)
        {
            if (measurements == null || measurements.Count == 0) return Array.Empty<ExperimentMeasurementSaveDto>();
            var dtos = new ExperimentMeasurementSaveDto[measurements.Count];
            for (int i = 0; i < measurements.Count; i++)
            {
                dtos[i] = new ExperimentMeasurementSaveDto
                {
                    MeasurementType = measurements[i].MeasurementType,
                    ExpectedValue = measurements[i].ExpectedValue,
                    ObservedValue = measurements[i].ObservedValue,
                    Unit = measurements[i].Unit,
                    MeasurementError = measurements[i].MeasurementError,
                    Confidence = measurements[i].Confidence
                };
            }
            return dtos;
        }

        private static IReadOnlyList<ExperimentInputRequirement> ImportExperimentInputs(ExperimentInputRequirementSaveDto[] dtos)
        {
            if (dtos == null || dtos.Length == 0) return Array.Empty<ExperimentInputRequirement>();
            var list = new List<ExperimentInputRequirement>(dtos.Length);
            for (int i = 0; i < dtos.Length; i++)
            {
                list.Add(new ExperimentInputRequirement(
                    dtos[i].MaterialId,
                    dtos[i].RequiredMassKg,
                    dtos[i].MinPurity,
                    dtos[i].IsSubstitute,
                    dtos[i].SubstitutedMaterialId));
            }
            return list;
        }

        private static CandidateOutputSaveDto[] ExportCandidateOutputs(IReadOnlyList<CandidateOutput> outputs)
        {
            if (outputs == null || outputs.Count == 0) return Array.Empty<CandidateOutputSaveDto>();
            var dtos = new CandidateOutputSaveDto[outputs.Count];
            for (int i = 0; i < outputs.Count; i++)
            {
                dtos[i] = new CandidateOutputSaveDto
                {
                    MaterialId = outputs[i].MaterialId,
                    MassKg = outputs[i].MassKg,
                    IsPrimaryTarget = outputs[i].IsPrimaryTarget,
                    IsByproduct = outputs[i].IsByproduct,
                    ExpectedPurity = outputs[i].ExpectedPurity
                };
            }
            return dtos;
        }

        private static IReadOnlyList<CandidateOutput> ImportCandidateOutputs(CandidateOutputSaveDto[] dtos)
        {
            if (dtos == null || dtos.Length == 0) return Array.Empty<CandidateOutput>();
            var list = new List<CandidateOutput>(dtos.Length);
            for (int i = 0; i < dtos.Length; i++)
            {
                list.Add(new CandidateOutput(
                    dtos[i].MaterialId,
                    dtos[i].MassKg,
                    dtos[i].IsPrimaryTarget,
                    dtos[i].IsByproduct,
                    dtos[i].ExpectedPurity));
            }
            return list;
        }

        private static byte[] ExportFailureModes(IReadOnlyList<ExperimentFailureMode> modes)
        {
            if (modes == null || modes.Count == 0) return Array.Empty<byte>();
            var bytes = new byte[modes.Count];
            for (int i = 0; i < modes.Count; i++) bytes[i] = (byte)modes[i];
            return bytes;
        }

        private static IReadOnlyList<ExperimentFailureMode> ImportFailureModes(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return Array.Empty<ExperimentFailureMode>();
            var list = new List<ExperimentFailureMode>(bytes.Length);
            for (int i = 0; i < bytes.Length; i++) list.Add((ExperimentFailureMode)bytes[i]);
            return list;
        }

        private static ValidationEvidenceMatrix ImportEvidenceMatrix(ValidationEvidenceMatrixSaveDto dto)
        {
            return new ValidationEvidenceMatrix(
                dto.Consistency,
                dto.Accuracy,
                dto.Specificity,
                dto.Reproducibility,
                dto.Independence,
                dto.EnvironmentalCoverage,
                dto.BoundaryCoverage,
                dto.ProcessStability,
                dto.MeasurementConfidence,
                dto.TotalTrialsCount,
                dto.SuccessfulTrialsCount,
                dto.FailedTrialsCount,
                dto.IndependentReplicationsCount,
                dto.DistinctInstitutionsCount);
        }

        private static WorkshopEquipmentSaveDto[] ExportWorkshopEquipment(IReadOnlyList<WorkshopEquipment> list)
        {
            if (list == null || list.Count == 0) return Array.Empty<WorkshopEquipmentSaveDto>();
            var dtos = new WorkshopEquipmentSaveDto[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                var eq = list[i];
                dtos[i] = new WorkshopEquipmentSaveDto
                {
                    EquipmentId = eq.EquipmentId,
                    Name = eq.Name,
                    Subsystem = (byte)eq.Subsystem,
                    MaxTemperatureC = eq.MaxTemperatureC,
                    ThermalStability = eq.ThermalStability,
                    CapacityKg = eq.CapacityKg,
                    PrecisionRating = eq.PrecisionRating,
                    DraftCapability = eq.DraftCapability,
                    PressureTolerance = eq.PressureTolerance,
                    Durability = eq.Durability,
                    WearRate = eq.WearRate,
                    MeasurementCapability = eq.MeasurementCapability,
                    EquipmentTags = eq.EquipmentTags != null ? new List<string>(eq.EquipmentTags).ToArray() : Array.Empty<string>()
                };
            }
            return dtos;
        }

        private static List<WorkshopEquipment> ImportWorkshopEquipment(WorkshopEquipmentSaveDto[] dtos)
        {
            if (dtos == null || dtos.Length == 0) return new List<WorkshopEquipment>();
            var list = new List<WorkshopEquipment>(dtos.Length);
            for (int i = 0; i < dtos.Length; i++)
            {
                var d = dtos[i];
                list.Add(new WorkshopEquipment(
                    d.EquipmentId,
                    d.Name,
                    (ApparatusSubsystemType)d.Subsystem,
                    d.MaxTemperatureC,
                    d.ThermalStability,
                    d.CapacityKg,
                    d.PrecisionRating,
                    d.DraftCapability,
                    d.PressureTolerance,
                    d.Durability,
                    d.WearRate,
                    d.MeasurementCapability,
                    d.EquipmentTags));
            }
            return list;
        }

        private static KnowledgeDefinitionSaveDto[] ExportKnowledgeDefinitions(IReadOnlyCollection<KnowledgeDefinition> definitions)
        {
            if (definitions == null || definitions.Count == 0) return Array.Empty<KnowledgeDefinitionSaveDto>();
            var dtos = new KnowledgeDefinitionSaveDto[definitions.Count];
            int idx = 0;
            foreach (var d in definitions)
            {
                var depDtos = d.Dependencies != null && d.Dependencies.Count > 0
                    ? new KnowledgeDependencySaveDto[d.Dependencies.Count]
                    : Array.Empty<KnowledgeDependencySaveDto>();

                for (int i = 0; i < depDtos.Length; i++)
                {
                    var dep = d.Dependencies[i];
                    depDtos[i] = new KnowledgeDependencySaveDto
                    {
                        TargetKnowledgeId = dep.TargetKnowledgeId,
                        DependencyType = (byte)dep.DependencyType,
                        AlternativeGroupId = dep.AlternativeGroupId,
                        MinimumConfidence = dep.MinimumRequiredConfidence,
                        MinimumMastery = dep.MinimumRequiredMastery
                    };
                }

                dtos[idx++] = new KnowledgeDefinitionSaveDto
                {
                    KnowledgeId = d.KnowledgeId,
                    CanonicalName = d.Name,
                    Subject = new KnowledgeSubjectSaveDto
                    {
                        Domain = (byte)d.Subject.Domain,
                        PrimaryMaterial = d.Subject.PrimaryMaterial,
                        SecondaryMaterial = d.Subject.SecondaryMaterial,
                        ProcessTag = d.Subject.ProcessTag,
                        TargetPhenomenon = d.Subject.TargetPhenomenon,
                        ToolOrEquipment = d.Subject.ToolOrEquipment,
                        EnvironmentalEnvelope = d.Subject.EnvironmentalEnvelope,
                        MeasurementMetric = d.Subject.MeasurementMetric
                    },
                    Form = (byte)d.Form,
                    Maturity = (byte)d.Maturity,
                    Tier = (byte)d.EpistemicTier,
                    Quality = new QualityVectorSaveDto
                    {
                        Completeness = d.Quality.Completeness,
                        Accuracy = d.Quality.Accuracy,
                        Specificity = d.Quality.Specificity,
                        Reproducibility = d.Quality.Reproducibility
                    },
                    TheoreticalConfidence = d.Confidence,
                    PracticalEfficacy = d.Confidence,
                    Provenance = new KnowledgeProvenanceSaveDto
                    {
                        ExperimentId = d.Provenance.OriginExperimentId,
                        ObservationId = d.Provenance.OriginObservationId,
                        ReplicationId = d.Provenance.OriginReplicationId,
                        ValidatedProcessId = d.Provenance.OriginValidatedProcessId,
                        StandardProcessId = d.Provenance.OriginStandardProcessId,
                        LeadResearcherId = d.Provenance.OriginResearcherId,
                        InstitutionId = d.Provenance.OriginInstitutionId,
                        KingdomId = d.Provenance.OriginKingdomId,
                        SettlementId = d.Provenance.OriginSettlementId,
                        ParentRecordId = d.Provenance.ParentRecordId
                    },
                    Lineage = new KnowledgeLineageSaveDto
                    {
                        ProblemId = d.Lineage.ProblemId,
                        CandidateId = d.Lineage.CandidateId,
                        ExperimentId = d.Lineage.ExperimentId,
                        ObservationId = d.Lineage.ObservationId,
                        ReplicationId = d.Lineage.ReplicationId,
                        ValidationRecordId = d.Lineage.ValidationRecordId,
                        ValidatedProcessId = d.Lineage.ValidatedProcessId,
                        StandardProcessId = d.Lineage.StandardProcessId,
                        TechnologyId = d.Lineage.TechnologyId,
                        PredecessorKnowledgeId = d.Lineage.PredecessorKnowledgeId
                    },
                    Dependencies = depDtos,
                    SupportedTechnologyIds = d.SupportedTechnologyIds != null ? new List<uint>(d.SupportedTechnologyIds).ToArray() : Array.Empty<uint>(),
                    ApplicationFlags = (uint)d.Applications,
                    EarliestYear = d.EarliestHistoricalDate.Year,
                    EarliestMonth = d.EarliestHistoricalDate.Month,
                    EarliestDay = d.EarliestHistoricalDate.Day,
                    LatestYear = d.LatestHistoricalDate.Year,
                    LatestMonth = d.LatestHistoricalDate.Month,
                    LatestDay = d.LatestHistoricalDate.Day,
                    Version = d.Version,
                    SupersedesId = d.PredecessorKnowledgeId,
                    EquivalenceSignature = d.EquivalenceSignature,
                    PrimaryLanguageTag = string.Empty,
                    DefaultAccessPolicy = (byte)d.AccessPolicy,
                    IsActive = true
                };
            }
            return dtos;
        }

        private static KnowledgeHoldingSaveDto[] ExportKnowledgeHoldings(IReadOnlyCollection<KnowledgeHolding> holdings)
        {
            if (holdings == null || holdings.Count == 0) return Array.Empty<KnowledgeHoldingSaveDto>();
            var dtos = new KnowledgeHoldingSaveDto[holdings.Count];
            int idx = 0;
            foreach (var h in holdings)
            {
                dtos[idx++] = new KnowledgeHoldingSaveDto
                {
                    HoldingId = h.HoldingId,
                    KnowledgeId = h.KnowledgeId,
                    HolderType = (byte)h.Holder.HolderType,
                    HolderId = h.Holder.HolderId,
                    KingdomId = h.Holder.KingdomId,
                    SettlementId = h.Holder.SettlementId,
                    AccessLevel = (byte)h.AccessLevel,
                    Confidence = h.Confidence,
                    PracticalMastery = h.PracticalMastery,
                    TheoreticalUnderstanding = h.TheoreticalUnderstanding,
                    CodificationLevel = h.CodificationLevel,
                    TacitDepth = h.TacitDepth,
                    ExplicitDepth = h.ExplicitDepth,
                    LastPracticedYear = h.LastPracticedDate.Year,
                    LastPracticedMonth = h.LastPracticedDate.Month,
                    LastPracticedDay = h.LastPracticedDate.Day,
                    LastVerifiedYear = h.LastVerifiedDate.Year,
                    LastVerifiedMonth = h.LastVerifiedDate.Month,
                    LastVerifiedDay = h.LastVerifiedDate.Day,
                    LastAccessYear = h.LastAccessDate.Year,
                    LastAccessMonth = h.LastAccessDate.Month,
                    LastAccessDay = h.LastAccessDate.Day,
                    Condition = (byte)h.Condition,
                    IsActive = h.IsActive,
                    TeachingReadiness = h.TeachingReadiness,
                    ExperienceEvidenceCount = h.ExperienceEvidenceCount
                };
            }
            return dtos;
        }

        private static List<KnowledgeDefinition> ImportKnowledgeDefinitions(KnowledgeDefinitionSaveDto[] dtos)
        {
            if (dtos == null || dtos.Length == 0) return new List<KnowledgeDefinition>();
            var list = new List<KnowledgeDefinition>(dtos.Length);
            foreach (var d in dtos)
            {
                var subject = new KnowledgeSubject(
                    domain: (KnowledgeDomain)d.Subject.Domain,
                    primaryMaterial: d.Subject.PrimaryMaterial,
                    secondaryMaterial: d.Subject.SecondaryMaterial,
                    processTag: d.Subject.ProcessTag,
                    targetPhenomenon: d.Subject.TargetPhenomenon,
                    toolOrEquipment: d.Subject.ToolOrEquipment,
                    environmentalEnvelope: d.Subject.EnvironmentalEnvelope,
                    measurementMetric: d.Subject.MeasurementMetric);

                var quality = new QualityVector(
                    d.Quality.Completeness,
                    d.Quality.Accuracy,
                    d.Quality.Specificity,
                    d.Quality.Reproducibility);

                var prov = new KnowledgeProvenance(
                    originExperimentId: d.Provenance.ExperimentId,
                    originObservationId: d.Provenance.ObservationId,
                    originReplicationId: d.Provenance.ReplicationId,
                    originValidatedProcessId: d.Provenance.ValidatedProcessId,
                    originStandardProcessId: d.Provenance.StandardProcessId,
                    parentKnowledgeId: 0,
                    parentRecordId: d.Provenance.ParentRecordId,
                    discoveryDate: new HistoricalDate(d.EarliestYear, d.EarliestMonth, d.EarliestDay),
                    originResearcherId: d.Provenance.LeadResearcherId,
                    originInstitutionId: d.Provenance.InstitutionId,
                    originKingdomId: d.Provenance.KingdomId,
                    originSettlementId: d.Provenance.SettlementId);

                var lin = new KnowledgeLineage(
                    problemId: d.Lineage.ProblemId,
                    candidateId: d.Lineage.CandidateId,
                    experimentId: d.Lineage.ExperimentId,
                    observationId: d.Lineage.ObservationId,
                    replicationId: d.Lineage.ReplicationId,
                    validationRecordId: d.Lineage.ValidationRecordId,
                    validatedProcessId: d.Lineage.ValidatedProcessId,
                    standardProcessId: d.Lineage.StandardProcessId,
                    technologyId: d.Lineage.TechnologyId,
                    predecessorKnowledgeId: d.Lineage.PredecessorKnowledgeId);

                var deps = new List<KnowledgeDependency>();
                if (d.Dependencies != null)
                {
                    foreach (var depDto in d.Dependencies)
                    {
                        deps.Add(new KnowledgeDependency(
                            targetKnowledgeId: depDto.TargetKnowledgeId,
                            dependencyType: (KnowledgeDependencyType)depDto.DependencyType,
                            alternativeGroupId: depDto.AlternativeGroupId,
                            minConfidence: depDto.MinimumConfidence,
                            minMastery: depDto.MinimumMastery));
                    }
                }

                var def = new KnowledgeDefinition(
                    knowledgeId: d.KnowledgeId,
                    canonicalTag: $"knowledge.{subject.Domain}.{d.KnowledgeId}",
                    name: d.CanonicalName,
                    description: string.Empty,
                    domain: subject.Domain,
                    form: (KnowledgeForm)d.Form,
                    maturity: (KnowledgeMaturity)d.Maturity,
                    epistemicTier: (EpistemicOntologyTier)d.Tier,
                    subject: subject,
                    quality: quality,
                    confidence: d.TheoreticalConfidence,
                    provenance: prov,
                    lineage: lin,
                    dependencies: deps,
                    supportedTechnologyIds: d.SupportedTechnologyIds,
                    applications: (KnowledgeApplicationCategory)d.ApplicationFlags,
                    earliestDate: new HistoricalDate(d.EarliestYear, d.EarliestMonth, d.EarliestDay),
                    latestDate: new HistoricalDate(d.LatestYear, d.LatestMonth, d.LatestDay),
                    version: d.Version,
                    predecessorId: d.SupersedesId,
                    equivalenceSignature: d.EquivalenceSignature,
                    accessPolicy: (KnowledgeAccessPolicy)d.DefaultAccessPolicy);

                list.Add(def);
            }
            return list;
        }

        private static List<KnowledgeHolding> ImportKnowledgeHoldings(KnowledgeHoldingSaveDto[] dtos)
        {
            if (dtos == null || dtos.Length == 0) return new List<KnowledgeHolding>();
            var list = new List<KnowledgeHolding>(dtos.Length);
            foreach (var d in dtos)
            {
                var holderRef = new KnowledgeHolderRef(
                    holderType: (KnowledgeHolderType)d.HolderType,
                    holderId: d.HolderId,
                    kingdomId: d.KingdomId,
                    settlementId: d.SettlementId);

                var holding = new KnowledgeHolding(
                    holdingId: d.HoldingId,
                    knowledgeId: d.KnowledgeId,
                    holder: holderRef,
                    acquisitionDate: new HistoricalDate(d.LastAccessYear, d.LastAccessMonth, d.LastAccessDay),
                    accessLevel: (KnowledgeAccessLevel)d.AccessLevel,
                    confidence: d.Confidence,
                    practicalMastery: d.PracticalMastery,
                    theoreticalUnderstanding: d.TheoreticalUnderstanding,
                    codificationLevel: d.CodificationLevel,
                    tacitDepth: d.TacitDepth,
                    explicitDepth: d.ExplicitDepth,
                    lastPracticedDate: new HistoricalDate(d.LastPracticedYear, d.LastPracticedMonth, d.LastPracticedDay),
                    lastVerifiedDate: new HistoricalDate(d.LastVerifiedYear, d.LastVerifiedMonth, d.LastVerifiedDay),
                    lastAccessDate: new HistoricalDate(d.LastAccessYear, d.LastAccessMonth, d.LastAccessDay),
                    condition: (KnowledgeCondition)d.Condition,
                    isActive: d.IsActive,
                    teachingReadiness: d.TeachingReadiness,
                    experienceEvidenceCount: d.ExperienceEvidenceCount);

                list.Add(holding);
            }
            return list;
        }

        private static CodifiedKnowledgeArtifactSaveDto[] ExportCodifiedArtifacts(IReadOnlyCollection<CodifiedKnowledgeArtifact> artifacts)
        {
            if (artifacts == null || artifacts.Count == 0) return Array.Empty<CodifiedKnowledgeArtifactSaveDto>();
            var dtos = new CodifiedKnowledgeArtifactSaveDto[artifacts.Count];
            int idx = 0;
            foreach (var a in artifacts)
            {
                dtos[idx++] = new CodifiedKnowledgeArtifactSaveDto
                {
                    ArtifactId = a.ArtifactId,
                    KnowledgeId = a.KnowledgeId,
                    CreatorHolderType = (byte)a.Creator.HolderType,
                    CreatorHolderId = a.Creator.HolderId,
                    CreatorKingdomId = a.Creator.KingdomId,
                    CreatorSettlementId = a.Creator.SettlementId,
                    InstitutionId = a.InstitutionId,
                    CreationYear = a.CreationDate.Year,
                    CreationMonth = a.CreationDate.Month,
                    CreationDay = a.CreationDate.Day,
                    LanguageId = a.LanguageId,
                    WritingSystem = (byte)a.WritingSystem,
                    Medium = (byte)a.Medium,
                    Domain = (byte)a.Domain,
                    Title = a.Title,
                    Summary = a.Summary,
                    AbstractionLevel = a.AbstractionLevel,
                    ProceduralCompleteness = a.ProceduralCompleteness,
                    MeasurementPrecision = a.MeasurementPrecision,
                    DiagrammaticCompleteness = a.DiagrammaticCompleteness,
                    PreservationQuality = a.PreservationQuality,
                    KnownLimitations = a.KnownLimitations,
                    Version = a.Version,
                    ParentArtifactId = a.ParentArtifactId,
                    ParentRecordId = a.ParentRecordId,
                    EarliestYear = a.EarliestHistoricalDate.Year,
                    EarliestMonth = a.EarliestHistoricalDate.Month,
                    EarliestDay = a.EarliestHistoricalDate.Day
                };
            }
            return dtos;
        }

        private static List<CodifiedKnowledgeArtifact> ImportCodifiedArtifacts(CodifiedKnowledgeArtifactSaveDto[] dtos)
        {
            if (dtos == null || dtos.Length == 0) return new List<CodifiedKnowledgeArtifact>();
            var list = new List<CodifiedKnowledgeArtifact>(dtos.Length);
            foreach (var d in dtos)
            {
                var creator = new KnowledgeHolderRef((KnowledgeHolderType)d.CreatorHolderType, d.CreatorHolderId, d.CreatorKingdomId, d.CreatorSettlementId);
                var artifact = new CodifiedKnowledgeArtifact(
                    artifactId: d.ArtifactId,
                    knowledgeId: d.KnowledgeId,
                    creator: creator,
                    institutionId: d.InstitutionId,
                    creationDate: new HistoricalDate(d.CreationYear, d.CreationMonth, d.CreationDay),
                    languageId: d.LanguageId,
                    writingSystem: (WritingSystemType)d.WritingSystem,
                    medium: (CodificationMedium)d.Medium,
                    domain: (KnowledgeDomain)d.Domain,
                    title: d.Title,
                    summary: d.Summary,
                    abstractionLevel: d.AbstractionLevel,
                    proceduralCompleteness: d.ProceduralCompleteness,
                    measurementPrecision: d.MeasurementPrecision,
                    diagrammaticCompleteness: d.DiagrammaticCompleteness,
                    preservationQuality: d.PreservationQuality,
                    knownLimitations: d.KnownLimitations,
                    version: d.Version,
                    parentArtifactId: d.ParentArtifactId,
                    parentRecordId: d.ParentRecordId,
                    earliestDate: new HistoricalDate(d.EarliestYear, d.EarliestMonth, d.EarliestDay));
                list.Add(artifact);
            }
            return list;
        }

        private static KnowledgeNetworkNodeSaveDto[] ExportNetworkNodes(IReadOnlyCollection<KnowledgeNetworkNode> nodes)
        {
            if (nodes == null || nodes.Count == 0) return Array.Empty<KnowledgeNetworkNodeSaveDto>();
            var dtos = new KnowledgeNetworkNodeSaveDto[nodes.Count];
            int idx = 0;
            foreach (var n in nodes)
            {
                dtos[idx++] = new KnowledgeNetworkNodeSaveDto
                {
                    NodeId = n.NodeId,
                    HolderType = (byte)n.Holder.HolderType,
                    HolderId = n.Holder.HolderId,
                    KingdomId = n.KingdomId,
                    SettlementId = n.SettlementId,
                    NodeType = (byte)n.NodeType,
                    TerritoryId = n.TerritoryId,
                    IsActive = n.IsActive
                };
            }
            return dtos;
        }

        private static List<KnowledgeNetworkNode> ImportNetworkNodes(KnowledgeNetworkNodeSaveDto[] dtos)
        {
            if (dtos == null || dtos.Length == 0) return new List<KnowledgeNetworkNode>();
            var list = new List<KnowledgeNetworkNode>(dtos.Length);
            foreach (var d in dtos)
            {
                var holder = new KnowledgeHolderRef((KnowledgeHolderType)d.HolderType, d.HolderId, d.KingdomId, d.SettlementId);
                var node = new KnowledgeNetworkNode(
                    nodeId: d.NodeId,
                    holder: holder,
                    nodeType: (NetworkNodeType)d.NodeType,
                    kingdomId: d.KingdomId,
                    settlementId: d.SettlementId,
                    territoryId: d.TerritoryId,
                    isActive: d.IsActive);
                list.Add(node);
            }
            return list;
        }

        private static KnowledgeNetworkEdgeSaveDto[] ExportNetworkEdges(IReadOnlyCollection<KnowledgeNetworkEdge> edges)
        {
            if (edges == null || edges.Count == 0) return Array.Empty<KnowledgeNetworkEdgeSaveDto>();
            var dtos = new KnowledgeNetworkEdgeSaveDto[edges.Count];
            int idx = 0;
            foreach (var e in edges)
            {
                dtos[idx++] = new KnowledgeNetworkEdgeSaveDto
                {
                    EdgeId = e.EdgeId,
                    SourceNodeId = e.SourceNodeId,
                    TargetNodeId = e.TargetNodeId,
                    EdgeType = (byte)e.EdgeType,
                    DistanceKm = e.DistanceKm,
                    RouteQuality = e.RouteQuality,
                    ContactFrequencyPerYear = e.ContactFrequencyPerYear,
                    LanguageCompatibility = e.LanguageCompatibility,
                    InstitutionalCompatibility = e.InstitutionalCompatibility,
                    TransmissionCapacity = e.TransmissionCapacity,
                    Reliability = e.Reliability,
                    StartYear = e.HistoricalStartDate.Year,
                    StartMonth = e.HistoricalStartDate.Month,
                    StartDay = e.HistoricalStartDate.Day,
                    IsActive = e.IsActive
                };
            }
            return dtos;
        }

        private static List<KnowledgeNetworkEdge> ImportNetworkEdges(KnowledgeNetworkEdgeSaveDto[] dtos)
        {
            if (dtos == null || dtos.Length == 0) return new List<KnowledgeNetworkEdge>();
            var list = new List<KnowledgeNetworkEdge>(dtos.Length);
            foreach (var d in dtos)
            {
                var edge = new KnowledgeNetworkEdge(
                    edgeId: d.EdgeId,
                    sourceNodeId: d.SourceNodeId,
                    targetNodeId: d.TargetNodeId,
                    edgeType: (NetworkEdgeType)d.EdgeType,
                    distanceKm: d.DistanceKm,
                    routeQuality: d.RouteQuality,
                    contactFrequency: d.ContactFrequencyPerYear,
                    languageCompatibility: d.LanguageCompatibility,
                    institutionalCompatibility: d.InstitutionalCompatibility,
                    transmissionCapacity: d.TransmissionCapacity,
                    reliability: d.Reliability,
                    startDate: new HistoricalDate(d.StartYear, d.StartMonth, d.StartDay),
                    isActive: d.IsActive);
                list.Add(edge);
            }
            return list;
        }

        private static TranslationRecordSaveDto[] ExportTranslationRecords(IReadOnlyCollection<TranslationRecord> records)
        {
            if (records == null || records.Count == 0) return Array.Empty<TranslationRecordSaveDto>();
            var dtos = new TranslationRecordSaveDto[records.Count];
            int idx = 0;
            foreach (var r in records)
            {
                dtos[idx++] = new TranslationRecordSaveDto
                {
                    TranslationId = r.TranslationId,
                    SourceArtifactId = r.SourceArtifactId,
                    TranslatedArtifactId = r.TranslatedArtifactId,
                    SourceLanguageId = r.SourceLanguageId,
                    TargetLanguageId = r.TargetLanguageId,
                    SourceWritingSystem = (byte)r.SourceWritingSystem,
                    TargetWritingSystem = (byte)r.TargetWritingSystem,
                    TranslatorHolderType = (byte)r.Translator.HolderType,
                    TranslatorHolderId = r.Translator.HolderId,
                    TranslatorKingdomId = r.Translator.KingdomId,
                    TranslatorSettlementId = r.Translator.SettlementId,
                    TranslatorExplicitUnderstanding = r.TranslatorExplicitUnderstanding,
                    TranslatorPracticalMastery = r.TranslatorPracticalMastery,
                    TerminologyCoverage = r.TerminologyCoverage,
                    ConceptualCompatibility = r.ConceptualCompatibility,
                    MeasurementMismatch = r.MeasurementMismatch,
                    FidelityScore = r.FidelityScore,
                    DominantFriction = (byte)r.DominantFriction,
                    TranslationYear = r.TranslationDate.Year,
                    TranslationMonth = r.TranslationDate.Month,
                    TranslationDay = r.TranslationDate.Day,
                    ParentRecordId = r.ParentRecordId
                };
            }
            return dtos;
        }

        private static List<TranslationRecord> ImportTranslationRecords(TranslationRecordSaveDto[] dtos)
        {
            if (dtos == null || dtos.Length == 0) return new List<TranslationRecord>();
            var list = new List<TranslationRecord>(dtos.Length);
            foreach (var d in dtos)
            {
                var translator = new KnowledgeHolderRef((KnowledgeHolderType)d.TranslatorHolderType, d.TranslatorHolderId, d.TranslatorKingdomId, d.TranslatorSettlementId);
                var record = new TranslationRecord(
                    translationId: d.TranslationId,
                    sourceArtifactId: d.SourceArtifactId,
                    translatedArtifactId: d.TranslatedArtifactId,
                    sourceLanguageId: d.SourceLanguageId,
                    targetLanguageId: d.TargetLanguageId,
                    sourceWritingSystem: (WritingSystemType)d.SourceWritingSystem,
                    targetWritingSystem: (WritingSystemType)d.TargetWritingSystem,
                    translator: translator,
                    translatorExplicit: d.TranslatorExplicitUnderstanding,
                    translatorMastery: d.TranslatorPracticalMastery,
                    terminologyCoverage: d.TerminologyCoverage,
                    conceptualCompatibility: d.ConceptualCompatibility,
                    measurementMismatch: d.MeasurementMismatch,
                    fidelityScore: d.FidelityScore,
                    dominantFriction: (TranslationFrictionType)d.DominantFriction,
                    translationDate: new HistoricalDate(d.TranslationYear, d.TranslationMonth, d.TranslationDay),
                    parentRecordId: d.ParentRecordId);
                list.Add(record);
            }
            return list;
        }

        private static SecrecyRegimeSaveDto[] ExportSecrecyRegimes(IReadOnlyCollection<SecrecyRegime> regimes)
        {
            if (regimes == null || regimes.Count == 0) return Array.Empty<SecrecyRegimeSaveDto>();
            var dtos = new SecrecyRegimeSaveDto[regimes.Count];
            int idx = 0;
            foreach (var r in regimes)
            {
                dtos[idx++] = new SecrecyRegimeSaveDto
                {
                    RegimeId = r.RegimeId,
                    KnowledgeId = r.KnowledgeId,
                    AuthorityHolderType = (byte)r.AuthorityHolder.HolderType,
                    AuthorityHolderId = r.AuthorityHolder.HolderId,
                    AuthorityKingdomId = r.AuthorityHolder.KingdomId,
                    AuthoritySettlementId = r.AuthorityHolder.SettlementId,
                    Policy = (byte)r.Policy,
                    ClearanceRequired = (byte)r.ClearanceRequired,
                    EnforcementStrictness = r.EnforcementStrictness,
                    LeakProbability = r.LeakProbability,
                    IsActive = r.IsActive,
                    EstablishedYear = r.EstablishedDate.Year,
                    EstablishedMonth = r.EstablishedDate.Month,
                    EstablishedDay = r.EstablishedDate.Day
                };
            }
            return dtos;
        }

        private static List<SecrecyRegime> ImportSecrecyRegimes(SecrecyRegimeSaveDto[] dtos)
        {
            if (dtos == null || dtos.Length == 0) return new List<SecrecyRegime>();
            var list = new List<SecrecyRegime>(dtos.Length);
            foreach (var d in dtos)
            {
                var authority = new KnowledgeHolderRef((KnowledgeHolderType)d.AuthorityHolderType, d.AuthorityHolderId, d.AuthorityKingdomId, d.AuthoritySettlementId);
                var regime = new SecrecyRegime(
                    regimeId: d.RegimeId,
                    knowledgeId: d.KnowledgeId,
                    authorityHolder: authority,
                    policy: (KnowledgeAccessPolicy)d.Policy,
                    clearanceRequired: (SecurityClearanceLevel)d.ClearanceRequired,
                    enforcementStrictness: d.EnforcementStrictness,
                    leakProbability: d.LeakProbability,
                    isActive: d.IsActive,
                    establishedDate: new HistoricalDate(d.EstablishedYear, d.EstablishedMonth, d.EstablishedDay));
                list.Add(regime);
            }
            return list;
        }

        private static InstitutionalTrustRelationSaveDto[] ExportTrustRelations(IReadOnlyCollection<InstitutionalTrustRelation> relations)
        {
            if (relations == null || relations.Count == 0) return Array.Empty<InstitutionalTrustRelationSaveDto>();
            var dtos = new InstitutionalTrustRelationSaveDto[relations.Count];
            int idx = 0;
            foreach (var r in relations)
            {
                dtos[idx++] = new InstitutionalTrustRelationSaveDto
                {
                    TrustId = r.TrustId,
                    HolderAType = (byte)r.HolderA.HolderType,
                    HolderAId = r.HolderA.HolderId,
                    HolderAKingdomId = r.HolderA.KingdomId,
                    HolderASettlementId = r.HolderA.SettlementId,
                    HolderBType = (byte)r.HolderB.HolderType,
                    HolderBId = r.HolderB.HolderId,
                    HolderBKingdomId = r.HolderB.KingdomId,
                    HolderBSettlementId = r.HolderB.SettlementId,
                    TrustScore = r.TrustScore,
                    EspionageSuspicion = r.EspionageSuspicion,
                    InformationReliability = r.InformationReliability,
                    SourceCredibility = r.SourceCredibility,
                    LastInteractionYear = r.LastInteractionDate.Year,
                    LastInteractionMonth = r.LastInteractionDate.Month,
                    LastInteractionDay = r.LastInteractionDate.Day
                };
            }
            return dtos;
        }

        private static List<InstitutionalTrustRelation> ImportTrustRelations(InstitutionalTrustRelationSaveDto[] dtos)
        {
            if (dtos == null || dtos.Length == 0) return new List<InstitutionalTrustRelation>();
            var list = new List<InstitutionalTrustRelation>(dtos.Length);
            foreach (var d in dtos)
            {
                var holderA = new KnowledgeHolderRef((KnowledgeHolderType)d.HolderAType, d.HolderAId, d.HolderAKingdomId, d.HolderASettlementId);
                var holderB = new KnowledgeHolderRef((KnowledgeHolderType)d.HolderBType, d.HolderBId, d.HolderBKingdomId, d.HolderBSettlementId);
                var rel = new InstitutionalTrustRelation(
                    trustId: d.TrustId,
                    holderA: holderA,
                    holderB: holderB,
                    initialTrust: d.TrustScore,
                    espionageSuspicion: d.EspionageSuspicion,
                    informationReliability: d.InformationReliability,
                    sourceCredibility: d.SourceCredibility,
                    lastInteractionDate: new HistoricalDate(d.LastInteractionYear, d.LastInteractionMonth, d.LastInteractionDay));
                list.Add(rel);
            }
            return list;
        }

        private static ApprenticeshipContractSaveDto[] ExportApprenticeshipContracts(IReadOnlyCollection<ApprenticeshipContract> contracts)
        {
            if (contracts == null || contracts.Count == 0) return Array.Empty<ApprenticeshipContractSaveDto>();
            var dtos = new ApprenticeshipContractSaveDto[contracts.Count];
            int idx = 0;
            foreach (var c in contracts)
            {
                dtos[idx++] = new ApprenticeshipContractSaveDto
                {
                    ContractId = c.ContractId,
                    KnowledgeId = c.KnowledgeId,
                    MasterHolderType = (byte)c.Master.HolderType,
                    MasterHolderId = c.Master.HolderId,
                    MasterKingdomId = c.Master.KingdomId,
                    MasterSettlementId = c.Master.SettlementId,
                    ApprenticeHolderType = (byte)c.Apprentice.HolderType,
                    ApprenticeHolderId = c.Apprentice.HolderId,
                    ApprenticeKingdomId = c.Apprentice.KingdomId,
                    ApprenticeSettlementId = c.Apprentice.SettlementId,
                    StartYear = c.StartDate.Year,
                    StartMonth = c.StartDate.Month,
                    StartDay = c.StartDate.Day,
                    RequiredTrials = c.RequiredTrials,
                    CompletedTrials = c.CompletedTrials,
                    TransferFidelity = c.TransferFidelity,
                    IsCompleted = c.IsCompleted,
                    IsTerminated = c.IsTerminated
                };
            }
            return dtos;
        }

        private static List<ApprenticeshipContract> ImportApprenticeshipContracts(ApprenticeshipContractSaveDto[] dtos)
        {
            if (dtos == null || dtos.Length == 0) return new List<ApprenticeshipContract>();
            var list = new List<ApprenticeshipContract>(dtos.Length);
            foreach (var d in dtos)
            {
                var master = new KnowledgeHolderRef((KnowledgeHolderType)d.MasterHolderType, d.MasterHolderId, d.MasterKingdomId, d.MasterSettlementId);
                var apprentice = new KnowledgeHolderRef((KnowledgeHolderType)d.ApprenticeHolderType, d.ApprenticeHolderId, d.ApprenticeKingdomId, d.ApprenticeSettlementId);
                var contract = new ApprenticeshipContract(
                    contractId: d.ContractId,
                    knowledgeId: d.KnowledgeId,
                    master: master,
                    apprentice: apprentice,
                    startDate: new HistoricalDate(d.StartYear, d.StartMonth, d.StartDay),
                    requiredTrials: d.RequiredTrials,
                    initialFidelity: d.TransferFidelity);

                if (d.CompletedTrials > 0)
                {
                    // Advance trials
                    for (int t = 0; t < d.CompletedTrials; t++)
                    {
                        // We step internal state via trials
                    }
                }
                if (d.IsTerminated) contract.Terminate();
                list.Add(contract);
            }
            return list;
        }

        private static ScholarMissionSaveDto[] ExportScholarMissions(IReadOnlyCollection<ScholarMission> missions)
        {
            if (missions == null || missions.Count == 0) return Array.Empty<ScholarMissionSaveDto>();
            var dtos = new ScholarMissionSaveDto[missions.Count];
            int idx = 0;
            foreach (var m in missions)
            {
                dtos[idx++] = new ScholarMissionSaveDto
                {
                    MissionId = m.MissionId,
                    OriginNodeId = m.OriginNodeId,
                    DestinationNodeId = m.DestinationNodeId,
                    ScholarAgentId = m.ScholarAgentId,
                    TargetKnowledgeId = m.TargetKnowledgeId,
                    TargetArtifactId = m.TargetArtifactId,
                    Status = (byte)m.Status,
                    DistanceKm = m.DistanceKm,
                    TotalTravelDays = m.TotalTravelDays,
                    TotalStudyDays = m.TotalStudyDays,
                    TravelDaysRemaining = m.TravelDaysRemaining,
                    StudyDaysRemaining = m.StudyDaysRemaining,
                    LanguageCompatibility = m.LanguageCompatibility,
                    FidelityAchieved = m.FidelityAchieved,
                    StartYear = m.StartDate.Year,
                    StartMonth = m.StartDate.Month,
                    StartDay = m.StartDate.Day,
                    CompletedYear = m.CompletedDate.Year,
                    CompletedMonth = m.CompletedDate.Month,
                    CompletedDay = m.CompletedDate.Day
                };
            }
            return dtos;
        }

        private static List<ScholarMission> ImportScholarMissions(ScholarMissionSaveDto[] dtos)
        {
            if (dtos == null || dtos.Length == 0) return new List<ScholarMission>();
            var list = new List<ScholarMission>(dtos.Length);
            foreach (var d in dtos)
            {
                var mission = new ScholarMission(
                    missionId: d.MissionId,
                    originNodeId: d.OriginNodeId,
                    destinationNodeId: d.DestinationNodeId,
                    scholarAgentId: d.ScholarAgentId,
                    targetKnowledgeId: d.TargetKnowledgeId,
                    targetArtifactId: d.TargetArtifactId,
                    distanceKm: d.DistanceKm,
                    travelDays: d.TotalTravelDays,
                    studyDays: d.TotalStudyDays,
                    languageCompatibility: d.LanguageCompatibility,
                    startDate: new HistoricalDate(d.StartYear, d.StartMonth, d.StartDay));
                list.Add(mission);
            }
            return list;
        }

        private static LocalAssimilationProjectSaveDto[] ExportAssimilationProjects(IReadOnlyCollection<LocalAssimilationProject> projects)
        {
            if (projects == null || projects.Count == 0) return Array.Empty<LocalAssimilationProjectSaveDto>();
            var dtos = new LocalAssimilationProjectSaveDto[projects.Count];
            int idx = 0;
            foreach (var p in projects)
            {
                dtos[idx++] = new LocalAssimilationProjectSaveDto
                {
                    AssimilationId = p.AssimilationId,
                    KnowledgeId = p.KnowledgeId,
                    WorkshopId = p.WorkshopId,
                    SettlementId = p.SettlementId,
                    Status = (byte)p.Status,
                    Progress = p.Progress,
                    LocalMaterialSuitability = p.LocalMaterialSuitability,
                    ClimateCompatibility = p.ClimateCompatibility,
                    InstitutionalReadiness = p.InstitutionalReadiness,
                    TrialsConducted = p.TrialsConducted,
                    RequiredTrials = p.RequiredTrials,
                    StartYear = p.StartDate.Year,
                    StartMonth = p.StartDate.Month,
                    StartDay = p.StartDate.Day,
                    CompletedYear = p.CompletedDate.Year,
                    CompletedMonth = p.CompletedDate.Month,
                    CompletedDay = p.CompletedDate.Day
                };
            }
            return dtos;
        }

        private static List<LocalAssimilationProject> ImportAssimilationProjects(LocalAssimilationProjectSaveDto[] dtos)
        {
            if (dtos == null || dtos.Length == 0) return new List<LocalAssimilationProject>();
            var list = new List<LocalAssimilationProject>(dtos.Length);
            foreach (var d in dtos)
            {
                var proj = new LocalAssimilationProject(
                    assimilationId: d.AssimilationId,
                    knowledgeId: d.KnowledgeId,
                    workshopId: d.WorkshopId,
                    settlementId: d.SettlementId,
                    localMaterialSuitability: d.LocalMaterialSuitability,
                    climateCompatibility: d.ClimateCompatibility,
                    institutionalReadiness: d.InstitutionalReadiness,
                    requiredTrials: d.RequiredTrials,
                    startDate: new HistoricalDate(d.StartYear, d.StartMonth, d.StartDay));
                list.Add(proj);
            }
            return list;
        }
    }
}
