using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Geopolitics
{
    /// <summary>
    /// Evaluates the 7 core strategic questions of geopolitics for a civilization actor:
    /// 1. Capabilities: What can we do?
    /// 2. Defensibility: Can we defend what we hold?
    /// 3. Threat Reach: Who can strike us, and whom can we strike?
    /// 4. Dependencies: What do we need that we do not produce?
    /// 5. Vulnerabilities: Where are we fragile?
    /// 6. Opportunities: Where can we expand or influence?
    /// 7. Expansion Constraints: Why can't we expand further right now?
    /// </summary>
    public sealed class StrategicPosition
    {
        public uint ActorId { get; init; }

        // 1. Capabilities
        public float OverallCapabilityScore { get; set; }

        // 2. Defensibility (0.0 = exposed plain, 1.0 = impassable mountain fortress)
        public float DefensibilityRating { get; set; }
        public float NaturalBarrierProtection { get; set; }
        public float FortificationDensity { get; set; }
        public float InteriorLinesAdvantage { get; set; }

        // 3. Threat Reach & Projection
        public float MaxLogisticalRangeKm { get; set; }
        public float MaritimeProjectionCapability { get; set; }
        public int ReachableHostileActorsCount { get; set; }

        // 4. Strategic Dependencies
        public bool HasDomesticCopperAccess { get; set; }
        public bool HasDomesticTinAccess { get; set; }
        public bool HasDomesticTimberAccess { get; set; }
        public bool HasDomesticGrainSelfSufficiency { get; set; }
        public float ImportDependencyRatio { get; set; } // 0.0 = autarkic, 1.0 = fatally dependent

        // 5. Critical Vulnerabilities
        public bool VulnerableToMaritimeBlockade { get; set; }
        public bool VulnerableToCropFailure { get; set; }
        public bool VulnerableToMultiFrontWar { get; set; }
        public float FrontierExposureScore { get; set; } // Length of hostile / unfortified borders

        // 6. Strategic Opportunities
        public int WeakerAdjacentNeighborsCount { get; set; }
        public int ControllableTradeChokepointsCount { get; set; }
        public float DiplomaticExpansionRoom { get; set; }

        // 7. Expansion Constraints
        public float OverextensionFriction { get; set; }
        public float ManpowerDepletionRatio { get; set; }
        public float CoalitionRiskScore { get; set; } // Risk of uniting neighbors against us if we expand

        public StrategicPosition(uint actorId)
        {
            ActorId = actorId;
            DefensibilityRating = 0.5f;
            NaturalBarrierProtection = 0.5f;
            FortificationDensity = 0.3f;
            InteriorLinesAdvantage = 0.5f;
            MaxLogisticalRangeKm = 300f;
            MaritimeProjectionCapability = 0.2f;
            ImportDependencyRatio = 0.25f;
            HasDomesticGrainSelfSufficiency = true;
            HasDomesticCopperAccess = true;
            HasDomesticTinAccess = false; // Historical Bronze Age reality: Tin is scarce
            HasDomesticTimberAccess = false; // Egypt relied on Levantine cedar
        }

        public void Recompute(
            SimulationWorld world,
            MultidimensionalPowerProfile power,
            IList<uint> controlledSettlements,
            IList<BorderStatusRecord> activeBorders)
        {
            if (world == null || power == null) return;

            OverallCapabilityScore = power.AggregateCompositePower;

            // Defensibility calculation
            float fortPoints = 0f;
            for (int i = 0; i < controlledSettlements.Count; i++)
            {
                var s = world.GetSettlement(controlledSettlements[i]);
                if (s != null)
                {
                    fortPoints += 1.0f + (s.Formations.Count * 0.5f);
                }
            }
            int settlementCount = Math.Max(1, controlledSettlements.Count);
            FortificationDensity = Math.Clamp(fortPoints / (settlementCount * 1.5f), 0.1f, 1.0f);
            NaturalBarrierProtection = power.GeographicPower >= 0.6f ? 0.75f : 0.45f;
            InteriorLinesAdvantage = Math.Clamp(1.0f - (settlementCount * 0.08f), 0.2f, 0.95f);
            DefensibilityRating = Math.Clamp((FortificationDensity * 0.4f) + (NaturalBarrierProtection * 0.4f) + (InteriorLinesAdvantage * 0.2f), 0.1f, 1.0f);

            // Projection & Range
            MaritimeProjectionCapability = Math.Clamp(power.HarborBerthsCount / 8.0f, 0.05f, 1.0f);
            MaxLogisticalRangeKm = 200f + (power.MilitaryPower * 300f) + (MaritimeProjectionCapability * 250f);

            // Dependencies
            HasDomesticGrainSelfSufficiency = power.TotalGrainSurplusTons >= 0;
            ImportDependencyRatio = Math.Clamp(0.5f - (power.EconomicPower * 0.3f), 0.05f, 0.95f);

            // Vulnerabilities & Fronts
            int hostileFronts = 0;
            float borderRisk = 0f;
            if (activeBorders != null)
            {
                for (int b = 0; b < activeBorders.Count; b++)
                {
                    var border = activeBorders[b];
                    if (border.ActorAId == ActorId || border.ActorBId == ActorId)
                    {
                        if (border.Status == BorderStatus.ContestedTension || border.Status == BorderStatus.RaidedDisputed)
                        {
                            hostileFronts++;
                            borderRisk += border.FrictionLevel;
                        }
                    }
                }
            }
            ReachableHostileActorsCount = hostileFronts;
            FrontierExposureScore = Math.Clamp(borderRisk * 0.5f + (settlementCount * 0.1f), 0.0f, 1.0f);
            VulnerableToMultiFrontWar = hostileFronts >= 2;
            VulnerableToMaritimeBlockade = MaritimeProjectionCapability > 0.3f && power.HarborBerthsCount > 0;
            VulnerableToCropFailure = power.TotalGrainSurplusTons < 200;

            // Constraints
            OverextensionFriction = Math.Clamp((settlementCount - 3) * 0.15f, 0.0f, 0.85f);
            CoalitionRiskScore = Math.Clamp((OverallCapabilityScore - 0.45f) * 2.0f, 0.0f, 1.0f);
        }
    }
}
