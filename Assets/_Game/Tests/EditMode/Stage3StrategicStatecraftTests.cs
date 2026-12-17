using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Presentation.Commands;
using Game.Presentation.Strategy;
using Game.Presentation.UI;
using Game.Presentation.World;
using Game.Simulation.Engines;
using Game.Simulation.Governance;
using Game.Simulation.Government;
using Game.Simulation.Monuments;
using Game.Simulation.Politics;
using Game.Simulation.Strategy;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Stage3StrategicStatecraftTests
    {
        private static SimulationWorld CreateScenarioWorld(ulong seed = 4242UL)
        {
            return BronzeAgeNileScenario.CreateDefault(seed);
        }

        #region Architectural Decoupling & Invariants

        [Test]
        public void Test01_Architecture_SimulationStrategyDecoupledFromUnityEngine()
        {
            var strategyTypes = typeof(StrategicStatecraftSystem).Assembly.GetTypes()
                .Where(t => t.Namespace != null && t.Namespace.StartsWith("Game.Simulation.Strategy"))
                .ToList();

            Assert.That(strategyTypes, Is.Not.Empty);

            foreach (var type in strategyTypes)
            {
                foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    Assert.That(method.ReturnType.Namespace?.StartsWith("UnityEngine") ?? false, Is.False,
                        $"Method {method.Name} on {type.Name} must not return UnityEngine type.");

                    foreach (var param in method.GetParameters())
                    {
                        Assert.That(param.ParameterType.Namespace?.StartsWith("UnityEngine") ?? false, Is.False,
                            $"Parameter {param.Name} on {method.Name} in {type.Name} must not be a UnityEngine type.");
                    }
                }

                foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    Assert.That(field.FieldType.Namespace?.StartsWith("UnityEngine") ?? false, Is.False,
                        $"Field {field.Name} on {type.Name} must not be a UnityEngine type.");
                }
            }
        }

        #endregion

        #region Strategic Intent & Indicators

        [Test]
        public void Test02_StrategicIntent_ProgressEvaluationDerivedFromSimulationMetrics()
        {
            var intent = new StrategicIntent(
                1, 1, 10,
                new HistoricalDate(-1250, 1, 1),
                StrategicHorizon.MediumTerm,
                StrategicDomain.Agriculture,
                "Expand Grain Security to 80%",
                StrategicPriorityLevel.High,
                IndicatorMetricType.FoodSecurity.ToString(),
                0.80f,
                0.40f);

            Assert.That(intent.Status, Is.EqualTo(IntentStatus.Active));
            Assert.That(intent.CurrentProgress, Is.EqualTo(0f));

            // Metric improves to 0.60 (midpoint)
            intent.UpdateProgress(0.60f);
            Assert.That(intent.CurrentProgress, Is.EqualTo(0.50f).Within(0.001f));
            Assert.That(intent.Status, Is.EqualTo(IntentStatus.Active));

            // Metric reaches target 0.80
            intent.UpdateProgress(0.80f);
            Assert.That(intent.CurrentProgress, Is.EqualTo(1.00f).Within(0.001f));
            Assert.That(intent.Status, Is.EqualTo(IntentStatus.Completed));
            Assert.That(intent.TerminationReason, Does.Contain("successfully fulfilled"));
        }

        [Test]
        public void Test03_NationalPriorityProfile_TradeoffsGeneratedWithoutMagicalBonuses()
        {
            var profile = new NationalPriorityProfile();
            profile.SetPriority(StrategicDomain.Military, StrategicPriorityLevel.Paramount);
            profile.SetPriority(StrategicDomain.Agriculture, StrategicPriorityLevel.Low);

            Assert.That(profile.GetPriorityWeight(StrategicDomain.Military), Is.EqualTo(1.0f));
            Assert.That(profile.GetPriorityWeight(StrategicDomain.Agriculture), Is.EqualTo(0.25f));

            var tradeoffs = profile.EvaluateActiveTradeoffs();
            Assert.That(tradeoffs, Is.Not.Empty);

            bool hasLaborDeficit = tradeoffs.Any(t => t.Type == TradeoffType.LaborDeficit);
            Assert.That(hasLaborDeficit, Is.True, "Elevating military while lowering agriculture must diagnose LaborDeficit tradeoff.");
        }

        [Test]
        public void Test04_StrategicPlan_StepDependencySequencingAndMilestones()
        {
            var plan = new StrategicPlan(
                1, 100, 1,
                "Nile Irrigation Master Plan",
                "Construct dikes and expand agricultural silos",
                StrategicHorizon.MediumTerm,
                new HistoricalDate(-1250, 1, 1),
                5);

            var step1 = new PlanStep(1, 1, 1, "Survey Canal Routes", "SurveyLandCommand", 1, 1f, 50f, 20f, 60);
            var step2 = new PlanStep(2, 1, 2, "Excavate Basin Canal", "ExcavateCanalCommand", 1, 2f, 150f, 80f, 180);
            step2.Dependencies.Add(1); // Depends on step 1

            plan.AddStep(step1);
            plan.AddStep(step2);

            Assert.That(plan.CommittedSilverDeben, Is.EqualTo(200f));
            Assert.That(plan.CommittedGrainTons, Is.EqualTo(100f));
            Assert.That(plan.Progress01, Is.EqualTo(0f));

            // Step 2 cannot be ready before Step 1 completes
            var readySteps = plan.GetNextReadySteps();
            Assert.That(readySteps.Count, Is.EqualTo(1));
            Assert.That(readySteps[0].StepId, Is.EqualTo(1u));

            // Complete Step 1
            plan.CompleteStep(1, new HistoricalDate(-1249, 1, 1));
            Assert.That(step1.IsCompleted, Is.True);
            Assert.That(plan.SunkCostSilverDeben, Is.EqualTo(50f));
            Assert.That(plan.Progress01, Is.EqualTo(0.5f));

            // Now Step 2 must become ready
            readySteps = plan.GetNextReadySteps();
            Assert.That(readySteps.Count, Is.EqualTo(1));
            Assert.That(readySteps[0].StepId, Is.EqualTo(2u));

            // Complete Step 2
            plan.CompleteStep(2, new HistoricalDate(-1248, 1, 1));
            Assert.That(plan.IsCompleted, Is.True);
            Assert.That(plan.Progress01, Is.EqualTo(1.0f));
        }

        [Test]
        public void Test05_StrategicIndicators_EvaluatesAllDimensionsDirectlyFromWorldState()
        {
            var world = CreateScenarioWorld();
            var indicators = StrategicIndicatorEngine.EvaluateKingdom(world, 1);

            Assert.That(indicators.FoodSecurity, Is.InRange(0.05f, 1.0f));
            Assert.That(indicators.FiscalStability, Is.InRange(0.05f, 1.0f));
            Assert.That(indicators.AdministrativeCapacity, Is.InRange(0.05f, 1.0f));
            Assert.That(indicators.MilitaryReadiness, Is.InRange(0.05f, 1.0f));
            Assert.That(indicators.TradeConnectivity, Is.InRange(0.05f, 1.0f));
            Assert.That(indicators.ScientificCapability, Is.InRange(0.05f, 1.0f));
            Assert.That(indicators.InfrastructureResilience, Is.InRange(0.05f, 1.0f));
            Assert.That(indicators.PublicHealth, Is.InRange(0.05f, 1.0f));
            Assert.That(indicators.DiplomaticSecurity, Is.InRange(0.05f, 1.0f));
            Assert.That(indicators.CulturalCohesion, Is.InRange(0.05f, 1.0f));
        }

        [Test]
        public void Test06_StrategicResilience_DiagnosesChokepointsAndBufferDepletion()
        {
            var world = CreateScenarioWorld();
            var polity = world.GetPolity(1);
            polity.GranaryGrainTons = 10f; // Extremely low food reserves

            var report = StrategicResilienceEvaluator.EvaluateResilience(world, 1);
            Assert.That(report.GranaryEmergencyBufferMonths, Is.LessThan(2.0f));
            Assert.That(report.CriticalDependencies.Any(d => d.Contains("Granary")), Is.True);
            Assert.That(report.StructuralVulnerabilities.Any(v => v.Contains("starvation")), Is.True);
        }

        [Test]
        public void Test07_AiStrategicActor_StrictParityNoFreeResources()
        {
            var world = CreateScenarioWorld();
            var actor = new AiStrategicActor(2, StrategicPersonality.Militaristic);

            // Give AI polity 0 silver and 0 grain
            var aiPolity = world.GetPolity(2);
            if (aiPolity != null)
            {
                aiPolity.TreasurySilverDeben = 0f;
                aiPolity.GranaryGrainTons = 0f;
            }

            actor.StepStrategyCycle(world, world.Clock.CurrentDate);

            // Verify AI does not magically gain free resources
            if (aiPolity != null)
            {
                Assert.That(aiPolity.TreasurySilverDeben, Is.EqualTo(0f));
                Assert.That(aiPolity.GranaryGrainTons, Is.EqualTo(0f));
            }
        }

        #endregion

        #region Strategic Commands & Presentation

        [Test]
        public void Test08_StrategicCommands_ValidationAndExecutionPipeline()
        {
            var world = CreateScenarioWorld();
            var processor = new CommandProcessor();

            // 1. Formulate Intent Command
            var intentCmd = new FormulateStrategicIntentCommand(
                101, 1, 1, world.Clock.CurrentDate,
                "Achieve Famine Immunity",
                StrategicHorizon.LongTerm,
                StrategicDomain.Agriculture,
                StrategicPriorityLevel.Paramount,
                IndicatorMetricType.FoodSecurity,
                0.90f,
                0.45f,
                world.Clock.CurrentDate.Year + 10);

            var res1 = processor.ExecuteCommand(world, intentCmd);
            Assert.That(res1.IsSuccess, Is.True);
            Assert.That(world.Strategy.ActiveIntents.Count, Is.EqualTo(1));
            Assert.That(world.Strategy.ActiveIntents[0].Objective, Is.EqualTo("Achieve Famine Immunity"));

            // 2. Adopt Plan Command
            var step1 = new PlanStep(1, 1, 1, "Dig Canals", "Dig", 1, 1f, 100f, 50f, 90);
            var adoptPlanCmd = new AdoptStrategicPlanCommand(
                102, 1, 1, world.Clock.CurrentDate,
                "Grand Nile Canal Expansion",
                StrategicDomain.Agriculture,
                StrategicHorizon.MediumTerm,
                world.Clock.CurrentDate.Year + 5,
                new List<PlanStep> { step1 },
                world.Strategy.ActiveIntents[0].IntentId);

            var res2 = processor.ExecuteCommand(world, adoptPlanCmd);
            Assert.That(res2.IsSuccess, Is.True);
            Assert.That(world.Strategy.ActivePlans.Count, Is.EqualTo(1));

            // 3. Adapt Plan Command
            var adaptCmd = new AdaptStrategicPlanCommand(
                103, 1, 1, world.Clock.CurrentDate,
                world.Strategy.ActivePlans[0].PlanId,
                "Reinforce northern dikes due to silt deposition");

            var res3 = processor.ExecuteCommand(world, adaptCmd);
            Assert.That(res3.IsSuccess, Is.True);
            Assert.That(world.Strategy.ActivePlans[0].StatusNarrative, Does.Contain("Reinforce northern dikes"));

            // 4. Set National Priorities Command
            var prio = new NationalPriorityProfile();
            prio.SetPriority(StrategicDomain.Agriculture, StrategicPriorityLevel.Paramount);
            prio.SetPriority(StrategicDomain.Trade, StrategicPriorityLevel.High);

            var prioCmd = new SetNationalPrioritiesCommand(104, 1, 1, world.Clock.CurrentDate, prio);
            var res4 = processor.ExecuteCommand(world, prioCmd);
            Assert.That(res4.IsSuccess, Is.True);
            Assert.That(world.Strategy.Priorities.GetPriority(StrategicDomain.Agriculture), Is.EqualTo(StrategicPriorityLevel.Paramount));
        }

        [Test]
        public void Test09_StrategicProjectionEngine_ReadOnlyMultiHorizonUncertainty()
        {
            var world = CreateScenarioWorld();
            float initialTreasury = world.GetPolity(1).TreasurySilverDeben;
            float initialGrain = world.GetPolity(1).GranaryGrainTons;

            var outlook = StrategicProjectionEngine.GenerateOutlook(world, 1);

            Assert.That(outlook, Is.Not.Null);
            Assert.That(outlook.Trajectories.Count, Is.GreaterThanOrEqualTo(6));

            // Trajectories must show widening uncertainty bands across time
            var foodTraj = outlook.Trajectories[IndicatorMetricType.FoodSecurity];
            Assert.That(foodTraj.Trajectory.Count, Is.EqualTo(4)); // +1, +5, +20, +50 yrs

            float spread1Yr = foodTraj.Trajectory[0].UpperBound - foodTraj.Trajectory[0].LowerBound;
            float spread50Yr = foodTraj.Trajectory[3].UpperBound - foodTraj.Trajectory[3].LowerBound;
            Assert.That(spread50Yr, Is.GreaterThan(spread1Yr), "Uncertainty band must widen over longer horizons.");

            // Strict Read-Only Invariant: Simulation state must not change
            Assert.That(world.GetPolity(1).TreasurySilverDeben, Is.EqualTo(initialTreasury));
            Assert.That(world.GetPolity(1).GranaryGrainTons, Is.EqualTo(initialGrain));
        }

        [Test]
        public void Test10_StrategicCounterfactualService_BoundedComparativeAnalysis()
        {
            var world = CreateScenarioWorld();
            var alternatives = StrategicCounterfactualService.EvaluateAlternativeStrategies(world, 1);

            Assert.That(alternatives.Count, Is.EqualTo(4));
            Assert.That(alternatives.Any(a => a.Title.Contains("Status Quo")), Is.True);
            Assert.That(alternatives.Any(a => a.Title.Contains("Agrarian")), Is.True);
            Assert.That(alternatives.Any(a => a.Title.Contains("Martial")), Is.True);
            Assert.That(alternatives.Any(a => a.Title.Contains("Maritime")), Is.True);

            foreach (var alt in alternatives)
            {
                Assert.That(alt.TradeoffsAndOpportunityCosts, Is.Not.Empty);
                Assert.That(alt.PrimaryBenefits, Is.Not.Empty);
                Assert.That(alt.ViabilityRating01, Is.InRange(0.0f, 1.0f));
            }
        }

        [Test]
        public void Test11_StrategicCouncilEngine_MinisterialOpinionsAndStructuredDisagreements()
        {
            var world = CreateScenarioWorld();
            world.Strategy.Priorities.SetPriority(StrategicDomain.Military, StrategicPriorityLevel.Paramount);
            world.Strategy.Priorities.SetPriority(StrategicDomain.Economy, StrategicPriorityLevel.Paramount);

            var council = StrategicCouncilEngine.EvaluateCouncil(world, 1);

            Assert.That(council.Ministers.Count, Is.EqualTo(4));
            Assert.That(council.Ministers.Any(m => m.Role == CouncilMinisterRole.General), Is.True);
            Assert.That(council.Ministers.Any(m => m.Role == CouncilMinisterRole.Treasurer), Is.True);
            Assert.That(council.Ministers.Any(m => m.Role == CouncilMinisterRole.HighPriest), Is.True);
            Assert.That(council.Ministers.Any(m => m.Role == CouncilMinisterRole.ChiefArchitect), Is.True);

            // Competing priorities between General and Treasurer generate active disagreement
            Assert.That(council.ActiveDisagreements.Count, Is.GreaterThan(0));
            Assert.That(council.ActiveDisagreements[0].ClashSubject, Does.Contain("Appropriations vs Treasury"));
            Assert.That(council.CouncilConsensus01, Is.LessThan(0.90f), "Ministerial clash must lower council consensus.");
        }

        [Test]
        public void Test12_StrategicCouncilPresenter_UIReadModelIntegration()
        {
            var world = CreateScenarioWorld();
            var presenter = new StrategicCouncilPresenter();

            presenter.Refresh(world);

            Assert.That(presenter.CouncilReport, Is.Not.Null);
            Assert.That(presenter.Outlook, Is.Not.Null);
            Assert.That(presenter.AlternativeScenarios, Is.Not.Empty);
            Assert.That(presenter.GetCouncilConsensusSummary(), Does.Contain("Royal Council Consensus:"));
            Assert.That(presenter.GetOutlookSummary(), Does.Contain("Food Buffer:"));
            Assert.That(presenter.GetResilienceSummary(), Does.Contain("Emergency Granary Buffer:"));
        }

        #endregion

        #region Institutional Memory & Dynastic Legacy

        [Test]
        public void Test13_InstitutionalMemory_AccumulatesExperienceAndInformsDecisions()
        {
            var memory = new InstitutionalMemorySystem();
            memory.RecordMemory(
                1,
                InstitutionCategory.TempleEstateAdministration,
                new HistoricalDate(-1250, 1, 1),
                "Canal Inundation Dredging Program",
                "Periodic basin clearing improved silt deposition and boosted emmer crop yield by 15%.",
                true,
                0.20f);

            Assert.That(memory.Records.Count, Is.EqualTo(1));
            float wisdom = memory.CalculateInstitutionalWisdom(1, InstitutionCategory.TempleEstateAdministration);
            Assert.That(wisdom, Is.GreaterThan(0f));
        }

        [Test]
        public void Test14_RulerStrategicMemory_DynasticInheritanceModifier()
        {
            var rulerMem = new RulerStrategicMemory();
            rulerMem.RecordDeed(
                10,
                new HistoricalDate(-1245, 1, 1),
                StrategicDomain.Agriculture,
                "The Great Granary Decree",
                "Constructed 12 royal silos in Memphis to safeguard against famine.",
                0.25f,
                true);

            Assert.That(rulerMem.Deeds.Count, Is.EqualTo(1));
            float inheritanceMod = rulerMem.CalculateDynasticInheritanceModifier(10);
            Assert.That(inheritanceMod, Is.GreaterThan(0.05f), "Glorious ruler deed must grant dynastic inheritance bonus to successor.");
        }

        [Test]
        public void Test15_CivilizationPresentationRoot_CouncilIntegration()
        {
            var world = CreateScenarioWorld();
            var root = new CivilizationPresentationRoot();
            root.Initialize(world, 1);

            Assert.That(root.Council, Is.Not.Null);
            Assert.That(root.Council.PlayerKingdomId, Is.EqualTo(1u));

            // Issue a priority command through root
            var prio = new NationalPriorityProfile();
            prio.SetPriority(StrategicDomain.Trade, StrategicPriorityLevel.Paramount);
            var cmd = new SetNationalPrioritiesCommand(105, 1, 1, world.Clock.CurrentDate, prio);

            var res = root.IssuePlayerCommand(cmd);
            Assert.That(res.IsSuccess, Is.True);
            Assert.That(root.Council.Priorities.GetPriority(StrategicDomain.Trade), Is.EqualTo(StrategicPriorityLevel.Paramount));
        }

        #endregion

        #region Save / Load & Replay Parity

        [Test]
        public void Test16_SaveLoad_LosslessStrategicStatecraftRestoration()
        {
            var world = CreateScenarioWorld();
            var strat = world.Strategy;

            strat.FormulateIntent(
                "SaveLoad Verification Intent",
                StrategicHorizon.MediumTerm,
                StrategicDomain.Economy,
                StrategicPriorityLevel.High,
                IndicatorMetricType.FiscalStability,
                0.85f,
                0.50f,
                -1240);

            var step = new PlanStep(1, 1, 1, "SaveLoad Step", "Action", 1, 1f, 100f, 50f, 30);
            strat.AdoptPlan(
                "SaveLoad Plan",
                StrategicDomain.Economy,
                StrategicHorizon.Immediate,
                -1245,
                new List<PlanStep> { step });

            strat.InstitutionalMemory.RecordMemory(
                1,
                InstitutionCategory.CustomsAndHarborAuthority,
                world.Clock.CurrentDate,
                "Harbor Memory",
                "Deep water berths enabled Phoenician cedar imports.",
                true,
                0.15f);

            strat.RulerMemory.RecordDeed(
                1,
                world.Clock.CurrentDate,
                StrategicDomain.Culture,
                "Great Pylon of Amun",
                "Dedicated magnificent limestone temple façade.",
                0.20f,
                true);

            // Save world
            var saveData = SaveLoadCoordinator.Save(world);
            Assert.That(saveData.StrategicIntents.Count, Is.EqualTo(1));
            Assert.That(saveData.StrategicPlans.Count, Is.EqualTo(1));
            Assert.That(saveData.PlanSteps.Count, Is.EqualTo(1));
            Assert.That(saveData.InstitutionalMemories.Count, Is.EqualTo(1));
            Assert.That(saveData.RulerDeeds.Count, Is.EqualTo(1));

            // Create blank world and restore
            var restoredWorld = new SimulationWorld(4242UL, new HistoricalDate(-1250, 1, 1));
            SaveLoadCoordinator.Restore(restoredWorld, saveData);

            Assert.That(restoredWorld.Strategy.ActiveIntents.Count, Is.EqualTo(1));
            Assert.That(restoredWorld.Strategy.ActiveIntents[0].Objective, Is.EqualTo("SaveLoad Verification Intent"));
            Assert.That(restoredWorld.Strategy.ActivePlans.Count, Is.EqualTo(1));
            Assert.That(restoredWorld.Strategy.ActivePlans[0].Title, Is.EqualTo("SaveLoad Plan"));
            Assert.That(restoredWorld.Strategy.ActivePlans[0].Steps.Count, Is.EqualTo(1));
            Assert.That(restoredWorld.Strategy.InstitutionalMemory.Records.Count, Is.EqualTo(1));
            Assert.That(restoredWorld.Strategy.RulerMemory.Deeds.Count, Is.EqualTo(1));
        }

        [Test]
        public void Test17_DeterministicReplay_IdenticalStrategyProducesIdenticalState()
        {
            var world1 = CreateScenarioWorld(9999UL);
            var world2 = CreateScenarioWorld(9999UL);

            var cmd1 = new FormulateStrategicIntentCommand(
                1, 1, 1, world1.Clock.CurrentDate,
                "Nile Food Security",
                StrategicHorizon.MediumTerm,
                StrategicDomain.Agriculture,
                StrategicPriorityLevel.Paramount,
                IndicatorMetricType.FoodSecurity,
                0.80f,
                0.40f,
                -1245);

            var p1 = new CommandProcessor();
            var p2 = new CommandProcessor();

            p1.ExecuteCommand(world1, cmd1);
            p2.ExecuteCommand(world2, cmd1);

            world1.StepDays(360);
            world2.StepDays(360);

            var ind1 = StrategicIndicatorEngine.EvaluateKingdom(world1, 1);
            var ind2 = StrategicIndicatorEngine.EvaluateKingdom(world2, 1);

            Assert.That(ind1.FoodSecurity, Is.EqualTo(ind2.FoodSecurity));
            Assert.That(ind1.FiscalStability, Is.EqualTo(ind2.FiscalStability));
            Assert.That(world1.GetPolity(1).TreasurySilverDeben, Is.EqualTo(world2.GetPolity(1).TreasurySilverDeben));
            Assert.That(world1.GetPolity(1).GranaryGrainTons, Is.EqualTo(world2.GetPolity(1).GranaryGrainTons));
        }

        #endregion

        #region Master 20-Step End-to-End Scenario

        [Test]
        public void Test18_Complete20StepScenario_FromFoodInsecurityToDynasticLegacy()
        {
            // 1. Initial baseline: Setup world
            var world = CreateScenarioWorld(12345UL);
            var polity = world.GetPolity(1);
            var root = new CivilizationPresentationRoot();
            root.Initialize(world, 1);

            // Deplete granary to simulate baseline food insecurity
            polity.GranaryGrainTons = 40f;

            // 2. Player observes situation via Dashboard and Council
            root.RefreshAllViews();
            var baselineResilience = root.Council.Resilience;
            Assert.That(baselineResilience.GranaryEmergencyBufferMonths, Is.LessThan(3.0f));

            // 3. Player formulates "Sovereign Famine Immunity" Strategic Intent
            var intentCmd = new FormulateStrategicIntentCommand(
                201, 1, 1, world.Clock.CurrentDate,
                "Sovereign Famine Immunity",
                StrategicHorizon.MediumTerm,
                StrategicDomain.Agriculture,
                StrategicPriorityLevel.Paramount,
                IndicatorMetricType.FoodSecurity,
                0.85f,
                0.35f,
                world.Clock.CurrentDate.Year + 5);
            var resIntent = root.IssuePlayerCommand(intentCmd);
            Assert.That(resIntent.IsSuccess, Is.True);

            // 4. Player sets National Priorities (Paramount: Agriculture, High: Infrastructure, Moderate: Military)
            var priorities = new NationalPriorityProfile();
            priorities.SetPriority(StrategicDomain.Agriculture, StrategicPriorityLevel.Paramount);
            priorities.SetPriority(StrategicDomain.Infrastructure, StrategicPriorityLevel.High);
            priorities.SetPriority(StrategicDomain.Military, StrategicPriorityLevel.Moderate);

            var prioCmd = new SetNationalPrioritiesCommand(202, 1, 1, world.Clock.CurrentDate, priorities);
            var resPrio = root.IssuePlayerCommand(prioCmd);
            Assert.That(resPrio.IsSuccess, Is.True);

            // 5. Player adopts multi-step Strategic Plan (Step 1: Dredge canal, Step 2: Build granary silo, Step 3: Subsidize emmer crop)
            var step1 = new PlanStep(1, 1, 1, "Dredge Inundation Canal", "DredgeCanal", 1, 1f, 150f, 60f, 60);
            var step2 = new PlanStep(2, 1, 2, "Construct Royal Granary Silos", "ConstructSilos", 1, 2f, 250f, 100f, 120);
            step2.Dependencies.Add(1);

            var adoptCmd = new AdoptStrategicPlanCommand(
                203, 1, 1, world.Clock.CurrentDate,
                "Basin Expansion & Granary Construction Program",
                StrategicDomain.Agriculture,
                StrategicHorizon.MediumTerm,
                world.Clock.CurrentDate.Year + 4,
                new List<PlanStep> { step1, step2 },
                world.Strategy.ActiveIntents[0].IntentId);
            var resPlan = root.IssuePlayerCommand(adoptCmd);
            Assert.That(resPlan.IsSuccess, Is.True);

            // 6. Resources committed
            var plan = world.Strategy.ActivePlans[0];
            Assert.That(plan.CommittedSilverDeben, Is.EqualTo(400f));
            Assert.That(plan.CommittedGrainTons, Is.EqualTo(160f));

            // 7. Step 1 executes successfully
            plan.CompleteStep(1, world.Clock.CurrentDate);
            Assert.That(step1.IsCompleted, Is.True);
            Assert.That(plan.SunkCostSilverDeben, Is.EqualTo(150f));

            // 8. Unexpected drought occurs: low flood
            world.StepDays(120);

            // 9. Granary buffer deteriorates; report received
            root.RefreshAllViews();
            Assert.That(root.Council.Outlook.StrategicRiskWarnings.Count, Is.GreaterThan(0));

            // 10. Advisors clash (Treasurer wants budget cuts, Architect urges continuing silos)
            var councilReport = root.Council.CouncilReport;
            Assert.That(councilReport.Ministers.Count, Is.EqualTo(4));

            // 11. Player adapts plan: issues adaptation decree
            var adaptCmd = new AdaptStrategicPlanCommand(
                204, 1, 1, world.Clock.CurrentDate,
                plan.PlanId,
                "Expedite granary silos using emergency treasury allocation");
            var resAdapt = root.IssuePlayerCommand(adaptCmd);
            Assert.That(resAdapt.IsSuccess, Is.True);

            // 12. Step 2 (Granary Silos) completes
            plan.CompleteStep(2, world.Clock.CurrentDate);
            Assert.That(step2.IsCompleted, Is.True);
            Assert.That(plan.IsCompleted, Is.True);

            // 13. Harvest deposits grain into royal granary; FoodSecurity indicator rises
            polity.GranaryGrainTons += 800f; // Harvest surplus deposited
            world.Strategy.ExecuteMonthlyStep();

            var newIndicators = StrategicIndicatorEngine.EvaluateKingdom(world, 1);
            Assert.That(newIndicators.FoodSecurity, Is.GreaterThan(0.60f));

            // 14. Tradeoffs observed
            var tradeoffs = world.Strategy.Priorities.EvaluateActiveTradeoffs();
            Assert.That(tradeoffs, Is.Not.Null);

            // 15. Strategic Intent updates progress
            var intent = world.Strategy.ActiveIntents[0];
            Assert.That(intent.CurrentProgress, Is.GreaterThan(0.50f));

            // 16. Sovereign deed recorded in RulerStrategicMemory
            world.Strategy.RulerMemory.RecordDeed(
                1,
                world.Clock.CurrentDate,
                StrategicDomain.Agriculture,
                "Sovereign Famine Immunity Decree",
                "Built royal silos and safeguarded the Two Lands from famine.",
                0.30f,
                true);
            Assert.That(world.Strategy.RulerMemory.Deeds.Count, Is.EqualTo(1));

            // 17. Chronicle logs the historical statecraft arc
            Assert.That(world.Chronicle.AllRecords.Any(r => r.NarrativeSummary.Contains("Strategic")), Is.True);

            // 18. Successor inherits dynastic wisdom bonus
            float dynasticMod = world.Strategy.RulerMemory.CalculateDynasticInheritanceModifier(1);
            Assert.That(dynasticMod, Is.GreaterThan(0.05f));

            // 19. Save/Load roundtrip preserves entire statecraft continuum
            var saveDto = SaveLoadCoordinator.Save(world);
            var restoredWorld = new SimulationWorld(12345UL, new HistoricalDate(-1250, 1, 1));
            SaveLoadCoordinator.Restore(restoredWorld, saveDto);
            Assert.That(restoredWorld.Strategy.ActivePlans[0].IsCompleted, Is.True);
            Assert.That(restoredWorld.Strategy.RulerMemory.Deeds.Count, Is.EqualTo(1));

            // 20. Deterministic replay reproduces result
            var replayWorld = CreateScenarioWorld(12345UL);
            replayWorld.GetPolity(1).GranaryGrainTons = 40f;
            var replayRoot = new CivilizationPresentationRoot();
            replayRoot.Initialize(replayWorld, 1);
            replayRoot.IssuePlayerCommand(intentCmd);
            replayRoot.IssuePlayerCommand(prioCmd);
            replayRoot.IssuePlayerCommand(adoptCmd);
            replayRoot.IssuePlayerCommand(adaptCmd);

            Assert.That(replayWorld.Strategy.ActivePlans.Count, Is.EqualTo(world.Strategy.ActivePlans.Count));
            Assert.That(replayWorld.Strategy.ActiveIntents.Count, Is.EqualTo(world.Strategy.ActiveIntents.Count));
        }

        [Test]
        public void Test19_StrategicResilience_MonocultureRiskAndShockSurvivability()
        {
            var world = CreateScenarioWorld();

            float droughtSurvivability = StrategicResilienceEvaluator.EvaluateShockSurvivability(
                world, 1, ShockType.DroughtFamine, out string droughtAppraisal);

            Assert.That(droughtSurvivability, Is.InRange(0.05f, 1.0f));
            Assert.That(droughtAppraisal, Is.Not.Empty);

            float invasionSurvivability = StrategicResilienceEvaluator.EvaluateShockSurvivability(
                world, 1, ShockType.FrontierInvasion, out string invasionAppraisal);

            Assert.That(invasionSurvivability, Is.InRange(0.05f, 1.0f));
            Assert.That(invasionAppraisal, Is.Not.Empty);

            float blockadeSurvivability = StrategicResilienceEvaluator.EvaluateShockSurvivability(
                world, 1, ShockType.TradeBlockade, out string blockadeAppraisal);

            Assert.That(blockadeSurvivability, Is.InRange(0.05f, 1.0f));
            Assert.That(blockadeAppraisal, Is.Not.Empty);
        }

        [Test]
        public void Test20_StrategicStatecraftSystem_ClearAllAndResetInvariants()
        {
            var world = CreateScenarioWorld();
            var strat = world.Strategy;

            strat.FormulateIntent(
                "Reset Test Intent",
                StrategicHorizon.Immediate,
                StrategicDomain.Health,
                StrategicPriorityLevel.High,
                IndicatorMetricType.PublicHealth,
                0.95f, 0.50f, -1245);

            strat.AdoptPlan("Reset Plan", StrategicDomain.Health, StrategicHorizon.Immediate, -1245);
            strat.Priorities.SetPriority(StrategicDomain.Health, StrategicPriorityLevel.Paramount);

            Assert.That(strat.ActiveIntents.Count, Is.EqualTo(1));
            Assert.That(strat.ActivePlans.Count, Is.EqualTo(1));

            strat.ClearAll();

            Assert.That(strat.ActiveIntents, Is.Empty);
            Assert.That(strat.ActivePlans, Is.Empty);
            Assert.That(strat.InstitutionalMemory.Records, Is.Empty);
            Assert.That(strat.RulerMemory.Deeds, Is.Empty);
            Assert.That(strat.NextIntentId, Is.EqualTo(1u));
            Assert.That(strat.NextPlanId, Is.EqualTo(1u));
            Assert.That(strat.NextStepId, Is.EqualTo(1u));
            Assert.That(strat.Priorities.GetPriority(StrategicDomain.Economy), Is.EqualTo(StrategicPriorityLevel.Moderate));
            Assert.That(strat.Priorities.GetPriority(StrategicDomain.Health), Is.EqualTo(StrategicPriorityLevel.High));
        }

        #endregion
    }
}
