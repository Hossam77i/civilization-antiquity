using System;
using System.Collections.Generic;
using Game.International.Labor;

namespace Game.Science.Candidates
{
    /// <summary>
    /// Explicit prerequisites required to implement or experiment with a candidate.
    /// Documents requirements without mutating simulation state or claiming workshop capabilities.
    /// </summary>
    public sealed class CandidatePrerequisites
    {
        public IReadOnlyList<uint> RequiredMaterialIds { get; init; }
        public IReadOnlyList<uint> RequiredKnowledgeIds { get; init; }
        public IReadOnlyList<uint> RequiredTechniqueIds { get; init; }
        public IReadOnlyList<string> RequiredEquipmentTags { get; init; }
        public SkillTier RequiredMinSkill { get; init; }
        public float RequiredTemperatureC { get; init; }
        public float RequiredEnergyMJ { get; init; }

        public CandidatePrerequisites(
            IReadOnlyList<uint> requiredMaterialIds = null,
            IReadOnlyList<uint> requiredKnowledgeIds = null,
            IReadOnlyList<uint> requiredTechniqueIds = null,
            IReadOnlyList<string> requiredEquipmentTags = null,
            SkillTier requiredMinSkill = SkillTier.TierI_Apprentice,
            float requiredTemperatureC = 0f,
            float requiredEnergyMJ = 0f)
        {
            RequiredMaterialIds = requiredMaterialIds ?? Array.Empty<uint>();
            RequiredKnowledgeIds = requiredKnowledgeIds ?? Array.Empty<uint>();
            RequiredTechniqueIds = requiredTechniqueIds ?? Array.Empty<uint>();
            RequiredEquipmentTags = requiredEquipmentTags ?? Array.Empty<string>();
            RequiredMinSkill = requiredMinSkill;
            RequiredTemperatureC = requiredTemperatureC;
            RequiredEnergyMJ = MathF.Max(0f, requiredEnergyMJ);
        }
    }
}
