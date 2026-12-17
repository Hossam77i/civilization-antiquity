using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Simulation.Government;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Monuments
{
    /// <summary>
    /// Manages continuous post-completion maintenance, structural degradation,
    /// fiscal abandonment, and generational architectural renovations.
    /// Allocation-free in steady-state execution.
    /// </summary>
    public sealed class ProjectMaintenanceEngine
    {
        public void StepMonthlyMaintenance(
            MonumentProject project,
            Dictionary<uint, PolityState> polities,
            SimulationChronicle chronicle,
            HistoricalDate currentDate)
        {
            if (project == null || !project.IsOperational) return;

            float cost = project.MonthlyMaintenanceDeben;
            if (cost <= 0f) return;

            bool paid = false;
            if (polities != null && polities.TryGetValue(project.KingdomId, out var polity))
            {
                if (polity.TreasurySilverDeben >= cost)
                {
                    polity.TreasurySilverDeben -= cost;
                    paid = true;
                    // Maintenance preserves structural condition
                    project.StructuralCondition = Math.Min(1.0f, project.StructuralCondition + 0.005f);
                }
            }

            if (!paid)
            {
                // Unfunded maintenance causes gradual structural decay
                project.StructuralCondition = Math.Max(0f, project.StructuralCondition - 0.015f);

                if (project.StructuralCondition <= 0.10f && project.CurrentPhase != MonumentProjectPhase.Ruined)
                {
                    project.CurrentPhase = MonumentProjectPhase.Ruined;
                    chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ProjectAbandoned,
                        project.KingdomId,
                        project.SettlementId,
                        project.TerritoryId,
                        currentDate,
                        2,
                        $"Neglected monument {project.Name} collapsed into ruined abandonment.");
                }
                else if (project.StructuralCondition <= 0.40f && project.CurrentPhase == MonumentProjectPhase.CompletedActive)
                {
                    project.CurrentPhase = MonumentProjectPhase.Damaged;
                }
            }
        }

        public void RenovateProject(
            MonumentProject project,
            PolityState polity,
            float renovationBudgetDeben,
            HistoricalDate currentDate,
            SimulationChronicle chronicle)
        {
            if (project == null || polity == null || renovationBudgetDeben <= 0f) return;

            if (polity.TreasurySilverDeben >= renovationBudgetDeben)
            {
                polity.TreasurySilverDeben -= renovationBudgetDeben;
                project.Repair(0.50f, currentDate, $"Major Renovation and Architectural Embellishment funded with {renovationBudgetDeben:F0} debens");

                chronicle?.RecordEvent(
                    0,
                    InternationalEventType.ProjectRenovated,
                    project.KingdomId,
                    project.SettlementId,
                    project.TerritoryId,
                    currentDate,
                    2,
                    $"Polity #{project.KingdomId} completed comprehensive renovation of {project.Name}");
            }
        }
    }
}
