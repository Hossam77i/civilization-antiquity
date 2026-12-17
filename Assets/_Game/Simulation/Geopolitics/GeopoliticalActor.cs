using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Geopolitics
{
    /// <summary>
    /// Represents a sovereign or semi-autonomous geopolitical entity in the emergent world order.
    /// Can be a territorial Kingdom, City-State, Empire, Nomadic Confederation, Merchant League, or Non-State Actor.
    /// Operates under strict causal parity: no free resources, no omniscient vision, pays real costs for statecraft.
    /// </summary>
    public sealed class GeopoliticalActor
    {
        public uint ActorId { get; init; }
        public uint KingdomId { get; init; }
        public string Name { get; set; }
        public CivilizationActorType ActorType { get; set; }
        public RegionalSystemId PrimaryRegion { get; set; }

        public uint CapitalSettlementId { get; set; }
        public List<uint> ControlledSettlementIds { get; } = new();
        public List<uint> ControlledTerritoryIds { get; } = new();

        public MultidimensionalPowerProfile PowerProfile { get; set; }
        public StrategicPosition Position { get; set; }

        // Suzerainty & Subordination
        public bool IsSovereign => SuzerainActorId == 0;
        public uint SuzerainActorId { get; set; }
        public float AutonomyLevel { get; set; } // 0.0f = annexed puppet, 1.0f = completely independent
        public int AnnualTributeSilver { get; set; }
        public int AnnualTributeGrainTons { get; set; }

        // Overextension & State Fragility
        public float OverextensionIndex { get; set; } // 0.0f = compact core, 1.0f = imperial overstretch
        public float InternalLegitimacy { get; set; } // 0.0f = civil war risk, 1.0f = unshakeable
        public float WarExhaustion { get; set; }      // 0.0f = peaceful, 1.0f = societal collapse

        // Bilateral Postures (ActorId -> GeopoliticalPosture)
        public Dictionary<uint, GeopoliticalPosture> Postures { get; } = new();

        // Strategic Memory (Past interactions, betrayals, and obligations)
        public Dictionary<uint, int> HistoricalBetrayalsByActor { get; } = new();
        public Dictionary<uint, int> WarsFoughtAgainstActor { get; } = new();
        public Dictionary<uint, int> TreatiesHonoredWithActor { get; } = new();

        public GeopoliticalActor(
            uint actorId,
            uint kingdomId,
            string name,
            CivilizationActorType actorType,
            RegionalSystemId primaryRegion,
            uint capitalSettlementId)
        {
            ActorId = actorId;
            KingdomId = kingdomId;
            Name = name;
            ActorType = actorType;
            PrimaryRegion = primaryRegion;
            CapitalSettlementId = capitalSettlementId;

            PowerProfile = new MultidimensionalPowerProfile(kingdomId);
            Position = new StrategicPosition(actorId);

            AutonomyLevel = 1.0f;
            SuzerainActorId = 0;
            AnnualTributeSilver = 0;
            AnnualTributeGrainTons = 0;

            OverextensionIndex = 0.0f;
            InternalLegitimacy = 0.85f;
            WarExhaustion = 0.0f;
        }

        public void AddSettlement(uint settlementId)
        {
            if (!ControlledSettlementIds.Contains(settlementId))
            {
                ControlledSettlementIds.Add(settlementId);
            }
        }

        public void RemoveSettlement(uint settlementId)
        {
            ControlledSettlementIds.Remove(settlementId);
        }

        public GeopoliticalPosture GetPostureTowards(uint targetActorId)
        {
            if (targetActorId == ActorId) return GeopoliticalPosture.NeutralWatch;
            if (Postures.TryGetValue(targetActorId, out var posture))
            {
                return posture;
            }
            return GeopoliticalPosture.NeutralWatch;
        }

        public void SetPostureTowards(uint targetActorId, GeopoliticalPosture posture)
        {
            if (targetActorId == ActorId) return;
            Postures[targetActorId] = posture;
        }

        public void RecordBetrayal(uint culpritActorId)
        {
            if (!HistoricalBetrayalsByActor.ContainsKey(culpritActorId))
                HistoricalBetrayalsByActor[culpritActorId] = 0;
            HistoricalBetrayalsByActor[culpritActorId]++;
        }

        public void RecordTreatyHonored(uint partnerActorId)
        {
            if (!TreatiesHonoredWithActor.ContainsKey(partnerActorId))
                TreatiesHonoredWithActor[partnerActorId] = 0;
            TreatiesHonoredWithActor[partnerActorId]++;
        }

        public void RecordWar(uint opponentActorId)
        {
            if (!WarsFoughtAgainstActor.ContainsKey(opponentActorId))
                WarsFoughtAgainstActor[opponentActorId] = 0;
            WarsFoughtAgainstActor[opponentActorId]++;
        }

        /// <summary>
        /// Recalculates overextension index from territorial span vs institutional administrative capacity.
        /// </summary>
        public void UpdateOverextension(SimulationWorld world)
        {
            if (world == null) return;
            float adminReach = PowerProfile?.AdministrativeReach ?? 0.70f;
            int settlementCount = ControlledSettlementIds.Count;

            // Ideal core size supported by current administrative capacity
            float capacity = 2.0f + (adminReach * 5.0f);
            if (settlementCount > capacity)
            {
                OverextensionIndex = Math.Clamp((settlementCount - capacity) / (capacity * 1.5f), 0.0f, 1.0f);
            }
            else
            {
                OverextensionIndex = 0.0f;
            }

            // High war exhaustion erodes legitimacy
            if (WarExhaustion > 0.5f)
            {
                InternalLegitimacy = Math.Clamp(InternalLegitimacy - 0.001f * WarExhaustion, 0.1f, 1.0f);
            }
        }
    }
}
