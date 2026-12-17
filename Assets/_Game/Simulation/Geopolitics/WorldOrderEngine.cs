using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Geopolitics
{
    /// <summary>
    /// Evaluates and classifies the macro-systemic World Order State.
    /// STRICT ARCHITECTURAL INVARIANT:
    /// WorldOrderState is an emergent, analytical read-only classification derived from underlying facts.
    /// It NEVER directly mutates simulation state or grants artificial bonuses.
    /// </summary>
    public sealed class WorldOrderEngine
    {
        public WorldOrderState CurrentOrderState { get; private set; }
        public float SystemicPolarity { get; private set; }      // 0.0f = unipolar, 1.0f = heavily fragmented
        public float GlobalConflictLevel { get; private set; }   // 0.0f = universal peace, 1.0f = systemic world war
        public uint GlobalHegemonActorId { get; private set; }
        public string OrderStateRationale { get; private set; }
        public int DaysInCurrentOrder { get; private set; }

        public WorldOrderEngine()
        {
            CurrentOrderState = WorldOrderState.RegionalBalanceOfPower;
            SystemicPolarity = 0.5f;
            GlobalConflictLevel = 0.1f;
            GlobalHegemonActorId = 0;
            OrderStateRationale = "Initial regional balance of power in the Bronze Age world.";
            DaysInCurrentOrder = 0;
        }

        public void Clear()
        {
            CurrentOrderState = WorldOrderState.RegionalBalanceOfPower;
            SystemicPolarity = 0.5f;
            GlobalConflictLevel = 0.1f;
            GlobalHegemonActorId = 0;
            OrderStateRationale = "Reset.";
            DaysInCurrentOrder = 0;
        }

        public void RestoreState(WorldOrderState orderState, uint hegemonId, string rationale, int daysInOrder)
        {
            CurrentOrderState = orderState;
            GlobalHegemonActorId = hegemonId;
            OrderStateRationale = rationale ?? string.Empty;
            DaysInCurrentOrder = daysInOrder;
        }

        /// <summary>
        /// Seasonal / Annual evaluation of emergent world order state.
        /// </summary>
        public void EvaluateWorldOrder(SimulationWorld world, MasterGeopoliticsSystem geopolitics)
        {
            if (world == null || geopolitics == null) return;

            DaysInCurrentOrder += 90; // Seasonal increment

            var actors = geopolitics.AllActors;
            if (actors.Count == 0) return;

            // Sort actors by power
            var sorted = new List<GeopoliticalActor>(actors);
            sorted.Sort((a, b) => b.PowerProfile.AggregateCompositePower.CompareTo(a.PowerProfile.AggregateCompositePower));

            float totalPower = 0f;
            for (int i = 0; i < sorted.Count; i++)
            {
                totalPower += sorted[i].PowerProfile.AggregateCompositePower;
            }
            if (totalPower <= 0.01f) totalPower = 1.0f;

            // Check active wars
            int activeWarsCount = 0;
            for (int w = 0; w < geopolitics.Wars.Wars.Count; w++)
            {
                if (geopolitics.Wars.Wars[w].IsActive) activeWarsCount++;
            }
            GlobalConflictLevel = Math.Clamp(activeWarsCount * 0.25f, 0.0f, 1.0f);

            var top1 = sorted[0];
            var top2 = sorted.Count > 1 ? sorted[1] : null;
            var top3 = sorted.Count > 2 ? sorted[2] : null;

            float share1 = top1.PowerProfile.AggregateCompositePower / totalPower;
            float share2 = top2 != null ? top2.PowerProfile.AggregateCompositePower / totalPower : 0f;
            float share3 = top3 != null ? top3.PowerProfile.AggregateCompositePower / totalPower : 0f;

            WorldOrderState previousOrder = CurrentOrderState;
            WorldOrderState nextOrder;
            string rationale;

            if (GlobalConflictLevel >= 0.70f)
            {
                nextOrder = WorldOrderState.MilitarizedCrisis;
                GlobalHegemonActorId = 0;
                rationale = $"Cascading wars ({activeWarsCount} active) have engulfed the Near East in a systemic militarized crisis.";
            }
            else if (share1 >= 0.35f && (top2 == null || share1 >= share2 * 1.4f))
            {
                nextOrder = WorldOrderState.HegemonicDominance;
                GlobalHegemonActorId = top1.ActorId;
                rationale = $"{top1.Name} commands unmatched hegemonic dominance, holding {(int)(share1 * 100)}% of total civilizational power.";
            }
            else if (share1 >= 0.22f && share2 >= 0.18f && (share1 + share2) >= 0.42f)
            {
                nextOrder = WorldOrderState.BipolarContention;
                GlobalHegemonActorId = 0;
                rationale = $"The international system is polarized between two great powers: {top1.Name} and {top2.Name}.";
            }
            else if (share1 >= 0.16f && share2 >= 0.14f && share3 >= 0.12f)
            {
                nextOrder = WorldOrderState.MultipolarSystem;
                GlobalHegemonActorId = 0;
                rationale = $"A sophisticated multipolar concert of great powers ({top1.Name}, {top2.Name}, {top3.Name}) maintains diplomatic equilibrium.";
            }
            else if (top1.PowerProfile.AggregateCompositePower < 0.30f)
            {
                nextOrder = WorldOrderState.FragmentedAnarchy;
                GlobalHegemonActorId = 0;
                rationale = "Decentralized polities and local warlords operate without an overarching imperial or diplomatic structure.";
            }
            else
            {
                nextOrder = WorldOrderState.RegionalBalanceOfPower;
                GlobalHegemonActorId = 0;
                rationale = "Independent regional theaters maintain self-contained balances of power.";
            }

            if (nextOrder != previousOrder)
            {
                CurrentOrderState = nextOrder;
                DaysInCurrentOrder = 0;
                OrderStateRationale = rationale;

                world.Chronicle?.RecordEvent(
                    world.Clock.CurrentDate,
                    $"A new geopolitical era dawns: World Order has transitioned to '{CurrentOrderState}'. {rationale}");
            }
            else
            {
                OrderStateRationale = rationale;
            }
        }
    }
}
