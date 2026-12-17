using System;
using UnityEngine;

namespace Game.Presentation.Audio
{
    /// <summary>
    /// Computes spatial distance attenuation, listener panning, perceptual importance, and culling.
    /// Strictly zero managed heap allocations during spatial evaluation.
    /// </summary>
    public static class AudioSpatializer
    {
        public const float HearingThreshold = 0.01f;

        /// <summary>
        /// Classifies distance into 5 perceptual ranges.
        /// </summary>
        public static AudioDistanceClass ClassifyDistance(float distanceMeters)
        {
            if (distanceMeters < 20f) return AudioDistanceClass.Immediate;
            if (distanceMeters < 60f) return AudioDistanceClass.Near;
            if (distanceMeters < 150f) return AudioDistanceClass.Local;
            if (distanceMeters < 400f) return AudioDistanceClass.Regional;
            return AudioDistanceClass.Ambient;
        }

        /// <summary>
        /// Calculates logarithmic/linear distance attenuation factor (0.0 to 1.0).
        /// </summary>
        public static float CalculateAttenuation(float distanceMeters, float minDistance, float maxDistance, AudioRolloffMode mode = AudioRolloffMode.Logarithmic)
        {
            if (distanceMeters <= minDistance) return 1.0f;
            if (distanceMeters >= maxDistance) return 0.0f;

            float range = maxDistance - minDistance;
            if (range <= 0.001f) return 0.0f;

            if (mode == AudioRolloffMode.Linear)
            {
                return 1.0f - ((distanceMeters - minDistance) / range);
            }

            // Logarithmic roll-off approximation
            float relative = distanceMeters / Math.Max(1.0f, minDistance);
            float atten = 1.0f / relative;
            return Math.Clamp(atten, 0.0f, 1.0f);
        }

        /// <summary>
        /// Computes perceptual importance score for voice management and voice stealing.
        /// Higher score means higher hearing priority.
        /// </summary>
        public static float CalculatePerceptualImportance(
            AudioPriority priority,
            float distanceMeters,
            float maxDistance,
            float baseVolume,
            bool isPlayerCapitalOrFocal = false)
        {
            // Base priority score: Critical=1000, High=500, Normal=200, Low=50, Ambient=10, Trivial=1
            float baseScore = 256f - (float)priority;

            float distanceFactor = 1.0f;
            if (maxDistance > 0.001f)
            {
                distanceFactor = Math.Max(0.0f, 1.0f - (distanceMeters / maxDistance));
            }

            float importance = baseScore * (0.3f + 0.7f * distanceFactor) * baseVolume;
            if (isPlayerCapitalOrFocal)
            {
                importance *= 1.5f;
            }

            return importance;
        }

        /// <summary>
        /// Determines if an emitter is within audible range of the listener.
        /// </summary>
        public static bool IsAudible(Vector3 emitterPos, Vector3 listenerPos, float maxDistance, out float distance)
        {
            float dx = emitterPos.x - listenerPos.x;
            float dy = emitterPos.y - listenerPos.y;
            float dz = emitterPos.z - listenerPos.z;
            float distSqr = dx * dx + dy * dy + dz * dz;

            if (distSqr > maxDistance * maxDistance)
            {
                distance = (float)Math.Sqrt(distSqr);
                return false;
            }

            distance = (float)Math.Sqrt(distSqr);
            return true;
        }
    }
}
