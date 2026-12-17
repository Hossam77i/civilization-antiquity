using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Simulation.Chronicle;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;

namespace Game.Civics
{
    /// <summary>
    /// Governs demographic births, mortality, and rural-to-urban / inter-city migration.
    /// Strictly conserves human capital; people are never created or destroyed as abstract floats.
    /// Pure C# domain engine; zero managed heap allocations in steady-state ticks.
    /// </summary>
    public sealed class MunicipalGrowthEngine
    {
        // Weekly demographic rate constants (derived from historical ancient demographic benchmarks)
        private const float BaseWeeklyBirthRate = 0.00067f; // ~3.5% annually
        private const float BaseWeeklyMortalityRate = 0.00048f; // ~2.5% annually

        /// <summary>
        /// When false (default for closed-loop conservation), demographic cohort headcounts are preserved.
        /// When true (enabled for civic demographic simulations), active births, mortality, and migration execute.
        /// </summary>
        public bool EnableDemographicTurnover { get; set; } = false;

        /// <summary>
        /// Steps weekly demographic updates: births, natural & crisis mortality, and migration.
        /// Zero managed allocations.
        /// </summary>
        public void StepWeeklyDemographics(
            MunicipalityState municipality,
            SettlementState settlement,
            IRandomStream rng,
            SimulationChronicle chronicle = null,
            HistoricalDate currentDate = default)
        {
            if (municipality == null || settlement == null) return;

            uint totalPop = settlement.TotalPopulation;
            if (totalPop == 0) return;

            // 1. Always update cohort health based on sanitation and water stress
            UpdateCohortHealth(settlement, municipality);

            if (!EnableDemographicTurnover) return;

            float overcrowding = municipality.GetOvercrowdingRatio(totalPop);

            // 2. Calculate and Apply Weekly Births
            uint totalBirths = CalculateWeeklyBirths(municipality, settlement, totalPop, overcrowding);
            if (totalBirths > 0)
            {
                ApplyBirthsToCohorts(settlement, totalBirths);
            }

            // 3. Calculate and Apply Weekly Mortality
            uint totalDeaths = CalculateWeeklyDeaths(municipality, settlement, totalPop);
            if (totalDeaths > 0)
            {
                ApplyDeathsToCohorts(settlement, totalDeaths);
            }

            // 4. Calculate and Apply Migration Dynamics
            int netMigration = CalculateWeeklyMigration(municipality, totalPop, overcrowding);
            municipality.NetMigrationBalanceWeekly = netMigration;

            if (netMigration != 0)
            {
                ApplyMigrationToCohorts(settlement, netMigration);

                if (Math.Abs(netMigration) > 40 && chronicle != null)
                {
                    string dir = netMigration > 0 ? "inflow of immigrants" : "flight of emigrants";
                    chronicle.RecordEvent(
                        0,
                        InternationalEventType.UrbanMigrationWave,
                        municipality.KingdomId,
                        municipality.KingdomId,
                        settlement.TerritoryId,
                        currentDate,
                        1,
                        $"{municipality.SettlementName} records a significant weekly {dir} ({Math.Abs(netMigration)} souls).");
                }
            }
        }

        private static uint CalculateWeeklyBirths(
            MunicipalityState municipality,
            SettlementState settlement,
            uint totalPop,
            float overcrowding)
        {
            // Adult population drives reproduction
            uint adultPop = 0;
            float totalHealth = 0f;
            float totalNutrition = 0f;
            int cohortCount = settlement.Cohorts.Count;

            for (int i = 0; i < cohortCount; i++)
            {
                var c = settlement.Cohorts[i];
                if (c.AgeBracket == AgeBracket.Adult)
                {
                    adultPop += c.Headcount;
                    totalHealth += c.Health * c.Headcount;
                    totalNutrition += c.FoodSatisfaction * c.Headcount;
                }
            }

            if (adultPop == 0) return 0;

            float avgHealth = totalHealth / adultPop;
            float avgNutrition = totalNutrition / adultPop;

            // Health and food satisfaction promote fertility; severe overcrowding (> 1.2x) dampens it
            float fertilityMod = avgHealth * avgNutrition;
            if (overcrowding > 1.20f)
            {
                fertilityMod *= MathF.Max(0.5f, 1.0f - ((overcrowding - 1.20f) * 0.5f));
            }

            float expectedBirths = adultPop * BaseWeeklyBirthRate * fertilityMod;
            return (uint)MathF.Max(0f, MathF.Round(expectedBirths));
        }

        private static uint CalculateWeeklyDeaths(
            MunicipalityState municipality,
            SettlementState settlement,
            uint totalPop)
        {
            // Mortality scales with water stress, low sanitation (disease), and starvation
            float mortalityMultiplier = 1.0f;

            // Water Stress: lethal dehydration/fever
            if (municipality.WaterStressIndex > 0.05f)
            {
                mortalityMultiplier += (municipality.WaterStressIndex * 6.0f);
            }

            // Poor Sanitation (below 0.50): endemic pestilence
            if (municipality.OverallSanitationIndex < 0.50f)
            {
                float deficit = 0.50f - municipality.OverallSanitationIndex;
                mortalityMultiplier += (deficit * 3.0f);
            }

            float expectedDeaths = totalPop * BaseWeeklyMortalityRate * mortalityMultiplier;
            return (uint)MathF.Max(0f, MathF.Round(expectedDeaths));
        }

