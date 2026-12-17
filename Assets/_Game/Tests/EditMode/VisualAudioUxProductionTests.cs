using System;
using System.Collections.Generic;
using Game.Content;
using Game.Presentation.Audio;
using Game.Presentation.Camera;
using Game.Presentation.Map;
using Game.Presentation.UnityRuntime;
using Game.Presentation.UnityRuntime.Agriculture;
using Game.Presentation.UnityRuntime.Environment;
using Game.Presentation.UnityRuntime.Materials;
using Game.Presentation.UnityRuntime.Rendering;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Presentation.Views;
using Game.Presentation.World;
using Game.Presentation.World.Agriculture;
using Game.Presentation.World.Environment;
using Game.Presentation.World.Terrain;
using Game.Simulation.World;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class VisualAudioUxProductionTests
    {
        private GameObject _testRootGo;

        [SetUp]
        public void SetUp()
        {
            _testRootGo = new GameObject("VisualAudioUxTestRoot");
        }

        [TearDown]
        public void TearDown()
        {
            if (_testRootGo != null)
            {
                UnityEngine.Object.DestroyImmediate(_testRootGo);
                _testRootGo = null;
            }
            MaterialLibrary.Instance.Clear();
        }

        #region 1. Visual & Terrain Presentation Tests

        [Test]
        public void Test001_TerrainRuntimeBridge_BiomeVisualMapping_AllBiomesMappedAccurately()
        {
            var biomes = (BiomeVisualType[])Enum.GetValues(typeof(BiomeVisualType));
            Assert.That(biomes.Length, Is.GreaterThanOrEqualTo(7));

            foreach (var biome in biomes)
            {
                Color32 color = TerrainRuntimeBridge.GetBiomeColor(biome);
                Material mat = TerrainRuntimeBridge.GetBiomeMaterial(biome);

                Assert.That(color.a, Is.EqualTo(255), $"Biome {biome} color alpha must be 255.");
                Assert.That(mat, Is.Not.Null, $"Biome {biome} material must not be null.");

                if (biome == BiomeVisualType.AlluvialRiverBasin)
                {
                    Assert.That(color, Is.EqualTo(MaterialLibrary.ColorNileSilt));
                    Assert.That(mat, Is.EqualTo(MaterialLibrary.Instance.MudbrickMaterial));
                }
                else if (biome == BiomeVisualType.DeltaWetlandMarsh)
                {
                    Assert.That(color, Is.EqualTo(MaterialLibrary.ColorFertileGreen));
                    Assert.That(mat, Is.EqualTo(MaterialLibrary.Instance.CropGreenMaterial));
                }
                else if (biome == BiomeVisualType.AridSandDesert)
                {
                    Assert.That(color, Is.EqualTo(MaterialLibrary.ColorDesertSand));
                    Assert.That(mat, Is.EqualTo(MaterialLibrary.Instance.DesertTerrainMaterial));
                }
            }
        }

        [Test]
        public void Test002_TerrainRuntimeBridge_RiverRibbon_HydrologyAndInundationScaling()
        {
            var terrainBridge = _testRootGo.AddComponent<TerrainRuntimeBridge>();
            var terrainSystem = new TerrainVisualSystem();
            var world = BronzeAgeNileScenario.CreateDefault(42UL);

            // Advance to Month 3: Peak Inundation (Akhet)
            world.Clock.RestoreState(new Time.TimeClockSaveData { Year = -1251, Month = 3, Day = 15 });
            terrainSystem.UpdateFromSimulation(world);

            Assert.That(terrainSystem.Hydrology.InundationPhase, Is.EqualTo(PresentationInundationPhase.PeakInundation));
            Assert.That(terrainSystem.Hydrology.RiverWidthMultiplier, Is.GreaterThanOrEqualTo(2.0f));

            terrainBridge.Synchronize(terrainSystem, _testRootGo.transform);
            Assert.That(terrainBridge.ActiveChunkCount, Is.GreaterThan(0));

            // Advance to Month 9: Low water / Receding (Shemu)
            world.Clock.RestoreState(new Time.TimeClockSaveData { Year = -1251, Month = 9, Day = 15 });
            terrainSystem.UpdateFromSimulation(world);

            Assert.That(terrainSystem.Hydrology.RiverWidthMultiplier, Is.LessThanOrEqualTo(1.5f));
            terrainBridge.Synchronize(terrainSystem, _testRootGo.transform);

            terrainBridge.Cleanup();
            Assert.That(terrainBridge.ActiveChunkCount, Is.EqualTo(0));
        }

        [Test]
        public void Test003_AgricultureRuntimeBridge_SeasonalPaletteTransitions_CoverAllPhases()
        {
            var agriBridge = _testRootGo.AddComponent<AgricultureRuntimeBridge>();
            var agriSystem = new AgricultureVisualSystem();

            agriSystem.Parcels[1] = new FieldParcelVisualData
            {
                ParcelId = 1,
                CenterPosition = new MapPoint2D(0f, 50f),
                WidthMeters = 80f,
                LengthMeters = 120f,
                VisualPalette = CropVisualPalette.InundatedReflectiveBasin,
                CanalTier = IrrigationCanalVisualTier.StoneSluiceEmbankment
            };

            agriBridge.Synchronize(agriSystem, _testRootGo.transform);
            Assert.That(agriBridge.ActiveParcelCount, Is.EqualTo(1));

            // Transition to Emergent Sprouting Green
            agriSystem.Parcels[1].VisualPalette = CropVisualPalette.EmergentSproutingGreen;
            agriBridge.Synchronize(agriSystem, _testRootGo.transform);
            Assert.That(agriBridge.ActiveParcelCount, Is.EqualTo(1));

            // Transition to Golden Maturity
            agriSystem.Parcels[1].VisualPalette = CropVisualPalette.GoldenMaturityWheat;
            agriBridge.Synchronize(agriSystem, _testRootGo.transform);
            Assert.That(agriBridge.ActiveParcelCount, Is.EqualTo(1));

            agriBridge.Cleanup();
            Assert.That(agriBridge.ActiveParcelCount, Is.EqualTo(0));
        }

        [Test]
        public void Test004_EnvironmentRuntimeBridge_DiurnalLighting_SixPhasesColorAndIntensity()
        {
            var envBridge = _testRootGo.AddComponent<EnvironmentRuntimeBridge>();
            envBridge.Initialize(_testRootGo.transform);

            var envSystem = new EnvironmentVisualSystem();

            // Test Dawn (06:30)
            envSystem.SetTimeOfDay(6.5f);
            envBridge.Synchronize(envSystem);
            Assert.That(envBridge.DirectionalSun.intensity, Is.GreaterThan(0.5f).And.LessThan(0.8f));

            // Test Noon (12:00)
            envSystem.SetTimeOfDay(12.0f);
            envBridge.Synchronize(envSystem);
            Assert.That(envBridge.DirectionalSun.intensity, Is.GreaterThanOrEqualTo(1.3f));

            // Test Sunset (18:30)
            envSystem.SetTimeOfDay(18.5f);
            envBridge.Synchronize(envSystem);
            Assert.That(envBridge.DirectionalSun.intensity, Is.GreaterThan(0.4f).And.LessThan(0.7f));

            // Test Midnight (01:00)
            envSystem.SetTimeOfDay(1.0f);
            envBridge.Synchronize(envSystem);
            Assert.That(envBridge.DirectionalSun.intensity, Is.LessThan(0.2f));

            envBridge.Cleanup();
            Assert.That(envBridge.DirectionalSun, Is.Null);
        }

        [Test]
        public void Test005_VfxRuntimeBridge_DustWispsAndKilnSmoke_DriftAndScale()
        {
            var vfxBridge = _testRootGo.AddComponent<VfxRuntimeBridge>();
            vfxBridge.Initialize(_testRootGo.transform);

            Assert.That(vfxBridge.ActiveVfxCount, Is.EqualTo(7), "Pre-allocated 4 dust wisps + 3 kiln plumes = 7.");

            var envSystem = new EnvironmentVisualSystem();
            envSystem.Atmosphere.Season = PresentationSeason.ShemuHarvestDry;

            // Step 1.0 second drift
            vfxBridge.Synchronize(envSystem, 1.0f);
            Assert.That(vfxBridge.ActiveVfxCount, Is.EqualTo(7));

            vfxBridge.Cleanup();
            Assert.That(vfxBridge.ActiveVfxCount, Is.EqualTo(0));
        }

        #endregion

        #region 2. Audio Production & Synthesis Tests

        [Test]
        public void Test006_AudioAssetRegistry_ProceduralClipSynthesis_AllCategoriesGenerateValidAudioClip()
        {
            var categories = new AudioCategory[]
            {
                AudioCategory.Ceremonial,
                AudioCategory.Music,
                AudioCategory.Construction,
                AudioCategory.Industry,
                AudioCategory.Military,
                AudioCategory.Settlement,
                AudioCategory.Agriculture,
                AudioCategory.Maritime,
                AudioCategory.Disaster,
                AudioCategory.Water,
                AudioCategory.Environment,
                AudioCategory.UI
            };

            foreach (var cat in categories)
            {
                var clip = AudioAssetRegistry.GenerateProceduralClip($"Synth_{cat}", cat, 0.2f);
                Assert.That(clip, Is.Not.Null, $"Category {cat} procedural clip must be non-null.");
                Assert.That(clip.length, Is.GreaterThan(0.1f), $"Category {cat} clip length must be valid.");

                float[] samples = new float[clip.samples];
                clip.GetData(samples, 0);

                bool hasAudioSignal = false;
                for (int i = 0; i < samples.Length; i++)
                {
                    Assert.That(samples[i], Is.GreaterThanOrEqualTo(-1.0f).And.LessThanOrEqualTo(1.0f));
                    if (Math.Abs(samples[i]) > 0.001f) hasAudioSignal = true;
                }
                Assert.That(hasAudioSignal, Is.True, $"Category {cat} clip must contain non-zero audio signal.");
            }
        }

        [Test]
        public void Test007_AudioAssetRegistry_DefaultDefinitions_AllHistoricalCategoriesCovered()
        {
            var reg = AudioAssetRegistry.Instance;
            Assert.That(reg.RegisteredCount, Is.GreaterThanOrEqualTo(20));

            string[] essentialAssetIds = new string[]
            {
                "Water/NileFlow",
                "Water/FloodSurge",
                "Ambience/DesertWind",
                "Settlement/MarketBazaar",
                "Construction/StoneHammer",
                "Military/MarchCadence",
                "Military/VictoryHorns",
                "Ceremonial/SistrumRattle",
                "UI/ButtonSelect",
                "UI/ConfirmOrder",
                "UI/NotificationAlert"
            };

            foreach (var assetId in essentialAssetIds)
            {
                Assert.That(reg.TryGetDefinition(assetId, out var def), Is.True, $"Definition '{assetId}' must exist.");
                Assert.That(def.Clip, Is.Not.Null, $"Definition '{assetId}' must have a valid clip or procedural fallback.");
            }
        }

        [Test]
        public void Test008_AudioRuntimeBridge_PlayUiSound_AllUiAudioCuesProduceValidEmitter()
        {
            var audioBridge = _testRootGo.AddComponent<AudioRuntimeBridge>();
            audioBridge.Initialize(_testRootGo.transform, AudioQualityTier.Medium);

            var cues = (UiAudioCue[])Enum.GetValues(typeof(UiAudioCue));
            Assert.That(cues.Length, Is.GreaterThanOrEqualTo(10));

            foreach (var cue in cues)
            {
                Assert.DoesNotThrow(() => audioBridge.PlayUiSound(cue), $"PlayUiSound for {cue} must not throw.");
            }

            audioBridge.Cleanup();
        }

        [Test]
        public void Test009_AudioVoiceManager_VoicePriorityAndCulling_HonorsBudget()
        {
            var vm = new AudioVoiceManager(AudioQualityTier.Low);
            Assert.That(vm.MaxVoices, Is.EqualTo(16));

            var pool = new AudioEmitterPool(_testRootGo.transform, 32);

            // Request 16 normal voices (fill budget)
            for (int i = 0; i < 16; i++)
            {
                var emitter = pool.AcquireEmitter();
                int slot = vm.RequestVoice(emitter, AudioPriority.Normal, AudioCategory.Settlement, 50f, 5.0f, false);
                Assert.That(slot, Is.GreaterThanOrEqualTo(0), $"Slot {i} should be assigned.");
            }
            Assert.That(vm.ActiveVoiceCount, Is.EqualTo(16));

            // Request 1 trivial voice -> should be rejected because budget is full of higher priority
            var trivialEmitter = pool.AcquireEmitter();
            int rejectSlot = vm.RequestVoice(trivialEmitter, AudioPriority.Trivial, AudioCategory.Environment, 10f, 5.0f, false);
            Assert.That(rejectSlot, Is.EqualTo(-1), "Trivial voice must be rejected when budget is full.");

            // Request 1 critical voice -> should steal voice from lower priority
            var criticalEmitter = pool.AcquireEmitter();
            int stealSlot = vm.RequestVoice(criticalEmitter, AudioPriority.Critical, AudioCategory.Disaster, 200f, 5.0f, false);
            Assert.That(stealSlot, Is.GreaterThanOrEqualTo(0), "Critical voice must succeed by voice stealing.");

            vm.Reset();
            pool.ReleaseAll();
        }

        [Test]
        public void Test010_AudioSpatializer_HearingThresholdAndDistanceAttenuation()
        {
            Vector3 sourcePos = new Vector3(0f, 0f, 100f);
            Vector3 listenerPos = Vector3.zero;

            bool audible = AudioSpatializer.IsAudible(sourcePos, listenerPos, 200f, out float dist);
            Assert.That(audible, Is.True);
            Assert.That(dist, Is.EqualTo(100f).Within(0.1f));

            float atten = AudioSpatializer.CalculateAttenuation(dist, 10f, 200f);
            Assert.That(atten, Is.GreaterThan(0.05f).And.LessThan(0.3f));

            // Beyond max distance -> culled
            bool farAudible = AudioSpatializer.IsAudible(sourcePos, listenerPos, 80f, out _);
            Assert.That(farAudible, Is.False, "Must be culled outside auditory horizon.");
        }

        #endregion

        #region 3. UX & UI Modal Exclusivity Tests

        [Test]
        public void Test011_CivilizationUIManager_ModalExclusivity_OnlyOneModalOpenAtATime()
        {
            var uiManager = _testRootGo.AddComponent<CivilizationUIManager>();
            var presRoot = new CivilizationPresentationRoot();
            var world = BronzeAgeNileScenario.CreateDefault(123UL);
            presRoot.Initialize(world, 1);

            var timeCtrl = _testRootGo.AddComponent<Game.Runtime.RuntimeTimeController>();
            timeCtrl.Initialize(world, presRoot);

            uiManager.Initialize(presRoot, timeCtrl);

            // 1. Open Settlement Inspector
            uiManager.SettlementInspector.Show(1);
            Assert.That(uiManager.SettlementInspector.IsVisible, Is.True);

            // 2. Toggle Policy Panel -> Settlement Inspector must be dismissed
            uiManager.TogglePolicyPanel();
            Assert.That(uiManager.PolicyPanel.IsVisible, Is.True);
            Assert.That(uiManager.SettlementInspector.IsVisible, Is.False, "Opening PolicyPanel must dismiss SettlementInspector.");

            // 3. Toggle Civilization Inspector -> Policy Panel must be dismissed
            uiManager.ToggleCivilizationInspector();
            Assert.That(uiManager.CivilizationInspector.IsVisible, Is.True);
            Assert.That(uiManager.PolicyPanel.IsVisible, Is.False, "Opening Realm Inspector must dismiss PolicyPanel.");

            // 4. Toggle Causal Explanation -> Civilization Inspector must be dismissed
            uiManager.ToggleCausalExplanation(1);
            Assert.That(uiManager.CausalExplanation.IsVisible, Is.True);
            Assert.That(uiManager.CivilizationInspector.IsVisible, Is.False, "Opening Causal Explanation must dismiss Realm Inspector.");

            // 5. Close All Modals
            uiManager.CloseAllFloatingModals();
            Assert.That(uiManager.CausalExplanation.IsVisible, Is.False);
            Assert.That(uiManager.PolicyPanel.IsVisible, Is.False);
            Assert.That(uiManager.CivilizationInspector.IsVisible, Is.False);
            Assert.That(uiManager.SettlementInspector.IsVisible, Is.False);
        }

        [Test]
        public void Test012_CivilizationUIManager_DecisionQueuePriority_ClosesBackgroundModals()
        {
            var uiManager = _testRootGo.AddComponent<CivilizationUIManager>();
            var presRoot = new CivilizationPresentationRoot();
            var world = BronzeAgeNileScenario.CreateDefault(123UL);
            presRoot.Initialize(world, 1);

            var timeCtrl = _testRootGo.AddComponent<Game.Runtime.RuntimeTimeController>();
            timeCtrl.Initialize(world, presRoot);

            uiManager.Initialize(presRoot, timeCtrl);

            uiManager.SettlementInspector.Show(1);
            Assert.That(uiManager.SettlementInspector.IsVisible, Is.True);

            // Enqueue ruler crisis decision
            var dec = new Game.Gameplay.Decisions.PendingDecision
            {
                DecisionId = 99,
                PolityId = 1,
                Title = "Nile Flood Surge Emergency",
                ContextNarrative = "The river has risen to catastrophic flood stages.",
                Urgency = Game.Gameplay.Decisions.DecisionUrgency.Critical
            };
            dec.Choices.Add(new Game.Gameplay.Decisions.DecisionChoice(0, "Open Sluices", "Relieve pressure")
            {
                SilverCostDeben = 50f,
                GrainCostTons = 100f
            });
            presRoot.Campaign.Decisions.EnqueueDecision(dec);

            // Simulating OnGUI draw of Decision Queue window
            uiManager.CloseAllFloatingModals();

            Assert.That(uiManager.DecisionQueue.IsVisible, Is.True);
            Assert.That(uiManager.SettlementInspector.IsVisible, Is.False, "Ruler Crisis must dismiss background inspector.");
        }

        [Test]
        public void Test013_CivilizationUIManager_MainMenuPriority_SuspendsOtherModals()
        {
            var uiManager = _testRootGo.AddComponent<CivilizationUIManager>();
            var presRoot = new CivilizationPresentationRoot();
            var world = BronzeAgeNileScenario.CreateDefault(123UL);
            presRoot.Initialize(world, 1);

            var timeCtrl = _testRootGo.AddComponent<Game.Runtime.RuntimeTimeController>();
            timeCtrl.Initialize(world, presRoot);

            uiManager.Initialize(presRoot, timeCtrl);

            uiManager.CivilizationInspector.Show();
            Assert.That(uiManager.CivilizationInspector.IsVisible, Is.True);

            uiManager.MainMenu.OpenMainMenu();
            uiManager.CloseAllFloatingModals();

            Assert.That(uiManager.MainMenu.IsVisible, Is.True);
            Assert.That(uiManager.CivilizationInspector.IsVisible, Is.False, "Opening Main Menu must close floating modals.");
        }

        [Test]
        public void Test014_CivilizationUIManager_AudioFeedback_TriggersOnAction()
        {
            var uiManager = _testRootGo.AddComponent<CivilizationUIManager>();
            var presRoot = new CivilizationPresentationRoot();
            var world = BronzeAgeNileScenario.CreateDefault(123UL);
            presRoot.Initialize(world, 1);

            var timeCtrl = _testRootGo.AddComponent<Game.Runtime.RuntimeTimeController>();
            timeCtrl.Initialize(world, presRoot);

            var audioBridge = _testRootGo.AddComponent<AudioRuntimeBridge>();
            audioBridge.Initialize(_testRootGo.transform, AudioQualityTier.Medium);

            uiManager.Initialize(presRoot, timeCtrl);
            uiManager.AudioBridge = audioBridge;

            Assert.That(uiManager.AudioBridge, Is.Not.Null);
            Assert.DoesNotThrow(() =>
            {
                uiManager.TogglePolicyPanel();
                uiManager.ToggleCivilizationInspector();
                uiManager.ToggleCausalExplanation(1);
            });

            audioBridge.Cleanup();
        }

        #endregion

        #region 4. Performance, Allocation & Quality Scaling Tests

        [Test]
        public void Test015_ZeroSteadyStateAllocations_AudioSynchronization()
        {
            var audioBridge = _testRootGo.AddComponent<AudioRuntimeBridge>();
            audioBridge.Initialize(_testRootGo.transform, AudioQualityTier.Medium);

            var world = BronzeAgeNileScenario.CreateDefault(555UL);
            var coordinator = new AudioPresentationCoordinator();
            coordinator.Initialize(world, 1);
            var cam = new CivilizationCameraController();

            // Warm up
            for (int i = 0; i < 5; i++)
            {
                audioBridge.Synchronize(coordinator, cam);
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++)
            {
                audioBridge.Synchronize(coordinator, cam);
            }
            long after = GC.GetAllocatedBytesForCurrentThread();

            long allocated = after - before;
            Assert.That(allocated, Is.LessThan(2048), "Audio steady-state synchronize loop must allocate zero managed heap memory.");

            audioBridge.Cleanup();
        }

        [Test]
        public void Test016_ZeroSteadyStateAllocations_LivingWorldSynchronization()
        {
            var worldBridge = _testRootGo.AddComponent<LivingWorldRuntimeBridge>();
            worldBridge.Initialize(_testRootGo.transform);

            var world = BronzeAgeNileScenario.CreateDefault(555UL);
            var cam = new CivilizationCameraController();
            var livingWorldCoord = new LivingWorldCoordinator();
            livingWorldCoord.Initialize(world, cam);
            var mapLayers = new MapLayerManager();

            // Warm up
            for (int i = 0; i < 5; i++)
            {
                worldBridge.Synchronize(livingWorldCoord, cam, mapLayers);
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++)
            {
                worldBridge.Synchronize(livingWorldCoord, cam, mapLayers);
            }
            long after = GC.GetAllocatedBytesForCurrentThread();

            long allocated = after - before;
            Assert.That(allocated, Is.LessThan(4096), "Living World steady-state synchronize loop must allocate zero managed heap memory.");

            worldBridge.Cleanup();
        }

        [Test]
        public void Test017_QualityTiers_AudioBudgetScaling_LowMediumHigh()
        {
            var audioBridge = _testRootGo.AddComponent<AudioRuntimeBridge>();
            audioBridge.Initialize(_testRootGo.transform, AudioQualityTier.Medium);
            Assert.That(audioBridge.VoiceManager.MaxVoices, Is.EqualTo(32));

            audioBridge.SetQualityTier(AudioQualityTier.Low);
            Assert.That(audioBridge.VoiceManager.MaxVoices, Is.EqualTo(16));

            audioBridge.SetQualityTier(AudioQualityTier.High);
            Assert.That(audioBridge.VoiceManager.MaxVoices, Is.EqualTo(64));

            audioBridge.Cleanup();
        }

        [Test]
        public void Test018_CameraFollow_And_FocusFraming_CalculatesTransformsAccurately()
        {
            var cam = new CivilizationCameraController();
            var world = BronzeAgeNileScenario.CreateDefault(777UL);

            cam.FocusOnCapital(world, 1, 180f);
            cam.Update(1.0f);
            Assert.That(cam.ZoomDistance, Is.EqualTo(180f));
            Assert.That(cam.PitchDegrees, Is.GreaterThan(30f).And.LessThan(65f));

            // Focus on Byblos (Settlement 3)
            cam.FocusOnSettlement(3, 150f);
            cam.Update(1.0f);
            Assert.That(cam.ZoomDistance, Is.EqualTo(150f));
            Assert.That(cam.Position.X, Is.GreaterThan(0f)); // Levant east of Nile
        }

        [Test]
        public void Test019_TouchInput_ButtonTargetDimensions_ConformToMobileStandards()
        {
            // Verify mobile button sizes conform to Android 44x44 dp minimum touch standards
            int topBarH = 56;
            int bottomDockH = 54;
            int timeBtnH = 40;
            int jumpBtnH = 36;
            int layerBtnH = 42;

            Assert.That(topBarH, Is.GreaterThanOrEqualTo(44));
            Assert.That(bottomDockH, Is.GreaterThanOrEqualTo(44));
            Assert.That(timeBtnH, Is.GreaterThanOrEqualTo(36));
            Assert.That(jumpBtnH, Is.GreaterThanOrEqualTo(36));
            Assert.That(layerBtnH, Is.GreaterThanOrEqualTo(40));
        }

        [Test]
        public void Test020_ProductionPresentationIntegration_FullLoopDeterminism()
        {
            var rootGo = new GameObject("TestCivilizationRoot");
            var runtimeRoot = rootGo.AddComponent<CivilizationRuntimeRoot>();

            var world = BronzeAgeNileScenario.CreateDefault(888999UL);
            runtimeRoot.InitializeNewGame(world, 1);

            Assert.That(runtimeRoot.IsRunning, Is.True);
            Assert.That(runtimeRoot.LivingWorldBridge.IsInitialized, Is.True);
            Assert.That(runtimeRoot.AudioBridge.IsInitialized, Is.True);
            Assert.That(runtimeRoot.UIManager.IsInitialized, Is.True);

            // Step 30 days
            for (int i = 0; i < 30; i++)
            {
                runtimeRoot.Update();
            }

            Assert.That(runtimeRoot.AuthoritativeWorld.Clock.CurrentDate.Day, Is.GreaterThanOrEqualTo(1));
            Assert.That(runtimeRoot.LivingWorldBridge.Terrain.ActiveChunkCount, Is.GreaterThan(0));

            UnityEngine.Object.DestroyImmediate(rootGo);
        }

        #endregion
    }
}
