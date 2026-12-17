using System;
using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Simulation.Engines;
using Game.Simulation.Health;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Monuments
{
    /// <summary>
    /// Coordinates labor mobilization, workforce cohort assignment, food ration provisioning,
    /// construction camp health risks, and economic opportunity costs on agriculture and crafts.
    /// Allocation-free in steady-state execution.
    /// </summary>
    public sealed class ProjectLaborEngine
    {
        public void StepLabor(
            MonumentProject project,
            SettlementState settlement,
            MarketState market,
            HealthEngine health,
            SimulationChronicle chronicle,
            HistoricalDate currentDate)
        {
            if (project == null || !project.IsActiveConstruction) return;

            int totalWorkers = project.TotalAssignedWorkers;
            if (totalWorkers <= 0) return;

            // 1. Food Consumption: Workers consume grain rations (approx 0.001 tons = 1 kg grain per worker per week)
            float requiredGrainTons = totalWorkers * 0.001f * 7f;
            if (market != null && market.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec))
            {
                if (grainRec.CurrentStock >= requiredGrainTons)
                {
                    grainRec.CurrentStock -= requiredGrainTons;
                    grainRec.DailyDemand += (requiredGrainTons / 7f);
                    market.UpdateRecord(grainRec);
                }
                else
                {
                    // Grain shortage in construction camp! Work slowed by malnutrition
                    grainRec.CurrentStock = 0f;
                    market.UpdateRecord(grainRec);
                    project.PhaseProgress = Math.Max(0f, project.PhaseProgress - 0.02f);

                    chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ProjectLaborDiscontent,
                        project.KingdomId,
                        project.SettlementId,
                        project.TerritoryId,
                        currentDate,
                        2,
                        $"Grain ration shortfall in construction camp of {project.Name} caused worker malnutrition.");
                }
            }

            // 2. Construction Camp Health & Sanitation Risk
            // Overcrowded camps with >500 laborers increase epidemic exposure
            if (health != null && totalWorkers > 300)
            {
                var sHealth = health.GetOrCreateSettlementHealth(project.SettlementId);
                if (sHealth != null && sHealth.Outbreaks.Count == 0 && totalWorkers > 800)
                {
                    health.DeclareOutbreak(project.SettlementId, 1, 20); // Camp waterborne outbreak
                    chronicle?.RecordEvent(
                        0,
                        InternationalEventType.EpidemicSpread,
                        project.KingdomId,
                        project.SettlementId,
                        project.TerritoryId,
                        currentDate,
                        2,
                        $"Overcrowded construction camp for {project.Name} triggered epidemic outbreak.");
                }
            }
        }

        /// <summary>
        /// Calculates the agricultural labor penalty caused by diverting farmers into corvée construction.
        /// Returns an efficiency multiplier (e.g. 0.85f if 15% of agricultural labor is diverted).
        /// </summary>
        public float CalculateAgriculturalLaborEfficiency(
            uint settlementId,
            IReadOnlyList<MonumentProject> projects,
            int totalSettlementFarmers)
        {
            if (totalSettlementFarmers <= 0 || projects == null || projects.Count == 0) return 1.0f;

            int mobilizedFarmers = 0;
            for (int i = 0; i < projects.Count; i++)
            {
                var p = projects[i];
                if (p.SettlementId == settlementId && p.IsActiveConstruction)
                {
                    mobilizedFarmers += p.GetAssignedLabor(LaborCohortType.CorveeFarmer);
                    mobilizedFarmers += p.GetAssignedLabor(LaborCohortType.GeneralLaborer);
                }
            }

            float diversionRatio = (float)mobilizedFarmers / Math.Max(1, totalSettlementFarmers);
            return Math.Clamp(1.0f - (diversionRatio * 0.80f), 0.20f, 1.0f);
        }
    }
}
