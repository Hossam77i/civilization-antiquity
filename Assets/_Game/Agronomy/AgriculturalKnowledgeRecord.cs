using System;

namespace Game.Agronomy
{
    /// <summary>
    /// Persistent entry in a polity's agricultural knowledge ontology.
    /// Distinguishes mere field observations from validated practices and production capabilities.
    /// Knowledge lives in educated people and institutions, not floating global variables.
    /// </summary>
    public sealed class AgriculturalKnowledgeRecord
    {
        public uint KnowledgeId { get; init; }
        public uint KingdomId { get; init; }
        public string Identifier { get; init; } // e.g. "agriknow.contour_furrow_irrigation"
        public string Title { get; init; }
        public AgriculturalKnowledgeTier Tier { get; set; }
        public ushort RelatedCropId { get; init; }
        public float CompetenceScore { get; set; }        // 0.0 to 1.0 (Mastery level of the technique)
        public bool IsPublicPractice { get; set; }         // When true, general farmer cohorts adopt it
        public float GeneralKnowledgeYieldBonus { get; set; } // Derived systemic efficiency boost (0.0 to 0.15)
        public float WaterEfficiencyBonus { get; set; }    // Derived water conservation ratio

        public AgriculturalKnowledgeRecord(
            uint knowledgeId,
            uint kingdomId,
            string identifier,
            string title,
            AgriculturalKnowledgeTier tier = AgriculturalKnowledgeTier.Observation,
            ushort relatedCropId = 0,
            float competence = 0.3f,
            bool isPublicPractice = false,
            float yieldBonus = 0.05f,
            float waterBonus = 0.05f)
        {
            KnowledgeId = knowledgeId;
            KingdomId = kingdomId;
            Identifier = identifier ?? throw new ArgumentNullException(nameof(identifier));
            Title = title ?? identifier;
            Tier = tier;
            RelatedCropId = relatedCropId;
            CompetenceScore = Math.Clamp(competence, 0.0f, 1.0f);
            IsPublicPractice = isPublicPractice;
            GeneralKnowledgeYieldBonus = Math.Clamp(yieldBonus, 0.0f, 0.25f);
            WaterEfficiencyBonus = Math.Clamp(waterBonus, 0.0f, 0.25f);
        }

        /// <summary>
        /// Advances knowledge tier when sufficient empirical evidence and institutional experience have accrued.
        /// Zero allocations.
        /// </summary>
        public bool TryPromoteTier()
        {
            if (Tier >= AgriculturalKnowledgeTier.ProductionCapability) return false;
            if (CompetenceScore < 0.70f) return false;

            Tier = (AgriculturalKnowledgeTier)((byte)Tier + 1);
            CompetenceScore = 0.40f; // Reset competence baseline for higher tier
            if (Tier >= AgriculturalKnowledgeTier.CultivationCapability)
            {
                IsPublicPractice = true;
            }
            return true;
        }
    }
}
