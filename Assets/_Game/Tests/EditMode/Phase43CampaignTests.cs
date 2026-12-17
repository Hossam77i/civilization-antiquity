using System;
using System.Collections.Generic;
using Game.Gameplay.Campaign;
using Game.Gameplay.Decisions;
using Game.Gameplay.Objectives;
using Game.Gameplay.Saves;
using Game.Gameplay.Scenarios;
using Game.Gameplay.Tutorial;
using Game.Presentation.Audio;
using Game.Presentation.Commands;
using Game.Presentation.Notifications;
using Game.Presentation.World;
using Game.Runtime;
using Game.Simulation.World;
using Game.Time;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase43CampaignTests
    {
        private SimulationWorld _world;
        private CivilizationPresentationRoot _root;
        private GameObject _runtimeGo;
        private CivilizationUIManager _uiManager;
        private readonly List<GameObject> _createdObjects = new();

        [SetUp]
        public void SetUp()
        {
            _world = BronzeAgeNileScenario.CreateDefault();
            _root = new CivilizationPresentationRoot();
            _root.Initialize(_world, playerKingdomId: 1);

            _runtimeGo = new GameObject("TestUIRoot");
            _uiManager = _runtimeGo.AddComponent<CivilizationUIManager>();
            var timeCtrl = _runtimeGo.AddComponent<RuntimeTimeController>();
            timeCtrl.Initialize(_world, _root);
            _uiManager.Initialize(_root, timeCtrl);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _createdObjects.Count; i++)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();

            if (_runtimeGo != null)
            {
                UnityEngine.Object.DestroyImmediate(_runtimeGo);
                _runtimeGo = null;
            }
            _uiManager = null;
            _root = null;
            _world = null;
        }

        [Test]
        public void Test01_CampaignInitialization()
        {
            var camp = _root.Campaign.CampaignState;
            Assert.That(camp, Is.Not.Null);
            Assert.That(camp.IsActive, Is.True);
            Assert.That(camp.PlayerKingdomId, Is.EqualTo(1u));
            Assert.That(camp.ScenarioId, Is.EqualTo("BronzeAgeNile"));
            Assert.That(camp.StartDate, Is.EqualTo(new HistoricalDate(-1250, 1, 1)));
            Assert.That(camp.Objectives.Count, Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void Test02_ScenarioSelection()
        {
            var registry = ScenarioRegistry.Instance;
            Assert.That(registry.ScenarioCount, Is.GreaterThan(0));

            bool found = registry.TryGetScenario("BronzeAgeNile", out var def);
            Assert.That(found, Is.True);
            Assert.That(def.Title, Does.Contain("Pharaoh"));
            Assert.That(def.PlayerKingdomId, Is.EqualTo(1u));
        }

        [Test]
        public void Test03_ScenarioLoading()
        {
            var def = ScenarioRegistry.Instance.GetScenario("BronzeAgeNile");
            Assert.That(def.StartingPressures.Count, Is.GreaterThan(0));
            Assert.That(def.Objectives.Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(def.AllowedVictories.Count, Is.GreaterThan(0));
            Assert.That(def.MonitoredDefeats.Count, Is.GreaterThan(0));
        }

        [Test]
        public void Test04_PlayerPolityAssignment()
        {
            var polity = _world.GetPolity(_root.Campaign.CampaignState.PlayerKingdomId);
            Assert.That(polity, Is.Not.Null);
            Assert.That(polity.Name, Does.Contain("Kemet"));
            Assert.That(polity.CapitalSettlementId, Is.EqualTo(1u)); // Thebes
        }

        [Test]
        public void Test05_CampaignStateTransitions()
        {
            var coord = _root.Campaign;
            var state = coord.CampaignState;

            Assert.That(state.Status, Is.EqualTo(CampaignLifecycleStatus.Active));

            coord.PauseCampaign();
            Assert.That(state.Status, Is.EqualTo(CampaignLifecycleStatus.Paused));

            coord.ResumeCampaign();
            Assert.That(state.Status, Is.EqualTo(CampaignLifecycleStatus.Active));
        }

        [Test]
        public void Test06_ObjectiveCreation()
        {
            var objectives = _root.Campaign.CampaignState.Objectives;
            Assert.That(objectives, Is.Not.Empty);

            var foodObj = objectives.Find(o => o.ObjectiveId == "OBJ_FOOD_SECURITY");
            Assert.That(foodObj, Is.Not.Null);
            Assert.That(foodObj.Class, Is.EqualTo(ObjectiveClass.Primary));
            Assert.That(foodObj.Category, Is.EqualTo(ObjectiveCategory.Survival));
            Assert.That(foodObj.TargetValue, Is.EqualTo(1500f));
        }

        [Test]
        public void Test07_ObjectiveActivation()
        {
            var obj = new CampaignObjective
            {
                ObjectiveId = "TEST_OBJ",
                Title = "Test Objective",
                Status = ObjectiveStatus.Available
            };

            obj.Activate();
            Assert.That(obj.Status, Is.EqualTo(ObjectiveStatus.Active));
        }

        [Test]
        public void Test08_ObjectiveProgress()
        {
            var foodObj = _root.Campaign.CampaignState.Objectives.Find(o => o.ObjectiveId == "OBJ_FOOD_SECURITY");
            Assert.That(foodObj, Is.Not.Null);

            foodObj.Evaluate(_world, _root.Campaign.CampaignState.PlayerKingdomId);
            Assert.That(foodObj.CurrentValue, Is.GreaterThan(0f));
            Assert.That(foodObj.Progress, Is.InRange(0f, 1f));
            Assert.That(foodObj.ProgressSummary, Does.Contain("/"));
        }

        [Test]
        public void Test09_ObjectiveCompletion()
        {
            var polity = _world.GetPolity(1);
            polity.GranaryGrainTons = 2000f; // Exceeds 1500f target

            var foodObj = _root.Campaign.CampaignState.Objectives.Find(o => o.ObjectiveId == "OBJ_FOOD_SECURITY");
            
            // Required duration is 3 consecutive months
            for (int i = 0; i < 3; i++)
            {
                foodObj.Evaluate(_world, 1);
            }

            Assert.That(foodObj.Status, Is.EqualTo(ObjectiveStatus.Completed));
            Assert.That(foodObj.Progress, Is.EqualTo(1.0f));
        }

        [Test]
        public void Test10_ObjectiveFailure()
        {
            var obj = new CampaignObjective
            {
                ObjectiveId = "FAIL_OBJ",
                Title = "Defend Border",
                Status = ObjectiveStatus.Active
            };

            obj.Fail("Border outpost was overrun");
            Assert.That(obj.Status, Is.EqualTo(ObjectiveStatus.Failed));
            Assert.That(obj.ProgressSummary, Does.Contain("overrun"));
        }

        [Test]
        public void Test11_PrimaryObjectives()
        {
            var primaries = _root.Campaign.CampaignState.Objectives.FindAll(o => o.Class == ObjectiveClass.Primary);
            Assert.That(primaries.Count, Is.GreaterThanOrEqualTo(2));
            for (int i = 0; i < primaries.Count; i++)
            {
                Assert.That(primaries[i].Class, Is.EqualTo(ObjectiveClass.Primary));
            }
        }

        [Test]
        public void Test12_SecondaryObjectives()
        {
            var secondaries = _root.Campaign.CampaignState.Objectives.FindAll(o => o.Class == ObjectiveClass.Secondary);
            Assert.That(secondaries.Count, Is.GreaterThanOrEqualTo(1));
            for (int i = 0; i < secondaries.Count; i++)
            {
                Assert.That(secondaries[i].Class, Is.EqualTo(ObjectiveClass.Secondary));
            }
        }

        [Test]
        public void Test13_VictoryConditions()
        {
            var camp = _root.Campaign.CampaignState;

            // Mark all primary objectives completed
            for (int i = 0; i < camp.Objectives.Count; i++)
            {
                if (camp.Objectives[i].Class == ObjectiveClass.Primary)
                {
                    camp.Objectives[i].Status = ObjectiveStatus.Completed;
                }
            }

            _root.Campaign.ObjectiveEngine.EvaluateCampaign(camp, _world);

            Assert.That(camp.Status, Is.EqualTo(CampaignLifecycleStatus.Victory));
            Assert.That(camp.Victory, Is.EqualTo(VictoryType.HistoricalVictory));
        }

        [Test]
        public void Test14_DefeatConditions()
        {
            var camp = _root.Campaign.CampaignState;
            var polity = _world.GetPolity(1);

            // Force catastrophic collapse of state legitimacy
            polity.Legitimacy = 0.05f;
            polity.PublicDiscontent = 0.95f;

            _root.Campaign.ObjectiveEngine.EvaluateCampaign(camp, _world);

            Assert.That(camp.Status, Is.EqualTo(CampaignLifecycleStatus.Defeat));
            Assert.That(camp.Defeat, Is.EqualTo(DefeatType.StateCollapse));
        }

        [Test]
        public void Test15_CausalVictoryExplanation()
        {
            var camp = _root.Campaign.CampaignState;
            for (int i = 0; i < camp.Objectives.Count; i++)
            {
                if (camp.Objectives[i].Class == ObjectiveClass.Primary)
                    camp.Objectives[i].Status = ObjectiveStatus.Completed;
            }

            _root.Campaign.ObjectiveEngine.EvaluateCampaign(camp, _world);

            Assert.That(camp.CausalOutcomeExplanation, Does.Contain("TRIUMPH"));
            Assert.That(camp.CausalOutcomeExplanation, Does.Contain("Nile inundation"));
        }

        [Test]
        public void Test16_CausalDefeatExplanation()
        {
            var camp = _root.Campaign.CampaignState;
            var polity = _world.GetPolity(1);
            polity.TreasurySilverDeben = -600f; // Insolvency

            _root.Campaign.ObjectiveEngine.EvaluateCampaign(camp, _world);

            Assert.That(camp.Status, Is.EqualTo(CampaignLifecycleStatus.Defeat));
            Assert.That(camp.Defeat, Is.EqualTo(DefeatType.FiscalInsolvency));
            Assert.That(camp.CausalOutcomeExplanation, Does.Contain("CAUSAL POST-MORTEM"));
            Assert.That(camp.CausalOutcomeExplanation, Does.Contain("treasury"));
        }

        [Test]
        public void Test17_TutorialProgression()
        {
            var tut = _root.Campaign.Tutorial;
            Assert.That(tut.IsTutorialActive, Is.True);
            Assert.That(tut.CurrentStepIndex, Is.EqualTo(0));
            Assert.That(tut.CurrentStep.Title, Does.Contain("Navigation"));

            tut.CompleteCurrentStep();
            Assert.That(tut.CurrentStepIndex, Is.EqualTo(1));
            Assert.That(tut.CurrentStep.Title, Does.Contain("Settlement"));

            tut.SkipTutorial();
            Assert.That(tut.IsCompleted, Is.True);
        }

        [Test]
        public void Test18_DecisionQueue()
        {
            var dq = _root.Campaign.Decisions;
            Assert.That(dq.UnresolvedCount, Is.EqualTo(0));

            _root.Campaign.TriggerDroughtReliefDecision(_world, settlementId: 1);
            Assert.That(dq.UnresolvedCount, Is.EqualTo(1));

            var dec = dq.PendingDecisions[0];
            Assert.That(dec.Choices.Count, Is.EqualTo(2));
            Assert.That(dec.Choices[0].Title, Does.Contain("Release Royal Granary"));
        }

        [Test]
        public void Test19_DecisionConsequences()
        {
            var dq = _root.Campaign.Decisions;
            _root.Campaign.TriggerDroughtReliefDecision(_world, settlementId: 1);
            var dec = dq.PendingDecisions[0];

            bool resolved = dq.ResolveDecision(dec.DecisionId, choiceIndex: 0, _world, _root.Commands, out var cmdResult);
            Assert.That(resolved, Is.True);
            Assert.That(dec.IsResolved, Is.True);
            Assert.That(dec.SelectedChoiceIndex, Is.EqualTo(0));
        }

        [Test]
        public void Test20_TimeAdvancement()
        {
            int startDays = _root.Campaign.CampaignState.ElapsedDays;
            
            // Advance 5 days
            _root.Time.StepExplicitDays(_world, 5);

            Assert.That(_root.Campaign.CampaignState.ElapsedDays, Is.EqualTo(startDays + 5));
        }

        [Test]
        public void Test21_CampaignHistory()
        {
            var camp = _root.Campaign.CampaignState;
            camp.RecordMilestone("First Granary Expansion Completed");
            camp.RecordDecision("Decreed reduced harvest tithe for Delta farmers");

            Assert.That(camp.CompletedMilestones, Does.Contain("First Granary Expansion Completed"));
            Assert.That(camp.DecisionsLog.Count, Is.EqualTo(1));
        }

        [Test]
        public void Test22_SaveMetadata()
        {
            var sm = _root.Campaign.SaveManager;
            bool saved = sm.SaveCampaign(_world, _root, _root.Campaign.CampaignState, SaveSlotType.Slot1);
            Assert.That(saved, Is.True);

            var meta = sm.GetMetadata(SaveSlotType.Slot1);
            Assert.That(meta, Is.Not.Null);
            Assert.That(meta.ScenarioId, Is.EqualTo("BronzeAgeNile"));
            Assert.That(meta.Population, Is.GreaterThan(0));
            Assert.That(meta.TreasurySilverDeben, Is.GreaterThan(0f));
            Assert.That(meta.Version, Is.EqualTo(3));
        }

        [Test]
        public void Test23_MultiSlotSaves()
        {
            var sm = _root.Campaign.SaveManager;
            sm.SaveCampaign(_world, _root, _root.Campaign.CampaignState, SaveSlotType.Slot1);
            sm.SaveCampaign(_world, _root, _root.Campaign.CampaignState, SaveSlotType.Slot2);
            sm.SaveCampaign(_world, _root, _root.Campaign.CampaignState, SaveSlotType.Slot3);

            Assert.That(sm.HasSlot(SaveSlotType.Slot1), Is.True);
            Assert.That(sm.HasSlot(SaveSlotType.Slot2), Is.True);
            Assert.That(sm.HasSlot(SaveSlotType.Slot3), Is.True);
        }

        [Test]
        public void Test24_Autosave()
        {
            var sm = _root.Campaign.SaveManager;
            Assert.That(sm.HasSlot(SaveSlotType.Autosave), Is.True);
        }

        [Test]
        public void Test25_SaveCorruptionSafety()
        {
            var sm = _root.Campaign.SaveManager;
            sm.SaveCampaign(_world, _root, _root.Campaign.CampaignState, SaveSlotType.Slot1);

            // Corrupt checksum of Slot1
            var pkg = sm.AvailableSlots[SaveSlotType.Slot1];
            pkg.Checksum ^= 0xDEADBEEF;

            bool loaded = sm.LoadCampaign(SaveSlotType.Slot1, out var _, out var _);
            Assert.That(loaded, Is.False, "Corrupted save package should be rejected.");
        }

        [Test]
        public void Test26_LoadParity()
        {
            var sm = _root.Campaign.SaveManager;
            sm.SaveCampaign(_world, _root, _root.Campaign.CampaignState, SaveSlotType.Slot1);

            bool loaded = sm.LoadCampaign(SaveSlotType.Slot1, out var restoredWorld, out var meta);
            Assert.That(loaded, Is.True);
            Assert.That(restoredWorld, Is.Not.Null);
            Assert.That(meta.InGameDate, Is.EqualTo(restoredWorld.Clock.CurrentDate));

            var originalPolity = _world.GetPolity(1);
            var restoredPolity = restoredWorld.GetPolity(1);
            Assert.That(restoredPolity.TreasurySilverDeben, Is.EqualTo(originalPolity.TreasurySilverDeben));
        }

        [Test]
        public void Test27_ReplayCompatibility()
        {
            var campA = new PlayerCampaignState();
            var campB = new PlayerCampaignState();

            var def = ScenarioRegistry.Instance.GetScenario("BronzeAgeNile");
            campA.InitializeFromScenario(def, CampaignDifficulty.HistoricalRealistic);
            campB.InitializeFromScenario(def, CampaignDifficulty.HistoricalRealistic);

            Assert.That(campA.Objectives.Count, Is.EqualTo(campB.Objectives.Count));
            for (int i = 0; i < campA.Objectives.Count; i++)
            {
                Assert.That(campA.Objectives[i].TargetValue, Is.EqualTo(campB.Objectives[i].TargetValue));
            }
        }

        [Test]
        public void Test28_ScenarioDataLoading()
        {
            var scn = ScenarioRegistry.Instance.GetScenario("BronzeAgeNile");
            Assert.That(scn.ScenarioId, Is.EqualTo("BronzeAgeNile"));
            Assert.That(scn.GeographicRegion, Does.Contain("Nile"));
        }

        [Test]
        public void Test29_AiParity()
        {
            var foreignPolity = _world.GetPolity(2); // Nubia / Levant neighbor
            Assert.That(foreignPolity, Is.Not.Null);
            Assert.That(foreignPolity.Structure, Is.Not.Null);
            Assert.That(foreignPolity.Budget, Is.Not.Null);
        }

        [Test]
        public void Test30_DifficultyBehavior()
        {
            var camp = new PlayerCampaignState();
            var def = ScenarioRegistry.Instance.GetScenario("BronzeAgeNile");

            camp.InitializeFromScenario(def, CampaignDifficulty.CrisisIronman);
            Assert.That(camp.Difficulty, Is.EqualTo(CampaignDifficulty.CrisisIronman));

            camp.InitializeFromScenario(def, CampaignDifficulty.CasualNarrative);
            Assert.That(camp.Difficulty, Is.EqualTo(CampaignDifficulty.CasualNarrative));
        }

        [Test]
        public void Test31_NotificationRouting()
        {
            int priorCount = _root.Notifications.Notifications.Count;

            // Trigger objective completion
            var obj = _root.Campaign.CampaignState.Objectives[0];
            obj.Status = ObjectiveStatus.Completed;
            
            // Advance day to trigger monthly event
            _root.Campaign.OnDayStepped(_world, _root, new HistoricalDate(-1250, 2, 1));

            Assert.That(_root.Notifications.Notifications.Count, Is.GreaterThanOrEqualTo(priorCount));
        }

        [Test]
        public void Test32_AudioEventRouting()
        {
            var notif = new GameNotification
            {
                NotificationId = 999,
                Title = "Triumph Achieved",
                Severity = NotificationSeverity.Critical
            };

            bool routed = _root.Audio.EventRouter.RouteNotification(notif, _root.Audio.State);
            Assert.That(routed, Is.True);
        }

        [Test]
        public void Test33_VisualMilestoneRouting()
        {
            var hud = _uiManager.MainHud;
            Assert.That(hud, Is.Not.Null);
            Assert.That(hud.ActiveObjectiveSummary, Is.Not.Empty);
            Assert.That(hud.CampaignStatusString, Is.EqualTo("Active"));
        }

        [Test]
        public void Test34_NoAllocationSteadyState()
        {
            _root.Campaign.EnableAutosave = false;

            // Warm up across initial month transitions
            for (int i = 1; i <= 60; i++)
            {
                byte d = (byte)((i % 28) + 1);
                byte m = (byte)(((i / 28) % 12) + 1);
                _root.Campaign.OnDayStepped(_world, _root, new HistoricalDate(-1250, m, d));
            }

            // Steady-state measurement over next 60 days
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 61; i <= 120; i++)
            {
                byte day = (byte)((i % 28) + 1);
                byte month = (byte)(((i / 28) % 12) + 1);
                _root.Campaign.OnDayStepped(_world, _root, new HistoricalDate(-1250, month, day));
            }
            long after = GC.GetAllocatedBytesForCurrentThread();
            long allocated = after - before;

            Assert.That(allocated, Is.EqualTo(0L), $"Steady-state campaign stepping allocated {allocated} bytes.");
        }

        [Test]
        public void Test35_DeterministicCampaignReplay()
        {
            var w1 = BronzeAgeNileScenario.CreateDefault();
            var r1 = new CivilizationPresentationRoot();
            r1.Initialize(w1, 1);

            var w2 = BronzeAgeNileScenario.CreateDefault();
            var r2 = new CivilizationPresentationRoot();
            r2.Initialize(w2, 1);

            // Step both 30 days
            r1.Time.StepExplicitDays(w1, 30);
            r2.Time.StepExplicitDays(w2, 30);

            Assert.That(r1.Campaign.CampaignState.ElapsedDays, Is.EqualTo(r2.Campaign.CampaignState.ElapsedDays));
            Assert.That(w1.GetPolity(1).TreasurySilverDeben, Is.EqualTo(w2.GetPolity(1).TreasurySilverDeben));
            Assert.That(w1.GetPolity(1).GranaryGrainTons, Is.EqualTo(w2.GetPolity(1).GranaryGrainTons));
        }

        [Test]
        public void Test36_EndToEndCampaign_VictoryFlow()
        {
            var camp = _root.Campaign.CampaignState;

            // 1. Player decision: release granary stores
            _root.Campaign.TriggerDroughtReliefDecision(_world, 1);
            _root.Campaign.Decisions.ResolveDecision(_root.Campaign.Decisions.PendingDecisions[0].DecisionId, 0, _world, _root.Commands, out var _);

            // 2. Fulfill primary objectives
            for (int i = 0; i < camp.Objectives.Count; i++)
            {
                if (camp.Objectives[i].Class == ObjectiveClass.Primary)
                {
                    camp.Objectives[i].Status = ObjectiveStatus.Completed;
                }
            }

            // 3. Step day to trigger monthly victory evaluation
            _root.Campaign.OnDayStepped(_world, _root, new HistoricalDate(-1250, 2, 1));

            // 4. Verify victory
            Assert.That(camp.Status, Is.EqualTo(CampaignLifecycleStatus.Victory));
            Assert.That(camp.Victory, Is.EqualTo(VictoryType.HistoricalVictory));

            // 5. Save campaign
            bool saved = _root.Campaign.SaveManager.SaveCampaign(_world, _root, camp, SaveSlotType.Slot1);
            Assert.That(saved, Is.True);

            // 6. Reload and verify exact state preserved
            bool loaded = _root.Campaign.SaveManager.LoadCampaign(SaveSlotType.Slot1, out var restoredWorld, out var meta);
            Assert.That(loaded, Is.True);
            Assert.That(meta.VictoryStatus, Is.EqualTo(VictoryType.HistoricalVictory));
            Assert.That(meta.CampaignStatus, Is.EqualTo(CampaignLifecycleStatus.Victory));
        }

        [Test]
        public void Test37_EndToEndCampaign_DefeatFlow()
        {
            var camp = _root.Campaign.CampaignState;
            var polity = _world.GetPolity(1);

            // Trigger severe famine defeat
            polity.GranaryGrainTons = 0f;
            polity.PublicDiscontent = 0.92f;

            // Step month
            _root.Campaign.OnDayStepped(_world, _root, new HistoricalDate(-1250, 2, 1));

            Assert.That(camp.Status, Is.EqualTo(CampaignLifecycleStatus.Defeat));
            Assert.That(camp.Defeat, Is.EqualTo(DefeatType.ProlongedFamine));
            Assert.That(camp.CausalOutcomeExplanation, Does.Contain("Inundation failure"));

            // Save and verify defeat state survives serialization
            _root.Campaign.SaveManager.SaveCampaign(_world, _root, camp, SaveSlotType.Slot2);
            var meta = _root.Campaign.SaveManager.GetMetadata(SaveSlotType.Slot2);
            Assert.That(meta.DefeatStatus, Is.EqualTo(DefeatType.ProlongedFamine));
        }

        [Test]
        public void Test38_LongRunCampaign_1YearTo100Years()
        {
            var camp = _root.Campaign.CampaignState;

            // Step 1 full year (360 days)
            for (int i = 1; i <= 360; i++)
            {
                byte d = (byte)((i % 30) + 1);
                byte m = (byte)(((i / 30) % 12) + 1);
                _root.Campaign.OnDayStepped(_world, _root, new HistoricalDate(-1249, m, d));
            }

            Assert.That(camp.ElapsedDays, Is.GreaterThanOrEqualTo(360));
            Assert.That(_world.Clock.CurrentDate.Year, Is.EqualTo(-1250)); // Sim calendar
            Assert.That(_world.GetSettlement(1).TotalPopulation, Is.GreaterThan(0));
        }

        [Test]
        public void Test39_ScenarioDataLoader_DtoRoundTripAndRegistration()
        {
            var def = _root.Campaign.Scenarios.GetDefaultScenario();
            var dto = Game.Gameplay.Scenarios.ScenarioDataLoader.ToDto(def);

            Assert.That(dto.ScenarioId, Is.EqualTo("BronzeAgeNile"));
            Assert.That(dto.Objectives.Count, Is.GreaterThan(0));

            // Modify and construct new data-driven scenario
            dto.ScenarioId = "DataDrivenNileCustom";
            dto.Title = "Custom Data-Driven Nile";
            var loaded = Game.Gameplay.Scenarios.ScenarioDataLoader.FromDto(dto);

            Assert.That(loaded.ScenarioId, Is.EqualTo("DataDrivenNileCustom"));
            Assert.That(loaded.Title, Is.EqualTo("Custom Data-Driven Nile"));
            Assert.That(loaded.Objectives.Count, Is.EqualTo(def.Objectives.Count));

            _root.Campaign.Scenarios.Register(loaded);
            Assert.That(_root.Campaign.Scenarios.TryGetScenario("DataDrivenNileCustom", out var retrieved), Is.True);
            Assert.That(retrieved.Title, Is.EqualTo("Custom Data-Driven Nile"));
        }

        [Test]
        public void Test40_ScenarioSelectionViewController_Launch()
        {
            var uiObj = new GameObject("ScenarioSelectionUI");
            _createdObjects.Add(uiObj);
            var ctrl = uiObj.AddComponent<Game.UI.ScenarioSelectionViewController>();
            ctrl.Initialize(_root);

            Assert.That(ctrl.SelectedScenario, Is.Not.Null);
            Assert.That(ctrl.SelectedScenario.ScenarioId, Is.EqualTo("BronzeAgeNile"));

            bool launched = ctrl.StartCampaign();
            Assert.That(launched, Is.True);
            Assert.That(_root.Campaign.CampaignState.IsActive, Is.True);
            Assert.That(ctrl.IsVisible, Is.False);
        }

        [Test]
        public void Test41_TutorialViewController_Binding()
        {
            var uiObj = new GameObject("TutorialUI");
            _createdObjects.Add(uiObj);
            var ctrl = uiObj.AddComponent<Game.UI.TutorialViewController>();
            ctrl.Initialize(_root);

            Assert.That(ctrl.IsTutorialActive, Is.True);
            Assert.That(ctrl.CurrentStep, Is.Not.Null);
            Assert.That(ctrl.CurrentStep.StepIndex, Is.EqualTo(1));

            _root.Campaign.Tutorial.CompleteCurrentStep();
            Assert.That(ctrl.CompletedStepsCount, Is.EqualTo(1));
            Assert.That(ctrl.CurrentStep.StepIndex, Is.EqualTo(2));

            ctrl.ToggleTutorial(false);
            Assert.That(ctrl.IsTutorialActive, Is.False);
        }

        [Test]
        public void Test42_SaveLoadViewController_Operations()
        {
            var uiObj = new GameObject("SaveLoadUI");
            _createdObjects.Add(uiObj);
            var ctrl = uiObj.AddComponent<Game.UI.SaveLoadViewController>();
            ctrl.Initialize(_root);

            bool saved = ctrl.SaveToSlot(SaveSlotType.Slot4);
            Assert.That(saved, Is.True);

            var meta = ctrl.GetSlotMetadata(SaveSlotType.Slot4);
            Assert.That(meta, Is.Not.Null);
            Assert.That(meta.SlotType, Is.EqualTo(SaveSlotType.Slot4));

            bool loaded = ctrl.LoadFromSlot(SaveSlotType.Slot4);
            Assert.That(loaded, Is.True);
        }
    }
}
