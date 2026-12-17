using System;
using Game.Civics;
using Game.Content;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.International.Research;
using Game.Presentation.Commands;
using Game.Presentation.World.Buildings;
using Game.Presentation.World.Settlements;
using Game.Simulation.Culture;
using Game.Simulation.Diplomacy;
using Game.Simulation.Engines;
using Game.Simulation.Governance;
using Game.Simulation.Population;
using Game.Simulation.Progression;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase49WorldEvolutionTests
    {
        private static SimulationWorld CreateRichWorld(ulong seed = 777UL)
        {
            var world = BronzeAgeNileScenario.CreateDefault(seed);
            BronzeAgeNileContent.LoadIntoWorld(world);
            return world;
        }

        [Test]
        public void Test136_LongRunHardening_BoundedParcelsAndTreatiesOver20Years()
        {
            var world = CreateRichWorld(1441UL);
            world.StepDays(360 * 20); // 20 years (7,200 days)

            Assert.That(world.Parcels.Count, Is.LessThanOrEqualTo(32), "Field parcels must stay bounded across multi-decade AI reclamation.");
            Assert.That(world.Diplomacy.Treaties.Count, Is.LessThanOrEqualTo(64), "Diplomatic treaty list must remain bounded via inactive expiry pruning.");
            Assert.That(world.GetSettlement(1).TotalPopulation, Is.GreaterThan(100u));
            Assert.That(float.IsNaN(world.GetPolity(1).TreasurySilverDeben), Is.False);
            Assert.That(world.GetPolity(1).GranaryGrainTons, Is.GreaterThanOrEqualTo(0f));
        }

        [Test]
        public void Test137_SettlementEvolution_EvaluatesTiersAndExpandsOrganicDistricts()
        {
            var world = CreateRichWorld(2026UL);
            var thebes = world.GetSettlement(1);
            var muni = world.Municipalities.GetMunicipality(1);
            Assert.That(muni, Is.Not.Null);

            int initialDistricts = muni.Districts.Count;
            Assert.That(initialDistricts, Is.GreaterThanOrEqualTo(2));

            muni.MunicipalTreasuryDeben = 500f;
            thebes.Workforce.FocusMode = WorkforceFocusMode.Balanced;
            world.StepDays(360);

            Assert.That(muni.DevelopmentScore01, Is.InRange(0.25f, 1.0f));
            Assert.That((byte)muni.DevelopmentTier, Is.GreaterThanOrEqualTo((byte)SettlementDevelopmentTier.EstablishedTown));
            Assert.That(string.IsNullOrEmpty(muni.NextTierBlocker), Is.False);
            Assert.That(muni.Districts.Count, Is.GreaterThanOrEqualTo(initialDistricts));
        }

        [Test]
        public void Test138_WorkforceNineRolesAndNeedsCoupling_StrictConservationAndLiteracy()
        {
            var world = CreateRichWorld(3033UL);
            var cmds = new CommandProcessor();
            cmds.ExecuteCommand(world, new FoundCulturalTempleCommand(1, 1, 1, world.Clock.CurrentDate, 1, "Temple of Mut", 120f));
            cmds.ExecuteCommand(world, new EstablishScribalAcademyCommand(2, 1, 1, world.Clock.CurrentDate, 1, 100f));

            world.StepDays(30);

            var thebes = world.GetSettlement(1);
            var wf = thebes.Workforce;
            uint roleSum = wf.Farmers + wf.Artisans + wf.Laborers + wf.Merchants + wf.Soldiers +
                           wf.Officials + wf.Specialists + wf.Priests + wf.Scribes + wf.Unassigned;

            Assert.That(roleSum, Is.EqualTo(thebes.TotalPopulation), "All 9 workforce roles + Unassigned must strictly conserve settlement population.");
            Assert.That(wf.Priests, Is.GreaterThan(0u), "Consecrated temple must draw priests.");
            Assert.That(wf.Scribes, Is.GreaterThan(0u), "Scribal academy must employ scribes.");
            Assert.That(wf.EducationLiteracyRate01, Is.GreaterThan(0.05f));
            Assert.That(wf.OverallNeedSatisfaction01, Is.InRange(0.10f, 1.0f));
        }

        [Test]
        public void Test139_TechTreePrerequisitesAndRealSimulationEffects()
        {
            var world = CreateRichWorld(4044UL);
            var cmds = new CommandProcessor();
            world.GetPolity(1).TreasurySilverDeben = 2000f;
            var roTechs = (System.Collections.Generic.IReadOnlyList<TechnologyState>)world.Technologies;

            // Tech #6 (shaduf_water_lifting) requires Tech #2 (basin_inundation_control)
            var blockedRes = cmds.ExecuteCommand(world, new CommissionTechResearchCommand(10, 1, 1, world.Clock.CurrentDate, 6, 80f));
            Assert.That(blockedRes.Status, Is.EqualTo(CommandStatus.Rejected), "Child tech must reject commissioning until prerequisite is researched.");

            // Root Tech #2 succeeds
            var rootRes = cmds.ExecuteCommand(world, new CommissionTechResearchCommand(11, 1, 1, world.Clock.CurrentDate, 2, 80f));
            Assert.That(rootRes.IsSuccess, Is.True);

            // Advance weeks until Tech #2 completes
            world.StepDays(140);
            Assert.That(TechnologyEffectHelper.IsUnlocked(roTechs, 1, 2), Is.True, "Root technology #2 should unlock via weekly scholarly ticks.");

            // Now child Tech #6 satisfies prerequisite and can be commissioned
            var childRes = cmds.ExecuteCommand(world, new CommissionTechResearchCommand(12, 1, 1, world.Clock.CurrentDate, 6, 80f));
            Assert.That(childRes.IsSuccess, Is.True, $"childRes failed: {childRes.Status} - {childRes.Message}");
            world.StepDays(140);
            Assert.That(TechnologyEffectHelper.IsUnlocked(roTechs, 1, 6), Is.True, "Child technology #6 should unlock once prerequisite #2 is complete.");

            // Real gameplay multiplier checks: Shaduf mitigates LowDrought and Basin boosts harvest
            float droughtMult = TechnologyEffectHelper.GetAgricultureYieldMultiplier(roTechs, 1, NileFloodSeverity.LowDrought);
            Assert.That(droughtMult, Is.GreaterThanOrEqualTo(1.40f));

            // Maritime speed boost from Cedar Galleys (#8)
            var tech8 = FindTech(world, 8);
            tech8.Stage = TechnologyAdoptionStage.InitialProductionCapability;
            Assert.That(TechnologyEffectHelper.GetMaritimeTransitMultiplier(roTechs, 1), Is.GreaterThan(1.20f));
        }

        [Test]
        public void Test140_CultureTempleFestivalAndDiplomacyTradeTariffBonus()
        {
            var world = CreateRichWorld(5055UL);
            var cmds = new CommandProcessor();
            var polity = world.GetPolity(1);
            polity.TreasurySilverDeben = 2000f;

            // Consecrate Temple & Celebrate Nile Festival
            var templeRes = cmds.ExecuteCommand(world, new FoundCulturalTempleCommand(20, 1, 1, world.Clock.CurrentDate, 1, "Sanctuary of Amun", 160f));
            var festRes = cmds.ExecuteCommand(world, new SponsorReligiousFestivalCommand(21, 1, 1, world.Clock.CurrentDate, 1, 110f));
            Assert.That(templeRes.IsSuccess, Is.True);
            Assert.That(festRes.IsSuccess, Is.True);

            var cult = world.Culture.GetOrCreateSettlementCulture(1);
            Assert.That(cult.Institutions.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(cult.Festivals.Count, Is.GreaterThanOrEqualTo(1));

            // Visual bridge synchronizes temple descriptor cleanly
            var settVis = new SettlementVisualSystem();
            settVis.UpdateFromSimulation(world);
            var bldgVis = new BuildingVisualSystem();
            bldgVis.UpdateFromSimulation(world, settVis);
            bool hasTempleVisual = false;
            var thebesBldgs = bldgVis.GetAssemblies(1);
            for (int i = 0; i < thebesBldgs.Count; i++)
                if (thebesBldgs[i].Category == BuildingFunctionCategory.MonumentalPylonTemple) hasTempleVisual = true;
            Assert.That(hasTempleVisual, Is.True);

            // Bilateral Trade Agreement grants active tariff discount and increases silver payout upon delivery
            var pactRes = cmds.ExecuteCommand(world, new NegotiateTradeAgreementCommand(22, 1, 1, world.Clock.CurrentDate, 4, 0.22f));
            Assert.That(pactRes.IsSuccess, Is.True);
            float discount = world.Diplomacy.GetActiveTradeTariffDiscount(1, 4);
            Assert.That(discount, Is.EqualTo(0.22f).Within(0.001f));

            // Isolate exact causal trade tariff payout difference across identical seeded twins
            var twinNoPact = CreateRichWorld(5055UL);
            var twinWithPact = CreateRichWorld(5055UL);
            twinNoPact.GetPolity(1).TreasurySilverDeben = 2000f;
            twinWithPact.GetPolity(1).TreasurySilverDeben = 2000f;
            cmds.ExecuteCommand(twinWithPact, new NegotiateTradeAgreementCommand(22, 1, 1, twinWithPact.Clock.CurrentDate, 4, 0.22f));
            cmds.ExecuteCommand(twinNoPact, new DispatchGuidedCargoCommand(23, 1, 1, twinNoPact.Clock.CurrentDate, 1, 4, CommodityType.GrainEmmerWheat, 80f, TransportMode.PackDonkey, 10f, 200f, 0f));
            cmds.ExecuteCommand(twinWithPact, new DispatchGuidedCargoCommand(23, 1, 1, twinWithPact.Clock.CurrentDate, 1, 4, CommodityType.GrainEmmerWheat, 80f, TransportMode.PackDonkey, 10f, 200f, 0f));
            twinNoPact.StepDays(28);
            twinWithPact.StepDays(28);
            float tariffDelta = twinWithPact.GetPolity(1).TreasurySilverDeben - twinNoPact.GetPolity(1).TreasurySilverDeben;
            Assert.That(tariffDelta, Is.GreaterThanOrEqualTo(43.5f), "22% bilateral tariff discount on 200 Deben shipment must yield ~+44 Deben net advantage.");
        }

        [Test]
        public void Test141_SaveSchemaV4_RoundTrip_MigrationsAndZeroSteadyAllocations()
        {
            var world = CreateRichWorld(6066UL);
            var cmds = new CommandProcessor();
            cmds.ExecuteCommand(world, new FoundCulturalTempleCommand(30, 1, 1, world.Clock.CurrentDate, 1, "Karnak Sanctuary", 160f));
            cmds.ExecuteCommand(world, new CommissionTechResearchCommand(31, 1, 1, world.Clock.CurrentDate, 9, 80f));
            world.StepDays(35);

            var muni = world.Municipalities.GetMunicipality(1);
            var wf = world.GetSettlement(1).Workforce;
            var saveV4 = SaveLoadCoordinator.Save(world);
            Assert.That(saveV4.Version, Is.EqualTo(5));

            var restored = new SimulationWorld(1UL, world.Clock.CurrentDate);
            SaveLoadCoordinator.Restore(restored, saveV4);
            Assert.That(restored.Municipalities.GetMunicipality(1).DevelopmentTier, Is.EqualTo(muni.DevelopmentTier));
            Assert.That(restored.Municipalities.GetMunicipality(1).NextTierBlocker, Is.EqualTo(muni.NextTierBlocker));
            Assert.That(restored.GetSettlement(1).Workforce.Priests, Is.EqualTo(wf.Priests));
            Assert.That(restored.GetSettlement(1).Workforce.EducationLiteracyRate01, Is.EqualTo(wf.EducationLiteracyRate01).Within(0.001f));
            Assert.That(FindTech(restored, 1).PrerequisiteTechId, Is.EqualTo(9));

            // v3 migration -> v4 defaults & tech prerequisites populated cleanly
            saveV4.Version = 3;
            var migratedV3 = new SimulationWorld(1UL, world.Clock.CurrentDate);
            SaveLoadCoordinator.Restore(migratedV3, saveV4);
            Assert.That(FindTech(migratedV3, 1).PrerequisiteTechId, Is.EqualTo(9));
            Assert.That(migratedV3.GetSettlement(1).Workforce.OverallNeedSatisfaction01, Is.GreaterThan(0.5f));

            // Steady-state zero-GC tick check on a non-weekly/non-monthly day
            world.StepDays(1); // Warmup
            while ((world.Clock.TotalDaysElapsed + 1) % 7 == 0 || world.Clock.CurrentDate.Day >= 29)
            {
                world.StepDays(1);
            }
            long b0 = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(1);
            long b1 = GC.GetAllocatedBytesForCurrentThread();
            Assert.That(b1 - b0, Is.LessThan(256L), "Steady-state daily tick after v1.3.0 additions must remain allocation-free.");
        }

        [Test]
        public void Test142_GuidedChronicle_SteadyStateDailyTickRemainsAllocationFree()
        {
            var guided = BronzeAgeNileScenario.CreateGuidedChronicle(6067UL, GameDifficultyMode.Standard);
            BronzeAgeNileContent.LoadIntoWorld(guided);

            guided.StepDays(2);
            while ((guided.Clock.TotalDaysElapsed + 1) % 7 == 0 || guided.Clock.CurrentDate.Day >= 29)
            {
                guided.StepDays(1);
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            guided.StepDays(1);
            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.That(after - before, Is.LessThan(256L), "Steady-state Guided Chronicle daily tick must remain allocation-free.");
        }

        private static TechnologyState FindTech(SimulationWorld world, ushort id)
        {
            for (int i = 0; i < world.Technologies.Count; i++)
                if (world.Technologies[i].TechnologyId == id) return world.Technologies[i];
            return null;
        }
    }
}
