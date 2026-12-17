using System;

namespace Game.Presentation.World.Agriculture
{
    public enum CropVisualPalette : byte
    {
        InundatedReflectiveBasin = 0,
        RichBlackAlluvialSilt = 1,
        PlowedSownFurrows = 2,
        EmergentSproutingGreen = 3,
        LushEmeraldCanopy = 4,
        GoldenMaturityWheat = 5,
        HarvestedPaleStubble = 6,
        FallowDryEarth = 7,
        DroughtStressedWilted = 8,
        BlightDiseaseDamaged = 9
    }

    public enum IrrigationCanalVisualTier : byte
    {
        None = 0,
        FeederDitch = 1,
        MainInundationCanal = 2,
        StoneSluiceEmbankment = 3
    }
}
