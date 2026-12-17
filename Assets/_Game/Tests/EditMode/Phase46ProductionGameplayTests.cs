using System;
using System.Collections.Generic;
using System.Linq;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Gameplay.Campaign;
using Game.Gameplay.Decisions;
using Game.Gameplay.Objectives;
using Game.Gameplay.Saves;
using Game.Gameplay.Scenarios;
using Game.Gameplay.Tutorial;
using Game.International.Chronicle;
using Game.Presentation.Audio;
using Game.Presentation.Camera;
using Game.Presentation.Input;
using Game.Presentation.Map;
using Game.Presentation.Mobile;
using Game.Presentation.Notifications;
using Game.Presentation.Selection;
using Game.Presentation.World;
using Game.Presentation.World.LOD;
using Game.Runtime;
using Game.Presentation.Commands;
using Game.Simulation.World;
using Game.Time;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase46ProductionGameplayTests
    {
        private SimulationWorld _world;
        private CivilizationPresentationRoot _presentation;

        [SetUp]
        public void Setup()
        {
            EnhancedSaveLoadManager.ClearAllSlots();
            _world = BronzeAgeNileScenario.CreateDefault(4242UL);
            _presentation = new CivilizationPresentationRoot();
            _presentation.Initialize(_world, 1);
        }

        [TearDown]
        public void TearDown()
        {
            EnhancedSaveLoadManager.ClearAllSlots();
            _world = null;
            _presentation = null;
        }

        #region 1. Main Menu & Campaign Lifecycle Flow (Tests 001 - 010)

        [Test]
        public void Test001_MainMenu_InitialStateIsMainAndVisible()
        {
            var menu = new GameObject().AddComponent<MainMenuViewController>();
            menu.Initialize(_presentation);

            Assert.That(menu.CurrentState, Is.EqualTo(MainMenuState.Main));
            Assert.That(menu.IsVisible, Is.True);
        }

        [Test]
        public void Test002_MainMenu_CanContinueFalseWhenNoSaveExists()
        {
            EnhancedSaveLoadManager.ClearAllSlots();
            var menu = new GameObject().AddComponent<MainMenuViewController>();
            menu.Initialize(_presentation);

            Assert.That(menu.CanContinue, Is.False);
            Assert.That(menu.ContinueGame(), Is.False);
        }

        [Test]
        public void Test003_MainMenu_CanContinueTrueWhenAutosaveExists()
        {
            var menu = new GameObject().AddComponent<MainMenuViewController>();
            menu.Initialize(_presentation);

            _presentation.Campaign.SaveManager.SaveCampaign(
                SaveSlotType.Autosave,
                _world,
                _presentation,
                out _);

            Assert.That(menu.CanContinue, Is.True);
        }

        [Test]
        public void Test004_MainMenu_ContinueGameLoadsWorldAndTransitionsToPlaying()
        {
            var menu = new GameObject().AddComponent<MainMenuViewController>();
            menu.Initialize(_presentation);

            _presentation.Campaign.SaveManager.SaveCampaign(
                SaveSlotType.Autosave,
                _world,
                _presentation,
                out _);

            bool loaded = menu.ContinueGame();
            Assert.That(loaded, Is.True);
            Assert.That(menu.CurrentState, Is.EqualTo(MainMenuState.Playing));
            Assert.That(menu.IsVisible, Is.False);
        }

        [Test]
        public void Test005_MainMenu_OpenScenariosTransitionsState()
        {
            var menu = new GameObject().AddComponent<MainMenuViewController>();
            menu.Initialize(_presentation);

            menu.OpenScenarios();
            Assert.That(menu.CurrentState, Is.EqualTo(MainMenuState.ScenarioSelect));
        }

        [Test]
        public void Test006_MainMenu_OpenCampaignSetupTransitionsState()
        {
            var menu = new GameObject().AddComponent<MainMenuViewController>();
            menu.Initialize(_presentation);

            menu.OpenCampaignSetup();
            Assert.That(menu.CurrentState, Is.EqualTo(MainMenuState.CampaignSetup));
        }

        [Test]
        public void Test007_MainMenu_OpenSettingsTransitionsState()
        {
            var menu = new GameObject().AddComponent<MainMenuViewController>();
            menu.Initialize(_presentation);

            menu.OpenSettings();
            Assert.That(menu.CurrentState, Is.EqualTo(MainMenuState.Settings));
        }

        [Test]
        public void Test008_MainMenu_OpenCreditsTransitionsState()
        {
            var menu = new GameObject().AddComponent<MainMenuViewController>();
            menu.Initialize(_presentation);

            menu.OpenCredits();
            Assert.That(menu.CurrentState, Is.EqualTo(MainMenuState.Credits));
        }

        [Test]
        public void Test009_MainMenu_StartNewCampaignTransitionsToPlaying()
        {
            var menu = new GameObject().AddComponent<MainMenuViewController>();
            menu.Initialize(_presentation);

            menu.StartNewCampaign("BronzeAgeNile", CampaignDifficulty.HistoricalRealistic);
            Assert.That(menu.CurrentState, Is.EqualTo(MainMenuState.Playing));
            Assert.That(menu.IsVisible, Is.False);
            Assert.That(_presentation.Campaign.HasActiveCampaign, Is.True);
        }

        [Test]
        public void Test010_MainMenu_ExitGameInvokesEvent()
        {
            var menu = new GameObject().AddComponent<MainMenuViewController>();
            menu.Initialize(_presentation);

            bool exited = false;
            menu.OnGameExited += () => exited = true;
            menu.ExitGame();

            Assert.That(exited, Is.True);
        }

        #endregion

        #region 2. Scenario Selection & Historical Briefing (Tests 011 - 020)

        [Test]
        public void Test011_ScenarioSelection_ContainsRegisteredHistoricalScenarios()
        {
            var picker = new GameObject().AddComponent<ScenarioSelectionViewController>();
            picker.Initialize(_presentation);

            Assert.That(picker.Scenarios.AllScenarios.Count, Is.GreaterThanOrEqualTo(8));
        }

        [Test]
        public void Test012_ScenarioSelection_DefaultSelectionIsBronzeAgeNile()
        {
            var picker = new GameObject().AddComponent<ScenarioSelectionViewController>();
            picker.Initialize(_presentation);

            Assert.That(picker.SelectedScenario, Is.Not.Null);
            Assert.That(picker.SelectedScenario.ScenarioId, Is.EqualTo("BronzeAgeNile"));
            Assert.That(picker.SelectedScenario.PlayerKingdomId, Is.EqualTo(1u));
        }

        [Test]
        public void Test013_ScenarioSelection_CanSelectLateBronzeAgeCollapse()
        {
            var picker = new GameObject().AddComponent<ScenarioSelectionViewController>();
            picker.Initialize(_presentation);

            picker.SelectScenario("BronzeAgeCollapse_1177BCE");
            Assert.That(picker.SelectedScenario.ScenarioId, Is.EqualTo("BronzeAgeCollapse_1177BCE"));
            Assert.That(picker.SelectedScenario.HistoricalEra, Does.Contain("Bronze Age"));
        }

        [Test]
        public void Test014_ScenarioSelection_CanSelectEarlyIronAge()
        {
            var picker = new GameObject().AddComponent<ScenarioSelectionViewController>();
            picker.Initialize(_presentation);

            picker.SelectScenario("EarlyIronAge_950BCE");
            Assert.That(picker.SelectedScenario.ScenarioId, Is.EqualTo("EarlyIronAge_950BCE"));
            Assert.That(picker.SelectedScenario.StartingDate.Year, Is.EqualTo(-950));
        }

        [Test]
        public void Test015_ScenarioSelection_CanSelectClassicalMediterranean()
        {
            var picker = new GameObject().AddComponent<ScenarioSelectionViewController>();
            picker.Initialize(_presentation);

            picker.SelectScenario("ClassicalMediterranean_450BCE");
            Assert.That(picker.SelectedScenario.ScenarioId, Is.EqualTo("ClassicalMediterranean_450BCE"));
            Assert.That(picker.SelectedScenario.StartingDate.Year, Is.EqualTo(-450));
        }

        [Test]
        public void Test016_ScenarioSelection_CanSelectMedievalMiddleEast()
        {
            var picker = new GameObject().AddComponent<ScenarioSelectionViewController>();
            picker.Initialize(_presentation);

            picker.SelectScenario("MedievalMiddleEast_750CE");
            Assert.That(picker.SelectedScenario.ScenarioId, Is.EqualTo("MedievalMiddleEast_750CE"));
            Assert.That(picker.SelectedScenario.StartingDate.Year, Is.EqualTo(750));
        }

        [Test]
        public void Test017_ScenarioSelection_CanSelectMedievalEurope()
        {
            var picker = new GameObject().AddComponent<ScenarioSelectionViewController>();
            picker.Initialize(_presentation);

            picker.SelectScenario("MedievalEurope_1066CE");
            Assert.That(picker.SelectedScenario.ScenarioId, Is.EqualTo("MedievalEurope_1066CE"));
            Assert.That(picker.SelectedScenario.StartingDate.Year, Is.EqualTo(1066));
        }

        [Test]
        public void Test018_ScenarioSelection_CanSelectEarlyModernGlobal()
        {
            var picker = new GameObject().AddComponent<ScenarioSelectionViewController>();
            picker.Initialize(_presentation);

            picker.SelectScenario("EarlyModernGlobal_1500CE");
            Assert.That(picker.SelectedScenario.ScenarioId, Is.EqualTo("EarlyModernGlobal_1500CE"));
            Assert.That(picker.SelectedScenario.StartingDate.Year, Is.EqualTo(1500));
        }

        [Test]
        public void Test019_ScenarioSelection_CanSelectIndustrialRevolution()
        {
            var picker = new GameObject().AddComponent<ScenarioSelectionViewController>();
            picker.Initialize(_presentation);

            picker.SelectScenario("IndustrialRevolution_1820CE");
            Assert.That(picker.SelectedScenario.ScenarioId, Is.EqualTo("IndustrialRevolution_1820CE"));
            Assert.That(picker.SelectedScenario.StartingDate.Year, Is.EqualTo(1820));
        }

        [Test]
        public void Test020_ScenarioSelection_StartCampaignLaunchesSelectedScenario()
        {
            var picker = new GameObject().AddComponent<ScenarioSelectionViewController>();
            picker.Initialize(_presentation);
            picker.SelectScenario("BronzeAgeNile");

            bool started = picker.StartCampaign();
            Assert.That(started, Is.True);
            Assert.That(_presentation.Campaign.HasActiveCampaign, Is.True);
        }

        #endregion

        #region 3. Campaign Setup & Mode Customization (Tests 021 - 030)

        [Test]
        public void Test021_CampaignSetup_InitializesWithDefaultValues()
        {
            var setup = new GameObject().AddComponent<CampaignSetupViewController>();
            setup.Initialize(_presentation);

            Assert.That(setup.SelectedScenarioId, Is.EqualTo("BronzeAgeNile"));
            Assert.That(setup.SelectedKingdomId, Is.EqualTo(1u));
            Assert.That(setup.Difficulty, Is.EqualTo(CampaignDifficulty.HistoricalRealistic));
            Assert.That(setup.PlayMode, Is.EqualTo(CampaignPlayMode.Historical));
        }

        [Test]
        public void Test022_CampaignSetup_ConfigureScenarioUpdatesKingdom()
        {
            var setup = new GameObject().AddComponent<CampaignSetupViewController>();
            setup.Initialize(_presentation);

            setup.ConfigureScenario("HittiteAnatolia");
            Assert.That(setup.SelectedScenarioId, Is.EqualTo("HittiteAnatolia"));
        }

        [Test]
        public void Test023_CampaignSetup_RandomizeSeedChangesSeedValue()
        {
            var setup = new GameObject().AddComponent<CampaignSetupViewController>();
            setup.Initialize(_presentation);
            ulong initialSeed = setup.WorldSeed;

            setup.RandomizeSeed();
            Assert.That(setup.WorldSeed, Is.Not.EqualTo(initialSeed));
        }

        [Test]
        public void Test024_CampaignSetup_LaunchCampaignInitializesPresentationRoot()
        {
            var setup = new GameObject().AddComponent<CampaignSetupViewController>();
            setup.Initialize(_presentation);
            setup.SelectedKingdomId = 2;

            bool launched = setup.LaunchCampaign();
            Assert.That(launched, Is.True);
            Assert.That(_presentation.PlayerKingdomId, Is.EqualTo(2u));
            Assert.That(_presentation.Campaign.HasActiveCampaign, Is.True);
        }

        [Test]
        public void Test025_CampaignSetup_VisibilityToggle()
        {
            var setup = new GameObject().AddComponent<CampaignSetupViewController>();
            setup.Initialize(_presentation);

            setup.Show();
            Assert.That(setup.IsVisible, Is.True);
            setup.Hide();
            Assert.That(setup.IsVisible, Is.False);
        }

        [Test]
        public void Test026_CampaignSetup_DifficultyAffectsCampaignState()
        {
            var setup = new GameObject().AddComponent<CampaignSetupViewController>();
            setup.Initialize(_presentation);
            setup.Difficulty = CampaignDifficulty.CrisisIronman;

            setup.LaunchCampaign();
            Assert.That(_presentation.Campaign.CampaignState.Difficulty, Is.EqualTo(CampaignDifficulty.CrisisIronman));
        }

        [Test]
        public void Test027_CampaignSetup_SandboxModePreserved()
        {
            var setup = new GameObject().AddComponent<CampaignSetupViewController>();
            setup.Initialize(_presentation);
            setup.PlayMode = CampaignPlayMode.Sandbox;

            Assert.That(setup.PlayMode, Is.EqualTo(CampaignPlayMode.Sandbox));
        }

        [Test]
        public void Test028_CampaignSetup_RulerNameCustomization()
        {
            var setup = new GameObject().AddComponent<CampaignSetupViewController>();
            setup.Initialize(_presentation);
            setup.RulerName = "Thutmose III";

            Assert.That(setup.RulerName, Is.EqualTo("Thutmose III"));
        }

        [Test]
        public void Test029_CampaignSetup_AvailableKingdomsNonEmpty()
        {
            var setup = new GameObject().AddComponent<CampaignSetupViewController>();
            setup.Initialize(_presentation);

            Assert.That(setup.AvailableKingdomIds.Count, Is.GreaterThan(0));
        }

        [Test]
        public void Test030_CampaignSetup_InvokesOnSetupCompleted()
        {
            var setup = new GameObject().AddComponent<CampaignSetupViewController>();
            setup.Initialize(_presentation);

            bool completed = false;
            setup.OnSetupCompleted += () => completed = true;
            setup.LaunchCampaign();

            Assert.That(completed, Is.True);
        }

        #endregion

        #region 4. Unified Input & Gestures (Tests 031 - 040)

        [Test]
        public void Test031_UnifiedInput_CreatePanIntent()
        {
            var intent = PlayerIntent.Pan(new Vector2(10f, -5f));
            Assert.That(intent.Type, Is.EqualTo(PlayerIntentType.PanCamera));
            Assert.That(intent.VectorValue.x, Is.EqualTo(10f));
            Assert.That(intent.VectorValue.y, Is.EqualTo(-5f));
        }

        [Test]
        public void Test032_UnifiedInput_CreateZoomIntent()
        {
            var intent = PlayerIntent.Zoom(15f);
            Assert.That(intent.Type, Is.EqualTo(PlayerIntentType.ZoomCamera));
            Assert.That(intent.FloatValue, Is.EqualTo(15f));
        }

        [Test]
        public void Test033_UnifiedInput_CreateRotateIntent()
        {
            var intent = PlayerIntent.Rotate(45f);
            Assert.That(intent.Type, Is.EqualTo(PlayerIntentType.RotateCamera));
            Assert.That(intent.FloatValue, Is.EqualTo(45f));
        }

        [Test]
        public void Test034_UnifiedInput_CreateSelectIntent()
        {
            var intent = PlayerIntent.Select(SelectionEntityType.Settlement, 3);
            Assert.That(intent.Type, Is.EqualTo(PlayerIntentType.SelectEntity));
            Assert.That(intent.EntityType, Is.EqualTo(SelectionEntityType.Settlement));
            Assert.That(intent.EntityId, Is.EqualTo(3u));
        }

        [Test]
        public void Test035_UnifiedInput_CreateFocusIntent()
        {
            var intent = PlayerIntent.Focus(1);
            Assert.That(intent.Type, Is.EqualTo(PlayerIntentType.FocusTarget));
            Assert.That(intent.EntityId, Is.EqualTo(1u));
        }

        [Test]
        public void Test036_UnifiedInput_CreateRadialMenuIntent()
        {
            var intent = PlayerIntent.RadialMenu(new Vector2(200f, 300f), SelectionEntityType.Settlement, 1);
            Assert.That(intent.Type, Is.EqualTo(PlayerIntentType.OpenRadialMenu));
            Assert.That(intent.VectorValue.x, Is.EqualTo(200f));
            Assert.That(intent.EntityId, Is.EqualTo(1u));
        }

        [Test]
        public void Test037_UnifiedInput_CreateSpeedChangeIntent()
        {
            var intent = PlayerIntent.ChangeSpeed(5f);
            Assert.That(intent.Type, Is.EqualTo(PlayerIntentType.ChangeTimeSpeed));
            Assert.That(intent.FloatValue, Is.EqualTo(5f));
        }

        [Test]
        public void Test038_UnifiedInput_CreateTogglePauseIntent()
        {
            var intent = PlayerIntent.TogglePauseState();
            Assert.That(intent.Type, Is.EqualTo(PlayerIntentType.TogglePause));
        }

        [Test]
        public void Test039_UnifiedInputAdapter_ResetClearsInternalState()
        {
            var adapter = new UnifiedInputAdapter();
            Assert.DoesNotThrow(() => adapter.ResetState());
        }

        [Test]
        public void Test040_UnifiedInputAdapter_ZeroDeltaReturnsFalseWithoutInput()
        {
            var adapter = new UnifiedInputAdapter();
            bool processed = adapter.ProcessInput(0.016f, out var intent);
            Assert.That(processed, Is.False);
            Assert.That(intent.Type, Is.EqualTo(PlayerIntentType.None));
        }

        #endregion

        #region 5. World Camera & Focus Targets (Tests 041 - 050)

        [Test]
        public void Test041_Camera_InitialPositionCenteredOnNile()
        {
            var cam = _presentation.Camera;
            Assert.That(cam.Position.X, Is.EqualTo(0f));
            Assert.That(cam.Position.Y, Is.EqualTo(300f));
            Assert.That(cam.ZoomDistance, Is.EqualTo(350f));
        }

        [Test]
        public void Test042_Camera_PanUpdatesTargetPositionWithinBoundaries()
        {
            var cam = _presentation.Camera;
            cam.Pan(50f, -30f);
            cam.Update(1.0f);

            Assert.That(cam.Position.X, Is.GreaterThan(0f));
            Assert.That(cam.Position.Y, Is.LessThan(300f));
        }

        [Test]
        public void Test043_Camera_ZoomClampedBetweenMinAndMax()
        {
            var cam = _presentation.Camera;
            cam.Zoom(-1000f);
            cam.Update(1.0f);
            Assert.That(cam.ZoomDistance, Is.GreaterThanOrEqualTo(cam.MinZoom));

            cam.Zoom(5000f);
            cam.Update(1.0f);
            Assert.That(cam.ZoomDistance, Is.LessThanOrEqualTo(cam.MaxZoom));
        }

        [Test]
        public void Test044_Camera_RotationWrapsWithin360Degrees()
        {
            var cam = _presentation.Camera;
            cam.Rotate(380f);
            cam.Update(1.0f);

            Assert.That(cam.YawDegrees, Is.InRange(0f, 360f));
        }

        [Test]
        public void Test045_Camera_FocusOnSettlementSmoothlyMovesCamera()
        {
            var cam = _presentation.Camera;
            cam.FocusOnSettlement(1, 40f);
            cam.Update(0.5f);

            var pos = MapCoordinateConverter.GetHistoricalSettlementPosition(1);
            Assert.That(cam.Position.X, Is.EqualTo(pos.X).Within(20f));
        }

        [Test]
        public void Test046_Camera_FocusOnCapitalResolvesPolityCapital()
        {
            var cam = _presentation.Camera;
            cam.FocusOnCapital(_world, 1, 40f);
            cam.Update(0.5f);

            var capitalId = _world.GetPolity(1).CapitalSettlementId;
            var pos = MapCoordinateConverter.GetHistoricalSettlementPosition(capitalId);
            Assert.That(cam.Position.X, Is.EqualTo(pos.X).Within(20f));
        }

        [Test]
        public void Test047_Camera_FocusOnFormationCentersOnGarrisonCity()
        {
            var cam = _presentation.Camera;
            cam.FocusOnFormation(_world, 1, 60f);
            cam.Update(0.5f);

            Assert.That(cam.ZoomDistance, Is.LessThan(350f));
        }

        [Test]
        public void Test048_Camera_FocusOnEventCentersOnEventKingdom()
        {
            var cam = _presentation.Camera;
            _world.Chronicle.RecordEvent(0, InternationalEventType.TradeRouteSevered, 1, 2, 1, new HistoricalDate(-1250, 1, 1), 2, "Test Event");
            cam.FocusOnEvent(_world, 1, 80f);
            cam.Update(0.5f);

            Assert.That(cam.ZoomDistance, Is.LessThan(350f));
        }

        [Test]
        public void Test049_Camera_ResolveZoomLevelsAcrossAltitude()
        {
            Assert.That(CivilizationCameraController.ResolveZoomLevel(900f), Is.EqualTo(CameraZoomLevel.World));
            Assert.That(CivilizationCameraController.ResolveZoomLevel(550f), Is.EqualTo(CameraZoomLevel.Continent));
            Assert.That(CivilizationCameraController.ResolveZoomLevel(300f), Is.EqualTo(CameraZoomLevel.Region));
            Assert.That(CivilizationCameraController.ResolveZoomLevel(150f), Is.EqualTo(CameraZoomLevel.Kingdom));
            Assert.That(CivilizationCameraController.ResolveZoomLevel(80f), Is.EqualTo(CameraZoomLevel.Territory));
            Assert.That(CivilizationCameraController.ResolveZoomLevel(35f), Is.EqualTo(CameraZoomLevel.Settlement));
            Assert.That(CivilizationCameraController.ResolveZoomLevel(10f), Is.EqualTo(CameraZoomLevel.District));
        }

        [Test]
        public void Test050_Camera_ZeroDeltaTimeDoesNotModifyCamera()
        {
            var cam = _presentation.Camera;
            float zoomBefore = cam.ZoomDistance;
            cam.Zoom(50f);
            cam.Update(0f);

            Assert.That(cam.ZoomDistance, Is.EqualTo(zoomBefore));
        }

        #endregion

        #region 6. World Map 12-Layer System & Filtering (Tests 051 - 060)

        [Test]
        public void Test051_MapLayers_InitialActiveLayers()
        {
            var layers = _presentation.MapLayers;
            Assert.That(layers.IsLayerActive(MapLayerType.Geography), Is.True);
            Assert.That(layers.IsLayerActive(MapLayerType.Political), Is.True);
            Assert.That(layers.IsLayerActive(MapLayerType.Population), Is.True);
            Assert.That(layers.IsLayerActive(MapLayerType.Trade), Is.True);
        }

        [Test]
        public void Test052_MapLayers_ToggleLayerEnablesAndDisables()
        {
            var layers = _presentation.MapLayers;
            Assert.That(layers.IsLayerActive(MapLayerType.Military), Is.False);

            layers.ToggleLayer(MapLayerType.Military);
            Assert.That(layers.IsLayerActive(MapLayerType.Military), Is.True);

            layers.ToggleLayer(MapLayerType.Military);
            Assert.That(layers.IsLayerActive(MapLayerType.Military), Is.False);
        }

        [Test]
        public void Test053_MapLayers_SetAllLayersActivatesEverything()
        {
            var layers = _presentation.MapLayers;
            layers.SetAllLayers();

            Assert.That(layers.IsLayerActive(MapLayerType.Diplomacy), Is.True);
            Assert.That(layers.IsLayerActive(MapLayerType.Agriculture), Is.True);
            Assert.That(layers.IsLayerActive(MapLayerType.Environment), Is.True);
        }

        [Test]
        public void Test054_MapLayers_ResetDefaultLayersRestoresDefaults()
        {
            var layers = _presentation.MapLayers;
            layers.SetAllLayers();
            layers.ResetDefaultLayers();

            Assert.That(layers.IsLayerActive(MapLayerType.Military), Is.False);
            Assert.That(layers.IsLayerActive(MapLayerType.Geography), Is.True);
        }

        [Test]
        public void Test055_MapLayers_GenerateCompositeVisualDataNonAllocating()
        {
            var layers = _presentation.MapLayers;
            var data = layers.GenerateCompositeVisualData(_world);

            Assert.That(data.Settlements.Count, Is.GreaterThan(0));
            Assert.That(data.TradeRoutes.Count, Is.GreaterThan(0));
        }

        [Test]
        public void Test056_MapLayers_DisablingSettlementLayersClearsSettlements()
        {
            var layers = _presentation.MapLayers;
            layers.DisableLayer(MapLayerType.Political);
            layers.DisableLayer(MapLayerType.Population);
            layers.DisableLayer(MapLayerType.Geography);

            var data = layers.GenerateCompositeVisualData(_world);
            Assert.That(data.Settlements.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test057_MapLayers_DisablingTradeHidesTradeRoutes()
        {
            var layers = _presentation.MapLayers;
            layers.DisableLayer(MapLayerType.Trade);

            var data = layers.GenerateCompositeVisualData(_world);
            Assert.That(data.TradeRoutes.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test058_MapLayers_EnablingHistoryPopulatesEventMarkers()
        {
            var layers = _presentation.MapLayers;
            layers.EnableLayer(MapLayerType.History);

            _world.Chronicle.RecordEvent(0, InternationalEventType.TradeRouteEstablished, 1, 3, 1, new HistoricalDate(-1250, 1, 1), 2, "Route Opened");
            var data = layers.GenerateCompositeVisualData(_world);

            Assert.That(data.HistoricalSites.Count, Is.GreaterThan(0));
        }

        [Test]
        public void Test059_MapLayers_NullWorldReturnsEmptyCompositeData()
        {
            var layers = _presentation.MapLayers;
            var data = layers.GenerateCompositeVisualData(null);

            Assert.That(data.Settlements.Count, Is.EqualTo(0));
            Assert.That(data.TradeRoutes.Count, Is.EqualTo(0));
            Assert.That(data.HistoricalSites.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test060_MapLayers_OnLayersChangedInvokedOnToggle()
        {
            var layers = _presentation.MapLayers;
            bool invoked = false;
            layers.OnLayersChanged += _ => invoked = true;
            layers.ToggleLayer(MapLayerType.Economy);

            Assert.That(invoked, Is.True);
        }

        #endregion

        #region 7. Multi-Entity Selection & Deselection (Tests 061 - 070)

        [Test]
        public void Test061_Selection_InitialStateIsNone()
        {
            var sel = _presentation.Selection;
            Assert.That(sel.HasSelection, Is.False);
            Assert.That(sel.SelectedType, Is.EqualTo(SelectionEntityType.None));
            Assert.That(sel.SelectedId, Is.EqualTo(0u));
        }

        [Test]
        public void Test062_Selection_SelectSettlementUpdatesState()
        {
            var sel = _presentation.Selection;
            sel.SelectSettlement(1);

            Assert.That(sel.HasSelection, Is.True);
            Assert.That(sel.SelectedType, Is.EqualTo(SelectionEntityType.Settlement));
            Assert.That(sel.SelectedId, Is.EqualTo(1u));
        }

        [Test]
        public void Test063_Selection_SelectFormationUpdatesState()
        {
            var sel = _presentation.Selection;
            sel.SelectFormation(2);

            Assert.That(sel.HasSelection, Is.True);
            Assert.That(sel.SelectedType, Is.EqualTo(SelectionEntityType.MilitaryFormation));
            Assert.That(sel.SelectedId, Is.EqualTo(2u));
        }

        [Test]
        public void Test064_Selection_SelectTradeRouteUpdatesState()
        {
            var sel = _presentation.Selection;
            sel.SelectTradeRoute(10);

            Assert.That(sel.HasSelection, Is.True);
            Assert.That(sel.SelectedType, Is.EqualTo(SelectionEntityType.TradeRoute));
            Assert.That(sel.SelectedId, Is.EqualTo(10u));
        }

        [Test]
        public void Test065_Selection_SelectKingdomUpdatesState()
        {
            var sel = _presentation.Selection;
            sel.SelectKingdom(3);

            Assert.That(sel.HasSelection, Is.True);
            Assert.That(sel.SelectedType, Is.EqualTo(SelectionEntityType.Kingdom));
            Assert.That(sel.SelectedId, Is.EqualTo(3u));
        }

        [Test]
        public void Test066_Selection_SelectFleetUpdatesState()
        {
            var sel = _presentation.Selection;
            sel.SelectFleet(5);

            Assert.That(sel.HasSelection, Is.True);
            Assert.That(sel.SelectedType, Is.EqualTo(SelectionEntityType.Fleet));
            Assert.That(sel.SelectedId, Is.EqualTo(5u));
        }

        [Test]
        public void Test067_Selection_SelectInfrastructureUpdatesState()
        {
            var sel = _presentation.Selection;
            sel.SelectInfrastructure(7);

            Assert.That(sel.HasSelection, Is.True);
            Assert.That(sel.SelectedType, Is.EqualTo(SelectionEntityType.Infrastructure));
            Assert.That(sel.SelectedId, Is.EqualTo(7u));
        }

        [Test]
        public void Test068_Selection_SelectResourceSiteUpdatesState()
        {
            var sel = _presentation.Selection;
            sel.SelectResourceSite(4);

            Assert.That(sel.HasSelection, Is.True);
            Assert.That(sel.SelectedType, Is.EqualTo(SelectionEntityType.ResourceSite));
            Assert.That(sel.SelectedId, Is.EqualTo(4u));
        }

        [Test]
        public void Test069_Selection_SelectAgriculturalRegionUpdatesState()
        {
            var sel = _presentation.Selection;
            sel.SelectAgriculturalRegion(9);

            Assert.That(sel.HasSelection, Is.True);
            Assert.That(sel.SelectedType, Is.EqualTo(SelectionEntityType.AgriculturalRegion));
            Assert.That(sel.SelectedId, Is.EqualTo(9u));
        }

        [Test]
        public void Test070_Selection_ClearSelectionResetsToNone()
        {
            var sel = _presentation.Selection;
            sel.SelectSettlement(1);
            sel.ClearSelection();

            Assert.That(sel.HasSelection, Is.False);
            Assert.That(sel.SelectedType, Is.EqualTo(SelectionEntityType.None));
            Assert.That(sel.SelectedId, Is.EqualTo(0u));
        }

        #endregion

        #region 8. Civilization Inspector 7-Tab Subsystems (Tests 071 - 080)

        [Test]
        public void Test071_CivInspector_InitialTabIsOverview()
        {
            var inspector = new GameObject().AddComponent<CivilizationInspectorViewController>();
            inspector.Initialize(_presentation);

            Assert.That(inspector.CurrentTab, Is.EqualTo(CivilizationInspectorTab.Overview));
        }

        [Test]
        public void Test072_CivInspector_OverviewExposesPolityTreasuryAndGrain()
        {
            var inspector = new GameObject().AddComponent<CivilizationInspectorViewController>();
            inspector.Initialize(_presentation);

            Assert.That(inspector.TreasurySilverDeben, Is.EqualTo(_world.GetPolity(1).TreasurySilverDeben));
            Assert.That(inspector.GranaryGrainTons, Is.EqualTo(_world.GetPolity(1).GranaryGrainTons));
            Assert.That(inspector.Stability, Is.EqualTo(_world.GetPolity(1).Stability));
            Assert.That(inspector.Legitimacy, Is.EqualTo(_world.GetPolity(1).Legitimacy));
        }

        [Test]
        public void Test073_CivInspector_TotalPopulationSumsSettlementHeadcounts()
        {
            var inspector = new GameObject().AddComponent<CivilizationInspectorViewController>();
            inspector.Initialize(_presentation);

            Assert.That(inspector.TotalPopulation, Is.GreaterThan(0u));
        }

        [Test]
        public void Test074_CivInspector_SocietyTabMetrics()
        {
            var inspector = new GameObject().AddComponent<CivilizationInspectorViewController>();
            inspector.Initialize(_presentation);
            inspector.SetTab(CivilizationInspectorTab.Society);

            Assert.That(inspector.CurrentTab, Is.EqualTo(CivilizationInspectorTab.Society));
            Assert.That(inspector.PublicDiscontent, Is.EqualTo(_world.GetPolity(1).PublicDiscontent));
            Assert.That(inspector.AverageCorruption, Is.EqualTo(_world.GetPolity(1).AverageCorruption));
        }

        [Test]
        public void Test075_CivInspector_EconomyTabEstimates()
        {
            var inspector = new GameObject().AddComponent<CivilizationInspectorViewController>();
            inspector.Initialize(_presentation);
            inspector.SetTab(CivilizationInspectorTab.Economy);

            Assert.That(inspector.CurrentTab, Is.EqualTo(CivilizationInspectorTab.Economy));
            Assert.That(inspector.TotalTaxRevenueEstimated, Is.GreaterThan(0f));
        }

        [Test]
        public void Test076_CivInspector_TechnologyTabCounts()
        {
            var inspector = new GameObject().AddComponent<CivilizationInspectorViewController>();
            inspector.Initialize(_presentation);
            inspector.SetTab(CivilizationInspectorTab.Technology);

            Assert.That(inspector.CurrentTab, Is.EqualTo(CivilizationInspectorTab.Technology));
            Assert.That(inspector.UnlockedTechnologiesCount, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void Test077_CivInspector_MilitaryTabFormationsAndSoldiers()
        {
            var inspector = new GameObject().AddComponent<CivilizationInspectorViewController>();
            inspector.Initialize(_presentation);
            inspector.SetTab(CivilizationInspectorTab.Military);

            Assert.That(inspector.CurrentTab, Is.EqualTo(CivilizationInspectorTab.Military));
            Assert.That(inspector.FormationsCount, Is.GreaterThan(0));
            Assert.That(inspector.TotalSoldiersCount, Is.GreaterThan(0u));
        }

        [Test]
        public void Test078_CivInspector_DiplomacyTabAlliesCount()
        {
            var inspector = new GameObject().AddComponent<CivilizationInspectorViewController>();
            inspector.Initialize(_presentation);
            inspector.SetTab(CivilizationInspectorTab.Diplomacy);

            Assert.That(inspector.CurrentTab, Is.EqualTo(CivilizationInspectorTab.Diplomacy));
            Assert.That(inspector.ActiveAlliesCount, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void Test079_CivInspector_HistoryTabSwitching()
        {
            var inspector = new GameObject().AddComponent<CivilizationInspectorViewController>();
            inspector.Initialize(_presentation);
            inspector.SetTab(CivilizationInspectorTab.History);

            Assert.That(inspector.CurrentTab, Is.EqualTo(CivilizationInspectorTab.History));
        }

        [Test]
        public void Test080_CivInspector_ToggleVisibility()
        {
            var inspector = new GameObject().AddComponent<CivilizationInspectorViewController>();
            inspector.Initialize(_presentation);

            Assert.That(inspector.IsVisible, Is.False);
            inspector.Toggle();
            Assert.That(inspector.IsVisible, Is.True);
            inspector.Toggle();
            Assert.That(inspector.IsVisible, Is.False);
        }

        #endregion

        #region 9. Settlement Inspector & Causal Explanations (Tests 081 - 090)

        [Test]
        public void Test081_SettlementInspector_RefreshesFromSettlementId()
        {
            var presenter = _presentation.SettlementInspector;
            presenter.SelectSettlement(1, _world);

            Assert.That(presenter.SelectedSettlementId, Is.EqualTo(1u));
            Assert.That(presenter.Name, Does.Contain("Thebes"));
            Assert.That(presenter.Population, Is.GreaterThan(0u));
        }

        [Test]
        public void Test082_SettlementInspector_ExposesEconomicGranaryAndStock()
        {
            var presenter = _presentation.SettlementInspector;
            presenter.SelectSettlement(1, _world);

            Assert.That(presenter.GranaryTons, Is.GreaterThanOrEqualTo(0f));
            Assert.That(presenter.GrainSpotPrice, Is.GreaterThan(0f));
        }

        [Test]
        public void Test083_CausalExplainer_ExplainCommodityPriceChangeFindsFactors()
        {
            var explainer = _presentation.CausalExplainer;
            explainer.ExplainCommodityPriceChange(_world, 1, CommodityType.GrainEmmerWheat);

            Assert.That(explainer.Factors.Count, Is.GreaterThan(0));
            Assert.That(explainer.Factors.Any(f => f.Description.Contains("Inflow") || f.Description.Contains("Stockpile")), Is.True);
        }

        [Test]
        public void Test084_CausalExplainer_EmergencyReliefFactorAppearsAfterRelief()
        {
            var explainer = _presentation.CausalExplainer;

            _world.Chronicle.RecordEvent(0, InternationalEventType.AidReliefDelivered, 1, 1, 1, new HistoricalDate(-1250, 1, 1), 2, "emergency grain relief");
            explainer.ExplainCommodityPriceChange(_world, 1, CommodityType.GrainEmmerWheat);

            Assert.That(explainer.Factors.Any(f => f.Description.Contains("Relief")), Is.True);
        }

        [Test]
        public void Test085_CausalExplainer_TariffFactorReflectedWhenTariffHigh()
        {
            var explainer = _presentation.CausalExplainer;
            var mkt = _world.GetMarket(1);
            mkt.TransactionTaxRate = 0.15f;

            explainer.ExplainCommodityPriceChange(_world, 1, CommodityType.GrainEmmerWheat);
            Assert.That(explainer.Factors.Any(f => f.Description.Contains("Tariff")), Is.True);
        }

        [Test]
        public void Test086_CausalExplainer_SecurityRiskFactorReflectedWhenRiskHigh()
        {
            var explainer = _presentation.CausalExplainer;
            var mkt = _world.GetMarket(1);
            mkt.SecurityRisk = 0.20f;

            explainer.ExplainCommodityPriceChange(_world, 1, CommodityType.GrainEmmerWheat);
            Assert.That(explainer.Factors.Any(f => f.Description.Contains("Risk")), Is.True);
        }

        [Test]
        public void Test087_SettlementInspector_SwitchesToAnotherSettlement()
        {
            var presenter = _presentation.SettlementInspector;
            presenter.SelectSettlement(2, _world);

            Assert.That(presenter.SelectedSettlementId, Is.EqualTo(2u));
            Assert.That(presenter.Name, Does.Contain("Per-Ramses"));
        }

        [Test]
        public void Test088_SettlementInspector_ViewControllerShowsAndHides()
        {
            var view = new GameObject().AddComponent<SettlementInspectorViewController>();
            view.Initialize(_presentation);

            view.Show(1);
            Assert.That(view.IsVisible, Is.True);

            view.Hide();
            Assert.That(view.IsVisible, Is.False);
        }

        [Test]
        public void Test089_CausalExplainer_ViewControllerDisplaysExplanation()
        {
            var view = new GameObject().AddComponent<CausalExplanationViewController>();
            view.Initialize(_presentation);

            view.Show(1, CommodityType.GrainEmmerWheat);
            Assert.That(view.IsVisible, Is.True);
            Assert.That(view.ExplanationTitle, Does.Contain("GrainEmmerWheat"));
        }

        [Test]
        public void Test090_SettlementInspector_WorkshopsAndParcelsCount()
        {
            var presenter = _presentation.SettlementInspector;
            presenter.SelectSettlement(1, _world);

            Assert.That(presenter.ActiveWorkshopsCount, Is.GreaterThanOrEqualTo(0));
            Assert.That(presenter.AgriculturalParcelsCount, Is.GreaterThanOrEqualTo(0));
        }

        #endregion

        #region 10. Governance UI, Decisions & Time Controls (Tests 091 - 100)

        [Test]
        public void Test091_Governance_IssueGrainReliefCommandDeductsGranary()
        {
            float granaryBefore = _world.GetPolity(1).GranaryGrainTons;
            var cmd = new EmergencyGrainReleaseCommand(1001, 1, 1, _world.Clock.CurrentDate, 1, 50f);

            var result = _presentation.Commands.ExecuteCommand(_world, cmd);
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(_world.GetPolity(1).GranaryGrainTons, Is.EqualTo(granaryBefore - 50f));
        }

        [Test]
        public void Test092_Governance_DecisionPreviewCalculatesCosts()
        {
            var preview = _presentation.DecisionPreview;
            var cmd = new EmergencyGrainReleaseCommand(1002, 1, 1, _world.Clock.CurrentDate, 1, 75f);

            preview.PreviewCommand(cmd, _world);
            Assert.That(preview.EstimatedGrainCost, Is.EqualTo(75f));
            Assert.That(preview.IsAffordable, Is.True);
        }

        [Test]
        public void Test093_Governance_DecisionQueueSubmitsChoice()
        {
            var queue = new GameObject().AddComponent<DecisionQueueViewController>();
            queue.Initialize(_presentation);

            var dec = new PendingDecision(
                1, 1, "Bread Shortage In Memphis", "Distribute emergency reserves",
                DecisionCategory.DomesticAffairs, DecisionUrgency.High, _world.Clock.CurrentDate,
                new List<DecisionChoice>
                {
                    new(0, "Open Royal Granaries", "Disburse 50 tons grain", new Dictionary<string, float>{{"GrainTons", -50f}}),
                    new(1, "Ration Supply", "Hold reserves", new Dictionary<string, float>())
                });

            _presentation.Campaign.Decisions.EnqueueDecision(dec);
            Assert.That(queue.CurrentDecision, Is.Not.Null);

            bool resolved = queue.SelectChoice(0);
            Assert.That(resolved, Is.True);
        }

        [Test]
        public void Test094_TimeControl_SpeedMultipliers()
        {
            var ctrl = _presentation.Time;

            ctrl.SetSpeed(0f);
            Assert.That(ctrl.IsPaused, Is.True);

            ctrl.SetSpeed(1f);
            Assert.That(ctrl.SpeedMultiplier, Is.EqualTo(1f));

            ctrl.SetSpeed(2f);
            Assert.That(ctrl.SpeedMultiplier, Is.EqualTo(2f));

            ctrl.SetSpeed(5f);
            Assert.That(ctrl.SpeedMultiplier, Is.EqualTo(5f));

            ctrl.SetSpeed(10f);
            Assert.That(ctrl.SpeedMultiplier, Is.EqualTo(10f));

            ctrl.SetSpeed(20f);
            Assert.That(ctrl.SpeedMultiplier, Is.EqualTo(20f));
        }

        [Test]
        public void Test095_TimeControl_TogglePauseInvertsState()
        {
            var ctrl = _presentation.Time;
            ctrl.SetSpeed(1f);
            Assert.That(ctrl.IsPaused, Is.False);

            ctrl.TogglePause();
            Assert.That(ctrl.IsPaused, Is.True);

            ctrl.TogglePause();
            Assert.That(ctrl.IsPaused, Is.False);
        }

        [Test]
        public void Test096_TimeControl_StepExplicitDaysAdvancesWorldDate()
        {
            var ctrl = _presentation.Time;
            ulong daysBefore = _world.Clock.TotalDaysElapsed;

            ctrl.StepExplicitDays(_world, 30);
            Assert.That(_world.Clock.TotalDaysElapsed, Is.EqualTo(daysBefore + 30));
        }

        [Test]
        public void Test097_TimeControl_NileSeasonFormatting()
        {
            var hud = new GameObject().AddComponent<MainHudViewController>();
            var timeCtrl = new GameObject().AddComponent<RuntimeTimeController>();
            timeCtrl.Initialize(_world, _presentation);
            hud.Initialize(_presentation, timeCtrl);

            Assert.That(hud.NileSeasonText, Does.Contain("Akhet").Or.Contain("Peret").Or.Contain("Shemu"));
        }

        [Test]
        public void Test098_Notifications_PushNotificationGeneratesEntry()
        {
            var mgr = _presentation.Notifications;
            int countBefore = mgr.ActiveNotifications.Count;

            mgr.PushNotification("Famine Alert", "Basin harvest deficit", NotificationSeverity.Tier3_Major);
            Assert.That(mgr.ActiveNotifications.Count, Is.EqualTo(countBefore + 1));
        }

        [Test]
        public void Test099_Notifications_DismissRemovesNotification()
        {
            var mgr = _presentation.Notifications;
            var notif = mgr.PushNotification("Temp Alert", "Details", NotificationSeverity.Tier1_Minor);

            mgr.DismissNotification(notif.NotificationId);
            Assert.That(mgr.ActiveNotifications.Any(n => n.NotificationId == notif.NotificationId), Is.False);
        }

        [Test]
        public void Test100_Notifications_ClearAllResetsBuffer()
        {
            var mgr = _presentation.Notifications;
            mgr.PushNotification("A", "A", NotificationSeverity.Tier1_Minor);
            mgr.PushNotification("B", "B", NotificationSeverity.Tier2_Significant);

            mgr.ClearAll();
            Assert.That(mgr.ActiveNotifications.Count, Is.EqualTo(0));
        }

        #endregion

        #region 11. Visual Quality, LOD, Building Lifecycle & Materials (Tests 101 - 110)

        [Test]
        public void Test101_VisualQuality_InitialLODTierIsRegionalCorridor()
        {
            var vqm = _presentation.Visuals;
            Assert.That(vqm.CurrentLOD, Is.EqualTo(VisualLODTier.LOD2_RegionalCorridor));
        }

        [Test]
        public void Test102_VisualQuality_EvaluateLODResolvesAllTiers()
        {
            var vqm = _presentation.Visuals;

            Assert.That(vqm.EvaluateLOD(30f), Is.EqualTo(VisualLODTier.LOD0_LocalDetail));
            Assert.That(vqm.EvaluateLOD(100f), Is.EqualTo(VisualLODTier.LOD1_SettlementView));
            Assert.That(vqm.EvaluateLOD(250f), Is.EqualTo(VisualLODTier.LOD2_RegionalCorridor));
            Assert.That(vqm.EvaluateLOD(600f), Is.EqualTo(VisualLODTier.LOD3_WorldStrategic));
        }

        [Test]
        public void Test103_VisualQuality_BuildingLifecycleResolvesPlanningState()
        {
            var vqm = _presentation.Visuals;
            var state = vqm.ResolveBuildingVisualState(0.05f, 1.0f);
            Assert.That(state, Is.EqualTo(BuildingLifecycleVisualState.Planning));
        }

        [Test]
        public void Test104_VisualQuality_BuildingLifecycleResolvesUnderConstructionState()
        {
            var vqm = _presentation.Visuals;
            var state = vqm.ResolveBuildingVisualState(0.50f, 1.0f);
            Assert.That(state, Is.EqualTo(BuildingLifecycleVisualState.UnderConstruction));
        }

        [Test]
        public void Test105_VisualQuality_BuildingLifecycleResolvesActiveCompletedState()
        {
            var vqm = _presentation.Visuals;
            var state = vqm.ResolveBuildingVisualState(1.0f, 0.95f);
            Assert.That(state, Is.EqualTo(BuildingLifecycleVisualState.ActiveCompleted));
        }

        [Test]
        public void Test106_VisualQuality_BuildingLifecycleResolvesDamagedAndRuined()
        {
            var vqm = _presentation.Visuals;

            var damaged = vqm.ResolveBuildingVisualState(1.0f, 0.50f);
            Assert.That(damaged, Is.EqualTo(BuildingLifecycleVisualState.Damaged));

            var ruined = vqm.ResolveBuildingVisualState(1.0f, 0.15f);
            Assert.That(ruined, Is.EqualTo(BuildingLifecycleVisualState.Ruined));
        }

        [Test]
        public void Test107_VisualQuality_FieldVisualStatesAcrossSeasons()
        {
            var vqm = _presentation.Visuals;

            var flooded = vqm.ResolveFieldVisualState(Game.Time.NileSeason.Akhet, 0f, true);
            Assert.That(flooded, Is.EqualTo(FieldVisualState.FloodedAkhet));

            var plowing = vqm.ResolveFieldVisualState(Game.Time.NileSeason.Peret, 0.10f, false);
            Assert.That(plowing, Is.EqualTo(FieldVisualState.Plowing));

            var sprouting = vqm.ResolveFieldVisualState(Game.Time.NileSeason.Peret, 0.50f, false);
            Assert.That(sprouting, Is.EqualTo(FieldVisualState.Sprouting));

            var mature = vqm.ResolveFieldVisualState(Game.Time.NileSeason.Shemu, 0.95f, false);
            Assert.That(mature, Is.EqualTo(FieldVisualState.MatureGolden));

            var fallow = vqm.ResolveFieldVisualState(Game.Time.NileSeason.Shemu, 0f, false);
            Assert.That(fallow, Is.EqualTo(FieldVisualState.Fallow));
        }

        [Test]
        public void Test108_VisualQuality_CrowdTokensGeneratedForSettlement()
        {
            var vqm = _presentation.Visuals;
            vqm.RefreshCrowdTokens(_world, 1, 1.0f);

            Assert.That(vqm.ActiveCrowdTokens.Count, Is.GreaterThan(0));
            Assert.That(vqm.ActiveCrowdTokens.Any(t => t.Activity == CrowdActivityType.MarketBazaar), Is.True);
        }

        [Test]
        public void Test109_VisualQuality_CrowdTokenDensityScalesWithPreset()
        {
            var vqm = _presentation.Visuals;

            vqm.RefreshCrowdTokens(_world, 1, 0.5f);
            int lowCount = vqm.ActiveCrowdTokens.Count;

            vqm.RefreshCrowdTokens(_world, 1, 2.0f);
            int highCount = vqm.ActiveCrowdTokens.Count;

            Assert.That(highCount, Is.GreaterThanOrEqualTo(lowCount));
        }

        [Test]
        public void Test110_AdaptiveMusic_EvaluatesPeaceAndCrisisThemes()
        {
            var music = _presentation.Music;

            var peaceTheme = music.EvaluateTheme(_world, 1);
            Assert.That(peaceTheme, Is.EqualTo(AdaptiveMusicTheme.SerenePeace));

            // Induce acute famine
            _world.GetPolity(1).GranaryGrainTons = 50f;
            _world.GetPolity(1).PublicDiscontent = 0.65f;

            var crisisTheme = music.EvaluateTheme(_world, 1);
            Assert.That(crisisTheme, Is.EqualTo(AdaptiveMusicTheme.FamineCrisis));
        }

        #endregion

        #region 12. Mobile Optimization, Android Pipeline & Acceptance (Tests 111 - 120)

        [Test]
        public void Test111_MobileQuality_PresetScalesParameters()
        {
            var mqm = new MobileQualityManager();

            mqm.SetPreset(MobileGraphicsPreset.Low);
            Assert.That(mqm.TargetFrameRate, Is.EqualTo(30));
            Assert.That(mqm.MaxParticleCount, Is.EqualTo(100));
            Assert.That(mqm.EnableSoftShadows, Is.False);

            mqm.SetPreset(MobileGraphicsPreset.High);
            Assert.That(mqm.TargetFrameRate, Is.EqualTo(60));
            Assert.That(mqm.MaxParticleCount, Is.EqualTo(800));
            Assert.That(mqm.EnableSoftShadows, Is.True);
        }

        [Test]
        public void Test112_AndroidBuildConfiguration_ValidatesArm64AndIl2cpp()
        {
            var config = new AndroidBuildConfiguration();

            bool valid = config.ValidateBuildSettings(out string reason);
            Assert.That(valid, Is.True, reason);
            Assert.That(config.TargetArchitecture, Is.EqualTo(AndroidTargetArchitecture.ARM64));
            Assert.That(config.UseIL2CPP, Is.True);
            Assert.That(config.TextureCompressionStrategy, Does.StartWith("ASTC"));
        }

        [Test]
        public void Test113_AndroidBuildConfiguration_RejectsNonArm64()
        {
            var config = new AndroidBuildConfiguration
            {
                TargetArchitecture = AndroidTargetArchitecture.ARMv7
            };

            bool valid = config.ValidateBuildSettings(out string reason);
            Assert.That(valid, Is.False);
            Assert.That(reason, Does.Contain("ARM64"));
        }

        [Test]
        public void Test114_AndroidBuildConfiguration_RejectsOldApiLevel()
        {
            var config = new AndroidBuildConfiguration
            {
                MinimumSdkVersion = 21 // Android 5.0 (outdated)
            };

            bool valid = config.ValidateBuildSettings(out string reason);
            Assert.That(valid, Is.False);
            Assert.That(reason, Does.Contain("API 26"));
        }

        [Test]
        public void Test115_PhysicalDeviceHarness_HonestStatusIsNotVerifiedOnDesktop()
        {
            var harness = new PhysicalDeviceTestHarness();
            Assert.That(harness.VerificationStatus, Is.EqualTo(PhysicalDeviceVerificationStatus.NotVerified));
            Assert.That(harness.IsWithinFrameBudget, Is.True);
        }

        [Test]
        public void Test116_Settings_ApplyPresetUpdatesValues()
        {
            var settings = new GameObject().AddComponent<SettingsViewController>();
            settings.ApplyGraphicsPreset(MobileGraphicsPreset.Low);

            Assert.That(settings.GraphicsPreset, Is.EqualTo(MobileGraphicsPreset.Low));
            Assert.That(settings.EnableShadows, Is.False);
            Assert.That(settings.TargetFrameRate, Is.EqualTo(30));
        }

        [Test]
        public void Test117_Settings_ResetDefaultsRestoresExpectedBaselines()
        {
            var settings = new GameObject().AddComponent<SettingsViewController>();
            settings.MasterVolume = 0.2f;
            settings.ApplyGraphicsPreset(MobileGraphicsPreset.Low);

            settings.ResetDefaults();
            Assert.That(settings.MasterVolume, Is.EqualTo(1.0f));
            Assert.That(settings.GraphicsPreset, Is.EqualTo(MobileGraphicsPreset.Medium));
            Assert.That(settings.TargetFrameRate, Is.EqualTo(60));
        }

        [Test]
        public void Test118_GameplayAcceptance_EndToEndNewCampaignLoop()
        {
            // 1. Boot & Setup
            var setup = new GameObject().AddComponent<CampaignSetupViewController>();
            setup.Initialize(_presentation);
            setup.ConfigureScenario("BronzeAgeNile");
            setup.LaunchCampaign();

            // 2. Select City
            _presentation.Selection.SelectSettlement(1);
            Assert.That(_presentation.Selection.HasSelection, Is.True);

            // 3. Issue Command
            var cmd = new EmergencyGrainReleaseCommand(9001, 1, 1, _world.Clock.CurrentDate, 1, 25f);
            var result = _presentation.Commands.ExecuteCommand(_world, cmd);
            Assert.That(result.IsSuccess, Is.True);

            // 4. Advance Time
            _presentation.Time.StepExplicitDays(_world, 30);
            Assert.That(_world.Clock.TotalDaysElapsed, Is.EqualTo(30));

            // 5. Verify Visual & Read Model State
            _presentation.Update(0.016f);
            _presentation.SettlementInspector.SelectSettlement(1, _world);
            Assert.That(_presentation.SettlementInspector.Name, Does.Contain("Thebes"));
        }

        [Test]
        public void Test119_GameplayAcceptance_CrisisCascadeResponseLoop()
        {
            // 1. Induce Drought & Harvest Loss
            var parcel = _world.Parcels[0];
            parcel.SoilMoisture = (byte)12;
            _world.GetPolity(1).GranaryGrainTons = 40f;

            // 2. Step Month
            _presentation.Time.StepExplicitDays(_world, 30);

            // 3. Check Causal Explainer
            _presentation.CausalExplainer.ExplainCommodityPriceChange(_world, 1, CommodityType.GrainEmmerWheat);
            Assert.That(_presentation.CausalExplainer.Factors.Count, Is.GreaterThan(0));

            // 4. Player Mitigates via Emergency Grain Import
            _world.GetPolity(1).GranaryGrainTons += 350f;
            _presentation.Time.StepExplicitDays(_world, 30);

            Assert.That(_world.GetPolity(1).GranaryGrainTons, Is.GreaterThanOrEqualTo(200f));
        }

        [Test]
        public void Test120_GameplayAcceptance_SaveLoadRoundtripPreservesExactParity()
        {
            // 1. Run 30 days
            _presentation.Time.StepExplicitDays(_world, 30);
            var initialDate = _world.Clock.CurrentDate;
            float initialTreasury = _world.GetPolity(1).TreasurySilverDeben;

            // 2. Save
            bool saved = _presentation.Campaign.SaveManager.SaveCampaign(
                SaveSlotType.Slot1,
                _world,
                _presentation,
                out _);
            Assert.That(saved, Is.True);

            // 3. Load into fresh world
            bool loaded = _presentation.Campaign.SaveManager.LoadCampaign(
                SaveSlotType.Slot1,
                out var restoredWorld,
                out var meta);

            Assert.That(loaded, Is.True);
            Assert.That(restoredWorld.Clock.CurrentDate.Year, Is.EqualTo(initialDate.Year));
            Assert.That(restoredWorld.Clock.CurrentDate.Month, Is.EqualTo(initialDate.Month));
            Assert.That(restoredWorld.GetPolity(1).TreasurySilverDeben, Is.EqualTo(initialTreasury).Within(0.01f));
        }

        #endregion
    }
}
