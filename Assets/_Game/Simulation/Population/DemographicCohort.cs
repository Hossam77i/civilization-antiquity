using System;
using Game.International.Labor;

namespace Game.Simulation.Population
{
    public enum AgeBracket : byte
    {
        Child = 0,       // 0-12: Non-productive learners / dependents
        Youth = 1,       // 13-17: Apprentices / junior laborers
        Adult = 2,       // 18-50: Prime labor / soldiers / master craftsmen
        Elder = 3        // 51+: Senior advisors / master scholars / reduced manual labor
    }

    /// <summary>
    /// Represents a discrete, structured human capital cohort.
    /// People are never modeled as abstract scalar integers.
    /// Cohorts maintain real age, skill tier, education progress, health, and institutional affiliation.
    /// </summary>
    public sealed class DemographicCohort
    {
        public uint CohortId { get; init; }
        public uint KingdomId { get; init; }
        public uint SettlementId { get; init; }
        public ushort TerritoryId { get; init; }
        public AgeBracket AgeBracket { get; set; }
        public ProfessionCategory Profession { get; set; }
        public SkillTier SkillTier { get; set; }
        public uint Headcount { get; set; }
        public float EducationProgress { get; set; }      // 0.0 to 1.0 (towards next skill tier)
        public ushort ExperienceDays { get; set; }
        public float Health { get; set; }                 // 0.0 to 1.0
        public float FoodSatisfaction { get; set; }       // 0.0 to 1.0
        public uint AffiliatedWorkshopId { get; set; }    // 0 if agrarian or unassigned
        public uint AffiliatedFormationId { get; set; }   // 0 if civilian
        public bool IsForeignWorker { get; set; }

        public DemographicCohort(
            uint cohortId,
            uint kingdomId,
            uint settlementId,
            ushort territoryId,
            AgeBracket age,
            ProfessionCategory profession,
            SkillTier skill,
            uint headcount,
            bool isForeign = false)
        {
            CohortId = cohortId;
            KingdomId = kingdomId;
            SettlementId = settlementId;
            TerritoryId = territoryId;
            AgeBracket = age;
            Profession = profession;
            SkillTier = skill;
            Headcount = headcount;
            EducationProgress = 0f;
            ExperienceDays = 0;
            Health = 1.0f;
            FoodSatisfaction = 1.0f;
            AffiliatedWorkshopId = 0;
            AffiliatedFormationId = 0;
            IsForeignWorker = isForeign;
        }

        /// <summary>
        /// Accumulates training or experiential learning. Promotes to higher skill tier upon reaching 1.0.
        /// </summary>
        public bool AdvanceTraining(float progressDelta)
        {
            if (SkillTier == SkillTier.TierV_MasterExpert) return false;

            EducationProgress += progressDelta;
            if (EducationProgress >= 1.0f)
            {
                EducationProgress = 0f;
                SkillTier = (SkillTier)((byte)SkillTier + 1);
                return true; // Promoted!
            }
            return false;
        }
    }
}
