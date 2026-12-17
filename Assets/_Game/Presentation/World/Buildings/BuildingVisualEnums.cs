using System;

namespace Game.Presentation.World.Buildings
{
    public enum BuildingMaterialTier : byte
    {
        SunDriedMudbrick = 0,
        RammedEarthAndPitchedStraw = 1,
        DressedLimestoneAshlar = 2,
        MonolithicGraniteColumns = 3,
        ImportedCedarTimberFramework = 4
    }

    public enum BuildingConditionState : byte
    {
        Pristine = 0,
        Maintained = 1,
        Weathered = 2,
        Degraded = 3,
        Damaged = 4,
        RuinedArchaeological = 5
    }

    public enum BuildingFunctionCategory : byte
    {
        ResidentialDwelling = 0,
        CylindricalGranarySilo = 1,
        CrucibleSmeltingWorkshop = 2,
        MonumentalPylonTemple = 3,
        MilitaryBarracks = 4,
        HarborWaterfrontQuay = 5,
        AdministrativeArchivePalace = 6
    }
}
