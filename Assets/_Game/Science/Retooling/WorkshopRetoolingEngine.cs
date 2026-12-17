using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Science.Experiments;
using Game.Science.Materials;
using Game.Science.Technology;
using Game.Science.Validation;
using Game.Simulation.Chronicle;
using Game.Simulation.Crafts;
using Game.Simulation.Population;
using Game.Time;

namespace Game.Science.Retooling
{
    /// <summary>
    /// Master coordinator of physical workshop retooling and production capability acquisition.
    /// Bridges the epistemic Technology tier to physical workshop production through capital disbursement,
    /// material delivery, equipment construction, artisan apprenticeship, thermal calibration, and trial production.
    /// Strictly enforces physical mass conservation, workshop downtime, and localized capability boundaries.
    /// Free of UnityEngine dependencies; strictly deterministic.
    /// </summary>
    public sealed class WorkshopRetoolingEngine
    {
        private uint _nextProjectId = 1;
        private uint _nextEquipmentId = 1;
        private uint _nextCapabilityId = 1;

        private readonly List<WorkshopRetoolingProject> _projects = new(32);
        private readonly List<ProductionCapability> _capabilities = new(32);
        private readonly Dictionary<uint, TechnologyProductionRequirement> _requirementsByTech = new(32);
        private readonly Dictionary<(uint WorkshopId, uint TechId), ProductionCapability> _capabilitiesByWorkshopTech = new(32);

        public IReadOnlyList<WorkshopRetoolingProject> Projects => _projects;
        public IReadOnlyList<ProductionCapability> Capabilities => _capabilities;

        public uint NextProjectId => _nextProjectId;
        public uint NextEquipmentId => _nextEquipmentId;
        public uint NextCapabilityId => _nextCapabilityId;

        public WorkshopRetoolingEngine()
        {
        }

        #region 1. Workshop Capability Assessment

