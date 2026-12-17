using System;
using Game.Presentation.Views;
using Game.Presentation.Visualization;
using Game.Simulation.World;

namespace Game.Presentation.World.Environment
{
    /// <summary>
    /// Pure C# presentation system translating simulation seasons, hydrology, and time
    /// into atmospheric lighting, diurnal illumination, and vegetation density masks.
    /// </summary>
    public sealed class EnvironmentVisualSystem
    {
        private static readonly AtmospherePreset PresetAkhet = AtmospherePreset.CreateForSeason(PresentationSeason.AkhetInundation);
        private static readonly AtmospherePreset PresetPeret = AtmospherePreset.CreateForSeason(PresentationSeason.PeretEmergenceSowing);
        private static readonly AtmospherePreset PresetShemu = AtmospherePreset.CreateForSeason(PresentationSeason.ShemuHarvestDry);

        private readonly AtmosphereState _state = new();
        private readonly VegetationZoneDescriptor _vegetation = new();
        private float _timeOfDayHours = 10.0f; // 10:00 AM default

        public AtmosphereState Atmosphere => _state;
        public VegetationZoneDescriptor Vegetation => _vegetation;
        public float TimeOfDayHours => _timeOfDayHours;

        public void SetTimeOfDay(float hours)
        {
            _timeOfDayHours = (hours % 24f + 24f) % 24f;
            UpdateDiurnalIllumination();
        }

        public void UpdateContinuous(float deltaTime)
        {
            // Advance diurnal cycle (10 real minutes = 24 game hours)
            _timeOfDayHours = (_timeOfDayHours + (deltaTime * 0.04f)) % 24f;
            UpdateDiurnalIllumination();
        }

        private void UpdateDiurnalIllumination()
        {
            if (_timeOfDayHours >= 5f && _timeOfDayHours < 8f) _state.DiurnalPhase = DayNightCyclePhase.Dawn;
            else if (_timeOfDayHours >= 8f && _timeOfDayHours < 17f) _state.DiurnalPhase = DayNightCyclePhase.HighNoon;
            else if (_timeOfDayHours >= 17f && _timeOfDayHours < 19.5f) _state.DiurnalPhase = DayNightCyclePhase.GoldenHourSunset;
            else _state.DiurnalPhase = DayNightCyclePhase.StarryDesertNight;

            var preset = _state.Season switch
            {
                PresentationSeason.AkhetInundation => PresetAkhet,
                PresentationSeason.PeretEmergenceSowing => PresetPeret,
                _ => PresetShemu
            };

            _state.SunIntensity = preset.SunIntensity * (_state.DiurnalPhase == DayNightCyclePhase.StarryDesertNight ? 0.05f : 1.0f);
            _state.AmbientLight = _state.DiurnalPhase == DayNightCyclePhase.StarryDesertNight ? 0.50f : 0.85f;
            _state.FogDensity = preset.FogDensity;
            _state.HeatHazeDistortion = _state.Season == PresentationSeason.ShemuHarvestDry ? 0.7f : 0.1f;
            _state.SunlightColor = (1f, 0.95f, 0.85f);
        }

        public void UpdateFromSimulation(SimulationWorld world, float deltaTime)
        {
            if (world == null) return;

            var date = world.Clock.CurrentDate;
            _state.Season = ReadModelFactory.GetSeasonForMonth(date.Month);
            _state.InundationPhase = ReadModelFactory.GetInundationPhase(date.Month);

            UpdateContinuous(deltaTime);

            // Weather emergence
            if (_state.Season == PresentationSeason.ShemuHarvestDry && _state.DiurnalPhase == DayNightCyclePhase.HighNoon)
                _state.Weather = WeatherPhenomenonType.IntenseHeatHaze;
            else if (_state.Season == PresentationSeason.AkhetInundation && _state.DiurnalPhase == DayNightCyclePhase.Dawn)
                _state.Weather = WeatherPhenomenonType.NileValleyMorningMist;
            else
                _state.Weather = WeatherPhenomenonType.ClearDesertSun;

            // Vegetation density
            _vegetation.DatePalmGroveDensity = 0.75f;
            _vegetation.PapyrusReedFringeMeters = _state.InundationPhase == PresentationInundationPhase.PeakInundation ? 40f : 15f;
            _vegetation.AcaciaDesertScrubDensity = 0.20f;

            // Generate or update vegetation clusters once if empty
            if (_vegetation.Clusters.Count == 0 && world.Settlements != null)
            {
                uint cid = 1;
                // Palm groves flanking settlement outskirts and river margins
                foreach (var s in world.Settlements)
                {
                    var pos = Map.MapCoordinateConverter.GetHistoricalSettlementPosition(s.SettlementId);
                    _vegetation.Clusters.Add(new VegetationClusterDescriptor
                    {
                        ClusterId = cid++,
                        Type = VegetationType.DatePalmGrove,
                        Position = (pos.X + 44f, pos.Y - 18f),
                        Radius = 28f,
                        DensityCount = 5
                    });
                    _vegetation.Clusters.Add(new VegetationClusterDescriptor
                    {
                        ClusterId = cid++,
                        Type = VegetationType.DatePalmGrove,
                        Position = (pos.X - 65f, pos.Y + 28f),
                        Radius = 25f,
                        DensityCount = 4
                    });
                }

                // Papyrus reed fringes strictly along river banks (never inside town plazas)
                foreach (var s in world.Settlements)
                {
                    var pos = Map.MapCoordinateConverter.GetHistoricalSettlementPosition(s.SettlementId);
                    _vegetation.Clusters.Add(new VegetationClusterDescriptor
                    {
                        ClusterId = cid++,
                        Type = VegetationType.PapyrusReedFringe,
                        Position = (pos.X - 62f, pos.Y + 12f),
                        Radius = 18f,
                        DensityCount = 6
                    });

                    // Acacia scrub on dry margins
                    _vegetation.Clusters.Add(new VegetationClusterDescriptor
                    {
                        ClusterId = cid++,
                        Type = VegetationType.AcaciaDesertScrub,
                        Position = (pos.X - 55f, pos.Y + 40f),
                        Radius = 30f,
                        DensityCount = 3
                    });
                }
            }
        }
    }
}
