using System;

namespace Game.Presentation.World.Population
{
    public enum DiurnalActivityCycle : byte
    {
        DawnDepartureToFields = 0, // Laborers stream outward to agricultural parcels
        MorningMarketPeak = 1,     // High commerce activity in market square
        MiddayHeatRest = 2,        // Activity drops under blazing sun
        AfternoonWorkshopLabor = 3, // Artisans and smiths active in foundries
        DuskReturnToInsulae = 4    // Population returns to residential quarters
    }

    public enum CrowdDensityTier : byte
    {
        Sparse = 0,
        Moderate = 1,
        DenseCrowd = 2,
        SwarmingBustle = 3
    }
}
