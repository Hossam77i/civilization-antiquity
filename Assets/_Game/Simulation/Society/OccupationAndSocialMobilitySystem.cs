using System;
using System.Collections.Generic;

namespace Game.Simulation.Society
{
    public sealed class SocialStatusProfile
    {
        public SocialStratumType Stratum { get; init; }
        public float EconomicWealth { get; set; }
        public float PoliticalInfluence { get; set; }
        public float SocialStatus { get; set; }
        public float LegalPrivilege { get; set; }
        public float MilitaryPrestige { get; set; }
        public float ReligiousAuthority { get; set; }

        public SocialStatusProfile(
            SocialStratumType stratum,
            float wealth,
            float influence,
            float status,
            float privilege,
            float prestige,
            float authority)
        {
            Stratum = stratum;
            EconomicWealth = wealth;
            PoliticalInfluence = influence;
            SocialStatus = status;
            LegalPrivilege = privilege;
            MilitaryPrestige = prestige;
            ReligiousAuthority = authority;
        }

        public static SocialStatusProfile CreateDefault(SocialStratumType stratum)
        {
            return stratum switch
            {
                SocialStratumType.UntouchableBondsperson => new SocialStatusProfile(stratum, 0.05f, 0.00f, 0.05f, 0.00f, 0.00f, 0.00f),
                SocialStratumType.RuralPeasantry => new SocialStatusProfile(stratum, 0.20f, 0.10f, 0.25f, 0.20f, 0.15f, 0.10f),
                SocialStratumType.UrbanArtisanat => new SocialStatusProfile(stratum, 0.45f, 0.25f, 0.50f, 0.40f, 0.20f, 0.15f),
                SocialStratumType.MercantileBurghers => new SocialStatusProfile(stratum, 0.80f, 0.40f, 0.60f, 0.55f, 0.15f, 0.10f),
                SocialStratumType.BureaucraticScribes => new SocialStatusProfile(stratum, 0.60f, 0.70f, 0.75f, 0.80f, 0.20f, 0.35f),
                SocialStratumType.PriestlyOrder => new SocialStatusProfile(stratum, 0.65f, 0.75f, 0.90f, 0.85f, 0.10f, 0.95f),
                SocialStratumType.AristocraticNobility => new SocialStatusProfile(stratum, 0.90f, 0.90f, 0.95f, 0.95f, 0.85f, 0.40f),
                SocialStratumType.RulingDynasty => new SocialStatusProfile(stratum, 1.00f, 1.00f, 1.00f, 1.00f, 0.95f, 0.90f),
                _ => new SocialStatusProfile(stratum, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f)
            };
        }
    }

    /// <summary>
    /// Models occupational distributions, multi-dimensional social status, upward and downward social mobility,
    /// and elite reproduction versus decline.
    /// Invariant: Status dimensions are strictly differentiated; wealth != political power != religious authority.
    /// </summary>
    public sealed class OccupationAndSocialMobilitySystem
    {
        private readonly Dictionary<SocialStratumType, SocialStatusProfile> _profiles = new();
        private readonly Dictionary<SocialStratumType, int> _stratumHeadcounts = new();

        public IReadOnlyDictionary<SocialStratumType, SocialStatusProfile> StatusProfiles => _profiles;
        public IReadOnlyDictionary<SocialStratumType, int> StratumHeadcounts => _stratumHeadcounts;

        public int TotalUpwardMobilityTransitions { get; set; }
        public int TotalDownwardMobilityTransitions { get; set; }
        public float EliteDecayRisk { get; set; }

        public OccupationAndSocialMobilitySystem()
        {
            InitializeDefaultProfiles();
        }

