using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Industry
{
    public sealed class IndustrialLaborAndSafetySystem
    {
        private readonly SimulationWorld _world;
        private float _safetyRegulationLevel = 0.1f;
        private float _laborUnrestFactor = 0.05f;
        private int _totalOccupationalInjuries = 0;
        private int _ludditeSabotageIncidents = 0;

        public float SafetyRegulationLevel => _safetyRegulationLevel;
        public float LaborUnrestFactor => _laborUnrestFactor;
        public int TotalOccupationalInjuries => _totalOccupationalInjuries;
        public int LudditeSabotageIncidents => _ludditeSabotageIncidents;

        public IndustrialLaborAndSafetySystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _safetyRegulationLevel = 0.1f;
            _laborUnrestFactor = 0.05f;
            _totalOccupationalInjuries = 0;
            _ludditeSabotageIncidents = 0;
        }

        public void SetSafetyRegulationLevel(float level)
        {
            _safetyRegulationLevel = Math.Clamp(level, 0f, 1.0f);
        }

        public void StepMonthly(ProductionFacilitySystem facilities, ExtractionSystem extraction)
        {
            // Evaluate occupational safety
            float baseHazard = 0.05f * (1.0f - _safetyRegulationLevel);

            for (int i = 0; i < extraction.Operations.Count; i++)
            {
                var op = extraction.Operations[i];
                float hazard = baseHazard + (op.Tools >= ToolTier.ForgedWroughtIron ? 0.02f : 0.04f);
                if (!op.ShoringTimberMaintained) hazard += 0.08f;

                int injuries = (int)(op.Workforce * hazard * 0.20f);
                _totalOccupationalInjuries += injuries;
            }

            for (int i = 0; i < facilities.Facilities.Count; i++)
            {
                var fac = facilities.Facilities[i];
                float hazard = baseHazard * (2.0f - fac.MaintenanceCondition);
                int injuries = (int)(fac.WorkforceAssigned * hazard * 0.15f);
                _totalOccupationalInjuries += injuries;

                // Mechanization unrest: rapid shift to mechanized mills/factories without safety
                if (fac.ScaleTier >= IndustrialScaleTier.MechanizedMill && _safetyRegulationLevel < 0.25f)
                {
                    _laborUnrestFactor = Math.Clamp(_laborUnrestFactor + 0.02f, 0f, 1.0f);

                    // Sabotage check
                    if (_laborUnrestFactor > 0.60f && fac.MaintenanceCondition > 0.3f)
                    {
                        fac.MaintenanceCondition = Math.Max(0.1f, fac.MaintenanceCondition - 0.25f);
                        _ludditeSabotageIncidents++;
                    }
                }
                else
                {
                    float decay = _safetyRegulationLevel >= 0.5f ? 0.04f : 0.01f;
                    _laborUnrestFactor = Math.Max(0.05f, _laborUnrestFactor - decay);
                }
            }
        }
    }
}
