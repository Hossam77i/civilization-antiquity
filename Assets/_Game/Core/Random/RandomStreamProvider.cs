using System;

namespace Game.Core.Random
{
    /// <summary>
    /// Central controlled provider of deterministic simulation random streams.
    /// Manages independent streams derived from a master world seed.
    /// Pre-allocates stream instances to guarantee zero heap allocations during retrieval.
    /// </summary>
    public sealed class RandomStreamProvider
    {
        private const int TotalDefinedStreams = 42;
        private readonly DeterministicRandom[] _streams;
        private ulong _rootSeed;

        public RandomStreamProvider(ulong rootSeed)
        {
            _rootSeed = rootSeed;
            _streams = new DeterministicRandom[TotalDefinedStreams];

            for (int i = 0; i < TotalDefinedStreams; i++)
            {
                var id = (RandomStreamId)i;
                _streams[i] = new DeterministicRandom(id, rootSeed);
            }
        }

        #region Properties

        public ulong RootSeed => _rootSeed;

        public IRandomStream WorldGen   => GetStream(RandomStreamId.WorldGeneration);
        public IRandomStream Climate    => GetStream(RandomStreamId.Climate);
        public IRandomStream Population => GetStream(RandomStreamId.Population);
        public IRandomStream Economy    => GetStream(RandomStreamId.Economy);
        public IRandomStream Warfare    => GetStream(RandomStreamId.Warfare);
        public IRandomStream Diplomacy  => GetStream(RandomStreamId.Diplomacy);
        public IRandomStream Characters => GetStream(RandomStreamId.Characters);
        public IRandomStream Events     => GetStream(RandomStreamId.Events);
        public IRandomStream Agronomy   => GetStream(RandomStreamId.Agronomy);
        public IRandomStream Breeding   => GetStream(RandomStreamId.Breeding);
        public IRandomStream Science    => GetStream(RandomStreamId.Science);
        public IRandomStream ScienceDiscovery => GetStream(RandomStreamId.ScienceDiscovery);
        public IRandomStream ScienceExperiment => GetStream(RandomStreamId.ScienceExperiment);
        public IRandomStream ScienceValidation => GetStream(RandomStreamId.ScienceValidation);
        public IRandomStream ScienceRetooling => GetStream(RandomStreamId.ScienceRetooling);
        public IRandomStream ScienceEconomicAdoption => GetStream(RandomStreamId.ScienceEconomicAdoption);
        public IRandomStream Civics => GetStream(RandomStreamId.Civics);
        public IRandomStream Municipalities => GetStream(RandomStreamId.Municipalities);
        public IRandomStream Health => GetStream(RandomStreamId.Health);
        public IRandomStream Epidemiology => GetStream(RandomStreamId.Epidemiology);
        public IRandomStream Culture => GetStream(RandomStreamId.Culture);
        public IRandomStream Tourism => GetStream(RandomStreamId.Tourism);
        public IRandomStream NaturalHazards => GetStream(RandomStreamId.NaturalHazards);
        public IRandomStream CulturalEvents => GetStream(RandomStreamId.CulturalEvents);
        public IRandomStream Politics => GetStream(RandomStreamId.Politics);
        public IRandomStream Elections => GetStream(RandomStreamId.Elections);
        public IRandomStream Succession => GetStream(RandomStreamId.Succession);
        public IRandomStream PoliticalEvents => GetStream(RandomStreamId.PoliticalEvents);
        public IRandomStream PoliticalConflict => GetStream(RandomStreamId.PoliticalConflict);
        public IRandomStream Intelligence => GetStream(RandomStreamId.Intelligence);
        public IRandomStream Espionage => GetStream(RandomStreamId.Espionage);
        public IRandomStream NonStateActors => GetStream(RandomStreamId.NonStateActors);
        public IRandomStream ForeignInterference => GetStream(RandomStreamId.ForeignInterference);
        public IRandomStream Trade => GetStream(RandomStreamId.Trade);
        public IRandomStream Maritime => GetStream(RandomStreamId.Maritime);
        public IRandomStream Smuggling => GetStream(RandomStreamId.Smuggling);
        public IRandomStream Monuments => GetStream(RandomStreamId.Monuments);
        public IRandomStream Engineering => GetStream(RandomStreamId.Engineering);
        public IRandomStream Construction => GetStream(RandomStreamId.Construction);
        public IRandomStream EmergentHistory => GetStream(RandomStreamId.EmergentHistory);
        public IRandomStream MacroEvents => GetStream(RandomStreamId.MacroEvents);
        public IRandomStream HistoricalMemory => GetStream(RandomStreamId.HistoricalMemory);

        #endregion

        #region Stream Access

        /// <summary>
        /// Retrieves the isolated random stream designated for a specific simulation domain.
        /// Zero allocations. Fast array index lookup.
        /// </summary>
        public IRandomStream GetStream(RandomStreamId streamId)
        {
            int index = (int)streamId;
            if (index < 0 || index >= _streams.Length)
                throw new ArgumentOutOfRangeException(nameof(streamId), $"Unsupported stream ID: {streamId}");

            return _streams[index];
        }

        /// <summary>
        /// Re-initializes all simulation streams from a new master world seed.
        /// </summary>
        public void ResetAll(ulong newRootSeed)
        {
            _rootSeed = newRootSeed;
            for (int i = 0; i < _streams.Length; i++)
            {
                _streams[i].Reset(newRootSeed);
            }
        }

        #endregion

        #region Persistence

        public RandomSystemSaveData SaveState()
        {
            var data = new RandomSystemSaveData
            {
                Version = RandomSystemSaveData.CurrentVersion,
                RootSeed = _rootSeed
            };

            for (int i = 0; i < _streams.Length; i++)
            {
                var stream = _streams[i];
                var state = stream.State;
                data.Streams.Add(new RandomSystemSaveData.StreamSaveEntry
                {
                    StreamId = (byte)stream.StreamId,
                    State0 = state.State0,
                    State1 = state.State1,
                    InvocationCount = state.InvocationCount
                });
            }

            return data;
        }

        public void RestoreState(RandomSystemSaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            _rootSeed = data.RootSeed;

            foreach (var entry in data.Streams)
            {
                int index = entry.StreamId;
                if (index >= 0 && index < _streams.Length)
                {
                    _streams[index].RestoreState(new DeterministicRandomState(entry.State0, entry.State1, entry.InvocationCount));
                }
            }
        }

        #endregion
    }
}