        private void InitializeDefaultProfiles()
        {
            _profiles.Clear();
            _stratumHeadcounts.Clear();

            foreach (SocialStratumType type in Enum.GetValues(typeof(SocialStratumType)))
            {
                _profiles[type] = SocialStatusProfile.CreateDefault(type);
                _stratumHeadcounts[type] = 0;
            }

            // Default Bronze Age baseline headcounts for a typical 5,000 population polity
            _stratumHeadcounts[SocialStratumType.UntouchableBondsperson] = 300;
            _stratumHeadcounts[SocialStratumType.RuralPeasantry] = 3400;
            _stratumHeadcounts[SocialStratumType.UrbanArtisanat] = 700;
            _stratumHeadcounts[SocialStratumType.MercantileBurghers] = 250;
            _stratumHeadcounts[SocialStratumType.BureaucraticScribes] = 150;
            _stratumHeadcounts[SocialStratumType.PriestlyOrder] = 120;
            _stratumHeadcounts[SocialStratumType.AristocraticNobility] = 70;
            _stratumHeadcounts[SocialStratumType.RulingDynasty] = 10;
        }

        public void Clear()
        {
            InitializeDefaultProfiles();
            TotalUpwardMobilityTransitions = 0;
            TotalDownwardMobilityTransitions = 0;
            EliteDecayRisk = 0.05f;
        }

        public void RestoreStratumHeadcount(SocialStratumType type, int count)
        {
            _stratumHeadcounts[type] = Math.Max(0, count);
        }

        public int GetHeadcount(SocialStratumType type) => _stratumHeadcounts.TryGetValue(type, out int val) ? val : 0;

        /// <summary>
        /// Monthly social mobility dynamics.
        /// Upward: Literacy + Savings + Apprenticeship.
        /// Downward: Debt default + Destitution + War casualties.
        /// </summary>
        public void StepMonthlyMobility(
            float literacyRate,
            float averageWealthDeben,
            float debtDistressRatio,
            float famineSeverity,
            bool hasDebtAbolitionReform)
        {
            // 1. Upward Mobility: Peasants with literacy becoming artisans or scribes
            int peasantCount = GetHeadcount(SocialStratumType.RuralPeasantry);
            if (peasantCount > 100 && literacyRate > 0.15f)
            {
                float upwardFraction = 0.002f * literacyRate * (averageWealthDeben > 1.0f ? 1.5f : 0.8f);
                int promotedToArtisans = (int)Math.Round(peasantCount * upwardFraction);
                if (promotedToArtisans > 0)
                {
                    _stratumHeadcounts[SocialStratumType.RuralPeasantry] -= promotedToArtisans;
                    _stratumHeadcounts[SocialStratumType.UrbanArtisanat] += promotedToArtisans;
                    TotalUpwardMobilityTransitions += promotedToArtisans;
                }
            }

            // 2. Downward Mobility: Artisans or peasants falling into debt bondage
            if (debtDistressRatio > 0.25f && !hasDebtAbolitionReform)
            {
                int artisanCount = GetHeadcount(SocialStratumType.UrbanArtisanat);
                float downwardFraction = 0.003f * debtDistressRatio * (1.0f + famineSeverity);
                int bondedCount = (int)Math.Round(artisanCount * downwardFraction);
                if (bondedCount > 0)
                {
                    _stratumHeadcounts[SocialStratumType.UrbanArtisanat] -= bondedCount;
                    _stratumHeadcounts[SocialStratumType.UntouchableBondsperson] += bondedCount;
                    TotalDownwardMobilityTransitions += bondedCount;
                }
            }

            // 3. Elite Reproduction vs Decline
            // Aristocratic estates experience decay when sovereign debt or famine disrupts rents
            int nobilityCount = GetHeadcount(SocialStratumType.AristocraticNobility);
            if (nobilityCount > 10)
            {
                EliteDecayRisk = Math.Clamp((debtDistressRatio * 0.4f) + (famineSeverity * 0.4f), 0.02f, 0.50f);
                if (EliteDecayRisk > 0.30f)
                {
                    // Impoverished nobles fall into burgher or scribal ranks
                    int decayedNobles = Math.Max(1, (int)(nobilityCount * 0.02f));
                    _stratumHeadcounts[SocialStratumType.AristocraticNobility] -= decayedNobles;
                    _stratumHeadcounts[SocialStratumType.MercantileBurghers] += decayedNobles;
                    TotalDownwardMobilityTransitions += decayedNobles;
                }
            }
        }
    }
}
