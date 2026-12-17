using System;
using System.Collections.Generic;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Strategy
{
    /// <summary>
    /// Coordinates autonomous national strategy for AI-controlled kingdoms.
    /// Operates under strict simulation parity: zero resource cheating, zero omniscience.
    /// </summary>
    public sealed class AiStrategicEngine
    {
        private readonly Dictionary<uint, AiStrategicActor> _actors = new();

        public IReadOnlyDictionary<uint, AiStrategicActor> Actors => _actors;

        public AiStrategicActor GetOrCreateActor(uint kingdomId, StrategicPersonality personality = StrategicPersonality.Balanced)
        {
            if (!_actors.TryGetValue(kingdomId, out var actor))
            {
                actor = new AiStrategicActor(kingdomId, personality);
                _actors[kingdomId] = actor;
            }
            return actor;
        }

        public bool TryGetActor(uint kingdomId, out AiStrategicActor actor)
        {
            return _actors.TryGetValue(kingdomId, out actor);
        }

        public void RegisterActor(AiStrategicActor actor)
        {
            if (actor != null)
            {
                _actors[actor.KingdomId] = actor;
            }
        }

        public void StepMonthly(SimulationWorld world)
        {
            if (world == null) return;

            // Ensure all foreign polities have an AI actor
            if (world.Polities != null)
            {
                foreach (var polity in world.Polities)
                {
                    if (polity == null) continue;

                    // Skip player kingdom (default kingdom 1 unless configured otherwise)
                    if (world.Strategy != null && polity.KingdomId == world.Strategy.PlayerKingdomId)
                        continue;

                    if (!_actors.ContainsKey(polity.KingdomId))
                    {
                        // Assign personality based on ruler or kingdom archetype
                        StrategicPersonality personality = (polity.KingdomId % 8) switch
                        {
                            0 => StrategicPersonality.Militaristic,
                            1 => StrategicPersonality.Agrarian,
                            2 => StrategicPersonality.Mercantile,
                            3 => StrategicPersonality.Scholarly,
                            4 => StrategicPersonality.Religious,
                            5 => StrategicPersonality.Administrative,
                            6 => StrategicPersonality.Expansionist,
                            _ => StrategicPersonality.Balanced
                        };
                        GetOrCreateActor(polity.KingdomId, personality);
                    }
                }
            }

            HistoricalDate currentDate = world.Clock.CurrentDate;
            foreach (var kvp in _actors)
            {
                kvp.Value.StepStrategyCycle(world, currentDate);
            }
        }

        public void Clear()
        {
            _actors.Clear();
        }
    }
}
