using System;
using System.Collections.Generic;
using Game.Simulation;
using Game.Simulation.World;
using Game.Simulation.Geopolitics;

namespace Game.Presentation.Geopolitics
{
    public sealed record RegionalTheaterViewData(
        RegionalSystemId RegionId,
        string Name,
        string DominantHegemonName,
        float Stability01,
        float ConflictIntensity01,
        int ActiveWarsCount);

    public sealed record GeopoliticalActorSummaryViewData(
        uint ActorId,
        uint KingdomId,
        string Name,
        CivilizationActorType ActorType,
        string PrimaryRegionName,
        float CompositePower,
        string DominantStrength,
        string PrimaryVulnerability,
        string PostureTowardsPlayer,
        bool IsSovereign,
        string SuzerainName);

    public sealed record ActiveWarViewData(
        uint WarId,
        string WarName,
        string AggressorName,
        string DefenderName,
        string Objective,
        string Phase,
        int DurationDays,
        float AggressorWarScore,
        int TotalCasualties);

    public sealed record WorldOrderDashboardViewData(
        string OrderState,
        string OrderRationale,
        string HegemonName,
        float Polarity01,
        float GlobalConflict01,
        int DaysInCurrentOrder);

    /// <summary>
    /// Pure read-only projection engine for geopolitical presentation and UI.
    /// STRICT ARCHITECTURAL INVARIANT:
    /// ZERO state mutation. Reads from authoritative simulation state to produce UI view models.
    /// </summary>
    public sealed class GeopoliticalProjectionEngine
    {
        public WorldOrderDashboardViewData ProjectWorldOrder(SimulationWorld world)
        {
            if (world?.Geopolitics == null)
            {
                return new WorldOrderDashboardViewData("Unknown", "Simulation uninitialized.", "None", 0.5f, 0f, 0);
            }

            var order = world.Geopolitics.WorldOrder;
            string hegemonName = "None (Decentralized)";
            if (order.GlobalHegemonActorId != 0)
            {
                var h = world.Geopolitics.GetActor(order.GlobalHegemonActorId);
                if (h != null) hegemonName = h.Name;
            }

            return new WorldOrderDashboardViewData(
                order.CurrentOrderState.ToString(),
                order.OrderStateRationale,
                hegemonName,
                order.SystemicPolarity,
                order.GlobalConflictLevel,
                order.DaysInCurrentOrder);
        }

        public List<RegionalTheaterViewData> ProjectAllRegions(SimulationWorld world)
        {
            var list = new List<RegionalTheaterViewData>();
            if (world?.Geopolitics == null) return list;

            foreach (var kvp in world.Geopolitics.Regions.Regions)
            {
                var theater = kvp.Value;
                string hegemon = "None";
                if (theater.DominantHegemonActorId != 0)
                {
                    var a = world.Geopolitics.GetActor(theater.DominantHegemonActorId);
                    if (a != null) hegemon = a.Name;
                }

                int wars = 0;
                for (int w = 0; w < world.Geopolitics.Wars.Wars.Count; w++)
                {
                    var war = world.Geopolitics.Wars.Wars[w];
                    if (!war.IsActive) continue;
                    var agg = world.Geopolitics.GetActor(war.AggressorActorId);
                    if (agg != null && agg.PrimaryRegion == theater.RegionId) wars++;
                }

                list.Add(new RegionalTheaterViewData(
                    theater.RegionId,
                    theater.Name,
                    hegemon,
                    theater.RegionalStabilityScore,
                    theater.ConflictIntensity,
                    wars));
            }

            return list;
        }

        public List<GeopoliticalActorSummaryViewData> ProjectActors(SimulationWorld world, uint playerActorId = 1)
        {
            var list = new List<GeopoliticalActorSummaryViewData>();
            if (world?.Geopolitics == null) return list;

            var actors = world.Geopolitics.AllActors;
            for (int i = 0; i < actors.Count; i++)
            {
                var actor = actors[i];
                string suzerain = "None";
                if (!actor.IsSovereign)
                {
                    var s = world.Geopolitics.GetActor(actor.SuzerainActorId);
                    if (s != null) suzerain = s.Name;
                }

                string posture = actor.GetPostureTowards(playerActorId).ToString();
                string strength = actor.PowerProfile?.GetDominantStrength() ?? "Balanced";
                string vulnH = actor.PowerProfile?.GetPrimaryVulnerability() ?? "None";

                list.Add(new GeopoliticalActorSummaryViewData(
                    actor.ActorId,
                    actor.KingdomId,
                    actor.Name,
                    actor.ActorType,
                    actor.PrimaryRegion.ToString(),
                    actor.PowerProfile?.AggregateCompositePower ?? 0.5f,
                    strength,
                    vulnH,
                    posture,
                    actor.IsSovereign,
                    suzerain));
            }

            return list;
        }

        public List<ActiveWarViewData> ProjectActiveWars(SimulationWorld world)
        {
            var list = new List<ActiveWarViewData>();
            if (world?.Geopolitics == null) return list;

            var wars = world.Geopolitics.Wars.Wars;
            for (int i = 0; i < wars.Count; i++)
            {
                var w = wars[i];
                if (!w.IsActive) continue;

                var agg = world.Geopolitics.GetActor(w.AggressorActorId);
                var def = world.Geopolitics.GetActor(w.DefenderActorId);

                list.Add(new ActiveWarViewData(
                    w.WarId,
                    w.WarName,
                    agg?.Name ?? "Aggressor",
                    def?.Name ?? "Defender",
                    w.Objective.ToString(),
                    w.Phase.ToString(),
                    w.DurationDays,
                    w.AggressorWarScore,
                    w.AggressorCasualties + w.DefenderCasualties));
            }

            return list;
        }
    }
}
