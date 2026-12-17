namespace Game.Time
{
    public enum SimulationSpeed : byte
    {
        Paused   = 0,
        Speed1X  = 1,
        Speed2X  = 2,
        Speed5X  = 5,
        Speed10X = 10
    }

    public static class SimulationSpeedExtensions
    {
        public static float ToMultiplier(this SimulationSpeed speed) => speed switch
        {
            SimulationSpeed.Paused   => 0.0f,
            SimulationSpeed.Speed1X  => 1.0f,
            SimulationSpeed.Speed2X  => 2.0f,
            SimulationSpeed.Speed5X  => 5.0f,
            SimulationSpeed.Speed10X => 10.0f,
            _                        => 1.0f
        };

        public static bool IsPaused(this SimulationSpeed speed) => speed == SimulationSpeed.Paused;
    }
}