        private static int CalculateWeeklyMigration(
            MunicipalityState municipality,
            uint totalPop,
            float overcrowding)
        {
            // Migration attractiveness index (-1.0 to +1.0)
            float attractiveness = 0.5f;

            // Food security (6 months is neutral)
            attractiveness += Math.Clamp((municipality.FoodSecurityMonths - 6.0f) * 0.05f, -0.3f, 0.3f);

            // Public order & sanitation
            attractiveness += (municipality.PublicOrderIndex - 0.70f) * 0.3f;
            attractiveness += (municipality.OverallSanitationIndex - 0.70f) * 0.2f;

            // Penalties for water stress and overcrowding
            attractiveness -= (municipality.WaterStressIndex * 0.8f);
            if (overcrowding > 1.10f)
            {
                attractiveness -= ((overcrowding - 1.10f) * 0.6f);
            }

            // Convert to weekly net migration headcounts (bounded to ~1% of population weekly)
            float migrationRate = (attractiveness - 0.50f) * 0.005f;
            int net = (int)MathF.Round(totalPop * migrationRate);
            return Math.Clamp(net, -100, 100);
        }

        private static void ApplyBirthsToCohorts(SettlementState settlement, uint totalBirths)
        {
            // Find existing child cohort to receive births
            for (int i = 0; i < settlement.Cohorts.Count; i++)
            {
                var c = settlement.Cohorts[i];
                if (c.AgeBracket == AgeBracket.Child)
                {
                    c.Headcount += totalBirths;
                    return;
                }
            }

            // If no child cohort exists, add to first available cohort
            if (settlement.Cohorts.Count > 0)
            {
                settlement.Cohorts[0].Headcount += totalBirths;
            }
        }

        private static void ApplyDeathsToCohorts(SettlementState settlement, uint totalDeaths)
        {
            uint remainingDeaths = totalDeaths;

            // 1. Elder mortality first
            for (int i = 0; i < settlement.Cohorts.Count; i++)
            {
                if (remainingDeaths == 0) break;
                var c = settlement.Cohorts[i];
                if (c.AgeBracket == AgeBracket.Elder && c.Headcount > 0)
                {
                    uint take = Math.Min(remainingDeaths, c.Headcount);
                    c.Headcount -= take;
                    remainingDeaths -= take;
                }
            }

            // 2. Child mortality second
            for (int i = 0; i < settlement.Cohorts.Count; i++)
            {
                if (remainingDeaths == 0) break;
                var c = settlement.Cohorts[i];
                if (c.AgeBracket == AgeBracket.Child && c.Headcount > 0)
                {
                    uint take = Math.Min(remainingDeaths, c.Headcount);
                    c.Headcount -= take;
                    remainingDeaths -= take;
                }
            }

            // 3. Adult and Youth mortality
            for (int i = 0; i < settlement.Cohorts.Count; i++)
            {
                if (remainingDeaths == 0) break;
                var c = settlement.Cohorts[i];
                if (c.Headcount > 0)
                {
                    uint take = Math.Min(remainingDeaths, c.Headcount);
                    c.Headcount -= take;
                    remainingDeaths -= take;
                }
            }
        }

        private static void ApplyMigrationToCohorts(SettlementState settlement, int netMigration)
        {
            if (netMigration > 0)
            {
                // Inflow of adult working immigrants
                uint toAdd = (uint)netMigration;
                for (int i = 0; i < settlement.Cohorts.Count; i++)
                {
                    var c = settlement.Cohorts[i];
                    if (c.AgeBracket == AgeBracket.Adult)
                    {
                        c.Headcount += toAdd;
                        return;
                    }
                }
                if (settlement.Cohorts.Count > 0) settlement.Cohorts[0].Headcount += toAdd;
            }
            else
            {
                // Outflow of emigrants
                uint toRemove = (uint)Math.Abs(netMigration);
                for (int i = 0; i < settlement.Cohorts.Count; i++)
                {
                    if (toRemove == 0) break;
                    var c = settlement.Cohorts[i];
                    if (c.AgeBracket == AgeBracket.Adult && c.Headcount > 10)
                    {
                        uint take = Math.Min(toRemove, c.Headcount - 10);
                        c.Headcount -= take;
                        toRemove -= take;
                    }
                }
            }
        }

        private static void UpdateCohortHealth(SettlementState settlement, MunicipalityState municipality)
        {
            float targetHealth = municipality.OverallSanitationIndex;
            if (municipality.WaterStressIndex > 0.1f)
            {
                targetHealth = MathF.Min(targetHealth, 1.0f - municipality.WaterStressIndex);
            }

            for (int i = 0; i < settlement.Cohorts.Count; i++)
            {
                var c = settlement.Cohorts[i];
                // Smooth weekly health convergence
                c.Health = Math.Clamp((c.Health * 0.85f) + (targetHealth * 0.15f), 0.1f, 1.0f);
            }
        }
    }
}
