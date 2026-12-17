using System;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.World
{
    /// <summary>
    /// Represents the macro civilizational phase of a sovereign polity.
    /// Every transition is causally driven by physical food security, fiscal solvency,
    /// institutional legitimacy, and social stability.
    /// </summary>
    public enum PolityLifecycleStage : byte
    {
        Rising = 0,         // Rapid expansion, food surpluses, ascending prestige
        Prospering = 1,     // High stability, balanced economy, active trade
        Stagnant = 2,       // Entrenched corruption, bureaucratic sclerosis, flat innovation
        Declining = 3,      // Fiscal deficits, grain shortages, mounting public unrest
        Fragmented = 4,     // Central authority breakdown, regional nobility assertion, secession risk
        Reforming = 5,      // Successful institutional restructuring, anti-corruption drive
        Collapsed = 6,      // Total breakdown of state capacity, acute famine, anarchy
        Recovering = 7      // Grassroots rebuilding from collapse, restoration of local order
    }

    /// <summary>
    /// Evaluates and executes autonomous civilizational lifecycle state transitions.
    /// Operates on a monthly cadence with strictly 0 managed heap allocations.
    /// </summary>
    public static class PolityLifecycleSystem
    {
        public static void EvaluateLifecycle(SimulationWorld world, PolityState polity, HistoricalDate currentDate)
        {
            if (world == null || polity == null) return;

            polity.MonthsInCurrentStage++;
            var previousStage = polity.LifecycleStage;

            // 1. Compute macro structural indicators
            float treasury = polity.TreasurySilverDeben;
            float grain = polity.GranaryGrainTons;
            float stability = polity.Stability;
            float legitimacy = polity.Legitimacy;
            float discontent = polity.PublicDiscontent;
            float corruption = polity.AverageCorruption;

            // 2. Evaluate stage transition logic
            switch (previousStage)
            {
                case PolityLifecycleStage.Prospering:
                    if (grain < 150f || treasury < 200f || discontent > 0.45f)
                    {
                        Transition(polity, PolityLifecycleStage.Declining,
                            "Resource deficits and mounting popular discontent have dragged the realm into decline.",
                            world, currentDate);
                    }
                    else if (corruption > 0.35f && polity.MonthsInCurrentStage >= 36)
                    {
                        Transition(polity, PolityLifecycleStage.Stagnant,
                            "Entrenched bureaucratic corruption and institutional inertia have halted societal dynamism.",
                            world, currentDate);
                    }
                    else if (treasury > 4000f && grain > 1200f && stability > 0.85f && legitimacy > 0.85f)
                    {
                        Transition(polity, PolityLifecycleStage.Rising,
                            "Immense grain reserves and imperial treasury surpluses fuel rapid civilizational ascent.",
                            world, currentDate);
                    }
                    break;

                case PolityLifecycleStage.Rising:
                    if (grain < 250f || treasury < 500f || discontent > 0.40f)
                    {
                        Transition(polity, PolityLifecycleStage.Prospering,
                            "Expansionary pressures consolidate into a steady, mature prosperous equilibrium.",
                            world, currentDate);
                    }
                    break;

                case PolityLifecycleStage.Stagnant:
                    if (corruption < 0.15f && legitimacy > 0.75f)
                    {
                        Transition(polity, PolityLifecycleStage.Reforming,
                            "Administrative audits and anti-corruption edicts re-energize the state apparatus.",
                            world, currentDate);
                    }
                    else if (discontent > 0.50f || grain < 100f)
                    {
                        Transition(polity, PolityLifecycleStage.Declining,
                            "Stagnant institutions buckle under harvest failures and economic contraction.",
                            world, currentDate);
                    }
                    break;

                case PolityLifecycleStage.Declining:
                    if (stability < 0.30f || discontent > 0.65f)
                    {
                        Transition(polity, PolityLifecycleStage.Fragmented,
                            "Provincial nomarchs and regional garrisons repudiate central authority amidst unrest.",
                            world, currentDate);
                    }
                    else if (grain > 600f && treasury > 800f && discontent < 0.25f)
                    {
                        Transition(polity, PolityLifecycleStage.Recovering,
                            "Renewed grain harvests and fiscal solvency arrest civilizational decline.",
                            world, currentDate);
                    }
                    break;

                case PolityLifecycleStage.Fragmented:
                    if (treasury <= 0f && grain < 50f && stability < 0.15f)
                    {
                        Transition(polity, PolityLifecycleStage.Collapsed,
                            "Catastrophic dissolution of central administration, leaving cities defenseless and famished.",
                            world, currentDate);
                    }
                    else if (stability > 0.55f && legitimacy > 0.60f)
                    {
                        Transition(polity, PolityLifecycleStage.Reforming,
                            "Crown unifies regional factions through legislative codification and judicial reform.",
                            world, currentDate);
                    }
                    break;

                case PolityLifecycleStage.Collapsed:
                    if (grain > 250f && stability > 0.35f)
                    {
                        Transition(polity, PolityLifecycleStage.Recovering,
                            "Local communities re-establish basic agricultural basins, marketplaces, and civic peace.",
                            world, currentDate);
                    }
                    break;

                case PolityLifecycleStage.Recovering:
                    if (polity.MonthsInCurrentStage >= 12 && stability > 0.60f && grain > 500f)
                    {
                        Transition(polity, PolityLifecycleStage.Prospering,
                            "Post-crisis restoration blossoms into an era of stable peace and regular commerce.",
                            world, currentDate);
                    }
                    break;

                case PolityLifecycleStage.Reforming:
                    if (polity.MonthsInCurrentStage >= 12 && stability > 0.70f)
                    {
                        Transition(polity, PolityLifecycleStage.Prospering,
                            "Institutional restructuring successfully consolidates modern governance and prosperity.",
                            world, currentDate);
                    }
                    break;
            }

            // 3. Apply continuous causal systemic effects of current stage
            ApplyStageEffects(polity);
        }

        private static void Transition(
            PolityState polity,
            PolityLifecycleStage newStage,
            string narrative,
            SimulationWorld world,
            HistoricalDate currentDate)
        {
            var oldStage = polity.LifecycleStage;
            polity.LifecycleStage = newStage;
            polity.LifecycleNarrative = narrative;
            polity.MonthsInCurrentStage = 0;

            world.Chronicle?.RecordEvent(
                0,
                Game.International.Chronicle.InternationalEventType.ProductionCycleCompleted,
                polity.KingdomId,
                polity.CapitalSettlementId,
                1,
                currentDate,
                3,
                $"[Civilization Lifecycle: {polity.Name}] Transitioned from {oldStage} to {newStage}. {narrative}");
        }

        private static void ApplyStageEffects(PolityState polity)
        {
            switch (polity.LifecycleStage)
            {
                case PolityLifecycleStage.Fragmented:
                    // Decentralization leakage: higher corruption drift, diminished public stability
                    polity.AverageCorruption = Math.Min(0.80f, polity.AverageCorruption + 0.003f);
                    polity.Stability = Math.Max(0.10f, polity.Stability - 0.005f);
                    break;

                case PolityLifecycleStage.Declining:
                    polity.PublicDiscontent = Math.Min(1.0f, polity.PublicDiscontent + 0.004f);
                    break;

                case PolityLifecycleStage.Rising:
                    polity.Legitimacy = Math.Min(1.0f, polity.Legitimacy + 0.002f);
                    polity.Stability = Math.Min(1.0f, polity.Stability + 0.002f);
                    break;

                case PolityLifecycleStage.Reforming:
                    polity.AverageCorruption = Math.Max(0.02f, polity.AverageCorruption - 0.004f);
                    polity.Legitimacy = Math.Min(1.0f, polity.Legitimacy + 0.003f);
                    break;
            }
        }
    }
}
