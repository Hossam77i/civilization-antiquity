using System;

namespace Game.Presentation.Audio
{
    /// <summary>
    /// Deterministic micro-variation selector for pitch, volume, and clip indices.
    /// Prevents acoustic machine-gunning while preserving 100% deterministic replay.
    /// Strictly zero managed heap allocations.
    /// </summary>
    public static class AudioVariationSelector
    {
        /// <summary>
        /// Fast integer hash (Murmur3 32-bit finalizer).
        /// </summary>
        public static uint Hash(uint seed, uint salt)
        {
            uint h = seed ^ (salt * 0x85ebca6b);
            h ^= h >> 13;
            h *= 0xc2b2ae35;
            h ^= h >> 16;
            return h;
        }

        /// <summary>
        /// Calculates deterministic pitch within basePitch +/- pitchRange.
        /// </summary>
        public static float CalculatePitch(uint eventId, uint sequence, float basePitch = 1.0f, float range = 0.05f)
        {
            uint h = Hash(eventId, sequence ^ 0x9e3779b9);
            float normalized = (float)(h & 0xFFFF) / 65535.0f; // 0.0 to 1.0
            float offset = (normalized * 2.0f - 1.0f) * range;  // -range to +range
            return Math.Clamp(basePitch + offset, 0.5f, 2.0f);
        }

        /// <summary>
        /// Calculates deterministic volume within baseVolume +/- volumeRange.
        /// </summary>
        public static float CalculateVolume(uint eventId, uint sequence, float baseVolume = 1.0f, float range = 0.04f)
        {
            uint h = Hash(eventId, (sequence * 31) ^ 0x85ebca6b);
            float normalized = (float)(h & 0xFFFF) / 65535.0f;
            float offset = (normalized * 2.0f - 1.0f) * range;
            return Math.Clamp(baseVolume + offset, 0.0f, 1.0f);
        }

        /// <summary>
        /// Deterministically chooses a variation index among clipCount variants.
        /// </summary>
        public static int SelectClipIndex(uint eventId, uint sequence, int clipCount)
        {
            if (clipCount <= 1) return 0;
            uint h = Hash(eventId, sequence * 0xc2b2ae35);
            return (int)(h % (uint)clipCount);
        }
    }
}
