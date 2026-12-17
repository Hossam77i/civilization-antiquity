using System;
using Game.Time;

namespace Game.Science.Economics
{
    /// <summary>
    /// Authoritative domain entity representing the active commercial deployment of a
    /// physical production capability by an economic enterprise at a specific workshop.
    /// Manages working capital, capacity utilization, dynamic revenue/expenses, and margin health.
    /// </summary>
    public sealed class EconomicAdoption
    {
        public uint AdoptionId { get; init; }
        public uint WorkshopId { get; init; }
        public uint TechnologyId { get; init; }
        public uint ProductionCapabilityId { get; init; }
        public uint ActorId { get; init; }
        public uint EnterpriseId { get; set; }
        public uint OpportunityId { get; init; }

        public HistoricalDate DateAdopted { get; init; }
        public AdoptionStatus Status { get; private set; }

        public float MaxCapacityKgPerDay { get; init; }
        public float PlannedProductionKgPerDay { get; private set; }
        public float ActualProductionKgPerDay { get; private set; }
        public float CapacityUtilization { get; private set; }

        public float WorkingCapitalBalanceDeben { get; set; }
        public float CumulativeRevenueDeben { get; private set; }
        public float CumulativeOperatingExpensesDeben { get; private set; }
        public float CumulativeNetProfitDeben { get; private set; }
        public float CumulativeProducedUnits { get; private set; }

        public int ConsecutiveUnprofitableWeeks { get; private set; }
        public AdoptionSuspensionReason SuspensionReason { get; private set; }
        public HistoricalDate DateSuspended { get; private set; }
        public HistoricalDate DateReactivated { get; private set; }

        public bool IsActive => Status == AdoptionStatus.Active;

        public EconomicAdoption(
            uint adoptionId,
            uint workshopId,
            uint technologyId,
            uint capabilityId,
            uint actorId,
            uint enterpriseId,
            uint opportunityId,
            HistoricalDate dateAdopted,
            float maxCapacityKgPerDay,
            float initialWorkingCapital,
            AdoptionStatus initialStatus = AdoptionStatus.Active)
        {
            AdoptionId = adoptionId;
            WorkshopId = workshopId;
            TechnologyId = technologyId;
            ProductionCapabilityId = capabilityId;
            ActorId = actorId;
            EnterpriseId = enterpriseId;
            OpportunityId = opportunityId;
            DateAdopted = dateAdopted;

            MaxCapacityKgPerDay = MathF.Max(0.1f, maxCapacityKgPerDay);
            PlannedProductionKgPerDay = MaxCapacityKgPerDay;
            ActualProductionKgPerDay = MaxCapacityKgPerDay;
            CapacityUtilization = 1.0f;

            WorkingCapitalBalanceDeben = MathF.Max(0f, initialWorkingCapital);
            CumulativeRevenueDeben = 0f;
            CumulativeOperatingExpensesDeben = 0f;
            CumulativeNetProfitDeben = 0f;
            CumulativeProducedUnits = 0f;

            ConsecutiveUnprofitableWeeks = 0;
            Status = initialStatus;
            SuspensionReason = AdoptionSuspensionReason.None;
        }

        public void SetPlannedProduction(float targetKgPerDay)
        {
            PlannedProductionKgPerDay = Math.Clamp(targetKgPerDay, 0f, MaxCapacityKgPerDay);
            CapacityUtilization = MaxCapacityKgPerDay > 0f ? PlannedProductionKgPerDay / MaxCapacityKgPerDay : 0f;
        }

        public void RecordWeeklyOperation(float producedUnits, float revenueDeben, float expensesDeben)
        {
            ActualProductionKgPerDay = producedUnits / 7f;
            CapacityUtilization = MaxCapacityKgPerDay > 0f ? Math.Clamp(ActualProductionKgPerDay / MaxCapacityKgPerDay, 0f, 1f) : 0f;

            CumulativeProducedUnits += producedUnits;
            CumulativeRevenueDeben += revenueDeben;
            CumulativeOperatingExpensesDeben += expensesDeben;

            float netWeekly = revenueDeben - expensesDeben;
            CumulativeNetProfitDeben += netWeekly;
            WorkingCapitalBalanceDeben += netWeekly;

            if (netWeekly < 0f)
            {
                ConsecutiveUnprofitableWeeks++;
            }
            else
            {
                ConsecutiveUnprofitableWeeks = 0;
            }
        }

        public void Suspend(AdoptionSuspensionReason reason, HistoricalDate date)
        {
            Status = AdoptionStatus.Suspended;
            SuspensionReason = reason;
            DateSuspended = date;
            PlannedProductionKgPerDay = 0f;
            ActualProductionKgPerDay = 0f;
            CapacityUtilization = 0f;
        }

        public void Reactivate(HistoricalDate date)
        {
            Status = AdoptionStatus.Active;
            SuspensionReason = AdoptionSuspensionReason.None;
            DateReactivated = date;
            ConsecutiveUnprofitableWeeks = 0;
            PlannedProductionKgPerDay = MaxCapacityKgPerDay;
            CapacityUtilization = 1.0f;
        }

        public void Terminate(HistoricalDate date)
        {
            Status = AdoptionStatus.Terminated;
            DateSuspended = date;
            PlannedProductionKgPerDay = 0f;
            ActualProductionKgPerDay = 0f;
            CapacityUtilization = 0f;
        }
    }
}
