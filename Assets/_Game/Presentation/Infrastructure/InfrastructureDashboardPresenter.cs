#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Presentation.Infrastructure
{
    public sealed class InfrastructureDashboardPresenter
    {
        private readonly InfrastructureProjectionEngine _projectionEngine;
        private readonly List<RouteProjectionModel> _cachedRoutes = new(32);

        public InfrastructureDashboardPresenter(SimulationWorld world)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            _projectionEngine = new InfrastructureProjectionEngine(world);
        }

        public InfrastructureCapacityReadModel GetCapacityOverview(uint polityId)
        {
            return _projectionEngine.ProjectCapacityModel(polityId);
        }

        public IReadOnlyList<RouteProjectionModel> GetRoutes()
        {
            _projectionEngine.ProjectRoutes(_cachedRoutes);
            return _cachedRoutes;
        }
    }
}
