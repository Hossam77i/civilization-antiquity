using System;
using System.Collections.Generic;
using System.Linq;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Presentation.Camera;
using Game.Presentation.Commands;
using Game.Presentation.Knowledge;
using Game.Presentation.Map;
using Game.Presentation.Notifications;
using Game.Presentation.Performance;
using Game.Presentation.Selection;
using Game.Presentation.Time;
using Game.Presentation.UI;
using Game.Presentation.Views;
using Game.Presentation.Visualization;
using Game.Presentation.World;
using Game.Simulation.Monuments;
using Game.Simulation.Politics;
using Game.Simulation.World;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Stage3PresentationTests
    {
        private static SimulationWorld CreateScenarioWorld(ulong seed = 4242UL)
        {
            return BronzeAgeNileScenario.CreateDefault(seed);
        }

        #region Architecture & Command Pipeline Validation

        [Test]
        public void Test01_Architecture_PresentationNeverDirectlyMutatesSimulation()
        {
            var world = CreateScenarioWorld(101UL);
            var root = new CivilizationPresentationRoot();
            root.Initialize(world, 1);

            // Read model is purely read-only projection
            var settlement = root.SettlementInspector;
            settlement.Inspect(world, 1);
            Assert.That(settlement.CurrentSettlement, Is.Not.Null);

            // Verify read model properties cannot alter simulation state
            uint originalPop = world.GetSettlement(1).TotalPopulation;
            Assert.That(settlement.CurrentSettlement.TotalPopulation, Is.EqualTo(originalPop));

            // Verify presentation state maintains separate root
            Assert.That(root.AuthoritativeWorld, Is.SameAs(world));
            Assert.That(root.PlayerKingdomId, Is.EqualTo(1));
        }

        [Test]
        public void Test02_CommandPipeline_ValidCommandExecutesSuccessfully()
        {
            var world = CreateScenarioWorld(102UL);
            var root = new CivilizationPresentationRoot();
            root.Initialize(world, 1);

            float initialTax = world.GetMarket(1).TransactionTaxRate;
            var cmd = new SetTaxPolicyCommand(1, 1, 1, world.Clock.CurrentDate, 1, 0.12f);

            var result = root.IssuePlayerCommand(cmd);

            Assert.That(result.IsSuccess, Is.True, result.Message);
            Assert.That(result.Status, Is.EqualTo(CommandStatus.Success));
            Assert.That(world.GetMarket(1).TransactionTaxRate, Is.EqualTo(0.12f));
            Assert.That(root.Commands.History.TotalCommandsExecuted, Is.EqualTo(1));

            // Verify consequence captured in Chronicle
            bool eventFound = world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.PoliticalReformEnacted);
            Assert.That(eventFound, Is.True);
        }

        [Test]
        public void Test03_CommandPipeline_InvalidCommandReturnsStructuredRejection()
        {
            var world = CreateScenarioWorld(103UL);
            var root = new CivilizationPresentationRoot();
            root.Initialize(world, 1);

            // Attempt to release 99,999 tons of grain when royal granary only has ~1500 tons
            var cmd = new EmergencyGrainReleaseCommand(2, 1, 1, world.Clock.CurrentDate, 1, 99999f);

            var result = root.IssuePlayerCommand(cmd);

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Status, Is.EqualTo(CommandStatus.InsufficientResources));
            Assert.That(result.MissingRequirements.Count, Is.GreaterThan(0));
            Assert.That(result.MissingRequirements[0], Does.Contain("shortage in royal granary"));

            // Simulation state must remain completely unaltered
            Assert.That(world.GetPolity(1).GranaryGrainTons, Is.GreaterThan(1000f));
        }

        [Test]
        public void Test04_CommandPipeline_DeterministicReplayMatchesCommandStream()
        {
            ulong seed = 7777UL;

            // Run 1: Issue command stream
            var world1 = CreateScenarioWorld(seed);
            var root1 = new CivilizationPresentationRoot();
            root1.Initialize(world1, 1);

            var cmd1 = new SetTaxPolicyCommand(1, 1, 1, world1.Clock.CurrentDate, 1, 0.08f);
            var cmd2 = new RecruitSoldiersCommand(2, 1, 1, world1.Clock.CurrentDate, 1, 20);

            root1.IssuePlayerCommand(cmd1);
            root1.Time.StepExplicitDays(world1, 15);
            root1.IssuePlayerCommand(cmd2);
            root1.Time.StepExplicitDays(world1, 15);

            // Run 2: Replay identical commands onto fresh identical world
            var world2 = CreateScenarioWorld(seed);
            var root2 = new CivilizationPresentationRoot();
            root2.Initialize(world2, 1);

            root2.IssuePlayerCommand(cmd1);
            root2.Time.StepExplicitDays(world2, 15);
            root2.IssuePlayerCommand(cmd2);
            root2.Time.StepExplicitDays(world2, 15);

            // Assert exact bit-for-bit parity
            Assert.That(world2.GetMarket(1).TransactionTaxRate, Is.EqualTo(world1.GetMarket(1).TransactionTaxRate));
            Assert.That(world2.GetPolity(1).TreasurySilverDeben, Is.EqualTo(world1.GetPolity(1).TreasurySilverDeben).Within(0.01f));
            Assert.That(world2.Formations[0].RecruitsCount, Is.EqualTo(world1.Formations[0].RecruitsCount));
            Assert.That(world2.Chronicle.AllRecords.Count, Is.EqualTo(world1.Chronicle.AllRecords.Count));
        }

        #endregion

        #region Read Models, Time Controls & Camera

        [Test]
        public void Test05_ReadModelFactory_ProjectsFidelityWithoutLeakingCollections()
        {
            var world = CreateScenarioWorld(105UL);

            var worldModel = ReadModelFactory.CreateWorldReadModel(world);
            Assert.That(worldModel, Is.Not.Null);
            Assert.That(worldModel.ActivePolitiesCount, Is.EqualTo(4));
            Assert.That(worldModel.TotalWorldSouls, Is.GreaterThan(0));

            var polityModel = ReadModelFactory.CreatePolityReadModel(world, 1);
            Assert.That(polityModel, Is.Not.Null);
            Assert.That(polityModel.Name, Does.Contain("Kemet"));
            Assert.That(polityModel.RoyalTreasurySilverDeben, Is.EqualTo(5000f));
            Assert.That(polityModel.CompositeLegitimacy, Is.GreaterThan(0.70f));

            var settlementModel = ReadModelFactory.CreateSettlementReadModel(world, 1);
            Assert.That(settlementModel, Is.Not.Null);
            Assert.That(settlementModel.Name, Does.Contain("Thebes"));
            Assert.That(settlementModel.TotalPopulation, Is.GreaterThan(0));

            var marketModel = ReadModelFactory.CreateMarketReadModel(world, 1);
            Assert.That(marketModel, Is.Not.Null);
            Assert.That(marketModel.Commodities.Count, Is.GreaterThan(0));
            Assert.That(marketModel.Commodities.Any(c => c.Commodity == CommodityType.GrainEmmerWheat), Is.True);
        }

        [Test]
        public void Test06_TimeController_StepDaysAndPauseSemantics()
        {
            var world = CreateScenarioWorld(106UL);
            var root = new CivilizationPresentationRoot();
            root.Initialize(world, 1);

            int startYear = world.Clock.CurrentDate.Year;
            ulong startDay = world.Clock.TotalDaysElapsed;

            // Pause prevents real-time advance
            root.Time.Pause();
            Assert.That(root.Time.IsPaused, Is.True);
            root.Update(5.0f); // 5 real seconds elapse
            Assert.That(world.Clock.TotalDaysElapsed, Is.EqualTo(startDay));

            // Resume advances days
            root.Time.Resume();
            Assert.That(root.Time.IsPaused, Is.False);
            root.Update(2.0f); // 2 real seconds at Normal speed = 2 simulation days
            Assert.That(world.Clock.TotalDaysElapsed, Is.EqualTo(startDay + 2));

            // Fast speed advances more days
            root.Time.SetSpeed(TimeSpeed.Fast);
            root.Update(1.0f); // 1 real second at Fast speed (5 days/sec) = 5 days
            Assert.That(world.Clock.TotalDaysElapsed, Is.EqualTo(startDay + 7));
        }

        [Test]
        public void Test07_CivilizationCamera_PanZoomRotateAndFocus()
        {
            var camera = new CivilizationCameraController();

            Assert.That(camera.CurrentZoomLevel, Is.EqualTo(CameraZoomLevel.Region));

            // Zoom in to settlement level
            camera.Zoom(-320f);
            camera.Update(1.0f);
            Assert.That(camera.CurrentZoomLevel, Is.EqualTo(CameraZoomLevel.Settlement) | Is.EqualTo(CameraZoomLevel.District));

            // Pan and clamp
            camera.Pan(50f, 100f);
            camera.Update(0.5f);
            Assert.That(camera.Position.X, Is.GreaterThan(0f));

            // Focus on Thebes
            camera.FocusOnSettlement(1, desiredZoom: 35f);
            camera.Update(1.0f);
            Assert.That(camera.Position.X, Is.EqualTo(0f).Within(1.0f));
            Assert.That(camera.Position.Y, Is.EqualTo(0f).Within(1.0f));
            Assert.That(camera.CurrentZoomLevel, Is.EqualTo(CameraZoomLevel.Settlement));
        }

        #endregion

        #region Map Layers, Visual Identity & Presentation UI

        [Test]
        public void Test08_MapLayers_ToggleAndCompositeVisualGeneration()
        {
            var world = CreateScenarioWorld(108UL);
            var map = new MapLayerManager();

            Assert.That(map.IsLayerActive(MapLayerType.Geography), Is.True);
            Assert.That(map.IsLayerActive(MapLayerType.Trade), Is.True);

            // Toggle Military layer
            map.ToggleLayer(MapLayerType.Military);
            Assert.That(map.IsLayerActive(MapLayerType.Military), Is.True);

            // Generate composite visual data
            var data = map.GenerateCompositeVisualData(world);
            Assert.That(data, Is.Not.Null);
            Assert.That(data.Settlements.Count, Is.EqualTo(world.Settlements.Count));
            Assert.That(data.TradeRoutes.Count, Is.GreaterThan(0));
            Assert.That(data.TotalVisibleElements, Is.GreaterThan(0));
        }

        [Test]
        public void Test09_SettlementVisualIdentity_DerivesFromSimulationState()
        {
            var world = CreateScenarioWorld(109UL);

            var visualThebes = SettlementVisualIdentity.DeriveFromSimulation(world, 1);
            Assert.That(visualThebes, Is.Not.Null);
            Assert.That(visualThebes.SettlementName, Does.Contain("Thebes"));
            Assert.That(visualThebes.Districts.Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(visualThebes.Districts.Any(d => d.DistrictName.Contains("Granary")), Is.True);
            Assert.That(visualThebes.Districts.Any(d => d.DistrictName.Contains("Artisan")), Is.True);

            var visualByblos = SettlementVisualIdentity.DeriveFromSimulation(world, 3);
            Assert.That(visualByblos, Is.Not.Null);
            Assert.That(visualByblos.Districts.Any(d => d.DistrictName.Contains("Harbor")), Is.True);
        }

        [Test]
        public void Test10_CausalExplainer_DecomposesSpotPriceAndLegitimacyShifts()
        {
            var world = CreateScenarioWorld(110UL);
            var explainer = new CausalExplanationPresenter();

            // Query why grain price is at current value in Thebes
            explainer.ExplainCommodityPriceChange(world, 1, CommodityType.GrainEmmerWheat);

            Assert.That(explainer.MetricTitle, Does.Contain("GrainEmmerWheat"));
            Assert.That(explainer.Factors.Count, Is.GreaterThan(0));
            Assert.That(explainer.DetailedNarrativeExplanation, Is.Not.Null);

            // Query ruler legitimacy
            explainer.ExplainRulerLegitimacy(world, 1);
            Assert.That(explainer.MetricTitle, Does.Contain("Legitimacy"));
            Assert.That(explainer.Factors.Count, Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void Test11_ChronicleBrowser_CausalDagNavigation()
        {
            var world = CreateScenarioWorld(111UL);
            var browser = new ChronicleBrowserPresenter();

            // Record antecedent cause and consequence
            var date = world.Clock.CurrentDate;
            world.Chronicle.RecordEvent(0, InternationalEventType.SeasonalHydrologyTransition, 1, 1, 1, date, 2, "High Nile flood inundated agricultural basins.");
            uint rootId = world.Chronicle.AllRecords[^1].RecordId;

            world.Chronicle.RecordEvent(rootId, InternationalEventType.ProductionCycleCompleted, 1, 1, 1, date, 2, "Bountiful harvest harvested from flooded basins.");
            uint harvestId = world.Chronicle.AllRecords[^1].RecordId;

            browser.Refresh(world);
            Assert.That(browser.FilteredEvents.Count, Is.GreaterThanOrEqualTo(2));

            // Select consequence and navigate to antecedent
            browser.SelectEvent(world, harvestId);
            Assert.That(browser.SelectedRecord.RecordId, Is.EqualTo(harvestId));
            Assert.That(browser.AntecedentCauseRecord, Is.Not.Null);
            Assert.That(browser.AntecedentCauseRecord.RecordId, Is.EqualTo(rootId));

            // Navigate backwards
            browser.NavigateToAntecedent(world);
            Assert.That(browser.SelectedRecord.RecordId, Is.EqualTo(rootId));
            Assert.That(browser.ConsequenceRecords.Count, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Test12_NotificationManager_PrioritizesAndAggregates()
        {
            var notifMgr = new NotificationManager();
            var date = new Game.Time.HistoricalDate(-1250, 1, 1);

            // Push routine trade notification twice on same date -> Aggregated into 1
            notifMgr.PushNotification(NotificationSeverity.Informational, "Trade Caravan Arrived", "Grain caravan arrived in Thebes.", date);
            notifMgr.PushNotification(NotificationSeverity.Informational, "Trade Caravan Arrived", "Another caravan arrived in Thebes.", date);

            Assert.That(notifMgr.Notifications.Count, Is.EqualTo(1));
            Assert.That(notifMgr.Notifications[0].AggregatedCount, Is.EqualTo(2));

            // Push critical notification -> Not aggregated, prioritized
            notifMgr.PushNotification(NotificationSeverity.Critical, "CRITICAL: Famine Erupted!", "Severe famine in Delta.", date);

            Assert.That(notifMgr.Notifications.Count, Is.EqualTo(2));
            Assert.That(notifMgr.UnreadCount, Is.EqualTo(2));

            notifMgr.MarkAllAsRead();
            Assert.That(notifMgr.UnreadCount, Is.EqualTo(0));
        }

        [Test]
        public void Test13_FogOfKnowledge_DomesticObservationVsForeignUncertainty()
        {
            var world = CreateScenarioWorld(113UL);
            var fog = new FogOfKnowledgeManager { PlayerKingdomId = 1 };

            // Domestic settlement (Thebes = 1) is 100% directly observed
            var domesticConfidence = fog.EvaluateSettlementConfidence(world, 1);
            Assert.That(domesticConfidence, Is.EqualTo(InformationConfidenceLevel.DirectObservation));
            Assert.That(fog.ObfuscateValueForPlayer(100f, domesticConfidence), Is.EqualTo(100f));

            // Foreign settlement (Byblos = 3 or Timna = 4) has uncertain knowledge unless treaty/spies present
            var foreignConfidence = fog.EvaluateSettlementConfidence(world, 4);
            Assert.That(foreignConfidence, Is.Not.EqualTo(InformationConfidenceLevel.DirectObservation));
        }

        [Test]
        public void Test14_MobilePerformance_Tier1BudgetAndZeroAllocations()
        {
            var quality = new QualityTierManager(DeviceQualityTier.Tier1_HelioG85);
            var monitor = new PresentationPerformanceMonitor();

            var profile = quality.CurrentProfile;
            Assert.That(profile.Tier, Is.EqualTo(DeviceQualityTier.Tier1_HelioG85));
            Assert.That(profile.TargetFrameRate, Is.EqualTo(30));
            Assert.That(profile.MaxDrawCallsBudget, Is.EqualTo(150));
            Assert.That(profile.MaxTrianglesBudget, Is.EqualTo(100_000));

            // Record frame and check budget
            monitor.CurrentDrawCallsEstimate = 45;
            monitor.RecordFrame(0.0333f); // ~30 FPS

            Assert.That(monitor.IsWithinBudget(profile), Is.True);
            Assert.That(monitor.SmoothedFps, Is.GreaterThanOrEqualTo(25f));

            // Test zero heap allocations during presentation update
            var world = CreateScenarioWorld(114UL);
            var root = new CivilizationPresentationRoot();
            root.Initialize(world, 1);
            root.Update(0.033f); // Warmup

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long bytesBefore = GC.GetAllocatedBytesForCurrentThread();
            root.Update(0.016f); // Single frame update
            long bytesAfter = GC.GetAllocatedBytesForCurrentThread();

            long allocated = bytesAfter - bytesBefore;
            Assert.That(allocated, Is.EqualTo(0L), $"Presentation update must allocate 0 bytes, but allocated {allocated} bytes.");
        }

        #endregion

        #region Master Playable Journey Test

        [Test]
        public void Test15_PlayableScenario_EndToEndFirstPlayableLoop()
        {
            // Scenario 66: Automated end-to-end playable user journey:
            // 1. Enter World (Bronze Age Nile)
            var world = CreateScenarioWorld(4242UL);
            var root = new CivilizationPresentationRoot();
            root.Initialize(world, playerKingdomId: 1);

            Assert.That(root.IsInitialized, Is.True);
            Assert.That(root.PlayerKingdomId, Is.EqualTo(1));

            // 2. Select Civilization (Kingdom of Kemet) & Inspect Topbar Dashboard
            var dashboard = root.Dashboard;
            Assert.That(dashboard.CurrentPolity.Name, Does.Contain("Kemet"));
            float initialTreasury = dashboard.CurrentPolity.RoyalTreasurySilverDeben;
            float initialGranary = dashboard.CurrentPolity.GranaryGrainTons;
            Assert.That(initialTreasury, Is.EqualTo(5000f));
            Assert.That(initialGranary, Is.EqualTo(1500f));

            // 3. Inspect Capital Settlement (Thebes)
            root.Selection.SelectSettlement(1);
            var inspector = root.SettlementInspector;
            Assert.That(inspector.SelectedSettlementId, Is.EqualTo(1));
            Assert.That(inspector.CurrentSettlement.Name, Does.Contain("Thebes"));
            Assert.That(inspector.CurrentVisualIdentity.Districts.Count, Is.GreaterThan(0));

            // 4. Inspect Economy (Thebes Grain Market)
            var market = inspector.CurrentMarket;
            var grainRec = market.Commodities.First(c => c.Commodity == CommodityType.GrainEmmerWheat);
            float initialGrainSpot = grainRec.LastSpotPrice;
            float initialGrainStock = grainRec.CurrentStock;

            // 5. Make Policy Decision: Enact Emergency Grain Relief of 100 tons into market
            var releaseCmd = new EmergencyGrainReleaseCommand(
                CommandId: 101,
                PlayerId: 1,
                KingdomId: 1,
                IssuedDate: world.Clock.CurrentDate,
                SettlementId: 1,
                ReleaseGrainTons: 100f);

            var cmdResult = root.IssuePlayerCommand(releaseCmd);
            Assert.That(cmdResult.IsSuccess, Is.True, cmdResult.Message);

            // 6. Advance Time 30 Days
            root.Time.StepExplicitDays(world, 30);

            // 7. Inspect Consequence: Royal Granary depleted by 100 tons, market grain stock boosted, spot price cooled
            inspector.Refresh(world);
            dashboard.Refresh(world);

            Assert.That(dashboard.CurrentPolity.GranaryGrainTons, Is.LessThan(initialGranary));
            world.GetMarket(1).TryGetRecord(CommodityType.GrainEmmerWheat, out var grainAfter);
            Assert.That(grainAfter.CurrentStock, Is.GreaterThan(initialGrainStock));
            Assert.That(grainAfter.LastSpotPrice, Is.LessThan(initialGrainSpot));

            // 8. Open Chronicle: Verify Relief Event Logged
            root.ChronicleBrowser.Refresh(world, InternationalEventType.AidReliefDelivered);
            Assert.That(root.ChronicleBrowser.FilteredEvents.Count, Is.GreaterThan(0));
            Assert.That(root.ChronicleBrowser.FilteredEvents[0].NarrativeSummary, Does.Contain("emergency grain relief"));

            // 9. Causal Explainer: Query "Why did grain price change?"
            root.CausalExplainer.ExplainCommodityPriceChange(world, 1, CommodityType.GrainEmmerWheat);
            Assert.That(root.CausalExplainer.Factors.Any(f => f.Description.Contains("Relief")), Is.True);

            // 10. Issue Second Decision: Recruit 25 soldiers into royal guard formation
            uint initialPersonnel = world.Formations[0].TotalHeadcount;
            var recruitCmd = new RecruitSoldiersCommand(
                CommandId: 102,
                PlayerId: 1,
                KingdomId: 1,
                IssuedDate: world.Clock.CurrentDate,
                FormationId: 1,
                RecruitCount: 25);

            var recruitResult = root.IssuePlayerCommand(recruitCmd);
            Assert.That(recruitResult.IsSuccess, Is.True, recruitResult.Message);

            // 11. Advance Time 15 Days
            root.Time.StepExplicitDays(world, 15);

            // 12. Verify State Changes: Recruits added to formation, treasury deducted
            Assert.That(world.Formations[0].TotalHeadcount, Is.EqualTo(initialPersonnel + 25));
            dashboard.Refresh(world);
            Assert.That(dashboard.CurrentPolity.RoyalTreasurySilverDeben, Is.LessThan(initialTreasury));

            // Complete playable loop verified end-to-end!
        }

        #endregion
    }
}
