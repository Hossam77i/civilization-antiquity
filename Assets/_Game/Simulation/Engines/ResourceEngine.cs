using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Simulation.Population;
using Game.Simulation.Resources;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Engines
{
    /// <summary>
    /// Executes weekly natural resource extraction jobs, linking workforce cohorts to geographic deposits.
    /// Deducts reserves from deposits and delivers extracted raw materials into municipal markets.
    /// Strictly preserves physical mass conservation: Initial - Extracted == Remaining.
    /// </summary>
    public sealed class ResourceEngine
    {
        public void ExecuteWeeklyExtraction(
            IList<ResourceExtractionJob> jobs,
            IDictionary<uint, ResourceDeposit> deposits,
            IDictionary<uint, DemographicCohort> cohorts,
            IDictionary<uint, SettlementState> settlements,
            IDictionary<uint, MarketState> markets,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null)
        {
            if (jobs == null || deposits == null) return;

            for (int i = 0; i < jobs.Count; i++)
            {
                var job = jobs[i];
                if (!job.IsActive) continue;

                if (!deposits.TryGetValue(job.DepositId, out var deposit)) continue;
                if (!deposit.IsRenewable && deposit.RemainingReservesTons <= 0f)
                {
                    job.IsActive = false;
                    continue;
                }

                // Calculate labor hours from assigned cohort
                float laborHours = job.AllocatedLaborHoursPerWeek;
                if (cohorts != null && cohorts.TryGetValue(job.AssignedCohortId, out var cohort))
                {
                    float skillFactor = cohort.SkillTier switch
                    {
                        International.Labor.SkillTier.TierI_Apprentice => 0.60f,
                        International.Labor.SkillTier.TierII_Journeyman => 1.0f,
                        International.Labor.SkillTier.TierIII_Craftsman => 1.30f,
                        _ => 1.0f
                    };
                    laborHours = cohort.Headcount * 40f * skillFactor * cohort.Health;
                }

                if (laborHours <= 0f) continue;

                float extractedTons = deposit.Extract(laborHours);
                if (extractedTons <= 0f) continue;

                // Deliver extracted commodity to local market
                if (settlements != null && settlements.TryGetValue(job.SettlementId, out var settlement))
                {
                    if (markets != null && markets.TryGetValue(settlement.AssociatedMarketId, out var market))
                    {
                        if (market.TryGetRecord(deposit.Commodity, out var record))
                        {
                            record.CurrentStock += extractedTons;
                            record.DailySupply += (extractedTons / 7f);
                            market.UpdateRecord(record);
                        }
                    }
                }

                if (!deposit.IsRenewable && deposit.RemainingReservesTons <= 0f)
                {
                    chronicle?.RecordEvent(0, InternationalEventType.ResourceDepleted, 1, 1, deposit.TerritoryId, currentDate, 3,
                        $"The raw reserves of {deposit.Name} have been completely depleted by active mining operations.");
                }
            }
        }
    }
}
