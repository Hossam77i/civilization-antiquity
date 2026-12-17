using System;
using Game.Simulation.Strategy;
using Game.Simulation.World;

namespace Game.Gameplay.Content
{
    /// <summary>
    /// Generates and initializes historical polities, settlements, and AI strategic controllers
    /// directly from validated HistoricalActorDefinition records.
    /// Preserves strict simulation parity: physical resources match historical baselines.
    /// </summary>
    public static class WorldActorGenerator
    {
        public static void InitializeWorldActors(SimulationWorld world, ContentRegistry registry, uint playerKingdomId = 1)
        {
            if (world == null || registry == null) throw new ArgumentNullException();

            uint kingdomCounter = 2; // Kingdom 1 is typically the player

            foreach (var actorDef in registry.AllActors)
            {
                // Skip or map player kingdom
                uint kingdomId;
                if (actorDef.ActorId == "ACTOR_KEMET_THEBES")
                {
                    kingdomId = playerKingdomId;
                }
                else
                {
                    kingdomId = kingdomCounter++;
                }

                // Get or create polity
                var polity = world.GetPolity(kingdomId);
                if (polity == null)
                {
                    polity = new PolityState(
                        kingdomId,
                        actorDef.Name,
                        actorDef.StartingTreasuryDeben,
                        actorDef.StartingGranaryTons,
                        1)
                    {
                        Legitimacy = 0.80f,
                        PublicDiscontent = 0.15f
                    };
                    world.AddPolity(polity);
                }

                // If not player, configure AI strategic actor with baseline personality
                if (kingdomId != playerKingdomId && world.Strategy?.AiEngine != null)
                {
                    var aiActor = world.Strategy.AiEngine.GetOrCreateActor(kingdomId, actorDef.BaselinePersonality);
                    aiActor.Personality = actorDef.BaselinePersonality;
                }
            }
        }
    }
}
