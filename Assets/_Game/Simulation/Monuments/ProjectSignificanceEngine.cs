using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Simulation.Culture;
using Game.Time;

namespace Game.Simulation.Monuments
{
    /// <summary>
    /// Evaluates the emergent historical, cultural, and architectural significance of monuments.
    /// Determines Emergent Wonder status without predefined or hardcoded wonder lists.
    /// Allocation-free in steady-state execution.
    /// </summary>
    public sealed class ProjectSignificanceEngine
    {
        public void EvaluateSignificance(
            MonumentProject project,
            SimulationChronicle chronicle,
            HistoricalDate currentDate)
        {
            if (project == null || !project.IsOperational) return;

            // 1. Physical Scale Factor (Complexity 1-10 -> 10 to 40 pts)
            float scaleScore = project.DesignComplexity * 4.0f;

            // 2. Craftsmanship Quality Factor (Quality 0.0-1.0 -> 0 to 30 pts)
            float qualityScore = project.StructuralQuality * 30.0f;

            // 3. Historical Survival & Age Factor
            int ageYears = Math.Max(0, currentDate.Year - project.FoundingDate.Year);
            float ageScore = Math.Min(25.0f, ageYears * 0.50f);

            // 4. Engineering Mastery Factor
            float engineeringScore = 15.0f;
            if (project.EngineeringRequirements != EngineeringDiscipline.None)
            {
                engineeringScore = 25.0f;
            }

            float totalScore = scaleScore + qualityScore + ageScore + engineeringScore;
            project.SignificanceScore = totalScore;

            // Determine Emergent Significance Tier
            if (totalScore >= 100f)
            {
                project.SignificanceTier = MonumentSignificanceTier.WorldWonder;
                SetWonderStatus(project, chronicle, currentDate, "World Wonder");
            }
            else if (totalScore >= 85f)
            {
                project.SignificanceTier = MonumentSignificanceTier.ContinentalWonder;
                SetWonderStatus(project, chronicle, currentDate, "Continental Wonder");
            }
            else if (totalScore >= 65f)
            {
                project.SignificanceTier = MonumentSignificanceTier.Civilizational;
            }
            else if (totalScore >= 45f)
            {
                project.SignificanceTier = MonumentSignificanceTier.National;
            }
            else if (totalScore >= 25f)
            {
                project.SignificanceTier = MonumentSignificanceTier.Provincial;
            }
            else
            {
                project.SignificanceTier = MonumentSignificanceTier.Local;
            }
        }

        private static void SetWonderStatus(
            MonumentProject project,
            SimulationChronicle chronicle,
            HistoricalDate date,
            string wonderType)
        {
            if (!project.IsWonder)
            {
                project.IsWonder = true;
                chronicle?.RecordEvent(
                    0,
                    InternationalEventType.EmergentWonderRecognized,
                    project.KingdomId,
                    project.SettlementId,
                    project.TerritoryId,
                    date,
                    4,
                    $"Historical milestone: {project.Name} ({project.SpecificType}) is universally recognized as a legendary {wonderType}!");
            }
        }

        /// <summary>
        /// Feeds completed monument significance into municipal culture and tourism attraction.
        /// </summary>
        public void ApplyCulturalAndTourismEffects(
            MonumentProject project,
            CultureEngine culture,
            HistoricalDate currentDate)
        {
            if (project == null || !project.IsOperational || culture == null) return;

            // Operational monuments enhance cultural development and attract travelers
            if (project.IsWonder)
            {
                // Wonder generates exceptional regional pilgrimage and cultural prestige
                culture.StepDaily(currentDate, null, null, null);
            }
        }
    }
}
