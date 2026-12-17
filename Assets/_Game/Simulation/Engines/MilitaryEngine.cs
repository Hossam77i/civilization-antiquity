using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Random;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.International.Research;
using Game.Science.Problems;
using Game.Simulation.Chronicle;
using Game.Simulation.Military;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Engines
{
    /// <summary>
    /// Master Military Command, Logistics & Warfare Engine.
    /// Governs:
    /// 1. Hierarchical command trees and officer assignments.
    /// 2. Weekly formation drills and officer skill development.
    /// 3. Weekly logistical supply lines, rations/water consumption, and attrition.
    /// 4. Monthly armament procurement from municipal markets.
    /// 5. Military academies, doctrine instruction, and annual officer commissioning.
    /// 6. Multi-round causal battlefield simulation with terrain friction and research problem feedback.
    /// Free of steady-state heap allocations.
    /// </summary>
    public sealed class MilitaryEngine
    {
        private readonly Dictionary<uint, MilitaryOfficer> _officers = new(32);
        private readonly Dictionary<uint, MilitaryCommandNode> _commandNodes = new(32);
        private readonly Dictionary<uint, MilitaryAcademy> _academies = new(16);
        private readonly Dictionary<uint, MilitarySupplyDepot> _supplyDepots = new(16);
        private readonly List<TacticalBattle> _activeBattles = new(8);
        private readonly List<TacticalBattle> _concludedBattles = new(16);

        public IReadOnlyDictionary<uint, MilitaryOfficer> Officers => _officers;
        public IReadOnlyDictionary<uint, MilitaryCommandNode> CommandNodes => _commandNodes;
        public IReadOnlyDictionary<uint, MilitaryAcademy> Academies => _academies;
        public IReadOnlyDictionary<uint, MilitarySupplyDepot> SupplyDepots => _supplyDepots;
        public IReadOnlyList<TacticalBattle> ActiveBattles => _activeBattles;
        public IReadOnlyList<TacticalBattle> ConcludedBattles => _concludedBattles;

        public uint NextOfficerId { get; set; } = 1;
        public uint NextCommandNodeId { get; set; } = 1;
        public uint NextDepotId { get; set; } = 1;
        public uint NextAcademyId { get; set; } = 1;
        public uint NextBattleId { get; set; } = 1;

        #region Registration & Lookups

        public void RegisterOfficer(MilitaryOfficer officer)
        {
            if (officer == null) throw new ArgumentNullException(nameof(officer));
            _officers[officer.OfficerId] = officer;
            if (officer.OfficerId >= NextOfficerId) NextOfficerId = officer.OfficerId + 1;
        }

        public bool TryGetOfficer(uint id, out MilitaryOfficer officer) => _officers.TryGetValue(id, out officer);

        public MilitaryOfficer GetOfficer(uint id) => _officers.TryGetValue(id, out var o) ? o : null;

        public void RegisterCommandNode(MilitaryCommandNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            _commandNodes[node.CommandNodeId] = node;
            if (node.CommandNodeId >= NextCommandNodeId) NextCommandNodeId = node.CommandNodeId + 1;
        }

        public bool TryGetCommandNode(uint id, out MilitaryCommandNode node) => _commandNodes.TryGetValue(id, out node);

        public MilitaryCommandNode GetCommandNode(uint id) => _commandNodes.TryGetValue(id, out var n) ? n : null;

        public void RegisterAcademy(MilitaryAcademy academy)
        {
            if (academy == null) throw new ArgumentNullException(nameof(academy));
            _academies[academy.AcademyId] = academy;
            if (academy.AcademyId >= NextAcademyId) NextAcademyId = academy.AcademyId + 1;
        }

        public bool TryGetAcademy(uint id, out MilitaryAcademy academy) => _academies.TryGetValue(id, out academy);

        public MilitaryAcademy GetAcademy(uint id) => _academies.TryGetValue(id, out var a) ? a : null;

        public void RegisterSupplyDepot(MilitarySupplyDepot depot)
        {
            if (depot == null) throw new ArgumentNullException(nameof(depot));
            _supplyDepots[depot.DepotId] = depot;
            if (depot.DepotId >= NextDepotId) NextDepotId = depot.DepotId + 1;
        }

        public bool TryGetSupplyDepot(uint id, out MilitarySupplyDepot depot) => _supplyDepots.TryGetValue(id, out depot);

        public MilitarySupplyDepot GetSupplyDepot(uint id) => _supplyDepots.TryGetValue(id, out var d) ? d : null;

        public void InitiateBattle(TacticalBattle battle)
        {
            if (battle == null) throw new ArgumentNullException(nameof(battle));
            if (!_activeBattles.Contains(battle))
            {
                _activeBattles.Add(battle);
            }
            if (battle.BattleId >= NextBattleId) NextBattleId = battle.BattleId + 1;
        }

        public void ClearAll()
        {
            _officers.Clear();
            _commandNodes.Clear();
            _academies.Clear();
            _supplyDepots.Clear();
            _activeBattles.Clear();
            _concludedBattles.Clear();
            NextOfficerId = 1;
            NextCommandNodeId = 1;
            NextDepotId = 1;
            NextAcademyId = 1;
            NextBattleId = 1;
        }

        #endregion

        #region Weekly Drills & Logistics

        public void ExecuteWeeklyDrills(IList<MilitaryFormation> formations, IReadOnlyList<TechnologyState> technologies = null)
        {
            if (formations == null) return;

            for (int i = 0; i < formations.Count; i++)
            {
                var f = formations[i];
                f.ExecuteWeeklyDrill();
                if (technologies != null)
                {
                    f.TechnologyCombatBonus = TechnologyEffectHelper.GetMilitaryReadinessBonus(technologies, f.KingdomId);
                }

                // If formation has assigned officer, officer gains drill experience
                if (f.AssignedCommandNodeId > 0 && _commandNodes.TryGetValue(f.AssignedCommandNodeId, out var node))
                {
                    if (node.AppointedOfficerId > 0 && _officers.TryGetValue(node.AppointedOfficerId, out var officer))
                    {
                        officer.GainDrillExperience(0.10f);
                        f.OfficerSkillFactor = officer.CalculateCompositeOfficerFactor();
                    }
                }
            }
        }

        public void ExecuteWeeklyLogistics(
            IList<MilitaryFormation> formations,
            IDictionary<uint, SettlementState> settlements,
            IDictionary<uint, MarketState> markets,
            IDictionary<uint, PolityState> polities,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null)
        {
            if (formations == null) return;

            for (int i = 0; i < formations.Count; i++)
            {
                var f = formations[i];
                if (f.TotalHeadcount == 0 || f.Supply == null) continue;

                // Step 7 days of consumption
                f.Supply.StepDays(7);

                // Requisition replenishment if rations or water fall below 7 days
                if (f.Supply.RationsDaysRemaining < 7f || f.Supply.WaterDaysRemaining < 4f)
                {
                    // 1. Try local Supply Depot first
                    MilitarySupplyDepot targetDepot = FindNearestDepot(f.KingdomId, f.SettlementId);
                    if (targetDepot != null && targetDepot.TryRequisition(14f * (f.TotalHeadcount / 100f), 7f * (f.TotalHeadcount / 100f), 200, out float rationsSupplied, out float waterSupplied, out uint ammoSupplied))
                    {
                        float rationsDaysGained = rationsSupplied / Math.Max(1f, (f.TotalHeadcount / 100f));
                        float waterDaysGained = waterSupplied / Math.Max(1f, (f.TotalHeadcount / 100f));
                        f.Supply.Replenish(rationsDaysGained, waterDaysGained, ammoSupplied);
                    }
                    // 2. If garrisoned in a settlement, garrison barracks maintain baseline provisions
                    else if (f.SettlementId > 0 && settlements != null && settlements.ContainsKey(f.SettlementId))
                    {
                        f.Supply.Replenish(14f, 7f, 50);
                    }
                    // 3. Otherwise field expedition attempts emergency requisition from settlement market if affordable
                    else if (settlements != null && settlements.TryGetValue(f.SettlementId, out var settlement)
                        && markets != null && markets.TryGetValue(settlement.AssociatedMarketId, out var market)
                        && polities != null && polities.TryGetValue(f.KingdomId, out var polity))
                    {
                        if (market.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec) && grainRec.CurrentStock >= 5f)
                        {
                            float cost = grainRec.LastSpotPrice * 5f;
                            if (polity.TreasurySilverDeben >= cost)
                            {
                                polity.TreasurySilverDeben -= cost;
                                grainRec.CurrentStock -= 5f;
                                market.UpdateRecord(grainRec);
                                f.Supply.Replenish(14f, 7f, 100);
                            }
                        }
                    }
                }

                // If starving or dehydrated, inflict attrition casualties and morale loss
                if (f.Supply.IsStarving || f.Supply.IsDehydrated)
                {
                    uint attritionLosses = (uint)Math.Clamp((int)(f.TotalHeadcount * 0.05f), 1, 50);
                    f.ApplyCasualties(attritionLosses);
                    f.Morale = Math.Max(0.10f, f.Morale - 0.10f);

                    // Sync attrition casualties to demographic cohort
                    if (settlements != null && settlements.TryGetValue(f.SettlementId, out var settlement) && settlement.Cohorts != null)
                    {
                        for (int c = 0; c < settlement.Cohorts.Count; c++)
                        {
                            var cohort = settlement.Cohorts[c];
                            if (cohort.AffiliatedFormationId == f.FormationId && cohort.Headcount > 0)
                            {
                                uint deduct = Math.Min(cohort.Headcount, attritionLosses);
                                cohort.Headcount -= deduct;
                                break;
                            }
                        }
                    }

                    chronicle?.RecordEvent(
                        0,
                        InternationalEventType.MilitarySupplyShortage,
                        f.KingdomId,
                        f.KingdomId,
                        (ushort)f.SettlementId,
                        currentDate,
                        2,
                        $"{f.Name} suffers logistical starvation! {attritionLosses} soldiers succumb to supply deficit.");
                }
            }
        }

        private MilitarySupplyDepot FindNearestDepot(uint kingdomId, uint settlementId)
        {
            // First check for a depot in the exact same settlement
            foreach (var kvp in _supplyDepots)
            {
                var depot = kvp.Value;
                if (depot.KingdomId == kingdomId && depot.SettlementId == settlementId && depot.RationsStock > 10f)
                {
                    return depot;
                }
            }

            // Fallback to any depot in the kingdom
            foreach (var kvp in _supplyDepots)
            {
                var depot = kvp.Value;
                if (depot.KingdomId == kingdomId && depot.RationsStock > 10f)
                {
                    return depot;
                }
            }

            return null;
        }

        #endregion

        #region Monthly Procurement & Academies

        public int ExecuteMonthlyArmamentProcurement(
            IList<MilitaryFormation> formations,
            IDictionary<uint, SettlementState> settlements,
            IDictionary<uint, MarketState> markets,
            IDictionary<uint, PolityState> polities,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null,
            CommodityType weaponCommodity = CommodityType.BronzeIngot)
        {
            if (formations == null || settlements == null || markets == null || polities == null) return 0;

            int totalWeaponsProcured = 0;

            for (int i = 0; i < formations.Count; i++)
            {
                var formation = formations[i];
                uint totalHeadcount = formation.TotalHeadcount;
                if (formation.EquippedWeaponsCount >= totalHeadcount) continue;

                uint needed = totalHeadcount - formation.EquippedWeaponsCount;

                if (!settlements.TryGetValue(formation.SettlementId, out var settlement)) continue;
                if (!polities.TryGetValue(formation.KingdomId, out var polity)) continue;
                if (!markets.TryGetValue(settlement.AssociatedMarketId, out var market)) continue;

                // Check for BronzeWeapons first, then fallback to BronzeIngot
                CommodityType targetCommodity = weaponCommodity;
                if (!market.TryGetRecord(targetCommodity, out var weaponRec) || weaponRec.CurrentStock <= 0f)
                {
                    if (market.TryGetRecord(CommodityType.BronzeWeapons, out var bwRec) && bwRec.CurrentStock > 0f)
                    {
                        targetCommodity = CommodityType.BronzeWeapons;
                        weaponRec = bwRec;
                    }
                    else if (market.TryGetRecord(CommodityType.BronzeIngot, out var biRec) && biRec.CurrentStock > 0f)
                    {
                        targetCommodity = CommodityType.BronzeIngot;
                        weaponRec = biRec;
                    }
                    else
                    {
                        continue; // No weapon armaments available in local market
                    }
                }

                float unitPrice = Math.Max(0.5f, weaponRec.LastSpotPrice);
                uint affordableFromTreasury = (uint)Math.Max(0, (int)(polity.TreasurySilverDeben / unitPrice));
                uint availableFromStock = (uint)Math.Max(0, (int)weaponRec.CurrentStock);

                uint toProcure = Math.Min(needed, Math.Min(affordableFromTreasury, availableFromStock));
                if (toProcure == 0) continue;

                float totalCost = toProcure * unitPrice;
                polity.TreasurySilverDeben -= totalCost;
                weaponRec.CurrentStock -= toProcure;
                weaponRec.DailyDemand += (toProcure / 30f);
                market.UpdateRecord(weaponRec);

                formation.EquippedWeaponsCount += toProcure;
                totalWeaponsProcured += (int)toProcure;

                chronicle?.RecordEvent(0, InternationalEventType.MilitaryProcurementExecuted, polity.KingdomId, polity.KingdomId, settlement.TerritoryId, currentDate, 2,
                    $"{formation.Name} requisitions {toProcure} bronze armaments from {market.Name} for {Math.Round(totalCost, 1)} Deben.");
            }

            return totalWeaponsProcured;
        }

        public void ExecuteMonthlyAcademyTraining(
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null)
        {
            // Graduation occurs once every 12 months (e.g. Month 12)
            if (currentDate.Month != 12) return;

            foreach (var kvp in _academies)
            {
                var academy = kvp.Value;
                uint nextId = NextOfficerId;
                var graduates = academy.StepAnnualGraduation(ref nextId, currentDate, chronicle);
                NextOfficerId = nextId;

                for (int i = 0; i < graduates.Count; i++)
                {
                    RegisterOfficer(graduates[i]);
                }
            }
        }

        #endregion

        #region Tactical Battles Execution

        public void ExecuteActiveBattles(
            IRandomStream rng,
            SimulationChronicle chronicle = null,
            HistoricalDate currentDate = default,
            ProblemGenerationEngine problemEngine = null,
            ProblemQueue problemQueue = null,
            IDictionary<uint, SettlementState> settlements = null)
        {
            if (_activeBattles.Count == 0) return;

            for (int i = _activeBattles.Count - 1; i >= 0; i--)
            {
                var battle = _activeBattles[i];
                MilitaryOfficer attackerOfficer = battle.AttackerCommanderOfficerId > 0 ? GetOfficer(battle.AttackerCommanderOfficerId) : null;
                MilitaryOfficer defenderOfficer = battle.DefenderCommanderOfficerId > 0 ? GetOfficer(battle.DefenderCommanderOfficerId) : null;

                bool concluded = battle.StepTacticalRound(rng, chronicle, currentDate, attackerOfficer, defenderOfficer, problemEngine, problemQueue, settlements);
                if (concluded)
                {
                    _activeBattles.RemoveAt(i);
                    _concludedBattles.Add(battle);
                }
            }
        }

        #endregion
    }
}
