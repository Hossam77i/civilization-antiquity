#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Campaign
{
    /// <summary>
    /// Historical memory, civilizational traditions, and archaeological legacy system.
    /// Tracks historical achievements, collapsed settlement ruins, and cultural memory.
    /// </summary>
    public sealed class CampaignHistorySystem
    {
        private readonly SimulationWorld _world;
        private readonly CampaignState _state;
        private readonly HistoricalChronicleDag _dag;

        private readonly List<string> _archaeologicalRuins = new(16);
        private readonly Dictionary<uint, float> _polityHistoricalPrestige = new(16);

        public CampaignHistorySystem(SimulationWorld world, CampaignState state, HistoricalChronicleDag dag)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _dag = dag ?? throw new ArgumentNullException(nameof(dag));
        }

        public IReadOnlyList<string> ArchaeologicalRuins => _archaeologicalRuins;
        public IReadOnlyDictionary<uint, float> PolityHistoricalPrestige => _polityHistoricalPrestige;

        public void RegisterArchaeologicalRuin(string siteName, HistoricalDate abandonmentDate, string reason)
        {
            string ruinRecord = $"{siteName} (Ruins formed in Year {abandonmentDate.Year} due to {reason})";
            _archaeologicalRuins.Add(ruinRecord);

            _dag.AddNode(
                abandonmentDate,
                0,
                "ArchaeologicalSite",
                $"Ruins of {siteName}",
                $"Ancient settlement or monument was abandoned and transitioned into an archaeological site.",
                significance: 0.6f);
        }

        public void AddPrestige(uint polityId, float prestigePoints)
        {
            if (!_polityHistoricalPrestige.TryGetValue(polityId, out var current))
                current = 0f;

            _polityHistoricalPrestige[polityId] = current + prestigePoints;
        }

        public float GetPrestige(uint polityId)
        {
            return _polityHistoricalPrestige.TryGetValue(polityId, out var val) ? val : 0f;
        }

        public void ClearAll()
        {
            _archaeologicalRuins.Clear();
            _polityHistoricalPrestige.Clear();
        }
    }
}
