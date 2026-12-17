using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Economy.Projects
{
    /// <summary>
    /// Runtime persistent state for an active or completed infrastructure project instance.
    /// Manages construction progress, financial mobilization, ownership shares, and operational integrity.
    /// </summary>
    public sealed class ProjectState
    {
        public uint ProjectId { get; init; }
        public ushort DefinitionId { get; init; }
        public ushort HostTerritoryId { get; init; }
        public uint HostSettlementId { get; init; }
        public string InstanceName { get; init; }
        public ProjectLifecycleStage Stage { get; set; }
        public HistoricalDate CommissionDate { get; set; }
        
        // Resource Staging Progress
        public float PledgedCapital { get; set; }
        public float ExpendedCapital { get; set; }
        public float CompletedLaborHours { get; set; }
        public float CompletedEngineeringHours { get; set; }
        public float PhysicalIntegrity { get; set; } // 0.0 to 1.0 (Wear and maintenance degradation)

        private readonly List<ProjectOwnershipShare> _ownershipShares;

        public IReadOnlyList<ProjectOwnershipShare> OwnershipShares => _ownershipShares;

        public ProjectState(
            uint projectId,
            ushort definitionId,
            ushort territoryId,
            uint settlementId,
            string instanceName)
        {
            ProjectId = projectId;
            DefinitionId = definitionId;
            HostTerritoryId = territoryId;
            HostSettlementId = settlementId;
            InstanceName = instanceName ?? throw new ArgumentNullException(nameof(instanceName));
            Stage = ProjectLifecycleStage.Proposal;
            PledgedCapital = 0f;
            ExpendedCapital = 0f;
            CompletedLaborHours = 0f;
            CompletedEngineeringHours = 0f;
            PhysicalIntegrity = 1.0f;
            _ownershipShares = new List<ProjectOwnershipShare>(4);
        }

        public void AddOwnershipShare(ProjectOwnershipShare share)
        {
            if (share == null) throw new ArgumentNullException(nameof(share));
            _ownershipShares.Add(share);
        }

        public float CalculateConstructionProgress(in ProjectDefinition definition)
        {
            if (definition.TargetLaborHoursTotal <= 0f) return 1.0f;
            float laborProgress = CompletedLaborHours / definition.TargetLaborHoursTotal;
            float engProgress = definition.TargetEngineeringHoursTotal > 0f 
                ? (CompletedEngineeringHours / definition.TargetEngineeringHoursTotal) 
                : 1.0f;

            return Math.Clamp((laborProgress * 0.7f) + (engProgress * 0.3f), 0f, 1.0f);
        }
    }
}
