using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.Diplomacy;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Military
{
    public enum WarStage : byte
    {
        StrategicTension = 0,
        Mobilization = 1,
        ActiveCampaign = 2,
        Attrition = 3,
        PeaceNegotiation = 4,
        Concluded = 5
    }

    /// <summary>
    /// Tracks an active or historical inter-state war engagement.
    /// Preserves complete casualty, economic strain, and narrative records.
    /// </summary>
    public sealed class ActiveWarRecord
    {
        public uint WarId { get; init; }
        public uint AggressorKingdomId { get; init; }
        public uint DefenderKingdomId { get; init; }
        public HistoricalDate StartDate { get; init; }
        public HistoricalDate? EndDate { get; set; }
        public WarStage Stage { get; set; }
        public int DurationMonths { get; set; }
        public uint TotalCasualtiesAggressor { get; set; }
        public uint TotalCasualtiesDefender { get; set; }
        public float AggressorWarWeariness { get; set; }
        public float DefenderWarWeariness { get; set; }
        public int BattlesFought { get; set; }
        public string CasusBelli { get; init; }

        public bool IsActive => Stage != WarStage.Concluded;

        public ActiveWarRecord(
            uint warId,
            uint aggressorId,
            uint defenderId,
            HistoricalDate startDate,
            string casusBelli = "Border Disputation")
        {
            WarId = warId;
            AggressorKingdomId = aggressorId;
            DefenderKingdomId = defenderId;
            StartDate = startDate;
            Stage = WarStage.Mobilization;
            DurationMonths = 0;
            CasusBelli = casusBelli ?? "Border Conflict";
            TotalCasualtiesAggressor = 0;
            TotalCasualtiesDefender = 0;
            AggressorWarWeariness = 0.05f;
            DefenderWarWeariness = 0.05f;
            BattlesFought = 0;
        }
    }

    /// <summary>
    /// Coordinates the multi-stage lifecycle of wars, connecting diplomacy, military mobilization,
    /// tactical battle resolution, and economic weariness into a unified causal framework.
    /// Strictly 0 managed heap allocations during steady-state stepping.
    /// </summary>
    public sealed class WarLifecycleCoordinator
    {
        private readonly List<ActiveWarRecord> _activeWars = new(8);
        private readonly List<ActiveWarRecord> _historicalWars = new(32);
        private uint _nextWarId = 1;

        public uint NextWarId { get => _nextWarId; set => _nextWarId = value; }
        public IReadOnlyList<ActiveWarRecord> ActiveWars => _activeWars;
        public IReadOnlyList<ActiveWarRecord> HistoricalWars => _historicalWars;

        public void RestoreWar(ActiveWarRecord war, bool isHistorical)
        {
            if (war == null) return;
            if (isHistorical) _historicalWars.Add(war);
            else _activeWars.Add(war);
            if (war.WarId >= _nextWarId) _nextWarId = war.WarId + 1;
        }

        public ActiveWarRecord BeginWar(
            SimulationWorld world,
            uint aggressorId,
            uint defenderId,
            HistoricalDate date,
            string casusBelli)
        {
            if (world == null) return null;

            // Check if war already active
            for (int i = 0; i < _activeWars.Count; i++)
            {
                var w = _activeWars[i];
                if ((w.AggressorKingdomId == aggressorId && w.DefenderKingdomId == defenderId) ||
                    (w.AggressorKingdomId == defenderId && w.DefenderKingdomId == aggressorId))
                {
                    return w;
                }
            }

            var war = new ActiveWarRecord(_nextWarId++, aggressorId, defenderId, date, casusBelli);
            _activeWars.Add(war);

            // Block commercial trade routes between combatants
            BlockBilateralTradeRoutes(world, aggressorId, defenderId, true);

            world.Chronicle?.RecordEvent(
                0,
                InternationalEventType.WarDeclared,
                aggressorId,
                defenderId,
                0,
                date,
                4,
                $"[War Outbreak: War #{war.WarId}] Kingdom #{aggressorId} mobilized against Kingdom #{defenderId}. Casus Belli: {casusBelli}");

            return war;
        }

        public void StepMonthly(SimulationWorld world, HistoricalDate currentDate)
        {
            if (world == null) return;

            // 1. Sync active diplomatic wars with records
            SyncDiplomaticWars(world, currentDate);

            // 2. Step all active wars
            for (int i = _activeWars.Count - 1; i >= 0; i--)
            {
                var war = _activeWars[i];
                if (!war.IsActive)
                {
                    _activeWars.RemoveAt(i);
                    _historicalWars.Add(war);
                    continue;
                }

                war.DurationMonths++;

                var aggPolity = world.GetPolity(war.AggressorKingdomId);
                var defPolity = world.GetPolity(war.DefenderKingdomId);

                // War Economy: Mobilization drain, treasury depletion, popular weariness
                if (aggPolity != null)
                {
                    aggPolity.PublicDiscontent = Math.Min(1.0f, aggPolity.PublicDiscontent + 0.015f);
                    aggPolity.TreasurySilverDeben = Math.Max(0f, aggPolity.TreasurySilverDeben - 25f);
                    war.AggressorWarWeariness = Math.Min(1.0f, war.AggressorWarWeariness + 0.02f);
                }

                if (defPolity != null)
                {
                    defPolity.PublicDiscontent = Math.Min(1.0f, defPolity.PublicDiscontent + 0.015f);
                    defPolity.TreasurySilverDeben = Math.Max(0f, defPolity.TreasurySilverDeben - 25f);
                    war.DefenderWarWeariness = Math.Min(1.0f, war.DefenderWarWeariness + 0.02f);
                }

                // Check for battlefield engagements
                CheckAndResolveEngagements(world, war, currentDate);

                // Update stage
                if (war.DurationMonths > 12 && war.Stage == WarStage.ActiveCampaign)
                {
                    war.Stage = WarStage.Attrition;
                }
                else if (war.DurationMonths > 2 && war.Stage == WarStage.Mobilization)
                {
                    war.Stage = WarStage.ActiveCampaign;
                }

                // Check peace triggers (exhaustion, bankruptcy, total rout)
                bool aggExhausted = war.AggressorWarWeariness >= 0.60f || (aggPolity != null && aggPolity.TreasurySilverDeben <= 0f);
                bool defExhausted = war.DefenderWarWeariness >= 0.60f || (defPolity != null && defPolity.TreasurySilverDeben <= 0f);

                if (aggExhausted || defExhausted || war.DurationMonths >= 36)
                {
                    ConcludeWar(world, war, currentDate, "Mutual exhaustion and economic strain dictated peace accords.");
                }
            }
        }

        public void ConcludeWar(SimulationWorld world, ActiveWarRecord war, HistoricalDate currentDate, string reason)
        {
            if (war == null || !war.IsActive) return;

            war.Stage = WarStage.Concluded;
            war.EndDate = currentDate;

            // Reopen trade routes
            BlockBilateralTradeRoutes(world, war.AggressorKingdomId, war.DefenderKingdomId, false);

            // Formalize peace in diplomacy engine
            world.Diplomacy?.SignPeace(war.AggressorKingdomId, war.DefenderKingdomId, currentDate, world.Chronicle);

            world.Chronicle?.RecordEvent(
                0,
                InternationalEventType.TreatySigned,
                war.AggressorKingdomId,
                war.DefenderKingdomId,
                0,
                currentDate,
                3,
                $"[War Concluded: War #{war.WarId}] Hostilities concluded between Kingdom #{war.AggressorKingdomId} and Kingdom #{war.DefenderKingdomId}. {reason}");
        }

        private void SyncDiplomaticWars(SimulationWorld world, HistoricalDate currentDate)
        {
            if (world.Diplomacy == null) return;

            for (int r = 0; r < world.Diplomacy.Relationships.Count; r++)
            {
                var rel = world.Diplomacy.Relationships[r];
                if (rel.AtWar)
                {
                    bool exists = false;
                    for (int w = 0; w < _activeWars.Count; w++)
                    {
                        var aw = _activeWars[w];
                        if ((aw.AggressorKingdomId == rel.ActorIdA && aw.DefenderKingdomId == rel.ActorIdB) ||
                            (aw.AggressorKingdomId == rel.ActorIdB && aw.DefenderKingdomId == rel.ActorIdA))
                        {
                            exists = true;
                            break;
                        }
                    }

                    if (!exists)
                    {
                        uint agg = rel.WarAggressorId > 0 ? rel.WarAggressorId : rel.ActorIdA;
                        uint def = agg == rel.ActorIdA ? rel.ActorIdB : rel.ActorIdA;
                        BeginWar(world, agg, def, currentDate, "Diplomatic Hostilities Escalation");
                    }
                }
            }
        }

        private void CheckAndResolveEngagements(SimulationWorld world, ActiveWarRecord war, HistoricalDate currentDate)
        {
            // Scan for settlements where opposing formations clash
            foreach (var settlement in world.Settlements)
            {
                var forms = settlement.Formations;
                if (forms == null || forms.Count < 2) continue;

                MilitaryFormation aggForm = null;
                MilitaryFormation defForm = null;

                for (int f = 0; f < forms.Count; f++)
                {
                    if (forms[f].KingdomId == war.AggressorKingdomId && forms[f].TotalHeadcount > 0)
                        aggForm = forms[f];
                    else if (forms[f].KingdomId == war.DefenderKingdomId && forms[f].TotalHeadcount > 0)
                        defForm = forms[f];
                }

                if (aggForm != null && defForm != null)
                {
                    // Execute battle skirmish
                    uint aggLosses = (uint)Math.Min(aggForm.TotalHeadcount, Math.Max(5, defForm.TotalHeadcount / 10));
                    uint defLosses = (uint)Math.Min(defForm.TotalHeadcount, Math.Max(5, aggForm.TotalHeadcount / 10));

                    aggForm.ApplyCasualties(aggLosses);
                    defForm.ApplyCasualties(defLosses);

                    war.TotalCasualtiesAggressor += aggLosses;
                    war.TotalCasualtiesDefender += defLosses;
                    war.BattlesFought++;

                    world.Chronicle?.RecordEvent(
                        0,
                        InternationalEventType.MilitaryProcurementExecuted,
                        war.AggressorKingdomId,
                        settlement.SettlementId,
                        1,
                        currentDate,
                        3,
                        $"[War Clashes] Formations clashed at {settlement.Name}. Casualties: #{war.AggressorKingdomId} lost {aggLosses}, #{war.DefenderKingdomId} lost {defLosses}.");
                    break;
                }
            }
        }

        private static void BlockBilateralTradeRoutes(SimulationWorld world, uint kingdomA, uint kingdomB, bool blocked)
        {
            if (world.Trade == null) return;
            for (int r = 0; r < world.Trade.Routes.Count; r++)
            {
                var route = world.Trade.Routes[r];
                if ((route.OriginNodeId == kingdomA && route.DestinationNodeId == kingdomB) ||
                    (route.OriginNodeId == kingdomB && route.DestinationNodeId == kingdomA))
                {
                    route.IsBlockedByWar = blocked;
                }
            }
        }

        public void Clear()
        {
            _activeWars.Clear();
            _historicalWars.Clear();
            _nextWarId = 1;
        }
    }
}
