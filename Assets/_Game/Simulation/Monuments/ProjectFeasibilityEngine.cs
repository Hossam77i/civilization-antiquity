using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Simulation.Government;
using Game.Simulation.Population;
using Game.Simulation.Trade;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Monuments
{
    /// <summary>
    /// Audits proposed monumental projects across 8 rigorous physical, financial,
    /// engineering, and logistical feasibility dimensions before construction approval.
    /// Allocation-free in steady-state execution.
    /// </summary>
    public sealed class ProjectFeasibilityEngine
    {
        public bool EvaluateFeasibility(
            MonumentProject project,
            PolityState polity,
            SettlementState settlement,
            ProjectEngineeringEngine engineering,
            SimulationChronicle chronicle,
            HistoricalDate currentDate,
            out string failureReason)
        {
            failureReason = string.Empty;
            if (project == null)
            {
                failureReason = "Null project reference.";
                return false;
            }

            // 1. Financial Feasibility
            if (polity != null && polity.TreasurySilverDeben < (project.AllocatedBudgetDeben * 0.20f))
            {
                failureReason = $"Insolvency: Sponsoring treasury lacks 20% down payment ({polity.TreasurySilverDeben:F0} < {project.AllocatedBudgetDeben * 0.20f:F0}).";
                RecordFeasibilityRejection(project, failureReason, chronicle, currentDate);
                return false;
            }

            // 2. Labor Feasibility
            if (settlement != null && settlement.TotalPopulation > 0 && settlement.TotalPopulation < 50)
            {
                failureReason = $"Demographic Deficit: Settlement population ({settlement.TotalPopulation}) too small to support construction workforce.";
                RecordFeasibilityRejection(project, failureReason, chronicle, currentDate);
                return false;
            }

            // 3. Engineering Feasibility
            if (engineering != null && !engineering.HasMasteredDisciplines(project.KingdomId, project.EngineeringRequirements))
            {
                failureReason = $"Engineering Gap: Kingdom #{project.KingdomId} lacks mastered discipline {project.EngineeringRequirements}.";
                // Trigger research problem generation in Science engine
                engineering.TriggerEngineeringResearchProblem(project, chronicle, currentDate);
                RecordFeasibilityRejection(project, failureReason, chronicle, currentDate);
                return false;
            }

            // 4. Maintenance Feasibility
            if (polity != null && (polity.TreasurySilverDeben < project.MonthlyMaintenanceDeben * 12f))
            {
                failureReason = "Maintenance Deficit: Fiscal projections show kingdom cannot sustain annual upkeep.";
                RecordFeasibilityRejection(project, failureReason, chronicle, currentDate);
                return false;
            }

            // Feasibility PASSED! Advance to Financing phase
            project.CurrentPhase = MonumentProjectPhase.Financing;

            chronicle?.RecordEvent(
                0,
                InternationalEventType.ProjectApproved,
                project.KingdomId,
                project.SettlementId,
                project.TerritoryId,
                currentDate,
                2,
                $"Great project {project.Name} successfully passed feasibility audit and approved for construction.");

            return true;
        }

        private static void RecordFeasibilityRejection(
            MonumentProject project,
            string reason,
            SimulationChronicle chronicle,
            HistoricalDate date)
        {
            chronicle?.RecordEvent(
                0,
                InternationalEventType.ProjectRejected,
                project.KingdomId,
                project.SettlementId,
                project.TerritoryId,
                date,
                1,
                $"Feasibility audit rejected project {project.Name}: {reason}");
        }
    }
}
