using System;
using System.Collections.Generic;
using Game.Science.Experiments;
using Game.Time;

namespace Game.Science.Retooling
{
    /// <summary>
    /// Explicit economic and physical engineering project executing the physical overhaul
    /// and retooling of a workshop to produce a validated Technology.
    /// Manages capital disbursement, material delivery, masonry construction, worker training,
    /// apparatus calibration, downtime tracking, and trial production.
    /// Pure domain entity; zero UnityEngine dependencies.
    /// </summary>
    public sealed class WorkshopRetoolingProject
    {
        public uint RetoolingProjectId { get; init; }
        public uint WorkshopId { get; init; }
        public uint TechnologyId { get; init; }
        public uint StandardProcessId { get; init; }
        public RetoolingProjectStatus Status { get; private set; }
        public RetoolingStage Stage { get; private set; }
        public HistoricalDate StartDate { get; init; }
        public HistoricalDate ExpectedCompletionDate { get; private set; }
        public HistoricalDate ActualCompletionDate { get; private set; }

        public float RequiredCapitalDeben { get; init; }
        public float SpentCapitalDeben { get; private set; }

        public List<ExperimentInputRequirement> RequiredMaterials { get; init; }
        public List<ExperimentInputRequirement> ConsumedMaterials { get; private set; }

        public List<string> RequiredEquipmentTags { get; init; }
        public List<WorkshopEquipment> InstalledEquipment { get; private set; }

        public List<string> RequiredTools { get; init; }
        public List<string> InstalledTools { get; private set; }

        public int RequiredWorkerCount { get; init; }
        public List<uint> AssignedWorkerIds { get; private set; }
        public uint MasterPersonId { get; set; }
        public uint AssignedExpertAgentId { get; set; }

        public float RequiredTrainingHours { get; init; }
        public float CompletedTrainingHours { get; private set; }

        public float ConstructionProgress { get; private set; } // 0.0 to 1.0
        public float CalibrationProgress { get; private set; }  // 0.0 to 1.0
        public int CalibrationTrialsRun { get; private set; }
        public int RequiredCalibrationTrials { get; init; }

        public int DowntimeDays { get; private set; }
        public bool IsHybridTransition { get; init; } // true = 25% legacy output; false = 100% shutdown

        public int TrialProductionCount { get; private set; }
        public int SuccessfulTrialCount { get; private set; }
        public float LastTrialYieldRatio { get; private set; }
        public float LastTrialDefectRate { get; private set; }

        public int FailureCount { get; private set; }
        public string LastFailureReason { get; private set; }
        public RetoolingBlockerReason BlockerFlags { get; private set; }
        public uint ParentRecordId { get; init; }

        public bool IsCompleted => Status == RetoolingProjectStatus.Completed;
        public bool IsBlocked => Status == RetoolingProjectStatus.Blocked;
        public bool IsFailed => Status == RetoolingProjectStatus.Failed;

        public WorkshopRetoolingProject(
            uint projectId,
            uint workshopId,
            uint technologyId,
            uint standardProcessId,
            HistoricalDate startDate,
            HistoricalDate expectedCompletionDate,
            float requiredCapitalDeben,
            List<ExperimentInputRequirement> requiredMaterials,
            List<string> requiredEquipmentTags,
            List<string> requiredTools,
            int requiredWorkerCount,
            float requiredTrainingHours,
            int requiredCalibrationTrials,
            bool isHybridTransition = false,
            uint masterPersonId = 0,
            uint assignedExpertAgentId = 0,
            uint parentRecordId = 0)
        {
            RetoolingProjectId = projectId;
            WorkshopId = workshopId;
            TechnologyId = technologyId;
            StandardProcessId = standardProcessId;
            Status = RetoolingProjectStatus.Proposed;
            Stage = RetoolingStage.Proposed;
            StartDate = startDate;
            ExpectedCompletionDate = expectedCompletionDate;
            ActualCompletionDate = default;

            RequiredCapitalDeben = MathF.Max(0.1f, requiredCapitalDeben);
            SpentCapitalDeben = 0f;

            RequiredMaterials = requiredMaterials ?? new List<ExperimentInputRequirement>();
            ConsumedMaterials = new List<ExperimentInputRequirement>(RequiredMaterials.Count);

            RequiredEquipmentTags = requiredEquipmentTags ?? new List<string>();
            InstalledEquipment = new List<WorkshopEquipment>(4);

            RequiredTools = requiredTools ?? new List<string>();
            InstalledTools = new List<string>(4);

            RequiredWorkerCount = Math.Max(1, requiredWorkerCount);
            AssignedWorkerIds = new List<uint>(4);
            MasterPersonId = masterPersonId;
            AssignedExpertAgentId = assignedExpertAgentId;

            RequiredTrainingHours = MathF.Max(10f, requiredTrainingHours);
            CompletedTrainingHours = 0f;

            ConstructionProgress = 0f;
            CalibrationProgress = 0f;
            CalibrationTrialsRun = 0;
            RequiredCalibrationTrials = Math.Max(1, requiredCalibrationTrials);

            DowntimeDays = 0;
            IsHybridTransition = isHybridTransition;

            TrialProductionCount = 0;
            SuccessfulTrialCount = 0;
            LastTrialYieldRatio = 0f;
            LastTrialDefectRate = 0f;

            FailureCount = 0;
            LastFailureReason = string.Empty;
            BlockerFlags = RetoolingBlockerReason.None;
            ParentRecordId = parentRecordId;
        }

