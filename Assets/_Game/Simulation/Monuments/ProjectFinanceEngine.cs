using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Simulation.Government;
using Game.Simulation.Politics;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Monuments
{
    /// <summary>
    /// Manages capital disbursement, royal treasury withdrawals, elite financial sponsorship,
    /// and construction corruption skimming for Great Projects.
    /// Allocation-free in steady-state execution.
    /// </summary>
    public sealed class ProjectFinanceEngine
    {
        public bool StepFinancing(
            MonumentProject project,
            PolityState polity,
            PoliticsEngine politics,
            SimulationChronicle chronicle,
            HistoricalDate currentDate)
        {
            if (project == null || !project.IsActiveConstruction) return true;

            // Civic urban projects allocate and spend their budget upfront; skip recurring finance charges.
            if (project.AllocatedBudgetDeben > 0f && project.SpentBudgetDeben >= project.AllocatedBudgetDeben - 0.01f)
            {
                return true;
            }

            float monthlyNeed = project.AllocatedBudgetDeben / (5f * 12f); // Distributed over ~5 years
            if (monthlyNeed <= 0f) monthlyNeed = 20f;
            float weeklyNeed = monthlyNeed / 4f;
            if (project.AllocatedBudgetDeben > 0f)
            {
                weeklyNeed = Math.Min(weeklyNeed, Math.Max(0f, project.AllocatedBudgetDeben - project.SpentBudgetDeben));
            }

            if (polity != null)
            {
                if (polity.TreasurySilverDeben >= weeklyNeed)
                {
                    polity.TreasurySilverDeben -= weeklyNeed;
                    project.SpentBudgetDeben += weeklyNeed;

                    // Evaluate corruption skimming
                    if (project.CorruptionRate > 0.05f)
                    {
                        float skimmed = weeklyNeed * (project.CorruptionRate * 0.40f);
                        project.CorruptionSkimmedDeben += skimmed;

                        // Corrupt profits enrich elite factions in politics engine
                        if (politics != null)
                        {
                            var polState = politics.GetPolityPolitics(project.KingdomId);
                            var elite = polState?.GetSocialGroup(SocialGroupType.AristocraticLandowners);
                            if (elite != null)
                            {
                                elite.WealthSilverDeben += skimmed;
                            }
                        }

                        // Quality penalty from substandard materials & diversion
                        project.StructuralQuality = Math.Max(0.15f, project.StructuralQuality - 0.002f);
                    }

                    return true;
                }
                else
                {
                    // Treasury insolvent! Project stalls
                    project.CurrentPhase = MonumentProjectPhase.Suspended;

                    chronicle?.RecordEvent(
                        0,
                        InternationalEventType.ProjectConstructionDelayed,
                        project.KingdomId,
                        project.SettlementId,
                        project.TerritoryId,
                        currentDate,
                        2,
                        $"Construction of {project.Name} suspended due to treasury insolvency.");

                    return false;
                }
            }

            return true;
        }

        public void InjectExternalSubsidies(
            MonumentProject project,
            uint donorKingdomId,
            float silverDeben,
            HistoricalDate currentDate,
            SimulationChronicle chronicle)
        {
            if (project == null || silverDeben <= 0f) return;

            project.AllocatedBudgetDeben += silverDeben;
            project.AddHistoricalLayer(new HistoricalLayerRecord(
                (uint)(project.HistoricalLayers.Count + 1),
                currentDate,
                donorKingdomId,
                $"Foreign subsidy of {silverDeben:F0} debens contributed by Kingdom #{donorKingdomId}.",
                qualityContribution: 0.02f,
                significanceContribution: 8f));

            chronicle?.RecordEvent(
                0,
                InternationalEventType.TributePaid,
                donorKingdomId,
                project.KingdomId,
                project.TerritoryId,
                currentDate,
                2,
                $"Kingdom #{donorKingdomId} donated {silverDeben:F0} silver debens to Great Project {project.Name}");
        }
    }
}
