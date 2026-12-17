using System;
using System.Collections.Generic;

namespace Game.Science
{
    /// <summary>
    /// Physical research and educational institution anchored in a settlement.
    /// Provides physical capabilities: apparatus access, apprentice mentorship,
    /// experimentation capacity, and library archival preservation.
    /// </summary>
    public sealed class ResearchInstitution
    {
        public uint InstitutionId { get; init; }
        public uint SettlementId { get; init; }
        public uint PolityId { get; init; }
        public string Name { get; init; }
        public ResearchInstitutionCategory Category { get; init; }
        public float ApparatusTier { get; private set; }
        public int ArchiveScrollCount { get; private set; }
        public float MonthlyOperatingBudgetSilver { get; set; }
        public ushort ResearcherCapacity { get; init; }
        public List<uint> ActiveResearcherIds { get; }
        public ushort ApprenticeCapacity { get; init; }
        public List<uint> ActiveApprenticeIds { get; }
        public List<uint> StoredKnowledgeIds { get; }
        public bool IsOperational { get; set; }

        public ResearchInstitution(
            uint institutionId,
            uint settlementId,
            uint polityId,
            string name,
            ResearchInstitutionCategory category,
            float initialApparatusTier = 0.50f,
            int initialScrollCount = 10,
            ushort researcherCapacity = 5,
            ushort apprenticeCapacity = 10,
            float monthlyBudget = 25f)
        {
            InstitutionId = institutionId;
            SettlementId = settlementId;
            PolityId = polityId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Category = category;
            ApparatusTier = Math.Clamp(initialApparatusTier, 0.05f, 1.0f);
            ArchiveScrollCount = Math.Max(0, initialScrollCount);
            MonthlyOperatingBudgetSilver = Math.Max(0f, monthlyBudget);
            ResearcherCapacity = researcherCapacity;
            ActiveResearcherIds = new List<uint>(researcherCapacity);
            ApprenticeCapacity = apprenticeCapacity;
            ActiveApprenticeIds = new List<uint>(apprenticeCapacity);
            StoredKnowledgeIds = new List<uint>(32);
            IsOperational = true;
        }

        public bool AssignResearcher(uint agentId)
        {
            if (ActiveResearcherIds.Count >= ResearcherCapacity || ActiveResearcherIds.Contains(agentId))
                return false;

            ActiveResearcherIds.Add(agentId);
            return true;
        }

        public bool RemoveResearcher(uint agentId)
        {
            return ActiveResearcherIds.Remove(agentId);
        }

        public bool EnrollApprentice(uint agentId)
        {
            if (ActiveApprenticeIds.Count >= ApprenticeCapacity || ActiveApprenticeIds.Contains(agentId))
                return false;

            ActiveApprenticeIds.Add(agentId);
            return true;
        }

        public bool RemoveApprentice(uint agentId)
        {
            return ActiveApprenticeIds.Remove(agentId);
        }

        public void StoreKnowledge(uint knowledgeId)
        {
            if (!StoredKnowledgeIds.Contains(knowledgeId))
            {
                StoredKnowledgeIds.Add(knowledgeId);
                ArchiveScrollCount++;
            }
        }

        public void DegradeApparatus(float wear)
        {
            ApparatusTier = Math.Max(0.05f, ApparatusTier - wear);
        }

        public void RepairApparatus(float repairDelta)
        {
            ApparatusTier = Math.Min(1.0f, ApparatusTier + repairDelta);
        }
    }
}
