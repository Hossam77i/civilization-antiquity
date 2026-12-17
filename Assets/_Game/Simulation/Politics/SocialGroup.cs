using System;

namespace Game.Simulation.Politics
{
    /// <summary>
    /// Represents an emergent socio-economic population group within a polity.
    /// Aggregates demographic mass, economic assets, material satisfaction,
    /// and radicalization based on actual underlying simulation variables.
    /// </summary>
    public sealed class SocialGroup
    {
        public uint KingdomId { get; init; }
        public SocialGroupType GroupType { get; init; }
        public uint DemographicMass { get; set; }
        public float WealthSilverDeben { get; set; }
        public float Satisfaction { get; set; }        // 0.0 (mutinous rage) to 1.0 (ecstatic harmony)
        public float Radicalization { get; set; }      // 0.0 (peaceful) to 1.0 (armed revolt ready)
        public float GrievanceIntensity { get; set; }  // 0.0 to 1.0
        public PoliticalInterestType PrimaryInterest { get; set; }

        public SocialGroup(uint kingdomId, SocialGroupType groupType, uint initialMass, float initialWealth, PoliticalInterestType primaryInterest)
        {
            KingdomId = kingdomId;
            GroupType = groupType;
            DemographicMass = initialMass;
            WealthSilverDeben = initialWealth;
            Satisfaction = 0.75f;
            Radicalization = 0.05f;
            GrievanceIntensity = 0.10f;
            PrimaryInterest = primaryInterest;
        }

        /// <summary>
        /// Recalculates satisfaction and radicalization causally from simulated living conditions.
        /// Zero allocations.
        /// </summary>
        public void UpdateConditions(
            float taxPressure,      // 0.0 (light) to 1.0 (oppressive)
            float foodSecurity,     // 0.0 (starvation) to 1.0 (abundance)
            float safetyIndex,      // 0.0 (plague/war/disaster) to 1.0 (secure peace)
            float templeIntegrity,  // 0.0 to 1.0 (sacred preservation)
            float militaryBurden)   // 0.0 (peace) to 1.0 (heavy casualties/conscription)
        {
            float targetSatisfaction = 0.50f;

            switch (GroupType)
            {
                case SocialGroupType.AgrarianFarmers:
                    // Farmers care most about food security, light taxes, and peace
                    targetSatisfaction = (foodSecurity * 0.45f) + ((1.0f - taxPressure) * 0.35f) + (safetyIndex * 0.20f);
                    break;

                case SocialGroupType.UrbanArtisans:
                    // Artisans care about market food availability, moderate taxes, and safety
                    targetSatisfaction = (foodSecurity * 0.35f) + ((1.0f - taxPressure) * 0.30f) + (safetyIndex * 0.35f);
                    break;

                case SocialGroupType.MercantileTraders:
                    // Merchants care about safety of routes and low transaction tariffs
                    targetSatisfaction = (safetyIndex * 0.50f) + ((1.0f - taxPressure) * 0.35f) + (foodSecurity * 0.15f);
                    break;

                case SocialGroupType.AristocraticLandowners:
                    // Aristocrats care about low tax extractions from estates, high prestige, and social order
                    targetSatisfaction = ((1.0f - taxPressure) * 0.55f) + (safetyIndex * 0.35f) + (foodSecurity * 0.10f);
                    break;

                case SocialGroupType.MilitaryWarriors:
                    // Soldiers care about low casualty burdens, adequate provisions, and defense spending
                    targetSatisfaction = ((1.0f - militaryBurden) * 0.50f) + (foodSecurity * 0.30f) + (safetyIndex * 0.20f);
                    break;

                case SocialGroupType.PriesthoodClergy:
                    // Clergy care deeply about temple upkeep, religious festivals, and divine order
                    targetSatisfaction = (templeIntegrity * 0.60f) + (foodSecurity * 0.20f) + (safetyIndex * 0.20f);
                    break;

                case SocialGroupType.AdministrativeScribes:
                    // Scribes care about institutional stability, food provisions, and civil order
                    targetSatisfaction = (safetyIndex * 0.40f) + (foodSecurity * 0.35f) + ((1.0f - taxPressure) * 0.25f);
                    break;

                case SocialGroupType.UnfreeBondspersons:
                    // Enslaved laborers care almost exclusively about basic food survival and absence of cruelty
                    targetSatisfaction = (foodSecurity * 0.70f) + (safetyIndex * 0.30f);
                    break;
            }

            // Smooth adjustment to target satisfaction
            Satisfaction += 0.10f * (targetSatisfaction - Satisfaction);
            Satisfaction = Math.Clamp(Satisfaction, 0.0f, 1.0f);

            // Grievance rises inversely with satisfaction
            GrievanceIntensity = Math.Clamp(1.0f - Satisfaction, 0.0f, 1.0f);

            // Radicalization accumulates if grievance is sustained above 0.50
            if (GrievanceIntensity > 0.50f)
            {
                Radicalization = Math.Min(1.0f, Radicalization + 0.15f * (GrievanceIntensity - 0.50f));
            }
            else
            {
                Radicalization = Math.Max(0.0f, Radicalization - 0.03f);
            }
        }
    }
}
