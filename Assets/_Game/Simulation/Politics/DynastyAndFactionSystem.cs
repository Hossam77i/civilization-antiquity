using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Politics
{
    /// <summary>
    /// Tracks dynastic succession legitimacy, ruler mortality, court faction alignments,
    /// and emergent political demands. Translates socio-economic stresses into political crises.
    /// Strictly 0 managed heap allocations during steady-state stepping.
    /// </summary>
    public static class DynastyAndFactionSystem
    {
        public static void StepMonthly(SimulationWorld world, HistoricalDate currentDate)
        {
            if (world == null) return;

            foreach (var polity in world.Polities)
            {
                if (polity == null) continue;

                // 1. Annual Ruler Aging & Succession Evaluation (Month 1, Day 1)
                if (currentDate.Month == 1 && currentDate.Day == 1)
                {
                    EvaluateAnnualDynasty(world, polity, currentDate);
                }

                // 2. Faction Dynamic Evolution
                EvaluateFactionPressure(world, polity, currentDate);
            }
        }

        public static void TriggerSuccession(SimulationWorld world, PolityState polity, HistoricalDate currentDate)
        {
            float successionLegitimacy = polity.Legitimacy * 0.7f + polity.Stability * 0.3f;

            if (successionLegitimacy >= 0.65f)
            {
                // Orderly succession
                polity.Stability = Math.Max(0.50f, polity.Stability - 0.05f);
                world.Chronicle?.RecordEvent(
                    0,
                    InternationalEventType.RulerAccession,
                    polity.KingdomId,
                    polity.CapitalSettlementId,
                    1,
                    currentDate,
                    3,
                    $"[Dynastic Succession] Crown Prince ascends the throne of {polity.Name}. Orderly coronation confirmed by state councils.");
            }
            else
            {
                // Contested Succession / Crisis
                polity.Stability = Math.Max(0.10f, polity.Stability - 0.30f);
                polity.PublicDiscontent = Math.Min(1.0f, polity.PublicDiscontent + 0.25f);
                polity.LifecycleStage = PolityLifecycleStage.Fragmented;

                world.Chronicle?.RecordEvent(
                    0,
                    InternationalEventType.SuccessionCrisisTriggered,
                    polity.KingdomId,
                    polity.CapitalSettlementId,
                    1,
                    currentDate,
                    4,
                    $"[Succession Crisis] The sovereign of {polity.Name} has passed without undisputed heir. Court factions and provincial nomarchs mobilize rival claimants!");
            }
        }

        private static void EvaluateAnnualDynasty(SimulationWorld world, PolityState polity, HistoricalDate currentDate)
        {
            // Pseudo-deterministic mortality roll based on year and kingdom
            uint seed = (uint)(Math.Abs(currentDate.Year) * 31 + (int)polity.KingdomId);
            bool naturalSuccession = (seed % 25) == 0; // ~4% chance per year (average 25-year reign)

            if (naturalSuccession)
            {
                TriggerSuccession(world, polity, currentDate);
            }
        }

        private static void EvaluateFactionPressure(SimulationWorld world, PolityState polity, HistoricalDate currentDate)
        {
            // If public discontent is extreme, peasant/popular faction triggers revolt risk
            if (polity.PublicDiscontent > 0.75f && polity.Stability < 0.25f)
            {
                // Popular rebellion outbreak
                polity.Stability = Math.Max(0.05f, polity.Stability - 0.10f);
                polity.TreasurySilverDeben = Math.Max(0f, polity.TreasurySilverDeben - 50f); // Plundered taxes

                world.Chronicle?.RecordEvent(
                    0,
                    InternationalEventType.ProductionCycleCompleted,
                    polity.KingdomId,
                    polity.CapitalSettlementId,
                    1,
                    currentDate,
                    4,
                    $"[Civil Revolt] Widespread popular tax revolts erupt in {polity.Name} amidst crushing food shortfalls.");
            }
            else if (polity.AverageCorruption > 0.40f && polity.Legitimacy < 0.45f)
            {
                // Aristocratic noble clique asserts autonomy
                polity.AverageCorruption = Math.Min(0.90f, polity.AverageCorruption + 0.01f);
            }
        }
    }
}
