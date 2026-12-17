using System;
using System.Collections.Generic;

namespace Game.Simulation.Society
{
    /// <summary>
    /// Models causal births, fertility, infant/child mortality, environmental death schedules,
    /// and derived life expectancy.
    /// Invariant: 100% population conservation (Births - Deaths + Migration = Delta Population).
    /// Zero managed heap allocations in monthly ticks.
    /// </summary>
    public sealed class VitalDynamicsSystem
    {
        // Monthly demographic baseline rates (derived from historical ancient demographic life tables)
        public const float BaseMonthlyBirthRatePerReproductiveFemale = 0.018f; // ~21.6% annual marital fertility
        public const float BaseMonthlyInfantMortality = 0.015f;                // ~18% infant mortality rate under baseline
        public const float BaseMonthlyChildMortality = 0.0025f;                // ~3% annual child mortality
        public const float BaseMonthlyAdultMortality = 0.0010f;                // ~1.2% annual adult mortality
        public const float BaseMonthlyElderMortality = 0.0060f;                // ~7.2% annual elder mortality
        public const float BaseMonthlyVeryElderMortality = 0.0180f;            // ~21.6% annual very elder senescence

        public int TotalHistoricalBirths { get; set; }
        public int TotalHistoricalDeaths { get; set; }
        public int LastMonthlyBirths { get; set; }
        public int LastMonthlyDeaths { get; set; }

        public void Clear()
        {
            TotalHistoricalBirths = 0;
            TotalHistoricalDeaths = 0;
            LastMonthlyBirths = 0;
            LastMonthlyDeaths = 0;
        }

        /// <summary>
        /// Monthly vital dynamics step for a settlement.
        /// Executes births, infant/child mortality, adult mortality, and senescence.
        /// </summary>
        public void StepMonthlyVitalDynamics(
            uint settlementId,
            DemographicCohortSystem demographics,
            float foodSecurityIndex,
            float overallHealthScore,
            float sanitationIndex,
            float waterStressIndex,
            uint activeInpatientsCount)
        {
            if (demographics == null) return;

            // 1. Births Calculation & Application
            int births = CalculateMonthlyBirths(settlementId, demographics, foodSecurityIndex, overallHealthScore);
            if (births > 0)
            {
                // Sex ratio at birth: roughly 105 males to 100 females (~51.2% male)
                int maleBirths = (int)Math.Round(births * 0.512f);
                int femaleBirths = births - maleBirths;

                var infantMale = demographics.GetOrCreateCohort(settlementId, SocietyAgeBand.Infant, BiologicalSex.Male);
                var infantFemale = demographics.GetOrCreateCohort(settlementId, SocietyAgeBand.Infant, BiologicalSex.Female);

                infantMale.Headcount += maleBirths;
                infantFemale.Headcount += femaleBirths;

                TotalHistoricalBirths += births;
                LastMonthlyBirths = births;
            }
            else
            {
                LastMonthlyBirths = 0;
            }

            // 2. Mortality Calculation & Application across age cohorts
            int deaths = ExecuteMonthlyMortality(
                settlementId,
                demographics,
                foodSecurityIndex,
                overallHealthScore,
                sanitationIndex,
                waterStressIndex,
                activeInpatientsCount);

            TotalHistoricalDeaths += deaths;
            LastMonthlyDeaths = deaths;
        }

        private static int CalculateMonthlyBirths(
            uint settlementId,
            DemographicCohortSystem demographics,
            float foodSecurityIndex,
            float overallHealthScore)
        {
            int reproductiveFemales = demographics.GetSettlementReproductiveFemaleCount(settlementId);
            if (reproductiveFemales <= 0) return 0;

            // Fertility responds strongly to nutrition and physical health
            float nutritionFactor = Math.Clamp(foodSecurityIndex, 0.20f, 1.20f);
            float healthFactor = Math.Clamp(overallHealthScore, 0.30f, 1.10f);

            float effectiveFertilityRate = BaseMonthlyBirthRatePerReproductiveFemale * nutritionFactor * healthFactor;
            int births = (int)Math.Round(reproductiveFemales * effectiveFertilityRate);
            return Math.Max(0, births);
        }