        /// <summary>
        /// Audits a workshop against a Technology to determine if it is already capable, partially capable,
        /// requires full retooling, or is physically/historically blocked.
        /// </summary>
        public WorkshopCapabilityAssessment AssessWorkshop(
            Workshop workshop,
            Technology.Technology technology,
            StandardProcess standardProcess,
            MarketState market = null,
            IReadOnlyList<IndividualAgentState> assignedAgents = null,
            TechnologyProductionRequirement overrideReq = null)
        {
            if (workshop == null || technology == null)
            {
                return new WorkshopCapabilityAssessment(
                    0, 0, WorkshopCapabilityAssessmentResult.Blocked,
                    Array.Empty<string>(), Array.Empty<string>(), false, 0, 0f,
                    Array.Empty<ExperimentInputRequirement>(), RetoolingBlockerReason.BlockedByKnowledge,
                    0, 0f, "Invalid workshop or technology.");
            }

            // 1. Check if already capable
            if (_capabilitiesByWorkshopTech.ContainsKey((workshop.WorkshopId, technology.TechnologyId)))
            {
                return new WorkshopCapabilityAssessment(
                    workshop.WorkshopId, technology.TechnologyId,
                    WorkshopCapabilityAssessmentResult.AlreadyCapable,
                    Array.Empty<string>(), Array.Empty<string>(), false, 0, 0f,
                    Array.Empty<ExperimentInputRequirement>(), RetoolingBlockerReason.None,
                    0, 0f, "Workshop already holds active ProductionCapability.");
            }

            var req = overrideReq ?? GetOrDeriveRequirement(technology, standardProcess);

            // 2. Inspect Historical Era Plausibility
            if (!HistoricalConstraintChecker.ValidateHistoricalEquipment(req.RequiredEquipmentTags, req.MinOperatingTemperatureC, out string eraBlocker))
            {
                return new WorkshopCapabilityAssessment(
                    workshop.WorkshopId, technology.TechnologyId,
                    WorkshopCapabilityAssessmentResult.Blocked,
                    req.RequiredEquipmentTags, req.RequiredTools, false, 0, 0f,
                    req.RequiredConstructionMaterials, RetoolingBlockerReason.BlockedByHistoricalEra,
                    0, 0f, $"Blocked by historical era: {eraBlocker}");
            }

            // 3. Inspect Physical Installed Equipment
            var missingTags = new List<string>(req.RequiredEquipmentTags.Count);
            for (int i = 0; i < req.RequiredEquipmentTags.Count; i++)
            {
                string tag = req.RequiredEquipmentTags[i];
                bool found = false;
                if (workshop.InstalledEquipment != null)
                {
                    for (int e = 0; e < workshop.InstalledEquipment.Count; e++)
                    {
                        var eq = workshop.InstalledEquipment[e];
                        if (eq.HasTag(tag) && eq.MaxTemperatureC >= req.MinOperatingTemperatureC)
                        {
                            found = true;
                            break;
                        }
                    }
                }
                if (!found) missingTags.Add(tag);
            }

            // 4. Inspect Human Workforce Skill Tiers
            bool missingSkills = true;
            int currentWorkers = 0;

            if (assignedAgents != null && assignedAgents.Count > 0)
            {
                for (int a = 0; a < assignedAgents.Count; a++)
                {
                    var agent = assignedAgents[a];
                    if (agent.AffiliatedWorkshopId == workshop.WorkshopId)
                    {
                        currentWorkers++;
                        if (agent.SkillTier >= req.RequiredMinSkill)
                        {
                            missingSkills = false;
                        }
                    }
                }
            }
            else if (workshop.AssignedCohorts != null && workshop.AssignedCohorts.Count > 0)
            {
                for (int c = 0; c < workshop.AssignedCohorts.Count; c++)
                {
                    var cohort = workshop.AssignedCohorts[c];
                    currentWorkers += (int)cohort.Headcount;
                    if (cohort.SkillTier >= req.RequiredMinSkill)
                    {
                        missingSkills = false;
                    }
                }
            }

            int missingWorkers = Math.Max(0, req.RequiredWorkerCount - currentWorkers);

            // 5. Inspect Market Stock for Construction Materials
            var missingMaterials = new List<ExperimentInputRequirement>();
            RetoolingBlockerReason blocker = RetoolingBlockerReason.None;

            if (market != null && req.RequiredConstructionMaterials != null)
            {
                for (int m = 0; m < req.RequiredConstructionMaterials.Count; m++)
                {
                    var matReq = req.RequiredConstructionMaterials[m];
                    var comm = (CommodityType)matReq.MaterialId;
                    if (market.TryGetRecord(comm, out var rec))
                    {
                        if (rec.CurrentStock < matReq.RequiredMassKg)
                        {
                            missingMaterials.Add(matReq);
                        }
                    }
                    else
                    {
                        missingMaterials.Add(matReq);
                    }
                }
            }

            if (missingMaterials.Count > 0)
            {
                blocker |= RetoolingBlockerReason.BlockedByMaterials;
            }

            // Determine Assessment Classification
            WorkshopCapabilityAssessmentResult result;
            string summary;

            if (blocker != RetoolingBlockerReason.None && missingMaterials.Count == req.RequiredConstructionMaterials.Count)
            {
                result = WorkshopCapabilityAssessmentResult.Blocked;
                summary = "Workshop blocked by complete absence of construction materials in regional market.";
            }
            else if (missingTags.Count == 0 && !missingSkills && missingWorkers == 0)
            {
                result = WorkshopCapabilityAssessmentResult.AlreadyCapable;
                summary = "Workshop apparatus and artisan workforce satisfy all technical specifications.";
            }
            else if (missingTags.Count > 0 && missingTags.Count < req.RequiredEquipmentTags.Count)
            {
                result = WorkshopCapabilityAssessmentResult.PartiallyCapable;
                summary = $"Workshop has partial apparatus; requires addition of: {string.Join(", ", missingTags)}.";
            }
            else
            {
                result = WorkshopCapabilityAssessmentResult.RetoolingRequired;
                summary = "Full workshop overhaul required: furnace reconstruction, apparatus installation, and artisan retraining.";
            }

            return new WorkshopCapabilityAssessment(
                workshop.WorkshopId,
                technology.TechnologyId,
                result,
                missingTags,
                req.RequiredTools,
                missingSkills,
                missingWorkers,
                req.RequiredCapitalDeben,
                missingMaterials,
                blocker,
                req.RequiredConstructionDays + (int)(req.RequiredTrainingHours / 8f),
                req.RequiredCapitalDeben,
                summary);
        }

