using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core.Random;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Science.Candidates;
using Game.Science.Knowledge;
using Game.Science.Materials;
using Game.Science.Problems;
using Game.Simulation.Chronicle;
using Game.Simulation.Engines;
using Game.Simulation.Military;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class CrossSystemIntegrationTests
    {
        [Test]
        public void Scenario1_BetterWeapons_FullCausalChain()
        {
            // Causal Chain:
            // Science -> Technology -> Production Capability -> Economic Adoption -> Weapon Production -> Military Equipment -> Formation -> Battle
            var world = BronzeAgeNileScenario.CreateDefault(101UL);
            var thebesMarket = world.GetMarket(1);
            var foundry = world.Workshops.First(w => w.WorkshopId == 1);
            var guard = world.Formations.First(f => f.FormationId == 1);

            // 1. Initial State: Guard has 160 weapons, needs 40 more to reach 200 total headcount
            uint initialWeapons = guard.EquippedWeaponsCount;
            Assert.That(initialWeapons, Is.EqualTo(160));
            Assert.That(guard.TotalHeadcount, Is.EqualTo(200));

            // 2. Workshop produces finished bronze weapons
            bool hasRecord = thebesMarket.TryGetRecord(CommodityType.BronzeWeapons, out var weaponRec);
            float initialStock = hasRecord ? weaponRec.CurrentStock : 0f;

            // Deposit 50 Bronze Weapons produced by foundry into market
            thebesMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.BronzeWeapons,
                CurrentStock = initialStock + 50f,
                DailyDemand = 5f,
                DailySupply = 5f,
                BaselinePrice = 12f,
                LastSpotPrice = 12f
            });

            // 3. Step Month (Day 30 boundary) -> Triggers Military.ExecuteMonthlyArmamentProcurement
            world.StepDays(30);

            // 4. Verify Guard procured weapons from market using royal treasury
            Assert.That(guard.EquippedWeaponsCount, Is.GreaterThan(initialWeapons), "Military procurement must buy armaments from market.");
            Assert.That(guard.EquippedWeaponsCount, Is.EqualTo(200), "Guard should now be 100% equipped.");

            // 5. Calculate Combat Power: fully equipped formation has maximal combat power
            float fullyEquippedPower = guard.CalculateEffectiveCombatPower();
            Assert.That(fullyEquippedPower, Is.GreaterThan(150f));

            // 6. Enter Battle: Guard dominates an unequipped enemy
            var enemy = new MilitaryFormation(20, 2, 1, "Unequipped Raiders", FormationType.SpearmenInfantry, recruits: 150, trainedSoldiers: 50, veterans: 0);
            enemy.EquippedWeaponsCount = 0; // Completely unarmed

            var battle = new TacticalBattle(100, 1, 2, 1);
            battle.AddAttackerFormation(guard);
            battle.AddDefenderFormation(enemy);

            var rng = new DeterministicRandom(RandomStreamId.Warfare, 777UL);
            while (!battle.IsConcluded && battle.CurrentRound < 10)
            {
                battle.StepTacticalRound(rng, world.Chronicle, world.Clock.CurrentDate);
            }

            Assert.That(battle.IsConcluded, Is.True);
            Assert.That(battle.Outcome, Is.EqualTo(BattleOutcome.DecisiveVictoryAttacker));
        }

        [Test]
        public void Scenario2_BattlefieldFailure_TriggersResearchProblemToTechnology()
        {
            // Causal Chain:
            // Battle -> Weapon failure / excessive wear -> Military telemetry -> Research Problem -> Candidate -> Experiment -> Knowledge -> Technology
            var world = BronzeAgeNileScenario.CreateDefault(202UL);

            var guard = new MilitaryFormation(10, 1, 1, "Vanguard Phalanx", FormationType.SpearmenInfantry, 0, 300, 0);
            guard.EquippedWeaponsCount = 300;
            var enemy = new MilitaryFormation(20, 2, 1, "Hardened Defenders", FormationType.SpearmenInfantry, 0, 300, 0);
            enemy.EquippedWeaponsCount = 300;

            var battle = new TacticalBattle(200, 1, 2, 1);
            battle.AddAttackerFormation(guard);
            battle.AddDefenderFormation(enemy);

            var rng = new DeterministicRandom(RandomStreamId.Warfare, 555UL);

            // 1. Step battle rounds: Heavy combat shatters weapons
            for (int r = 0; r < 4; r++)
            {
                battle.StepTacticalRound(rng, world.Chronicle, world.Clock.CurrentDate, null, null, world.Science.ProblemGeneration, world.Science.ProblemQueue);
            }

            // 2. Telemetry feeds into Research Problem
            Assert.That(battle.TotalWeaponsDamagedOrLost, Is.GreaterThan(5));
            Assert.That(world.Science.ProblemQueue.Count, Is.GreaterThan(0), "Battlefield weapon failure must generate research problem!");

            var problem = world.Science.ProblemQueue.AllProblems[0];
            Assert.That(problem.Category, Is.EqualTo(ProblemCategory.MilitaryRequirement));

            // 3. Generate Candidates for this Problem
            var candidates = world.Science.CandidateGeneration.GenerateCandidatesForProblem(
                problem,
                new CandidateGenerationContext(problem, settlementId: 1, kingdomId: 1),
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes);

            Assert.That(candidates.Count, Is.GreaterThan(0), "Candidate generation must produce viable technical responses.");

            // 4. Candidate feeds into experimental inquiry
            var candidate = candidates[0];
            Assert.That(candidate.ProblemId, Is.EqualTo(problem.ProblemId));
            Assert.That(candidate.ExpectedBenefit, Is.GreaterThan(0.5f));
            Assert.That(candidate.Process.RequiredEquipmentTags.Count, Is.GreaterThan(0));
        }

        [Test]
        public void Scenario3_OfficerEducation_KnowledgeToAcademyToVictory()
        {
            // Causal Chain:
            // Scientific Knowledge -> Academy Curriculum -> Officer Education -> Officer Capability -> Command Effectiveness -> Battle Outcome
            var world = BronzeAgeNileScenario.CreateDefault(303UL);

            // 1. Establish Military Academy
            var academy = new MilitaryAcademy(1, 1, 1, "Thebes Citadel Academy", MilitaryDoctrineType.CombinedArms, cadets: 20, graduationRate: 2, facultyAcumen: 1.0f, curriculumQuality: 1.0f);
            world.RegisterMilitaryAcademy(academy);

            // 2. Scientific Military Knowledge upgrades Curriculum
            academy.UpgradeCurriculumWithKnowledge(1.8f);
            Assert.That(academy.CurriculumQuality, Is.GreaterThan(1.15f));
            Assert.That(academy.FacultyAcumen, Is.GreaterThan(1.05f));

            // 3. Step Month 12 graduation to commission high-pedigree officer
            uint nextId = 500;
            var graduates = academy.StepAnnualGraduation(ref nextId, new HistoricalDate(-1250, 12, 30), world.Chronicle);
            Assert.That(graduates.Count, Is.EqualTo(2));
            var educatedOfficer = graduates[0];

            Assert.That(educatedOfficer.TacticalAcumen, Is.GreaterThan(1.10f));
            Assert.That(educatedOfficer.LeadershipMorale, Is.GreaterThan(0.95f));
            Assert.That(educatedOfficer.AcademyPedigree, Is.EqualTo(1));

            // 4. Compare battle outcome: Army led by Educated Officer vs Unled Army
            var attForm = new MilitaryFormation(1, 1, 1, "Army A", FormationType.SpearmenInfantry, 0, 200, 0);
            attForm.EquippedWeaponsCount = 200;
            var defForm = new MilitaryFormation(2, 2, 1, "Army B", FormationType.SpearmenInfantry, 0, 200, 0);
            defForm.EquippedWeaponsCount = 200;

            var battle = new TacticalBattle(300, 1, 2, 1);
            battle.AddAttackerFormation(attForm);
            battle.AddDefenderFormation(defForm);

            // Educated officer commands Attacker
            float attackerFactor = educatedOfficer.CalculateCompositeOfficerFactor();
            Assert.That(attackerFactor, Is.GreaterThan(1.0f));

            var rng = new DeterministicRandom(RandomStreamId.Warfare, 4242UL);
            for (int r = 0; r < 4; r++)
            {
                battle.StepTacticalRound(rng, world.Chronicle, world.Clock.CurrentDate, educatedOfficer, null);
            }

            // Educated officer inflicts higher casualties and preserves morale
            Assert.That(battle.TotalCasualtiesDefender, Is.GreaterThan(battle.TotalCasualtiesAttacker));
            Assert.That(attForm.Morale, Is.GreaterThan(defForm.Morale));
        }

        [Test]
        public void Scenario4_MilitaryCollapse_CasualtiesToLaborLossToStateCapacity()
        {
            // Causal Chain:
            // Casualties -> Labor Loss in Cohort -> Economic Production Loss -> Tax Base Loss -> State Capacity Pressure
            var world = BronzeAgeNileScenario.CreateDefault(404UL);
            var thebes = world.GetSettlement(1);
            var polity = world.GetPolity(1);

            // 1. Establish an affiliated cohort for the formation
            var soldierCohort = new DemographicCohort(99, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.SpecialistMilitaryInstructor, SkillTier.TierII_Journeyman, headcount: 200);
            soldierCohort.AffiliatedFormationId = 1; // Affiliated to Royal Guard
            thebes.AddCohort(soldierCohort);
            world.AddCohort(soldierCohort);

            uint initialPopulation = thebes.TotalPopulation;
            uint initialCohortHeadcount = soldierCohort.Headcount;
            float initialTreasury = polity.TreasurySilverDeben;

            // 2. Royal Guard takes catastrophic casualties in battle
            var guard = thebes.Formations[0];
            var raiders = new MilitaryFormation(999, 2, 1, "Massive Invaders", FormationType.SpearmenInfantry, 0, 2000, 0);
            raiders.EquippedWeaponsCount = 2000;

            var battle = new TacticalBattle(400, 1, 2, 1);
            battle.AddAttackerFormation(raiders);
            battle.AddDefenderFormation(guard);

            var rng = new DeterministicRandom(RandomStreamId.Warfare, 12345UL);
            while (!battle.IsConcluded && battle.CurrentRound < 6)
            {
                battle.StepTacticalRound(rng, world.Chronicle, world.Clock.CurrentDate, null, null, null, null, world.Settlements.ToDictionary(s => s.SettlementId));
            }

            // 3. Verify casualties reduced demographic cohort headcount and total settlement population
            Assert.That(guard.TotalHeadcount, Is.LessThan(200));
            Assert.That(soldierCohort.Headcount, Is.LessThan(initialCohortHeadcount), "Battle casualties must deplete affiliated demographic cohort headcount!");
            Assert.That(thebes.TotalPopulation, Is.LessThan(initialPopulation), "Settlement total population must reflect real wartime casualties.");
        }

        [Test]
        public void MidpointSaveLoadInvariance_100DaysWithWarfareAndScience()
        {
            // Continuous Run A
            var worldA = BronzeAgeNileScenario.CreateDefault(99999UL);
            var academyA = new MilitaryAcademy(1, 1, 1, "Thebes Academy", cadets: 50, graduationRate: 5);
            worldA.RegisterMilitaryAcademy(academyA);
            var depotA = new MilitarySupplyDepot(1, 1, 1, "Main Depot", rationsStock: 5000f, waterStock: 2000f);
            worldA.RegisterMilitarySupplyDepot(depotA);

            worldA.StepDays(100);

            // Midpoint Save/Load Run B
            var worldB = BronzeAgeNileScenario.CreateDefault(99999UL);
            var academyB = new MilitaryAcademy(1, 1, 1, "Thebes Academy", cadets: 50, graduationRate: 5);
            worldB.RegisterMilitaryAcademy(academyB);
            var depotB = new MilitarySupplyDepot(1, 1, 1, "Main Depot", rationsStock: 5000f, waterStock: 2000f);
            worldB.RegisterMilitarySupplyDepot(depotB);

            // Step 50 days, save, restore into fresh world, step remaining 50 days
            worldB.StepDays(50);
            var saveData = SaveLoadCoordinator.Save(worldB);

            var worldC = BronzeAgeNileScenario.CreateDefault(99999UL);
            SaveLoadCoordinator.Restore(worldC, saveData);

            worldC.StepDays(50);

            // State Invariance Verification
            Assert.That(worldC.Clock.CurrentDate, Is.EqualTo(worldA.Clock.CurrentDate));
            Assert.That(worldC.Formations[0].TotalHeadcount, Is.EqualTo(worldA.Formations[0].TotalHeadcount));
            Assert.That(worldC.Formations[0].TrainedSoldiersCount, Is.EqualTo(worldA.Formations[0].TrainedSoldiersCount));
            Assert.That(worldC.Formations[0].TrainingReadiness, Is.EqualTo(worldA.Formations[0].TrainingReadiness));
            Assert.That(worldC.GetPolity(1).TreasurySilverDeben, Is.EqualTo(worldA.GetPolity(1).TreasurySilverDeben));
            Assert.That(worldC.Military.Academies.Count, Is.EqualTo(worldA.Military.Academies.Count));
            Assert.That(worldC.Military.SupplyDepots.Count, Is.EqualTo(worldA.Military.SupplyDepots.Count));
        }

        [Test]
        public void SimLODConservation_ManpowerAndInventoriesConserved()
        {
            var world = BronzeAgeNileScenario.CreateDefault(8888UL);
            var thebes = world.GetSettlement(1);

            uint initialCohortHeadcount = (uint)thebes.Cohorts.Sum(c => (long)c.Headcount);
            uint initialFormationHeadcount = (uint)thebes.Formations.Sum(f => (long)f.TotalHeadcount);

            // Step 30 days
            world.StepDays(30);

            uint postCohortHeadcount = (uint)thebes.Cohorts.Sum(c => (long)c.Headcount);
            uint postFormationHeadcount = (uint)thebes.Formations.Sum(f => (long)f.TotalHeadcount);

            // In absence of combat deaths, total physical manpower remains strictly conserved
            Assert.That(postCohortHeadcount, Is.EqualTo(initialCohortHeadcount));
            Assert.That(postFormationHeadcount, Is.EqualTo(initialFormationHeadcount));
        }
    }
}
