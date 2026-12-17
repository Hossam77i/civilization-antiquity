using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.International.Research;
using Game.Simulation.Chronicle;
using Game.Time;

namespace Game.Simulation.Engines
{
    /// <summary>
    /// Governs scholarly research progression and advances technology adoption stages.
    /// Closes the causal link between scholar progress and industrial manufacturing capability.
    /// Free of LINQ allocations.
    /// </summary>
    public static class TechnologyEffectHelper
    {
        public static bool IsUnlocked(IReadOnlyList<TechnologyState> technologies, uint kingdomId, ushort techId)
        {
            if (technologies == null || techId == 0) return false;
            for (int i = 0; i < technologies.Count; i++)
            {
                var t = technologies[i];
                if (t != null && t.KingdomId == kingdomId && t.TechnologyId == techId && t.CanManufacture)
                    return true;
            }
            return false;
        }

        public static float GetAgricultureYieldMultiplier(
            IReadOnlyList<TechnologyState> technologies,
            uint kingdomId,
            NileFloodSeverity floodSeverity = NileFloodSeverity.OptimalInundation)
        {
            if (technologies == null) return 1.0f;
            float bonus = 0f;
            if (IsUnlocked(technologies, kingdomId, 2)) bonus += 0.15f; // Basin Inundation Control
            if (IsUnlocked(technologies, kingdomId, 6))
                bonus += (floodSeverity == NileFloodSeverity.LowDrought ? 0.28f : 0.12f); // Shaduf offsets droughts
            if (IsUnlocked(technologies, kingdomId, 10)) bonus += 0.10f; // Sothic Calendar & Nilometer
            if (IsUnlocked(technologies, kingdomId, 4)) bonus += 0.08f; // Mudbrick Vaulted Granaries save grain
            return 1.0f + bonus;
        }

        public static float GetHydrologyMoistureBonus(IReadOnlyList<TechnologyState> technologies, uint kingdomId)
        {
            if (technologies == null) return 1.0f;
            float bonus = 0f;
            if (IsUnlocked(technologies, kingdomId, 2)) bonus += 0.08f;
            if (IsUnlocked(technologies, kingdomId, 6)) bonus += 0.12f;
            return 1.0f + bonus;
        }

        public static float GetCraftEfficiencyMultiplier(
            IReadOnlyList<TechnologyState> technologies,
            uint kingdomId,
            ushort craftId)
        {
            if (technologies == null) return 1.0f;
            float bonus = 0f;
            if (IsUnlocked(technologies, kingdomId, 1)) bonus += (craftId == 1 ? 0.22f : 0.10f); // Bronze tools & casting
            if (IsUnlocked(technologies, kingdomId, 9) && craftId == 1) bonus += 0.14f; // Malachite smelting
            if (IsUnlocked(technologies, kingdomId, 5) && craftId == 6) bonus += 0.25f; // Wheel-thrown pottery
            if (IsUnlocked(technologies, kingdomId, 11) && craftId == 5) bonus += 0.25f; // Royal linen weaving
            if (IsUnlocked(technologies, kingdomId, 14)) bonus += 0.12f; // Faience & fine guild technique
            return 1.0f + bonus;
        }

        public static float GetTaxAdministrationBonus(IReadOnlyList<TechnologyState> technologies, uint kingdomId)
        {
            if (technologies == null) return 0f;
            float bonus = 0f;
            if (IsUnlocked(technologies, kingdomId, 3)) bonus += 0.10f; // Hieroglyphic Administration
            if (IsUnlocked(technologies, kingdomId, 13)) bonus += 0.12f; // Scribal Granary Accounting
            return bonus;
        }

        public static float GetCorruptionReductionBonus(IReadOnlyList<TechnologyState> technologies, uint kingdomId)
        {
            if (technologies == null) return 0f;
            return IsUnlocked(technologies, kingdomId, 13) ? 0.03f : 0f;
        }

        public static float GetConstructionSpeedMultiplier(IReadOnlyList<TechnologyState> technologies, uint kingdomId)
        {
            if (technologies == null) return 1.0f;
            float bonus = 0f;
            if (IsUnlocked(technologies, kingdomId, 4)) bonus += 0.15f; // Mudbrick vaulting
            if (IsUnlocked(technologies, kingdomId, 7)) bonus += 0.30f; // Ashlar stone masonry
            return 1.0f + bonus;
        }