        #endregion

        #region 2. Retooling Project Management

        public TechnologyProductionRequirement GetOrDeriveRequirement(
            Technology.Technology technology,
            StandardProcess standardProcess)
        {
            if (_requirementsByTech.TryGetValue(technology.TechnologyId, out var existing))
                return existing;

            var req = TechnologyProductionRequirement.FromTechnology(technology, standardProcess);
            _requirementsByTech[technology.TechnologyId] = req;
            return req;
        }

        public void RegisterRequirement(TechnologyProductionRequirement requirement)
        {
            if (requirement != null)
                _requirementsByTech[requirement.TechnologyId] = requirement;
        }

        /// <summary>
        /// Creates and approves a physical WorkshopRetoolingProject.
        /// </summary>
        public WorkshopRetoolingProject CreateRetoolingProject(
            Workshop workshop,
            Technology.Technology technology,
            StandardProcess standardProcess,
            HistoricalDate currentDate,
            bool isHybridTransition = false,
            uint parentRecordId = 0,
            SimulationChronicle chronicle = null)
        {
            if (workshop == null || technology == null) return null;

            var req = GetOrDeriveRequirement(technology, standardProcess);

            uint projectId = _nextProjectId++;
            var expectedCompletion = new HistoricalDate(
                currentDate.Year,
                currentDate.Month,
                (byte)Math.Min(30, currentDate.Day + req.RequiredConstructionDays + 14));

            var project = new WorkshopRetoolingProject(
                projectId: projectId,
                workshopId: workshop.WorkshopId,
                technologyId: technology.TechnologyId,
                standardProcessId: req.StandardProcessId,
                startDate: currentDate,
                expectedCompletionDate: expectedCompletion,
                requiredCapitalDeben: req.RequiredCapitalDeben,
                requiredMaterials: new List<ExperimentInputRequirement>(req.RequiredConstructionMaterials),
                requiredEquipmentTags: new List<string>(req.RequiredEquipmentTags),
                requiredTools: new List<string>(req.RequiredTools),
                requiredWorkerCount: req.RequiredWorkerCount,
                requiredTrainingHours: req.RequiredTrainingHours,
                requiredCalibrationTrials: req.RequiredCalibrationTrials,
                isHybridTransition: isHybridTransition,
                masterPersonId: workshop.MasterPersonId,
                assignedExpertAgentId: workshop.AssignedExpertAgentId,
                parentRecordId: parentRecordId > 0 ? parentRecordId : technology.TechnologyId);

            project.Approve(currentDate);
            workshop.ActiveRetoolingProjectId = projectId;
            _projects.Add(project);

            if (chronicle != null)
            {
                chronicle.RecordEvent(
                    parentRecordId > 0 ? parentRecordId : technology.TechnologyId,
                    InternationalEventType.RetoolingStarted,
                    workshop.KingdomId,
                    workshop.SettlementId,
                    1,
                    currentDate,
                    1,
                    $"Retooling Project #{projectId} initiated at workshop '{workshop.Name}' for Technology '{technology.Name}'.");
            }

            return project;
        }

