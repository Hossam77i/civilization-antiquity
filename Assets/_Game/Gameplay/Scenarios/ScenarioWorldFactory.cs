using System;
using Game.Content;
using Game.Simulation.Progression;
using Game.Simulation.World;

namespace Game.Gameplay.Scenarios
{
    /// <summary>
    /// Factory for generating authoritative simulation worlds corresponding to distinct
    /// historical scenarios across the Bronze Age, Mediterranean, Mesopotamia, and Old Kingdom.
    /// Fully deterministic and decoupled from presentation.
    /// </summary>
    public static class ScenarioWorldFactory
    {
        public static SimulationWorld CreateWorldForScenario(string scenarioId, ulong seed = 4242UL)
            => CreateWorldForScenario(scenarioId, seed, GameDifficultyMode.Standard);

        public static SimulationWorld CreateWorldForScenario(string scenarioId, ulong seed, GameDifficultyMode difficulty)
        {
            if (string.IsNullOrEmpty(scenarioId))
            {
                var defWorld = BronzeAgeNileScenario.CreateDefault(seed);
                defWorld.Progression.Configure(GamePlayMode.Sandbox, difficulty, playerKingdomId: 1);
                EconomicHealthMonitor.Evaluate(defWorld, defWorld.Progression);
                return defWorld;
            }

            if (scenarioId.StartsWith("GuidedChronicle", StringComparison.OrdinalIgnoreCase) ||
                scenarioId.StartsWith("BronzeAgeNile_Guided", StringComparison.OrdinalIgnoreCase))
            {
                var guided = BronzeAgeNileScenario.CreateGuidedChronicle(seed, difficulty);
                BronzeAgeNileContent.LoadIntoWorld(guided);
                return guided;
            }

            if (scenarioId.StartsWith("BronzeAgeCollapse", StringComparison.OrdinalIgnoreCase))
            {
                var w = BronzeAgeCollapseScenario.CreateDefault(seed);
                w.Progression.Configure(GamePlayMode.Sandbox, difficulty, playerKingdomId: 1);
                EconomicHealthMonitor.Evaluate(w, w.Progression);
                return w;
            }

            if (scenarioId.StartsWith("AegeanBronze", StringComparison.OrdinalIgnoreCase) ||
                scenarioId.StartsWith("ClassicalMediterranean", StringComparison.OrdinalIgnoreCase))
            {
                var w = AegeanBronzeScenario.CreateDefault(seed);
                w.Progression.Configure(GamePlayMode.Sandbox, difficulty, playerKingdomId: 10);
                EconomicHealthMonitor.Evaluate(w, w.Progression);
                return w;
            }

            if (scenarioId.StartsWith("Mesopotamian", StringComparison.OrdinalIgnoreCase) ||
                scenarioId.StartsWith("FertileCrescent", StringComparison.OrdinalIgnoreCase))
            {
                var w = MesopotamianBronzeScenario.CreateDefault(seed);
                w.Progression.Configure(GamePlayMode.Sandbox, difficulty, playerKingdomId: 20);
                EconomicHealthMonitor.Evaluate(w, w.Progression);
                return w;
            }

            if (scenarioId.StartsWith("OldKingdom", StringComparison.OrdinalIgnoreCase))
            {
                var w = OldKingdomGenesisScenario.CreateDefault(seed);
                w.Progression.Configure(GamePlayMode.Sandbox, difficulty, playerKingdomId: 30);
                EconomicHealthMonitor.Evaluate(w, w.Progression);
                return w;
            }

            // Default to primary Bronze Age Nile vertical slice
            var fallback = BronzeAgeNileScenario.CreateDefault(seed);
            fallback.Progression.Configure(GamePlayMode.Sandbox, difficulty, playerKingdomId: 1);
            EconomicHealthMonitor.Evaluate(fallback, fallback.Progression);
            return fallback;
        }
    }
}
