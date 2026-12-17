using System;
using Game.Presentation.Views;

namespace Game.Presentation.Visualization
{
    /// <summary>
    /// Color and environmental parameters for Nile basin atmosphere.
    /// Derived dynamically from the Egyptian seasonal cycle (Akhet, Peret, Shemu).
    /// </summary>
    public sealed class AtmospherePreset
    {
        public PresentationSeason Season { get; init; }
        public string SeasonTitle { get; init; }
        public string SunColorHex { get; init; }
        public string AmbientSkyColorHex { get; init; }
        public string RiverColorHex { get; init; }
        public float SunIntensity { get; init; }
        public float FogDensity { get; init; }
        public string TerrainTintHex { get; init; }

        public static AtmospherePreset CreateForSeason(PresentationSeason season)
        {
            return season switch
            {
                PresentationSeason.AkhetInundation => new AtmospherePreset
                {
                    Season = season,
                    SeasonTitle = "Akhet — The Inundation (Flood Season)",
                    SunColorHex = "#FFF2CC",
                    AmbientSkyColorHex = "#A4C2F4",
                    RiverColorHex = "#3D5A80", // Deep swollen silt-laden water
                    SunIntensity = 1.1f,
                    FogDensity = 0.025f,
                    TerrainTintHex = "#5E503F"  // Rich dark alluvial mud
                },
                PresentationSeason.PeretEmergenceSowing => new AtmospherePreset
                {
                    Season = season,
                    SeasonTitle = "Peret — The Emergence (Sowing & Growth)",
                    SunColorHex = "#FFF9E6",
                    AmbientSkyColorHex = "#B6D7A8",
                    RiverColorHex = "#52B788", // Verdant green agricultural reflection
                    SunIntensity = 1.0f,
                    FogDensity = 0.010f,
                    TerrainTintHex = "#386641"  // Lush green cultivated fields
                },
                _ => new AtmospherePreset // ShemuHarvestDry
                {
                    Season = PresentationSeason.ShemuHarvestDry,
                    SeasonTitle = "Shemu — The Low Water (Harvest & Arid Heat)",
                    SunColorHex = "#FFE599",
                    AmbientSkyColorHex = "#F9CB9C",
                    RiverColorHex = "#8E9AAF", // Narrow low riverbed
                    SunIntensity = 1.3f,
                    FogDensity = 0.005f,
                    TerrainTintHex = "#DDB892"  // Golden parched loam and sand
                }
            };
        }
    }
}
