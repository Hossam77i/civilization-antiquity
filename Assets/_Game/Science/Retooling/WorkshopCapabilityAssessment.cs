using System;
using System.Collections.Generic;
using Game.Science.Experiments;

namespace Game.Science.Retooling
{
    /// <summary>
    /// Explicit audit of a workshop's readiness to execute a Technology.
    /// Determines whether the workshop is already capable, partially capable, requires full retooling, or is blocked.
    /// Strictly inspects real physical equipment, human workforce, and capital resources.
    /// Pure value-oriented struct; zero heap allocations during evaluations.
    /// </summary>
    public readonly struct WorkshopCapabilityAssessment
    {
        public readonly uint WorkshopId;
        public readonly uint TechnologyId;
        public readonly WorkshopCapabilityAssessmentResult Result;
        public readonly IReadOnlyList<string> MissingEquipmentTags;
        public readonly IReadOnlyList<string> MissingTools;
        public readonly bool MissingSkills;
        public readonly int MissingWorkerCount;
        public readonly float MissingCapitalDeben;
        public readonly IReadOnlyList<ExperimentInputRequirement> MissingMaterials;
        public readonly RetoolingBlockerReason BlockerReason;
        public readonly int EstimatedDowntimeDays;
        public readonly float EstimatedRetoolingCostDeben;
        public readonly string Summary;

        public bool CanProceed => Result != WorkshopCapabilityAssessmentResult.Blocked;

        public WorkshopCapabilityAssessment(
            uint workshopId,
            uint technologyId,
            WorkshopCapabilityAssessmentResult result,
            IReadOnlyList<string> missingEquipmentTags,
            IReadOnlyList<string> missingTools,
            bool missingSkills,
            int missingWorkerCount,
            float missingCapitalDeben,
            IReadOnlyList<ExperimentInputRequirement> missingMaterials,
            RetoolingBlockerReason blockerReason,
            int estimatedDowntimeDays,
            float estimatedCostDeben,
            string summary)
        {
            WorkshopId = workshopId;
            TechnologyId = technologyId;
            Result = result;
            MissingEquipmentTags = missingEquipmentTags ?? Array.Empty<string>();
            MissingTools = missingTools ?? Array.Empty<string>();
            MissingSkills = missingSkills;
            MissingWorkerCount = Math.Max(0, missingWorkerCount);
            MissingCapitalDeben = MathF.Max(0f, missingCapitalDeben);
            MissingMaterials = missingMaterials ?? Array.Empty<ExperimentInputRequirement>();
            BlockerReason = blockerReason;
            EstimatedDowntimeDays = Math.Max(0, estimatedDowntimeDays);
            EstimatedRetoolingCostDeben = MathF.Max(0f, estimatedCostDeben);
            Summary = summary ?? string.Empty;
        }
    }
}
