using System;

namespace Game.Presentation.Commands
{
    /// <summary>
    /// Functional outcome of a player simulation command.
    /// </summary>
    public enum CommandStatus : byte
    {
        Success = 0,
        Rejected = 1,
        InsufficientResources = 2,
        UnavailableCapability = 3,
        InvalidTarget = 4,
        ExecutionDelayed = 5,
        InsufficientAuthority = 6,
        HistoricallyIneligible = 7,
        PoliticalResistance = 8,
        RequiresInstitution = 9
    }

    /// <summary>
    /// Governance category of a player command.
    /// </summary>
    public enum CommandCategory : byte
    {
        Economy = 0,
        Agriculture = 1,
        Science = 2,
        Military = 3,
        Diplomacy = 4,
        Politics = 5,
        Health = 6,
        Projects = 7,
        Infrastructure = 8,
        Municipal = 9,
        Culture = 10,
        Strategy = 11,
        Geopolitics = 12,
        Society = 13,
        Institutions = 14,
        Industry = 15,
        Campaign = 16
    }
}