        /// <summary>
        /// Steps an active WorkshopRetoolingProject forward by 7 simulation days.
        /// Handles physical material deduction, equipment installation, worker training, calibration, and trial runs.
        /// </summary>
        public void StepWeeklyRetooling(
            WorkshopRetoolingProject project,
            Workshop workshop,
            MarketState market,
            MaterialSynthesisEngine materialEngine,
            HistoricalDate currentDate,
            IRandomStream random,
            SimulationChronicle chronicle = null)
        {
            if (project == null || project.IsCompleted || project.IsBlocked || project.IsFailed)
                return;

            // 1. Stage: Approved -> Material Procurement
            if (project.Stage == RetoolingStage.Approved || project.Stage == RetoolingStage.MaterialProcurement)
            {
                bool materialsAvailable = true;
                var delivered = new List<ExperimentInputRequirement>();

                if (market != null && project.RequiredMaterials.Count > 0)
                {
                    for (int i = 0; i < project.RequiredMaterials.Count; i++)
                    {
                        var matReq = project.RequiredMaterials[i];
                        var comm = (CommodityType)matReq.MaterialId;
                        if (market.TryGetRecord(comm, out var rec))
                        {
                            if (rec.CurrentStock < matReq.RequiredMassKg)
                            {
                                materialsAvailable = false;
                                break;
                            }
                        }
                        else
                        {
                            materialsAvailable = false;
                            break;
                        }
                    }

                    if (materialsAvailable)
                    {
                        // Deduct physical materials from regional stock
                        for (int i = 0; i < project.RequiredMaterials.Count; i++)
                        {
                            var matReq = project.RequiredMaterials[i];
                            var comm = (CommodityType)matReq.MaterialId;
                            if (market.TryGetRecord(comm, out var rec))
                            {
                                rec.CurrentStock = MathF.Max(0f, rec.CurrentStock - matReq.RequiredMassKg);
                                market.UpdateRecord(rec);
                                delivered.Add(matReq);
                            }
                        }

                        project.ProcureMaterials(project.RequiredCapitalDeben * 0.40f, delivered);
                    }
                    else
                    {
                        project.BlockProject(RetoolingBlockerReason.BlockedByMaterials, "Insufficient construction materials in local market.");
                        if (chronicle != null)
                        {
                            chronicle.RecordEvent(
                                project.RetoolingProjectId,
                                InternationalEventType.RetoolingBlocked,
                                workshop.KingdomId,
                                workshop.SettlementId,
                                1,
                                currentDate,
                                2,
                                $"Retooling Project #{project.RetoolingProjectId} blocked by construction material shortages.");
                        }
                        return;
                    }
                }
                else
                {
                    // No physical materials required (e.g. tool-only or reorganization)
                    project.ProcureMaterials(project.RequiredCapitalDeben * 0.20f, Array.Empty<ExperimentInputRequirement>());
                }
            }

            // 2. Stage: Equipment Construction
            if (project.Stage == RetoolingStage.EquipmentConstruction)
            {
                project.AdvanceConstruction(7f, 1.0f);
                if (project.Stage == RetoolingStage.EquipmentInstallation)
                {
                    if (chronicle != null)
                    {
                        chronicle.RecordEvent(
                            project.RetoolingProjectId,
                            InternationalEventType.EquipmentConstructed,
                            workshop.KingdomId,
                            workshop.SettlementId,
                            1,
                            currentDate,
                            1,
                            $"Equipment construction completed for Retooling Project #{project.RetoolingProjectId}.");
                    }
                }
                return;
            }

            // 3. Stage: Equipment Installation
            if (project.Stage == RetoolingStage.EquipmentInstallation)
            {
                // Instantiate and mount physical equipment into workshop
                uint eqId = _nextEquipmentId++;
                var apparatus = new WorkshopEquipment(
                    equipmentId: eqId,
                    name: $"{workshop.Name} Upgraded Apparatus",
                    subsystem: ApparatusSubsystemType.FurnaceHearth,
                    maxTempC: 1250f,
                    thermalStability: 0.85f,
                    capacityKg: 100f,
                    precisionRating: 0.80f,
                    draftCapability: true,
                    pressureTolerance: 5.0f,
                    durability: 1.0f,
                    wearRate: 0.01f,
                    measurementCapability: 0.75f,
                    equipmentTags: project.RequiredEquipmentTags);

                project.InstallEquipment(apparatus);
                project.InstallTools(project.RequiredTools);
                workshop.InstallEquipment(apparatus);

                if (chronicle != null)
                {
                    chronicle.RecordEvent(
                        project.RetoolingProjectId,
                        InternationalEventType.EquipmentInstalled,
                        workshop.KingdomId,
                        workshop.SettlementId,
                        1,
                        currentDate,
                        1,
                        $"Apparatus #{eqId} successfully installed in workshop '{workshop.Name}'. Retooling moves to worker training.");
                }
                return;
            }

            // 4. Stage: Worker Training
            if (project.Stage == RetoolingStage.WorkerTraining)
            {
                bool hasMaster = workshop.HasMasterArtisan;
                bool hasExpert = workshop.HasForeignMasterExpert;

                // 48 labor hours per week dedicated to training
                project.AdvanceWorkerTraining(48f, hasMaster, hasExpert);

                if (project.Stage == RetoolingStage.Calibration)
                {
                    if (chronicle != null)
                    {
                        chronicle.RecordEvent(
                            project.RetoolingProjectId,
                            InternationalEventType.WorkerTrainingCompleted,
                            workshop.KingdomId,
                            workshop.SettlementId,
                            1,
                            currentDate,
                            1,
                            $"Artisan training complete for Retooling Project #{project.RetoolingProjectId}. Moving to calibration.");
                    }
                }
                return;
            }

            // 5. Stage: Calibration
            if (project.Stage == RetoolingStage.Calibration)
            {
                // Deterministic calibration trial
                bool calibrationSuccess = true;
                if (workshop.InstalledEquipment.Count > 0)
                {
                    var eq = workshop.InstalledEquipment[0];
                    if (eq.ThermalStability < 0.30f) calibrationSuccess = false;
                }

                project.ExecuteCalibrationTrial(calibrationSuccess, "ThermalCalibrationNominal");

                if (project.Stage == RetoolingStage.TrialProduction)
                {
                    if (chronicle != null)
                    {
                        chronicle.RecordEvent(
                            project.RetoolingProjectId,
                            InternationalEventType.CalibrationCompleted,
                            workshop.KingdomId,
                            workshop.SettlementId,
                            1,
                            currentDate,
                            1,
                            $"Thermal and draft calibration successfully verified for Project #{project.RetoolingProjectId}.");
                    }
                }
                return;
            }

            // 6. Stage: Trial Production
            if (project.Stage == RetoolingStage.TrialProduction)
            {
                float yieldRatio = 0.88f;
                float defectRate = 0.06f;

                // If no master or expert is present, defect rate triples
                if (!workshop.HasMasterArtisan && !workshop.HasForeignMasterExpert)
                {
                    defectRate = 0.25f; // Fails trial threshold (15%)
                }

                project.ExecuteTrialProduction(defectRate <= 0.15f, yieldRatio, defectRate);

                if (project.Stage == RetoolingStage.QualityVerification)
                {
                    if (chronicle != null)
                    {
                        chronicle.RecordEvent(
                            project.RetoolingProjectId,
                            InternationalEventType.TrialProductionCompleted,
                            workshop.KingdomId,
                            workshop.SettlementId,
                            1,
                            currentDate,
                            1,
                            $"Trial production batch verified with defect rate {defectRate:P1}. Moving to quality sign-off.");
                    }
                }
                return;
            }

            // 7. Stage: Quality Verification & Capability Creation
            if (project.Stage == RetoolingStage.QualityVerification)
            {
                project.CompleteQualityVerification(currentDate);

                // Create and register ProductionCapability
                uint capId = _nextCapabilityId++;
                var capability = new ProductionCapability(
                    capabilityId: capId,
                    workshopId: workshop.WorkshopId,
                    technologyId: project.TechnologyId,
                    standardProcessId: project.StandardProcessId,
                    maxBatchSizeKg: 85f,
                    expectedYieldRatio: project.LastTrialYieldRatio > 0f ? project.LastTrialYieldRatio : 0.88f,
                    expectedQuality: 0.85f,
                    defectRate: project.LastTrialDefectRate > 0f ? project.LastTrialDefectRate : 0.05f,
                    requiredWorkers: project.RequiredWorkerCount,
                    requiredMinSkill: SkillTier.TierIII_Craftsman,
                    requiredEquipmentTags: project.RequiredEquipmentTags,
                    operatingConditions: "VerifiedProductionReady",
                    throughputKgPerDay: 25f,
                    batchesPerDay: 0.30f,
                    fuelConsumptionKgPerDay: 15f,
                    scaleTier: ProductionScaleTier.SmallWorkshop,
                    startDate: currentDate,
                    capabilityEvidence: $"RetoolingProject#{project.RetoolingProjectId}",
                    parentRecordId: project.RetoolingProjectId);

                RegisterProductionCapability(capability);
                workshop.AddProductionCapability(capability);
                workshop.ActiveRetoolingProjectId = 0;

                if (chronicle != null)
                {
                    chronicle.RecordEvent(
                        project.RetoolingProjectId,
                        InternationalEventType.ProductionCapabilityCreated,
                        workshop.KingdomId,
                        workshop.SettlementId,
                        1,
                        currentDate,
                        2,
                        $"Production Capability #{capId} minted for workshop '{workshop.Name}'. Workshop can now physically produce Technology #{project.TechnologyId}.");
                }
            }
        }

