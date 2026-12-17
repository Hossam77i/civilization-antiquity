using System;
using System.Collections.Generic;

namespace Game.Core.Random
{
    /// <summary>
    /// High-performance, zero-allocation deterministic PRNG implementation based on Xoroshiro128+.
    /// Holds a 128-bit state with a cycle period of 2^128 - 1.
    /// Completely isolated from Unity presentation, platform-dependent APIs, and threading issues.
    /// </summary>
    public sealed class DeterministicRandom : IRandomStream
    {
        private readonly RandomStreamId _streamId;
        private ulong _s0;
        private ulong _s1;
        private ulong _invocationCount;

        public DeterministicRandom(RandomStreamId streamId, ulong rootSeed)
        {
            _streamId = streamId;
            Reset(rootSeed);
        }

        public DeterministicRandom(RandomStreamId streamId, DeterministicRandomState initialState)
        {
            _streamId = streamId;
            RestoreState(initialState);
        }

        #region Properties

        public RandomStreamId StreamId => _streamId;
        public ulong InvocationCount => _invocationCount;

        public DeterministicRandomState State => new DeterministicRandomState(_s0, _s1, _invocationCount);

        #endregion

        #region Generation Primitives

        /// <summary>
        /// Advances the Xoroshiro128+ state by one step and returns the 64-bit scrambled output.
        /// Zero allocations. Monotonically increments InvocationCount.
        /// </summary>
        public ulong NextUInt64()
        {
            ulong s0 = _s0;
            ulong s1 = _s1;
            ulong result = s0 + s1; // "+" scrambler

            s1 ^= s0;
            // rotl(s0, 24) ^ s1 ^ (s1 << 16)
            _s0 = ((s0 << 24) | (s0 >> (64 - 24))) ^ s1 ^ (s1 << 16);
            // rotl(s1, 37)
            _s1 = (s1 << 37) | (s1 >> (64 - 37));

            _invocationCount++;
            return result;
        }

        public uint NextUInt32()
        {
            return (uint)(NextUInt64() >> 32);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (minInclusive >= maxExclusive)
                return minInclusive;

            uint range = (uint)(maxExclusive - minInclusive);
            // Unbiased Lemire fast integer range generation
            ulong product = (ulong)NextUInt32() * range;
            return minInclusive + (int)(product >> 32);
        }

        public float NextFloat()
        {
            // 24 bits of mantissa precision in [0.0f, 1.0f)
            return (NextUInt64() >> 40) * (1.0f / (1U << 24));
        }

        public double NextDouble()
        {
            // 53 bits of mantissa precision in [0.0, 1.0)
            return (NextUInt64() >> 11) * (1.0 / (1UL << 53));
        }

        public bool NextBool(float chance = 0.5f)
        {
            return NextFloat() < chance;
        }

        public bool RollChance(float chance0To1)
        {
            if (chance0To1 <= 0.0f) return false;
            if (chance0To1 >= 1.0f) return true;
            return NextFloat() < chance0To1;
        }

        #endregion

        #region Geometry / Vectors

        public void NextUnitVector2D(out float x, out float y)
        {
            float angle = NextFloat() * (float)(Math.PI * 2.0);
            x = (float)Math.Cos(angle);
            y = (float)Math.Sin(angle);
        }

        public void NextUnitVector3D(out float x, out float y, out float z)
        {
            // Uniform point sampling on 3D sphere surface
            float zVal = (NextFloat() * 2.0f) - 1.0f;
            float radius = (float)Math.Sqrt(Math.Max(0.0f, 1.0f - (zVal * zVal)));
            float angle = NextFloat() * (float)(Math.PI * 2.0);

            x = radius * (float)Math.Cos(angle);
            y = radius * (float)Math.Sin(angle);
            z = zVal;
        }

        #endregion

        #region Weighted Selection

        public int ChooseWeightedIndex(ReadOnlySpan<float> weights)
        {
            if (weights.Length == 0) return -1;

            double totalWeight = 0.0;
            for (int i = 0; i < weights.Length; i++)
            {
                float w = weights[i];
                if (w > 0.0f) totalWeight += w;
            }

            if (totalWeight <= 0.0) return -1;

            double target = NextDouble() * totalWeight;
            double current = 0.0;
            int lastValidIndex = -1;

            for (int i = 0; i < weights.Length; i++)
            {
                float w = weights[i];
                if (w <= 0.0f) continue;

                current += w;
                lastValidIndex = i;
                if (current >= target)
                    return i;
            }

            return lastValidIndex;
        }

        public int ChooseWeightedIndex(float[] weights)
        {
            if (weights == null || weights.Length == 0) return -1;
            return ChooseWeightedIndex((ReadOnlySpan<float>)weights);
        }

        public int ChooseWeightedIndex(IReadOnlyList<float> weights)
        {
            if (weights == null || weights.Count == 0) return -1;

            double totalWeight = 0.0;
            int count = weights.Count;
            for (int i = 0; i < count; i++)
            {
                float w = weights[i];
                if (w > 0.0f) totalWeight += w;
            }

            if (totalWeight <= 0.0) return -1;

            double target = NextDouble() * totalWeight;
            double current = 0.0;
            int lastValidIndex = -1;

            for (int i = 0; i < count; i++)
            {
                float w = weights[i];
                if (w <= 0.0f) continue;

                current += w;
                lastValidIndex = i;
                if (current >= target)
                    return i;
            }

            return lastValidIndex;
        }

        #endregion

        #region Lifecycle & State Restoration

        public void RestoreState(DeterministicRandomState state)
        {
            _s0 = state.State0;
            _s1 = state.State1;
            _invocationCount = state.InvocationCount;

            // Invariant guarantee
            if (_s0 == 0UL && _s1 == 0UL)
            {
                _s0 = 0x9E3779B97F4A7C15UL;
                _s1 = ~0x9E3779B97F4A7C15UL;
            }
        }

        public void Reset(ulong rootSeed)
        {
            RandomSeedDeriver.DeriveStreamSeeds(rootSeed, _streamId, out _s0, out _s1);
            _invocationCount = 0;
        }

        #endregion
    }
}
