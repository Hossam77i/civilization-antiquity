using System;

namespace Game.Simulation.Resources
{
    /// <summary>
    /// Persistent labor assignment linking a demographic cohort (e.g. miners or quarrymen)
    /// to a geographic natural resource deposit.
    /// Grounding resource extraction in physical labor and real time.
    /// </summary>
    public sealed class ResourceExtractionJob
    {
        public uint JobId { get; init; }
        public uint DepositId { get; init; }
        public uint SettlementId { get; init; }
        public uint AssignedCohortId { get; set; }
        public float AllocatedLaborHoursPerWeek { get; set; }
        public bool IsActive { get; set; }

        public ResourceExtractionJob(
            uint jobId,
            uint depositId,
            uint settlementId,
            uint assignedCohortId,
            float laborHoursPerWeek = 400f,
            bool isActive = true)
        {
            JobId = jobId;
            DepositId = depositId;
            SettlementId = settlementId;
            AssignedCohortId = assignedCohortId;
            AllocatedLaborHoursPerWeek = Math.Max(0f, laborHoursPerWeek);
            IsActive = isActive;
        }
    }
}
