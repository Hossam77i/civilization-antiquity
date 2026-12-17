using System;
using Game.International.Labor;
using Game.Time;

namespace Game.Science
{
    /// <summary>
    /// Step-by-step practical operational recipe or method derived from scientific knowledge (Tier 4).
    /// Tracks required artisan skills, apparatus requirements, and reproducibility.
    /// </summary>
    public sealed class ScientificTechnique
    {
        public uint TechniqueId { get; init; }
        public uint OriginatingKnowledgeId { get; init; }
        public string ProcedureTag { get; init; }
        public string Description { get; init; }
        public ScientificDomain RequiredDomain { get; init; }
        public ProfessionCategory RequiredProfession { get; init; }
        public SkillTier RequiredSkillTier { get; init; }
        public float RequiredApparatusTier { get; init; }
        public string RequiredConditions { get; init; }
        public float Reproducibility { get; private set; }
        public TechniqueStatus Status { get; private set; }
        public HistoricalDate DocumentedDate { get; init; }

        public ScientificTechnique(
            uint techniqueId,
            uint originatingKnowledgeId,
            string procedureTag,
            string description,
            ScientificDomain domain,
            ProfessionCategory requiredProfession,
            SkillTier requiredSkillTier,
            float requiredApparatusTier,
            HistoricalDate documentedDate,
            float initialReproducibility = 0.60f,
            string requiredConditions = "")
        {
            TechniqueId = techniqueId;
            OriginatingKnowledgeId = originatingKnowledgeId;
            ProcedureTag = procedureTag ?? throw new ArgumentNullException(nameof(procedureTag));
            Description = description ?? string.Empty;
            RequiredDomain = domain;
            RequiredProfession = requiredProfession;
            RequiredSkillTier = requiredSkillTier;
            RequiredApparatusTier = Math.Clamp(requiredApparatusTier, 0.0f, 1.0f);
            DocumentedDate = documentedDate;
            Reproducibility = Math.Clamp(initialReproducibility, 0.10f, 1.0f);
            Status = TechniqueStatus.Experimental;
            RequiredConditions = requiredConditions;
        }

        public void ImproveReproducibility(float delta)
        {
            Reproducibility = Math.Min(1.0f, Reproducibility + delta);
            if (Reproducibility >= 0.85f && Status == TechniqueStatus.Documented)
            {
                Status = TechniqueStatus.Standardized;
            }
            else if (Reproducibility >= 0.60f && Status == TechniqueStatus.Experimental)
            {
                Status = TechniqueStatus.Documented;
            }
        }

        public void SetStatus(TechniqueStatus status)
        {
            Status = status;
        }
    }
}
