using System;
using System.Collections.Generic;
using Game.International.Labor;
using Game.Science.Materials;
using Game.Science.Problems;

namespace Game.Science.Candidates
{
    /// <summary>
    /// Compact, bounded contextual model encapsulating only the simulation state
    /// relevant to candidate generation for a specific ResearchProblem.
    /// Strictly prevents copying full simulation worlds or unbounded Cartesian searches.
    /// </summary>
    public sealed class CandidateGenerationContext
    {
        public ResearchProblem Problem { get; }
        public uint SettlementId { get; }
        public uint KingdomId { get; }
        public float MaxAchievableTemperatureC { get; }
        public SkillTier MaxAvailableArtisanSkill { get; }
        public IReadOnlyList<uint> AvailableMaterialIds { get; }
        public IReadOnlyDictionary<uint, float> LocalMaterialStockKg { get; }
        public IReadOnlyList<TransformationProcess> AvailableProcesses { get; }
        public IReadOnlyList<string> AvailableEquipmentTags { get; }
        public IReadOnlyList<uint> KnownKnowledgeIds { get; }
        public IReadOnlyList<uint> KnownTechniqueIds { get; }
        public bool IsHistoricalMode { get; }
        public byte HistoricalEra { get; }

        public List<uint> RelevantMaterialIds { get; }
        public List<TransformationProcess> RelevantProcesses { get; }
        public List<uint> RelevantKnowledgeIds { get; }

        public CandidateGenerationContext(
            ResearchProblem problem,
            uint settlementId,
            uint kingdomId,
            float maxAchievableTempC = 1150f,
            SkillTier maxArtisanSkill = SkillTier.TierII_Journeyman,
            IReadOnlyList<uint> availableMaterialIds = null,
            IReadOnlyDictionary<uint, float> localMaterialStockKg = null,
            IReadOnlyList<TransformationProcess> availableProcesses = null,
            IReadOnlyList<string> availableEquipmentTags = null,
            IReadOnlyList<uint> knownKnowledgeIds = null,
            IReadOnlyList<uint> knownTechniqueIds = null,
            bool isHistoricalMode = true,
            byte historicalEra = 1)
        {
            Problem = problem ?? throw new ArgumentNullException(nameof(problem));
            SettlementId = settlementId;
            KingdomId = kingdomId;
            MaxAchievableTemperatureC = MathF.Max(100f, maxAchievableTempC);
            MaxAvailableArtisanSkill = maxArtisanSkill;
            AvailableMaterialIds = availableMaterialIds ?? Array.Empty<uint>();
            LocalMaterialStockKg = localMaterialStockKg ?? new Dictionary<uint, float>();
            AvailableProcesses = availableProcesses ?? Array.Empty<TransformationProcess>();
            AvailableEquipmentTags = availableEquipmentTags ?? Array.Empty<string>();
            KnownKnowledgeIds = knownKnowledgeIds ?? Array.Empty<uint>();
            KnownTechniqueIds = knownTechniqueIds ?? Array.Empty<uint>();
            IsHistoricalMode = isHistoricalMode;
            HistoricalEra = historicalEra;

            RelevantMaterialIds = new List<uint>(8);
            RelevantProcesses = new List<TransformationProcess>(4);
            RelevantKnowledgeIds = new List<uint>(4);
        }

        public bool HasMaterial(uint materialId)
        {
            if (LocalMaterialStockKg.TryGetValue(materialId, out float stock))
            {
                return stock > 0.001f;
            }

            for (int i = 0; i < AvailableMaterialIds.Count; i++)
            {
                if (AvailableMaterialIds[i] == materialId) return true;
            }

            return false;
        }

        public float GetMaterialStock(uint materialId)
        {
            return LocalMaterialStockKg.TryGetValue(materialId, out float stock) ? stock : 0f;
        }

        public bool HasEquipment(string equipmentTag)
        {
            if (string.IsNullOrEmpty(equipmentTag) || AvailableEquipmentTags.Count == 0) return false;

            for (int i = 0; i < AvailableEquipmentTags.Count; i++)
            {
                if (string.Equals(AvailableEquipmentTags[i], equipmentTag, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
    }
}