        #region Lifecycle State Transitions

        public void Approve(HistoricalDate date)
        {
            if (Status == RetoolingProjectStatus.Proposed)
            {
                Status = RetoolingProjectStatus.Active;
                Stage = RetoolingStage.Approved;
                BlockerFlags = RetoolingBlockerReason.None;
            }
        }

        public void ProcureMaterials(float capitalSpent, IReadOnlyList<ExperimentInputRequirement> deliveredMaterials)
        {
            SpentCapitalDeben += capitalSpent;
            if (deliveredMaterials != null)
            {
                for (int i = 0; i < deliveredMaterials.Count; i++)
                {
                    ConsumedMaterials.Add(deliveredMaterials[i]);
                }
            }

            Stage = RetoolingStage.EquipmentConstruction;
        }

        public void AdvanceConstruction(float daysWorked, float quality = 1.0f)
        {
            DowntimeDays += (int)daysWorked;
            float progressIncrement = (daysWorked / 14f) * Math.Clamp(quality, 0.5f, 1.5f);
            ConstructionProgress = Math.Clamp(ConstructionProgress + progressIncrement, 0f, 1f);

            if (ConstructionProgress >= 1.0f && Stage == RetoolingStage.EquipmentConstruction)
            {
                Stage = RetoolingStage.EquipmentInstallation;
            }
        }

        public void InstallEquipment(WorkshopEquipment equipment)
        {
            if (equipment != null && !InstalledEquipment.Contains(equipment))
            {
                InstalledEquipment.Add(equipment);
            }

            // Check if all required tags are satisfied
            bool allTagsInstalled = true;
            for (int t = 0; t < RequiredEquipmentTags.Count; t++)
            {
                string reqTag = RequiredEquipmentTags[t];
                bool tagFound = false;
                for (int e = 0; e < InstalledEquipment.Count; e++)
                {
                    if (InstalledEquipment[e].HasTag(reqTag))
                    {
                        tagFound = true;
                        break;
                    }
                }
                if (!tagFound)
                {
                    allTagsInstalled = false;
                    break;
                }
            }

            if (allTagsInstalled)
            {
                Stage = RetoolingStage.WorkerTraining;
            }
        }

        public void InstallTools(IEnumerable<string> tools)
        {
            if (tools == null) return;
            foreach (var tool in tools)
            {
                if (!InstalledTools.Contains(tool))
                    InstalledTools.Add(tool);
            }
        }

        public void AdvanceWorkerTraining(float hoursWorked, bool hasMaster, bool hasForeignExpert)
        {
            // If neither master nor expert is present, training speed drops by 75%
            float speedMultiplier = 1.0f;
            if (hasForeignExpert) speedMultiplier = 1.5f;
            else if (hasMaster) speedMultiplier = 1.0f;
            else speedMultiplier = 0.25f;

            CompletedTrainingHours += (hoursWorked * speedMultiplier);
            DowntimeDays += (int)(hoursWorked / 8f);

            if (CompletedTrainingHours >= RequiredTrainingHours && Stage == RetoolingStage.WorkerTraining)
            {
                Stage = RetoolingStage.Calibration;
            }
        }

