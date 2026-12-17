using System;

namespace Game.Presentation.World.Settlements
{
    public enum SettlementSkylineTier : byte
    {
        HamletVillage = 0,         // Single-story mudbrick huts
        WalledTown = 1,            // Mudbrick towers, watch bastions
        ProvincialMetropolis = 2,  // Multi-story insulae, monumental pylons
        ImperialDynasticCapital = 3 // Colossal pylon gates, obelisks, grand temples
    }

    public enum UrbanExpansionState : byte
    {
        Stable = 0,
        Expanding = 1,
        Contracting = 2,
        DepopulatedRuins = 3
    }

    public enum WallFortificationStyle : byte
    {
        UnwalledOpenSettlement = 0,
        PalisadeDitch = 1,
        RammedEarthBastion = 2,
        DressedLimestoneFortressWall = 3
    }
}
