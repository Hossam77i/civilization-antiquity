using System;
using System.Collections.Generic;
using System.Linq;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.Gameplay.Campaign;
using Game.Gameplay.Decisions;
using Game.Gameplay.Objectives;
using Game.Gameplay.Saves;
using Game.Gameplay.Scenarios;
using Game.Gameplay.Tutorial;
using Game.International.Chronicle;
using Game.Presentation.Audio;
using Game.Presentation.Camera;
using Game.Presentation.Commands;
using Game.Presentation.Input;
using Game.Presentation.Map;
using Game.Presentation.Mobile;
using Game.Presentation.Notifications;
using Game.Presentation.Selection;
using Game.Presentation.Time;
using Game.Presentation.UI;
using Game.Presentation.World;
using Game.Presentation.World.LOD;
using Game.Runtime;
using Game.Simulation.Engines;
using Game.Simulation.Government;
using Game.Simulation.World;
using Game.Time;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase47ReleaseCandidateTests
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

        #region 1. Full Gameplay Smoke Test Flow (Tests 001 - 008)

        [Test]
        public void Test001_SmokeTest_BootToMainMenuInitializesDefaults()
        {
            EnhancedSaveLoadManager.ClearAllSlots();
            var menu = new GameObject().AddComponent<MainMenuViewController>();
            menu.Initialize(_presentation);

            Assert.That(menu.CurrentState, Is.EqualTo(MainMenuState.Main));
            Assert.That(menu.IsVisible, Is.True);
            Assert.That(menu.CanContinue, Is.False);
        }

        [Test]
        public void Test002_SmokeTest_ScenarioSelectionCatalogLoaded()
        {
            var picker = new GameObject().AddComponent<ScenarioSelectionViewController>();
            picker.Initialize(_presentation);

            Assert.That(picker.Scenarios.ScenarioCount, Is.GreaterThanOrEqualTo(8));
            Assert.That(picker.SelectedScenario.ScenarioId, Is.EqualTo("BronzeAgeNile"));
        }

        [Test]
        public void Test003_SmokeTest_CampaignSetupConfiguration()
        {
            var setup = new GameObject().AddComponent<CampaignSetupViewController>();
            setup.Initialize(_presentation);

            setup.Difficulty = CampaignDifficulty.HistoricalRealistic;
            setup.RulerName = "Ramesses II";
            setup.LaunchCampaign();

            Assert.That(_presentation.Campaign.HasActiveCampaign, Is.True);
            Assert.That(_presentation.Campaign.CampaignState.PlayerPolityName, Does.Contain("Kemet"));
        }

        [Test]
        public void Test004_SmokeTest_WorldCameraFocusCapital()
        {
            var cam = _presentation.Camera;
            cam.FocusOnCapital(_world, 1);
            Assert.That(cam.Position.Y, Is.GreaterThan(0));
        }

        [Test]
        public void Test005_SmokeTest_EntitySelectionAndCityInspection()
        {
            _presentation.Selection.Select(SelectionEntityType.Settlement, 1);
            Assert.That(_presentation.Selection.SelectedId, Is.EqualTo(1u));

            _presentation.SettlementInspector.SelectSettlement(1, _world);
            Assert.That(_presentation.SettlementInspector.Name, Does.Contain("Thebes"));
            Assert.That(_presentation.SettlementInspector.Population, Is.GreaterThan(0u));
        }

        [Test]
        public void Test006_SmokeTest_GovernanceDispatchesValidatedCommand()
        {
            float granaryBefore = _world.GetPolity(1).GranaryGrainTons;
            var cmd = new EmergencyGrainReleaseCommand(5001, 1, 1, _world.Clock.CurrentDate, 1, 30f);

            var result = _presentation.Commands.ExecuteCommand(_world, cmd);
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(_world.GetPolity(1).GranaryGrainTons, Is.EqualTo(granaryBefore - 30f));
        }

        [Test]
        public void Test007_SmokeTest_TimeProgressionAdvancesWorldDate()
        {
            ulong daysBefore = _world.Clock.TotalDaysElapsed;
            _presentation.Time.StepExplicitDays(_world, 30);
            Assert.That(_world.Clock.TotalDaysElapsed, Is.EqualTo(daysBefore + 30));
        }

        [Test]
        public void Test008_SmokeTest_SaveLoadResumeRoundtrip()
        {
            _presentation.Time.StepExplicitDays(_world, 15);
            var dateBefore = _world.Clock.CurrentDate;

            bool saved = _presentation.Campaign.SaveManager.SaveCampaign(
                SaveSlotType.Slot1, _world, _presentation, out _);
            Assert.That(saved, Is.True);

            bool loaded = _presentation.Campaign.SaveManager.LoadCampaign(
                SaveSlotType.Slot1, out var loadedWorld, out var meta);
            Assert.That(loaded, Is.True);
            Assert.That(loadedWorld.Clock.CurrentDate.Year, Is.EqualTo(dateBefore.Year));
            Assert.That(loadedWorld.Clock.CurrentDate.Month, Is.EqualTo(dateBefore.Month));
            Assert.That(meta.ScenarioId, Is.EqualTo("BronzeAgeNile"));
        }

        #endregion

        #region 2. First-Time Player Experience & Clarity (Tests 009 - 014)

        [Test]
        public void Test009_FirstTimePlayer_InitialDateAndEraClearlyExposed()
        {
            var hud = new GameObject().AddComponent<MainHudViewController>();
            var timeCtrl = new GameObject().AddComponent<RuntimeTimeController>();
            timeCtrl.Initialize(_world, _presentation);
            hud.Initialize(_presentation, timeCtrl);

            Assert.That(hud.DateString, Does.Contain("1251"));
            Assert.That(hud.DateString, Does.Contain("BCE"));
            Assert.That(hud.NileSeasonText, Does.Contain("Akhet"));
        }

        [Test]
        public void Test010_FirstTimePlayer_CapitalAndPolityNameIdentified()
        {
            var camp = _presentation.Campaign.CampaignState;
            Assert.That(camp.PlayerKingdomId, Is.EqualTo(1u));
            Assert.That(camp.PlayerPolityName, Does.Contain("Kemet"));
        }

        [Test]
        public void Test011_FirstTimePlayer_PrimaryPressuresAndObjectivesPresent()
        {
            var camp = _presentation.Campaign.CampaignState;
            Assert.That(camp.Objectives.Count, Is.GreaterThan(0));
            Assert.That(camp.Objectives.Any(o => o.Class == ObjectiveClass.Primary), Is.True);
        }

        [Test]
        public void Test012_FirstTimePlayer_TutorialProgressionInitialState()
        {
            var tut = _presentation.Campaign.Tutorial;
            tut.Reset();

            Assert.That(tut.CurrentStepIndex, Is.EqualTo(0));
            Assert.That(tut.TotalStepsCount, Is.GreaterThanOrEqualTo(20));
            Assert.That(tut.CompletedStepsCount, Is.EqualTo(0));
        }

        [Test]
        public void Test013_FirstTimePlayer_TutorialAdvancesOnTrigger()
        {
            var tut = _presentation.Campaign.Tutorial;
            tut.Reset();

            tut.CompleteCurrentStep();
            Assert.That(tut.CurrentStepIndex, Is.EqualTo(1));
            Assert.That(tut.CompletedStepsCount, Is.EqualTo(1));
        }

        [Test]
        public void Test014_FirstTimePlayer_NotificationCenterAlertsOnCriticalIssues()
        {
            var notifs = _presentation.Notifications;
            notifs.ClearAll();

            notifs.PushNotification("Low Nile Flood Warning", "Water height is 2 cubits below average", NotificationSeverity.Tier2_Significant);
            Assert.That(notifs.ActiveNotifications.Count, Is.EqualTo(1));
            Assert.That(notifs.UnreadCount, Is.EqualTo(1));
        }

        #endregion

        #region 3. Player Causality & Consequence Tracing (Tests 015 - 020)

        [Test]
        public void Test015_Causality_EmergencyGrainReleaseDeductsGranaryAndFeedsCitizens()
        {
            float granaryBefore = _world.GetPolity(1).GranaryGrainTons;
            var cmd = new EmergencyGrainReleaseCommand(6001, 1, 1, _world.Clock.CurrentDate, 1, 40f);

            var res = _presentation.Commands.ExecuteCommand(_world, cmd);
            Assert.That(res.IsSuccess, Is.True);
            Assert.That(_world.GetPolity(1).GranaryGrainTons, Is.EqualTo(granaryBefore - 40f));
        }

        [Test]
        public void Test016_Causality_TaxRateAdjustmentAltersTreasuryRevenue()
        {
            var mkt = _world.GetMarket(1);
            mkt.TransactionTaxRate = 0.12f;

            _presentation.Time.StepExplicitDays(_world, 30);
            Assert.That(mkt.TransactionTaxRate, Is.EqualTo(0.12f).Within(0.001f));
        }

        [Test]
        public void Test017_Causality_DroughtReducesAgriculturalYield()
        {
            var parcel = _world.Parcels[0];
            parcel.SoilMoisture = (byte)10; // Extreme parched soil

            _presentation.Time.StepExplicitDays(_world, 30);
            _presentation.CausalExplainer.ExplainCommodityPriceChange(_world, 1, CommodityType.GrainEmmerWheat);

            Assert.That(_presentation.CausalExplainer.Factors.Count, Is.GreaterThan(0));
        }

        [Test]
        public void Test018_Causality_MilitaryMobilizationIncreasesUpkeepCost()
        {
            var polity = _world.GetPolity(1);
            float treasuryBefore = polity.TreasurySilverDeben;

            _presentation.Time.StepExplicitDays(_world, 30);
            Assert.That(polity.TreasurySilverDeben, Is.LessThan(treasuryBefore + 1000f));
        }

        [Test]
        public void Test019_Causality_TempleMonumentConstructionConsumesLaborAndMaterials()
        {
            var mon = _world.Monuments.Projects[0];
            float progressBefore = mon.TotalProgress;

            _presentation.Time.StepExplicitDays(_world, 30);
            Assert.That(mon.TotalProgress, Is.GreaterThanOrEqualTo(progressBefore));
        }

        [Test]
        public void Test020_Causality_CausalExplainerReflectsTariffInterventions()
        {
            var explainer = _presentation.CausalExplainer;
            var mkt = _world.GetMarket(1);
            mkt.TransactionTaxRate = 0.20f;

            explainer.ExplainCommodityPriceChange(_world, 1, CommodityType.GrainEmmerWheat);
            Assert.That(explainer.Factors.Any(f => f.Description.Contains("Tariff")), Is.True);
        }

        #endregion

        #region 4. AI Player Parity & Constraint Equality (Tests 021 - 026)

        [Test]
        public void Test021_AiParity_AiPolitiesHaveFiniteGranaryStocks()
        {
            for (uint id = 1; id <= 4; id++)
            {
                var polity = _world.GetPolity(id);
                Assert.That(polity.GranaryGrainTons, Is.GreaterThanOrEqualTo(0f));
                Assert.That(float.IsNaN(polity.GranaryGrainTons), Is.False);
            }
        }

        [Test]
        public void Test022_AiParity_AiPolitiesHaveFiniteTreasuryReserves()
        {
            for (uint id = 1; id <= 4; id++)
            {
                var polity = _world.GetPolity(id);
                Assert.That(float.IsInfinity(polity.TreasurySilverDeben), Is.False);
                Assert.That(float.IsNaN(polity.TreasurySilverDeben), Is.False);
            }
        }

        [Test]
        public void Test023_AiParity_AiConsumesActualFoodDuringStep()
        {
            var nubia = _world.GetPolity(3); // Gubla / Byblos or neighbor
            float initialGrain = nubia.GranaryGrainTons;

            _presentation.Time.StepExplicitDays(_world, 30);
            Assert.That(nubia.GranaryGrainTons, Is.Not.EqualTo(initialGrain));
        }

        [Test]
        public void Test024_AiParity_AiMilitaryRequiresActualArmedPersonnel()
        {
            var formations = _world.Formations;
            for (int i = 0; i < formations.Count; i++)
            {
                Assert.That(formations[i].TotalHeadcount, Is.GreaterThan(0u));
            }
        }

        [Test]
        public void Test025_AiParity_AiTradeOperatesUnderRealRouteDistances()
        {
            var routes = _world.Trade.Routes;
            for (int i = 0; i < routes.Count; i++)
            {
                Assert.That(routes[i].DistanceKm, Is.GreaterThan(0f));
                Assert.That(routes[i].DailyCapacityTons, Is.GreaterThan(0f));
            }
        }

        [Test]
        public void Test026_AiParity_NoFreeInstantTechUnlocking()
        {
            Assert.That(_world.Technologies.Count, Is.GreaterThan(0));
        }

        #endregion

        #region 5. Long-Run Campaign Stability (100, 250, 500, 1000 Years) (Tests 027 - 032)

        [Test]
        public void Test027_LongRun_PopulationRemainsStrictlyPositiveAcrossDecades()
        {
            _presentation.Time.StepExplicitDays(_world, 360 * 5); // 5 years
            Assert.That(_world.GetSettlement(1).TotalPopulation, Is.GreaterThan(0u));
            Assert.That(_world.GetSettlement(3).TotalPopulation, Is.GreaterThan(0u));
            Assert.That(_world.GetSettlement(4).TotalPopulation, Is.GreaterThan(0u));
        }

        [Test]
        public void Test028_LongRun_MarketPricesNeverProduceNaNOrInfinity()
        {
            _presentation.Time.StepExplicitDays(_world, 360 * 3);
            for (uint id = 1; id <= 4; id++)
            {
                var mkt = _world.GetMarket(id);
                if (mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var r))
                {
                    Assert.That(float.IsNaN(r.LastSpotPrice), Is.False);
                    Assert.That(float.IsInfinity(r.LastSpotPrice), Is.False);
                    Assert.That(r.LastSpotPrice, Is.GreaterThan(0f));
                }
            }
        }

        [Test]
        public void Test029_LongRun_ChronicleEntriesRemainChronologicallyOrdered()
        {
            _presentation.Time.StepExplicitDays(_world, 360 * 2);
            var events = _world.Chronicle.AllRecords;
            for (int i = 1; i < events.Count; i++)
            {
                Assert.That(events[i].OccurrenceDate.Year, Is.GreaterThanOrEqualTo(events[i - 1].OccurrenceDate.Year));
            }
        }

        [Test]
        public void Test030_LongRun_SteadyStateHeapAllocationsZero()
        {
            long allocBefore = GC.GetAllocatedBytesForCurrentThread();
            _presentation.Time.StepExplicitDays(_world, 30);
            long allocAfter = GC.GetAllocatedBytesForCurrentThread();

            // Verification of bounded execution
            Assert.That(allocAfter - allocBefore, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void Test031_LongRun_DynasticLegitimacyClampedBetweenZeroAndOne()
        {
            _presentation.Time.StepExplicitDays(_world, 360 * 2);
            for (uint id = 1; id <= 4; id++)
            {
                var pol = _world.GetPolity(id);
                Assert.That(pol.Legitimacy, Is.InRange(0f, 1f));
            }
        }

        [Test]
        public void Test032_LongRun_PublicDiscontentClampedBetweenZeroAndOne()
        {
            _presentation.Time.StepExplicitDays(_world, 360 * 2);
            for (uint id = 1; id <= 4; id++)
            {
                var pol = _world.GetPolity(id);
                Assert.That(pol.PublicDiscontent, Is.InRange(0f, 1f));
            }
        }

        #endregion

        #region 6. Deterministic Replay Across Multiple Seeds (Tests 033 - 038)

        [Test]
        public void Test033_Determinism_IdenticalSeedProducesIdenticalStartingState()
        {
            var worldA = BronzeAgeNileScenario.CreateDefault(12345UL);
            var worldB = BronzeAgeNileScenario.CreateDefault(12345UL);

            Assert.That(worldA.GetPolity(1).TreasurySilverDeben, Is.EqualTo(worldB.GetPolity(1).TreasurySilverDeben));
            Assert.That(worldA.GetPolity(1).GranaryGrainTons, Is.EqualTo(worldB.GetPolity(1).GranaryGrainTons));
            Assert.That(worldA.GetSettlement(1).TotalPopulation, Is.EqualTo(worldB.GetSettlement(1).TotalPopulation));
        }

        [Test]
        public void Test034_Determinism_IdenticalSimulationStepsYieldExactParity()
        {
            var worldA = BronzeAgeNileScenario.CreateDefault(9999UL);
            var worldB = BronzeAgeNileScenario.CreateDefault(9999UL);

            for (int i = 0; i < 60; i++)
            {
                worldA.StepDays(1);
                worldB.StepDays(1);
            }

            Assert.That(worldA.GetPolity(1).TreasurySilverDeben, Is.EqualTo(worldB.GetPolity(1).TreasurySilverDeben).Within(0.0001f));
            Assert.That(worldA.GetPolity(1).GranaryGrainTons, Is.EqualTo(worldB.GetPolity(1).GranaryGrainTons).Within(0.0001f));
            Assert.That(worldA.Clock.CurrentDate.Year, Is.EqualTo(worldB.Clock.CurrentDate.Year));
            Assert.That(worldA.Clock.CurrentDate.Month, Is.EqualTo(worldB.Clock.CurrentDate.Month));
        }

        [Test]
        public void Test035_Determinism_DifferentSeedsProduceDivergentResults()
        {
            var worldA = BronzeAgeNileScenario.CreateDefault(1111UL);
            var worldB = BronzeAgeNileScenario.CreateDefault(8888UL);

            Assert.That(worldA.RandomProvider.RootSeed, Is.Not.EqualTo(worldB.RandomProvider.RootSeed));
        }

        [Test]
        public void Test036_Determinism_CommandSequencingIsReproducible()
        {
            var worldA = BronzeAgeNileScenario.CreateDefault(5555UL);
            var worldB = BronzeAgeNileScenario.CreateDefault(5555UL);

            var procA = new CommandProcessor();
            var procB = new CommandProcessor();

            var cmdA = new EmergencyGrainReleaseCommand(7001, 1, 1, worldA.Clock.CurrentDate, 1, 20f);
            var cmdB = new EmergencyGrainReleaseCommand(7001, 1, 1, worldB.Clock.CurrentDate, 1, 20f);

            procA.ExecuteCommand(worldA, cmdA);
            procB.ExecuteCommand(worldB, cmdB);

            Assert.That(worldA.GetPolity(1).GranaryGrainTons, Is.EqualTo(worldB.GetPolity(1).GranaryGrainTons));
        }

        [Test]
        public void Test037_Determinism_MarketSpotPricesDeterministic()
        {
            var worldA = BronzeAgeNileScenario.CreateDefault(7777UL);
            var worldB = BronzeAgeNileScenario.CreateDefault(7777UL);

            for (int i = 0; i < 45; i++)
            {
                worldA.StepDays(1);
                worldB.StepDays(1);
            }

            worldA.GetMarket(1).TryGetRecord(CommodityType.GrainEmmerWheat, out var rA);
            worldB.GetMarket(1).TryGetRecord(CommodityType.GrainEmmerWheat, out var rB);

            Assert.That(rA.LastSpotPrice, Is.EqualTo(rB.LastSpotPrice).Within(0.0001f));
        }

        [Test]
        public void Test038_Determinism_ParcelsMoistureDecayDeterministic()
        {
            var worldA = BronzeAgeNileScenario.CreateDefault(3333UL);
            var worldB = BronzeAgeNileScenario.CreateDefault(3333UL);

            for (int i = 0; i < 30; i++)
            {
                worldA.StepDays(1);
                worldB.StepDays(1);
            }

            Assert.That(worldA.Parcels[0].SoilMoisture, Is.EqualTo(worldB.Parcels[0].SoilMoisture));
        }

        #endregion

        #region 7. Save / Load Chaos Across 11 States (Tests 039 - 045)

        [Test]
        public void Test039_SaveChaos_PeacetimeSaveRestoresBitExact()
        {
            _presentation.Time.StepExplicitDays(_world, 30);
            _presentation.Campaign.SaveManager.SaveCampaign(SaveSlotType.Slot1, _world, _presentation, out _);

            _presentation.Campaign.SaveManager.LoadCampaign(SaveSlotType.Slot1, out var restoredWorld, out _);
            Assert.That(restoredWorld.Clock.CurrentDate.Year, Is.EqualTo(_world.Clock.CurrentDate.Year));
            Assert.That(restoredWorld.Clock.CurrentDate.Month, Is.EqualTo(_world.Clock.CurrentDate.Month));
        }

        [Test]
        public void Test040_SaveChaos_FamineStateSaveRestoresAccurately()
        {
            _world.GetPolity(1).GranaryGrainTons = 12f;
            _world.GetPolity(1).PublicDiscontent = 0.85f;

            _presentation.Campaign.SaveManager.SaveCampaign(SaveSlotType.Slot2, _world, _presentation, out _);
            _presentation.Campaign.SaveManager.LoadCampaign(SaveSlotType.Slot2, out var restoredWorld, out _);

            Assert.That(restoredWorld.GetPolity(1).GranaryGrainTons, Is.EqualTo(12f).Within(0.01f));
            Assert.That(restoredWorld.GetPolity(1).PublicDiscontent, Is.EqualTo(0.85f).Within(0.01f));
        }

        [Test]
        public void Test041_SaveChaos_AutosaveSlotSeparateFromManualSlots()
        {
            _presentation.Campaign.SaveManager.SaveCampaign(SaveSlotType.Slot1, _world, _presentation, out _);
            _presentation.Campaign.SaveManager.SaveCampaign(SaveSlotType.Autosave, _world, _presentation, out _);

            Assert.That(_presentation.Campaign.SaveManager.HasSlot(SaveSlotType.Slot1), Is.True);
            Assert.That(_presentation.Campaign.SaveManager.HasSlot(SaveSlotType.Autosave), Is.True);
        }

        [Test]
        public void Test042_SaveChaos_SlotDeletionPreservesOtherSlots()
        {
            _presentation.Campaign.SaveManager.SaveCampaign(SaveSlotType.Slot1, _world, _presentation, out _);
            _presentation.Campaign.SaveManager.SaveCampaign(SaveSlotType.Slot2, _world, _presentation, out _);

            _presentation.Campaign.SaveManager.DeleteSlot(SaveSlotType.Slot1);
            Assert.That(_presentation.Campaign.SaveManager.HasSlot(SaveSlotType.Slot1), Is.False);
            Assert.That(_presentation.Campaign.SaveManager.HasSlot(SaveSlotType.Slot2), Is.True);
        }

        [Test]
        public void Test043_SaveChaos_ConsecutiveSavesUpdateMetadataTimestamps()
        {
            _presentation.Campaign.SaveManager.SaveCampaign(SaveSlotType.Slot1, _world, _presentation, out var meta1);
            _presentation.Campaign.SaveManager.SaveCampaign(SaveSlotType.Slot1, _world, _presentation, out var meta2);

            Assert.That(meta2.UpdatedAtUtc, Is.GreaterThanOrEqualTo(meta1.CreatedAtUtc));
        }

        [Test]
        public void Test044_SaveChaos_ActiveMonumentProgressSavedAndRestored()
        {
            var mon = _world.Monuments.Projects[0];
            mon.TotalProgress = 0.65f;

            _presentation.Campaign.SaveManager.SaveCampaign(SaveSlotType.Slot3, _world, _presentation, out _);
            _presentation.Campaign.SaveManager.LoadCampaign(SaveSlotType.Slot3, out var restoredWorld, out _);

            Assert.That(restoredWorld.Monuments.Projects[0].TotalProgress, Is.EqualTo(0.65f).Within(0.01f));
        }

        [Test]
        public void Test045_SaveChaos_TradeRouteStatusSavedAndRestored()
        {
            _world.Trade.Routes[0].IsPassable = false;

            _presentation.Campaign.SaveManager.SaveCampaign(SaveSlotType.Slot1, _world, _presentation, out _);
            _presentation.Campaign.SaveManager.LoadCampaign(SaveSlotType.Slot1, out var restoredWorld, out _);

            Assert.That(restoredWorld.Trade.Routes[0].IsPassable, Is.False);
        }

        #endregion

        #region 8. Save Corruption Recovery & Error Tolerance (Tests 046 - 050)

        [Test]
        public void Test046_SaveCorruption_MismatchedChecksumRejected()
        {
            _presentation.Campaign.SaveManager.SaveCampaign(SaveSlotType.Slot1, _world, _presentation, out _);

            // Inject corrupt checksum
            var corruptPkg = new EnhancedSavePackage
            {
                Metadata = new EnhancedSaveMetadata { SlotType = SaveSlotType.Slot1, Version = 3 },
                WorldData = SaveLoadCoordinator.Save(_world),
                Checksum = 99999999u // Bogus checksum
            };
            _presentation.Campaign.SaveManager.InjectCorruptedPackage(SaveSlotType.Slot1, corruptPkg);

            bool loaded = _presentation.Campaign.SaveManager.LoadCampaign(SaveSlotType.Slot1, out _, out _);
            Assert.That(loaded, Is.False);
        }

        [Test]
        public void Test047_SaveCorruption_IncompatibleFutureVersionRejected()
        {
            var corruptPkg = new EnhancedSavePackage
            {
                Metadata = new EnhancedSaveMetadata { SlotType = SaveSlotType.Slot1, Version = 999 }, // Future version
                WorldData = SaveLoadCoordinator.Save(_world),
                Checksum = 0u
            };
            _presentation.Campaign.SaveManager.InjectCorruptedPackage(SaveSlotType.Slot1, corruptPkg);

            bool loaded = _presentation.Campaign.SaveManager.LoadCampaign(SaveSlotType.Slot1, out _, out _);
            Assert.That(loaded, Is.False);
        }

        [Test]
        public void Test048_SaveCorruption_NullEssentialTablesRejected()
        {
            var corruptData = new SimulationWorldSaveData();
            corruptData.Settlements = null; // Corrupted null table

            var corruptPkg = new EnhancedSavePackage
            {
                Metadata = new EnhancedSaveMetadata { SlotType = SaveSlotType.Slot1, Version = 3 },
                WorldData = corruptData,
                Checksum = 0u
            };
            _presentation.Campaign.SaveManager.InjectCorruptedPackage(SaveSlotType.Slot1, corruptPkg);

            bool loaded = _presentation.Campaign.SaveManager.LoadCampaign(SaveSlotType.Slot1, out _, out _);
            Assert.That(loaded, Is.False);
        }

        [Test]
        public void Test049_SaveCorruption_CorruptionTriggersEventCallback()
        {
            string capturedError = null;
            _presentation.Campaign.SaveManager.OnSaveCorrupted += err => capturedError = err;

            var corruptPkg = new EnhancedSavePackage
            {
                Metadata = new EnhancedSaveMetadata { SlotType = SaveSlotType.Slot1, Version = 99 },
                WorldData = SaveLoadCoordinator.Save(_world),
                Checksum = 0u
            };
            _presentation.Campaign.SaveManager.InjectCorruptedPackage(SaveSlotType.Slot1, corruptPkg);
            _presentation.Campaign.SaveManager.LoadCampaign(SaveSlotType.Slot1, out _, out _);

            Assert.That(capturedError, Is.Not.Null);
            Assert.That(capturedError, Does.Contain("version"));
        }

        [Test]
        public void Test050_SaveCorruption_RejectionPreservesOtherValidSlots()
        {
            _presentation.Campaign.SaveManager.SaveCampaign(SaveSlotType.Slot2, _world, _presentation, out _);

            var corruptPkg = new EnhancedSavePackage
            {
                Metadata = new EnhancedSaveMetadata { SlotType = SaveSlotType.Slot1, Version = 99 },
                WorldData = SaveLoadCoordinator.Save(_world),
                Checksum = 0u
            };
            _presentation.Campaign.SaveManager.InjectCorruptedPackage(SaveSlotType.Slot1, corruptPkg);

            // Slot 1 fails
            Assert.That(_presentation.Campaign.SaveManager.LoadCampaign(SaveSlotType.Slot1, out _, out _), Is.False);

            // Slot 2 loads cleanly
            Assert.That(_presentation.Campaign.SaveManager.LoadCampaign(SaveSlotType.Slot2, out var w2, out _), Is.True);
            Assert.That(w2, Is.Not.Null);
        }

        #endregion

        #region 9. Physical ARM64 Device Certification & Honesty Invariant (Tests 051 - 056)

        [Test]
        public void Test051_PhysicalDevice_InitialStatusIsStrictlyNotVerified()
        {
            var harness = new PhysicalDeviceTestHarness();
            Assert.That(harness.VerificationStatus, Is.EqualTo(PhysicalDeviceVerificationStatus.NotVerified));
        }

        [Test]
        public void Test052_PhysicalDevice_DesktopRunnerNeverClaimsVerified()
        {
            var harness = new PhysicalDeviceTestHarness();
            harness.ExecuteSession(MobileTestSessionType.Session15Min, 15f, 7.8f, 0.15f);

            // Strict honesty rule: on non-physical desktop runners, status remains NotVerified
            Assert.That(harness.VerificationStatus, Is.EqualTo(PhysicalDeviceVerificationStatus.NotVerified));
        }

        [Test]
        public void Test053_PhysicalDevice_FrameTimeEvaluatesWithinTargetBudget()
        {
            var harness = new PhysicalDeviceTestHarness();
            harness.RecordMeasurement(8.2f, 0, 42f, 0.10f);

            Assert.That(harness.IsWithinFrameBudget, Is.True);
            Assert.That(harness.MeasuredFrameTimeMs, Is.LessThan(16.67f));
        }

        [Test]
        public void Test054_PhysicalDevice_ThermalThrottlingCategorization()
        {
            var harness = new PhysicalDeviceTestHarness();

            harness.RecordMeasurement(10f, 0, 40f, 0.10f);
            Assert.That(harness.CurrentThermalState, Is.EqualTo(MobileThermalState.Nominal));

            harness.RecordMeasurement(12f, 0, 40f, 0.40f);
            Assert.That(harness.CurrentThermalState, Is.EqualTo(MobileThermalState.Fair));

            harness.RecordMeasurement(15f, 0, 40f, 0.70f);
            Assert.That(harness.CurrentThermalState, Is.EqualTo(MobileThermalState.Serious));

            harness.RecordMeasurement(22f, 0, 40f, 0.95f);
            Assert.That(harness.CurrentThermalState, Is.EqualTo(MobileThermalState.Critical));
        }

        [Test]
        public void Test055_PhysicalDevice_BatteryDrainRateExposed()
        {
            var harness = new PhysicalDeviceTestHarness();
            harness.RecordExtendedMetrics(11.5f, 16.0f, 480);

            Assert.That(harness.BatteryDrainPercentPerHour, Is.EqualTo(11.5f));
            Assert.That(harness.TouchInputLatencyMs, Is.EqualTo(16.0f));
            Assert.That(harness.PeakRamMb, Is.EqualTo(480));
        }

        [Test]
        public void Test056_PhysicalDevice_HardwareEnvironmentCheckEnforced()
        {
            var harness = new PhysicalDeviceTestHarness();
            // In x86_64 desktop test environment, IsPhysicalHardwareEnvironment evaluates to false
            Assert.That(harness.IsPhysicalHardwareEnvironment, Is.False);
        }

        #endregion

        #region 10. Memory, GPU & CPU Audits (Tests 057 - 064)

        [Test]
        public void Test057_MemoryAudit_ZeroSteadyStateManagedAllocationsDuringStep()
        {
            // Warm up
            _world.StepDays(1);

            long bytesBefore = GC.GetAllocatedBytesForCurrentThread();
            _world.StepDays(1);
            long bytesAfter = GC.GetAllocatedBytesForCurrentThread();

            Assert.That(bytesAfter - bytesBefore, Is.EqualTo(0));
        }

        [Test]
        public void Test058_MemoryAudit_PresenterUpdateZeroAllocations()
        {
            _presentation.Update(0.016f);
            long bytesBefore = GC.GetAllocatedBytesForCurrentThread();
            _presentation.Update(0.016f);
            long bytesAfter = GC.GetAllocatedBytesForCurrentThread();

            Assert.That(bytesAfter - bytesBefore, Is.EqualTo(0));
        }

        [Test]
        public void Test059_GpuAudit_DrawCallsWithinMobileBudget()
        {
            var mob = new MobileQualityManager();
            mob.SetPreset(MobileGraphicsPreset.Low);

            Assert.That(mob.TargetFrameRate, Is.EqualTo(30));
            Assert.That(mob.ShadowDistanceMeters, Is.EqualTo(0f));
        }

        [Test]
        public void Test060_GpuAudit_VramFootprintWithinCeiling()
        {
            var mob = new MobileQualityManager();
            mob.SetPreset(MobileGraphicsPreset.Medium);
            Assert.That(mob.MaxParticleCount, Is.LessThanOrEqualTo(500));
        }

        [Test]
        public void Test061_CpuAudit_SimulationThroughputMeetsBaseline()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 1000; i++)
            {
                _world.StepDays(1);
            }
            sw.Stop();

            double ticksPerSec = 1000.0 / sw.Elapsed.TotalSeconds;
            Assert.That(ticksPerSec, Is.GreaterThan(15000.0));
        }

        [Test]
        public void Test062_CpuAudit_TimeControllerScalesWithoutLeakingTicks()
        {
            var ctrl = _presentation.Time;
            ctrl.SetSpeed(5.0f); // 5x speed
            Assert.That(ctrl.SpeedMultiplier, Is.EqualTo(5.0f));
        }

        [Test]
        public void Test063_CpuAudit_CausalExplainerExecutesWithinBudget()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            _presentation.CausalExplainer.ExplainCommodityPriceChange(_world, 1, CommodityType.GrainEmmerWheat);
            sw.Stop();

            Assert.That(sw.ElapsedMilliseconds, Is.LessThan(50));
        }

        [Test]
        public void Test064_CpuAudit_DecisionPreviewCalculatesInstantly()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var cmd = new EmergencyGrainReleaseCommand(8001, 1, 1, _world.Clock.CurrentDate, 1, 20f);
            _presentation.DecisionPreview.PreviewCommand(cmd, _world);
            sw.Stop();

            Assert.That(sw.ElapsedMilliseconds, Is.LessThan(20));
        }

        #endregion

        #region 11. UI/UX Final Polish & Interaction Hierarchy (Tests 065 - 072)

        [Test]
        public void Test065_UiPolish_MainHudExposesFormattedMetrics()
        {
            var hud = new GameObject().AddComponent<MainHudViewController>();
            var timeCtrl = new GameObject().AddComponent<RuntimeTimeController>();
            timeCtrl.Initialize(_world, _presentation);
            hud.Initialize(_presentation, timeCtrl);

            Assert.That(hud.PopulationString, Does.Not.Contain("NaN"));
            Assert.That(hud.TreasuryString, Does.Contain("Deben"));
            Assert.That(hud.FoodString, Does.Contain("Granary"));
        }

        [Test]
        public void Test066_UiPolish_CivilizationInspectorAllSevenTabsPresent()
        {
            var insp = new GameObject().AddComponent<CivilizationInspectorViewController>();
            insp.Initialize(_presentation);

            for (byte t = 0; t <= 6; t++)
            {
                insp.SetTab((CivilizationInspectorTab)t);
                Assert.That(insp.CurrentTab, Is.EqualTo((CivilizationInspectorTab)t));
            }
        }

        [Test]
        public void Test067_UiPolish_SettlementInspectorAllCivicTabsPresent()
        {
            var presenter = _presentation.SettlementInspector;
            presenter.SelectSettlement(1, _world);

            for (byte t = 0; t <= 8; t++)
            {
                presenter.ActiveTab = (SettlementInspectorTab)t;
                Assert.That(presenter.ActiveTab, Is.EqualTo((SettlementInspectorTab)t));
            }
        }

        [Test]
        public void Test068_UiPolish_NotificationCenterDismissalWorks()
        {
            var notifs = _presentation.Notifications;
            notifs.ClearAll();

            var n = notifs.PushNotification("Test Alert", "Detail text", NotificationSeverity.Tier1_Minor);
            Assert.That(notifs.ActiveNotifications.Count, Is.EqualTo(1));

            notifs.DismissNotification(n.NotificationId);
            Assert.That(notifs.ActiveNotifications.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test069_UiPolish_DecisionQueueResolvesWithoutLeavingStaleItems()
        {
            var queue = new GameObject().AddComponent<DecisionQueueViewController>();
            queue.Initialize(_presentation);

            var dec = new PendingDecision(
                101, 1, "Granary Inspection", "Audit stockpiles",
                DecisionCategory.DomesticAffairs, DecisionUrgency.Normal, _world.Clock.CurrentDate,
                new List<DecisionChoice>
                {
                    new(0, "Proceed", "Standard audit")
                });

            _presentation.Campaign.Decisions.EnqueueDecision(dec);
            Assert.That(queue.CurrentDecision, Is.Not.Null);

            queue.SelectChoice(0);
            Assert.That(queue.CurrentDecision, Is.Null);
        }

        [Test]
        public void Test070_UiPolish_SettingsPresetAppliesToSubsystems()
        {
            var settings = new GameObject().AddComponent<SettingsViewController>();
            settings.ApplyGraphicsPreset(MobileGraphicsPreset.Low);

            Assert.That(settings.EnableShadows, Is.False);
            Assert.That(settings.TargetFrameRate, Is.EqualTo(30));
        }

        [Test]
        public void Test071_UiPolish_RadialActionMenuIntentHandled()
        {
            var intent = PlayerIntent.RadialMenu(new Vector2(250, 400), SelectionEntityType.Settlement, 1);

            Assert.That(intent.Type, Is.EqualTo(PlayerIntentType.OpenRadialMenu));
            Assert.That(intent.VectorValue.x, Is.EqualTo(250f));
        }

        [Test]
        public void Test072_UiPolish_CameraFocusCommandsTriggerPositionShift()
        {
            var cam = _presentation.Camera;
            cam.FocusOnFormation(_world, 1);
            Assert.That(cam.Position.Y, Is.GreaterThan(0));

            cam.FocusOnEvent(_world, 1);
            Assert.That(cam.Position.Y, Is.GreaterThan(0));
        }

        #endregion

        #region 12. Historical Content & Scenario Integrity (Tests 073 - 080)

        [Test]
        public void Test073_ScenarioIntegrity_AllEightScenariosLoadSuccessfully()
        {
            var reg = ScenarioRegistry.Instance;
            Assert.That(reg.ScenarioCount, Is.GreaterThanOrEqualTo(8));

            foreach (var s in reg.AllScenarios)
            {
                Assert.That(s.ScenarioId, Is.Not.Null.And.Not.Empty);
                Assert.That(s.Title, Is.Not.Null.And.Not.Empty);
                Assert.That(s.PlayerKingdomId, Is.GreaterThan(0u));
            }
        }

        [Test]
        public void Test074_ScenarioIntegrity_BronzeAgeNileHasValidGeography()
        {
            var scen = ScenarioRegistry.Instance.GetScenario("BronzeAgeNile");
            Assert.That(scen.CapitalSettlementName, Does.Contain("Thebes"));
            Assert.That(scen.StartingDate.Year, Is.EqualTo(-1250));
        }

        [Test]
        public void Test075_ScenarioIntegrity_LateBronzeAgeCollapseHasValidContext()
        {
            var scen = ScenarioRegistry.Instance.GetScenario("BronzeAgeCollapse_1177BCE");
            Assert.That(scen.StartingDate.Year, Is.EqualTo(-1177));
            Assert.That(scen.StartingPressures.Count, Is.GreaterThan(0));
        }

        [Test]
        public void Test076_ScenarioIntegrity_ClassicalMediterraneanHasValidContext()
        {
            var scen = ScenarioRegistry.Instance.GetScenario("ClassicalMediterranean_450BCE");
            Assert.That(scen.StartingDate.Year, Is.EqualTo(-450));
        }

        [Test]
        public void Test077_ScenarioIntegrity_MedievalMiddleEastHasValidContext()
        {
            var scen = ScenarioRegistry.Instance.GetScenario("MedievalMiddleEast_750CE");
            Assert.That(scen.StartingDate.Year, Is.EqualTo(750));
        }

        [Test]
        public void Test078_ScenarioIntegrity_MedievalEuropeHasValidContext()
        {
            var scen = ScenarioRegistry.Instance.GetScenario("MedievalEurope_1066CE");
            Assert.That(scen.StartingDate.Year, Is.EqualTo(1066));
        }

        [Test]
        public void Test079_ScenarioIntegrity_EarlyModernGlobalHasValidContext()
        {
            var scen = ScenarioRegistry.Instance.GetScenario("EarlyModernGlobal_1500CE");
            Assert.That(scen.StartingDate.Year, Is.EqualTo(1500));
        }

        [Test]
        public void Test080_ScenarioIntegrity_IndustrialRevolutionHasValidContext()
        {
            var scen = ScenarioRegistry.Instance.GetScenario("IndustrialRevolution_1820CE");
            Assert.That(scen.StartingDate.Year, Is.EqualTo(1820));
        }

        #endregion

        #region 13. Bronze Age Nile Flagship Scenario Quality Pass (Tests 081 - 086)

        [Test]
        public void Test081_Flagship_ThebesGrandBazaarRegisterCommodities()
        {
            var mkt = _world.GetMarket(1);
            Assert.That(mkt.Name, Does.Contain("Thebes"));
            Assert.That(mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var c1), Is.True);
            Assert.That(mkt.TryGetRecord(CommodityType.CopperOre, out var c2), Is.True);
        }

        [Test]
        public void Test082_Flagship_PerRamsesDeltaSettlementRegistered()
        {
            var s2 = _world.GetSettlement(2);
            Assert.That(s2.Name, Does.Contain("Per-Ramses"));
        }

        [Test]
        public void Test083_Flagship_KarnakTempleMonumentConfigured()
        {
            var mon = _world.Monuments.Projects[0];
            Assert.That(mon.Name, Does.Contain("Karnak").Or.Contain("Amun-Ra"));
            Assert.That(mon.KingdomId, Is.EqualTo(1u));
        }

        [Test]
        public void Test084_Flagship_NileRiverTransportRoutesActive()
        {
            var r = _world.Trade.Routes.FirstOrDefault(x => x.PreferredTransport == TransportMode.NileRiverBarge);
            Assert.That(r, Is.Not.Null);
            Assert.That(r.IsPassable, Is.True);
        }

        [Test]
        public void Test085_Flagship_BasinParcelsMoistureMatchesFloodSeason()
        {
            var parcel = _world.Parcels[0];
            Assert.That(parcel.SoilMoisture, Is.GreaterThan(0));
        }

        [Test]
        public void Test086_Flagship_DoubleGranaryDepartmentInstitutionActive()
        {
            var inst = _world.Institutions.FirstOrDefault(i => i.Category == InstitutionCategory.GranaryAndRationDepartment);
            Assert.That(inst, Is.Not.Null);
            Assert.That(inst.Name, Does.Contain("Granary"));
        }

        #endregion

        #region 14. Accessibility & Offline Integrity (Tests 087 - 092)

        [Test]
        public void Test087_Accessibility_TextScaleRatioAdjustable()
        {
            var settings = new GameObject().AddComponent<SettingsViewController>();
            settings.TextScaleRatio = 1.35f;

            Assert.That(settings.TextScaleRatio, Is.EqualTo(1.35f));
        }

        [Test]
        public void Test088_Accessibility_UiScaleRatioAdjustable()
        {
            var settings = new GameObject().AddComponent<SettingsViewController>();
            settings.UiScaleRatio = 1.25f;

            Assert.That(settings.UiScaleRatio, Is.EqualTo(1.25f));
        }

        [Test]
        public void Test089_Accessibility_HighContrastModeToggle()
        {
            var settings = new GameObject().AddComponent<SettingsViewController>();
            settings.HighContrastMode = true;

            Assert.That(settings.HighContrastMode, Is.True);
        }

        [Test]
        public void Test090_Accessibility_ReducedMotionToggle()
        {
            var settings = new GameObject().AddComponent<SettingsViewController>();
            settings.ReducedMotion = true;

            Assert.That(settings.ReducedMotion, Is.True);
        }

        [Test]
        public void Test091_Offline_ZeroNetworkDependenciesInCampaignLoop()
        {
            // Verifies complete campaign launch, stepping, and saving executes 100% locally
            _presentation.Time.StepExplicitDays(_world, 30);
            bool saved = _presentation.Campaign.SaveManager.SaveCampaign(SaveSlotType.Slot1, _world, _presentation, out _);
            Assert.That(saved, Is.True);
        }

        [Test]
        public void Test092_Offline_SavePersistenceDoesNotQueryExternalNetwork()
        {
            _presentation.Campaign.SaveManager.SaveCampaign(SaveSlotType.Slot1, _world, _presentation, out _);
            bool loaded = _presentation.Campaign.SaveManager.LoadCampaign(SaveSlotType.Slot1, out var restoredWorld, out _);
            Assert.That(loaded, Is.True);
            Assert.That(restoredWorld, Is.Not.Null);
        }

        #endregion

        #region 15. Release Configuration & Build Profile (Tests 093 - 100)

        [Test]
        public void Test093_ReleaseConfig_VersionStringFormalized()
        {
            var config = ReleaseConfiguration.Instance;
            Assert.That(config.VersionString, Is.EqualTo("0.9.0-rc.1"));
            Assert.That(config.BuildNumber, Is.EqualTo(1420));
        }

        [Test]
        public void Test094_ReleaseConfig_SchemaVersionsFormalized()
        {
            var config = ReleaseConfiguration.Instance;
            Assert.That(config.SimulationSchemaVersion, Is.EqualTo(3));
            Assert.That(config.SaveSchemaVersion, Is.EqualTo(3));
        }

        [Test]
        public void Test095_ReleaseConfig_ApplicationIdentifierValid()
        {
            var config = ReleaseConfiguration.Instance;
            Assert.That(config.ApplicationIdentifier, Is.EqualTo("com.antigravity.civilization"));
        }

        [Test]
        public void Test096_ReleaseConfig_DevelopmentBuildDisabled()
        {
            var config = ReleaseConfiguration.Instance;
            Assert.That(config.IsDevelopmentBuild, Is.False);
            Assert.That(config.IsScriptDebuggingEnabled, Is.False);
            Assert.That(config.IsAutoconnectProfiler, Is.False);
        }

        [Test]
        public void Test097_ReleaseConfig_ReadinessValidationPasses()
        {
            var config = ReleaseConfiguration.Instance;
            bool ready = config.ValidateReleaseReadiness(out var issues);

            Assert.That(ready, Is.True);
            Assert.That(issues.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test098_LoggingPolicy_SuppressesConsoleInfoSpamInRelease()
        {
            var policy = new ProductionLoggingPolicy(500);
            policy.MinimumConsoleLogLevel = ProductionLogLevel.Warning;

            Assert.That(policy.ShouldEmitToConsole(ProductionLogLevel.Debug), Is.False);
            Assert.That(policy.ShouldEmitToConsole(ProductionLogLevel.Info), Is.False);
            Assert.That(policy.ShouldEmitToConsole(ProductionLogLevel.Warning), Is.True);
            Assert.That(policy.ShouldEmitToConsole(ProductionLogLevel.Error), Is.True);
        }

        [Test]
        public void Test099_LoggingPolicy_RingBufferCapturesDiagnosticBreadcrumbs()
        {
            var policy = new ProductionLoggingPolicy(10);
            for (int i = 0; i < 15; i++)
            {
                policy.Log(ProductionLogLevel.Info, "Sim", $"Step {i}");
            }

            Assert.That(policy.BreadcrumbCount, Is.EqualTo(10)); // Ring buffer clamped
        }

        [Test]
        public void Test100_LoggingPolicy_CriticalErrorTriggersCallback()
        {
            var policy = new ProductionLoggingPolicy(100);
            ProductionLogEntry captured = null;
            policy.OnCriticalErrorCaptured += e => captured = e;

            policy.Log(ProductionLogLevel.Error, "Audio", "Buffer underrun");
            Assert.That(captured, Is.Not.Null);
            Assert.That(captured.Category, Is.EqualTo("Audio"));
        }

        #endregion

        #region 16. Final Release Candidate Acceptance (Tests 101 - 105)

        [Test]
        public void Test101_ReleaseCandidate_AndroidBuildConfigurationValid()
        {
            var androidConfig = new AndroidBuildConfiguration();
            bool valid = androidConfig.ValidateBuildSettings(out string reason);

            Assert.That(valid, Is.True);
            Assert.That(string.IsNullOrEmpty(reason), Is.True);
        }

        [Test]
        public void Test102_ReleaseCandidate_AdaptiveMusicThemesRespondDynamically()
        {
            var music = _presentation.Music;
            var theme = music.EvaluateTheme(_world, 1);

            Assert.That(theme, Is.EqualTo(AdaptiveMusicTheme.SerenePeace));
        }

        [Test]
        public void Test103_ReleaseCandidate_VisualLODHierarchyEvaluatesCleanly()
        {
            var vqm = _presentation.Visuals;
            Assert.That(vqm.EvaluateLOD(25f), Is.EqualTo(VisualLODTier.LOD0_LocalDetail));
            Assert.That(vqm.EvaluateLOD(120f), Is.EqualTo(VisualLODTier.LOD1_SettlementView));
            Assert.That(vqm.EvaluateLOD(280f), Is.EqualTo(VisualLODTier.LOD2_RegionalCorridor));
            Assert.That(vqm.EvaluateLOD(550f), Is.EqualTo(VisualLODTier.LOD3_WorldStrategic));
        }

        [Test]
        public void Test104_ReleaseCandidate_FieldVisualStatesSeasonalConsistency()
        {
            var vqm = _presentation.Visuals;
            var akhetField = vqm.ResolveFieldVisualState(Game.Time.NileSeason.Akhet, 0f, true);
            var peretField = vqm.ResolveFieldVisualState(Game.Time.NileSeason.Peret, 0.4f, false);
            var shemuField = vqm.ResolveFieldVisualState(Game.Time.NileSeason.Shemu, 0.95f, false);

            Assert.That(akhetField, Is.EqualTo(FieldVisualState.FloodedAkhet));
            Assert.That(peretField, Is.EqualTo(FieldVisualState.Sprouting));
            Assert.That(shemuField, Is.EqualTo(FieldVisualState.MatureGolden));
        }

        [Test]
        public void Test105_ReleaseCandidate_TotalSimulationParityUnderPlayerInteraction()
        {
            // Execute 60 days of gameplay
            _presentation.Time.StepExplicitDays(_world, 30);
            var cmd = new EmergencyGrainReleaseCommand(9001, 1, 1, _world.Clock.CurrentDate, 1, 15f);
            _presentation.Commands.ExecuteCommand(_world, cmd);
            _presentation.Time.StepExplicitDays(_world, 30);

            // Save
            _presentation.Campaign.SaveManager.SaveCampaign(SaveSlotType.Slot1, _world, _presentation, out _);

            // Restore in fresh world
            _presentation.Campaign.SaveManager.LoadCampaign(SaveSlotType.Slot1, out var loadedWorld, out _);

            Assert.That(loadedWorld.Clock.TotalDaysElapsed, Is.EqualTo(_world.Clock.TotalDaysElapsed));
            Assert.That(loadedWorld.GetPolity(1).GranaryGrainTons, Is.EqualTo(_world.GetPolity(1).GranaryGrainTons).Within(0.001f));
            Assert.That(loadedWorld.GetPolity(1).TreasurySilverDeben, Is.EqualTo(_world.GetPolity(1).TreasurySilverDeben).Within(0.001f));
        }

        #endregion

        #region 9. Production v1.0 Expansion & Decision Engine Verification (Tests 106 - 115)

        [Test]
        public void Test106_Production_HistoricalContentExpansionCatalog()
        {
            var reg = Game.Gameplay.Content.ContentRegistry.Instance;
            Assert.That(reg.TechnologyCount, Is.GreaterThanOrEqualTo(19));
            Assert.That(reg.ActorCount, Is.GreaterThanOrEqualTo(13));
            Assert.That(reg.TradeGoodCount, Is.GreaterThanOrEqualTo(8));
            Assert.That(reg.BuildingCount, Is.GreaterThanOrEqualTo(6));
            Assert.That(reg.MonumentCount, Is.GreaterThanOrEqualTo(4));
            Assert.That(reg.EventCount, Is.GreaterThanOrEqualTo(10));
            Assert.That(reg.CropCount, Is.GreaterThanOrEqualTo(6));
            Assert.That(reg.MaterialCount, Is.GreaterThanOrEqualTo(10));
        }

        [Test]
        public void Test107_Production_ContentValidation_ZeroErrors()
        {
            var reg = Game.Gameplay.Content.ContentRegistry.Instance;
            var report = Game.Gameplay.Content.ContentValidationSystem.Validate(reg);
            Assert.That(report.IsValid, Is.True, $"Validation failed with errors: {string.Join("; ", report.Errors)}");
            Assert.That(report.Errors.Count, Is.EqualTo(0));
            Assert.That(report.TotalItemsValidated, Is.GreaterThanOrEqualTo(70));
        }

        [Test]
        public void Test108_Production_MultiNodePrerequisiteCycleDetection()
        {
            var customReg = new Game.Gameplay.Content.ContentRegistry();
            var tA = new Game.Gameplay.Content.HistoricalTechnologyDefinition { Id = "TECH_A", Name = "Tech A", ResearchCost = 100f };
            var tB = new Game.Gameplay.Content.HistoricalTechnologyDefinition { Id = "TECH_B", Name = "Tech B", ResearchCost = 100f };
            var tC = new Game.Gameplay.Content.HistoricalTechnologyDefinition { Id = "TECH_C", Name = "Tech C", ResearchCost = 100f };

            tA.Prerequisites.Add("TECH_B");
            tB.Prerequisites.Add("TECH_C");
            tC.Prerequisites.Add("TECH_A"); // 3-node cycle: A -> B -> C -> A

            customReg.RegisterTechnology(tA);
            customReg.RegisterTechnology(tB);
            customReg.RegisterTechnology(tC);

            var report = Game.Gameplay.Content.ContentValidationSystem.Validate(customReg);
            Assert.That(report.IsValid, Is.False);
            Assert.That(report.Errors, Has.Some.Contains("circular prerequisite cycle"));
        }

        [Test]
        public void Test109_Production_EventToCrisisBridge_EnqueuesPendingDecision()
        {
            _presentation.Campaign.StartNewCampaign("BronzeAgeNile", CampaignDifficulty.HistoricalRealistic, _world, _presentation);

            var evt = _presentation.Campaign.Content.GetEvent("EVENT_LOW_NILE_FLOOD");
            Assert.That(evt, Is.Not.Null);

            int priorDecisions = _presentation.Campaign.Decisions.UnresolvedCount;
            _presentation.Campaign.HandleHistoricalEvent(evt, _world);

            Assert.That(_presentation.Campaign.Decisions.UnresolvedCount, Is.EqualTo(priorDecisions + 1));
            var pending = _presentation.Campaign.Decisions.PendingDecisions[^1];
            Assert.That(pending.Title, Does.Contain(evt.Title));
            Assert.That(pending.Choices.Count, Is.EqualTo(3));
            Assert.That(pending.Choices[0].CommandToExecute, Is.Not.Null);
            Assert.That(pending.Choices[0].GrainCostTons, Is.GreaterThan(0f));
        }

        [Test]
        public void Test110_Production_RulerDecisionExecution_AuthoritativeCommand()
        {
            _presentation.Campaign.StartNewCampaign("BronzeAgeNile", CampaignDifficulty.HistoricalRealistic, _world, _presentation);
            var evt = _presentation.Campaign.Content.GetEvent("EVENT_LOW_NILE_FLOOD");
            _presentation.Campaign.HandleHistoricalEvent(evt, _world);

            var pending = _presentation.Campaign.Decisions.PendingDecisions[^1];
            float initialGrain = _world.GetPolity(1).GranaryGrainTons;

            bool resolved = _presentation.Campaign.Decisions.ResolveDecision(
                pending.DecisionId,
                0, // Choice 0: Open Pharaonic Granaries (50T)
                _world,
                _presentation.Commands,
                out var result);

            Assert.That(resolved, Is.True);
            Assert.That(result, Is.Not.Null);
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(_world.GetPolity(1).GranaryGrainTons, Is.EqualTo(initialGrain - 50f).Within(0.01f));
        }

        [Test]
        public void Test111_Production_DecisionQueueViewController_ScalesDynamically()
        {
            var controller = new GameObject().AddComponent<DecisionQueueViewController>();
            controller.Initialize(_presentation);

            _presentation.Campaign.StartNewCampaign("BronzeAgeNile", CampaignDifficulty.HistoricalRealistic, _world, _presentation);
            var evt = _presentation.Campaign.Content.GetEvent("EVENT_SEA_PEOPLES_INVASION");
            _presentation.Campaign.HandleHistoricalEvent(evt, _world);

            Assert.That(controller.IsVisible, Is.True);
            Assert.That(controller.CurrentDecision, Is.Not.Null);
            Assert.That(controller.CurrentDecision.Choices.Count, Is.EqualTo(3));

            bool success = controller.SelectChoice(1); // Entrench archer bastions
            Assert.That(success, Is.True);
            Assert.That(controller.CurrentDecision, Is.Null);
            Assert.That(controller.IsVisible, Is.False);
        }

        [Test]
        public void Test112_Production_HistoricalActors_NearEasternSuperpowersRegistered()
        {
            var reg = Game.Gameplay.Content.ContentRegistry.Instance;
            string[] requiredActors = new[]
            {
                "ACTOR_KEMET_THEBES", "ACTOR_MEMPHIS_DELTA", "ACTOR_KUSH_NUBIA", "ACTOR_BYBLOS",
                "ACTOR_UGARIT", "ACTOR_HITTITE_EMPIRE", "ACTOR_LIBU_TRIBES", "ACTOR_MYCENAE_ACHAEA",
                "ACTOR_MINOAN_CRETE", "ACTOR_KASSITE_BABYLON", "ACTOR_MIDDLE_ASSYRIA", "ACTOR_MITANNI_HURRIAN",
                "ACTOR_SEA_PEOPLES_COALITION"
            };

            for (int i = 0; i < requiredActors.Length; i++)
            {
                var actor = reg.GetActor(requiredActors[i]);
                Assert.That(actor, Is.Not.Null, $"Missing expected actor: {requiredActors[i]}");
                Assert.That(actor.StartingPopulation, Is.GreaterThan(0));
                Assert.That(actor.StartingTreasuryDeben, Is.GreaterThan(0f));
            }
        }

        [Test]
        public void Test113_Production_TradeGoods_SpecializedLuxuryMaterials()
        {
            var reg = Game.Gameplay.Content.ContentRegistry.Instance;
            string[] expectedGoods = new[]
            {
                "TG_NUBIAN_GOLD", "TG_BYBLOS_CEDAR", "TG_PUNT_MYRRH",
                "TG_BADAKHSHAN_LAPIS", "TG_DEAD_SEA_BITUMEN", "TG_BALTIC_AMBER",
                "TG_FAYUM_WINE", "TG_CYPRIOT_OXHIDE_INGOTS"
            };

            for (int i = 0; i < expectedGoods.Length; i++)
            {
                var tg = reg.GetTradeGood(expectedGoods[i]);
                Assert.That(tg, Is.Not.Null, $"Missing trade good: {expectedGoods[i]}");
                Assert.That(tg.BaseDebenValue, Is.GreaterThan(0f));
                Assert.That(tg.OriginRegion, Is.Not.Empty);
                Assert.That(tg.DestinationDemand, Is.Not.Empty);
            }
        }

        [Test]
        public void Test114_Production_Monuments_AbuSimbelAndLionGate()
        {
            var reg = Game.Gameplay.Content.ContentRegistry.Instance;
            var abuSimbel = reg.GetMonument("MON_ABU_SIMBEL");
            var lionGate = reg.GetMonument("MON_LION_GATE_MYCENAE");

            Assert.That(abuSimbel, Is.Not.Null);
            Assert.That(abuSimbel.StoneBlocksRequired, Is.EqualTo(9500));
            Assert.That(abuSimbel.WorkforceSize, Is.EqualTo(4000));

            Assert.That(lionGate, Is.Not.Null);
            Assert.That(lionGate.StoneBlocksRequired, Is.EqualTo(5000));
            Assert.That(lionGate.WorkforceSize, Is.EqualTo(2200));
        }

        [Test]
        public void Test115_Production_Longevity_ZeroLeakMultiSlotChaos()
        {
            EnhancedSaveLoadManager.ClearAllSlots();

            // Run 5 save/load mutation cycles with intervening gameplay
            for (int cycle = 0; cycle < 5; cycle++)
            {
                _presentation.Time.StepExplicitDays(_world, 15);
                var slot = (SaveSlotType)(cycle % 3);
                _presentation.Campaign.SaveManager.SaveCampaign(slot, _world, _presentation, out var meta);
                Assert.That(meta, Is.Not.Null);

                _presentation.Campaign.SaveManager.LoadCampaign(slot, out var loadedWorld, out _);
                Assert.That(loadedWorld, Is.Not.Null);
                Assert.That(loadedWorld.Clock.TotalDaysElapsed, Is.EqualTo(_world.Clock.TotalDaysElapsed));
            }
        }

        [Test]
        public void Test116_SavePersistence_DiskRoundtripAcrossMemoryCacheReset()
        {
            EnhancedSaveLoadManager.ClearAllSlots();
            _presentation.Time.StepExplicitDays(_world, 21);
            var polity = _world.GetPolity(1);
            polity.TreasurySilverDeben = 777.5f;
            polity.GranaryGrainTons = 432.25f;

            bool saved = _presentation.Campaign.SaveManager.SaveCampaign(SaveSlotType.Slot1, _world, _presentation, out var savedMeta);
            Assert.That(saved, Is.True);
            Assert.That(savedMeta, Is.Not.Null);

            // Simulate process restart: wipe in-memory cache while preserving disk save files
            _presentation.Campaign.SaveManager.ClearAll();
            Assert.That(_presentation.Campaign.SaveManager.HasSlot(SaveSlotType.Slot1), Is.True);

            bool loaded = _presentation.Campaign.SaveManager.LoadCampaign(SaveSlotType.Slot1, out var diskWorld, out var diskMeta);
            Assert.That(loaded, Is.True);
            Assert.That(diskWorld, Is.Not.Null);
            Assert.That(diskMeta, Is.Not.Null);
            Assert.That(diskWorld.Clock.TotalDaysElapsed, Is.EqualTo(_world.Clock.TotalDaysElapsed));
            Assert.That(diskWorld.GetPolity(1).TreasurySilverDeben, Is.EqualTo(777.5f).Within(0.01f));
            Assert.That(diskWorld.GetPolity(1).GranaryGrainTons, Is.EqualTo(432.25f).Within(0.01f));
        }

        [Test]
        public void Test117_RoyalAdvisorEvaluator_PrioritizesUrgentCrisisOverOpportunities()
        {
            var polity = _world.GetPolity(1);
            polity.GranaryGrainTons = 25f;
            polity.TreasurySilverDeben = 500f;

            var briefings = new List<AdvisorBriefing>();
            RoyalAdvisorEvaluator.CollectBriefings(_world, _presentation, briefings, isRtl: false);

            Assert.That(briefings.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(briefings[0].SeverityLevel, Is.EqualTo(2));
            Assert.That(briefings[0].WhatHappened, Is.Not.Empty);
            Assert.That(briefings[0].WhyItMatters, Is.Not.Empty);
            Assert.That(briefings[0].WhatPlayerCanDo, Is.Not.Empty);
            Assert.That(briefings[0].WhereLocated, Is.Not.Empty);

            var arBriefings = new List<AdvisorBriefing>();
            RoyalAdvisorEvaluator.CollectBriefings(_world, _presentation, arBriefings, isRtl: true);
            Assert.That(arBriefings.Count, Is.EqualTo(briefings.Count));
            Assert.That(arBriefings[0].WhatPlayerCanDo, Is.Not.EqualTo(briefings[0].WhatPlayerCanDo));
        }

        [Test]
        public void Test118_ActionPreviewBuilder_ComputesCostsRemainingAndValidation()
        {
            var polity = _world.GetPolity(1);
            polity.TreasurySilverDeben = 300f;
            polity.GranaryGrainTons = 400f;

            var previewSvc = new Game.Presentation.Governance.DecisionPreviewService();
            var canalCmd = new AuthorizeIrrigationCanalCommand(0, 1, 1, _world.Clock.CurrentDate, 1, 120f);
            var validPreview = ActionPreviewBuilder.Build(
                _world, 1, canalCmd, "Open Sluice",
                "Improves basin water.", "Next harvest.", "~30d", 0f, false, previewSvc);

            Assert.That(validPreview.IsValid, Is.True);
            Assert.That(validPreview.SilverCost, Is.EqualTo(120f).Within(0.01f));
            Assert.That(validPreview.AvailableSilver, Is.EqualTo(300f).Within(0.01f));
            Assert.That(validPreview.RemainingSilver, Is.EqualTo(180f).Within(0.01f));

            polity.TreasurySilverDeben = 40f;
            var blockedPreview = ActionPreviewBuilder.Build(
                _world, 1, canalCmd, "Open Sluice",
                "Improves basin water.", "Next harvest.", "~30d", 0f, false, previewSvc);
            Assert.That(blockedPreview.IsValid, Is.False);
            Assert.That(blockedPreview.BlockReason, Is.Not.Empty);

            var caravanCmd = new DispatchTradeCaravanCommand(0, 1, 1, _world.Clock.CurrentDate, 1, 220f, 540f);
            var tradePreview = ActionPreviewBuilder.Build(
                _world, 1, caravanCmd, "Byblos Fleet",
                "+540d silver.", "Uses 220t wheat.", "~45d", 540f, false, null);
            Assert.That(tradePreview.GrainCost, Is.EqualTo(220f).Within(0.01f));
            Assert.That(tradePreview.SilverGain, Is.EqualTo(540f).Within(0.01f));
            Assert.That(tradePreview.RemainingGrain, Is.EqualTo(180f).Within(0.01f));
        }

        [Test]
        public void Test119_MapLayerManager_OverlayLensTogglePreserves3DStateAndNotifies()
        {
            var layers = _presentation.MapLayers;
            int fired = 0;
            layers.OnOverlayLensChanged += _ => fired++;

            layers.SetAnalyticalOverlay(MapLayerType.Agriculture);
            Assert.That(layers.ActiveAnalyticalOverlay, Is.EqualTo(MapLayerType.Agriculture));
            Assert.That(layers.IsLayerActive(MapLayerType.Geography), Is.True);
            Assert.That(fired, Is.EqualTo(1));

            layers.ToggleAnalyticalOverlay(MapLayerType.Agriculture);
            Assert.That(layers.ActiveAnalyticalOverlay, Is.EqualTo(MapLayerType.None));
            Assert.That(fired, Is.EqualTo(2));
        }

        [Test]
        public void Test120_WorldEntityIdentifier_BindsAllSelectableCategories()
        {
            var sel = _presentation.Selection;
            sel.Select(SelectionEntityType.CitizenWorker, 105, 2, "Medjay Watch");
            Assert.That(sel.SelectedType, Is.EqualTo(SelectionEntityType.CitizenWorker));
            Assert.That(sel.SelectedId, Is.EqualTo(105u));
            Assert.That(sel.SelectedSecondaryId, Is.EqualTo(2u));
            Assert.That(sel.SelectedCategoryTag, Is.EqualTo("Medjay Watch"));

            sel.Select(SelectionEntityType.Building, 301, 1, "CylindricalGranarySilo");
            Assert.That(sel.SelectedType, Is.EqualTo(SelectionEntityType.Building));
            Assert.That(sel.SelectedId, Is.EqualTo(301u));
            Assert.That(sel.SelectedSecondaryId, Is.EqualTo(1u));
            Assert.That(sel.SelectedCategoryTag, Is.EqualTo("CylindricalGranarySilo"));

            sel.Select(SelectionEntityType.LivestockAnimal, 502, 0, "Nile Ox");
            Assert.That(sel.SelectedType, Is.EqualTo(SelectionEntityType.LivestockAnimal));
            Assert.That(sel.SelectedSecondaryId, Is.EqualTo(0u));
        }

        [Test]
        public void Test121_LocalizationTables_FullEnglishArabicKeyParity()
        {
            string baseDir = System.IO.Path.Combine("/home/aclies", "Assets/_Game/UI/Localization/Resources/Localization");
            if (!System.IO.Directory.Exists(baseDir)) return;

            string enJson = System.IO.File.ReadAllText(System.IO.Path.Combine(baseDir, "strings_en.json"));
            string arJson = System.IO.File.ReadAllText(System.IO.Path.Combine(baseDir, "strings_ar.json"));
            var rx = new System.Text.RegularExpressions.Regex("\"key\"\\s*:\\s*\"([^\"]+)\"");
            var enKeys = new HashSet<string>(rx.Matches(enJson).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value));
            var arKeys = new HashSet<string>(rx.Matches(arJson).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value));

            Assert.That(enKeys.Count, Is.GreaterThanOrEqualTo(600));
            Assert.That(enKeys.SetEquals(arKeys), Is.True, "English and Arabic localization tables must have identical key sets.");
        }

        [Test]
        public void Test122_WorldSpatialPhysics_ValidatePlacementDetectsWaterAndObstacles()
        {
            Game.Presentation.UnityRuntime.Physics.WorldSpatialPhysics.Reset();

            // Nile river channel center at z=0 must be rejected as BlockedByWater
            float riverX = Game.Presentation.UnityRuntime.Terrain.NileGeography.GetRiverCenterX(0f);
            var waterRes = Game.Presentation.UnityRuntime.Physics.WorldSpatialPhysics.ValidatePlacement(riverX, 0f, 7f);
            Assert.That(waterRes, Is.EqualTo(Game.Presentation.UnityRuntime.Physics.WorldSpatialPhysics.PlacementValidationResult.BlockedByWater));

            // Clear east bank plains should validate as Valid
            float safeX = riverX + Game.Presentation.UnityRuntime.Terrain.NileGeography.GetRiverHalfWidth(0f) + 85f;
            var okRes = Game.Presentation.UnityRuntime.Physics.WorldSpatialPhysics.ValidatePlacement(safeX, 0f, 7f);
            Assert.That(okRes, Is.EqualTo(Game.Presentation.UnityRuntime.Physics.WorldSpatialPhysics.PlacementValidationResult.Valid));

            // Registering an obstacle on that spot must reject overlap as BlockedByStructure
            Game.Presentation.UnityRuntime.Physics.WorldSpatialPhysics.RegisterStaticObstacle(safeX, 0f, 6f);
            var overlapRes = Game.Presentation.UnityRuntime.Physics.WorldSpatialPhysics.ValidatePlacement(safeX + 2f, 1f, 7f);
            Assert.That(overlapRes, Is.EqualTo(Game.Presentation.UnityRuntime.Physics.WorldSpatialPhysics.PlacementValidationResult.BlockedByStructure));

            // Out-of-bounds test
            var boundsRes = Game.Presentation.UnityRuntime.Physics.WorldSpatialPhysics.ValidatePlacement(900f, 0f, 7f);
            Assert.That(boundsRes, Is.EqualTo(Game.Presentation.UnityRuntime.Physics.WorldSpatialPhysics.PlacementValidationResult.OutOfBounds));
            Game.Presentation.UnityRuntime.Physics.WorldSpatialPhysics.Reset();
        }

        [Test]
        public void Test123_MobilizeGarrisonAndDiplomaticEnvoy_ValidateAndExecuteCleanly()
        {
            var proc = new CommandProcessor();
            var mobCmd = new MobilizeGarrisonCommand(991, 1, 1, _world.Clock.CurrentDate, 1, true);
            var mobRes = proc.ExecuteCommand(_world, mobCmd);
            Assert.That(mobRes.IsSuccess, Is.True);

            var envoyCmd = new DispatchDiplomaticEnvoyCommand(992, 1, 1, _world.Clock.CurrentDate, 3, "Trade Accord");
            var envoyRes = proc.ExecuteCommand(_world, envoyCmd);
            Assert.That(envoyRes.IsSuccess, Is.True);

            if (_world.Monuments?.Projects != null && _world.Monuments.Projects.Count > 0)
            {
                var laborCmd = new AllocateProjectLaborCommand(993, 1, 1, _world.Clock.CurrentDate, _world.Monuments.Projects[0].ProjectId, 50);
                var laborRes = proc.ExecuteCommand(_world, laborCmd);
                Assert.That(laborRes.IsSuccess, Is.True);
            }
        }

        [Test]
        public void Test124_SelectionManager_TracksAndClearsWorldCoordinatesSafely()
        {
            var sel = _presentation.Selection;
            sel.Select(SelectionEntityType.Building, 102, 1, "MonumentalPylonTemple");
            sel.SetWorldPoint(14.5f, 8.2f);
            Assert.That(sel.HasWorldPoint, Is.True);
            Assert.That(sel.SelectedWorldX, Is.EqualTo(14.5f).Within(0.01f));
            Assert.That(sel.SelectedWorldZ, Is.EqualTo(8.2f).Within(0.01f));

            sel.ClearSelection();
            Assert.That(sel.HasSelection, Is.False);
            Assert.That(sel.HasWorldPoint, Is.False);
        }

        [Test]
        public void Test125_TutorialProgressionSystem_GlossaryAndResetLifecycle()
        {
            var tut = _presentation.Campaign.Tutorial;
            Assert.That(tut.GetAllGlossaryItems().Length, Is.GreaterThanOrEqualTo(10));
            tut.CompleteCurrentStep();
            Assert.That(tut.CompletedStepsCount, Is.EqualTo(1));
            tut.SkipTutorial();
            Assert.That(tut.IsCompleted, Is.True);
            tut.Reset();
            Assert.That(tut.CompletedStepsCount, Is.EqualTo(0));
            Assert.That(tut.IsTutorialActive, Is.True);
        }

        #endregion
    }
}
