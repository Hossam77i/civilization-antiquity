using System;
using System.Collections.Generic;

namespace Game.Core.Random
{
    /// <summary>
    /// Explicit, versioned serialization DTO for the complete multi-stream PRNG system.
    /// Preserves the master root seed and the internal 128-bit states of every active stream.
    /// </summary>
    [Serializable]
    public sealed class RandomSystemSaveData
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public ulong RootSeed;
        public List<StreamSaveEntry> Streams = new();

        [Serializable]
        public struct StreamSaveEntry
        {
            public byte StreamId;
            public ulong State0;
            public ulong State1;
            public ulong InvocationCount;
        }
    }
}
