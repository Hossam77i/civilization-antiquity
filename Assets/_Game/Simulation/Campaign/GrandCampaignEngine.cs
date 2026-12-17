#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Campaign
{
    /// <summary>
    /// Master Grand Campaign coordinator mounted on SimulationWorld.
    /// Orchestrates Scenarios, Cross-Domain Cascades, Crises, Progression, Chronicle DAG, Causal Engine, History, Checkpoints, and Conservation Validation.
    /// Strictly deterministic with 0 UnityEngine dependencies.
    /// </summary>
    public sealed class GrandCampaignEngine
    {
        private readonly SimulationWorld _world;

        public CampaignConfiguration Configuration { get; }
        public CampaignState State { get; }
        public HistoricalChronicleDag ChronicleDag { get; }
        public CausalExplanationEngine CausalEngine { get; }
        public CrossDomainCascadeEngine CascadeEngine { get; }
        public CrisisPropagationEngine CrisisEngine { get; }
        public CampaignProgressionSystem Progression { get; }
        public CampaignHistorySystem History { get; }
        public CampaignValidationSystem Validation { get; }
        public CampaignCheckpointSystem Checkpoints { get; }
        public CampaignScenarioSystem Scenarios { get; }

        private bool _hasActiveCampaign;

        public GrandCampaignEngine(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));

            Configuration = CampaignConfiguration.Default;
            State = new CampaignState();
            ChronicleDag = new HistoricalChronicleDag(State);
            CausalEngine = new CausalExplanationEngine(ChronicleDag, State);
            CascadeEngine = new CrossDomainCascadeEngine(world, State, Configuration, ChronicleDag);
            CrisisEngine = new CrisisPropagationEngine(world, State, Configuration, ChronicleDag, CascadeEngine);
            Progression = new CampaignProgressionSystem(world, State, ChronicleDag);
            History = new CampaignHistorySystem(world, State, ChronicleDag);
            Validation = new CampaignValidationSystem(world, State);
            Checkpoints = new CampaignCheckpointSystem(world, State, Validation);
            Scenarios = new CampaignScenarioSystem(world, State, ChronicleDag, CrisisEngine);
        }

        public bool HasActiveCampaign => _hasActiveCampaign;

        public void SetActive(bool active) => _hasActiveCampaign = active;

        public void StartCampaign(CampaignScenarioType scenario)
        {
            Scenarios.InitializeScenario(scenario);
            _hasActiveCampaign = true;
        }

        public void ClearAll()
        {
            State.Clear();
            ChronicleDag.ClearAll();
            CascadeEngine.ClearAll();
            CrisisEngine.ClearAll();
            History.ClearAll();
            Checkpoints.ClearAll();
            _hasActiveCampaign = false;
        }

        /// <summary>
        /// Daily tick on SimulationWorld cadence.
        /// Zero allocations; fast early exit when no campaign is running.
        /// </summary>
        public void StepDay()
        {
            if (!_hasActiveCampaign)
                return;

            if (CascadeEngine.HasActiveCascades)
            {
                CascadeEngine.StepDaily();
            }

            if (CrisisEngine.HasActiveCrises)
            {
                CrisisEngine.StepDaily();
            }
        }

        /// <summary>
        /// Weekly tick on SimulationWorld cadence.
        /// </summary>
        public void StepWeekly()
        {
            if (!_hasActiveCampaign)
                return;

            // SimLOD weekly checks
        }

        /// <summary>
        /// Monthly tick on SimulationWorld cadence.
        /// Evaluates emergent era progression and crisis diffusion.
        /// </summary>
        public void StepMonthly()
        {
            if (!_hasActiveCampaign)
                return;

            Progression.StepMonthly();

            // Periodic conservation check
            if (_world.Clock.CurrentDate.Day <= 1)
            {
                Validation.ValidateAllInvariants(out _);
            }
        }

        /// <summary>
        /// Annual tick on SimulationWorld cadence.
        /// </summary>
        public void StepAnnual()
        {
            if (!_hasActiveCampaign)
                return;

            Progression.StepAnnual();

            // Automatic checkpoint according to configured cadence
            if (Configuration.AutoCheckpointCadence == CheckpointCadence.Annual ||
                (Configuration.AutoCheckpointCadence == CheckpointCadence.Decadal && _world.Clock.CurrentDate.Year % 10 == 0) ||
                (Configuration.AutoCheckpointCadence == CheckpointCadence.CenturyScale && _world.Clock.CurrentDate.Year % 100 == 0))
            {
                Checkpoints.CreateCheckpoint($"AutoCheckpoint Year {_world.Clock.CurrentDate.Year}");
            }
        }
    }
}
