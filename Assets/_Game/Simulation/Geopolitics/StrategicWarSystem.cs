using System;
using System.Collections.Generic;
using Game.Time;
using Game.Simulation.World;

namespace Game.Simulation.Geopolitics
{
    /// <summary>
    /// Models war as an instrument of statecraft and strategic interaction.
    /// War is not an isolated minigame: it consumes real grain, drains state silver treasuries,
    /// disrupts maritime trade, accumulates societal exhaustion, and alters the geopolitical map.
    /// </summary>
    public sealed class GeopoliticalWar
    {
        public uint WarId { get; init; }
        public string WarName { get; set; }
        public uint AggressorActorId { get; init; }
        public uint DefenderActorId { get; init; }

        public List<uint> AggressorAllies { get; } = new();
        public List<uint> DefenderAllies { get; } = new();

        public WarObjective Objective { get; set; }
        public WarPhase Phase { get; set; }
        public uint TargetSettlementId { get; set; }

        public int DurationDays { get; set; }
        public int AggressorCasualties { get; set; }
        public int DefenderCasualties { get; set; }
        public float AggressorWarScore { get; set; } // -1.0f (defender total victory) to +1.0f (aggressor total victory)
        public bool IsActive { get; set; }
        public string PeaceSummary { get; set; }

        public GeopoliticalWar(
            uint warId,
            string warName,
            uint aggressorActorId,
            uint defenderActorId,
            WarObjective objective,
            uint targetSettlementId = 0)
        {
            WarId = warId;
            WarName = warName;
            AggressorActorId = aggressorActorId;
            DefenderActorId = defenderActorId;
            Objective = objective;
            TargetSettlementId = targetSettlementId;

            Phase = WarPhase.Mobilizing;
            DurationDays = 0;
            AggressorCasualties = 0;
            DefenderCasualties = 0;
            AggressorWarScore = 0.0f;
            IsActive = true;
            PeaceSummary = string.Empty;
        }

        public bool IsParticipant(uint actorId)
        {
            return AggressorActorId == actorId ||
                   DefenderActorId == actorId ||
                   AggressorAllies.Contains(actorId) ||
                   DefenderAllies.Contains(actorId);
        }

        public bool IsAggressorSide(uint actorId)
        {
            return AggressorActorId == actorId || AggressorAllies.Contains(actorId);
        }
    }

    public sealed class StrategicWarSystem
    {
        private readonly List<GeopoliticalWar> _wars = new();
        private uint _nextWarId = 1;

        public IReadOnlyList<GeopoliticalWar> Wars => _wars;

        public void Clear()
        {
            _wars.Clear();
            _nextWarId = 1;
        }

        public void AddDirect(GeopoliticalWar war)
        {
            if (war != null)
            {
                _wars.Add(war);
                if (war.WarId >= _nextWarId) _nextWarId = war.WarId + 1;
            }
        }

