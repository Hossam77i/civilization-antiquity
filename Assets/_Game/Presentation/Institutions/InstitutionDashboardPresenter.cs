using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Presentation.Institutions
{
    /// <summary>
    /// Presenter managing the Institution & State Capacity UI dashboard.
    /// Follows SIMULATION -> Read Models -> PRESENTATION architecture.
    /// </summary>
    public sealed class InstitutionDashboardPresenter
    {
        private readonly InstitutionProjectionEngine _projectionEngine = new();

        public StateCapacityReadModel CurrentCapacityModel { get; private set; }
        public IReadOnlyList<InstitutionRosterItem> CurrentInstitutions { get; private set; }
        public IReadOnlyList<ProvincialAutonomyItem> CurrentProvinces { get; private set; }
        public IReadOnlyList<CivilServantRosterItem> CurrentOfficials { get; private set; }

        public event Action OnStateCapacityUpdated;

        public void Refresh(SimulationWorld world, uint kingdomId)
        {
            if (world == null) return;

            CurrentCapacityModel = _projectionEngine.ProjectCapacityModel(world, kingdomId);
            CurrentInstitutions = _projectionEngine.ProjectInstitutions(world, kingdomId);
            CurrentProvinces = _projectionEngine.ProjectProvinces(world, kingdomId);
            CurrentOfficials = _projectionEngine.ProjectOfficials(world, kingdomId);

            OnStateCapacityUpdated?.Invoke();
        }
    }

    /// <summary>
    /// Presenter managing the Justice, Courts & Legal Codification UI dashboard.
    /// Follows SIMULATION -> Read Models -> PRESENTATION architecture.
    /// </summary>
    public sealed class JusticeDashboardPresenter
    {
        private readonly InstitutionProjectionEngine _projectionEngine = new();

        public JusticeDashboardReadModel CurrentJusticeModel { get; private set; }

        public event Action OnJusticeUpdated;

        public void Refresh(SimulationWorld world, uint kingdomId)
        {
            if (world == null) return;

            CurrentJusticeModel = _projectionEngine.ProjectJusticeModel(world, kingdomId);
            OnJusticeUpdated?.Invoke();
        }
    }
}
