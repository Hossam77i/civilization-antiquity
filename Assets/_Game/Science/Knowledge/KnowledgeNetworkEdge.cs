using System;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Represents a potential knowledge transmission channel between two nodes in the network (Stage 2.1-C-G-D).
    /// Does NOT perform automatic diffusion; models transmission capacity, path friction, and route fidelity.
    /// </summary>
    public sealed class KnowledgeNetworkEdge
    {
        public uint EdgeId { get; init; }
        public uint SourceNodeId { get; init; }
        public uint TargetNodeId { get; init; }
        public NetworkEdgeType EdgeType { get; init; }

        public float DistanceKm { get; init; }
        public float RouteQuality { get; private set; }
        public float ContactFrequencyPerYear { get; private set; }
        public float LanguageCompatibility { get; private set; }
        public float InstitutionalCompatibility { get; private set; }
        public float TransmissionCapacity { get; private set; }
        public float Reliability { get; private set; }

        public HistoricalDate HistoricalStartDate { get; init; }
        public bool IsActive { get; private set; }

        public KnowledgeNetworkEdge(
            uint edgeId,
            uint sourceNodeId,
            uint targetNodeId,
            NetworkEdgeType edgeType,
            float distanceKm = 100f,
            float routeQuality = 0.5f,
            float contactFrequency = 12f,
            float languageCompatibility = 0.8f,
            float institutionalCompatibility = 0.7f,
            float transmissionCapacity = 0.6f,
            float reliability = 0.75f,
            HistoricalDate startDate = default,
            bool isActive = true)
        {
            EdgeId = edgeId;
            SourceNodeId = sourceNodeId;
            TargetNodeId = targetNodeId;
            EdgeType = edgeType;

            DistanceKm = Math.Max(1.0f, distanceKm);
            RouteQuality = Math.Clamp(routeQuality, 0.05f, 1.0f);
            ContactFrequencyPerYear = Math.Max(0.1f, contactFrequency);
            LanguageCompatibility = Math.Clamp(languageCompatibility, 0.1f, 1.0f);
            InstitutionalCompatibility = Math.Clamp(institutionalCompatibility, 0.1f, 1.0f);
            TransmissionCapacity = Math.Clamp(transmissionCapacity, 0.05f, 1.0f);
            Reliability = Math.Clamp(reliability, 0.05f, 1.0f);

            HistoricalStartDate = startDate;
            IsActive = isActive;
        }

        /// <summary>
        /// Calculates transmission friction (0.0 to 1.0), where 1.0 represents an impassable barrier.
        /// </summary>
        public float CalculateTransmissionFriction()
        {
            float distFriction = Math.Clamp(DistanceKm / 1200.0f, 0.05f, 1.0f);
            float friction = distFriction * 0.35f +
                             (1.0f - RouteQuality) * 0.25f +
                             (1.0f - LanguageCompatibility) * 0.25f +
                             (1.0f - InstitutionalCompatibility) * 0.15f;
            return Math.Clamp(friction, 0.01f, 0.99f);
        }

        /// <summary>
        /// Calculates potential transmission capacity / fidelity score across this edge.
        /// </summary>
        public float CalculateTransmissionPotential()
        {
            float friction = CalculateTransmissionFriction();
            float contactFactor = Math.Clamp(ContactFrequencyPerYear / 12.0f, 0.1f, 1.0f);
            float potential = (1.0f - friction) * Reliability * TransmissionCapacity * contactFactor;
            return Math.Clamp(potential, 0.01f, 1.0f);
        }

        public void UpdateEdgeParameters(float routeQuality, float contactFrequency, float reliability)
        {
            RouteQuality = Math.Clamp(routeQuality, 0.05f, 1.0f);
            ContactFrequencyPerYear = Math.Max(0.1f, contactFrequency);
            Reliability = Math.Clamp(reliability, 0.05f, 1.0f);
        }

        public void UpdateQuality(float routeQuality, float contactFrequency)
        {
            RouteQuality = Math.Clamp(routeQuality, 0.05f, 1.0f);
            ContactFrequencyPerYear = Math.Max(0.1f, contactFrequency);
        }

        public void UpdateCompatibilities(float languageCompatibility, float institutionalCompatibility)
        {
            LanguageCompatibility = Math.Clamp(languageCompatibility, 0.1f, 1.0f);
            InstitutionalCompatibility = Math.Clamp(institutionalCompatibility, 0.1f, 1.0f);
        }

        public void SetActive(bool active)
        {
            IsActive = active;
        }
    }
}