        public static float GetMaritimeTransitMultiplier(IReadOnlyList<TechnologyState> technologies, uint kingdomId)
        {
            if (technologies == null) return 1.0f;
            return IsUnlocked(technologies, kingdomId, 8) ? 1.28f : 1.0f; // Cedar seagoing galleys
        }

        public static float GetMaritimeRiskMultiplier(IReadOnlyList<TechnologyState> technologies, uint kingdomId)
        {
            if (technologies == null) return 1.0f;
            return IsUnlocked(technologies, kingdomId, 8) ? 0.65f : 1.0f;
        }

        public static float GetMilitaryReadinessBonus(IReadOnlyList<TechnologyState> technologies, uint kingdomId)
        {
            if (technologies == null) return 0f;
            float bonus = 0f;
            if (IsUnlocked(technologies, kingdomId, 15)) bonus += 0.15f; // Bronze scale armor & khopesh
            if (IsUnlocked(technologies, kingdomId, 12)) bonus += 0.20f; // Composite bow & war chariot
            return bonus;
        }
    }

    public sealed class ResearchEngine
    {
        public void ExecuteWeeklyResearch(
            IList<ResearchProject> projects,
            IList<TechnologyState> technologies,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null,
            float literacyResearchMultiplier = 1.0f)
        {
            if (projects == null) return;

            for (int i = 0; i < projects.Count; i++)
            {
                var project = projects[i];

                TechnologyState targetTech = null;
                if (technologies != null)
                {
                    for (int t = 0; t < technologies.Count; t++)
                    {
                        if (technologies[t].TechnologyId == project.ProjectId)
                        {
                            targetTech = technologies[t];
                            break;
                        }
                    }
                }

                if (project.IsCompleted)
                {
                    // Reconcile if completed via monthly fiscal disbursement
                    if (targetTech != null && !targetTech.CanManufacture && targetTech.ArePrerequisitesMet(technologies))
                    {
                        targetTech.Stage = TechnologyAdoptionStage.InitialProductionCapability;
                        targetTech.TheoreticalKnowledgeProgress = 1.0f;
                        targetTech.PrototypeTestingProgress = 1.0f;
                        targetTech.HasToolingAndMolds = true;
                        chronicle?.RecordEvent(0, InternationalEventType.TechnologyAdopted, 1, 1, 1, currentDate, 3,
                            $"Scholars complete research on {project.Identifier}; technology capability unlocks production!");
                    }
                    continue;
                }

                if (targetTech != null && !targetTech.ArePrerequisitesMet(technologies))
                {
                    continue;
                }

                int scholars = 0;
                var participants = project.Participants;
                for (int p = 0; p < participants.Count; p++)
                {
                    scholars += participants[p].ContributedScholarsCount;
                }

                float mult = Math.Clamp(literacyResearchMultiplier, 0.8f, 1.8f);
                project.AdvanceProgress(scholars * 0.75f * mult, scholars * 0.50f * mult);

                if (targetTech != null)
                {
                    if (project.RequiredTheoreticalProgress > 0f)
                        targetTech.TheoreticalKnowledgeProgress = Math.Clamp(project.AccumulatedTheoreticalProgress / project.RequiredTheoreticalProgress, 0f, 1f);
                    if (project.RequiredExperimentalProgress > 0f)
                        targetTech.PrototypeTestingProgress = Math.Clamp(project.AccumulatedExperimentalProgress / project.RequiredExperimentalProgress, 0f, 1f);
                }

                if (project.IsCompleted)
                {
                    // Find and advance the corresponding TechnologyState
                    if (targetTech != null)
                    {
                        targetTech.Stage = TechnologyAdoptionStage.InitialProductionCapability;
                        targetTech.TheoreticalKnowledgeProgress = 1.0f;
                        targetTech.PrototypeTestingProgress = 1.0f;
                        targetTech.HasToolingAndMolds = true;
                    }

                    chronicle?.RecordEvent(0, InternationalEventType.TechnologyAdopted, 1, 1, 1, currentDate, 3,
                        $"Scholars complete research on {project.Identifier}; technology capability unlocks production!");
                }
            }
        }
    }
}
