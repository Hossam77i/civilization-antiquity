using System;
using Game.International.Labor;

namespace Game.Simulation.Population
{
    /// <summary>
    /// Discrete individual human capital entity (LOD 0).
    /// Represents named specialists, master craftsmen, researchers, teachers, officers,
    /// merchants, rulers, foreign experts, and entrepreneurs.
    /// Free of engine dependencies; strictly deterministic.
    /// </summary>
    public sealed class IndividualAgentState
    {
        public uint AgentId { get; init; }
        public uint KingdomId { get; set; }
        public uint SettlementId { get; set; }
        public ushort TerritoryId { get; set; }
        public string Name { get; init; }
        public AgeBracket AgeBracket { get; set; }
        public ProfessionCategory Profession { get; set; }
        public SkillTier SkillTier { get; set; }
        public ushort ExperienceDays { get; set; }
        public float EducationProgress { get; set; }
        public float WealthSilverDeben { get; set; }
        public float Health { get; set; }
        public uint AffiliatedWorkshopId { get; set; }
        public uint AffiliatedFormationId { get; set; }
        public uint EmployerEnterpriseId { get; set; }
        public uint AffiliatedInstitutionId { get; set; }
        public string OfficeTitle { get; set; }
        public float Loyalty { get; set; } = 1.0f;
        public float CorruptionTendency { get; set; } = 0.0f;
        public float MonthlySalarySilverDeben { get; set; } = 0.0f;
        public bool IsForeignExpert { get; set; }
        public uint ActiveContractId { get; set; }

        public IndividualAgentState(
            uint agentId,
            uint kingdomId,
            uint settlementId,
            ushort territoryId,
            string name,
            AgeBracket age,
            ProfessionCategory profession,
            SkillTier skill,
            float initialWealth = 0f,
            bool isForeign = false)
        {
            AgentId = agentId;
            KingdomId = kingdomId;
            SettlementId = settlementId;
            TerritoryId = territoryId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            AgeBracket = age;
            Profession = profession;
            SkillTier = skill;
            ExperienceDays = 0;
            EducationProgress = 0f;
            WealthSilverDeben = initialWealth;
            Health = 1.0f;
            AffiliatedWorkshopId = 0;
            AffiliatedFormationId = 0;
            EmployerEnterpriseId = 0;
            IsForeignExpert = isForeign;
            ActiveContractId = 0;
        }

        public bool AdvanceTraining(float progressDelta)
        {
            if (SkillTier == SkillTier.TierV_MasterExpert) return false;

            EducationProgress += progressDelta;
            if (EducationProgress >= 1.0f)
            {
                EducationProgress = 0f;
                SkillTier = (SkillTier)((byte)SkillTier + 1);
                return true;
            }
            return false;
        }

        public void GainExperience(ushort days)
        {
            ExperienceDays = (ushort)Math.Min(ushort.MaxValue, ExperienceDays + days);
        }
    }
}
