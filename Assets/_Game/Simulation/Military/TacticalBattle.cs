using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Random;
using Game.International.Chronicle;
using Game.Science.Problems;
using Game.Simulation.Chronicle;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Military
{
    /// <summary>
    /// Governs a multi-round tactical battlefield engagement between Attacker and Defender armies.
    /// Operates in discrete tactical rounds (hour ticks), calculating frontline deployment,
    /// combined-arms synergy, terrain/weather multipliers, fatigue, and morale break thresholds.
    /// Closes the causal loop by recording chronicle events and generating research problems on weapon failure.
    /// </summary>
    public sealed class TacticalBattle
    {
        public uint BattleId { get; init; }
        public uint AttackerKingdomId { get; init; }
        public uint DefenderKingdomId { get; init; }
        public uint SettlementId { get; init; }
        public uint AttackerCommandNodeId { get; set; }
        public uint DefenderCommandNodeId { get; set; }
        public uint AttackerCommanderOfficerId { get; set; }
        public uint DefenderCommanderOfficerId { get; set; }

        public BattleScenario Scenario { get; init; }
        public BattlePlan AttackerPlan { get; init; }
        public BattlePlan DefenderPlan { get; init; }

        private readonly List<MilitaryFormation> _attackerFormations;
        private readonly List<MilitaryFormation> _defenderFormations;

        public IReadOnlyList<MilitaryFormation> AttackerFormations => _attackerFormations;
        public IReadOnlyList<MilitaryFormation> DefenderFormations => _defenderFormations;

        public int CurrentRound { get; private set; }
        public int MaxRounds { get; init; }
        public EngagementPhase Phase { get; private set; }
        public BattleOutcome Outcome { get; private set; }

        public uint TotalCasualtiesAttacker { get; private set; }
        public uint TotalCasualtiesDefender { get; private set; }
        public uint TotalWeaponsDamagedOrLost { get; private set; }

        public bool IsConcluded => Outcome != BattleOutcome.Ongoing;

        public TacticalBattle(
            uint battleId,
            uint attackerKingdomId,
            uint defenderKingdomId,
            uint settlementId,
            BattleScenario scenario = null,
            BattlePlan attackerPlan = null,
            BattlePlan defenderPlan = null,
            int maxRounds = 24)
        {
            BattleId = battleId;
            AttackerKingdomId = attackerKingdomId;
            DefenderKingdomId = defenderKingdomId;
            SettlementId = settlementId;
            Scenario = scenario ?? new BattleScenario();
            AttackerPlan = attackerPlan ?? new BattlePlan(TacticalStance.FrontalAssault);
            DefenderPlan = defenderPlan ?? new BattlePlan(TacticalStance.DefensiveStand);
            MaxRounds = Math.Max(4, maxRounds);

            _attackerFormations = new List<MilitaryFormation>(8);
            _defenderFormations = new List<MilitaryFormation>(8);

            CurrentRound = 0;
            Phase = EngagementPhase.Skirmish;
            Outcome = BattleOutcome.Ongoing;
            TotalCasualtiesAttacker = 0;
            TotalCasualtiesDefender = 0;
            TotalWeaponsDamagedOrLost = 0;
        }

        public void AddAttackerFormation(MilitaryFormation formation)
        {
            if (formation != null && !_attackerFormations.Contains(formation))
            {
                _attackerFormations.Add(formation);
            }
        }

        public void AddDefenderFormation(MilitaryFormation formation)
        {
            if (formation != null && !_defenderFormations.Contains(formation))
            {
                _defenderFormations.Add(formation);
            }
        }

        public bool StepTacticalRound(
            IRandomStream rng,
            SimulationChronicle chronicle = null,
            HistoricalDate currentDate = default,
            MilitaryOfficer attackerOfficer = null,
            MilitaryOfficer defenderOfficer = null,
            ProblemGenerationEngine problemEngine = null,
            ProblemQueue problemQueue = null,
            IDictionary<uint, SettlementState> settlements = null)
        {
            if (IsConcluded) return true;

            CurrentRound++;

            // Transition phases across round progression
            if (CurrentRound == 1)
            {
                Phase = EngagementPhase.Skirmish;
                chronicle?.RecordEvent(0, InternationalEventType.BattleCommenced, AttackerKingdomId, DefenderKingdomId, (ushort)SettlementId, currentDate, 3,
                    $"Battle {BattleId} commences at settlement {SettlementId} upon {Scenario.Terrain} terrain under {Scenario.Weather} skies.");
            }
            else if (CurrentRound <= 3)
            {
                Phase = EngagementPhase.Clash;
            }
            else if (CurrentRound <= 12)
            {
                Phase = EngagementPhase.MeleeAttrition;
            }
            else
            {
                Phase = EngagementPhase.BreakthroughOrRout;
            }

            // 1. Calculate Effective Line Combat Powers
            float attackerPower = CalculateArmyPower(_attackerFormations, AttackerPlan, attackerOfficer, false);
            float defenderPower = CalculateArmyPower(_defenderFormations, DefenderPlan, defenderOfficer, true);

            // 2. Compute Casualty Infliction
            float randomAttackerVariance = rng != null ? 0.85f + (float)(rng.NextDouble() * 0.30) : 1.0f;
            float randomDefenderVariance = rng != null ? 0.85f + (float)(rng.NextDouble() * 0.30) : 1.0f;

            // Base casualty formula bounded by frontline scale
            uint casualtiesInflictedOnDefender = (uint)Math.Clamp((int)(attackerPower * 0.05f * randomAttackerVariance), 1, 400);
            uint casualtiesInflictedOnAttacker = (uint)Math.Clamp((int)(defenderPower * 0.05f * randomDefenderVariance), 1, 400);

            // In skirmish phase, archers dominate, casualties are lower
            if (Phase == EngagementPhase.Skirmish)
            {
                casualtiesInflictedOnDefender = (uint)(casualtiesInflictedOnDefender * 0.40f);
                casualtiesInflictedOnAttacker = (uint)(casualtiesInflictedOnAttacker * 0.40f);
            }

            // Apply casualties across army formations
            uint actualAttackerLosses = DistributeCasualties(_attackerFormations, casualtiesInflictedOnAttacker, settlements);
            uint actualDefenderLosses = DistributeCasualties(_defenderFormations, casualtiesInflictedOnDefender, settlements);

            TotalCasualtiesAttacker += actualAttackerLosses;
            TotalCasualtiesDefender += actualDefenderLosses;

            // Weapon wear & breakage
            uint weaponsDamagedThisRound = (actualAttackerLosses + actualDefenderLosses) / 3;
            TotalWeaponsDamagedOrLost += weaponsDamagedThisRound;

            // Apply fatigue to surviving soldiers
            float baseFatigue = Scenario.Weather == BattleWeather.ExtremeHeat || Scenario.Terrain == BattleTerrainType.DesertSand ? 0.12f : 0.07f;
            ApplyArmyFatigue(_attackerFormations, baseFatigue);
            ApplyArmyFatigue(_defenderFormations, baseFatigue);

            // 3. Average Morale & Headcount Evaluation
            float avgAttackerMorale = CalculateAverageMorale(_attackerFormations);
            float avgDefenderMorale = CalculateAverageMorale(_defenderFormations);
            uint totalAttackerManpower = CalculateTotalManpower(_attackerFormations);
            uint totalDefenderManpower = CalculateTotalManpower(_defenderFormations);

            // 4. Morale Break & Rout Checks
            bool attackerRout = totalAttackerManpower == 0 || avgAttackerMorale <= 0.15f;
            bool defenderRout = totalDefenderManpower == 0 || avgDefenderMorale <= 0.15f;
            bool attackerRetreat = avgAttackerMorale <= AttackerPlan.WithdrawalMoraleThreshold;
            bool defenderRetreat = avgDefenderMorale <= DefenderPlan.WithdrawalMoraleThreshold;

            if (attackerRout || defenderRout || attackerRetreat || defenderRetreat || CurrentRound >= MaxRounds)
            {
                Phase = EngagementPhase.Concluded;

                if (attackerRout && defenderRout)
                {
                    Outcome = BattleOutcome.MutualStalemate;
                }
                else if (defenderRout)
                {
                    Outcome = (TotalCasualtiesAttacker > TotalCasualtiesDefender * 1.5f) ? BattleOutcome.PyrrhicVictoryAttacker : BattleOutcome.DecisiveVictoryAttacker;
                    attackerOfficer?.RecordBattleOutcome(true, actualAttackerLosses, actualDefenderLosses);
                    defenderOfficer?.RecordBattleOutcome(false, actualDefenderLosses, actualAttackerLosses);
                    chronicle?.RecordEvent(0, InternationalEventType.FormationRouted, DefenderKingdomId, AttackerKingdomId, (ushort)SettlementId, currentDate, 3,
                        $"Defender army shatters and routs at settlement {SettlementId}. Attacker secures decisive victory.");
                }
                else if (attackerRout)
                {
                    Outcome = (TotalCasualtiesDefender > TotalCasualtiesAttacker * 1.5f) ? BattleOutcome.PyrrhicVictoryDefender : BattleOutcome.DecisiveVictoryDefender;
                    defenderOfficer?.RecordBattleOutcome(true, actualDefenderLosses, actualAttackerLosses);
                    attackerOfficer?.RecordBattleOutcome(false, actualAttackerLosses, actualDefenderLosses);
                    chronicle?.RecordEvent(0, InternationalEventType.FormationRouted, AttackerKingdomId, DefenderKingdomId, (ushort)SettlementId, currentDate, 3,
                        $"Attacker army breaks and routs from the field at settlement {SettlementId}. Defender triumphs.");
                }
                else if (defenderRetreat)
                {
                    Outcome = BattleOutcome.DecisiveVictoryAttacker;
                    attackerOfficer?.RecordBattleOutcome(true, actualAttackerLosses, actualDefenderLosses);
                    defenderOfficer?.RecordBattleOutcome(false, actualDefenderLosses, actualAttackerLosses);
                }
                else if (attackerRetreat)
                {
                    Outcome = BattleOutcome.DecisiveVictoryDefender;
                    defenderOfficer?.RecordBattleOutcome(true, actualDefenderLosses, actualAttackerLosses);
                    attackerOfficer?.RecordBattleOutcome(false, actualAttackerLosses, actualDefenderLosses);
                }
                else
                {
                    Outcome = BattleOutcome.MutualStalemate;
                }

                chronicle?.RecordEvent(0, InternationalEventType.BattleConcluded, AttackerKingdomId, DefenderKingdomId, (ushort)SettlementId, currentDate, 3,
                    $"Battle {BattleId} concludes after {CurrentRound} rounds with outcome {Outcome}. Attacker losses: {TotalCasualtiesAttacker}, Defender losses: {TotalCasualtiesDefender}.");
            }
            else
            {
                chronicle?.RecordEvent(0, InternationalEventType.BattleTacticalRoundExecuted, AttackerKingdomId, DefenderKingdomId, (ushort)SettlementId, currentDate, 1,
                    $"Battle {BattleId} round {CurrentRound} ({Phase}): Attacker suffers {actualAttackerLosses} casualties (Morale: {avgAttackerMorale:P0}), Defender suffers {actualDefenderLosses} casualties (Morale: {avgDefenderMorale:P0}).");
            }

            // 5. Causal Science Problem Feedback on High Weapon Damage
            if ((weaponsDamagedThisRound >= 3 || TotalWeaponsDamagedOrLost >= 8) && problemEngine != null && problemQueue != null && _attackerFormations.Count > 0)
            {
                var tel = new MilitaryTelemetry(
                    SettlementId,
                    AttackerKingdomId,
                    _attackerFormations[0].FormationId,
                    (uint)Game.Economy.Commerce.CommodityType.BronzeWeapons,
                    requiredEquipmentUnits: 200f,
                    availableEquipmentUnits: Math.Max(0f, 200f - TotalWeaponsDamagedOrLost),
                    weaponBreakageRate: Math.Clamp((float)weaponsDamagedThisRound / 50f, 0.15f, 0.80f),
                    armorPenetrationDeficit: 0.40f);

                problemEngine.EvaluateMilitaryConditions(new[] { tel }, problemQueue, currentDate, chronicle);
                chronicle?.RecordEvent(0, InternationalEventType.WeaponWearProblemGenerated, AttackerKingdomId, AttackerKingdomId, (ushort)SettlementId, currentDate, 2,
                    $"High combat weapon breakage during Battle {BattleId} highlights urgent metallurgical research demand.");
            }

            return IsConcluded;
        }

        private float CalculateArmyPower(List<MilitaryFormation> formations, BattlePlan plan, MilitaryOfficer officer, bool isDefender)
        {
            if (formations == null || formations.Count == 0) return 0f;

            float totalPower = 0f;
            float stanceFactor = isDefender ? plan.GetStanceDefendingFactor() : plan.GetStanceAttackingFactor();

            float officerFactor = 1.0f;
            if (officer != null)
            {
                officerFactor = officer.CalculateCompositeOfficerFactor();
            }

            for (int i = 0; i < formations.Count; i++)
            {
                var f = formations[i];
                if (f.TotalHeadcount == 0) continue;

                float basePower = f.CalculateEffectiveCombatPower();
                float terrainWeatherMult = Scenario.GetBranchEffectivenessMultiplier(f.Branch, isDefender);

                // Supply shortage impact
                if (f.Supply != null && (f.Supply.IsStarving || f.Supply.IsDehydrated))
                {
                    basePower *= 0.40f;
                }

                totalPower += basePower * terrainWeatherMult;
            }

            // Stance, doctrine, and officer leadership synergy
            float doctrineBonus = (officer != null && officer.PrimaryDoctrine == plan.PreferredDoctrine) ? 1.20f : 1.0f;

            return totalPower * stanceFactor * officerFactor * doctrineBonus;
        }

        private static uint DistributeCasualties(List<MilitaryFormation> formations, uint totalCasualties, IDictionary<uint, SettlementState> settlements = null)
        {
            if (formations == null || formations.Count == 0 || totalCasualties == 0) return 0;

            uint remaining = totalCasualties;
            uint actualSum = 0;

            // Split evenly across formations
            uint perFormation = Math.Max(1, totalCasualties / (uint)formations.Count);

            for (int i = 0; i < formations.Count && remaining > 0; i++)
            {
                var f = formations[i];
                if (f.TotalHeadcount == 0) continue;

                uint toApply = Math.Min(remaining, perFormation);
                uint losses = f.ApplyCasualties(toApply);
                actualSum += losses;
                remaining -= losses;

                SyncCasualtiesToCohorts(f, losses, settlements);
            }

            // Overflow to any remaining troops
            if (remaining > 0)
            {
                for (int i = 0; i < formations.Count && remaining > 0; i++)
                {
                    var f = formations[i];
                    if (f.TotalHeadcount == 0) continue;

                    uint losses = f.ApplyCasualties(remaining);
                    actualSum += losses;
                    remaining -= losses;

                    SyncCasualtiesToCohorts(f, losses, settlements);
                }
            }

            return actualSum;
        }

        private static void SyncCasualtiesToCohorts(MilitaryFormation formation, uint losses, IDictionary<uint, SettlementState> settlements)
        {
            if (settlements == null || losses == 0 || formation == null || formation.SettlementId == 0) return;

            if (settlements.TryGetValue(formation.SettlementId, out var settlement) && settlement.Cohorts != null)
            {
                for (int c = 0; c < settlement.Cohorts.Count; c++)
                {
                    var cohort = settlement.Cohorts[c];
                    if (cohort.AffiliatedFormationId == formation.FormationId && cohort.Headcount > 0)
                    {
                        uint toDeduct = Math.Min(cohort.Headcount, losses);
                        cohort.Headcount -= toDeduct;
                        break;
                    }
                }
            }
        }

        private static void ApplyArmyFatigue(List<MilitaryFormation> formations, float amount)
        {
            if (formations == null) return;
            for (int i = 0; i < formations.Count; i++)
            {
                formations[i].ApplyBattleFatigue(amount);
            }
        }

        private static float CalculateAverageMorale(List<MilitaryFormation> formations)
        {
            if (formations == null || formations.Count == 0) return 0f;
            float sum = 0f;
            int count = 0;
            for (int i = 0; i < formations.Count; i++)
            {
                if (formations[i].TotalHeadcount > 0)
                {
                    sum += formations[i].Morale;
                    count++;
                }
            }
            return count > 0 ? (float)Math.Round(sum / count, 3) : 0f;
        }

        private static uint CalculateTotalManpower(List<MilitaryFormation> formations)
        {
            if (formations == null || formations.Count == 0) return 0;
            uint total = 0;
            for (int i = 0; i < formations.Count; i++)
            {
                total += formations[i].TotalHeadcount;
            }
            return total;
        }
    }
}
