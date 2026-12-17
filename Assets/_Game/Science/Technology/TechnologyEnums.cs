using System;

namespace Game.Science.Technology
{
    /// <summary>
    /// Epistemic and institutional availability state of a technology within a civilization.
    /// Prevents instant global diffusion; a technology belongs to a specific polity and knowledge network.
    /// </summary>
    public enum TechnologyAvailability : byte
    {
        /// <summary>Initial empirical proof-of-concept achieved; not yet codified.</summary>
        Discovered = 0,

        /// <summary>Multi-trial independent evidence confirmed; operating boundaries established.</summary>
        Validated = 1,

        /// <summary>Standardized blueprints, tooling specifications, and quality controls deposited in state/temple archives.</summary>
        Documented = 2,

        /// <summary>Codified techniques disseminated to local royal or guild artisan circles.</summary>
        LocallyKnown = 3
    }

    /// <summary>
    /// Operational throughput scale suitable for this technology's process envelope.
    /// </summary>
    public enum TechnologyScalabilityTier : byte
    {
        /// <summary>Small-batch experimental apparatus only (1-5 kg).</summary>
        LabScale = 0,

        /// <summary>Individual artisan workshop scale (10-50 kg/day).</summary>
        WorkshopScale = 1,

        /// <summary>Coordinated guild/district production scale (100-500 kg/day).</summary>
        GuildScale = 2,

        /// <summary>Multi-settlement regional industrial scale (> 1,000 kg/day).</summary>
        IndustrialScale = 3
    }
}
