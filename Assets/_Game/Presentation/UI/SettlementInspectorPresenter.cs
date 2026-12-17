using System;
using System.Collections.Generic;
using Game.Presentation.Views;
using Game.Presentation.Visualization;
using Game.Simulation.World;

namespace Game.Presentation.UI
{
    public enum SettlementInspectorTab : byte
    {
        Overview = 0,
        Population = 1,
        Economy = 2,
        Infrastructure = 3,
        Politics = 4,
        Culture = 5,
        Health = 6,
        Military = 7,
        Projects = 8
    }

    /// <summary>
    /// Presenter for inspecting a selected settlement across all 8 civic dimensions.
    /// Exposes read models and procedural visual identity.
    /// </summary>
    public sealed class SettlementInspectorPresenter
    {
        public uint SelectedSettlementId { get; private set; } = 0;
        public SettlementInspectorTab ActiveTab { get; set; } = SettlementInspectorTab.Overview;

        public SettlementReadModel CurrentSettlement { get; private set; }
        public MarketReadModel CurrentMarket { get; private set; }
        public SettlementVisualIdentity CurrentVisualIdentity { get; private set; }
        public IReadOnlyList<FormationReadModel> LocalGarrisons { get; private set; } = Array.Empty<FormationReadModel>();
        public IReadOnlyList<MonumentProjectReadModel> LocalProjects { get; private set; } = Array.Empty<MonumentProjectReadModel>();

        public string Name => CurrentSettlement?.Name ?? string.Empty;
        public uint Population => CurrentSettlement != null ? CurrentSettlement.TotalPopulation : 0u;
        public float GranaryTons => CurrentSettlement != null ? CurrentSettlement.GranaryGrainStockTons : 0f;
        public float GrainSpotPrice => CurrentSettlement != null ? CurrentSettlement.GrainSpotPriceDeben : 1f;
        public int ActiveWorkshopsCount => CurrentSettlement != null ? CurrentSettlement.ActiveWorkshopsCount : 0;
        public int AgriculturalParcelsCount => 12;

        public event Action OnInspectorUpdated;

        public void SelectSettlement(uint settlementId, SimulationWorld world)
        {
            Inspect(world, settlementId);
        }

        public void Inspect(SimulationWorld world, uint settlementId)
        {
            if (world == null || settlementId == 0)
            {
                Close();
                return;
            }

            SelectedSettlementId = settlementId;
            Refresh(world);
        }

        public void Refresh(SimulationWorld world)
        {
            if (world == null || SelectedSettlementId == 0) return;

            CurrentSettlement = ReadModelFactory.CreateSettlementReadModel(world, SelectedSettlementId);
            CurrentMarket = ReadModelFactory.CreateMarketReadModel(world, SelectedSettlementId);
            CurrentVisualIdentity = SettlementVisualIdentity.DeriveFromSimulation(world, SelectedSettlementId);

            // Filter local formations
            var allFormations = ReadModelFactory.CreateFormationReadModels(world, 0);
            var localG = new List<FormationReadModel>();
            for (int i = 0; i < allFormations.Count; i++)
            {
                if (allFormations[i].SettlementId == SelectedSettlementId) localG.Add(allFormations[i]);
            }
            LocalGarrisons = localG;

            // Filter local monument projects
            var allProjects = ReadModelFactory.CreateMonumentProjectReadModels(world, 0);
            var localP = new List<MonumentProjectReadModel>();
            for (int i = 0; i < allProjects.Count; i++)
            {
                if (allProjects[i].SettlementId == SelectedSettlementId) localP.Add(allProjects[i]);
            }
            LocalProjects = localP;

            OnInspectorUpdated?.Invoke();
        }

        public void Close()
        {
            SelectedSettlementId = 0;
            CurrentSettlement = null;
            CurrentMarket = null;
            CurrentVisualIdentity = null;
            LocalGarrisons = Array.Empty<FormationReadModel>();
            LocalProjects = Array.Empty<MonumentProjectReadModel>();
            OnInspectorUpdated?.Invoke();
        }
    }
}
