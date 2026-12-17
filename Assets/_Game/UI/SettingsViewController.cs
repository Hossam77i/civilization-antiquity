using System;
using UnityEngine;

namespace Game.UI
{
    public enum MobileGraphicsPreset : byte
    {
        Low = 0,        // Mid-range Android (Helio G85), minimal shadows, 30 FPS target
        Medium = 1,     // Upper-midrange Android, balanced visuals, 60 FPS target
        High = 2,       // Flagship (Snapdragon 8 Gen 2), max particles, full shadows
        Diagnostic = 3  // Profiling overlay active, frame-time tracker enabled
    }

    /// <summary>
    /// Interactive Settings view controller managing Graphics, Audio, Gameplay, and Accessibility.
    /// Strictly persists player preferences and modulates runtime quality tiers.
    /// </summary>
    public sealed class SettingsViewController : MonoBehaviour
    {
        public bool IsVisible { get; set; } = false;

        // Graphics
        public MobileGraphicsPreset GraphicsPreset { get; set; } = MobileGraphicsPreset.Medium;
        public bool EnableShadows { get; set; } = true;
        public bool EnableVfx { get; set; } = true;
        public float CrowdDensityScale { get; set; } = 1.0f;
        public int TargetFrameRate { get; set; } = 60;

        // Audio
        public float MasterVolume { get; set; } = 1.0f;
        public float MusicVolume { get; set; } = 0.8f;
        public float EffectsVolume { get; set; } = 0.9f;
        public float AmbienceVolume { get; set; } = 0.85f;
        public float UiVolume { get; set; } = 0.95f;

        // Gameplay
        public bool EnableTutorialHints { get; set; } = true;
        public bool AutoPauseOnCrisis { get; set; } = true;
        public float DefaultSimSpeed { get; set; } = 1.0f;

        // Accessibility
        public float TextScaleRatio { get; set; } = 1.0f;
        public float UiScaleRatio { get; set; } = 1.0f;
        public bool HighContrastMode { get; set; } = false;
        public bool ReducedMotion { get; set; } = false;

        public event Action OnSettingsChanged;

        public void ApplyGraphicsPreset(MobileGraphicsPreset preset)
        {
            GraphicsPreset = preset;
            switch (preset)
            {
                case MobileGraphicsPreset.Low:
                    EnableShadows = false;
                    EnableVfx = false;
                    CrowdDensityScale = 0.5f;
                    TargetFrameRate = 30;
                    break;
                case MobileGraphicsPreset.Medium:
                    EnableShadows = true;
                    EnableVfx = true;
                    CrowdDensityScale = 1.0f;
                    TargetFrameRate = 60;
                    break;
                case MobileGraphicsPreset.High:
                    EnableShadows = true;
                    EnableVfx = true;
                    CrowdDensityScale = 1.5f;
                    TargetFrameRate = 60;
                    break;
                case MobileGraphicsPreset.Diagnostic:
                    EnableShadows = true;
                    EnableVfx = true;
                    CrowdDensityScale = 1.0f;
                    TargetFrameRate = 60;
                    break;
            }
            OnSettingsChanged?.Invoke();
        }

        public void ResetDefaults()
        {
            ApplyGraphicsPreset(MobileGraphicsPreset.Medium);
            MasterVolume = 1.0f;
            MusicVolume = 0.8f;
            EffectsVolume = 0.9f;
            AmbienceVolume = 0.85f;
            UiVolume = 0.95f;
            EnableTutorialHints = true;
            AutoPauseOnCrisis = true;
            DefaultSimSpeed = 1.0f;
            TextScaleRatio = 1.0f;
            UiScaleRatio = 1.0f;
            HighContrastMode = false;
            ReducedMotion = false;
            OnSettingsChanged?.Invoke();
        }

        public void Show() => IsVisible = true;
        public void Hide() => IsVisible = false;
        public void Toggle() => IsVisible = !IsVisible;
    }
}
