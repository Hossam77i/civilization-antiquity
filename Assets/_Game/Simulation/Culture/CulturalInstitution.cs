using System;

namespace Game.Simulation.Culture
{
    /// <summary>
    /// Formal cultural and educational establishment (temple complex, scribal academy, guild sanctuary).
    /// Anchors cultural persistence, codifies knowledge, and projects regional prestige.
    /// </summary>
    public sealed class CulturalInstitution
    {
        public uint InstitutionId { get; init; }
        public uint SettlementId { get; init; }
        public string Name { get; set; }
        public CulturalInstitutionType Type { get; init; }
        public byte Tier { get; set; }
        public uint StaffHeadcount { get; set; }
        public float StaffPrestige { get; set; }          // 0.0 to 1.0 (scholar/priest tier)
        public float MonthlyUpkeepDeben { get; set; }
        public uint PrimaryElementId { get; set; }
        public float DiffusionBonusMultiplier { get; set; } // Accelerates local cultural diffusion
        public float TourismAttractiveness { get; set; }     // Feeds into municipal tourism draw

        public CulturalInstitution(
            uint institutionId,
            uint settlementId,
            string name,
            CulturalInstitutionType type,
            byte tier = 1,
            uint staffHeadcount = 20,
            float staffPrestige = 0.50f,
            float monthlyUpkeepDeben = 15f,
            uint primaryElementId = 0,
            float diffusionBonusMultiplier = 1.30f,
            float tourismAttractiveness = 25f)
        {
            InstitutionId = institutionId;
            SettlementId = settlementId;
            Name = name;
            Type = type;
            Tier = tier;
            StaffHeadcount = staffHeadcount;
            StaffPrestige = staffPrestige;
            MonthlyUpkeepDeben = monthlyUpkeepDeben;
            PrimaryElementId = primaryElementId;
            DiffusionBonusMultiplier = diffusionBonusMultiplier;
            TourismAttractiveness = tourismAttractiveness;
        }

        public float CalculatePrestigeScore()
        {
            return (Tier * 15f) + (StaffHeadcount * 0.2f) + (StaffPrestige * 30f);
        }
    }
}