        #endregion

        #region 3. Capability Registry & Queries

        public void RegisterProductionCapability(ProductionCapability capability)
        {
            if (capability == null) return;
            if (!_capabilitiesByWorkshopTech.ContainsKey((capability.WorkshopId, capability.TechnologyId)))
            {
                _capabilities.Add(capability);
                _capabilitiesByWorkshopTech[(capability.WorkshopId, capability.TechnologyId)] = capability;
            }
        }

        public bool HasCapability(uint workshopId, uint technologyId)
        {
            return _capabilitiesByWorkshopTech.ContainsKey((workshopId, technologyId));
        }

        public bool TryGetCapability(uint workshopId, uint technologyId, out ProductionCapability capability)
        {
            return _capabilitiesByWorkshopTech.TryGetValue((workshopId, technologyId), out capability);
        }

        public void RestoreState(
            uint nextProjectId,
            uint nextEquipmentId,
            uint nextCapabilityId,
            IEnumerable<TechnologyProductionRequirement> requirements,
            IEnumerable<WorkshopRetoolingProject> projects,
            IEnumerable<ProductionCapability> capabilities)
        {
            _nextProjectId = nextProjectId;
            _nextEquipmentId = nextEquipmentId;
            _nextCapabilityId = nextCapabilityId;

            _projects.Clear();
            _capabilities.Clear();
            _requirementsByTech.Clear();
            _capabilitiesByWorkshopTech.Clear();

            if (requirements != null)
            {
                foreach (var req in requirements)
                    _requirementsByTech[req.TechnologyId] = req;
            }

            if (projects != null)
            {
                foreach (var proj in projects)
                    _projects.Add(proj);
            }

            if (capabilities != null)
            {
                foreach (var cap in capabilities)
                {
                    _capabilities.Add(cap);
                    _capabilitiesByWorkshopTech[(cap.WorkshopId, cap.TechnologyId)] = cap;
                }
            }
        }

        #endregion
    }
}
