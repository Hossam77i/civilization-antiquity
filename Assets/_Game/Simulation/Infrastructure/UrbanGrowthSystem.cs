#nullable enable
using System;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class UrbanGrowthSystem
    {
        private readonly SimulationWorld _world;

        public UrbanGrowthSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll() { }

        public float CalculateUrbanGrowthFactor(
            uint settlementId,
            float foodInflowRatio,
            float waterCoverageRatio,
            float sanitationCoverageRatio,
            float marketAccessibility)
        {
            // Base growth from food and accessibility
            float foodFactor = Math.Clamp(foodInflowRatio, 0.0f, 1.5f);
            float accessBonus = 1.0f + (marketAccessibility * 0.15f);

            // Urban penalty if sanitation and water fail
            float healthDrag = 0.0f;
            if (waterCoverageRatio < 0.60f)
            {
                healthDrag += (0.60f - waterCoverageRatio) * 0.80f;
            }
            if (sanitationCoverageRatio < 0.60f)
            {
                healthDrag += (0.60f - sanitationCoverageRatio) * 1.00f;
            }

            float netGrowth = (foodFactor * accessBonus) - healthDrag;
            return Math.Max(0.20f, netGrowth);
        }
    }
}
