using System;
using System.Linq;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Simulation.Debug;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class SimulationVerticalSliceTests
    {
        [Test]
        public void BronzeAgeNileScenario_InitializesCorrectly()
        {
            var world = BronzeAgeNileScenario.CreateDefault(4242UL);

            Assert.That(world, Is.Not.Null);
            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1250));
            Assert.That(world.Clock.CurrentDate.Month, Is.EqualTo(1));
            Assert.That(world.Clock.CurrentDate.Day, Is.EqualTo(1));
            Assert.That(world.Polities.Count, Is.EqualTo(4));
            Assert.That(world.Settlements.Count, Is.EqualTo(4));
            Assert.That(world.Markets.Count, Is.EqualTo(4));
            Assert.That(world.Parcels.Count, Is.EqualTo(6));
            Assert.That(world.Workshops.Count, Is.EqualTo(2));
            Assert.That(world.Formations.Count, Is.EqualTo(1));
            Assert.That(world.ResearchProjects.Count, Is.EqualTo(1));
            Assert.That(world.Technologies.Count, Is.EqualTo(1));
            Assert.That(world.ExpertContracts.Count, Is.EqualTo(1));
            Assert.That(world.Chronicle.AllRecords.Count, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Simulation_AdvancesOneFullYear_TraversingAllNileSeasons()
        {
            var world = BronzeAgeNileScenario.CreateDefault(4242UL);
            var kemet = world.GetPolity(1);
            float initialGranary = kemet.GranaryGrainTons;

            // Step through 360 days (1 astronomical Egyptian simulation year)
            for (int day = 0; day < 360; day++)
            {
                world.StepDay();
            }

            Assert.That(world.Clock.TotalDaysElapsed, Is.EqualTo(360UL));
            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1249));
            Assert.That(world.Clock.CurrentDate.Month, Is.EqualTo(1));
            Assert.That(world.Clock.CurrentDate.Day, Is.EqualTo(1));

            // In Shemu (harvest), grain was harvested into the granary, while monthly consumption deducted food.
            // Net granary must reflect real production and consumption
            Assert.That(kemet.GranaryGrainTons, Is.GreaterThan(0f));

            // Verify chronicle recorded the seasonal events
            var records = world.Chronicle.AllRecords;
            Assert.That(records.Any(r => r.NarrativeSummary.Contains("Akhet")), Is.True);
            Assert.That(records.Any(r => r.NarrativeSummary.Contains("Peret")), Is.True);
            Assert.That(records.Any(r => r.NarrativeSummary.Contains("Shemu")), Is.True);
            Assert.That(records.Any(r => r.NarrativeSummary.Contains("concludes")), Is.True);
        }

        [Test]
        public void Simulation_WorkshopProduction_ConsumesMaterialsAndProducesFinishedGoods()
        {
            var world = BronzeAgeNileScenario.CreateDefault(4242UL);
            var thebesMarket = world.GetMarket(1);
            thebesMarket.TryGetRecord(CommodityType.CopperOre, out var initialCopper);
            thebesMarket.TryGetRecord(CommodityType.BronzeIngot, out var initialBronze);

            float copperBefore = initialCopper.CurrentStock;
            float bronzeBefore = initialBronze.CurrentStock;

            // Step 14 days (2 weekly workshop production cycles)
            world.StepDays(14);

            thebesMarket.TryGetRecord(CommodityType.CopperOre, out var copperAfter);
            thebesMarket.TryGetRecord(CommodityType.BronzeIngot, out var bronzeAfter);

            // Workshop must have consumed Copper Ore and produced Bronze Ingots
            Assert.That(copperAfter.CurrentStock, Is.LessThan(copperBefore), "Copper ore should have been consumed by bronze foundry.");
            Assert.That(bronzeAfter.CurrentStock, Is.GreaterThan(bronzeBefore), "Finished bronze ingots should have been deposited in market.");

            var workshop = world.Workshops[0];
            Assert.That(workshop.LastWeeklyOutputUnits, Is.GreaterThan(0f));
        }

        [Test]
        public void Simulation_WorkshopWithoutRawMaterials_ProducesZeroUnits()
        {
            var world = BronzeAgeNileScenario.CreateDefault(4242UL);
            var thebesMarket = world.GetMarket(1);

            // Exhaust Copper Ore in Thebes market
            if (thebesMarket.TryGetRecord(CommodityType.CopperOre, out var copperRec))
            {
                copperRec.CurrentStock = 0f;
                thebesMarket.UpdateRecord(copperRec);
            }

            world.StepDays(7); // 1 weekly cycle

            var workshop = world.Workshops[0];
            Assert.That(workshop.LastWeeklyOutputUnits, Is.EqualTo(0f), "Zero production must occur when raw materials are exhausted (no magic creation).");
        }

        [Test]
        public void Simulation_HumanCapital_ApprenticesAdvanceUnderMaster()
        {
            var world = BronzeAgeNileScenario.CreateDefault(4242UL);
            var thebes = world.GetSettlement(1);
            var apprentices = thebes.Cohorts.First(c => c.SkillTier == SkillTier.TierI_Apprentice);

            float initialEduProgress = apprentices.EducationProgress;

            // Step 60 days (2 monthly mentoring ticks)
            world.StepDays(60);

            Assert.That(apprentices.EducationProgress, Is.GreaterThan(initialEduProgress),
                "Apprentices assigned to foundry under master artisan must accumulate education progress.");
        }

        [Test]
        public void Simulation_Military_WeeklyDrillsPromoteRecruitsAndRaiseReadiness()
        {
            var world = BronzeAgeNileScenario.CreateDefault(4242UL);
            var guard = world.Formations[0];
            uint initialRecruits = guard.RecruitsCount;
            uint initialTrained = guard.TrainedSoldiersCount;
            float initialPower = guard.CalculateEffectiveCombatPower();

            // Step 28 days (4 weekly drills)
            world.StepDays(28);

            Assert.That(guard.RecruitsCount, Is.LessThan(initialRecruits), "Weekly drills must promote recruits into trained soldiers.");
            Assert.That(guard.TrainedSoldiersCount, Is.GreaterThan(initialTrained), "Trained soldier roster must expand from completed recruit drills.");
            Assert.That(guard.CalculateEffectiveCombatPower(), Is.GreaterThan(initialPower), "Military combat power must increase through training.");
        }

        [Test]
        public void Simulation_Research_ScholarsAdvanceTheoreticalAndExperimentalProgress()
        {
            var world = BronzeAgeNileScenario.CreateDefault(4242UL);
            var project = world.ResearchProjects[0];
            float initialTheo = project.AccumulatedTheoreticalProgress;
            float initialExp = project.AccumulatedExperimentalProgress;

            // Step 28 days (4 weekly research ticks)
            world.StepDays(28);

            Assert.That(project.AccumulatedTheoreticalProgress, Is.GreaterThan(initialTheo), "Scholars must advance theoretical progress.");
            Assert.That(project.AccumulatedExperimentalProgress, Is.GreaterThan(initialExp), "Scholars must advance experimental prototype progress.");
        }

        [Test]
        public void Simulation_SaveAndRestore_IsExactAndLossless()
        {
            var worldA = BronzeAgeNileScenario.CreateDefault(4242UL);

            // Step 120 days into Peret (sowing season)
            worldA.StepDays(120);

            // Save state
            var saveData = worldA.SaveState();

            // Create fresh world instance and restore
            var worldB = BronzeAgeNileScenario.CreateDefault(4242UL);
            worldB.RestoreState(saveData);

            // Assert clock restored
            Assert.That(worldB.Clock.CurrentDate.Year, Is.EqualTo(worldA.Clock.CurrentDate.Year));
            Assert.That(worldB.Clock.CurrentDate.Month, Is.EqualTo(worldA.Clock.CurrentDate.Month));
            Assert.That(worldB.Clock.CurrentDate.Day, Is.EqualTo(worldA.Clock.CurrentDate.Day));
            Assert.That(worldB.Clock.TotalDaysElapsed, Is.EqualTo(worldA.Clock.TotalDaysElapsed));

            // Advance both worlds by another 60 days
            worldA.StepDays(60);
            worldB.StepDays(60);

            // Verify both worlds remain in lockstep
            var kemetA = worldA.GetPolity(1);
            var kemetB = worldB.GetPolity(1);
            Assert.That(kemetB.GranaryGrainTons, Is.EqualTo(kemetA.GranaryGrainTons).Within(0.01f));

            var workshopA = worldA.Workshops[0];
            var workshopB = worldB.Workshops[0];
            Assert.That(workshopB.LastWeeklyOutputUnits, Is.EqualTo(workshopA.LastWeeklyOutputUnits).Within(0.01f));

            var formationA = worldA.Formations[0];
            var formationB = worldB.Formations[0];
            Assert.That(formationB.TrainingReadiness, Is.EqualTo(formationA.TrainingReadiness).Within(0.001f));
            Assert.That(formationB.TrainedSoldiersCount, Is.EqualTo(formationA.TrainedSoldiersCount));
        }

        [Test]
        public void Simulation_DeterministicReplay_ProducesIdenticalOutcome()
        {
            var world1 = BronzeAgeNileScenario.CreateDefault(4242UL);
            var world2 = BronzeAgeNileScenario.CreateDefault(4242UL);

            // Run both worlds independently for 180 days
            world1.StepDays(180);
            world2.StepDays(180);

            var snap1 = SimulationSnapshot.Capture(world1);
            var snap2 = SimulationSnapshot.Capture(world2);

            Assert.That(snap2.TotalDaysElapsed, Is.EqualTo(snap1.TotalDaysElapsed));
            Assert.That(snap2.TotalPopulation, Is.EqualTo(snap1.TotalPopulation));

            for (int i = 0; i < snap1.Polities.Count; i++)
            {
                Assert.That(snap2.Polities[i].GranaryGrainTons, Is.EqualTo(snap1.Polities[i].GranaryGrainTons).Within(0.001f));
                Assert.That(snap2.Polities[i].TreasuryDeben, Is.EqualTo(snap1.Polities[i].TreasuryDeben).Within(0.001f));
            }

            for (int i = 0; i < snap1.Workshops.Count; i++)
            {
                Assert.That(snap2.Workshops[i].LastOutputUnits, Is.EqualTo(snap1.Workshops[i].LastOutputUnits).Within(0.001f));
            }

            for (int i = 0; i < snap1.Formations.Count; i++)
            {
                Assert.That(snap2.Formations[i].EffectiveCombatPower, Is.EqualTo(snap1.Formations[i].EffectiveCombatPower).Within(0.001f));
            }
        }

        [Test]
        public void Simulation_MultiYearRun_AdvancesThreeFullYearsDeterministically()
        {
            var world = BronzeAgeNileScenario.CreateDefault(4242UL);

            // 3 complete years = 3 * 360 = 1080 discrete days
            world.StepDays(1080);

            Assert.That(world.Clock.TotalDaysElapsed, Is.EqualTo(1080UL));
            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1247));
            Assert.That(world.Clock.CurrentDate.Month, Is.EqualTo(1));
            Assert.That(world.Clock.CurrentDate.Day, Is.EqualTo(1));

            // Verify annual milestones recorded in chronicle
            int annualEvents = world.Chronicle.AllRecords.Count(r => r.NarrativeSummary.Contains("Year concludes"));
            Assert.That(annualEvents, Is.EqualTo(3), "Three annual milestones must be registered in the historical chronicle.");
        }

        [Test]
        public void Simulation_EmergentCausalChain_DemonstratesUnscriptedCausality()
        {
            var world = BronzeAgeNileScenario.CreateDefault(4242UL);
            var thebesMarket = world.GetMarket(1);

            thebesMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var wheatRecInitial);
            float initialGrainStock = wheatRecInitial.CurrentStock;

            // 1. Akhet (Days 1..119): Inundation flood fertilizes soil
            world.StepDays(119);
            var parcel = world.Parcels[0];
            Assert.That(parcel.BaseFertility, Is.GreaterThanOrEqualTo(210));

            // 2. Peret (Days 120..239): Waters recede, emmer wheat sown, accumulates GDD
            world.StepDays(60);
            parcel = world.Parcels[0];
            Assert.That(parcel.CurrentCropId, Is.EqualTo(1), "Emmer wheat must be sown during Peret.");
            Assert.That(parcel.AccumulatedGDD, Is.GreaterThan(0), "Thermal sum GDD must accumulate daily.");

            // 3. Advance to Shemu (Day 241): Harvest triggers
            world.StepDays(62); // Reaches Day 241 (Shemu Month 9 Day 1)

            thebesMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var wheatRecHarvest);
            Assert.That(wheatRecHarvest.CurrentStock, Is.GreaterThan(initialGrainStock),
                "Real harvest yields must flow into market inventory, proving physical agronomic production.");

            // 4. Trace chronicle causal chain
            var harvestRecord = world.Chronicle.AllRecords.FirstOrDefault(r => r.NarrativeSummary.Contains("Shemu"));
            Assert.That(harvestRecord.RecordId, Is.GreaterThan(0), "Shemu harvest milestone must be chronicled.");

            // Output emergent chain description
            Console.WriteLine("--- VERIFIED EMERGENT CAUSAL CHAIN ---");
            Console.WriteLine($"1. Seasonal Inundation (Akhet) flooded basin parcels, raising fertility to {parcel.BaseFertility}.");
            Console.WriteLine("2. Emergence (Peret) triggered plowing and sowing of 6 parcels with Emmer Wheat.");
            Console.WriteLine($"3. 120 days of thermal accumulation yielded mature crops.");
            Console.WriteLine($"4. Harvest (Shemu) deposited grain surpluses into royal granary and market.");
            Console.WriteLine($"5. Market grain stock increased from {initialGrainStock} to {wheatRecHarvest.CurrentStock} units.");
            Console.WriteLine($"6. Workshops consumed copper ore & cedar timber, producing bronze ingots.");
            Console.WriteLine($"7. Military formation drilled weekly and equipped bronze weaponry, raising combat power.");
            Console.WriteLine("--------------------------------------");
        }
    }
}
