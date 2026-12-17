using System;
using System.Collections.Generic;
using Game.Simulation.Industry;
using Game.Simulation.World;

namespace Game.Presentation.Industry
{
    public sealed class IndustryDashboardPresenter
    {
        private readonly SimulationWorld _world;
        private readonly IndustryProjectionEngine _engine;

        public IndustryDashboardPresenter(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _engine = new IndustryProjectionEngine();
        }

        public IndustrialCapacityReadModel GetCapacitySummary()
        {
            return _engine.ProjectCapacity(_world);
        }

        public List<DepositProjectionModel> GetDeposits()
        {
            var list = new List<DepositProjectionModel>();
            var ind = _world.Industry;
            if (ind == null) return list;

            for (int i = 0; i < ind.Exploration.Deposits.Count; i++)
            {
                var d = ind.Exploration.Deposits[i];
                list.Add(new DepositProjectionModel
                {
                    DepositId = d.DepositId,
                    Name = d.Name,
                    Category = d.Category,
                    ResourceType = d.ResourceType,
                    RemainingReservesTons = d.RemainingReservesTons,
                    AccessibilityFactor = d.AccessibilityFactor,
                    IsDiscovered = d.IsDiscovered,
                    SurveyConfidence = d.SurveyConfidence
                });
            }
            return list;
        }

        public List<FacilityProjectionModel> GetFacilities()
        {
            var list = new List<FacilityProjectionModel>();
            var ind = _world.Industry;
            if (ind == null) return list;

            for (int i = 0; i < ind.Facilities.Facilities.Count; i++)
            {
                var f = ind.Facilities.Facilities[i];
                list.Add(new FacilityProjectionModel
                {
                    FacilityId = f.FacilityId,
                    SettlementId = f.SettlementId,
                    Name = f.Name,
                    FacilityType = f.FacilityType,
                    ScaleTier = f.ScaleTier,
                    WorkforceAssigned = f.WorkforceAssigned,
                    DailyThroughputCapacityTons = f.DailyThroughputCapacityTons,
                    CurrentUtilizationRate = f.CurrentUtilizationRate,
                    MaintenanceCondition = f.MaintenanceCondition,
                    BreakdownRisk = f.BreakdownRisk
                });
            }
            return list;
        }
    }
}
