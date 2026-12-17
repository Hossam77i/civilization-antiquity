using System;

namespace Game.Simulation.Governance
{
    /// <summary>
    /// Royal minister, governor, or advisor serving the sovereign court.
    /// Not merely a decorative portrait: competence, loyalty, and integrity causally
    /// determine policy execution speed, corruption loss, and bureaucratic friction.
    /// </summary>
    public sealed class GovernanceOfficial
    {
        public uint OfficialId { get; init; }
        public string Name { get; init; }
        public string Title { get; set; }
        public GovernancePortfolioType AssignedPortfolio { get; set; }
        public uint FactionId { get; set; }

        // Core Operational Attributes (0.0 to 1.0)
        public float Competence { get; set; }          // Skill in organizing scribes, logistics, and enforcement
        public float Loyalty { get; set; }             // Devotion to the sovereign vs personal/faction interests
        public float Integrity { get; set; }           // Resistance to bribery and embezzlement (1.0 = honest, 0.0 = corrupt)
        public float PoliticalInfluence { get; set; }  // Standing among nobility and priesthood
        public int ExperienceYears { get; set; }
        public AdvisorPersonalityTrait Trait { get; set; }

        public bool IsAssigned => AssignedPortfolio != GovernancePortfolioType.None;

        public GovernanceOfficial(
            uint officialId,
            string name,
            string title,
            GovernancePortfolioType portfolio,
            float competence,
            float loyalty,
            float integrity,
            AdvisorPersonalityTrait trait,
            uint factionId = 1,
            int experienceYears = 10)
        {
            OfficialId = officialId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Title = title ?? "Royal Minister";
            AssignedPortfolio = portfolio;
            Competence = Math.Clamp(competence, 0.05f, 1.0f);
            Loyalty = Math.Clamp(loyalty, 0.05f, 1.0f);
            Integrity = Math.Clamp(integrity, 0.0f, 1.0f);
            Trait = trait;
            FactionId = factionId;
            ExperienceYears = Math.Max(0, experienceYears);
            PoliticalInfluence = 0.50f;
        }

        /// <summary>
        /// Evaluates how much this official supports a given policy or edict based on their personality and interests.
        /// Returns -1.0 (firm opposition) to +1.0 (enthusiastic backing).
        /// </summary>
        public float EvaluatePolicySupport(string actionName, bool costsTreasury, bool benefitsMilitary, bool benefitsPriesthood)
        {
            float support = Loyalty * 0.5f;

            switch (Trait)
            {
                case AdvisorPersonalityTrait.ConservativeTraditionalist:
                    if (benefitsPriesthood) support += 0.35f;
                    if (costsTreasury) support -= 0.20f;
                    break;
                case AdvisorPersonalityTrait.MilitantHawk:
                    if (benefitsMilitary) support += 0.40f;
                    break;
                case AdvisorPersonalityTrait.PragmaticTechnocrat:
                    support += Competence * 0.30f;
                    break;
                case AdvisorPersonalityTrait.CorruptEmbezzler:
                    if (costsTreasury) support += 0.25f; // Siphoning opportunity
                    support -= Loyalty * 0.30f;
                    break;
                case AdvisorPersonalityTrait.ZealousReformer:
                    support += 0.25f;
                    break;
            }

            return Math.Clamp(support, -1.0f, 1.0f);
        }

        /// <summary>
        /// Computes treasury leakage (embezzlement) when public funds pass through this official's portfolio.
        /// </summary>
        public float CalculateEmbezzlementLoss(float allocatedBudget)
        {
            if (Integrity >= 0.85f) return 0f;
            float corruptionRate = (1.0f - Integrity) * 0.25f; // Up to 25% budget siphoned if completely corrupt
            return allocatedBudget * corruptionRate;
        }

        /// <summary>
        /// Generates a contextual advisory recommendation for an emergent situation.
        /// </summary>
        public string GetAdvisoryRecommendation(SituationCategory category) => category switch
        {
            SituationCategory.FamineAndSubsistence => Trait switch
            {
                AdvisorPersonalityTrait.ConservativeTraditionalist => "Open the Temple granaries and sacrifice bulls to Hapi to summon the floodwaters.",
                AdvisorPersonalityTrait.MilitantHawk => "Requisition grain reserves from merchant guilds by royal martial edict.",
                _ => "Release grain from the royal silos at regulated spot prices and commission canal dredging."
            },
            SituationCategory.EpidemicAndSanitation => "Enact quarantine on the affected quarters and dispatch temple physicians with myrrh and honey washes.",
            SituationCategory.MilitaryInsecurity => "Mobilize border garrison formations and reinforce mudbrick watchtowers.",
            SituationCategory.FactionalDiscord => "Grant commercial privileges to merchant guild elders to divide opposition.",
            _ => "Commission royal scribes to investigate and prepare administrative recommendations."
        };
    }
}
