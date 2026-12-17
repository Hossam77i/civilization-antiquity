using System;

namespace Game.Presentation.World.Infrastructure
{
    public enum RoadVisualTier : byte
    {
        DesertCaravanTrack = 0,     // Dirt path cleared through gravel
        BeatenClayFootpath = 1,     // Compacted mud path between villages
        EngineeredGravelCauseway = 2, // Raised embankment above flood basins
        RoyalPavedHighway = 3       // Cut limestone slab paved ceremonial way
    }

    public enum RoadWearCondition : byte
    {
        PristineMaintained = 0,
        RutsAndWashouts = 1,
        SubmergedByFlood = 2,
        SeveredByHostilities = 3
    }
}
