using System;

namespace Game.Presentation.Audio
{
    /// <summary>
    /// Hierarchical volume matrix and bus controller for game audio categories.
    /// Manages master, music, ambient, sfx, and UI balances with zero steady-state allocations.
    /// </summary>
    public sealed class AudioMixerController
    {
        public const int BusCount = 14;

        private readonly float[] _busVolumes = new float[BusCount];
        private readonly bool[] _busMuted = new bool[BusCount];

        public float MasterVolume
        {
            get => _busVolumes[(int)AudioCategory.Master];
            set => _busVolumes[(int)AudioCategory.Master] = Math.Clamp(value, 0f, 1f);
        }

        public bool IsMasterMuted
        {
            get => _busMuted[(int)AudioCategory.Master];
            set => _busMuted[(int)AudioCategory.Master] = value;
        }

        public AudioMixerController()
        {
            ResetToDefaults();
        }

        public void ResetToDefaults()
        {
            for (int i = 0; i < BusCount; i++)
            {
                _busVolumes[i] = 1.0f;
                _busMuted[i] = false;
            }
            _busVolumes[(int)AudioCategory.Master] = 1.0f;
            _busVolumes[(int)AudioCategory.Music] = 0.75f;
            _busVolumes[(int)AudioCategory.Environment] = 0.8f;
            _busVolumes[(int)AudioCategory.Water] = 0.85f;
            _busVolumes[(int)AudioCategory.UI] = 0.9f;
        }

        public void SetVolume(AudioCategory category, float volume)
        {
            int idx = (int)category;
            if (idx >= 0 && idx < BusCount)
            {
                _busVolumes[idx] = Math.Clamp(volume, 0f, 1f);
            }
        }

        public float GetVolume(AudioCategory category)
        {
            int idx = (int)category;
            return idx >= 0 && idx < BusCount ? _busVolumes[idx] : 1f;
        }

        public void SetMute(AudioCategory category, bool mute)
        {
            int idx = (int)category;
            if (idx >= 0 && idx < BusCount)
            {
                _busMuted[idx] = mute;
            }
        }

        public bool IsMuted(AudioCategory category)
        {
            int idx = (int)category;
            return idx >= 0 && idx < BusCount && (_busMuted[idx] || _busMuted[(int)AudioCategory.Master]);
        }

        public float GetEffectiveVolume(AudioCategory category)
        {
            if (IsMasterMuted) return 0f;
            int idx = (int)category;
            if (idx < 0 || idx >= BusCount) return MasterVolume;
            if (_busMuted[idx]) return 0f;

            return MasterVolume * _busVolumes[idx];
        }
    }
}
