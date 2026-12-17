using System;
using System.Collections.Generic;

namespace Game.Simulation.Government
{
    /// <summary>
    /// Persistent organizational capability of the state.
    /// Represents departments, bureaus, temple estates, granary administrations, or chancelleries.
    /// Staffed by real human officials (IndividualAgentState); functions only with human capital and funding.
    /// </summary>
    public sealed class GovernmentInstitution
    {
        public uint InstitutionId { get; init; }
        public uint KingdomId { get; init; }
        public uint SettlementId { get; init; }
        public InstitutionCategory Category { get; init; }
        public string Name { get; init; }

        // Physical Facilities & Maintenance
        public float PhysicalIntegrity { get; set; } = 1.0f; // 0.0 to 1.0
        public float MonthlyMaintenanceCostSilver { get; set; } = 5.0f;
        public float AllocatedMonthlyBudgetSilver { get; set; } = 5.0f;

        // Personnel & Leadership
        public uint ChiefOfficialAgentId { get; set; }
        private readonly List<uint> _staffAgentIds;
        public IReadOnlyList<uint> StaffAgentIds => _staffAgentIds;

        // Institutional Experience & Health
        public float InstitutionalExperience { get; set; } = 10f; // Accumulates over time
        public float CorruptionLevel { get; set; } = 0.05f;       // 0.0 (pristine) to 1.0 (rampant graft)
        public float OperationalEfficiency { get; set; } = 1.0f;  // Derived capacity multiplier

        public GovernmentInstitution(
            uint institutionId,
            uint kingdomId,
            uint settlementId,
            InstitutionCategory category,
            string name,
            float maintenanceCost = 5.0f,
            uint chiefAgentId = 0)
        {
            InstitutionId = institutionId;
            KingdomId = kingdomId;
            SettlementId = settlementId;
            Category = category;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            MonthlyMaintenanceCostSilver = Math.Max(0.1f, maintenanceCost);
            AllocatedMonthlyBudgetSilver = MonthlyMaintenanceCostSilver;
            ChiefOfficialAgentId = chiefAgentId;
            _staffAgentIds = new List<uint>(8);
        }

        public void AddStaffAgent(uint agentId)
        {
            if (agentId == 0) return;
            if (!_staffAgentIds.Contains(agentId))
                _staffAgentIds.Add(agentId);
        }

        public bool RemoveStaffAgent(uint agentId)
        {
            return _staffAgentIds.Remove(agentId);
        }

        public void ClearStaff()
        {
            _staffAgentIds.Clear();
            ChiefOfficialAgentId = 0;
        }

        /// <summary>
        /// Recalculates operational efficiency based on budget satisfaction, staff presence,
        /// physical building integrity, and internal corruption.
        /// Zero allocations.
        /// </summary>
        public float RecomputeOperationalEfficiency(float chiefSkillMultiplier, int staffCount)
        {
            float budgetSatisfaction = MonthlyMaintenanceCostSilver > 0f
                ? Math.Clamp(AllocatedMonthlyBudgetSilver / MonthlyMaintenanceCostSilver, 0.2f, 1.5f)
                : 1.0f;

            float staffFactor = 0.5f;
            if (ChiefOfficialAgentId > 0) staffFactor += (chiefSkillMultiplier * 0.3f);
            staffFactor += Math.Min(0.4f, staffCount * 0.1f);

            float integrityFactor = Math.Clamp(PhysicalIntegrity, 0.2f, 1.0f);
            float corruptionPenalty = Math.Clamp(1.0f - (CorruptionLevel * 0.75f), 0.1f, 1.0f);

            OperationalEfficiency = (float)Math.Round(budgetSatisfaction * staffFactor * integrityFactor * corruptionPenalty, 3);
            return OperationalEfficiency;
        }
    }
}
