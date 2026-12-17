#nullable enable
using System;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Infrastructure
{
    public sealed class TerrainTraversalSystem
    {
        private readonly SimulationWorld _world;

        public TerrainTraversalSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll() { }

        public float GetTerrainFrictionMultiplier(TerrainType terrain)
        {
            return terrain switch
            {
                TerrainType.Plains => 1.0f,
                TerrainType.Foothills => 1.35f,
                TerrainType.Mountains => 2.50f,
                TerrainType.Wetlands => 2.20f,
                TerrainType.Desert => 1.70f,
                TerrainType.Forest => 1.40f,
                TerrainType.RiverCrossing => 1.80f,
                TerrainType.Coastal => 1.15f,
                TerrainType.Tundra => 2.00f,
                _ => 1.0f
            };
        }

        public float GetConstructionCostMultiplier(TerrainType terrain, float slopePercent)
        {
            float baseMult = terrain switch
            {
                TerrainType.Plains => 1.0f,
                TerrainType.Foothills => 1.6f,
                TerrainType.Mountains => 3.8f,
                TerrainType.Wetlands => 2.8f,
                TerrainType.Desert => 1.5f,
                TerrainType.Forest => 1.4f,
                TerrainType.RiverCrossing => 2.5f,
                TerrainType.Coastal => 1.3f,
                TerrainType.Tundra => 2.4f,
                _ => 1.0f
            };

            float slopePenalty = 1.0f + Math.Max(0f, slopePercent) * 0.05f;
            return baseMult * slopePenalty;
        }

        public float CalculateEffectiveSpeed(
            float baseSpeedKmh,
            TerrainType terrain,
            RoadClass roadClass,
            float slopePercent,
            float physicalCondition,
            float congestionFactor,
            float seasonalReliability)
        {
            float terrainFriction = GetTerrainFrictionMultiplier(terrain);

            // Better road classes smooth out terrain roughness
            float roadSurfaceBonus = roadClass switch
            {
                RoadClass.PrimitiveTrail => 0.8f,
                RoadClass.PackedEarthTrack => 1.0f,
                RoadClass.GravelRoad => 1.3f,
                RoadClass.RomanPavedRoad => 1.8f,
                RoadClass.MacadamTurnpike => 2.2f,
                RoadClass.ModernAsphaltRoad => 3.0f,
                RoadClass.MultiLaneHighway => 4.0f,
                _ => 1.0f
            };

            float effectiveTerrainFriction = Math.Max(1.0f, terrainFriction / (1.0f + (int)roadClass * 0.25f));
            float slopeDrag = 1.0f + (Math.Max(0f, slopePercent) * 0.04f);
            float conditionFactor = Math.Max(0.20f, physicalCondition);
            float congestionDrag = 1.0f + Math.Max(0f, congestionFactor);
            float seasonFactor = Math.Clamp(seasonalReliability, 0.20f, 1.0f);

            float speed = (baseSpeedKmh * roadSurfaceBonus * conditionFactor * seasonFactor) / (effectiveTerrainFriction * slopeDrag * congestionDrag);
            return Math.Max(0.5f, speed);
        }

        public float GetSeasonalReliability(TerrainType terrain, NileSeason season)
        {
            return (terrain, season) switch
            {
                (TerrainType.Wetlands, NileSeason.Akhet) => 0.40f, // Severe flooding
                (TerrainType.RiverCrossing, NileSeason.Akhet) => 0.50f, // High water crossing hazard
                (TerrainType.Plains, NileSeason.Akhet) => 0.80f, // Floodplain inundation
                (TerrainType.Desert, NileSeason.Shemu) => 0.70f, // Extreme summer heat
                (TerrainType.Mountains, _) => 0.85f,
                _ => 1.0f
            };
        }
    }
}
