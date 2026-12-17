using System;

namespace Game.Simulation.History
{
    /// <summary>
    /// Represents an active physical migration cohort in transit between settlements.
    /// Traverses realistic geographic trade corridors without teleportation, ensuring
    /// 100% strict demographic conservation (OriginPop + InTransit + DestPop = Constant).
    /// </summary>
    public sealed class MigrantFlow
    {
        public uint FlowId { get; set; }
        public uint OriginSettlementId { get; set; }
        public uint DestinationSettlementId { get; set; }
        public uint Headcount { get; set; }
        public float DistanceTraversedKm { get; set; }
        public float TargetDistanceKm { get; set; }
        public uint RouteId { get; set; }
        public int DaysInTransit { get; set; }
        public string Reason { get; set; }
        public bool IsActive { get; set; }

        public bool HasArrived => DistanceTraversedKm >= TargetDistanceKm;

        public MigrantFlow() { }

        public MigrantFlow(
            uint flowId,
            uint originSettlementId,
            uint destinationSettlementId,
            uint headcount,
            float targetDistanceKm,
            uint routeId,
            string reason)
        {
            FlowId = flowId;
            OriginSettlementId = originSettlementId;
            DestinationSettlementId = destinationSettlementId;
            Headcount = headcount;
            DistanceTraversedKm = 0f;
            TargetDistanceKm = Math.Max(10f, targetDistanceKm);
            RouteId = routeId;
            DaysInTransit = 0;
            Reason = reason ?? "Economic and Environmental Displacement";
            IsActive = true;
        }

        public void StepTransit(float dailySpeedKm = 20f)
        {
            if (!IsActive) return;
            DaysInTransit++;
            DistanceTraversedKm = Math.Min(TargetDistanceKm, DistanceTraversedKm + dailySpeedKm);
        }
    }
}
