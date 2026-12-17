using System;

namespace Game.Simulation.Military
{
    /// <summary>
    /// Environmental and topographical battle context.
    /// Terrain, weather, and physical frontage directly constrain unit maneuver,
    /// ranged visibility, chariot wheel integrity, and combat friction.
    /// </summary>
    public sealed class BattleScenario
    {
        public BattleTerrainType Terrain { get; init; }
        public BattleWeather Weather { get; init; }
        public uint EngagementWidth { get; init; }           // Max troops deployable on frontline simultaneously
        public float ElevationAdvantageDefender { get; init; } // 1.0 = flat, 1.4 = commanding ridge
        public float FortificationLevel { get; init; }        // 0.0 = open field, 1.0 = palisade, 2.0 = stone ramparts

        public BattleScenario(
            BattleTerrainType terrain = BattleTerrainType.Plains,
            BattleWeather weather = BattleWeather.Clear,
            uint engagementWidth = 2500,
            float elevationAdvantage = 1.0f,
            float fortificationLevel = 0.0f)
        {
            Terrain = terrain;
            Weather = weather;
            EngagementWidth = Math.Max(200, engagementWidth);
            ElevationAdvantageDefender = Math.Clamp(elevationAdvantage, 1.0f, 1.6f);
            FortificationLevel = Math.Clamp(fortificationLevel, 0.0f, 2.5f);
        }

        public float GetBranchEffectivenessMultiplier(MilitaryBranch branch, bool isDefender)
        {
            float mult = 1.0f;

            // Terrain modifiers
            switch (Terrain)
            {
                case BattleTerrainType.Plains:
                    if (branch == MilitaryBranch.Chariotry || branch == MilitaryBranch.Cavalry) mult *= 1.30f;
                    break;
                case BattleTerrainType.Hills:
                    if (isDefender) mult *= ElevationAdvantageDefender;
                    if (branch == MilitaryBranch.Chariotry) mult *= 0.60f;
                    if (branch == MilitaryBranch.Archers && isDefender) mult *= 1.25f;
                    break;
                case BattleTerrainType.DenseForest:
                    if (branch == MilitaryBranch.Chariotry) mult *= 0.25f;
                    else if (branch == MilitaryBranch.Cavalry) mult *= 0.50f;
                    else if (branch == MilitaryBranch.Archers) mult *= 1.15f;
                    break;
                case BattleTerrainType.RiverCrossing:
                    if (!isDefender) mult *= 0.55f; // River crossing assault penalty
                    if (branch == MilitaryBranch.Chariotry) mult *= 0.30f;
                    break;
                case BattleTerrainType.Marshland:
                    if (branch == MilitaryBranch.Chariotry) mult *= 0.20f;
                    else if (branch == MilitaryBranch.Infantry) mult *= 0.70f;
                    else if (branch == MilitaryBranch.Archers) mult *= 1.10f;
                    break;
                case BattleTerrainType.DesertSand:
                    if (branch == MilitaryBranch.Chariotry) mult *= 0.75f;
                    break;
                case BattleTerrainType.MountainPass:
                    if (branch == MilitaryBranch.Chariotry || branch == MilitaryBranch.Cavalry) mult *= 0.35f;
                    if (isDefender) mult *= 1.30f;
                    break;
            }

            // Weather modifiers
            switch (Weather)
            {
                case BattleWeather.HeavyRain:
                    if (branch == MilitaryBranch.Archers) mult *= 0.50f; // Slack strings
                    if (branch == MilitaryBranch.Chariotry) mult *= 0.65f; // Mud
                    break;
                case BattleWeather.Sandstorm:
                    if (branch == MilitaryBranch.Archers) mult *= 0.20f; // Blinding grit
                    break;
                case BattleWeather.DenseFog:
                    if (branch == MilitaryBranch.Archers) mult *= 0.40f;
                    break;
            }

            if (isDefender && FortificationLevel > 0f)
            {
                mult *= (1.0f + (FortificationLevel * 0.35f));
            }

            return (float)Math.Round(mult, 3);
        }
    }
}
