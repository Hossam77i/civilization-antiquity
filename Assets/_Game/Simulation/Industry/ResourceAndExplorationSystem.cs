#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Industry
{
    public sealed class ResourceAndExplorationSystem
    {
        private readonly SimulationWorld _world;
        private readonly List<IndustrialResourceDepositRecord> _deposits = new(64);
        private uint _nextDepositId = 1;

        public IReadOnlyList<IndustrialResourceDepositRecord> Deposits => _deposits;

        public ResourceAndExplorationSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _deposits.Clear();
            _nextDepositId = 1;
        }

        public IndustrialResourceDepositRecord RegisterDeposit(
            string name,
            RawResourceCategory category,
            RawResourceType resourceType,
            uint provinceId,
            uint settlementId,
            int gridX,
            int gridY,
            float totalReservesTons,
            float purity,
            ResourceGrade grade,
            float accessibilityFactor,
            float waterTableDepthMeters,
            bool isDiscovered,
            float surveyConfidence)
        {
            var deposit = new IndustrialResourceDepositRecord
            {
                DepositId = _nextDepositId++,
                Name = name,
                Category = category,
                ResourceType = resourceType,
                ProvinceId = provinceId,
                SettlementId = settlementId,
                GridX = gridX,
                GridY = gridY,
                TotalReservesTons = totalReservesTons,
                RemainingReservesTons = totalReservesTons,
                ExtractedReservesTons = 0f,
                Purity = Math.Clamp(purity, 0.01f, 1.0f),
                Grade = grade,
                AccessibilityFactor = Math.Clamp(accessibilityFactor, 0.05f, 1.0f),
                WaterTableDepthMeters = Math.Max(0f, waterTableDepthMeters),
                OverburdenRatio = 1.0f,
                IsDiscovered = isDiscovered,
                SurveyConfidence = Math.Clamp(surveyConfidence, 0f, 1.0f)
            };

            _deposits.Add(deposit);
            _world.Industry?.MarkActiveAnnual();
            return deposit;
        }

        public IndustrialResourceDepositRecord? GetDeposit(uint depositId)
        {
            for (int i = 0; i < _deposits.Count; i++)
            {
                if (_deposits[i].DepositId == depositId)
                    return _deposits[i];
            }
            return null;
        }

        public int LaunchSurvey(uint provinceId, float surveyEffort)
        {
            int newlyDiscovered = 0;
            for (int i = 0; i < _deposits.Count; i++)
            {
                var dep = _deposits[i];
                if (dep.ProvinceId != provinceId)
                    continue;

                if (!dep.IsDiscovered)
                {
                    float discoveryChance = surveyEffort * 0.35f * dep.AccessibilityFactor;
                    if (discoveryChance >= 0.25f || _deposits.Count == 1)
                    {
                        dep.IsDiscovered = true;
                        dep.SurveyConfidence = Math.Clamp(surveyEffort * 0.5f, 0.25f, 0.95f);
                        newlyDiscovered++;
                    }
                }
                else
                {
                    dep.SurveyConfidence = Math.Clamp(dep.SurveyConfidence + surveyEffort * 0.2f, 0f, 1.0f);
                }
            }
            return newlyDiscovered;
        }

        public float DepleteDeposit(uint depositId, float tonsExtracted)
        {
            var dep = GetDeposit(depositId);
            if (dep == null || dep.RemainingReservesTons <= 0f)
                return 0f;

            float actual = Math.Min(tonsExtracted, dep.RemainingReservesTons);
            dep.RemainingReservesTons -= actual;
            dep.ExtractedReservesTons += actual;

            // Ricardian diminishing returns: As remaining reserves decline, accessibility drops and water table issues worsen
            float ratioRemaining = dep.TotalReservesTons > 0.001f ? (dep.RemainingReservesTons / dep.TotalReservesTons) : 0f;
            dep.AccessibilityFactor = Math.Clamp((float)Math.Sqrt(Math.Max(0.01f, ratioRemaining)), 0.05f, 1.0f);
            dep.WaterTableDepthMeters += actual * 0.0005f;

            return actual;
        }

        public void StepAnnual()
        {
            // Gradual erosion / weathering or natural rediscovery checks
            for (int i = 0; i < _deposits.Count; i++)
            {
                var dep = _deposits[i];
                if (dep.IsDiscovered && dep.SurveyConfidence > 0.1f)
                {
                    // Confidence slowly decays without fresh surveying
                    dep.SurveyConfidence = Math.Max(0.1f, dep.SurveyConfidence - 0.01f);
                }
            }
        }
    }
}
