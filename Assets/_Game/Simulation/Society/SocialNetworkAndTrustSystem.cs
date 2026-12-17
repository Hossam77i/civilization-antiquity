using System;

namespace Game.Simulation.Society
{
    /// <summary>
    /// Models generalized social trust, kinship/guild/patronage networks,
    /// and emergent crime / informal economic leakage.
    /// Invariant: Trust and crime are NOT random modifiers, but emerge causally from poverty,
    /// inequality, contract enforcement, and institutional legitimacy.
    /// </summary>
    public sealed class SocialNetworkAndTrustSystem
    {
        public float GeneralizedSocialTrust { get; set; }     // 0.0 to 1.0
        public float PatronClientLoyaltyIndex { get; set; }   // 0.0 to 1.0
        public float GuildCohesionIndex { get; set; }         // 0.0 to 1.0

        // Crime and informal economy rates
        public float CrimeRateIndex { get; set; }             // 0.0 (safe) to 1.0 (rampant banditry)
        public float SmugglingActivityRate { get; set; }      // 0.0 to 1.0
        public float BlackMarketEvasionRate { get; set; }     // 0.0 to 1.0 (tax evasion and informal trade)

        public SocialNetworkAndTrustSystem()
        {
            Reset();
        }

        public void Reset()
        {
            GeneralizedSocialTrust = 0.70f;
            PatronClientLoyaltyIndex = 0.75f;
            GuildCohesionIndex = 0.80f;
            CrimeRateIndex = 0.08f;
            SmugglingActivityRate = 0.05f;
            BlackMarketEvasionRate = 0.06f;
        }

        public void Clear() => Reset();

        /// <summary>
        /// Monthly update of trust, patronage bonds, and crime pressure.
        /// </summary>
        public void StepMonthly(
            float politicalLegitimacy,
            float stateCapacity,
            float multidimensionalPoverty,
            float giniInequality,
            float activeCreditContagion,
            float tradeTaxTariffRate)
        {
            // 1. Generalized Trust Update
            // Trust rises with stability, legitimate rule, and strong contract enforcement; falls with debt panics and poverty
            float trustTarget = (politicalLegitimacy * 0.40f) +
                                (stateCapacity * 0.35f) +
                                ((1.0f - activeCreditContagion) * 0.15f) +
                                ((1.0f - multidimensionalPoverty) * 0.10f);

            GeneralizedSocialTrust += 0.05f * (trustTarget - GeneralizedSocialTrust);
            GeneralizedSocialTrust = Math.Clamp(GeneralizedSocialTrust, 0.05f, 0.98f);

            // 2. Crime and Informal Economy Emergence
            // Driven by destitution, extreme inequality, and weak state policing
            float povertyPressure = Math.Max(0f, multidimensionalPoverty - 0.20f);
            float inequalityPressure = Math.Max(0f, giniInequality - 0.40f);
            float enforcementDeficit = Math.Max(0f, 0.60f - stateCapacity);

            float calculatedCrime = (povertyPressure * 0.45f) + (inequalityPressure * 0.30f) + (enforcementDeficit * 0.25f);
            CrimeRateIndex = Math.Clamp((CrimeRateIndex * 0.80f) + (calculatedCrime * 0.20f), 0.02f, 0.85f);

            // Smuggling and black market rise when tariffs are punitive (> 15%) or trust is low
            float tariffIncentive = Math.Max(0f, tradeTaxTariffRate - 0.10f) * 2.5f;
            SmugglingActivityRate = Math.Clamp((tariffIncentive * 0.6f) + (enforcementDeficit * 0.4f), 0.01f, 0.75f);
            BlackMarketEvasionRate = Math.Clamp((CrimeRateIndex * 0.5f) + (SmugglingActivityRate * 0.5f), 0.02f, 0.70f);
        }
    }
}
