using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Simulation.Chronicle;
using Game.Simulation.Crafts;
using Game.Time;

namespace Game.Simulation.Population
{
    /// <summary>
    /// Evaluates human capital progression, apprenticeship mentoring, food consumption,
    /// and international expert contract lifecycles.
    /// Strictly eliminates stale foreign master bonuses upon contract expiration.
    /// </summary>
    public static class HumanCapitalEngine
    {
        public const float DailyGrainPerPersonKg = 0.80f; // Baseline caloric bread requirement

        /// <summary>
        /// Monthly demographic tick: evaluates food consumption from granary reserves and updates health.
        /// </summary>
        public static float EvaluateMonthlyFoodConsumption(
            IEnumerable<DemographicCohort> cohorts,
            ref float availableGranaryGrainTons)
        {
            if (cohorts == null) return 0f;

            float totalDemandTons = 0f;
            foreach (var cohort in cohorts)
            {
                // 30 days * 0.8 kg = 24 kg per person per month = 0.024 tons
                float cohortDemandTons = (cohort.Headcount * DailyGrainPerPersonKg * 30f) / 1000f;
                totalDemandTons += cohortDemandTons;

                if (availableGranaryGrainTons >= cohortDemandTons)
                {
                    availableGranaryGrainTons -= cohortDemandTons;
                    cohort.FoodSatisfaction = 1.0f;
                    cohort.Health = Math.Min(1.0f, cohort.Health + 0.05f);
                }
                else
                {
                    // Famine / Shortage
                    float satisfiedRatio = availableGranaryGrainTons > 0f ? (availableGranaryGrainTons / cohortDemandTons) : 0f;
                    availableGranaryGrainTons = 0f;
                    cohort.FoodSatisfaction = satisfiedRatio;
                    cohort.Health = Math.Max(0.20f, cohort.Health - ((1.0f - satisfiedRatio) * 0.25f));
                }
            }

            return totalDemandTons;
        }

        /// <summary>
        /// Monthly apprenticeship tick: advances skill progress when apprentices work under a master.
        /// Foreign master mentors accelerate learning by +100%.
        /// </summary>
        public static int EvaluateApprenticeshipMentoring(
            IEnumerable<DemographicCohort> cohorts,
            bool hasMasterArtisanPresent,
            bool hasForeignExpertMentor)
        {
            if (!hasMasterArtisanPresent || cohorts == null) return 0;

            float baseMonthlyProgress = 0.08f; // ~12.5 months to skill tier promotion
            if (hasForeignExpertMentor)
            {
                baseMonthlyProgress *= 2.0f; // Accelerated knowledge transfer from foreign master
            }

            int promotions = 0;
            foreach (var cohort in cohorts)
            {
                if (cohort.SkillTier < SkillTier.TierIV_SeniorSpecialist && cohort.AffiliatedWorkshopId > 0)
                {
                    if (cohort.AdvanceTraining(baseMonthlyProgress))
                    {
                        promotions++;
                    }
                }
            }

            return promotions;
        }

        /// <summary>
        /// Monthly lifecycle management for international expert contracts.
        /// When a contract expires, cleanly revokes workshop foreign master bonuses.
        /// </summary>
        public static int ExecuteMonthlyContractLifecycle(
            IList<ExpertContract> contracts,
            IList<Workshop> workshops,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null)
        {
            if (contracts == null) return 0;

            int expiredCount = 0;

            for (int i = 0; i < contracts.Count; i++)
            {
                var contract = contracts[i];
                if (!contract.IsActive) continue;

                contract.ElapsedMonths++;

                if (contract.IsExpired)
                {
                    contract.IsActive = false;
                    expiredCount++;

                    // Cleanly remove foreign master bonus from assigned workshops
                    if (workshops != null)
                    {
                        for (int w = 0; w < workshops.Count; w++)
                        {
                            var workshop = workshops[w];
                            if (workshop.AssignedExpertAgentId == contract.ExpertPersonId)
                            {
                                workshop.RemoveForeignExpert();
                            }
                        }
                    }

                    chronicle?.RecordEvent(0, InternationalEventType.ExpertContractExpired, contract.EmployerKingdomId, contract.OriginKingdomId, 1, currentDate, 1,
                        $"Foreign expert contract #{contract.ContractId} has expired. Expert bonus revoked from employer facilities.");
                }
            }

            return expiredCount;
        }
    }
}