        private static int ExecuteMonthlyMortality(
            uint settlementId,
            DemographicCohortSystem demographics,
            float foodSecurityIndex,
            float overallHealthScore,
            float sanitationIndex,
            float waterStressIndex,
            uint activeInpatientsCount)
        {
            int totalDeaths = 0;

            // Environmental mortality multipliers
            float healthDeficit = Math.Max(0f, 1.0f - overallHealthScore);
            float starvationDeficit = Math.Max(0f, 1.0f - foodSecurityIndex);
            float sanitationDeficit = Math.Max(0f, 0.70f - sanitationIndex);

            float environmentalMortalityMult = 1.0f + (healthDeficit * 2.5f) + (starvationDeficit * 3.5f) + (sanitationDeficit * 2.0f) + (waterStressIndex * 4.0f);
            if (activeInpatientsCount > 100)
            {
                // Epidemic hospital strain
                environmentalMortalityMult += Math.Min(2.0f, activeInpatientsCount / 500f);
            }

            // Iterate over all cohorts in the settlement
            var cohorts = demographics.Cohorts;
            for (int i = 0; i < cohorts.Count; i++)
            {
                var c = cohorts[i];
                if (c.SettlementId != settlementId || c.Headcount <= 0) continue;

                float baseRate = c.AgeBand switch
                {
                    SocietyAgeBand.Infant => BaseMonthlyInfantMortality,
                    SocietyAgeBand.Child => BaseMonthlyChildMortality,
                    SocietyAgeBand.Adolescent => BaseMonthlyAdultMortality * 0.8f,
                    SocietyAgeBand.YoungAdult => BaseMonthlyAdultMortality,
                    SocietyAgeBand.Adult => BaseMonthlyAdultMortality * 1.2f,
                    SocietyAgeBand.MiddleAge => BaseMonthlyAdultMortality * 2.0f,
                    SocietyAgeBand.Elder => BaseMonthlyElderMortality,
                    SocietyAgeBand.VeryElder => BaseMonthlyVeryElderMortality,
                    _ => BaseMonthlyAdultMortality
                };

                // Infant mortality is disproportionately affected by sanitation, water, and maternal malnutrition
                if (c.AgeBand == SocietyAgeBand.Infant)
                {
                    baseRate *= (1.0f + (sanitationDeficit * 3.0f) + (starvationDeficit * 4.0f));
                }

                float effectiveMonthlyMortality = Math.Clamp(baseRate * environmentalMortalityMult, 0.0001f, 0.50f);
                int cohortDeaths = (int)Math.Round(c.Headcount * effectiveMonthlyMortality);
                cohortDeaths = Math.Min(cohortDeaths, c.Headcount);

                c.Headcount -= cohortDeaths;
                totalDeaths += cohortDeaths;
            }

            return totalDeaths;
        }

        /// <summary>
        /// Derives period life expectancy at birth (e0 in years) causally from current mortality schedule.
        /// Uses discrete life table integration across age bands.
        /// Zero heap allocations.
        /// </summary>
        public static float CalculateLifeExpectancyYears(
            float foodSecurityIndex,
            float overallHealthScore,
            float sanitationIndex,
            float waterStressIndex)
        {
            // Age band durations in years
            Span<float> bandYears = stackalloc float[8] { 5f, 7f, 5f, 9f, 15f, 15f, 15f, 15f };
            Span<float> annualBaseMortality = stackalloc float[8] { 0.030f, 0.005f, 0.003f, 0.004f, 0.006f, 0.012f, 0.035f, 0.120f };

            float healthDeficit = Math.Max(0f, 1.0f - overallHealthScore);
            float starvationDeficit = Math.Max(0f, 1.0f - foodSecurityIndex);
            float sanitationDeficit = Math.Max(0f, 0.70f - sanitationIndex);
            float environmentalMult = Math.Clamp(1.0f + (healthDeficit * 1.0f) + (starvationDeficit * 1.5f) + (sanitationDeficit * 0.8f) + (waterStressIndex * 1.5f), 0.5f, 3.5f);

            float radix = 1000f; // l_0
            float totalPersonYears = 0f;
            float currentSurvivors = radix;

            for (int i = 0; i < 8; i++)
            {
                float annualRate = Math.Clamp(annualBaseMortality[i] * environmentalMult, 0.001f, 0.90f);
                // Band survival probability: (1 - q_annual)^years
                float survivalProb = MathF.Pow(1.0f - annualRate, bandYears[i]);
                float nextSurvivors = currentSurvivors * survivalProb;

                // Person-years lived in this age interval
                float personYears = bandYears[i] * ((currentSurvivors + nextSurvivors) * 0.5f);
                totalPersonYears += personYears;

                currentSurvivors = nextSurvivors;
            }

            return totalPersonYears / radix;
        }
    }
}
