using System;
using System.Collections.Generic;

namespace Game.Core.Random
{
    /// <summary>
    /// Contract for an isolated deterministic pseudo-random number stream.
    /// Governs simulation domain generation without managed allocations or engine coupling.
    /// </summary>
    public interface IRandomStream
    {
        RandomStreamId StreamId { get; }
        ulong InvocationCount { get; }
        DeterministicRandomState State { get; }

        /// <summary> Returns an unsigned 64-bit integer across the full range [0, ulong.MaxValue]. </summary>
        ulong NextUInt64();

        /// <summary> Returns an unsigned 32-bit integer across the full range [0, uint.MaxValue]. </summary>
        uint NextUInt32();

        /// <summary>
        /// Returns an integer within [minInclusive, maxExclusive).
        /// If minInclusive >= maxExclusive, returns minInclusive.
        /// </summary>
        int NextInt(int minInclusive, int maxExclusive);

        /// <summary> Returns a floating point number in [0.0f, 1.0f) with 24-bit precision. </summary>
        float NextFloat();

        /// <summary> Returns a double precision number in [0.0, 1.0) with 53-bit precision. </summary>
        double NextDouble();

        /// <summary> Returns true with the specified probability [0.0f, 1.0f]. </summary>
        bool NextBool(float chance = 0.5f);

        /// <summary> Returns true if random float is strictly less than chance0To1. </summary>
        bool RollChance(float chance0To1);

        /// <summary>
        /// Selects an index according to relative weights.
        /// Zero allocations. Returns -1 if span is empty or total weight <= 0.
        /// </summary>
        int ChooseWeightedIndex(ReadOnlySpan<float> weights);

        /// <summary>
        /// Selects an index according to relative weights.
        /// Disambiguated array overload delegating to ReadOnlySpan.
        /// </summary>
        int ChooseWeightedIndex(float[] weights);

        /// <summary>
        /// Selects an index according to relative weights.
        /// Returns -1 if list is null, empty, or total weight <= 0.
        /// </summary>
        int ChooseWeightedIndex(IReadOnlyList<float> weights);

        /// <summary> Generates a uniform random unit vector on a 2D circle. Zero allocations. </summary>
        void NextUnitVector2D(out float x, out float y);

        /// <summary> Generates a uniform random unit vector on a 3D sphere. Zero allocations. </summary>
        void NextUnitVector3D(out float x, out float y, out float z);

        /// <summary> Restores the internal state and invocation counter. </summary>
        void RestoreState(DeterministicRandomState state);

        /// <summary> Re-initializes this stream from a root world seed. </summary>
        void Reset(ulong rootSeed);
    }
}
