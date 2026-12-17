using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Time;

namespace Game.Simulation.Monuments
{
    /// <summary>
    /// Executes physical construction progression across multi-stage engineering phases:
    /// SitePreparation -> Foundations -> PrimaryStructure -> SecondaryStructure ->
    /// RoofingAndFinishing -> DecorationAndAdornment -> FinalInspection -> CompletedActive.
    /// Consumes physically delivered materials, checks labor, and computes structural quality.
    /// Allocation-free in steady-state execution.
    /// </summary>
    public sealed class ProjectConstructionEngine
    {
        public void StepConstruction(
            MonumentProject project,
            ProjectSignificanceEngine significance,
            SimulationChronicle chronicle,
            HistoricalDate currentDate)
        {
            if (project == null || !project.IsActiveConstruction) return;

            int workers = project.TotalAssignedWorkers;
            if (workers <= 0)
            {
                project.BlockedDelayReason = "MissingWorkers";
                return; // No workers on site
            }

            // Check if required materials are available on site
            bool hasMaterials = true;
            CommodityType missingCommodity = CommodityType.None;
            foreach (var kvp in project.RequiredMaterials)
            {
                var commodity = kvp.Key;
                float consumed = project.GetConsumedMaterial(commodity);
                if (consumed >= kvp.Value * 0.99f)
                    continue; // Requirement fulfilled across previous construction phases

                float delivered = project.GetDeliveredMaterial(commodity);
                if (delivered <= 0.01f)
                {
                    hasMaterials = false;
                    missingCommodity = commodity;
                    break;
                }
            }

            if (!hasMaterials)
            {
                // Construction delayed due to missing materials (allocation-free label)
                project.BlockedDelayReason = missingCommodity switch
                {
                    CommodityType.LimestoneFlux => "MissingMaterial:LimestoneFlux",
                    CommodityType.CedarTimber => "MissingMaterial:CedarTimber",
                    CommodityType.CopperOre => "MissingMaterial:CopperOre",
                    CommodityType.BronzeIngot => "MissingMaterial:BronzeIngot",
                    CommodityType.BronzeWeapons => "MissingMaterial:BronzeWeapons",
                    _ => "MissingMaterial"
                };
                return;
            }

            project.BlockedDelayReason = string.Empty;

            // Calculate weekly progress speed
            // Influenced by worker count, complexity, and corruption
            float baseWeeklyRate = (workers / 500f) * (0.08f / project.DesignComplexity);
            float corruptionPenalty = 1.0f - (project.CorruptionRate * 0.50f);
            float effectiveRate = Math.Max(0.005f, baseWeeklyRate * corruptionPenalty);

            // Advance phase progress
            project.PhaseProgress += effectiveRate;
            project.TotalProgress = Math.Min(1.0f, project.TotalProgress + (effectiveRate / 7f));

            // Consume a fraction of delivered materials
            foreach (var kvp in project.RequiredMaterials)
            {
                var commodity = kvp.Key;
                float toConsume = kvp.Value * (effectiveRate / 7f);
                project.ConsumeMaterial(commodity, toConsume);
            }

            // Quality accumulation: master artisans and architects raise quality
            int skilledWorkers = project.GetAssignedLabor(LaborCohortType.MasterMason) +
                                 project.GetAssignedLabor(LaborCohortType.ArchitectEngineer) +
                                 project.GetAssignedLabor(LaborCohortType.SpecialistArtisan);

            if (skilledWorkers > 20)
            {
                project.StructuralQuality = Math.Min(1.0f, project.StructuralQuality + 0.001f);
            }

            // Phase completion check
            if (project.PhaseProgress >= 1.0f)
            {
                var completedPhase = project.CurrentPhase;
                project.AdvancePhase(currentDate);

                if (project.CurrentPhase == MonumentProjectPhase.CompletedActive)
                {
                    // Project FULLY COMPLETED!
                    project.AddHistoricalLayer(new HistoricalLayerRecord(
                        (uint)(project.HistoricalLayers.Count + 1),
                        currentDate,
                        project.KingdomId,
                        $"Grand project completed: {project.Name} ({project.SpecificType})",
                        qualityContribution: 0.15f,
                        significanceContribution: 25f));

                    // Evaluate Emergent Wonder status
                    significance?.EvaluateSignificance(project, chronicle, currentDate);

                    chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ProjectCompleted,
                        project.KingdomId,
                        project.SettlementId,
                        project.TerritoryId,
                        currentDate,
                        3,
                        $"Monuments milestone: {project.Name} completed in {project.SettlementId} with quality {project.StructuralQuality:F2}!");
                }
                else
                {
                    chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ProjectMilestoneReached,
                        project.KingdomId,
                        project.SettlementId,
                        project.TerritoryId,
                        currentDate,
                        1,
                        $"Project {project.Name} concluded {completedPhase} phase, commencing {project.CurrentPhase}.");
                }
            }
        }
    }
}
