using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Industry
{
    public sealed class IndustrialPolicyAndStandardizationSystem
    {
        private readonly SimulationWorld _world;
        private readonly List<IndustrialStandardRecord> _standards = new(16);
        private readonly Dictionary<MaterialType, float> _strategicStockpiles = new(16);
        private float _technicalEducationFundingDeben = 0f;
        private uint _nextStandardId = 1;

        public IReadOnlyList<IndustrialStandardRecord> Standards => _standards;
        public float TechnicalEducationFundingDeben => _technicalEducationFundingDeben;

        public IndustrialPolicyAndStandardizationSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _standards.Clear();
            _strategicStockpiles.Clear();
            _technicalEducationFundingDeben = 0f;
            _nextStandardId = 1;
        }

        public IndustrialStandardRecord EstablishStandard(
            string name,
            StandardizationLevel level,
            float toleranceGaugeMillimeters)
        {
            var std = new IndustrialStandardRecord
            {
                StandardId = _nextStandardId++,
                StandardName = name,
                Level = level,
                ToleranceGaugeMillimeters = toleranceGaugeMillimeters,
                AdoptionRateCivilizationWide = 0.10f
            };

            _standards.Add(std);
            _world.Industry?.MarkActiveAnnual();
            return std;
        }

        public void FundTechnicalEducation(float amountDeben)
        {
            _technicalEducationFundingDeben += Math.Max(0f, amountDeben);
        }

        public void SetStrategicStockpileTarget(MaterialType material, float targetTons)
        {
            _strategicStockpiles[material] = Math.Max(0f, targetTons);
        }

        public float GetStrategicStockpileTarget(MaterialType material)
        {
            return _strategicStockpiles.TryGetValue(material, out float val) ? val : 0f;
        }

        public void StepAnnual()
        {
            // Increase adoption of active standards
            for (int i = 0; i < _standards.Count; i++)
            {
                var s = _standards[i];
                s.AdoptionRateCivilizationWide = Math.Clamp(s.AdoptionRateCivilizationWide + 0.05f + _technicalEducationFundingDeben * 0.0001f, 0f, 1.0f);
            }
        }
    }
}
