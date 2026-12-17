using System;

namespace Game.Simulation.Hazards
{
    /// <summary>
    /// Geographic, tectonic, and environmental vulnerability profile for a territory.
    /// Ensures natural hazards are strictly constrained to physically plausible regions.
    /// </summary>
    public sealed class TerritoryHazardProfile
    {
        public ushort TerritoryId { get; init; }
        public float FloodVulnerability { get; set; }           // Nile floodplain basins
        public float FlashFloodVulnerability { get; set; }      // Mountain wadis
        public float SeismicVulnerability { get; set; }         // Dead Sea Rift / Sinai plate margins
        public float DroughtVulnerability { get; set; }         // Rain-fed Levant / desert margins
        public float StormVulnerability { get; set; }           // Coastal Delta / Phoenicia
        public float PreparednessMitigation { get; set; }       // 0.0 to 0.80 (defensive levees, cisterns, engineering)

        public TerritoryHazardProfile(
            ushort territoryId,
            float floodVulnerability = 0f,
            float flashFloodVulnerability = 0f,
            float seismicVulnerability = 0f,
            float droughtVulnerability = 0f,
            float stormVulnerability = 0f,
            float preparednessMitigation = 0f)
        {
            TerritoryId = territoryId;
            FloodVulnerability = floodVulnerability;
            FlashFloodVulnerability = flashFloodVulnerability;
            SeismicVulnerability = seismicVulnerability;
            DroughtVulnerability = droughtVulnerability;
            StormVulnerability = stormVulnerability;
            PreparednessMitigation = preparednessMitigation;
        }

        public float GetVulnerability(HazardType type)
        {
            float raw = type switch
            {
                HazardType.RiverineFlood => FloodVulnerability,
                HazardType.FlashFloodTorrents => FlashFloodVulnerability,
                HazardType.SeismicEarthquake => SeismicVulnerability,
                HazardType.ExtremeDrought => DroughtVulnerability,
                HazardType.SevereDustSandstorm => StormVulnerability,
                HazardType.ExtremeHeatwave => DroughtVulnerability * 0.8f,
                HazardType.WildfireInferno => DroughtVulnerability * 0.6f,
                HazardType.LandslideRockfall => SeismicVulnerability * 0.7f,
                _ => 0f
            };

            // Preparedness mitigates effective vulnerability
            return Math.Max(0.01f, raw * (1.0f - Math.Clamp(PreparednessMitigation, 0f, 0.80f)));
        }
    }
}
