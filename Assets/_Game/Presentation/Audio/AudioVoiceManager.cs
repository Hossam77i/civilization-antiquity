using System;
using UnityEngine;

namespace Game.Presentation.Audio
{
    public struct ActiveVoiceInfo
    {
        public uint VoiceId;
        public AudioSource Emitter;
        public AudioPriority Priority;
        public float PerceptualImportance;
        public AudioCategory Category;
        public float ElapsedSeconds;
        public float DurationSeconds;
        public bool IsLooping;
        public bool IsActive;
    }

    /// <summary>
    /// Enforces strict voice budgets and priority-based voice stealing across quality tiers.
    /// Guarantees zero managed heap allocations during steady-state voice management.
    /// </summary>
    public sealed class AudioVoiceManager
    {
        public const int AbsoluteMaxVoices = 128;

        private AudioQualityTier _qualityTier = AudioQualityTier.Medium;
        public AudioQualityTier QualityTier
        {
            get => _qualityTier;
            set
            {
                _qualityTier = value;
                UpdateMaxVoices();
            }
        }

        public int MaxVoices { get; private set; } = 32;

        private readonly ActiveVoiceInfo[] _voices = new ActiveVoiceInfo[AbsoluteMaxVoices];
        private int _activeVoiceCount = 0;
        public int ActiveVoiceCount => _activeVoiceCount;

        private uint _nextVoiceId = 1;
        public long TotalVoiceSteals { get; private set; } = 0;
        public long TotalDroppedVoices { get; private set; } = 0;
        public long TotalAllocatedVoices { get; private set; } = 0;

        public AudioVoiceManager(AudioQualityTier tier = AudioQualityTier.Medium)
        {
            QualityTier = tier;
        }

        public void Reset()
        {
            for (int i = 0; i < AbsoluteMaxVoices; i++)
            {
                if (_voices[i].IsActive && _voices[i].Emitter != null)
                {
                    _voices[i].Emitter.Stop();
                }
                _voices[i] = default;
            }
            _activeVoiceCount = 0;
            TotalVoiceSteals = 0;
            TotalDroppedVoices = 0;
            TotalAllocatedVoices = 0;
        }

        private void UpdateMaxVoices()
        {
            MaxVoices = _qualityTier switch
            {
                AudioQualityTier.Low => 16,
                AudioQualityTier.Medium => 32,
                AudioQualityTier.High => 64,
                AudioQualityTier.Diagnostic => 128,
                _ => 32
            };

            // If reducing tier, cull excess lowest-importance voices
            while (_activeVoiceCount > MaxVoices)
            {
                int lowestIdx = FindLowestImportanceVoiceIndex();
                if (lowestIdx >= 0)
                {
                    EvictVoice(lowestIdx);
                }
                else break;
            }
        }

        /// <summary>
        /// Attempts to allocate or steal a voice slot for an audio request.
        /// Returns voice slot index, or -1 if dropped.
        /// </summary>
        public int RequestVoice(
            AudioSource emitter,
            AudioPriority priority,
            AudioCategory category,
            float importance,
            float durationSeconds,
            bool isLooping)
        {
            TotalAllocatedVoices++;

            // 1. If under max voice limit, find first free slot
            if (_activeVoiceCount < MaxVoices)
            {
                for (int i = 0; i < MaxVoices; i++)
                {
                    if (!_voices[i].IsActive)
                    {
                        AssignVoice(i, emitter, priority, category, importance, durationSeconds, isLooping);
                        _activeVoiceCount++;
                        return i;
                    }
                }
            }

            // 2. Max voices reached: attempt priority-based voice stealing
            int stealCandidateIdx = FindLowestImportanceVoiceIndex();
            if (stealCandidateIdx >= 0)
            {
                // Can steal only if new importance > candidate importance
                if (importance > _voices[stealCandidateIdx].PerceptualImportance)
                {
                    TotalVoiceSteals++;
                    EvictVoice(stealCandidateIdx);
                    AssignVoice(stealCandidateIdx, emitter, priority, category, importance, durationSeconds, isLooping);
                    _activeVoiceCount++;
                    return stealCandidateIdx;
                }
            }

            // 3. Reject / drop sound
            TotalDroppedVoices++;
            return -1;
        }

        public void ReleaseVoice(int slotIndex)
        {
            if (slotIndex >= 0 && slotIndex < AbsoluteMaxVoices && _voices[slotIndex].IsActive)
            {
                EvictVoice(slotIndex);
            }
        }

        public void ReleaseVoiceByEmitter(AudioSource emitter)
        {
            if (emitter == null) return;
            for (int i = 0; i < AbsoluteMaxVoices; i++)
            {
                if (_voices[i].IsActive && _voices[i].Emitter == emitter)
                {
                    EvictVoice(i);
                    return;
                }
            }
        }

        /// <summary>
        /// Updates active voices, releases completed ones. Strictly 0 allocations.
        /// </summary>
        public void Update(float deltaTime)
        {
            for (int i = 0; i < MaxVoices; i++)
            {
                if (!_voices[i].IsActive) continue;

                var emitter = _voices[i].Emitter;
                if (emitter == null || (!emitter.isPlaying && !_voices[i].IsLooping))
                {
                    EvictVoice(i);
                    continue;
                }

                _voices[i].ElapsedSeconds += deltaTime;
                if (!_voices[i].IsLooping && _voices[i].DurationSeconds > 0f &&
                    _voices[i].ElapsedSeconds >= _voices[i].DurationSeconds)
                {
                    EvictVoice(i);
                }
            }
        }

        private void AssignVoice(
            int slot,
            AudioSource emitter,
            AudioPriority priority,
            AudioCategory category,
            float importance,
            float durationSeconds,
            bool isLooping)
        {
            _voices[slot].VoiceId = _nextVoiceId++;
            _voices[slot].Emitter = emitter;
            _voices[slot].Priority = priority;
            _voices[slot].Category = category;
            _voices[slot].PerceptualImportance = importance;
            _voices[slot].ElapsedSeconds = 0f;
            _voices[slot].DurationSeconds = durationSeconds;
            _voices[slot].IsLooping = isLooping;
            _voices[slot].IsActive = true;
        }

        private void EvictVoice(int slot)
        {
            if (_voices[slot].Emitter != null)
            {
                _voices[slot].Emitter.Stop();
            }
            _voices[slot].IsActive = false;
            _voices[slot].Emitter = null;
            _activeVoiceCount = Math.Max(0, _activeVoiceCount - 1);
        }

        private int FindLowestImportanceVoiceIndex()
        {
            int lowestIdx = -1;
            float lowestScore = float.MaxValue;

            for (int i = 0; i < MaxVoices; i++)
            {
                if (!_voices[i].IsActive) continue;

                // Don't steal critical priority voices if any non-critical exists
                if (_voices[i].Priority == AudioPriority.Critical) continue;

                if (_voices[i].PerceptualImportance < lowestScore)
                {
                    lowestScore = _voices[i].PerceptualImportance;
                    lowestIdx = i;
                }
            }

            return lowestIdx;
        }
    }
}
