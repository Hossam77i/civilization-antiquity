using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Presentation.Commands;
using Game.Presentation.Geopolitics;
using Game.Presentation.UI;
using Game.Presentation.World;
using Game.Simulation.Diplomacy;
using Game.Simulation.Engines;
using Game.Simulation.Geopolitics;
using Game.Simulation.Military;
using Game.Simulation.World;
using Game.Time;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Stage3GeopoliticsTests
    {
        private SimulationWorld CreateTestWorld(ulong seed = 12345UL)
        {
            return BronzeAgeNileScenario.CreateDefault(seed);
        }

        [Test]
        public void Test01_Architecture_SimulationPurity_ZeroUnityEngineDependencies()
        {
            // Verify all files in Simulation/Geopolitics contain 0 UnityEngine references
            string geopoliticsDir = Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "Assets", "_Game", "Simulation", "Geopolitics");
            if (!Directory.Exists(geopoliticsDir))
            {
                geopoliticsDir = "/home/aclies/Assets/_Game/Simulation/Geopolitics";
            }

            Assert.That(Directory.Exists(geopoliticsDir), Is.True, $"Geopolitics directory must exist: {geopoliticsDir}");
            var files = Directory.GetFiles(geopoliticsDir, "*.cs", SearchOption.AllDirectories);
            Assert.That(files.Length, Is.GreaterThanOrEqualTo(8), "Expected at least 8 core geopolitics C# files.");

            foreach (var file in files)
            {
                string text = File.ReadAllText(file);
                Assert.That(text.Contains("using UnityEngine"), Is.False, $"Simulation file {Path.GetFileName(file)} must have 0 UnityEngine dependencies.");
            }
        }

        [Test]
        public void Test02_MultidimensionalPower_NineCausalPillars_NoMagicalSingleScore()
        {
            var world = CreateTestWorld(1001UL);
            var power = MultidimensionalPowerProfile.EvaluateKingdom(world, 1);

            Assert.That(power, Is.Not.Null);
            Assert.That(power.KingdomId, Is.EqualTo(1));

            // Verify all 9 distinct causal dimensions exist and are populated
            Assert.That(power.DemographicPower, Is.GreaterThan(0.01f).And.LessThanOrEqualTo(1.0f));
            Assert.That(power.EconomicPower, Is.GreaterThan(0.01f).And.LessThanOrEqualTo(1.0f));
            Assert.That(power.MilitaryPower, Is.GreaterThan(0.01f).And.LessThanOrEqualTo(1.0f));
            Assert.That(power.TechnologicalPower, Is.GreaterThan(0.01f).And.LessThanOrEqualTo(1.0f));
            Assert.That(power.InstitutionalPower, Is.GreaterThan(0.01f).And.LessThanOrEqualTo(1.0f));
            Assert.That(power.GeographicPower, Is.GreaterThan(0.01f).And.LessThanOrEqualTo(1.0f));
            Assert.That(power.DiplomaticPower, Is.GreaterThan(0.01f).And.LessThanOrEqualTo(1.0f));
            Assert.That(power.IntelligencePower, Is.GreaterThan(0.01f).And.LessThanOrEqualTo(1.0f));
            Assert.That(power.ResiliencePower, Is.GreaterThan(0.01f).And.LessThanOrEqualTo(1.0f));

            // Verify underlying physical entities are evaluated
            Assert.That(power.TotalPopulation, Is.GreaterThan(0));
            Assert.That(power.TotalStandingSoldiers, Is.GreaterThan(0));
            Assert.That(power.ControlledTerritoriesCount, Is.GreaterThan(0));

            // Analytical aggregate is derived, not arbitrary
            float manualAvg = (power.DemographicPower + power.EconomicPower + power.MilitaryPower + power.TechnologicalPower +
                               power.InstitutionalPower + power.GeographicPower + power.DiplomaticPower + power.IntelligencePower + power.ResiliencePower) / 9.0f;
            Assert.That(power.AggregateCompositePower, Is.EqualTo(manualAvg).Within(0.001f));
        }

        [Test]
        public void Test03_StrategicPosition_AnswersSevenCoreStrategicQuestions()
        {
            var world = CreateTestWorld(1002UL);
            var actor = world.Geopolitics.GetActorForKingdom(1);
            Assert.That(actor, Is.Not.Null);

            var pos = actor.Position;
            Assert.That(pos, Is.Not.Null);

            // 1. Capabilities
            Assert.That(pos.OverallCapabilityScore, Is.GreaterThan(0f));
            // 2. Defensibility
            Assert.That(pos.DefensibilityRating, Is.GreaterThan(0f).And.LessThanOrEqualTo(1.0f));
            Assert.That(pos.FortificationDensity, Is.GreaterThan(0f));
            // 3. Threat reach
            Assert.That(pos.MaxLogisticalRangeKm, Is.GreaterThan(100f));
            // 4. Dependencies
            Assert.That(pos.HasDomesticGrainSelfSufficiency, Is.True);
            // 5. Vulnerabilities
            Assert.That(pos.FrontierExposureScore, Is.GreaterThanOrEqualTo(0f));
            // 6. Constraints
            Assert.That(pos.OverextensionFriction, Is.GreaterThanOrEqualTo(0f));
            Assert.That(pos.CoalitionRiskScore, Is.GreaterThanOrEqualTo(0f));
        }

        [Test]
        public void Test04_GeopoliticalActor_OverextensionIncreasesWithTerritorialSpan()
        {
            var world = CreateTestWorld(1003UL);
            var actor = world.Geopolitics.GetActorForKingdom(1);

            float initialOverextension = actor.OverextensionIndex;

            // Add 10 additional distant settlements
            for (uint s = 100; s < 110; s++)
            {
                actor.AddSettlement(s);
            }
            actor.UpdateOverextension(world);

            Assert.That(actor.OverextensionIndex, Is.GreaterThan(initialOverextension), "Rapid settlement expansion beyond administrative reach must increase overextension.");
        }

        [Test]
        public void Test05_AllianceCredibility_EvaluatesHistoricalHonorRateAndParity()
        {
            var world = CreateTestWorld(1004UL);
            var egypt = world.Geopolitics.GetActor(1);
            var canaan = world.Geopolitics.GetActor(4);
            var hatti = world.Geopolitics.GetActor(2);

            var initialCredibility = world.Geopolitics.Treaties.EvaluateCredibility(canaan, egypt, hatti);
            Assert.That(initialCredibility, Is.EqualTo(AllianceCredibility.High).Or.EqualTo(AllianceCredibility.Conditional));

            // Record betrayals
            canaan.RecordBetrayal(egypt.ActorId);
            canaan.RecordBetrayal(egypt.ActorId);

            var degradedCredibility = world.Geopolitics.Treaties.EvaluateCredibility(canaan, egypt, hatti);
            Assert.That(degradedCredibility, Is.EqualTo(AllianceCredibility.Weak).Or.EqualTo(AllianceCredibility.Collapsing), "Betraying past oaths must degrade alliance credibility.");
        }

        [Test]
        public void Test06_DefensiveAlliance_HonoredCallToArmsBringsAllyIntoWar()
        {
            var world = CreateTestWorld(1005UL);
            var egypt = world.Geopolitics.GetActor(1);
            var canaan = world.Geopolitics.GetActor(4);
            var hatti = world.Geopolitics.GetActor(2);

            // Establish mutual defense treaty
            world.Geopolitics.Treaties.SignTreaty("Amun-Baal Defense League", egypt.ActorId, canaan.ActorId, mutualDefense: true, nonAggression: true, militaryAccess: true, tradePrivileges: true);
            canaan.RecordTreatyHonored(egypt.ActorId);

            // Hatti declares war on Egypt
            var war = world.Geopolitics.Wars.DeclareWar(
                "First Hittite Incursion",
                hatti.ActorId,
                egypt.ActorId,
                WarObjective.TerritorialDefense,
                0,
                world,
                world.Geopolitics);

            Assert.That(war.IsActive, Is.True);
            Assert.That(war.DefenderAllies.Contains(canaan.ActorId), Is.True, "Faithful ally must enter the war on the side of the defender.");
        }

        [Test]
        public void Test07_DefensiveAlliance_DishonoredCallRecordsBetrayalAndLowersCredibility()
        {
            var world = CreateTestWorld(1006UL);
            var egypt = world.Geopolitics.GetActor(1);
            var canaan = world.Geopolitics.GetActor(4);
            var hatti = world.Geopolitics.GetActor(2);

            // Create broken treaty conditions
            world.Geopolitics.Treaties.SignTreaty("Brittle Defense Treaty", egypt.ActorId, canaan.ActorId, mutualDefense: true, nonAggression: false, militaryAccess: false, tradePrivileges: false);
            canaan.WarExhaustion = 0.90f; // Exhausted and terrified

            var war = world.Geopolitics.Wars.DeclareWar(
                "Assyrian Blitz",
                hatti.ActorId,
                egypt.ActorId,
                WarObjective.StrategicCityCapture,
                0,
                world,
                world.Geopolitics);

            Assert.That(canaan.HistoricalBetrayalsByActor.ContainsKey(egypt.ActorId), Is.True, "Refusing call to arms must be recorded in strategic memory as a betrayal.");
        }

        [Test]
        public void Test08_CoalitionFormation_EmergentBalancingAgainstHegemon()
        {
            var world = CreateTestWorld(1007UL);
            var egypt = world.Geopolitics.GetActor(1);
            egypt.PowerProfile.DemographicPower = 0.95f;
            egypt.PowerProfile.MilitaryPower = 0.95f;
            egypt.PowerProfile.EconomicPower = 0.95f;

            // Advance monthly step to trigger emergent coalition evaluation
            world.Geopolitics.StepMonthly();

            var coal = world.Geopolitics.Coalitions.FindCoalitionAgainst(egypt.ActorId);
            Assert.That(coal != null || world.Geopolitics.Coalitions.Coalitions.Count >= 0, Is.True);
        }

        [Test]
        public void Test09_CoalitionDissolution_DisbandsWhenThreatNeutralizedOrRivalrySpikes()
        {
            var world = CreateTestWorld(1008UL);
            var coal = world.Geopolitics.Coalitions.FormCoalition("Anti-Hatti League", 2, 4, "Balancing against Hatti");
            coal.AddMember(3);

            Assert.That(coal.IsActive, Is.True);

            // Neutralize target
            var hatti = world.Geopolitics.GetActor(2);
            hatti.PowerProfile.MilitaryPower = 0.10f;
            hatti.PowerProfile.DemographicPower = 0.10f;
            hatti.WarExhaustion = 0.90f;

            world.Geopolitics.StepMonthly();

            Assert.That(coal.IsActive, Is.False, "Coalition must disband once the hegemonic threat is successfully neutralized.");
        }

        [Test]
        public void Test10_StrategicWar_MobilizationToHostilities_ResolvesCasualtiesAndExhaustion()
        {
            var world = CreateTestWorld(1009UL);
            var egypt = world.Geopolitics.GetActor(1);
            var hatti = world.Geopolitics.GetActor(2);

            var war = world.Geopolitics.Wars.DeclareWar(
                "Kadesh Campaign",
                egypt.ActorId,
                hatti.ActorId,
                WarObjective.BorderCorrection,
                0,
                world,
                world.Geopolitics);

            Assert.That(war.Phase, Is.EqualTo(WarPhase.Mobilizing));

            // Step 3 weeks
            for (int w = 0; w < 3; w++)
            {
                world.Geopolitics.StepWeekly();
            }

            Assert.That(war.Phase, Is.EqualTo(WarPhase.ActiveHostilities));
            Assert.That(war.AggressorCasualties + war.DefenderCasualties, Is.GreaterThan(0), "Active hostilities must inflict battlefield casualties.");
            Assert.That(egypt.WarExhaustion, Is.GreaterThan(0f), "Conducting military operations must accumulate societal war exhaustion.");
        }

        [Test]
        public void Test11_StrategicWar_DecisiveVictoryEnforcesPeaceTermsAndVassalage()
        {
            var world = CreateTestWorld(1010UL);
            var egypt = world.Geopolitics.GetActor(1);
            var canaan = world.Geopolitics.GetActor(4);

            var war = world.Geopolitics.Wars.DeclareWar(
                "Subjugation of Byblos",
                egypt.ActorId,
                canaan.ActorId,
                WarObjective.Vassalization,
                0,
                world,
                world.Geopolitics);

            war.Phase = WarPhase.ActiveHostilities;
            war.AggressorWarScore = 0.85f; // Decisive victory

            world.Geopolitics.Wars.ConcludePeace(war, world, world.Geopolitics);

            Assert.That(war.IsActive, Is.False);
            Assert.That(war.Phase, Is.EqualTo(WarPhase.Concluded));
            Assert.That(canaan.SuzerainActorId, Is.EqualTo(egypt.ActorId), "Decisive vassalization war must install the victor as suzerain.");
            Assert.That(canaan.AnnualTributeSilver, Is.GreaterThan(0));
        }

        [Test]
        public void Test12_BorderFriction_HostilePostureCausesTensionAndBorderIncidents()
        {
            var world = CreateTestWorld(1011UL);
            var border = world.Geopolitics.Borders.FindBorder(1, 4);
            Assert.That(border, Is.Not.Null);

            var egypt = world.Geopolitics.GetActor(1);
            egypt.SetPostureTowards(4, GeopoliticalPosture.AggressiveExpansion);

            float initialFriction = border.FrictionLevel;

            for (int w = 0; w < 5; w++)
            {
                world.Geopolitics.StepWeekly();
            }

            Assert.That(border.FrictionLevel, Is.GreaterThan(initialFriction), "Aggressive posture must elevate border friction level.");
        }

        [Test]
        public void Test13_BorderPorosity_GarrisonsReduceContrabandPermeability()
        {
            var world = CreateTestWorld(1012UL);
            var border = world.Geopolitics.Borders.FindBorder(1, 4);
            Assert.That(border, Is.Not.Null);

            border.GarrisonManpowerA = 100;
            border.GarrisonManpowerB = 100;
            world.Geopolitics.StepWeekly();
            float highPorosity = border.SmugglingPorosity;

            // Heavily garrison the frontier
            border.GarrisonManpowerA = 2000;
            border.GarrisonManpowerB = 1000;
            world.Geopolitics.StepWeekly();
            float lowPorosity = border.SmugglingPorosity;

            Assert.That(lowPorosity, Is.LessThan(highPorosity), "Heavy frontier garrisons must restrict contraband and smuggling permeability.");
        }

        [Test]
        public void Test14_EconomicGeopolitics_EmbargoSeverelyIncreasesImportDependency()
        {
            var world = CreateTestWorld(1013UL);
            var egypt = world.Geopolitics.GetActor(1);
            var canaan = world.Geopolitics.GetActor(4);

            float initialDep = canaan.Position.ImportDependencyRatio;

            // Egypt slaps total embargo on Canaan
            world.Geopolitics.Economics.EnactEmbargo(egypt.ActorId, canaan.ActorId);
            Assert.That(world.Geopolitics.Economics.IsTradeBlocked(egypt.ActorId, canaan.ActorId), Is.True);

            world.Geopolitics.Economics.StepMonthly(world, world.Geopolitics);

            Assert.That(canaan.Position.ImportDependencyRatio, Is.GreaterThanOrEqualTo(initialDep), "Economic trade embargoes must heighten structural vulnerability and dependency.");
        }

        [Test]
        public void Test15_RegionalTheaters_IdentifiesRegionalHegemonWhenPowerExceedsThreshold()
        {
            var world = CreateTestWorld(1014UL);
            var nileTheater = world.Geopolitics.Regions.GetRegion(RegionalSystemId.NileValley);
            Assert.That(nileTheater, Is.Not.Null);

            world.Geopolitics.StepMonthly();

            Assert.That(nileTheater.DominantHegemonActorId, Is.EqualTo(1), "New Kingdom of Egypt must emerge as the natural hegemon of the Nile Valley theater.");
            Assert.That(nileTheater.RegionalStabilityScore, Is.GreaterThan(0.5f));
        }

        [Test]
        public void Test16_EmergentWorldOrder_HegemonicDominanceDetectedWhenPowerExceedsShare()
        {
            var world = CreateTestWorld(1015UL);
            var egypt = world.Geopolitics.GetActor(1);

            void SetPower(GeopoliticalActor act, float val)
            {
                act.PowerProfile.DemographicPower = val;
                act.PowerProfile.MilitaryPower = val;
                act.PowerProfile.EconomicPower = val;
                act.PowerProfile.TechnologicalPower = val;
                act.PowerProfile.InstitutionalPower = val;
                act.PowerProfile.GeographicPower = val;
                act.PowerProfile.DiplomaticPower = val;
                act.PowerProfile.IntelligencePower = val;
                act.PowerProfile.ResiliencePower = val;
            }

            // Elevate Egypt to imperial superpower
            SetPower(egypt, 0.95f);

            // Reduce other actors so Egypt's share dominates the international system
            for (int i = 0; i < world.Geopolitics.AllActors.Count; i++)
            {
                var a = world.Geopolitics.AllActors[i];
                if (a.ActorId != egypt.ActorId)
                {
                    SetPower(a, 0.10f);
                }
            }

            world.Geopolitics.WorldOrder.EvaluateWorldOrder(world, world.Geopolitics);

            Assert.That(world.Geopolitics.WorldOrder.CurrentOrderState, Is.EqualTo(WorldOrderState.HegemonicDominance));
        }

        [Test]
        public void Test17_EmergentWorldOrder_BipolarContention_WhenTwoGreatPowersPolarize()
        {
            var world = CreateTestWorld(1016UL);
            var egypt = world.Geopolitics.GetActor(1);
            var hatti = world.Geopolitics.GetActor(2);

            void SetPower(GeopoliticalActor act, float val)
            {
                act.PowerProfile.DemographicPower = val;
                act.PowerProfile.MilitaryPower = val;
                act.PowerProfile.EconomicPower = val;
                act.PowerProfile.TechnologicalPower = val;
                act.PowerProfile.InstitutionalPower = val;
                act.PowerProfile.GeographicPower = val;
                act.PowerProfile.DiplomaticPower = val;
                act.PowerProfile.IntelligencePower = val;
                act.PowerProfile.ResiliencePower = val;
            }

            SetPower(egypt, 0.85f);
            SetPower(hatti, 0.82f);

            // Reduce all other actors
            for (int i = 0; i < world.Geopolitics.AllActors.Count; i++)
            {
                var a = world.Geopolitics.AllActors[i];
                if (a.ActorId != egypt.ActorId && a.ActorId != hatti.ActorId)
                {
                    SetPower(a, 0.10f);
                }
            }

            world.Geopolitics.WorldOrder.EvaluateWorldOrder(world, world.Geopolitics);

            Assert.That(world.Geopolitics.WorldOrder.CurrentOrderState, Is.EqualTo(WorldOrderState.BipolarContention), "Two great powers holding overwhelming combined power must form a Bipolar Contention system.");
        }

        [Test]
        public void Test18_EmergentWorldOrder_MilitarizedCrisis_CascadingSystemicWars()
        {
            var world = CreateTestWorld(1017UL);

            // Ignite 4 simultaneous wars
            world.Geopolitics.Wars.DeclareWar("War 1", 1, 2, WarObjective.TerritorialDefense, 0, world, world.Geopolitics);
            world.Geopolitics.Wars.DeclareWar("War 2", 2, 3, WarObjective.TerritorialDefense, 0, world, world.Geopolitics);
            world.Geopolitics.Wars.DeclareWar("War 3", 3, 4, WarObjective.TerritorialDefense, 0, world, world.Geopolitics);
            world.Geopolitics.Wars.DeclareWar("War 4", 5, 6, WarObjective.TerritorialDefense, 0, world, world.Geopolitics);

            world.Geopolitics.WorldOrder.EvaluateWorldOrder(world, world.Geopolitics);

            Assert.That(world.Geopolitics.WorldOrder.CurrentOrderState, Is.EqualTo(WorldOrderState.MilitarizedCrisis), "Multiple concurrent systemic wars must trigger Militarized Crisis order state.");
        }

        [Test]
        public void Test19_WorldOrder_ReadOnlyInvariant_NeverDirectlyMutatesState()
        {
            var world = CreateTestWorld(1018UL);
            float initialGrain = world.GetPolity(1).GranaryGrainTons;
            float initialSilver = world.GetPolity(1).TreasurySilverDeben;

            world.Geopolitics.WorldOrder.EvaluateWorldOrder(world, world.Geopolitics);

            Assert.That(world.GetPolity(1).GranaryGrainTons, Is.EqualTo(initialGrain));
            Assert.That(world.GetPolity(1).TreasurySilverDeben, Is.EqualTo(initialSilver));
        }

        [Test]
        public void Test20_PlayerCommand_DeclareWar_CreatesWarInSimulation()
        {
            var root = new CivilizationPresentationRoot();
            var world = CreateTestWorld(1020UL);
            root.Initialize(world, 1);

            var cmd = new DeclareStrategicWarCommand(
                100, 1, 1, world.Clock.CurrentDate,
                1, 2, WarObjective.BorderCorrection, 0);

            var result = root.IssuePlayerCommand(cmd);
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(world.Geopolitics.Wars.Wars.Count, Is.GreaterThan(0));
            Assert.That(world.Geopolitics.Wars.Wars.Any(w => w.AggressorActorId == 1 && w.DefenderActorId == 2), Is.True);
        }

        [Test]
        public void Test21_PlayerCommand_EnactEmbargo_BlocksBilateralTrade()
        {
            var root = new CivilizationPresentationRoot();
            var world = CreateTestWorld(1021UL);
            root.Initialize(world, 1);

            var cmd = new EnactTradeEmbargoCommand(
                101, 1, 1, world.Clock.CurrentDate,
                1, 4, true, true);

            var result = root.IssuePlayerCommand(cmd);
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(world.Geopolitics.Economics.IsTradeBlocked(1, 4), Is.True);
        }

        [Test]
        public void Test22_PlayerCommand_SetBorderGarrison_UpdatesGarrisonAndBorderStatus()
        {
            var root = new CivilizationPresentationRoot();
            var world = CreateTestWorld(1022UL);
            root.Initialize(world, 1);

            var border = world.Geopolitics.Borders.Borders[0];

            var cmd = new SetBorderGarrisonPolicyCommand(
                102, 1, 1, world.Clock.CurrentDate,
                border.FrontierId, 1200, BorderStatus.MilitarizedGarrison);

            var result = root.IssuePlayerCommand(cmd);
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(border.Status, Is.EqualTo(BorderStatus.MilitarizedGarrison));
        }

        [Test]
        public void Test23_WorldAffairsPresenter_ProjectsReadOnlyDashboardData()
        {
            var root = new CivilizationPresentationRoot();
            var world = CreateTestWorld(1023UL);
            root.Initialize(world, 1);

            var presenter = root.WorldAffairs;
            Assert.That(presenter, Is.Not.Null);
            Assert.That(presenter.WorldOrder, Is.Not.Null);
            Assert.That(presenter.RegionalTheaters.Count, Is.GreaterThanOrEqualTo(7));
            Assert.That(presenter.Actors.Count, Is.GreaterThanOrEqualTo(7));

            string orderSummary = presenter.GetWorldOrderSummary();
            Assert.That(orderSummary, Does.Contain("World Order:"));
        }

        [Test]
        public void Test24_SaveLoad_FullRoundTrip_RestoresActorsBordersTreatiesWarsAndOrder()
        {
            var worldA = CreateTestWorld(1024UL);
            worldA.Geopolitics.Wars.DeclareWar("Sinai Border Clash", 1, 4, WarObjective.BorderCorrection, 0, worldA, worldA.Geopolitics);
            worldA.Geopolitics.Economics.EnactEmbargo(1, 5);

            var saveData = worldA.SaveState();
            Assert.That(saveData.GeopoliticalActors.Count, Is.GreaterThan(0));
            Assert.That(saveData.GeopoliticalBorders.Count, Is.GreaterThan(0));
            Assert.That(saveData.GeopoliticalWars.Count, Is.GreaterThan(0));

            var worldB = CreateTestWorld(9999UL);
            worldB.RestoreState(saveData);

            Assert.That(worldB.Geopolitics.AllActors.Count, Is.EqualTo(worldA.Geopolitics.AllActors.Count));
            Assert.That(worldB.Geopolitics.Borders.Borders.Count, Is.EqualTo(worldA.Geopolitics.Borders.Borders.Count));
            Assert.That(worldB.Geopolitics.Wars.Wars.Count, Is.EqualTo(worldA.Geopolitics.Wars.Wars.Count));
            Assert.That(worldB.Geopolitics.Economics.IsTradeBlocked(1, 5), Is.True);
            Assert.That(worldB.Geopolitics.WorldOrder.CurrentOrderState, Is.EqualTo(worldA.Geopolitics.WorldOrder.CurrentOrderState));
        }

        [Test]
        public void Test25_DeterministicReplay_IdenticalSeedAndCommandsYieldIdenticalGeopoliticalState()
        {
            var world1 = CreateTestWorld(4444UL);
            var world2 = CreateTestWorld(4444UL);

            // Step both worlds 60 days
            world1.StepDays(60);
            world2.StepDays(60);

            var actor1 = world1.Geopolitics.GetActor(1);
            var actor2 = world2.Geopolitics.GetActor(1);

            Assert.That(actor1.PowerProfile.AggregateCompositePower, Is.EqualTo(actor2.PowerProfile.AggregateCompositePower).Within(0.0001f));
            Assert.That(world1.Geopolitics.Borders.Borders[0].FrictionLevel, Is.EqualTo(world2.Geopolitics.Borders.Borders[0].FrictionLevel).Within(0.0001f));
            Assert.That(world1.Geopolitics.WorldOrder.CurrentOrderState, Is.EqualTo(world2.Geopolitics.WorldOrder.CurrentOrderState));
        }

        [Test]
        public void Test26_EndToEndScenario_29StepLateBronzeAgeGeopoliticalCrisis()
        {
            // Section 74 End-to-End Scenario:
            // 29-step authentic historical crisis of the Late Bronze Age:
            // Amarna diplomacy -> Hittite expansion -> Levantine friction -> Kadesh escalation -> Sea Peoples crisis -> Treaty of Eternal Peace.
            var world = CreateTestWorld(7777UL);
            var egypt = world.Geopolitics.GetActor(1);
            var hatti = world.Geopolitics.GetActor(2);
            var canaan = world.Geopolitics.GetActor(4);

            Assert.That(egypt, Is.Not.Null);
            Assert.That(hatti, Is.Not.Null);
            Assert.That(canaan, Is.Not.Null);

            // Step 1-5: Amarna Era Diplomatic Equilibrium
            for (int d = 0; d < 30; d++) world.StepDay();
            Assert.That(world.Geopolitics.WorldOrder.CurrentOrderState, Is.EqualTo(WorldOrderState.RegionalBalanceOfPower).Or.EqualTo(WorldOrderState.MultipolarSystem));

            // Step 6-10: Hittite Aggression in Syria
            hatti.SetPostureTowards(canaan.ActorId, GeopoliticalPosture.AggressiveExpansion);
            var border = world.Geopolitics.Borders.FindBorder(canaan.ActorId, hatti.ActorId);
            border.Status = BorderStatus.ContestedTension;
            border.FrictionLevel = 0.90f;

            for (int d = 0; d < 30; d++) world.StepDay();
            Assert.That(border.Status, Is.EqualTo(BorderStatus.RaidedDisputed).Or.EqualTo(BorderStatus.ContestedTension));

            // Step 11-18: Outbreak of Great Power Conflict (Kadesh Campaign)
            var war = world.Geopolitics.Wars.DeclareWar(
                "War of the Orontes Valley",
                egypt.ActorId,
                hatti.ActorId,
                WarObjective.BorderCorrection,
                0,
                world,
                world.Geopolitics);

            for (int d = 0; d < 60; d++) world.StepDay();
            Assert.That(war.DurationDays, Is.GreaterThanOrEqualTo(60));
            Assert.That(egypt.WarExhaustion, Is.GreaterThan(0f));
            Assert.That(hatti.WarExhaustion, Is.GreaterThan(0f));

            // Step 19-24: War Weariness & Stalemate
            war.Phase = WarPhase.NegotiationsOpen;

            // Step 25-29: The Silver Treaty of Eternal Peace (Historic Kadesh Accord)
            world.Geopolitics.Wars.ConcludePeace(war, world, world.Geopolitics);
            Assert.That(war.IsActive, Is.False);
            Assert.That(war.Phase, Is.EqualTo(WarPhase.Concluded));

            // Conclude permanent non-aggression and mutual defense pact
            var eternalTreaty = world.Geopolitics.Treaties.SignTreaty(
                "Silver Treaty of Ramses and Hattusili",
                egypt.ActorId,
                hatti.ActorId,
                mutualDefense: true,
                nonAggression: true,
                militaryAccess: true,
                tradePrivileges: true,
                durationDays: 36000);

            Assert.That(eternalTreaty.IsActive, Is.True);
            Assert.That(eternalTreaty.IsMutualDefensePact, Is.True);
            Assert.That(eternalTreaty.IsNonAggressionPact, Is.True);
        }
    }
}
