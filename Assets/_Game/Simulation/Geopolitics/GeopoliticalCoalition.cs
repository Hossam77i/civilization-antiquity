using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Geopolitics
{
    /// <summary>
    /// Models emergent multi-state coalitions formed to maintain the balance of power
    /// against an aggressive or disproportionately powerful regional hegemon.
    /// Dissolves naturally once the target is contained or internal rivalries rupture cohesion.
    /// </summary>
    public sealed class GeopoliticalCoalition
    {
        public uint CoalitionId { get; init; }
        public string Name { get; set; }
        public uint TargetActorId { get; init; }
        public uint LeaderActorId { get; set; }
        public List<uint> MemberActorIds { get; } = new();
        public float Cohesion { get; set; } // 0.0f = fractured, 1.0f = unified command
        public bool IsActive { get; set; }
        public string FormationReason { get; set; }

        public GeopoliticalCoalition(
            uint coalitionId,
            string name,
            uint targetActorId,
            uint leaderActorId,
            string formationReason)
        {
            CoalitionId = coalitionId;
            Name = name;
            TargetActorId = targetActorId;
            LeaderActorId = leaderActorId;
            FormationReason = formationReason;
            Cohesion = 0.85f;
            IsActive = true;
            MemberActorIds.Add(leaderActorId);
        }

        public bool IsMember(uint actorId) => MemberActorIds.Contains(actorId);

        public void AddMember(uint actorId)
        {
            if (!MemberActorIds.Contains(actorId) && actorId != TargetActorId)
            {
                MemberActorIds.Add(actorId);
            }
        }

        public void RemoveMember(uint actorId)
        {
            MemberActorIds.Remove(actorId);
            if (actorId == LeaderActorId && MemberActorIds.Count > 0)
            {
                LeaderActorId = MemberActorIds[0];
            }
            if (MemberActorIds.Count < 2)
            {
                IsActive = false; // A coalition requires at least 2 members
            }
        }
    }

    public sealed class CoalitionSystem
    {
        private readonly List<GeopoliticalCoalition> _coalitions = new();
        private uint _nextCoalitionId = 1;

        public IReadOnlyList<GeopoliticalCoalition> Coalitions => _coalitions;

        public void Clear()
        {
            _coalitions.Clear();
            _nextCoalitionId = 1;
        }

        public GeopoliticalCoalition FormCoalition(
            string name,
            uint targetActorId,
            uint leaderActorId,
            string reason)
        {
            var coalition = new GeopoliticalCoalition(_nextCoalitionId++, name, targetActorId, leaderActorId, reason);
            _coalitions.Add(coalition);
            return coalition;
        }

        public GeopoliticalCoalition FindCoalitionAgainst(uint targetActorId)
        {
            for (int i = 0; i < _coalitions.Count; i++)
            {
                if (_coalitions[i].IsActive && _coalitions[i].TargetActorId == targetActorId)
                {
                    return _coalitions[i];
                }
            }
            return null;
        }

        public List<GeopoliticalCoalition> GetCoalitionsForActor(uint actorId)
        {
            var result = new List<GeopoliticalCoalition>();
            for (int i = 0; i < _coalitions.Count; i++)
            {
                if (_coalitions[i].IsActive && _coalitions[i].IsMember(actorId))
                {
                    result.Add(_coalitions[i]);
                }
            }
            return result;
        }

        /// <summary>
        /// Evaluates emergent coalition formation and dissolution based on balance-of-power logic.
        /// </summary>
        public void StepMonthly(SimulationWorld world, MasterGeopoliticsSystem geopolitics)
        {
            if (world == null || geopolitics == null) return;

            // Check existing coalitions for dissolution or cohesion decay
            for (int i = 0; i < _coalitions.Count; i++)
            {
                var coalition = _coalitions[i];
                if (!coalition.IsActive) continue;

                var target = geopolitics.GetActor(coalition.TargetActorId);
                if (target == null || target.PowerProfile.AggregateCompositePower < 0.35f || target.WarExhaustion > 0.70f)
                {
                    coalition.IsActive = false;
                    world.Chronicle?.RecordEvent(
                        world.Clock.CurrentDate,
                        $"The {coalition.Name} has disbanded as the threat from {target?.Name ?? "the adversary"} has diminished.");
                    continue;
                }

                // Check internal rivalries among members
                float frictionSum = 0f;
                int pairs = 0;
                for (int m1 = 0; m1 < coalition.MemberActorIds.Count; m1++)
                {
                    for (int m2 = m1 + 1; m2 < coalition.MemberActorIds.Count; m2++)
                    {
                        var b = geopolitics.Borders.FindBorder(coalition.MemberActorIds[m1], coalition.MemberActorIds[m2]);
                        if (b != null)
                        {
                            frictionSum += b.FrictionLevel;
                            pairs++;
                        }
                    }
                }

                if (pairs > 0 && (frictionSum / pairs) > 0.60f)
                {
                    coalition.Cohesion = Math.Clamp(coalition.Cohesion - 0.05f, 0.0f, 1.0f);
                    if (coalition.Cohesion < 0.20f)
                    {
                        coalition.IsActive = false;
                        world.Chronicle?.RecordEvent(
                            world.Clock.CurrentDate,
                            $"Internal rivalries have fractured the {coalition.Name}, causing its collapse.");
                    }
                }
            }

            // Check for emergent coalition needs against overwhelming hegemons
            var actors = geopolitics.AllActors;
            for (int a = 0; a < actors.Count; a++)
            {
                var candidateTarget = actors[a];
                if (candidateTarget.PowerProfile.AggregateCompositePower > 0.65f)
                {
                    // Check if already targeted
                    if (FindCoalitionAgainst(candidateTarget.ActorId) != null) continue;

                    // Search for threatened neighbors willing to unite
                    var threatenedNeighbors = new List<GeopoliticalActor>();
                    for (int b = 0; b < actors.Count; b++)
                    {
                        if (b == a) continue;
                        var neighbor = actors[b];
                        if (neighbor.PrimaryRegion == candidateTarget.PrimaryRegion &&
                            neighbor.PowerProfile.AggregateCompositePower < candidateTarget.PowerProfile.AggregateCompositePower * 0.7f)
                        {
                            threatenedNeighbors.Add(neighbor);
                        }
                    }

                    if (threatenedNeighbors.Count >= 2)
                    {
                        var leader = threatenedNeighbors[0];
                        var coalition = FormCoalition(
                            $"{candidateTarget.PrimaryRegion} Balancing League",
                            candidateTarget.ActorId,
                            leader.ActorId,
                            $"Formed to counterbalance the growing hegemony of {candidateTarget.Name}");

                        for (int m = 1; m < threatenedNeighbors.Count; m++)
                        {
                            coalition.AddMember(threatenedNeighbors[m].ActorId);
                        }

                        world.Chronicle?.RecordEvent(
                            world.Clock.CurrentDate,
                            $"The {coalition.Name} has formed under {leader.Name}'s leadership to contain the expansion of {candidateTarget.Name}.");
                    }
                }
            }
        }
    }
}
