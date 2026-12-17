using System;
using System.Collections.Generic;
using Game.Presentation.Geopolitics;
using Game.Simulation;
using Game.Simulation.World;
using Game.Simulation.Geopolitics;

namespace Game.Presentation.UI
{
    /// <summary>
    /// UI Presenter for the World Affairs, Geopolitics, and Civilization Competition view.
    /// Exposes the emergent international order, regional balance of power, active strategic wars,
    /// alliance networks, and multi-actor power profiles to the player.
    /// </summary>
    public sealed class WorldAffairsPresenter
    {
        private readonly GeopoliticalProjectionEngine _projections = new();

        public uint PlayerActorId { get; set; } = 1;

        public WorldOrderDashboardViewData WorldOrder { get; private set; }
        public IReadOnlyList<RegionalTheaterViewData> RegionalTheaters { get; private set; } = Array.Empty<RegionalTheaterViewData>();
        public IReadOnlyList<GeopoliticalActorSummaryViewData> Actors { get; private set; } = Array.Empty<GeopoliticalActorSummaryViewData>();
        public IReadOnlyList<ActiveWarViewData> ActiveWars { get; private set; } = Array.Empty<ActiveWarViewData>();

        public event Action OnWorldAffairsUpdated;

        public void Refresh(SimulationWorld world)
        {
            if (world?.Geopolitics == null) return;

            var playerActor = world.Geopolitics.GetActorForKingdom(1);
            if (playerActor != null)
            {
                PlayerActorId = playerActor.ActorId;
            }

            WorldOrder = _projections.ProjectWorldOrder(world);
            RegionalTheaters = _projections.ProjectAllRegions(world);
            Actors = _projections.ProjectActors(world, PlayerActorId);
            ActiveWars = _projections.ProjectActiveWars(world);

            OnWorldAffairsUpdated?.Invoke();
        }

        public string GetWorldOrderSummary()
        {
            if (WorldOrder == null) return "World order unevaluated.";
            return $"World Order: {WorldOrder.OrderState} | Hegemon: {WorldOrder.HegemonName} | Conflict: {WorldOrder.GlobalConflict01 * 100f:F0}%";
        }

        public string GetActiveWarsSummary()
        {
            if (ActiveWars.Count == 0) return "The Near East is at peace (Pax Aeterna).";
            return $"{ActiveWars.Count} Active War(s) raging across the ancient world.";
        }

        public string GetHegemonicThreatSummary()
        {
            if (WorldOrder == null) return "No data.";
            if (WorldOrder.HegemonName == "None" || WorldOrder.HegemonName.Contains("None"))
            {
                return "No single power holds systemic hegemony. Multipolar equilibrium holds.";
            }
            return $"Dominant Superpower: {WorldOrder.HegemonName} commands overarching imperial influence.";
        }
    }
}
