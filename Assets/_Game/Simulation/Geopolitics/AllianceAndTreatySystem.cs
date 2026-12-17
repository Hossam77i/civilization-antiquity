using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Geopolitics
{
    /// <summary>
    /// Models bilateral and multilateral treaties, defensive alliances, and alliance credibility.
    /// In the Bronze Age, oaths before gods (Amun, Baal, Teshub) carried enormous diplomatic weight;
    /// breaking them shattered international prestige and credibility.
    /// </summary>
    public sealed class GeopoliticalTreaty
    {
        public uint TreatyId { get; init; }
        public string TreatyName { get; set; }
        public uint SignatoryAId { get; init; }
        public uint SignatoryBId { get; init; }

        public bool IsMutualDefensePact { get; set; }
        public bool IsNonAggressionPact { get; set; }
        public bool GrantsMilitaryAccess { get; set; }
        public bool GrantsTradePrivileges { get; set; }
        public bool IsVassalageTreaty { get; set; }

        public int DurationDaysTotal { get; set; }
        public int ElapsedDays { get; set; }
        public bool IsActive { get; set; }

        public GeopoliticalTreaty(
            uint treatyId,
            string name,
            uint signatoryAId,
            uint signatoryBId,
            int durationDays = 3600) // ~10 Bronze Age years
        {
            TreatyId = treatyId;
            TreatyName = name;
            SignatoryAId = signatoryAId;
            SignatoryBId = signatoryBId;
            DurationDaysTotal = durationDays;
            ElapsedDays = 0;
            IsActive = true;
        }

        public bool Involves(uint actorId) => SignatoryAId == actorId || SignatoryBId == actorId;

        public uint GetPartner(uint actorId)
        {
            if (SignatoryAId == actorId) return SignatoryBId;
            if (SignatoryBId == actorId) return SignatoryAId;
            return 0;
        }
    }

    public sealed class AllianceAndTreatySystem
    {
        private readonly List<GeopoliticalTreaty> _treaties = new();
        private uint _nextTreatyId = 1;

        public IReadOnlyList<GeopoliticalTreaty> Treaties => _treaties;

        public void Clear()
        {
            _treaties.Clear();
            _nextTreatyId = 1;
        }

        public GeopoliticalTreaty SignTreaty(
            string name,
            uint actorAId,
            uint actorBId,
            bool mutualDefense,
            bool nonAggression,
            bool militaryAccess,
            bool tradePrivileges,
            bool isVassalage = false,
            int durationDays = 3600)
        {
            var existing = FindTreaty(actorAId, actorBId);
            if (existing != null)
            {
                existing.IsActive = false; // Superseded
            }

            var treaty = new GeopoliticalTreaty(_nextTreatyId++, name, actorAId, actorBId, durationDays)
            {
                IsMutualDefensePact = mutualDefense,
                IsNonAggressionPact = nonAggression,
                GrantsMilitaryAccess = militaryAccess,
                GrantsTradePrivileges = tradePrivileges,
                IsVassalageTreaty = isVassalage
            };
            _treaties.Add(treaty);
            return treaty;
        }

        public GeopoliticalTreaty FindTreaty(uint actorAId, uint actorBId)
        {
            for (int i = 0; i < _treaties.Count; i++)
            {
                var t = _treaties[i];
                if (t.IsActive && t.Involves(actorAId) && t.Involves(actorBId))
                {
                    return t;
                }
            }
            return null;
        }

        public List<GeopoliticalTreaty> GetActiveTreatiesForActor(uint actorId)
        {
            var result = new List<GeopoliticalTreaty>();
            for (int i = 0; i < _treaties.Count; i++)
            {
                if (_treaties[i].IsActive && _treaties[i].Involves(actorId))
                {
                    result.Add(_treaties[i]);
                }
            }
            return result;
        }

        /// <summary>
        /// Evaluates the reliability and credibility of an actor honoring their defensive alliance obligations.
        /// Considers historical reliability, relative power, shared threats, and war exhaustion.
        /// </summary>
        public AllianceCredibility EvaluateCredibility(
            GeopoliticalActor actor,
            GeopoliticalActor partner,
            GeopoliticalActor aggressor)
        {
            if (actor == null || partner == null) return AllianceCredibility.Weak;

            // Past record
            actor.HistoricalBetrayalsByActor.TryGetValue(partner.ActorId, out int betrayals);
            actor.TreatiesHonoredWithActor.TryGetValue(partner.ActorId, out int honored);

            float baseCredibility = 0.65f;
            baseCredibility += honored * 0.15f;
            baseCredibility -= betrayals * 0.40f;

            // Exhaustion penalty
            baseCredibility -= actor.WarExhaustion * 0.50f;

            // Power disparity against aggressor
            if (aggressor != null && actor.PowerProfile != null && aggressor.PowerProfile != null)
            {
                float relativeStrength = actor.PowerProfile.AggregateCompositePower / Math.Max(0.01f, aggressor.PowerProfile.AggregateCompositePower);
                if (relativeStrength < 0.40f)
                {
                    baseCredibility -= 0.30f; // Intimidated by overwhelming aggressor
                }
            }

            if (baseCredibility >= 0.80f) return AllianceCredibility.High;
            if (baseCredibility >= 0.50f) return AllianceCredibility.Conditional;
            if (baseCredibility >= 0.25f) return AllianceCredibility.Weak;
            return AllianceCredibility.Collapsing;
        }

        public void StepMonthly(SimulationWorld world)
        {
            if (world == null) return;

            for (int i = 0; i < _treaties.Count; i++)
            {
                var t = _treaties[i];
                if (!t.IsActive) continue;

                t.ElapsedDays += 30;
                if (t.ElapsedDays >= t.DurationDaysTotal)
                {
                    t.IsActive = false;
                    world.Chronicle?.RecordEvent(
                        world.Clock.CurrentDate,
                        $"The historic treaty '{t.TreatyName}' between Signatories {t.SignatoryAId} and {t.SignatoryBId} has expired naturally.");
                }
            }
        }
    }
}
