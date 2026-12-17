using System;
using System.Collections.Generic;

namespace Game.Simulation.Military
{
    /// <summary>
    /// Recursive military command tree node.
    /// Connects Supreme Commander down to frontline regiments and companies.
    /// Enforces historical span-of-control limits and communication delays.
    /// </summary>
    public sealed class MilitaryCommandNode
    {
        public uint CommandNodeId { get; init; }
        public uint KingdomId { get; init; }
        public uint ParentNodeId { get; set; }           // 0 if Supreme Commander / Sovereign
        public MilitaryCommandRank Rank { get; init; }
        public uint AppointedOfficerId { get; set; }     // ID of MilitaryOfficer

        public int CommandSpanCapacity { get; init; }   // Max subordinate nodes before command overload
        public float CommunicationLineIntegrity { get; set; } // 0.0 (severed) to 1.0 (perfect)

        private readonly List<uint> _subordinateNodeIds;
        private readonly List<uint> _assignedFormationIds;

        public IReadOnlyList<uint> SubordinateNodeIds => _subordinateNodeIds;
        public IReadOnlyList<uint> AssignedFormationIds => _assignedFormationIds;

        public bool IsOverloaded => _subordinateNodeIds.Count > CommandSpanCapacity;
        public int SpanOverloadCount => Math.Max(0, _subordinateNodeIds.Count - CommandSpanCapacity);

        public MilitaryCommandNode(
            uint commandNodeId,
            uint kingdomId,
            uint parentNodeId,
            MilitaryCommandRank rank,
            uint appointedOfficerId = 0,
            int commandSpanCapacity = 4)
        {
            CommandNodeId = commandNodeId;
            KingdomId = kingdomId;
            ParentNodeId = parentNodeId;
            Rank = rank;
            AppointedOfficerId = appointedOfficerId;
            CommandSpanCapacity = Math.Max(2, commandSpanCapacity);
            CommunicationLineIntegrity = 1.0f;
            _subordinateNodeIds = new List<uint>(commandSpanCapacity + 2);
            _assignedFormationIds = new List<uint>(4);
        }

        public bool AddSubordinate(uint nodeId)
        {
            if (nodeId == 0 || nodeId == CommandNodeId) return false;
            for (int i = 0; i < _subordinateNodeIds.Count; i++)
            {
                if (_subordinateNodeIds[i] == nodeId) return false;
            }
            _subordinateNodeIds.Add(nodeId);
            return true;
        }

        public bool RemoveSubordinate(uint nodeId)
        {
            return _subordinateNodeIds.Remove(nodeId);
        }

        public bool AssignFormation(uint formationId)
        {
            if (formationId == 0) return false;
            for (int i = 0; i < _assignedFormationIds.Count; i++)
            {
                if (_assignedFormationIds[i] == formationId) return false;
            }
            _assignedFormationIds.Add(formationId);
            return true;
        }

        public bool RemoveFormation(uint formationId)
        {
            return _assignedFormationIds.Remove(formationId);
        }

        public float CalculateCommandEfficiency(MilitaryOfficer officer = null)
        {
            float officerFactor = 0.35f; // Unled / headless formation penalty
            if (officer != null && officer.OfficerId == AppointedOfficerId)
            {
                officerFactor = officer.CalculateCompositeOfficerFactor();
            }

            // Command span overload penalty: -15% per excess subordinate
            float overloadPenalty = SpanOverloadCount * 0.15f;
            float netLeadership = Math.Max(0.20f, officerFactor - overloadPenalty);

            // Communication line degradation
            float commsFactor = 0.40f + (0.60f * CommunicationLineIntegrity);

            return (float)Math.Round(Math.Clamp(netLeadership * commsFactor, 0.10f, 2.0f), 3);
        }
    }
}