        public void ExecuteCalibrationTrial(bool success, string diagnostic)
        {
            CalibrationTrialsRun++;
            DowntimeDays += 2; // Each calibration firing takes 2 days

            if (success)
            {
                CalibrationProgress = Math.Clamp((float)CalibrationTrialsRun / RequiredCalibrationTrials, 0f, 1f);
                if (CalibrationProgress >= 1.0f)
                {
                    Stage = RetoolingStage.TrialProduction;
                }
            }
            else
            {
                // Calibration fault
                FailureCount++;
                LastFailureReason = diagnostic ?? "ThermalGradientCalibrationFailure";
                CalibrationProgress = Math.Clamp(CalibrationProgress - 0.20f, 0f, 1f);
            }
        }

        public void ExecuteTrialProduction(bool success, float yieldRatio, float defectRate)
        {
            TrialProductionCount++;
            DowntimeDays += 3; // Trial production run takes 3 days
            LastTrialYieldRatio = yieldRatio;
            LastTrialDefectRate = defectRate;

            if (success && defectRate <= 0.15f && yieldRatio >= 0.70f)
            {
                SuccessfulTrialCount++;
                if (SuccessfulTrialCount >= 2)
                {
                    Stage = RetoolingStage.QualityVerification;
                }
            }
            else
            {
                FailureCount++;
                LastFailureReason = $"HighTrialDefectRate: {defectRate:P0}";
            }
        }

        public void CompleteQualityVerification(HistoricalDate completionDate)
        {
            ActualCompletionDate = completionDate;
            Status = RetoolingProjectStatus.Completed;
            Stage = RetoolingStage.Completed;
            BlockerFlags = RetoolingBlockerReason.None;
        }

        public void BlockProject(RetoolingBlockerReason blocker, string reason)
        {
            Status = RetoolingProjectStatus.Blocked;
            BlockerFlags |= blocker;
            LastFailureReason = reason ?? "ProjectBlocked";
        }

        public void FailProject(string reason)
        {
            Status = RetoolingProjectStatus.Failed;
            FailureCount++;
            LastFailureReason = reason ?? "StructuralFailure";
        }

        public void RecoverProject(HistoricalDate date)
        {
            if (Status == RetoolingProjectStatus.Blocked || Status == RetoolingProjectStatus.Failed)
            {
                Status = RetoolingProjectStatus.Active;
                BlockerFlags = RetoolingBlockerReason.None;
                LastFailureReason = string.Empty;

                // Resume at prior viable stage
                if (ConstructionProgress < 1.0f) Stage = RetoolingStage.EquipmentConstruction;
                else if (InstalledEquipment.Count == 0) Stage = RetoolingStage.EquipmentInstallation;
                else if (CompletedTrainingHours < RequiredTrainingHours) Stage = RetoolingStage.WorkerTraining;
                else if (CalibrationProgress < 1.0f) Stage = RetoolingStage.Calibration;
                else Stage = RetoolingStage.TrialProduction;
            }
        }

        public void RestoreState(
            RetoolingProjectStatus status,
            RetoolingStage stage,
            float spentCapital,
            IEnumerable<ExperimentInputRequirement> consumedMaterials,
            IEnumerable<uint> assignedWorkers,
            float constructionProgress,
            float completedTrainingHours,
            float calibrationProgress,
            int calibrationTrialsRun,
            int downtimeDays,
            int trialProductionCount,
            int successfulTrialCount,
            float lastTrialYield,
            float lastTrialDefect,
            int failureCount,
            string lastFailureReason,
            RetoolingBlockerReason blockerFlags,
            HistoricalDate actualCompletionDate)
        {
            Status = status;
            Stage = stage;
            SpentCapitalDeben = spentCapital;
            if (consumedMaterials != null)
            {
                ConsumedMaterials.Clear();
                ConsumedMaterials.AddRange(consumedMaterials);
            }
            if (assignedWorkers != null)
            {
                AssignedWorkerIds.Clear();
                AssignedWorkerIds.AddRange(assignedWorkers);
            }
            ConstructionProgress = constructionProgress;
            CompletedTrainingHours = completedTrainingHours;
            CalibrationProgress = calibrationProgress;
            CalibrationTrialsRun = calibrationTrialsRun;
            DowntimeDays = downtimeDays;
            TrialProductionCount = trialProductionCount;
            SuccessfulTrialCount = successfulTrialCount;
            LastTrialYieldRatio = lastTrialYield;
            LastTrialDefectRate = lastTrialDefect;
            FailureCount = failureCount;
            LastFailureReason = lastFailureReason ?? string.Empty;
            BlockerFlags = blockerFlags;
            ActualCompletionDate = actualCompletionDate;
        }

        #endregion
    }
}