        public GeopoliticalWar DeclareWar(
            string warName,
            uint aggressorActorId,
            uint defenderActorId,
            WarObjective objective,
            uint targetSettlementId,
            SimulationWorld world,
            MasterGeopoliticsSystem geopolitics)
        {
            var war = new GeopoliticalWar(_nextWarId++, warName, aggressorActorId, defenderActorId, objective, targetSettlementId);
            _wars.Add(war);

            var aggressor = geopolitics.GetActor(aggressorActorId);
            var defender = geopolitics.GetActor(defenderActorId);

            if (aggressor != null && defender != null)
            {
                aggressor.SetPostureTowards(defenderActorId, GeopoliticalPosture.AggressiveExpansion);
                defender.SetPostureTowards(aggressorActorId, GeopoliticalPosture.ExistentialEnemy);

                aggressor.RecordWar(defenderActorId);
                defender.RecordWar(aggressorActorId);

                // Check borders
                var border = geopolitics.Borders.FindBorder(aggressorActorId, defenderActorId);
                if (border != null)
                {
                    border.Status = BorderStatus.MilitarizedGarrison;
                    border.FrictionLevel = 1.0f;
                }

                // Call defensive allies for defender
                var defenderTreaties = geopolitics.Treaties.GetActiveTreatiesForActor(defenderActorId);
                for (int t = 0; t < defenderTreaties.Count; t++)
                {
                    var treaty = defenderTreaties[t];
                    if (treaty.IsMutualDefensePact)
                    {
                        uint allyId = treaty.GetPartner(defenderActorId);
                        var ally = geopolitics.GetActor(allyId);
                        if (ally != null && ally.ActorId != aggressorActorId)
                        {
                            var cred = geopolitics.Treaties.EvaluateCredibility(ally, defender, aggressor);
                            if (cred == AllianceCredibility.High || cred == AllianceCredibility.Conditional)
                            {
                                war.DefenderAllies.Add(allyId);
                                ally.RecordTreatyHonored(defenderActorId);
                                world?.Chronicle?.RecordEvent(
                                    world.Clock.CurrentDate,
                                    $"{ally.Name} honored their defensive alliance with {defender.Name} and entered the war!");
                            }
                            else
                            {
                                ally.RecordBetrayal(defenderActorId);
                                world?.Chronicle?.RecordEvent(
                                    world.Clock.CurrentDate,
                                    $"{ally.Name} refused the call to arms, dishonoring their alliance with {defender.Name}!");
                            }
                        }
                    }
                }
            }

            world?.Chronicle?.RecordEvent(
                world.Clock.CurrentDate,
                $"{aggressor?.Name ?? "Aggressor"} declared war on {defender?.Name ?? "Defender"}! Objective: {objective}.");

            return war;
        }

        public GeopoliticalWar FindActiveWarBetween(uint actorAId, uint actorBId)
        {
            for (int i = 0; i < _wars.Count; i++)
            {
                var w = _wars[i];
                if (w.IsActive && w.IsParticipant(actorAId) && w.IsParticipant(actorBId))
                {
                    return w;
                }
            }
            return null;
        }

        public List<GeopoliticalWar> GetActiveWarsForActor(uint actorId)
        {
            var result = new List<GeopoliticalWar>();
            for (int i = 0; i < _wars.Count; i++)
            {
                if (_wars[i].IsActive && _wars[i].IsParticipant(actorId))
                {
                    result.Add(_wars[i]);
                }
            }
            return result;
        }

        /// <summary>
        /// Daily/Weekly war campaign update: resolves hostilities, updates war exhaustion, and evaluates peace.
        /// </summary>
        public void StepWeekly(SimulationWorld world, MasterGeopoliticsSystem geopolitics)
        {
            if (world == null || geopolitics == null) return;

            for (int i = 0; i < _wars.Count; i++)
            {
                var war = _wars[i];
                if (!war.IsActive) continue;

                war.DurationDays += 7;

                var agg = geopolitics.GetActor(war.AggressorActorId);
                var def = geopolitics.GetActor(war.DefenderActorId);
                if (agg == null || def == null) continue;

                // Phase transition: Mobilizing -> ActiveHostilities after 14 days
                if (war.Phase == WarPhase.Mobilizing && war.DurationDays >= 14)
                {
                    war.Phase = WarPhase.ActiveHostilities;
                }

                // Hostilities resolution
                if (war.Phase == WarPhase.ActiveHostilities)
                {
                    float aggPower = agg.PowerProfile.MilitaryPower;
                    float defPower = def.PowerProfile.MilitaryPower;

                    // Defensibility bonus for defender
                    defPower *= (1.0f + def.Position.DefensibilityRating * 0.4f);

                    float diff = aggPower - defPower;
                    war.AggressorWarScore = Math.Clamp(war.AggressorWarScore + (diff * 0.04f), -1.0f, 1.0f);

                    // Casualties and war exhaustion accumulation
                    int weeklyAggLoss = Math.Max(5, (int)(defPower * 40f));
                    int weeklyDefLoss = Math.Max(5, (int)(aggPower * 40f));

                    war.AggressorCasualties += weeklyAggLoss;
                    war.DefenderCasualties += weeklyDefLoss;

                    agg.WarExhaustion = Math.Clamp(agg.WarExhaustion + 0.015f + (weeklyAggLoss / 5000f), 0.0f, 1.0f);
                    def.WarExhaustion = Math.Clamp(def.WarExhaustion + 0.015f + (weeklyDefLoss / 5000f), 0.0f, 1.0f);

                    // Check decisive victory or stalemate
                    if (Math.Abs(war.AggressorWarScore) > 0.65f || agg.WarExhaustion > 0.80f || def.WarExhaustion > 0.80f)
                    {
                        war.Phase = WarPhase.NegotiationsOpen;
                    }
                }

                // If negotiations open, settle peace
                if (war.Phase == WarPhase.NegotiationsOpen)
                {
                    ConcludePeace(war, world, geopolitics);
                }
            }
        }

