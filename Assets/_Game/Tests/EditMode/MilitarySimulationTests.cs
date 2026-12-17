using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Game.Core.Random;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Science.Problems;
using Game.Simulation.Chronicle;
using Game.Simulation.Engines;
using Game.Simulation.Military;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class MilitarySimulationTests
    {
        private SimulationWorld CreateWorld(ulong seed = 12345UL)
        {
            var world = BronzeAgeNileScenario.CreateDefault(seed);
            return world;
        }

        #region 1. Command Structure & Hierarchy Tests

        [Test]
        public void Test01_Officer_CreationAndMetrics()
        {
            var officer = new MilitaryOfficer(
                officerId: 10,
                kingdomId: 1,
                name: "Horemheb",
                rank: MilitaryCommandRank.CompanyCommander,
                tacticalAcumen: 1.20f,
                leadershipMorale: 1.10f,
                doctrineAptitude: 1.15f,
                doctrine: MilitaryDoctrineType.CombinedArms,
                academyPedigree: 5);

            Assert.That(officer.OfficerId, Is.EqualTo(10));
            Assert.That(officer.Rank, Is.EqualTo(MilitaryCommandRank.CompanyCommander));
            Assert.That(officer.TacticalAcumen, Is.EqualTo(1.20f));
            Assert.That(officer.LeadershipMorale, Is.EqualTo(1.10f));
            Assert.That(officer.DoctrineAptitude, Is.EqualTo(1.15f));
            Assert.That(officer.AcademyPedigree, Is.EqualTo(5));

            officer.Promote(MilitaryCommandRank.RegimentCommander);
            Assert.That(officer.Rank, Is.EqualTo(MilitaryCommandRank.RegimentCommander));
            Assert.That(officer.LeadershipMorale, Is.GreaterThan(1.10f));
        }

        [Test]
        public void Test02_Officer_BattleExperienceProgression()
        {
            var officer = new MilitaryOfficer(1, 1, "Ptehhotep", MilitaryCommandRank.DivisionCommander, 1.0f, 1.0f, 1.0f);

            // Victory increases acumen and morale
            officer.RecordBattleOutcome(victory: true, casualties: 50, enemyCasualties: 200);
            Assert.That(officer.BattlesFought, Is.EqualTo(1));
            Assert.That(officer.VictoriesCount, Is.EqualTo(1));
            Assert.That(officer.CasualtiesSustained, Is.EqualTo(50));
            Assert.That(officer.TacticalAcumen, Is.GreaterThan(1.0f));
            Assert.That(officer.LeadershipMorale, Is.GreaterThan(1.0f));

            // Defeat tempers acumen but drops morale slightly
            float acumenBefore = officer.TacticalAcumen;
            officer.RecordBattleOutcome(victory: false, casualties: 150, enemyCasualties: 80);
            Assert.That(officer.BattlesFought, Is.EqualTo(2));
            Assert.That(officer.VictoriesCount, Is.EqualTo(1));
            Assert.That(officer.TacticalAcumen, Is.GreaterThan(acumenBefore));
        }

        [Test]
        public void Test03_CommandNode_RecursiveTreeHierarchy()
        {
            var supreme = new MilitaryCommandNode(1, 1, parentNodeId: 0, MilitaryCommandRank.SupremeCommander);
            var armyCenter = new MilitaryCommandNode(2, 1, parentNodeId: 1, MilitaryCommandRank.ArmyCommander);
            var regiment1 = new MilitaryCommandNode(3, 1, parentNodeId: 2, MilitaryCommandRank.RegimentCommander);
            var regiment2 = new MilitaryCommandNode(4, 1, parentNodeId: 2, MilitaryCommandRank.RegimentCommander);

            supreme.AddSubordinate(2);
            armyCenter.AddSubordinate(3);
            armyCenter.AddSubordinate(4);

            Assert.That(supreme.SubordinateNodeIds.Count, Is.EqualTo(1));
            Assert.That(supreme.SubordinateNodeIds[0], Is.EqualTo(2));
            Assert.That(armyCenter.ParentNodeId, Is.EqualTo(1));
            Assert.That(armyCenter.SubordinateNodeIds.Count, Is.EqualTo(2));
            Assert.That(regiment1.ParentNodeId, Is.EqualTo(2));
        }

        [Test]
        public void Test04_CommandNode_SpanOfControlOverloadPenalty()
        {
            // Capacity of 3 subordinates
            var node = new MilitaryCommandNode(1, 1, 0, MilitaryCommandRank.CorpsCommander, appointedOfficerId: 10, commandSpanCapacity: 3);
            var officer = new MilitaryOfficer(10, 1, "General", MilitaryCommandRank.CorpsCommander, 1.5f, 1.5f, 1.5f);

            node.AddSubordinate(2);
            node.AddSubordinate(3);
            node.AddSubordinate(4);
            Assert.That(node.IsOverloaded, Is.False);
            float normalEfficiency = node.CalculateCommandEfficiency(officer);

            // Adding 4th and 5th subordinates exceeds capacity
            node.AddSubordinate(5);
            node.AddSubordinate(6);
            Assert.That(node.IsOverloaded, Is.True);
            Assert.That(node.SpanOverloadCount, Is.EqualTo(2));

            float overloadedEfficiency = node.CalculateCommandEfficiency(officer);
            Assert.That(overloadedEfficiency, Is.LessThan(normalEfficiency));
        }

        [Test]
        public void Test05_CommandNode_CommunicationDegradation()
        {
            var node = new MilitaryCommandNode(1, 1, 0, MilitaryCommandRank.ArmyCommander, appointedOfficerId: 1, commandSpanCapacity: 4);
            var officer = new MilitaryOfficer(1, 1, "Marshal", MilitaryCommandRank.ArmyCommander, 1.4f, 1.4f, 1.4f);

            node.CommunicationLineIntegrity = 1.0f;
            float fullComms = node.CalculateCommandEfficiency(officer);

            node.CommunicationLineIntegrity = 0.20f;
            float disruptedComms = node.CalculateCommandEfficiency(officer);

            Assert.That(disruptedComms, Is.LessThan(fullComms));
        }

        [Test]
        public void Test06_CommandNode_VacantCommandPenalty()
        {
            var node = new MilitaryCommandNode(1, 1, 0, MilitaryCommandRank.DivisionCommander, appointedOfficerId: 0);
            float unledEfficiency = node.CalculateCommandEfficiency(null);

            var officer = new MilitaryOfficer(5, 1, "Competent", MilitaryCommandRank.DivisionCommander, 1.2f, 1.2f, 1.2f);
            node.AppointedOfficerId = 5;
            float ledEfficiency = node.CalculateCommandEfficiency(officer);

            Assert.That(unledEfficiency, Is.LessThan(ledEfficiency));
        }

        #endregion

        #region 2. Military Formations, Drills & Combat Power

        [Test]
        public void Test07_Formation_BranchAndProperties()
        {
            var inf = new MilitaryFormation(1, 1, 1, "Spear Cohort", FormationType.SpearmenInfantry, 50, 100, 20);
            var arch = new MilitaryFormation(2, 1, 1, "Bow Cohort", FormationType.ArcherSkirmishers, 30, 80, 10);
            var chariots = new MilitaryFormation(3, 1, 1, "Chariot Wing", FormationType.ChariotBrigade, 20, 60, 20);

            Assert.That(inf.Branch, Is.EqualTo(MilitaryBranch.Infantry));
            Assert.That(arch.Branch, Is.EqualTo(MilitaryBranch.Archers));
            Assert.That(chariots.Branch, Is.EqualTo(MilitaryBranch.Chariotry));

            Assert.That(inf.Morale, Is.EqualTo(0.85f));
            Assert.That(inf.Cohesion, Is.EqualTo(0.90f));
            Assert.That(inf.Fatigue, Is.EqualTo(0.05f));
            Assert.That(inf.Supply, Is.Not.Null);
        }

        [Test]
        public void Test08_Formation_WeeklyDrillPromotesRecruits()
        {
            var f = new MilitaryFormation(1, 1, 1, "Test Formation", FormationType.SpearmenInfantry, recruits: 100, trainedSoldiers: 0, veterans: 0, officerSkill: 1.5f);
            f.EquippedWeaponsCount = 100;

            f.ExecuteWeeklyDrill();

            Assert.That(f.RecruitsCount, Is.LessThan(100));
            Assert.That(f.TrainedSoldiersCount, Is.GreaterThan(0));
            Assert.That(f.TotalHeadcount, Is.EqualTo(100)); // Conservation of manpower
        }

        [Test]
        public void Test09_Formation_CombatPowerComposition()
        {
            var unarmed = new MilitaryFormation(1, 1, 1, "Unarmed", FormationType.SpearmenInfantry, 0, 100, 0, 1.0f);
            unarmed.EquippedWeaponsCount = 0;
            float unarmedPower = unarmed.CalculateEffectiveCombatPower();

            var armed = new MilitaryFormation(2, 1, 1, "Armed", FormationType.SpearmenInfantry, 0, 100, 0, 1.0f);
            armed.EquippedWeaponsCount = 100;
            float armedPower = armed.CalculateEffectiveCombatPower();

            var veterans = new MilitaryFormation(3, 1, 1, "Veterans", FormationType.SpearmenInfantry, 0, 0, 100, 1.0f);
            veterans.EquippedWeaponsCount = 100;
            float vetPower = veterans.CalculateEffectiveCombatPower();

            Assert.That(armedPower, Is.GreaterThan(unarmedPower * 2));
            Assert.That(vetPower, Is.GreaterThan(armedPower * 1.5f));
        }

        [Test]
        public void Test10_Formation_ChariotryCombatMultiplier()
        {
            var chariotsNoCarts = new MilitaryFormation(1, 1, 1, "Charioteers on Foot", FormationType.ChariotBrigade, 0, 100, 0);
            chariotsNoCarts.EquippedWeaponsCount = 100;
            chariotsNoCarts.EquippedChariotsCount = 0;
            float powerWithoutVehicles = chariotsNoCarts.CalculateEffectiveCombatPower();

            var chariotsMounted = new MilitaryFormation(2, 1, 1, "Royal Charioteers", FormationType.ChariotBrigade, 0, 100, 0);
            chariotsMounted.EquippedWeaponsCount = 100;
            chariotsMounted.EquippedChariotsCount = 50; // 50 two-man chariots for 100 men
            float powerMounted = chariotsMounted.CalculateEffectiveCombatPower();

            Assert.That(powerMounted, Is.GreaterThan(powerWithoutVehicles * 1.3f));
        }

        [Test]
        public void Test11_Formation_CausalCasualtyAbsorption()
        {
            var f = new MilitaryFormation(1, 1, 1, "Phalanx", FormationType.SpearmenInfantry, recruits: 40, trainedSoldiers: 60, veterans: 20);
            f.EquippedWeaponsCount = 120;

            // Apply 50 casualties -> absorbs all 40 recruits, then 10 trained soldiers
            uint actualLosses = f.ApplyCasualties(50);

            Assert.That(actualLosses, Is.EqualTo(50));
            Assert.That(f.RecruitsCount, Is.EqualTo(0));
            Assert.That(f.TrainedSoldiersCount, Is.EqualTo(50));
            Assert.That(f.VeteransCount, Is.EqualTo(20)); // Veterans spared
            Assert.That(f.TotalHeadcount, Is.EqualTo(70));
            Assert.That(f.CasualtiesHistory, Is.EqualTo(50));
            Assert.That(f.Morale, Is.LessThan(0.85f));
            Assert.That(f.Cohesion, Is.LessThan(0.90f));
        }

        [Test]
        public void Test12_Formation_FatigueAndRestRecovery()
        {
            var f = new MilitaryFormation(1, 1, 1, "Cohort", FormationType.SpearmenInfantry, 0, 100, 0);
            f.ApplyBattleFatigue(0.60f);
            Assert.That(f.Fatigue, Is.EqualTo(0.65f));

            f.RestAndReplenish(0.40f);
            Assert.That(f.Fatigue, Is.EqualTo(0.25f));
        }

        #endregion

        #region 3. Logistics & Supply Depots

        [Test]
        public void Test13_SupplyDepot_DepositAndRequisition()
        {
            var depot = new MilitarySupplyDepot(1, 1, 1, "Thebes Citadel Depot", rationsStock: 1000f, waterStock: 500f, weaponsStock: 100, ammunitionStock: 2000, maxCapacity: 5000f);

            depot.DepositRations(500f);
            Assert.That(depot.RationsStock, Is.EqualTo(1500f));

            bool success = depot.TryRequisition(300f, 100f, 500, out float rOut, out float wOut, out uint aOut);
            Assert.That(success, Is.True);
            Assert.That(rOut, Is.EqualTo(300f));
            Assert.That(wOut, Is.EqualTo(100f));
            Assert.That(aOut, Is.EqualTo(500));
            Assert.That(depot.RationsStock, Is.EqualTo(1200f));
        }

        [Test]
        public void Test14_FormationSupply_ConsumptionAndReplenishment()
        {
            var supply = new MilitarySupplyStatus(rationsDays: 14f, waterDays: 7f, munitions: 1000);

            supply.StepDays(7);
            Assert.That(supply.RationsDaysRemaining, Is.EqualTo(7f));
            Assert.That(supply.WaterDaysRemaining, Is.EqualTo(0f));
            Assert.That(supply.IsDehydrated, Is.True);

            supply.Replenish(rationsDays: 10f, waterDays: 14f, munitions: 500);
            Assert.That(supply.WaterDaysRemaining, Is.EqualTo(14f));
            Assert.That(supply.IsDehydrated, Is.False);
        }

        [Test]
        public void Test15_Logistics_GarrisonProvisioning()
        {
            var engine = new MilitaryEngine();
            var formations = new List<MilitaryFormation>
            {
                new MilitaryFormation(1, 1, 1, "Garrison Guard", FormationType.SpearmenInfantry, 0, 100, 0)
            };
            formations[0].Supply.RationsDaysRemaining = 3f; // Low

            var settlements = new Dictionary<uint, SettlementState>
            {
                { 1, new SettlementState(1, 1, 1, "Thebes", 1) }
            };

            engine.ExecuteWeeklyLogistics(formations, settlements, null, null, new HistoricalDate(-1500, 1, 7));

            // Garrison automatically replenished
            Assert.That(formations[0].Supply.RationsDaysRemaining, Is.GreaterThan(10f));
            Assert.That(formations[0].Supply.IsStarving, Is.False);
        }

        [Test]
        public void Test16_Logistics_SupplyShortageInflictsAttrition()
        {
            var engine = new MilitaryEngine();
            var formations = new List<MilitaryFormation>
            {
                new MilitaryFormation(1, 1, settlementId: 999, "Expedition in Desert", FormationType.SpearmenInfantry, recruits: 50, trainedSoldiers: 50, veterans: 0)
            };
            formations[0].Supply.RationsDaysRemaining = 0f;
            formations[0].Supply.WaterDaysRemaining = 0f;

            var chronicle = new SimulationChronicle();
            engine.ExecuteWeeklyLogistics(formations, new Dictionary<uint, SettlementState>(), null, null, new HistoricalDate(-1500, 1, 7), chronicle);

            // Suffer starvation attrition casualties
            Assert.That(formations[0].TotalHeadcount, Is.LessThan(100));
            Assert.That(formations[0].Morale, Is.LessThan(0.85f));
            Assert.That(chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.MilitarySupplyShortage), Is.True);
        }

        [Test]
        public void Test17_Logistics_DepotReplenishmentPriority()
        {
            var engine = new MilitaryEngine();
            var depot = new MilitarySupplyDepot(1, kingdomId: 1, settlementId: 1, "Central Granary", rationsStock: 500f, waterStock: 500f);
            engine.RegisterSupplyDepot(depot);

            var f = new MilitaryFormation(1, 1, 1, "Spear Division", FormationType.SpearmenInfantry, 0, 100, 0);
            f.Supply.RationsDaysRemaining = 2f;
            f.Supply.WaterDaysRemaining = 2f;

            var formations = new List<MilitaryFormation> { f };
            var settlements = new Dictionary<uint, SettlementState> { { 1, new SettlementState(1, 1, 1, "Thebes", 1) } };

            engine.ExecuteWeeklyLogistics(formations, settlements, null, null, new HistoricalDate(-1500, 1, 7));

            Assert.That(f.Supply.RationsDaysRemaining, Is.GreaterThan(10f));
            Assert.That(depot.RationsStock, Is.LessThan(500f)); // Drawn from depot
        }

        #endregion

        #region 4. Academies & Doctrine

        [Test]
        public void Test18_Academy_EnrollmentAndCurriculum()
        {
            var academy = new MilitaryAcademy(1, 1, 1, "Thebes War College", MilitaryDoctrineType.CombinedArms, cadets: 60, graduationRate: 12, facultyAcumen: 1.4f, curriculumQuality: 1.3f);

            Assert.That(academy.AcademyId, Is.EqualTo(1));
            Assert.That(academy.FocusDoctrine, Is.EqualTo(MilitaryDoctrineType.CombinedArms));
            Assert.That(academy.CadetsEnrolled, Is.EqualTo(60));

            academy.EnrollCadets(20);
            Assert.That(academy.CadetsEnrolled, Is.EqualTo(80));
        }

        [Test]
        public void Test19_Academy_KnowledgeUpgradesCurriculum()
        {
            var academy = new MilitaryAcademy(1, 1, 1, "War College", facultyAcumen: 1.0f, curriculumQuality: 1.0f);

            academy.UpgradeCurriculumWithKnowledge(1.5f);

            Assert.That(academy.CurriculumQuality, Is.GreaterThan(1.0f));
            Assert.That(academy.FacultyAcumen, Is.GreaterThan(1.0f));
        }

        [Test]
        public void Test20_Academy_AnnualGraduationCommissionsOfficers()
        {
            var academy = new MilitaryAcademy(1, 1, 1, "Royal Academy", MilitaryDoctrineType.ShockAssault, cadets: 30, graduationRate: 5);
            uint nextId = 100;
            var chronicle = new SimulationChronicle();

            var officers = academy.StepAnnualGraduation(ref nextId, new HistoricalDate(-1500, 12, 30), chronicle);

            Assert.That(officers.Count, Is.EqualTo(5));
            Assert.That(academy.CadetsEnrolled, Is.EqualTo(25));
            Assert.That(officers[0].PrimaryDoctrine, Is.EqualTo(MilitaryDoctrineType.ShockAssault));
            Assert.That(officers[0].AcademyPedigree, Is.EqualTo(1));
            Assert.That(chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.MilitaryAcademyGraduation), Is.True);
        }

        [Test]
        public void Test21_Doctrine_SynergyWithCommander()
        {
            var officerMatching = new MilitaryOfficer(1, 1, "General", MilitaryCommandRank.DivisionCommander, 1.2f, 1.2f, 1.2f, MilitaryDoctrineType.MobileEncirclement);
            var officerMismatched = new MilitaryOfficer(2, 1, "General", MilitaryCommandRank.DivisionCommander, 1.2f, 1.2f, 1.2f, MilitaryDoctrineType.AttritionWarfare);

            var plan = new BattlePlan(TacticalStance.Encirclement, doctrine: MilitaryDoctrineType.MobileEncirclement);

            Assert.That(officerMatching.PrimaryDoctrine, Is.EqualTo(plan.PreferredDoctrine));
            Assert.That(officerMismatched.PrimaryDoctrine, Is.Not.EqualTo(plan.PreferredDoctrine));
        }

        #endregion

        #region 5. Tactical Battles & 4-Tier Planning

        [Test]
        public void Test22_Battle_ScenarioTerrainModifiers()
        {
            var plains = new BattleScenario(BattleTerrainType.Plains);
            var forest = new BattleScenario(BattleTerrainType.DenseForest);
            var hills = new BattleScenario(BattleTerrainType.Hills, elevationAdvantage: 1.30f);

            float plainsChariot = plains.GetBranchEffectivenessMultiplier(MilitaryBranch.Chariotry, false);
            float forestChariot = forest.GetBranchEffectivenessMultiplier(MilitaryBranch.Chariotry, false);
            float hillArcherDefender = hills.GetBranchEffectivenessMultiplier(MilitaryBranch.Archers, true);

            Assert.That(plainsChariot, Is.GreaterThan(1.0f));
            Assert.That(forestChariot, Is.LessThan(0.50f));
            Assert.That(hillArcherDefender, Is.GreaterThan(1.20f));
        }

        [Test]
        public void Test23_Battle_WeatherModifiers()
        {
            var rain = new BattleScenario(BattleTerrainType.Plains, BattleWeather.HeavyRain);
            var sandstorm = new BattleScenario(BattleTerrainType.DesertSand, BattleWeather.Sandstorm);

            float rainArchers = rain.GetBranchEffectivenessMultiplier(MilitaryBranch.Archers, false);
            float sandArchers = sandstorm.GetBranchEffectivenessMultiplier(MilitaryBranch.Archers, false);

            Assert.That(rainArchers, Is.LessThan(0.80f));
            Assert.That(sandArchers, Is.LessThan(0.30f));
        }

        [Test]
        public void Test24_Battle_TacticalStances()
        {
            var frontal = new BattlePlan(TacticalStance.FrontalAssault);
            var defensive = new BattlePlan(TacticalStance.DefensiveStand);
            var feigned = new BattlePlan(TacticalStance.FeignedRetreat);

            Assert.That(frontal.GetStanceAttackingFactor(), Is.GreaterThan(1.20f));
            Assert.That(defensive.GetStanceDefendingFactor(), Is.GreaterThan(1.30f));
            Assert.That(feigned.GetStanceAttackingFactor(), Is.LessThan(0.80f));
        }

        [Test]
        public void Test25_Battle_PhasedProgression()
        {
            var battle = new TacticalBattle(1, 1, 2, 1);
            var att = new MilitaryFormation(1, 1, 1, "Attacker", FormationType.SpearmenInfantry, 0, 500, 0);
            att.EquippedWeaponsCount = 500;
            var def = new MilitaryFormation(2, 2, 1, "Defender", FormationType.SpearmenInfantry, 0, 500, 0);
            def.EquippedWeaponsCount = 500;

            battle.AddAttackerFormation(att);
            battle.AddDefenderFormation(def);

            var rng = new DeterministicRandom(RandomStreamId.Warfare, 42UL);

            battle.StepTacticalRound(rng);
            Assert.That(battle.CurrentRound, Is.EqualTo(1));
            Assert.That(battle.Phase, Is.EqualTo(EngagementPhase.Skirmish));

            battle.StepTacticalRound(rng);
            Assert.That(battle.CurrentRound, Is.EqualTo(2));
            Assert.That(battle.Phase, Is.EqualTo(EngagementPhase.Clash));
        }

        [Test]
        public void Test26_Battle_CasualtiesAndMoraleLoss()
        {
            var battle = new TacticalBattle(1, 1, 2, 1);
            var att = new MilitaryFormation(1, 1, 1, "Attacker", FormationType.SpearmenInfantry, recruits: 100, trainedSoldiers: 200, veterans: 50);
            att.EquippedWeaponsCount = 350;
            var def = new MilitaryFormation(2, 2, 1, "Defender", FormationType.SpearmenInfantry, recruits: 100, trainedSoldiers: 200, veterans: 50);
            def.EquippedWeaponsCount = 350;

            battle.AddAttackerFormation(att);
            battle.AddDefenderFormation(def);

            var rng = new DeterministicRandom(RandomStreamId.Warfare, 100UL);

            // Step 3 rounds
            for (int r = 0; r < 3; r++)
            {
                battle.StepTacticalRound(rng);
            }

            Assert.That(battle.TotalCasualtiesAttacker, Is.GreaterThan(0));
            Assert.That(battle.TotalCasualtiesDefender, Is.GreaterThan(0));
            Assert.That(att.Morale, Is.LessThan(0.85f));
            Assert.That(def.Morale, Is.LessThan(0.85f));
            Assert.That(battle.TotalWeaponsDamagedOrLost, Is.GreaterThan(0));
        }

        [Test]
        public void Test27_Battle_DecisiveVictoryOnEnemyRout()
        {
            var plan = new BattlePlan(TacticalStance.DefensiveStand, withdrawalThreshold: 0.10f); // Fight to the finish
            var battle = new TacticalBattle(1, 1, 2, 1, defenderPlan: plan);
            // Overwhelming attacker vs tiny defender
            var att = new MilitaryFormation(1, 1, 1, "Grand Army", FormationType.SpearmenInfantry, 0, 2000, 500);
            att.EquippedWeaponsCount = 2500;
            var def = new MilitaryFormation(2, 2, 1, "Small Guard", FormationType.SpearmenInfantry, 50, 0, 0);
            def.EquippedWeaponsCount = 50;
            def.Morale = 0.12f; // Shaken from prior engagement

            battle.AddAttackerFormation(att);
            battle.AddDefenderFormation(def);

            var rng = new DeterministicRandom(RandomStreamId.Warfare, 77UL);
            var chronicle = new SimulationChronicle();

            battle.StepTacticalRound(rng, chronicle, new HistoricalDate(-1500, 3, 1));

            Assert.That(battle.IsConcluded, Is.True);
            Assert.That(battle.Outcome, Is.EqualTo(BattleOutcome.DecisiveVictoryAttacker));
            Assert.That(chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.FormationRouted), Is.True);
        }

        [Test]
        public void Test28_Battle_OrderlyRetreatAtThreshold()
        {
            var plan = new BattlePlan(TacticalStance.FrontalAssault, withdrawalThreshold: 0.70f); // High retreat threshold
            var battle = new TacticalBattle(1, 1, 2, 1, attackerPlan: plan);

            var att = new MilitaryFormation(1, 1, 1, "Cautious Army", FormationType.SpearmenInfantry, 0, 100, 0);
            att.EquippedWeaponsCount = 100;
            att.Morale = 0.71f; // Already near threshold

            var def = new MilitaryFormation(2, 2, 1, "Firm Garrison", FormationType.SpearmenInfantry, 0, 500, 0);
            def.EquippedWeaponsCount = 500;

            battle.AddAttackerFormation(att);
            battle.AddDefenderFormation(def);

            var rng = new DeterministicRandom(RandomStreamId.Warfare, 999UL);
            while (!battle.IsConcluded && battle.CurrentRound < 5)
            {
                battle.StepTacticalRound(rng);
            }

            Assert.That(battle.IsConcluded, Is.True);
            Assert.That(battle.Outcome, Is.EqualTo(BattleOutcome.DecisiveVictoryDefender));
        }

        [Test]
        public void Test29_Battle_MutualStalemateAtMaxRounds()
        {
            // Even forces with 4 max rounds
            var battle = new TacticalBattle(1, 1, 2, 1, maxRounds: 4);

            var att = new MilitaryFormation(1, 1, 1, "Host A", FormationType.SpearmenInfantry, 0, 1000, 0);
            att.EquippedWeaponsCount = 1000;
            var def = new MilitaryFormation(2, 2, 1, "Host B", FormationType.SpearmenInfantry, 0, 1000, 0);
            def.EquippedWeaponsCount = 1000;

            battle.AddAttackerFormation(att);
            battle.AddDefenderFormation(def);

            var rng = new DeterministicRandom(RandomStreamId.Warfare, 123UL);
            for (int i = 0; i < 4; i++)
            {
                battle.StepTacticalRound(rng);
            }

            Assert.That(battle.IsConcluded, Is.True);
            Assert.That(battle.Outcome, Is.EqualTo(BattleOutcome.MutualStalemate));
        }

        [Test]
        public void Test30_Battle_ClosedLoopScienceProblemFeedback()
        {
            var world = CreateWorld();
            var battle = new TacticalBattle(10, 1, 2, 1);

            var att = new MilitaryFormation(1, 1, 1, "Chariot Shock Brigade", FormationType.ChariotBrigade, 0, 400, 0);
            att.EquippedWeaponsCount = 400;
            att.EquippedChariotsCount = 200;

            var def = new MilitaryFormation(2, 2, 1, "Iron Shield Wall", FormationType.SpearmenInfantry, 0, 400, 0);
            def.EquippedWeaponsCount = 400;

            battle.AddAttackerFormation(att);
            battle.AddDefenderFormation(def);

            var rng = new DeterministicRandom(RandomStreamId.Warfare, 888UL);

            // Step 4 rounds of intense clash with problem engine feedback
            for (int r = 0; r < 4; r++)
            {
                battle.StepTacticalRound(rng, world.Chronicle, world.Clock.CurrentDate, null, null, world.Science.ProblemGeneration, world.Science.ProblemQueue);
            }

            Assert.That(battle.TotalWeaponsDamagedOrLost, Is.GreaterThan(10));
            Assert.That(world.Science.ProblemQueue.Count, Is.GreaterThan(0), "Weapon wear in battle must generate research problem!");
            Assert.That(world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.WeaponWearProblemGenerated), Is.True);
        }

        #endregion

        #region 6. Full SimulationWorld Integration, Save/Load & Determinism

        [Test]
        public void Test31_World_WeeklySteppingDrillsAndLogistics()
        {
            var world = CreateWorld();
            var guard = world.Formations[0];
            uint initialTrained = guard.TrainedSoldiersCount;

            world.StepDays(7);

            Assert.That(guard.TrainedSoldiersCount, Is.GreaterThanOrEqualTo(initialTrained));
            Assert.That(guard.Supply.RationsDaysRemaining, Is.GreaterThan(0f));
        }

        [Test]
        public void Test32_World_MonthlyAcademyCommissionsOfficers()
        {
            var world = CreateWorld();
            var academy = new MilitaryAcademy(1, 1, 1, "Memphis War College", MilitaryDoctrineType.CombinedArms, cadets: 40, graduationRate: 10);
            world.RegisterMilitaryAcademy(academy);

            // Step 360 days (1 full year)
            world.StepDays(360);

            Assert.That(world.Military.Officers.Count, Is.GreaterThan(0));
            Assert.That(world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.MilitaryAcademyGraduation), Is.True);
        }

        [Test]
        public void Test33_World_ActiveBattleResolutionInWorld()
        {
            var world = CreateWorld();
            var battle = new TacticalBattle(1, 1, 2, 1, maxRounds: 6);

            var att = new MilitaryFormation(10, 1, 1, "Pharaoh's Vanguard", FormationType.SpearmenInfantry, 0, 300, 0);
            att.EquippedWeaponsCount = 300;
            var def = new MilitaryFormation(11, 2, 1, "Libyan Raiders", FormationType.SpearmenInfantry, 0, 100, 0);
            def.EquippedWeaponsCount = 100;

            battle.AddAttackerFormation(att);
            battle.AddDefenderFormation(def);

            world.InitiateBattle(battle);
            Assert.That(world.Military.ActiveBattles.Count, Is.EqualTo(1));

            // Step 6 weeks -> battle steps and concludes
            for (int w = 0; w < 6; w++)
            {
                world.StepDays(7);
            }

            Assert.That(world.Military.ActiveBattles.Count, Is.EqualTo(0));
            Assert.That(world.Military.ConcludedBattles.Count, Is.EqualTo(1));
            Assert.That(world.Military.ConcludedBattles[0].IsConcluded, Is.True);
        }

        [Test]
        public void Test34_SaveLoad_MilitaryStateInvariance()
        {
            var worldA = CreateWorld(9876UL);

            // Set up rich military state
            var officer = new MilitaryOfficer(1, 1, "General Senusret", MilitaryCommandRank.ArmyCommander, 1.4f, 1.3f, 1.2f, MilitaryDoctrineType.CombinedArms);
            worldA.RegisterMilitaryOfficer(officer);

            var commandNode = new MilitaryCommandNode(1, 1, 0, MilitaryCommandRank.ArmyCommander, appointedOfficerId: 1, commandSpanCapacity: 5);
            commandNode.AssignFormation(1);
            worldA.RegisterMilitaryCommandNode(commandNode);

            var academy = new MilitaryAcademy(1, 1, 1, "Thebes Citadel Academy", MilitaryDoctrineType.CombinedArms, cadets: 50, graduationRate: 8);
            worldA.RegisterMilitaryAcademy(academy);

            var depot = new MilitarySupplyDepot(1, 1, 1, "Aswan Fortress Depot", rationsStock: 8000f, waterStock: 4000f, weaponsStock: 500, ammunitionStock: 10000);
            worldA.RegisterMilitarySupplyDepot(depot);

            worldA.StepDays(28);

            // Export to save data
            var saveData = SaveLoadCoordinator.Save(worldA);

            // Restore in fresh world
            var worldB = CreateWorld(9876UL);
            SaveLoadCoordinator.Restore(worldB, saveData);

            // Assert exact equivalence
            Assert.That(worldB.Military.Officers.Count, Is.EqualTo(worldA.Military.Officers.Count));
            Assert.That(worldB.Military.CommandNodes.Count, Is.EqualTo(worldA.Military.CommandNodes.Count));
            Assert.That(worldB.Military.Academies.Count, Is.EqualTo(worldA.Military.Academies.Count));
            Assert.That(worldB.Military.SupplyDepots.Count, Is.EqualTo(worldA.Military.SupplyDepots.Count));

            var restoredOfficer = worldB.GetMilitaryOfficer(1);
            Assert.That(restoredOfficer.Name, Is.EqualTo("General Senusret"));
            Assert.That(restoredOfficer.Rank, Is.EqualTo(MilitaryCommandRank.ArmyCommander));
            Assert.That(restoredOfficer.TacticalAcumen, Is.EqualTo(officer.TacticalAcumen));

            var restoredNode = worldB.GetMilitaryCommandNode(1);
            Assert.That(restoredNode.AppointedOfficerId, Is.EqualTo(1));
            Assert.That(restoredNode.AssignedFormationIds[0], Is.EqualTo(1));

            var restoredDepot = worldB.GetMilitarySupplyDepot(1);
            Assert.That(restoredDepot.RationsStock, Is.EqualTo(depot.RationsStock));
            Assert.That(restoredDepot.WaterStock, Is.EqualTo(depot.WaterStock));
        }

        [Test]
        public void Test35_Determinism_IdenticalBattleReplay()
        {
            var worldA = CreateWorld(5555UL);
            var worldB = CreateWorld(5555UL);

            var battleA = new TacticalBattle(1, 1, 2, 1, maxRounds: 8);
            var attA = new MilitaryFormation(10, 1, 1, "Attacker", FormationType.SpearmenInfantry, 0, 500, 0);
            attA.EquippedWeaponsCount = 500;
            var defA = new MilitaryFormation(20, 2, 1, "Defender", FormationType.SpearmenInfantry, 0, 400, 0);
            defA.EquippedWeaponsCount = 400;
            battleA.AddAttackerFormation(attA);
            battleA.AddDefenderFormation(defA);
            worldA.InitiateBattle(battleA);

            var battleB = new TacticalBattle(1, 1, 2, 1, maxRounds: 8);
            var attB = new MilitaryFormation(10, 1, 1, "Attacker", FormationType.SpearmenInfantry, 0, 500, 0);
            attB.EquippedWeaponsCount = 500;
            var defB = new MilitaryFormation(20, 2, 1, "Defender", FormationType.SpearmenInfantry, 0, 400, 0);
            defB.EquippedWeaponsCount = 400;
            battleB.AddAttackerFormation(attB);
            battleB.AddDefenderFormation(defB);
            worldB.InitiateBattle(battleB);

            // Step both worlds 56 days
            worldA.StepDays(56);
            worldB.StepDays(56);

            var concludedA = worldA.Military.ConcludedBattles[0];
            var concludedB = worldB.Military.ConcludedBattles[0];

            Assert.That(concludedA.Outcome, Is.EqualTo(concludedB.Outcome));
            Assert.That(concludedA.TotalCasualtiesAttacker, Is.EqualTo(concludedB.TotalCasualtiesAttacker));
            Assert.That(concludedA.TotalCasualtiesDefender, Is.EqualTo(concludedB.TotalCasualtiesDefender));
            Assert.That(concludedA.TotalWeaponsDamagedOrLost, Is.EqualTo(concludedB.TotalWeaponsDamagedOrLost));
        }

        [Test]
        public void Test36_Performance_ZeroAllocationsInWeeklyStep()
        {
            var date = new HistoricalDate(-1250, 1, 1);
            var world = new SimulationWorld(777UL, date);
            var f = new MilitaryFormation(1, 1, 1, "Phalanx", FormationType.SpearmenInfantry, 0, 100, 0);
            f.EquippedWeaponsCount = 100;
            world.AddFormation(f);
            var depot = new MilitarySupplyDepot(1, 1, 1, "Depot", rationsStock: 1000f, waterStock: 1000f);
            world.RegisterMilitarySupplyDepot(depot);

            // Warm up 14 days (reaches Day 15, inside Month 1)
            world.StepDays(14);

            long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
            // Step 7 days (reaches Day 22, executes weekly military drills and logistics within steady state)
            world.StepDays(7);
            long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

            long allocated = afterAlloc - beforeAlloc;
            Assert.That(allocated, Is.EqualTo(0L), $"Steady-state weekly simulation step must produce zero heap allocations. Allocated: {allocated} bytes.");
        }

        [Test]
        public void Test37_CenturyScale_MilitarySimulationStability()
        {
            var world = CreateWorld(1111UL);
            var sw = Stopwatch.StartNew();

            // Run 100 years (36,000 days)
            for (int y = 0; y < 100; y++)
            {
                world.StepDays(360);
            }
            sw.Stop();

            Console.WriteLine($"[100-YEAR MILITARY COMPLETE] 36,000 days in {sw.ElapsedMilliseconds} ms ({36000000 / Math.Max(1, sw.ElapsedMilliseconds)} ticks/sec).");

            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1150));
            Assert.That(world.Formations[0].TotalHeadcount, Is.GreaterThan(0));
            Assert.That(world.Formations[0].TrainingReadiness, Is.GreaterThan(0.50f));
        }

        #endregion
    }
}
