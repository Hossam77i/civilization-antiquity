#nullable enable
using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Simulation.Campaign
{
    /// <summary>
    /// Master runtime state container for the Grand Campaign Simulation.
    /// Maintains the active scenario, per-polity profiles, crisis state, chronicle DAG, active cascades, and checkpoints.
    /// </summary>
    public sealed class CampaignState
    {
        public CampaignScenarioType ActiveScenario { get; set; } = CampaignScenarioType.None;
        public SimLodLevel CurrentSimLod { get; set; } = SimLodLevel.MicroDaily;
        public HistoricalDate CampaignStartDate { get; set; }
        public bool IsCampaignActive => ActiveScenario != CampaignScenarioType.None;

        public Dictionary<uint, PolityCampaignProfileRecord> Profiles { get; } = new(32);
        public Dictionary<uint, CampaignCrisisRecord> Crises { get; } = new(32);
        public Dictionary<uint, ChronicleDagNode> ChronicleNodes { get; } = new(512);
        public List<ChronicleDagEdge> ChronicleEdges { get; } = new(512);
        public List<CascadeEventRecord> ActiveCascades { get; } = new(16);
        public List<CampaignCheckpointRecord> Checkpoints { get; } = new(16);
        public List<CivilizationSummaryMetric> HistoricalMetrics { get; } = new(64);

        private uint _nextCrisisId = 1;
        private uint _nextChronicleNodeId = 1;
        private uint _nextChronicleEdgeId = 1;
        private uint _nextCascadeId = 1;
        private uint _nextCheckpointId = 1;

        public uint AllocateCrisisId() => _nextCrisisId++;
        public uint AllocateChronicleNodeId() => _nextChronicleNodeId++;
        public uint AllocateChronicleEdgeId() => _nextChronicleEdgeId++;
        public uint AllocateCascadeId() => _nextCascadeId++;
        public uint AllocateCheckpointId() => _nextCheckpointId++;

        public void SetNextIds(uint crisisId, uint nodeId, uint edgeId, uint cascadeId, uint checkpointId)
        {
            _nextCrisisId = crisisId;
            _nextChronicleNodeId = nodeId;
            _nextChronicleEdgeId = edgeId;
            _nextCascadeId = cascadeId;
            _nextCheckpointId = checkpointId;
        }

        public uint GetNextCrisisId() => _nextCrisisId;
        public uint GetNextChronicleNodeId() => _nextChronicleNodeId;
        public uint GetNextChronicleEdgeId() => _nextChronicleEdgeId;
        public uint GetNextCascadeId() => _nextCascadeId;
        public uint GetNextCheckpointId() => _nextCheckpointId;

        public void Clear()
        {
            ActiveScenario = CampaignScenarioType.None;
            CurrentSimLod = SimLodLevel.MicroDaily;
            Profiles.Clear();
            Crises.Clear();
            ChronicleNodes.Clear();
            ChronicleEdges.Clear();
            ActiveCascades.Clear();
            Checkpoints.Clear();
            HistoricalMetrics.Clear();

            _nextCrisisId = 1;
            _nextChronicleNodeId = 1;
            _nextChronicleEdgeId = 1;
            _nextCascadeId = 1;
            _nextCheckpointId = 1;
        }
    }
}