        public void ConcludePeace(GeopoliticalWar war, SimulationWorld world, MasterGeopoliticsSystem geopolitics)
        {
            if (war == null || !war.IsActive) return;

            war.IsActive = false;
            war.Phase = WarPhase.Concluded;

            var agg = geopolitics.GetActor(war.AggressorActorId);
            var def = geopolitics.GetActor(war.DefenderActorId);
            if (agg == null || def == null) return;

            if (war.AggressorWarScore > 0.50f)
            {
                // Aggressor Victory
                if (war.Objective == WarObjective.Vassalization)
                {
                    def.SuzerainActorId = agg.ActorId;
                    def.AutonomyLevel = 0.50f;
                    def.AnnualTributeSilver = 500;
                    def.AnnualTributeGrainTons = 300;
                    war.PeaceSummary = $"{agg.Name} subjugated {def.Name} as a tributary vassal state.";
                }
                else if (war.Objective == WarObjective.Conquest && war.TargetSettlementId != 0)
                {
                    def.RemoveSettlement(war.TargetSettlementId);
                    agg.AddSettlement(war.TargetSettlementId);
                    var s = world.GetSettlement(war.TargetSettlementId);
                    if (s != null)
                    {
                        s.KingdomId = agg.KingdomId;
                    }
                    war.PeaceSummary = $"{agg.Name} annexed settlement #{war.TargetSettlementId} from {def.Name}.";
                }
                else
                {
                    def.AnnualTributeSilver = 300;
                    war.PeaceSummary = $"{agg.Name} secured decisive victory and indemnity payments from {def.Name}.";
                }
            }
            else if (war.AggressorWarScore < -0.50f)
            {
                // Defender Victory
                agg.AnnualTributeSilver = 250;
                war.PeaceSummary = $"{def.Name} repelled {agg.Name}'s invasion and enforced war reparations.";
            }
            else
            {
                // White Peace / Status Quo Ante Bellum
                war.PeaceSummary = $"{agg.Name} and {def.Name} concluded a weary white peace (Status Quo Ante Bellum).";
            }

            // Reset extreme hostility to wary watch
            agg.SetPostureTowards(def.ActorId, GeopoliticalPosture.CautiousSuspicion);
            def.SetPostureTowards(agg.ActorId, GeopoliticalPosture.CautiousSuspicion);

            var border = geopolitics.Borders.FindBorder(agg.ActorId, def.ActorId);
            if (border != null)
            {
                border.Status = BorderStatus.StableDemarcated;
                border.FrictionLevel = 0.35f;
            }

            world?.Chronicle?.RecordEvent(world.Clock.CurrentDate, $"Peace settled in {war.WarName}: {war.PeaceSummary}");
        }
    }
}
