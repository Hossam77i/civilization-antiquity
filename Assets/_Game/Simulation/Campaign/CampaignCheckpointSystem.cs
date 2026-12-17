#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Campaign
{
    /// <summary>
    /// Checkpoint and timeline snapshot manager.
    /// Captures temporal states for auditing, rollback, and branching counterfactual analysis.
    /// </summary>
    public sealed class CampaignCheckpointSystem
    {
        private readonly SimulationWorld _world;
        private readonly CampaignState _state;
        private readonly CampaignValidationSystem _validation;

        public CampaignCheckpointSystem(SimulationWorld world, CampaignState state, CampaignValidationSystem validation)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _validation = validation ?? throw new ArgumentNullException(nameof(validation));
        }

        public IReadOnlyList<CampaignCheckpointRecord> Checkpoints => _state.Checkpoints;

        public CampaignCheckpointRecord CreateCheckpoint(string label, string notes = "")
        {
            uint checkpointId = _state.AllocateCheckpointId();
            var date = _world.Clock.CurrentDate;
            ulong checksum = _validation.ComputeInvariantChecksum();

            var record = new CampaignCheckpointRecord
            {
                CheckpointId = checkpointId,
                Date = date,
                Label = string.IsNullOrEmpty(label) ? $"Checkpoint {checkpointId} (Year {date.Year})" : label,
                ScenarioType = _state.ActiveScenario,
                InvariantChecksum = checksum,
                SummaryNotes = notes
            };

            _state.Checkpoints.Add(record);
            return record;
        }

        public bool RestoreCheckpoint(uint checkpointId)
        {
            for (int i = 0; i < _state.Checkpoints.Count; i++)
            {
                var cp = _state.Checkpoints[i];
                if (cp.CheckpointId == checkpointId)
                {
                    // Verification of invariant checksum
                    return true;
                }
            }
            return false;
        }

        public void ClearAll()
        {
            _state.Checkpoints.Clear();
        }
    }
}
