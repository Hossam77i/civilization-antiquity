#nullable enable
using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Simulation.Campaign
{
    /// <summary>
    /// Long-term civilizational progression profile of a specific polity.
    /// </summary>
    public sealed class PolityCampaignProfileRecord
    {
        public uint PolityId { get; set; }
        public string PolityName { get; set; } = string.Empty;
        public HistoricalEra CurrentEra { get; set; } = HistoricalEra.Prehistoric;
        public CivilizationTrajectory Trajectory { get; set; } = CivilizationTrajectory.Stable;
        
        public float InstitutionalHealth { get; set; } = 1.0f;
        public float CrisisVulnerability { get; set; } = 0.2f;
        public float IndustrializationProgress { get; set; } = 0.0f;
        public float TechnologicalSophistication { get; set; } = 0.05f;
        public float CulturalCohesion { get; set; } = 0.8f;
        public float StateCapacityScore { get; set; } = 0.5f;

        public double CumulativeGdpSilver { get; set; } = 0.0;
        public uint CurrentPopulation { get; set; } = 0;
        public uint PeakPopulation { get; set; } = 0;
        public float ArableLandHectares { get; set; } = 1000f;
        public float MineralOutputAnnualTons { get; set; } = 0f;
        public float EnergyConsumptionMegaJoules { get; set; } = 0f;

        public int ActiveCrisisCount { get; set; } = 0;
        public int TotalCrisesSurvived { get; set; } = 0;
        public string PrimarySpecialization { get; set; } = "Agrarian";

        public PolityCampaignProfileRecord() { }

        public PolityCampaignProfileRecord(uint polityId, string polityName)
        {
            PolityId = polityId;
            PolityName = polityName;
        }
    }

    /// <summary>
    /// Master record tracking an active or historical crisis.
    /// </summary>
    public sealed class CampaignCrisisRecord
    {
        public uint CrisisId { get; set; }
        public CrisisDomain Domain { get; set; }
        public uint OriginPolityId { get; set; }
        public List<uint> AffectedPolityIds { get; set; } = new(4);
        
        public CrisisPhase Phase { get; set; } = CrisisPhase.Dormant;
        public float Severity { get; set; } = 0.0f; // 0.0 to 1.0
        public int DurationDays { get; set; } = 0;
        public uint DirectCasualties { get; set; } = 0;
        public double EconomicLossSilver { get; set; } = 0.0;
        public float ContagionRate { get; set; } = 0.05f;
        public float ContainmentEffort { get; set; } = 0.0f;
        
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public HistoricalDate StartDate { get; set; }
        public HistoricalDate? EndDate { get; set; }
        public uint TriggerEventNodeId { get; set; }

        public CampaignCrisisRecord() { }

        public CampaignCrisisRecord(uint crisisId, CrisisDomain domain, uint originPolityId, string name, HistoricalDate startDate)
        {
            CrisisId = crisisId;
            Domain = domain;
            OriginPolityId = originPolityId;
            AffectedPolityIds.Add(originPolityId);
            Name = name;
            StartDate = startDate;
            Phase = CrisisPhase.Incubation;
        }
    }

    /// <summary>
    /// Node in the Historical Chronicle Directed Acyclic Graph (DAG).
    /// </summary>
    public sealed class ChronicleDagNode
    {
        public uint NodeId { get; set; }
        public HistoricalDate Timestamp { get; set; }
        public uint PolityId { get; set; }
        public CrisisDomain? AssociatedDomain { get; set; }
        public string EventCategory { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public float Significance { get; set; } = 0.5f; // 0.0 to 1.0

        public List<uint> TriggeredByNodeIds { get; } = new(4);
        public List<uint> LedToNodeIds { get; } = new(4);
        public Dictionary<string, float> MetricsSnapshot { get; } = new(4);

        public ChronicleDagNode() { }

        public ChronicleDagNode(uint nodeId, HistoricalDate timestamp, uint polityId, string category, string title, string description, float significance = 0.5f)
        {
            NodeId = nodeId;
            Timestamp = timestamp;
            PolityId = polityId;
            EventCategory = category;
            Title = title;
            Description = description;
            Significance = significance;
        }
    }

    /// <summary>
    /// Directed edge in the Historical Chronicle DAG indicating causal dependency.
    /// </summary>
    public sealed class ChronicleDagEdge
    {
        public uint EdgeId { get; set; }
        public uint SourceNodeId { get; set; }
        public uint TargetNodeId { get; set; }
        public CausalRelationType RelationType { get; set; }
        public float CausalWeight { get; set; } = 1.0f; // 0.0 to 1.0
        public string Explanation { get; set; } = string.Empty;

        public ChronicleDagEdge() { }

        public ChronicleDagEdge(uint edgeId, uint sourceNodeId, uint targetNodeId, CausalRelationType relationType, float causalWeight, string explanation)
        {
            EdgeId = edgeId;
            SourceNodeId = sourceNodeId;
            TargetNodeId = targetNodeId;
            RelationType = relationType;
            CausalWeight = causalWeight;
            Explanation = explanation;
        }
    }

    /// <summary>
    /// Detailed causal explanation explaining "Why did this event happen?".
    /// </summary>
    public sealed class CausalTraceRecord
    {
        public uint TargetNodeId { get; set; }
        public string TargetTitle { get; set; } = string.Empty;
        public List<ChronicleDagNode> RootCauses { get; } = new(4);
        public List<ChronicleDagNode> IntermediateSteps { get; } = new(8);
        public List<ChronicleDagNode> ProximateTriggers { get; } = new(4);
        public List<string> PrimaryFeedbackLoops { get; } = new(2);
        public string NarrativeSummary { get; set; } = string.Empty;
        public float ExplanatoryConfidence { get; set; } = 1.0f;
    }

    /// <summary>
    /// Propagation record for an active cross-domain cascade.
    /// </summary>
    public sealed class CascadeEventRecord
    {
        public uint CascadeId { get; set; }
        public uint OriginPolityId { get; set; }
        public CrisisDomain SourceDomain { get; set; }
        public CrisisDomain TargetDomain { get; set; }
        public float TransmittedMagnitude { get; set; }
        public float ResidualDamping { get; set; } = 0.85f;
        public int RemainingTicks { get; set; } = 30;
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Snapshot record for campaign state checkpoints.
    /// </summary>
    public sealed class CampaignCheckpointRecord
    {
        public uint CheckpointId { get; set; }
        public HistoricalDate Date { get; set; }
        public string Label { get; set; } = string.Empty;
        public CampaignScenarioType ScenarioType { get; set; }
        public ulong InvariantChecksum { get; set; }
        public string SummaryNotes { get; set; } = string.Empty;
    }

    /// <summary>
    /// High-level global civilization summary metric recorded over epochs.
    /// </summary>
    public sealed class CivilizationSummaryMetric
    {
        public HistoricalDate Date { get; set; }
        public uint GlobalPopulation { get; set; }
        public double GlobalTreasurySilver { get; set; }
        public float GlobalIndustrialOutput { get; set; }
        public int ActiveTradeRouteCount { get; set; }
        public float GlobalAverageLivingStandard { get; set; }
        public int ActiveCrisisCount { get; set; }
    }
}
