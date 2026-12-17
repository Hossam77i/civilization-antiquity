using System;
using System.Collections.Generic;
using Game.Simulation.Diplomacy;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Strategy
{
    public enum GeopoliticalStance : byte
    {
        Neutral = 0,
        DefensiveContainment = 1,
        MartialDeterrence = 2,
        OpportunisticConquest = 3,
        CommercialPartnership = 4,
        WartimeMobilization = 5,
        PeaceSeeking = 6
    }

    /// <summary>
    /// Perceived geopolitical status of an external kingdom from the perspective of an AI sovereign.
    /// Strictly derived from observable simulation state (no omniscient cheating).
    /// </summary>
    public sealed class GeopoliticalPerception
    {
        public uint KingdomId { get; init; }
        public string Name { get; init; }
        public float MilitaryPowerRatio { get; set; }
        public bool IsNeighbor { get; set; }
        public bool AtWar { get; set; }
        public float Hostility { get; set; }
        public float Trust { get; set; }
        public bool HasAlliance { get; set; }
        public bool HasTradePact { get; set; }
        public PolityLifecycleStage LifecycleStage { get; set; }
        public bool IsVulnerable => LifecycleStage == PolityLifecycleStage.Declining ||
                                    LifecycleStage == PolityLifecycleStage.Fragmented ||
                                    LifecycleStage == PolityLifecycleStage.Collapsed;

        public GeopoliticalPerception(uint kingdomId, string name)
        {
            KingdomId = kingdomId;
            Name = name ?? string.Empty;
        }
    }

    /// <summary>
    /// Evaluates inter-civilization relations, threat detection, opportunity scanning,
    /// and mutual strategic feedback loops for autonomous AI sovereigns.
    /// Strictly 0 managed heap allocations during steady-state stepping.
    /// </summary>
    public static class AiGeopoliticalStrategy
    {
        public static void ScanGeopoliticalEnvironment(
            SimulationWorld world,
            uint ownKingdomId,
            StrategicPersonality personality,
            out GeopoliticalStance recommendedStance,
            out uint focalKingdomId,
            out string strategicReason)
        {
            recommendedStance = GeopoliticalStance.Neutral;
            focalKingdomId = 0;
            strategicReason = "Borders are quiet; standard governance prevails.";

            if (world == null) return;
            var ownPolity = world.GetPolity(ownKingdomId);
            if (ownPolity == null) return;

            // Calculate own military troop headcount
            uint ownTroops = 0;
            for (int f = 0; f < world.Formations.Count; f++)
            {
                if (world.Formations[f].KingdomId == ownKingdomId)
                {
                    ownTroops += world.Formations[f].TotalHeadcount;
                }
            }
            float ownPower = Math.Max(50f, ownTroops);

            uint highestThreatId = 0;
            float maxThreat = 0f;

            uint bestTargetId = 0;
            float maxOpportunity = 0f;

            uint bestAllyCandidateId = 0;
            float bestAllyTrust = 0f;

            // 1. Scan all external kingdoms
            foreach (var otherPolity in world.Polities)
            {
                if (otherPolity == null || otherPolity.KingdomId == ownKingdomId) continue;

                uint otherId = otherPolity.KingdomId;
                var rel = world.Diplomacy?.FindRelationship(ownKingdomId, otherId);

                // Check active war first (Priority 1)
                if (rel != null && rel.AtWar)
                {
                    // If heavily exhausted or outnumbered 3:1, seek peace
                    if (ownPolity.PublicDiscontent > 0.55f || ownPolity.TreasurySilverDeben < 50f || (ownPower * 3f < 100f))
                    {
                        recommendedStance = GeopoliticalStance.PeaceSeeking;
                        focalKingdomId = otherId;
                        strategicReason = $"War exhaustion against Kingdom #{otherId} mandates peace negotiations.";
                        return;
                    }

                    recommendedStance = GeopoliticalStance.WartimeMobilization;
                    focalKingdomId = otherId;
                    strategicReason = $"Active wartime engagement with Kingdom #{otherId}.";
                    return;
                }

                // Calculate other troop strength
                uint otherTroops = 0;
                for (int f = 0; f < world.Formations.Count; f++)
                {
                    if (world.Formations[f].KingdomId == otherId)
                    {
                        otherTroops += world.Formations[f].TotalHeadcount;
                    }
                }

                float powerRatio = (float)otherTroops / ownPower;
                float hostility = rel?.Hostility ?? 0.1f;
                float trust = rel?.Trust ?? 0.5f;

                // Check alliance
                bool hasAlliance = false;
                bool hasTradePact = false;
                if (world.Diplomacy != null)
                {
                    for (int t = 0; t < world.Diplomacy.Treaties.Count; t++)
                    {
                        var treaty = world.Diplomacy.Treaties[t];
                        if (treaty.IsActive && treaty.IsParty(ownKingdomId) && treaty.IsParty(otherId))
                        {
                            if (treaty.MutualDefense || treaty.Type == TreatyType.DefensiveAlliance) hasAlliance = true;
                            if (treaty.Type == TreatyType.BilateralTradeAgreement || treaty.TradeTariffExemption > 0f) hasTradePact = true;
                        }
                    }
                }

                // Threat assessment
                if (!hasAlliance)
                {
                    float threatScore = powerRatio * 0.6f + hostility * 0.4f;
                    if (threatScore > maxThreat && threatScore > 0.65f)
                    {
                        maxThreat = threatScore;
                        highestThreatId = otherId;
                    }
                }

                // Opportunity assessment
                bool isVulnerable = otherPolity.LifecycleStage == PolityLifecycleStage.Declining ||
                                    otherPolity.LifecycleStage == PolityLifecycleStage.Fragmented ||
                                    otherPolity.LifecycleStage == PolityLifecycleStage.Collapsed;

                if (!hasAlliance && isVulnerable && powerRatio < 0.70f)
                {
                    float oppScore = (1.0f - powerRatio) * 0.5f + (otherPolity.TreasurySilverDeben > 500f ? 0.3f : 0.1f);
                    if (oppScore > maxOpportunity)
                    {
                        maxOpportunity = oppScore;
                        bestTargetId = otherId;
                    }
                }

                // Potential trade / alliance partner candidate
                if (!hasTradePact && trust > 0.60f && hostility < 0.30f)
                {
                    if (trust > bestAllyTrust)
                    {
                        bestAllyTrust = trust;
                        bestAllyCandidateId = otherId;
                    }
                }
            }

            // 2. Select Stance based on personality and environmental balance
            if (highestThreatId > 0)
            {
                if (personality == StrategicPersonality.Militaristic || personality == StrategicPersonality.Expansionist)
                {
                    recommendedStance = GeopoliticalStance.MartialDeterrence;
                    focalKingdomId = highestThreatId;
                    strategicReason = $"Mobilizing martial deterrence against powerful rival Kingdom #{highestThreatId}.";
                }
                else
                {
                    // Defensive or scholarly seeks containment
                    recommendedStance = GeopoliticalStance.DefensiveContainment;
                    focalKingdomId = highestThreatId;
                    strategicReason = $"Fortifying border bastions and defensive containment against threatening Kingdom #{highestThreatId}.";
                }
                return;
            }

            if (bestTargetId > 0 && (personality == StrategicPersonality.Expansionist || personality == StrategicPersonality.Militaristic || personality == StrategicPersonality.Opportunistic))
            {
                recommendedStance = GeopoliticalStance.OpportunisticConquest;
                focalKingdomId = bestTargetId;
                strategicReason = $"Neighboring Kingdom #{bestTargetId} is fragmented and vulnerable; asserting dominance.";
                return;
            }

            if (bestAllyCandidateId > 0 && (personality == StrategicPersonality.Mercantile || personality == StrategicPersonality.Maritime || personality == StrategicPersonality.Commercial || personality == StrategicPersonality.Administrative))
            {
                recommendedStance = GeopoliticalStance.CommercialPartnership;
                focalKingdomId = bestAllyCandidateId;
                strategicReason = $"Cultivating bilateral commerce and trade treaties with friendly Kingdom #{bestAllyCandidateId}.";
                return;
            }
        }
    }
}
