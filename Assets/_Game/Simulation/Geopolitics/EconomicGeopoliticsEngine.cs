using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Geopolitics
{
    public sealed class TradeEmbargoRecord
    {
        public uint EmbargoId { get; init; }
        public uint EnforcingActorId { get; init; }
        public uint TargetActorId { get; init; }
        public bool BlocksMaritimeTrade { get; set; }
        public bool BlocksOverlandTrade { get; set; }
        public bool IsActive { get; set; }

        public TradeEmbargoRecord(uint id, uint enforcer, uint target, bool maritime, bool overland)
        {
            EmbargoId = id;
            EnforcingActorId = enforcer;
            TargetActorId = target;
            BlocksMaritimeTrade = maritime;
            BlocksOverlandTrade = overland;
            IsActive = true;
        }
    }

    /// <summary>
    /// Models economic statecraft, strategic resource dependencies, embargoes, and trade bypasses.
    /// In the Late Bronze Age, international trade was state-directed diplomacy: gifts of lapis lazuli,
    /// copper ingots from Alashiya, and timber from Byblos formed the economic lifeblood of the great powers.
    /// </summary>
    public sealed class EconomicGeopoliticsEngine
    {
        private readonly List<TradeEmbargoRecord> _embargoes = new();
        private uint _nextEmbargoId = 1;

        public IReadOnlyList<TradeEmbargoRecord> Embargoes => _embargoes;

        public void Clear()
        {
            _embargoes.Clear();
            _nextEmbargoId = 1;
        }

        public TradeEmbargoRecord EnactEmbargo(
            uint enforcerActorId,
            uint targetActorId,
            bool blocksMaritime = true,
            bool blocksOverland = true)
        {
            var existing = FindEmbargo(enforcerActorId, targetActorId);
            if (existing != null)
            {
                existing.IsActive = true;
                existing.BlocksMaritimeTrade = blocksMaritime;
                existing.BlocksOverlandTrade = blocksOverland;
                return existing;
            }

            var rec = new TradeEmbargoRecord(_nextEmbargoId++, enforcerActorId, targetActorId, blocksMaritime, blocksOverland);
            _embargoes.Add(rec);
            return rec;
        }

        public void LiftEmbargo(uint enforcerActorId, uint targetActorId)
        {
            var existing = FindEmbargo(enforcerActorId, targetActorId);
            if (existing != null)
            {
                existing.IsActive = false;
            }
        }

        public TradeEmbargoRecord FindEmbargo(uint enforcerActorId, uint targetActorId)
        {
            for (int i = 0; i < _embargoes.Count; i++)
            {
                var e = _embargoes[i];
                if (e.IsActive && e.EnforcingActorId == enforcerActorId && e.TargetActorId == targetActorId)
                {
                    return e;
                }
            }
            return null;
        }

        public bool IsTradeBlocked(uint actorAId, uint actorBId)
        {
            for (int i = 0; i < _embargoes.Count; i++)
            {
                var e = _embargoes[i];
                if (e.IsActive &&
                    ((e.EnforcingActorId == actorAId && e.TargetActorId == actorBId) ||
                     (e.EnforcingActorId == actorBId && e.TargetActorId == actorAId)))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Calculates economic vulnerability and adjusts trade route flows based on geopolitical embargoes.
        /// </summary>
        public void StepMonthly(SimulationWorld world, MasterGeopoliticsSystem geopolitics)
        {
            if (world == null || geopolitics == null) return;

            var actors = geopolitics.AllActors;
            for (int i = 0; i < actors.Count; i++)
            {
                var actor = actors[i];
                // Check if affected by active embargoes
                int activeEmbargoesAgainst = 0;
                for (int e = 0; e < _embargoes.Count; e++)
                {
                    if (_embargoes[e].IsActive && _embargoes[e].TargetActorId == actor.ActorId)
                    {
                        activeEmbargoesAgainst++;
                    }
                }

                if (activeEmbargoesAgainst > 0)
                {
                    // Degrades economic power and increases inflation / unrest
                    actor.Position.ImportDependencyRatio = Math.Clamp(actor.Position.ImportDependencyRatio + 0.05f * activeEmbargoesAgainst, 0.0f, 1.0f);
                }
            }
        }
    }
}
