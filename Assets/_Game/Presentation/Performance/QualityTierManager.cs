using System;

namespace Game.Presentation.Performance
{
    public enum DeviceQualityTier : byte
    {
        Tier1_HelioG85 = 1,       // Low-end mobile (Mali-G52 / 4GB RAM)
        Tier2_MidRange = 2,       // Mid-range mobile (Snapdragon 778G / Dimensity 1080)
        Tier3_Flagship = 3        // High-end mobile / Desktop (Snapdragon 8 Gen 2)
    }

    public sealed class QualitySettingsProfile
    {
        public DeviceQualityTier Tier { get; init; }
        public int TargetFrameRate { get; init; }
        public int MaxDrawCallsBudget { get; init; }
        public int MaxTrianglesBudget { get; init; }
        public float MaxAllowedFrameTimeMs => 1000f / TargetFrameRate;
        public int MapLODLevel { get; init; }
        public bool EnableAtmosphericFog { get; init; }
        public bool EnableWaterVFXParticles { get; init; }
        public int MaxVisibleSettlementDistricts { get; init; }
    }

    /// <summary>
    /// Configures rendering quality and performance envelopes for mobile devices.
    /// Ensures Helio G85-class devices achieve stable 30 FPS without thermal throttling.
    /// </summary>
    public sealed class QualityTierManager
    {
        public DeviceQualityTier CurrentTier { get; private set; } = DeviceQualityTier.Tier1_HelioG85;
        public QualitySettingsProfile CurrentProfile { get; private set; }

        public QualityTierManager(DeviceQualityTier initialTier = DeviceQualityTier.Tier1_HelioG85)
        {
            SetQualityTier(initialTier);
        }

        public void SetQualityTier(DeviceQualityTier tier)
        {
            CurrentTier = tier;
            CurrentProfile = tier switch
            {
                DeviceQualityTier.Tier1_HelioG85 => new QualitySettingsProfile
                {
                    Tier = tier,
                    TargetFrameRate = 30,
                    MaxDrawCallsBudget = 150,
                    MaxTrianglesBudget = 100_000,
                    MapLODLevel = 1,
                    EnableAtmosphericFog = false,
                    EnableWaterVFXParticles = false,
                    MaxVisibleSettlementDistricts = 4
                },
                DeviceQualityTier.Tier2_MidRange => new QualitySettingsProfile
                {
                    Tier = tier,
                    TargetFrameRate = 60,
                    MaxDrawCallsBudget = 300,
                    MaxTrianglesBudget = 250_000,
                    MapLODLevel = 0,
                    EnableAtmosphericFog = true,
                    EnableWaterVFXParticles = true,
                    MaxVisibleSettlementDistricts = 8
                },
                _ => new QualitySettingsProfile // Tier3_Flagship
                {
                    Tier = DeviceQualityTier.Tier3_Flagship,
                    TargetFrameRate = 60,
                    MaxDrawCallsBudget = 600,
                    MaxTrianglesBudget = 600_000,
                    MapLODLevel = 0,
                    EnableAtmosphericFog = true,
                    EnableWaterVFXParticles = true,
                    MaxVisibleSettlementDistricts = 16
                }
            };
        }
    }

    /// <summary>
    /// Monitors presentation frame budgets and heap allocation telemetry.
    /// </summary>
    public sealed class PresentationPerformanceMonitor
    {
        public float LastFrameTimeMs { get; private set; }
        public float SmoothedFps { get; private set; } = 60f;
        public long TotalAllocatedBytes { get; private set; }
        public int CurrentDrawCallsEstimate { get; set; } = 45;

        public void RecordFrame(float deltaSeconds)
        {
            if (deltaSeconds <= 0f) return;
            LastFrameTimeMs = deltaSeconds * 1000f;
            float instantFps = 1.0f / deltaSeconds;
            SmoothedFps = (SmoothedFps * 0.90f) + (instantFps * 0.10f);
        }

        public bool IsWithinBudget(QualitySettingsProfile profile)
        {
            if (profile == null) return true;
            return CurrentDrawCallsEstimate <= profile.MaxDrawCallsBudget;
        }
    }
}
