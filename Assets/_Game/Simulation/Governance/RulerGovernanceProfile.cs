using System;

namespace Game.Simulation.Governance
{
    /// <summary>
    /// Sovereign governance profile for the player-controlled ruler.
    /// Captures executive authority, administrative reach, legitimacy, and faction relations.
    /// In accordance with core principles, ruler power is never an omniscient game score:
    /// it emerges from state capacity, dynastic standing, and institutional support.
    /// </summary>
    public sealed class RulerGovernanceProfile
    {
        public uint KingdomId { get; set; }
        public string Title { get; set; } = "Lord of the Two Lands, Pharaoh of Upper and Lower Egypt";
        public string RulerName { get; set; } = "Nebmaatre Amenhotep III";

        // Executive Authority Metrics (0.0 to 1.0)
        public float RoyalDecreeAuthority { get; set; } = 0.85f;     // Ability to enact commands without institutional veto
        public float AdministrativeReach { get; set; } = 0.75f;       // Depth of scribal reach across provincial nomes
        public float DynasticLegitimacy { get; set; } = 0.90f;        // Traditional right to rule
        public float ReligiousPrestige { get; set; } = 0.80f;         // Divine standing with the Priesthood of Amun
        public float MilitaryLoyalty { get; set; } = 0.85f;           // Standing army devotion to the crown
        public float FactionTrustIndex { get; set; } = 0.70f;         // Aggregate contentment of domestic factions

        // Effective administrative friction factor based on distance and reach
        public float CalculateProvincialFriction(float distanceKm)
        {
            float baseFriction = Math.Max(0.05f, 1.0f - AdministrativeReach);
            float distancePenalty = (distanceKm / 500f) * 0.35f;
            return Math.Clamp(baseFriction + distancePenalty, 0.05f, 0.85f);
        }

        // Calculates effective implementation quality (0.0 to 1.0)
        public float CalculateImplementationQuality(float officialCompetence, float officialLoyalty, float provincialFriction)
        {
            float quality = (RoyalDecreeAuthority * 0.35f) + 
                            (officialCompetence * 0.35f) + 
                            (officialLoyalty * 0.20f) + 
                            (DynasticLegitimacy * 0.10f);

            return Math.Clamp(quality - (provincialFriction * 0.40f), 0.10f, 1.0f);
        }
    }
}
