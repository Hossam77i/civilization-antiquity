using System;
using Game.Time;

namespace Game.Science
{
    /// <summary>
    /// Discrete recorded empirical observation (Tier 1).
    /// Generated when an agent encounters, tests, or measures physical phenomena in nature or workshops.
    /// </summary>
    public sealed class ScientificObservation
    {
        public uint ObservationId { get; init; }
        public uint ObserverAgentId { get; init; }
        public ScientificDomain Domain { get; init; }
        public uint SettlementId { get; init; }
        public ushort TerritoryId { get; init; }
        public HistoricalDate Timestamp { get; init; }
        public string PhenomenonTag { get; init; }
        public float MeasuredValue { get; init; }
        public float ExpectedValue { get; init; }
        public float ObservationQuality { get; set; }
        public float EnvironmentalContext { get; init; }
        public ushort ReplicationCount { get; set; }
        public float DocumentationQuality { get; set; }
        public string Provenance { get; init; }
        public uint ParentExperimentId { get; init; }

        public ScientificObservation(
            uint observationId,
            uint observerAgentId,
            ScientificDomain domain,
            uint settlementId,
            ushort territoryId,
            HistoricalDate timestamp,
            string phenomenonTag,
            float measuredValue,
            float expectedValue,
            float observationQuality,
            float environmentalContext = 0.5f,
            float documentationQuality = 0.5f,
            string provenance = "EmpiricalObservation",
            uint parentExperimentId = 0)
        {
            ObservationId = observationId;
            ObserverAgentId = observerAgentId;
            Domain = domain;
            SettlementId = settlementId;
            TerritoryId = territoryId;
            Timestamp = timestamp;
            PhenomenonTag = phenomenonTag ?? throw new ArgumentNullException(nameof(phenomenonTag));
            MeasuredValue = measuredValue;
            ExpectedValue = expectedValue;
            ObservationQuality = Math.Clamp(observationQuality, 0.05f, 1.0f);
            EnvironmentalContext = environmentalContext;
            ReplicationCount = 1;
            DocumentationQuality = Math.Clamp(documentationQuality, 0.05f, 1.0f);
            Provenance = provenance;
            ParentExperimentId = parentExperimentId;
        }

        public void RecordReplication(float additionalQuality)
        {
            ReplicationCount++;
            ObservationQuality = Math.Min(1.0f, ObservationQuality + additionalQuality * 0.1f);
        }
    }
}
