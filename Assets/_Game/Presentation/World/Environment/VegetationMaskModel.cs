using System;
using System.Collections.Generic;
using Game.Presentation.Views;

namespace Game.Presentation.World.Environment
{
    public enum VegetationType : byte
    {
        DatePalmGrove,
        PapyrusReedFringe,
        AcaciaDesertScrub
    }

    public sealed class VegetationClusterDescriptor
    {
        public uint ClusterId { get; init; }
        public VegetationType Type { get; init; }
        public (float X, float Y) Position { get; init; }
        public float Radius { get; init; }
        public int DensityCount { get; set; }
    }

    public sealed class VegetationZoneDescriptor
    {
        public float DatePalmGroveDensity { get; set; } // 0.0 to 1.0 (settlement & oasis outskirts)
        public float PapyrusReedFringeMeters { get; set; } // River margin width
        public float AcaciaDesertScrubDensity { get; set; } // Wadis and desert margins
        public List<VegetationClusterDescriptor> Clusters { get; } = new();
    }

    public sealed class AtmosphereState
    {
        public PresentationSeason Season { get; set; }
        public PresentationInundationPhase InundationPhase { get; set; }
        public WeatherPhenomenonType Weather { get; set; }
        public DayNightCyclePhase DiurnalPhase { get; set; }
        public float SunIntensity { get; set; }
        public float AmbientLight { get; set; }
        public float FogDensity { get; set; }
        public float HeatHazeDistortion { get; set; }
        public float WindSpeedKmh { get; set; } = 15f;
        public float WindHeadingDegrees { get; set; } = 45f;
        public (float R, float G, float B) SunlightColor { get; set; }
    }
}
