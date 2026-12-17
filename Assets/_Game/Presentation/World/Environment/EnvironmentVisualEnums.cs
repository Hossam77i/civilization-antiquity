using System;

namespace Game.Presentation.World.Environment
{
    public enum WeatherPhenomenonType : byte
    {
        ClearDesertSun = 0,
        HamsinDustStorm = 1,
        NileValleyMorningMist = 2,
        IntenseHeatHaze = 3,
        RareTorrentialWadiRain = 4
    }

    public enum DayNightCyclePhase : byte
    {
        Dawn = 0,
        HighNoon = 1,
        GoldenHourSunset = 2,
        StarryDesertNight = 3
    }
}
