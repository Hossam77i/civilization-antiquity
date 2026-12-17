using System;
using Game.Simulation.Government;

namespace Game.Simulation.Politics
{
    /// <summary>
    /// Comprehensive state of the sovereign ruler.
    /// Captures personal competencies, multi-dimensional legitimacy sources,
    /// dynastic pedigree, regency status, and policy execution capability.
    /// Never collapses authority into a single arbitrary score.
    /// </summary>
    public sealed class RulerState
    {
        public uint AgentId { get; init; }
        public uint KingdomId { get; init; }
        public string Name { get; init; }
        public uint DynastyId { get; init; }
        public int AgeYears { get; set; }
        public float Health { get; set; }                 // 0.0 to 1.0
        public int RuleDurationDays { get; set; }
        public bool IsAlive { get; set; }
        public bool IsMinor => AgeYears < 16;
        public uint RegentAgentId { get; set; }

        // Personal Competencies (0.0 to 1.0)
        public float MilitaryCompetence { get; set; }
        public float AdministrativeSkill { get; set; }
        public float DiplomaticFinesse { get; set; }
        public float PietyScore { get; set; }
        public float CrueltyOrLeniency { get; set; }       // 0.0 = benevolent/lenient, 1.0 = ruthless iron-fist

        // Multi-dimensional Legitimacy Dimensions (0.0 to 1.0)
        public float DynasticLegitimacy { get; set; }
        public float ReligiousLegitimacy { get; set; }
        public float MilitaryLegitimacy { get; set; }
        public float TraditionalLegitimacy { get; set; }
        public float PopularLegitimacy { get; set; }
        public float AdministrativeLegitimacy { get; set; }
        public float EconomicLegitimacy { get; set; }

        public RulerState(
            uint agentId,
            uint kingdomId,
            string name,
            uint dynastyId,
            int initialAge,
            float initialHealth = 1.0f,
            float militarySkill = 0.70f,
            float adminSkill = 0.70f,
            float diplomaticSkill = 0.70f)
        {
            AgentId = agentId;
            KingdomId = kingdomId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            DynastyId = dynastyId;
            AgeYears = Math.Max(1, initialAge);
            Health = Math.Clamp(initialHealth, 0.0f, 1.0f);
            RuleDurationDays = 0;
            IsAlive = true;
            RegentAgentId = 0;

            MilitaryCompetence = Math.Clamp(militarySkill, 0.0f, 1.0f);
            AdministrativeSkill = Math.Clamp(adminSkill, 0.0f, 1.0f);
            DiplomaticFinesse = Math.Clamp(diplomaticSkill, 0.0f, 1.0f);
            PietyScore = 0.80f;
            CrueltyOrLeniency = 0.30f;

            // Baseline historical legitimacies
            DynasticLegitimacy = 0.85f;
            ReligiousLegitimacy = 0.85f;
            MilitaryLegitimacy = 0.75f;
            TraditionalLegitimacy = 0.80f;
            PopularLegitimacy = 0.70f;
            AdministrativeLegitimacy = 0.75f;
            EconomicLegitimacy = 0.70f;
        }

        /// <summary>
        /// Computes composite sovereign legitimacy across all 7 historical dimensions.
        /// Zero allocations.
        /// </summary>
        public float CalculateCompositeLegitimacy()
        {
            return
                (DynasticLegitimacy * 0.20f) +
                (ReligiousLegitimacy * 0.20f) +
                (MilitaryLegitimacy * 0.15f) +
                (TraditionalLegitimacy * 0.15f) +
                (PopularLegitimacy * 0.10f) +
                (AdministrativeLegitimacy * 0.10f) +
                (EconomicLegitimacy * 0.10f);
        }

        /// <summary>
        /// Causal execution capability: A brilliant ruler with alienated factions or collapsed administration
        /// cannot effectively execute decrees.
        /// </summary>
        public float CalculateExecutionCapability(float baseAdminCapacity, float averageFactionLoyalty)
        {
            float rulerFactor = 0.40f + (0.60f * AdministrativeSkill);
            float factionFactor = 0.30f + (0.70f * Math.Clamp(averageFactionLoyalty, 0.0f, 1.0f));
            return Math.Clamp(baseAdminCapacity * rulerFactor * factionFactor, 0.05f, 1.0f);
        }

        /// <summary>
        /// Advances ruler biological age and handles age-related senescence.
        /// </summary>
        public void StepMonthly()
        {
            if (!IsAlive) return;
            RuleDurationDays += 30;

            if (RuleDurationDays % 360 == 0)
            {
                AgeYears++;
                if (AgeYears > 55)
                {
                    // Natural senescence
                    float agePenalty = (AgeYears - 55) * 0.015f;
                    Health = Math.Max(0.0f, Health - agePenalty);
                    if (Health <= 0.01f)
                    {
                        IsAlive = false;
                    }
                }
            }
        }
    }
}
