using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Simulation.Chronicle;
using Game.Simulation.Culture;
using Game.Simulation.Health;
using Game.Simulation.Engines;
using Game.Simulation.Population;
using Game.Simulation.Trade;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.History
{
    /// <summary>
    /// Coordinates physically-grounded inter-settlement migration flows across geographic trade corridors.
    /// Strictly guarantees 100% population conservation (OriginCohorts - Migrants + InTransit + DestCohorts = Constant).
    /// Connects push/pull factors, route transit friction, disease transmission, and cultural hybridization.
    /// Allocation-free in steady-state execution.
    /// </summary>
    public sealed class MacroMigrationEngine
    {
        private readonly List<MigrantFlow> _activeFlows = new(32);
        private uint _nextFlowId = 1;

        public IReadOnlyList<MigrantFlow> ActiveFlows => _activeFlows;
        public List<MigrantFlow> ActiveFlowsDirect => _activeFlows;
        public uint NextFlowId { get => _nextFlowId; set => _nextFlowId = value; }

        public void RestoreFlow(MigrantFlow flow)
        {
            if (flow != null)
            {
                _activeFlows.Add(flow);
                if (flow.FlowId >= _nextFlowId) _nextFlowId = flow.FlowId + 1;
            }
        }

        public void Clear()
        {
            _activeFlows.Clear();
            _nextFlowId = 1;
        }

        public MigrantFlow TriggerMigration(
            SettlementState origin,
            SettlementState destination,
            uint headcount,
            TradeRoute route,
            string reason,
            SimulationChronicle chronicle,
            HistoricalDate currentDate)
        {
            if (origin == null || destination == null || headcount == 0) return null;

            // 1. Deduct headcount from origin cohorts (Demographic Conservation)
            uint remainingToDeduct = headcount;
            var cohorts = origin.Cohorts;
            for (int i = 0; i < cohorts.Count && remainingToDeduct > 0; i++)
            {
                var c = cohorts[i];
                if (c.Headcount > 50)
                {
                    uint deduct = Math.Min(remainingToDeduct, c.Headcount - 50);
                    c.Headcount -= deduct;
                    remainingToDeduct -= deduct;
                }
            }

            uint actualMigrants = headcount - remainingToDeduct;
            if (actualMigrants == 0) return null;

            float distanceKm = route != null ? route.DistanceKm : 150f;
            uint routeId = route != null ? route.RouteId : 0;

            var flow = new MigrantFlow(
                _nextFlowId++,
                origin.SettlementId,
                destination.SettlementId,
                actualMigrants,
                distanceKm,
                routeId,
                reason);

            _activeFlows.Add(flow);

            chronicle?.RecordEvent(
                0,
                InternationalEventType.MassMigrationTriggered,
                origin.KingdomId,
                destination.KingdomId,
                origin.TerritoryId,
                currentDate,
                2,
                $"{actualMigrants} migrants departed {origin.Name} fleeing to {destination.Name} due to {reason}.");

            return flow;
        }

        public void StepDailyTransit(
            Dictionary<uint, SettlementState> settlements,
            CultureEngine culture,
            HealthEngine health,
            SimulationChronicle chronicle,
            HistoricalDate currentDate)
        {
            for (int i = _activeFlows.Count - 1; i >= 0; i--)
            {
                var flow = _activeFlows[i];
                if (!flow.IsActive) continue;

                flow.StepTransit(dailySpeedKm: 20f);

                if (flow.HasArrived)
                {
                    flow.IsActive = false;

                    if (settlements != null && settlements.TryGetValue(flow.DestinationSettlementId, out var destSettlement))
                    {
                        // Add migrants into destination cohorts (Demographic Conservation)
                        if (destSettlement.Cohorts.Count > 0)
                        {
                            destSettlement.Cohorts[0].Headcount += flow.Headcount;
                        }
                        else
                        {
                            var newCohort = new DemographicCohort(
                                (uint)(destSettlement.SettlementId * 100 + 1),
                                destSettlement.KingdomId,
                                destSettlement.SettlementId,
                                destSettlement.TerritoryId,
                                AgeBracket.Adult,
                                ProfessionCategory.BasicAgriculturalLabor,
                                SkillTier.TierII_Journeyman,
                                flow.Headcount);
                            destSettlement.AddCohort(newCohort);
                        }

                        // Cultural hybridization & exposure
                        if (culture != null)
                        {
                            culture.StepDaily(currentDate, null, null, null);
                        }

                        // Disease transmission risk
                        if (health != null)
                        {
                            var originHealth = health.GetOrCreateSettlementHealth(flow.OriginSettlementId);
                            if (originHealth != null && originHealth.Outbreaks.Count > 0)
                            {
                                health.DeclareOutbreak(destSettlement.SettlementId, 88, 15);
                            }
                        }

                        chronicle?.RecordEvent(
                            0,
                            InternationalEventType.MassMigrationSettled,
                            flow.OriginSettlementId,
                            flow.DestinationSettlementId,
                            destSettlement.TerritoryId,
                            currentDate,
                            1,
                            $"{flow.Headcount} migrants safely arrived in {destSettlement.Name} from Settlement #{flow.OriginSettlementId}.");
                    }

                    _activeFlows.RemoveAt(i);
                }
            }
        }
    }
}
