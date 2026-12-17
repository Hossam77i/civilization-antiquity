namespace Game.Core.Random
{
    /// <summary>
    /// Deterministic seed derivation utility using the SplitMix64 generator.
    /// Derives independent, mathematically uncorrelated 128-bit initial states
    /// for each simulation domain stream from a single 64-bit master world seed.
    /// </summary>
    public static class RandomSeedDeriver
    {
        // Golden ratio constant for 64-bit Weyl sequences
        private const ulong GoldenRatio64 = 0x9E3779B97F4A7C15UL;

        /// <summary>
        /// Pure 64-bit SplitMix64 pseudorandom generator step.
        /// Guaranteed to produce high-avalanche, uniform 64-bit integer distributions.
        /// </summary>
        public static ulong SplitMix64(ref ulong state)
        {
            ulong z = (state += GoldenRatio64);
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        /// <summary>
        /// Derives a pair of independent 64-bit state words (s0, s1) for a specific stream ID
        /// from the root world seed. Guaranteed to satisfy the non-zero Xoroshiro invariant (s0 | s1) != 0.
        /// </summary>
        public static void DeriveStreamSeeds(ulong rootSeed, RandomStreamId streamId, out ulong s0, out ulong s1)
        {
            // Incorporate stream index into the initial Weyl state
            ulong streamModifier = GoldenRatio64 * (ulong)((byte)streamId + 1);
            ulong state = rootSeed ^ streamModifier;

            // Warm-up step
            SplitMix64(ref state);

            s0 = SplitMix64(ref state);
            s1 = SplitMix64(ref state);

            // Invariant: Xoroshiro128+ state cannot be all zeroes
            if (s0 == 0UL && s1 == 0UL)
            {
                s0 = GoldenRatio64;
                s1 = ~GoldenRatio64;
            }
        }
    }
}
