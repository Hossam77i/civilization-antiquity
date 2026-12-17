namespace Game.Presentation.Audio
{
    /// <summary>
    /// Functional category for audio assets and mixer routing.
    /// </summary>
    public enum AudioCategory : byte
    {
        Master = 0,
        Environment = 1,
        Water = 2,
        Wildlife = 3,
        Settlement = 4,
        Agriculture = 5,
        Industry = 6,
        Construction = 7,
        Military = 8,
        Maritime = 9,
        UI = 10,
        Music = 11,
        Ceremonial = 12,
        Disaster = 13
    }

    /// <summary>
    /// Playback priority tier for voice management and voice stealing.
    /// Lower integer indicates higher priority.
    /// </summary>
    public enum AudioPriority : byte
    {
        Critical = 0,     // Major disasters, player notifications, game over
        High = 32,        // Battles, wonder completion, royal succession
        Normal = 64,      // Settlement activity, harvest, trade caravan arrival
        Low = 128,        // Distant farming, small workshops, minor UI
        Ambient = 192,    // Background wind, river flow, nocturnal wildlife
        Trivial = 255     // Distant footstep, minor tool clatter
    }

    /// <summary>
    /// Spatial positioning mode.
    /// </summary>
    public enum AudioSpatialMode : byte
    {
        Global2D = 0,     // Music, UI, global narrator/fanfare
        LocalStereo = 1,  // Balanced ambient layers
        Spatial3D = 2     // World-space point emitters
    }

    /// <summary>
    /// Platform audio scalability and voice budget tier.
    /// </summary>
    public enum AudioQualityTier : byte
    {
        Low = 0,          // Conservative mobile (max 16 voices)
        Medium = 1,       // Standard mobile (max 32 voices)
        High = 2,         // High-end mobile / desktop (max 64 voices)
        Diagnostic = 3    // Diagnostic / uncapped (max 128 voices)
    }

    /// <summary>
    /// Perceptual listener distance classes.
    /// </summary>
    public enum AudioDistanceClass : byte
    {
        Immediate = 0,    // < 20m: Full detail, stereo spread, high priority
        Near = 1,         // 20 - 60m: Direct sound, slight roll-off
        Local = 2,        // 60 - 150m: Atmospheric absorption, reduced highs
        Regional = 3,     // 150 - 400m: Distant low frequencies, heavy attenuation
        Ambient = 4       // > 400m: Fully absorbed / culled
    }

    /// <summary>
    /// Period-authentic ceremonial and musical cues for Bronze Age Egypt.
    /// </summary>
    public enum AudioMusicCue : byte
    {
        None = 0,
        NormalCivilization = 1,  // Arched harp, soft reed flute, quiet pulse
        RoyalCourt = 2,          // Grand sistrum, ceremonial clappers, stately rhythm
        ReligiousCeremony = 3,   // Temple sistra, slow hymn-like reed drone
        FestivalHarvest = 4,     // Upbeat percussion, tambourines, rhythmic clappers
        MilitaryMobilization = 5,// Horns, battle drums, bronze cadence
        VictoryFanfare = 6,      // Royal trumpet blast, celebratory percussion
        CrisisFamine = 7,        // Low ominous harp drone, sparse mourning flute
        DisasterFlood = 8,       // Torrential water resonance, urgent ceremonial rhythm
        MourningLament = 9,      // Plaintive flute, descending lyre intervals
        GreatWonderBuilding = 10 // Resonant stone impact cadence, industrious choral texture
    }

    /// <summary>
    /// Historical provenance classification for audio clips and sound designs.
    /// </summary>
    public enum AudioProvenance : byte
    {
        VerifiedHistoricallyAttested = 0, // Direct tomb iconography, archaeological reconstructions
        HistoricallyPlausible = 1,        // Plausible materials (linen, mudbrick, copper/bronze, acacia)
        ReconstructedFromArchaeology = 2, // Modern playing of replica sistrum, arched harp, nay
        AbstractedNeutral = 3,            // Restrained neutral acoustics (wind, water, crowd murmur)
        ModernSynthesized = 4             // Procedural fallback synthesis
    }

    /// <summary>
    /// Six diurnal phases corresponding to sun position and community rhythms.
    /// </summary>
    public enum AudioDiurnalPhase : byte
    {
        Dawn = 0,         // Cool desert breeze, morning birds, temple awakening
        Morning = 1,      // Busy market opens, field labor begins, lively footsteps
        Midday = 2,       // Scorching desert heat, insect drone, subdued indoor labor
        Afternoon = 3,    // Workshop peak, river trade convoys, livestock gathering
        Dusk = 4,         // Sunset prayer, evening cooking fires, returning herds
        Night = 5         // Crickets, jackals, distant Nile water, quiet guards
    }

    /// <summary>
    /// Three Egyptian seasonal hydrology and agricultural phases.
    /// </summary>
    public enum AudioSeasonPhase : byte
    {
        AkhetInundation = 0,   // Flooding Nile, surging waters, waterfowl, watercraft
        PeretGrowthSowing = 1, // Silt plowing, sowing seeds, canal irrigation locks
        ShemuHarvestDry = 2    // Sickles, threshing floors, winnowing, dry desert winds
    }

    /// <summary>
    /// Standardized UI feedback audio events.
    /// </summary>
    public enum UiAudioCue : byte
    {
        Hover = 0,
        Select = 1,
        Confirm = 2,
        Cancel = 3,
        Warning = 4,
        Error = 5,
        Notification = 6,
        MajorDecision = 7,
        SaveGame = 8,
        LoadGame = 9,
        MilestoneAchieved = 10
    }
}
