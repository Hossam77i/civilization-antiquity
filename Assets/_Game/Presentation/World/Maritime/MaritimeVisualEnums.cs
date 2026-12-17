using System;

namespace Game.Presentation.World.Maritime
{
    public enum PortFacilityTier : byte
    {
        RiverbankLandingStage = 0, // Wooden pilings and earthen ramps
        StoneQuayHarbor = 1,       // Dressed limestone quays, bollards
        MajorEntrepôtBasin = 2,    // Fortified sea basin, breakwaters, drydocks
        ImperialNavalArsenal = 3   // Royal galley berths, grand timber slipways
    }

    public enum VesselVisualType : byte
    {
        NilePapyrusFishingSkiff = 0,
        RiverineGrainBarge = 1,
        CoastalCedarTrader = 2,
        PhoenicianBiremeGalley = 3,
        RoyalPharaonicBarge = 4
    }
}
