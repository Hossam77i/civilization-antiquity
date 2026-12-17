using System;
using Game.International.Labor;

namespace Game.Science.Economics
{
    /// <summary>
    /// Explicit specification of the capital and working reserve required to adopt and operate a capability.
    /// Distinguishes sunk fixed retooling capital from recurring operational working capital.
    /// </summary>
    public readonly struct InvestmentRequirement
    {
        public readonly float InitialCapitalDeben;
        public readonly float RequiredWorkingCapitalDeben;
        public readonly float ContingencyCapitalDeben;
        public readonly float TotalRequiredCapitalDeben;

        public readonly int RequiredArtisanHeadcount;
        public readonly SkillTier RequiredMinSkill;
        public readonly float AmortizationHorizonYears;

        public InvestmentRequirement(
            float initialCapital,
            float workingCapital,
            float contingencyCapital,
            int requiredArtisans,
            SkillTier minSkill,
            float amortizationYears = 3.0f)
        {
            InitialCapitalDeben = MathF.Max(0f, initialCapital);
            RequiredWorkingCapitalDeben = MathF.Max(0f, workingCapital);
            ContingencyCapitalDeben = MathF.Max(0f, contingencyCapital);
            TotalRequiredCapitalDeben = InitialCapitalDeben + RequiredWorkingCapitalDeben + ContingencyCapitalDeben;

            RequiredArtisanHeadcount = Math.Max(1, requiredArtisans);
            RequiredMinSkill = minSkill;
            AmortizationHorizonYears = MathF.Max(1.0f, amortizationYears);
        }
    }
}
