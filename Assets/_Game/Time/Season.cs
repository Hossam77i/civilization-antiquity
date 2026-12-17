namespace Game.Time
{
    public enum Season : byte
    {
        Winter = 0,
        Spring = 1,
        Summer = 2,
        Autumn = 3
    }

    /// <summary>
    /// Historical seasonal cycle for the Nile River Valley (Bronze Age Egypt).
    /// </summary>
    public enum NileSeason : byte
    {
        /// <summary> Inundation / Annual Nile Flooding (approx July - October) </summary>
        Akhet = 0,
        /// <summary> Emergence / Sowing and Growth (approx November - February) </summary>
        Peret = 1,
        /// <summary> Harvest / Low Water (approx March - June) </summary>
        Shemu = 2
    }

    public static class SeasonExtensions
    {
        public static Season GetStandardSeason(byte month) => month switch
        {
            12 or 1 or 2 => Season.Winter,
            3 or 4 or 5  => Season.Spring,
            6 or 7 or 8  => Season.Summer,
            _            => Season.Autumn
        };

        public static NileSeason GetNileSeason(byte month) => month switch
        {
            1 or 2 or 3 or 4 => NileSeason.Akhet,
            5 or 6 or 7 or 8 => NileSeason.Peret,
            _                => NileSeason.Shemu
        };
    }
}
