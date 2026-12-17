namespace Game.Simulation.Hazards
{
    /// <summary>
    /// Environmental and geophysical natural hazard classifications.
    /// Geographically and seasonally constrained to physically plausible regions.
    /// </summary>
    public enum HazardType : byte
    {
        RiverineFlood = 0,
        FlashFloodTorrents = 1,
        SeismicEarthquake = 2,
        ExtremeDrought = 3,
        SevereDustSandstorm = 4,
        ExtremeHeatwave = 5,
        WildfireInferno = 6,
        LandslideRockfall = 7
    }

    /// <summary>
    /// Discrete physical magnitude tiers for natural disasters.
    /// </summary>
    public enum HazardMagnitudeTier : byte
    {
        MinorIncident = 1,           // Localized disturbance, negligible casualties
        SignificantDisaster = 2,     // Noticeable structural and harvest damage, moderate casualties
        SevereCatastrophe = 3,       // Severe regional destruction, widespread casualties and displacement
        CivilizationThreatening = 4   // Historic catastrophic disruption reshaping demography and politics
    }

    /// <summary>
    /// Sequential operational phases of disaster management and civic recovery.
    /// </summary>
    public enum DisasterResponsePhase : byte
    {
        AcuteImpactAndRescue = 0,
        EmergencyReliefDistribution = 1,
        SanitationAndTriage = 2,
        ReconstructionAndRepair = 3,
        RecoveryAndMemorial = 4
    }
}
