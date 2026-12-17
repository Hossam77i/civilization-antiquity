using System;
using System.Collections.Generic;

namespace Game.Simulation.Institutions
{
    /// <summary>
    /// Models imperial messenger relays, river courier barges, road transit speeds,
    /// and administrative communication latency across space.
    /// Operates under strict simulation purity: 0 UnityEngine references, 0 heap allocations during steady-state ticks.
    /// </summary>
    public sealed class CommunicationAndLatencySystem
    {
        public float BaseCourierSpeedKmPerDay { get; set; } = 35f;
        public float RoadNetworkQualityMultiplier { get; set; } = 1.0f;
        public float RiverTransitBonusMultiplier { get; set; } = 1.25f;

        public CommunicationAndLatencySystem()
        {
        }

        public void Clear()
        {
            BaseCourierSpeedKmPerDay = 35f;
            RoadNetworkQualityMultiplier = 1.0f;
            RiverTransitBonusMultiplier = 1.25f;
        }

        /// <summary>
        /// Computes courier transit latency in days between two points.
        /// </summary>
        public int CalculateLatencyDays(float distanceKm, bool hasRiverRoute, bool hasPavedRoad)
        {
            float effectiveSpeed = BaseCourierSpeedKmPerDay * RoadNetworkQualityMultiplier;

            if (hasPavedRoad) effectiveSpeed *= 1.4f;
            if (hasRiverRoute) effectiveSpeed *= RiverTransitBonusMultiplier;

            effectiveSpeed = Math.Max(10f, effectiveSpeed);
            int days = (int)Math.Ceiling(distanceKm / effectiveSpeed);
            return Math.Max(1, days);
        }

        /// <summary>
        /// Computes information freshness / decay factor (0.0 to 1.0) given distance and network quality.
        /// Distant frontiers receive outdated orders and capital receives delayed reports.
        /// </summary>
        public float ComputeInformationFreshness(int latencyDays)
        {
            // After 30 days latency, freshness drops to ~0.50
            return Math.Clamp(1.0f / (1.0f + (latencyDays * 0.035f)), 0.10f, 1.0f);
        }

        /// <summary>
        /// Evaluates risk of royal dispatch or courier interception during transit (0.0 to 0.50).
        /// High provincial rebelliousness or banditry causes messages to be intercepted or lost.
        /// </summary>
        public float CalculateInterceptionRisk(float rebelliousness, int latencyDays)
        {
            float baseRisk = rebelliousness * 0.40f;
            float distanceExposure = Math.Min(latencyDays * 0.01f, 0.20f);
            return Math.Clamp(baseRisk + distanceExposure, 0f, 0.60f);
        }
    }
}
