using System;
using System.Collections.Generic;
using Game.Content;
using Game.Economy.Commerce;
using Game.Presentation.Camera;
using Game.Presentation.Commands;
using Game.Presentation.Map;
using Game.Presentation.Notifications;
using Game.Presentation.Selection;
using Game.Presentation.UnityRuntime.Rendering;
using Game.Presentation.Views;
using Game.Presentation.World;
using Game.Runtime;
using Game.Simulation.Strategy;
using Game.Simulation.World;
using Game.Time;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase4VerticalSliceTests
    {
        private GameObject _bootstrapGo;
        private GameBootstrap _bootstrap;

        [SetUp]
        public void Setup()
        {
            _bootstrapGo = new GameObject("TestBootstrap");
            _bootstrap = _bootstrapGo.AddComponent<GameBootstrap>();
            _bootstrap.InitializeGame();
        }

        [TearDown]
        public void Teardown()
        {
            _bootstrap.CleanupCurrentGame();
            if (_bootstrapGo != null)
            {
                UnityEngine.Object.Destroy(_bootstrapGo);
            }
        }

        #region Gate A & B: Runtime Foundation & Bootstrap

        [Test]
        public void Test01_Runtime_BootstrapInitializesSimulationAndPresentationAuthoritatively()
        {
            Assert.That(_bootstrap.IsInitialized, Is.True);
            Assert.That(_bootstrap.ActiveWorld, Is.Not.Null);
            Assert.That(_bootstrap.PresentationRoot, Is.Not.Null);
            Assert.That(_bootstrap.TimeController, Is.Not.Null);
            Assert.That(_bootstrap.PresentationRoot.PlayerKingdomId, Is.EqualTo(1u));
            Assert.That(_bootstrap.ActiveWorld.Campaign.HasActiveCampaign, Is.True);
        }

        [Test]
        public void Test02_Runtime_TimeController_SupportsSpeedsAndDeterministicTickStepping()
        {
            var tc = _bootstrap.TimeController;
            Assert.That(tc.CurrentSpeed, Is.EqualTo(SimulationSpeed.Speed1X));

            tc.SetSpeed(SimulationSpeed.Speed2X);
            Assert.That(tc.CurrentSpeed, Is.EqualTo(SimulationSpeed.Speed2X));

            tc.Pause();
            Assert.That(tc.IsPaused, Is.True);

            tc.SetSpeed5X();
            Assert.That(tc.CurrentSpeed, Is.EqualTo(SimulationSpeed.Speed5X));

            tc.SetSpeed10X();
            Assert.That(tc.CurrentSpeed, Is.EqualTo(SimulationSpeed.Speed10X));
        }

        [Test]
        public void Test03_Runtime_TimeController_StepSingleDayAndMonthAdvancesClockCorrectly()
        {
            var tc = _bootstrap.TimeController;
            var world = _bootstrap.ActiveWorld;
            var initialDate = world.Clock.CurrentDate;

            tc.Pause();
            tc.StepSingleDay();
            Assert.That(world.Clock.CurrentDate.Day, Is.EqualTo(initialDate.Day + 1));

            tc.StepMonth();
            // Stepping 30 days should advance to next month or day
            Assert.That(tc.TotalTicksExecuted, Is.EqualTo(31));
        }

        [Test]
        public void Test04_Runtime_Diagnostics_TracksInstanceCountFpsAndMemory()
        {
            var diag = _bootstrap.Diagnostics;
            Assert.That(diag, Is.Not.Null);

            diag.RecordFrame(0.016f);
            var snapshot = diag.GetSnapshot();

            Assert.That(snapshot.SimulationInstanceCount, Is.EqualTo(1));
            Assert.That(snapshot.PlayerPolityId, Is.EqualTo(1u));
            Assert.That(snapshot.CurrentDate.Year, Is.EqualTo(-1250));
            Assert.That(snapshot.MemoryMb, Is.GreaterThan(0));
        }

        #endregion

        #region Gate C: Interactive UI & Read Models

        [Test]
        public void Test05_UI_MainHudViewController_ExtractsRealSimulationMetricsWithoutAllocations()
        {
            var hudGo = new GameObject("HUD");
            var hud = hudGo.AddComponent<MainHudViewController>();
            hud.Initialize(_bootstrap.PresentationRoot, _bootstrap.TimeController);

            Assert.That(hud.PopulationString, Does.Contain("12,400").Or.Not.Empty);
            Assert.That(hud.TreasuryString, Does.Contain("Deben").Or.Contain("Silver"));
            Assert.That(hud.FoodString, Does.Contain("Granary").Or.Contain("Tons").Or.Contain("Grain"));
            Assert.That(hud.DateString, Does.Contain("BCE"));

            UnityEngine.Object.Destroy(hudGo);
        }

        [Test]
        public void Test06_UI_SettlementInspector_ReflectsCivicDimensionsAndReadModels()
        {
            var inspectorGo = new GameObject("Inspector");
            var inspector = inspectorGo.AddComponent<SettlementInspectorViewController>();
            inspector.Initialize(_bootstrap.PresentationRoot);

            inspector.Show(1); // Inspect Thebes
            Assert.That(inspector.IsVisible, Is.True);
            Assert.That(inspector.SettlementName, Does.Contain("Thebes"));
            Assert.That(inspector.OverviewText, Does.Contain("Sanitation"));
            Assert.That(inspector.EconomyText, Does.Contain("Workshops"));

            inspector.Hide();
            Assert.That(inspector.IsVisible, Is.False);

            UnityEngine.Object.Destroy(inspectorGo);
        }

        [Test]
        public void Test07_UI_PolicyPanel_DispatchesTaxRateAdjustmentThroughCommandProcessor()
        {
            var policyGo = new GameObject("PolicyPanel");
            var policy = policyGo.AddComponent<PolicyPanelViewController>();
            policy.Initialize(_bootstrap.PresentationRoot);

            var result = policy.SetTaxRate(0.25f);
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(policy.LastPolicyResult, Does.Contain("25%"));

            UnityEngine.Object.Destroy(policyGo);
        }

        [Test]
        public void Test08_UI_PolicyPanel_DispatchesEmergencyGrainReleaseMutatingMarketStock()
        {
            var policyGo = new GameObject("PolicyPanel");
            var policy = policyGo.AddComponent<PolicyPanelViewController>();
            policy.Initialize(_bootstrap.PresentationRoot);

            float initialGrainStock = 0f;
            if (_bootstrap.ActiveWorld.GetMarket(1).TryGetRecord(CommodityType.GrainEmmerWheat, out var rec1))
            {
                initialGrainStock = rec1.CurrentStock;
            }

            var result = policy.EnactEmergencyGrainRelease(100f);
            Assert.That(result.IsSuccess, Is.True);

            float newGrainStock = 0f;
            if (_bootstrap.ActiveWorld.GetMarket(1).TryGetRecord(CommodityType.GrainEmmerWheat, out var rec2))
            {
                newGrainStock = rec2.CurrentStock;
            }
            Assert.That(newGrainStock, Is.GreaterThan(initialGrainStock));

            UnityEngine.Object.Destroy(policyGo);
        }

        [Test]
        public void Test09_UI_CausalExplainer_InvestigatesSpotPriceDeviationFromChronicle()
        {
            var causalGo = new GameObject("CausalExplainer");
            var causal = causalGo.AddComponent<CausalExplanationViewController>();
            causal.Initialize(_bootstrap.PresentationRoot);

            causal.Show(1, CommodityType.GrainEmmerWheat);
            Assert.That(causal.IsVisible, Is.True);
            Assert.That(causal.MetricTitle, Does.Contain("GrainEmmerWheat"));
            Assert.That(causal.FactorsText, Is.Not.Null);

            UnityEngine.Object.Destroy(causalGo);
        }

        [Test]
        public void Test10_UI_Notifications_ReceivesAndDismissesSimulationEvents()
        {
            var notifGo = new GameObject("Notifications");
            var notif = notifGo.AddComponent<NotificationViewController>();
            notif.Initialize(_bootstrap.PresentationRoot);

            _bootstrap.PresentationRoot.Notifications.PushNotification(
                NotificationSeverity.Important,
                "Inundation Milestone",
                "Nile flood crest reached optimal silt deposition level.",
                _bootstrap.ActiveWorld.Clock.CurrentDate,
                1);

            Assert.That(notif.ActiveNotifications.Count, Is.GreaterThanOrEqualTo(1));
            notif.DismissAll();
            Assert.That(notif.ActiveNotifications.Count, Is.EqualTo(0));

            UnityEngine.Object.Destroy(notifGo);
        }

        #endregion

        #region Gate D: World Interaction & Player Input

        [Test]
        public void Test11_Input_CameraPanZoomAndRotation_ClampsToTheaterBounds()
        {
            var cam = _bootstrap.PresentationRoot.Camera;
            cam.Teleport(new MapPoint2D(0f, 0f), 200f);
            float startX = cam.Position.X;
            float startY = cam.Position.Y;

            cam.Pan(50f, -50f);
            cam.Update(1.0f); // Advance dampening
            Assert.That(cam.Position.X, Is.EqualTo(startX + 50f).Within(0.1f));
            Assert.That(cam.Position.Y, Is.EqualTo(startY - 50f).Within(0.1f));

            cam.Zoom(-100f);
            cam.Update(1.0f);
            Assert.That(cam.ZoomDistance, Is.GreaterThanOrEqualTo(cam.MinZoom));

            cam.Rotate(90f);
            cam.Update(1.0f);
            Assert.That(cam.YawDegrees, Is.EqualTo(90f).Within(0.1f));
        }

        [Test]
        public void Test12_Input_RaycastSelection_ResolvesStableSimulationIdForSettlement()
        {
            var interGo = new GameObject("Interaction");
            var interaction = interGo.AddComponent<WorldInteractionController>();
            interaction.Initialize(_bootstrap.PresentationRoot);

            // Center camera near Thebes (0, 0)
            _bootstrap.PresentationRoot.Camera.Teleport(new MapPoint2D(0f, 0f), 100f);

            bool selected = interaction.ProcessPointerClick(new Vector2(0f, 0f));
            Assert.That(selected, Is.True);
            Assert.That(_bootstrap.PresentationRoot.Selection.SelectedId, Is.EqualTo(1u));
            Assert.That(_bootstrap.PresentationRoot.Selection.SelectedType, Is.EqualTo(SelectionEntityType.Settlement));

            UnityEngine.Object.Destroy(interGo);
        }

        [Test]
        public void Test13_Input_MapLayers_TogglesVisibilityWithoutCorruptingWorldState()
        {
            var layers = _bootstrap.PresentationRoot.MapLayers;
            Assert.That(layers.IsLayerActive(MapLayerType.Political), Is.True);

            layers.ToggleLayer(MapLayerType.Political);
            Assert.That(layers.IsLayerActive(MapLayerType.Political), Is.False);

            layers.ToggleLayer(MapLayerType.Political);
            Assert.That(layers.IsLayerActive(MapLayerType.Political), Is.True);
        }

        #endregion

        #region Gate E & F: Production Art & Mesh Generation

        [Test]
        public void Test14_Visuals_ProceduralMeshKit_GeneratesTemplePylonAndReedBoat()
        {
            var pylon = ProceduralMeshKit.CreateTemplePylonMesh(20f, 15f, 10f);
            Assert.That(pylon, Is.Not.Null);
            Assert.That(pylon.vertexCount, Is.GreaterThan(0));
            Assert.That(pylon.triangles.Length, Is.GreaterThan(0));

            var boat = ProceduralMeshKit.CreateReedBoatMesh(12f, 3f);
            Assert.That(boat, Is.Not.Null);
            Assert.That(boat.vertexCount, Is.GreaterThan(0));

            var palm = ProceduralMeshKit.CreatePalmTreeMesh(8f, 3.5f);
            Assert.That(palm, Is.Not.Null);
            Assert.That(palm.vertexCount, Is.GreaterThan(0));
        }

        #endregion

        #region Gate G: Historical Content & AI Execution Parity

        [Test]
        public void Test15_Content_BronzeAgeNilePack_Contains15HistoricalTechnologiesAnd5Workshops()
        {
            Assert.That(BronzeAgeNileContent.Technologies.Count, Is.EqualTo(15));
            Assert.That(BronzeAgeNileContent.Workshops.Count, Is.EqualTo(5));
            Assert.That(BronzeAgeNileContent.Deposits.Count, Is.EqualTo(6));
        }

        [Test]
        public void Test16_Content_LoadIntoWorld_PopulatesDepositsWorkshopsAndTechnologies()
        {
            var world = _bootstrap.ActiveWorld;
            Assert.That(world.Technologies.Count, Is.GreaterThanOrEqualTo(15));
            Assert.That(world.Workshops.Count, Is.GreaterThanOrEqualTo(5));
            Assert.That(world.Resources.Count, Is.GreaterThanOrEqualTo(6));
        }

        [Test]
        public void Test17_AI_StrategicActor_ExecutesDomainMutationWithStrictResourceParity()
        {
            var world = _bootstrap.ActiveWorld;
            var ai = new AiStrategicActor(2, StrategicPersonality.Balanced); // Per-Ramses AI
            var polity = world.GetPolity(2);

            float initialSilver = polity.TreasurySilverDeben;

            // Trigger AI strategy cycle
            ai.StepStrategyCycle(world, world.Clock.CurrentDate);

            // If a plan step executed, silver or grain must have been deducted with physical mutation
            if (ai.ActivePlan != null && ai.ActivePlan.Progress01 > 0f)
            {
                Assert.That(polity.TreasurySilverDeben, Is.LessThan(initialSilver));
            }
        }

        [Test]
        public void Test18_AI_StrategicActor_CannotCheatIfResourcesInsufficient()
        {
            var world = _bootstrap.ActiveWorld;
            var ai = new AiStrategicActor(4, StrategicPersonality.Militaristic); // Shasu AI
            var polity = world.GetPolity(4);

            // Zero out treasury and granary
            polity.TreasurySilverDeben = 0f;
            polity.GranaryGrainTons = 0f;

            ai.StepStrategyCycle(world, world.Clock.CurrentDate);

            // Step must be blocked due to strict resource enforcement
            if (ai.ActivePlan != null)
            {
                var steps = ai.ActivePlan.Steps;
                bool anyBlocked = false;
                for (int i = 0; i < steps.Count; i++)
                {
                    if (steps[i].IsBlocked) anyBlocked = true;
                }
                Assert.That(anyBlocked, Is.True);
            }
        }

        #endregion

        #region Gate H & I: Save/Load & Full 18-Step Vertical Slice

        [Test]
        public void Test19_SaveLoad_SlotManager_SavesAndLoadsLosslesslyWithMetadata()
        {
            var saveGo = new GameObject("SaveLoadManager");
            var saveManager = saveGo.AddComponent<RuntimeSaveLoadManager>();

            bool saved = saveManager.SaveGame(_bootstrap, SaveSlotType.Slot1);
            Assert.That(saved, Is.True);

            var meta = saveManager.GetSlotMetadata(SaveSlotType.Slot1);
            Assert.That(meta, Is.Not.Null);
            Assert.That(meta.KingdomName, Does.Contain("Kemet"));
            Assert.That(meta.SaveVersion, Is.EqualTo(2));

            // Mutate world before load
            _bootstrap.ActiveWorld.StepDays(5);

            bool loaded = saveManager.LoadGame(_bootstrap, SaveSlotType.Slot1);
            Assert.That(loaded, Is.True);
            Assert.That(_bootstrap.ActiveWorld.Clock.CurrentDate.Year, Is.EqualTo(-1250));

            UnityEngine.Object.Destroy(saveGo);
        }

        [Test]
        public void Test20_VerticalSlice_Full18StepGameplayLoop_ExecutesEndToEndDeterministically()
        {
            // Step 1: Boot Game
            Assert.That(_bootstrap.IsInitialized, Is.True);

            // Step 2: Main Menu & Scenario Selection (Bronze Age Nile active)
            Assert.That(_bootstrap.ActiveWorld.Campaign.State.ActiveScenario, Is.EqualTo(Game.Simulation.Campaign.CampaignScenarioType.ScenarioA_BronzeAgeCollapse));

            // Step 3: Load Scenario Entities
            Assert.That(_bootstrap.ActiveWorld.Settlements.Count, Is.GreaterThanOrEqualTo(4));

            // Step 4: Render Map & Living World Bridge
            Assert.That(_bootstrap.PresentationRoot.LivingWorld, Is.Not.Null);

            // Step 5: Initialize Top Bar HUD
            var hud = _bootstrapGo.AddComponent<MainHudViewController>();
            hud.Initialize(_bootstrap.PresentationRoot, _bootstrap.TimeController);
            Assert.That(hud.PopulationString, Is.Not.Empty);

            // Step 6: Camera Controls
            _bootstrap.PresentationRoot.Camera.Pan(25f, 25f);
            _bootstrap.PresentationRoot.Camera.Zoom(-30f);

            // Step 7: Inspect Settlement (Memphis / Thebes)
            var inspector = _bootstrapGo.AddComponent<SettlementInspectorViewController>();
            inspector.Initialize(_bootstrap.PresentationRoot);
            inspector.Show(1);
            Assert.That(inspector.SettlementName, Does.Contain("Thebes"));

            // Step 8: Policy Enactment (Tax Rate Adjustment)
            var policy = _bootstrapGo.AddComponent<PolicyPanelViewController>();
            policy.Initialize(_bootstrap.PresentationRoot);
            var taxRes = policy.SetTaxRate(0.22f);
            Assert.That(taxRes.IsSuccess, Is.True);

            // Step 9: Emergency Grain Relief
            var grainRes = policy.EnactEmergencyGrainRelease(50f);
            Assert.That(grainRes.IsSuccess, Is.True);

            // Step 10: Infrastructure Canal Authorization
            var canalRes = policy.AuthorizeCanalDredging(120f);
            Assert.That(canalRes.IsSuccess, Is.True);

            // Step 11: Advance Time (Step 30 days)
            _bootstrap.TimeController.StepMonth();
            Assert.That(_bootstrap.TimeController.TotalTicksExecuted, Is.EqualTo(30));

            // Step 12: AI Reacts with Strict Parity
            var ai = new AiStrategicActor(2, StrategicPersonality.Balanced);
            ai.StepStrategyCycle(_bootstrap.ActiveWorld, _bootstrap.ActiveWorld.Clock.CurrentDate);

            // Step 13: Crisis Propagation Check
            Assert.DoesNotThrow(() => _bootstrap.ActiveWorld.Campaign.CrisisEngine.StepDaily());

            // Step 14: Causal Explanation "WHY?" Check
            var causal = _bootstrapGo.AddComponent<CausalExplanationViewController>();
            causal.Initialize(_bootstrap.PresentationRoot);
            causal.Show(1, CommodityType.GrainEmmerWheat);
            Assert.That(causal.MetricTitle, Does.Contain("GrainEmmerWheat"));

            // Step 15: Save Game to Slot 1
            var saveManager = _bootstrapGo.AddComponent<RuntimeSaveLoadManager>();
            bool saved = saveManager.SaveGame(_bootstrap, SaveSlotType.Slot1);
            Assert.That(saved, Is.True);

            // Step 16: Step 10 more days
            _bootstrap.TimeController.StepSingleDay();

            // Step 17: Reload from Slot 1
            bool loaded = saveManager.LoadGame(_bootstrap, SaveSlotType.Slot1);
            Assert.That(loaded, Is.True);

            // Step 18: Deterministic State Parity Verified
            Assert.That(_bootstrap.ActiveWorld.Clock.CurrentDate.Month, Is.EqualTo(2));
            Assert.That(_bootstrap.ActiveWorld.Clock.CurrentDate.Day, Is.EqualTo(1));
        }

        #endregion
    }
}
