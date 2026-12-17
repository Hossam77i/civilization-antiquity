using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Geopolitics
{
    /// <summary>
    /// Models the state, friction, fortification, and permeability of borders between geopolitical actors.
    /// Borders in the Bronze Age were not neat lines, but contested frontiers, marcher zones, and fortified gateways.
    /// </summary>
    public sealed class BorderStatusRecord
    {
        public uint FrontierId { get; init; }
        public uint ActorAId { get; init; }
        public uint ActorBId { get; init; }
        public RegionalSystemId RegionId { get; set; }

        public BorderStatus Status { get; set; }
        public float FrictionLevel { get; set; }        // 0.0f = harmonious frontier, 1.0f = flashpoint
        public float FortificationLevelA { get; set; }   // 0.0f to 1.0f (fortresses, towers, walls)
        public float FortificationLevelB { get; set; }
        public int GarrisonManpowerA { get; set; }
        public int GarrisonManpowerB { get; set; }
        public float SmugglingPorosity { get; set; }     // 0.0f = sealed customs cordon, 1.0f = wide open desert/sea
        public string DisputedZoneName { get; set; }
        public int DaysSinceLastIncident { get; set; }

        public BorderStatusRecord(
            uint frontierId,
            uint actorAId,
            uint actorBId,
            RegionalSystemId regionId,
            BorderStatus status,
            string disputedZoneName)
        {
            FrontierId = frontierId;
            ActorAId = actorAId;
            ActorBId = actorBId;
            RegionId = regionId;
            Status = status;
            DisputedZoneName = disputedZoneName;

            FrictionLevel = 0.20f;
            FortificationLevelA = 0.30f;
            FortificationLevelB = 0.30f;
            GarrisonManpowerA = 200;
            GarrisonManpowerB = 200;
            SmugglingPorosity = 0.45f;
            DaysSinceLastIncident = 90;
        }

        public bool Involves(uint actorId) => ActorAId == actorId || ActorBId == actorId;

        public uint GetOpposingActor(uint actorId)
        {
            if (ActorAId == actorId) return ActorBId;
            if (ActorBId == actorId) return ActorAId;
            return 0;
        }
    }

    /// <summary>
    /// Manages the frontier network, border friction accumulation, border incidents, and cross-border raiding.
    /// </summary>
    public sealed class BorderAndFrontierSystem
    {
        private readonly List<BorderStatusRecord> _borders = new();
        private uint _nextFrontierId = 1;

        public IReadOnlyList<BorderStatusRecord> Borders => _borders;

        public void Clear()
        {
            _borders.Clear();
            _nextFrontierId = 1;
        }

        public BorderStatusRecord RegisterBorder(
            uint actorAId,
            uint actorBId,
            RegionalSystemId region,
            BorderStatus initialStatus,
            string zoneName)
        {
            var existing = FindBorder(actorAId, actorBId);
            if (existing != null) return existing;

            var record = new BorderStatusRecord(_nextFrontierId++, actorAId, actorBId, region, initialStatus, zoneName);
            _borders.Add(record);
            return record;
        }

        public BorderStatusRecord FindBorder(uint actorAId, uint actorBId)
        {
            for (int i = 0; i < _borders.Count; i++)
            {
                var b = _borders[i];
                if ((b.ActorAId == actorAId && b.ActorBId == actorBId) ||
                    (b.ActorAId == actorBId && b.ActorBId == actorAId))
                {
                    return b;
                }
            }
            return null;
        }

        public List<BorderStatusRecord> GetBordersForActor(uint actorId)
        {
            var result = new List<BorderStatusRecord>();
            for (int i = 0; i < _borders.Count; i++)
            {
                if (_borders[i].Involves(actorId))
                {
                    result.Add(_borders[i]);
                }
            }
            return result;
        }

        /// <summary>
        /// Daily/weekly frontier update: checks tension, smuggling permeability, and border incidents.
        /// </summary>
        public void StepWeekly(SimulationWorld world, MasterGeopoliticsSystem geopolitics)
        {
            if (world == null || geopolitics == null) return;

            for (int i = 0; i < _borders.Count; i++)
            {
                var b = _borders[i];
                b.DaysSinceLastIncident += 7;

                var actorA = geopolitics.GetActor(b.ActorAId);
                var actorB = geopolitics.GetActor(b.ActorBId);
                if (actorA == null || actorB == null) continue;

                var postureA = actorA.GetPostureTowards(b.ActorBId);
                var postureB = actorB.GetPostureTowards(b.ActorAId);

                // High friction if either actor is aggressive or revanchist
                if (postureA == GeopoliticalPosture.AggressiveExpansion || postureB == GeopoliticalPosture.AggressiveExpansion ||
                    postureA == GeopoliticalPosture.RevanchistClaims || postureB == GeopoliticalPosture.RevanchistClaims)
                {
                    b.FrictionLevel = Math.Clamp(b.FrictionLevel + 0.05f, 0.0f, 1.0f);
                    if (b.Status == BorderStatus.StableDemarcated)
                    {
                        b.Status = BorderStatus.ContestedTension;
                    }
                }
                else if (postureA == GeopoliticalPosture.HarmoniousAlliance && postureB == GeopoliticalPosture.HarmoniousAlliance)
                {
                    b.FrictionLevel = Math.Clamp(b.FrictionLevel - 0.04f, 0.0f, 1.0f);
                    if (b.FrictionLevel < 0.20f && b.Status == BorderStatus.ContestedTension)
                    {
                        b.Status = BorderStatus.StableDemarcated;
                    }
                }

                // Porosity depends on garrison density vs border expanse
                int totalGarrison = b.GarrisonManpowerA + b.GarrisonManpowerB;
                b.SmugglingPorosity = Math.Clamp(1.0f - (totalGarrison / 2500f), 0.10f, 0.90f);

                // Flashpoint triggering border incident
                if (b.FrictionLevel > 0.85f && b.DaysSinceLastIncident > 60)
                {
                    b.DaysSinceLastIncident = 0;
                    b.Status = BorderStatus.RaidedDisputed;
                    world.Chronicle?.RecordEvent(
                        world.Clock.CurrentDate,
                        $"Border clash reported along the disputed {b.DisputedZoneName} frontier between {actorA.Name} and {actorB.Name}!");
                }
            }
        }
    }
}
