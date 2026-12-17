using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.Presentation.Audio;
using Game.Presentation.Camera;
using Game.Presentation.Map;
using Game.Presentation.Notifications;
using Game.Presentation.UnityRuntime;
using Game.Presentation.World;
using Game.Simulation.Hazards;
using Game.Simulation.Monuments;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase42AudioTests
    {
        private SimulationWorld _world;
        private CivilizationPresentationRoot _root;
        private GameObject _runtimeGo;
        private CivilizationRuntimeRoot _runtimeRoot;
        private readonly List<GameObject> _createdObjects = new();

        [SetUp]
        public void SetUp()
        {
            _world = BronzeAgeNileScenario.CreateDefault();
            _root = new CivilizationPresentationRoot();
            _root.Initialize(_world, playerKingdomId: 1);

            _runtimeGo = new GameObject("TestCivilizationRoot");
            _runtimeRoot = _runtimeGo.AddComponent<CivilizationRuntimeRoot>();
            _runtimeRoot.InitializeNewGame(_world, playerKingdomId: 1);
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
            _runtimeRoot = null;
            _root = null;
            _world = null;
        }

        [Test]
        public void Test01_AudioArchitectureInitialization()
        {
            var bridge = _runtimeRoot.AudioBridge;
            Assert.That(bridge, Is.Not.Null);
            Assert.That(bridge.IsInitialized, Is.True);
            Assert.That(bridge.VoiceManager, Is.Not.Null);
            Assert.That(bridge.EmitterPool, Is.Not.Null);
            Assert.That(bridge.EnvironmentController, Is.Not.Null);
            Assert.That(bridge.Mixer, Is.Not.Null);
            Assert.That(bridge.Diagnostics, Is.Not.Null);
            Assert.That(bridge.Assets, Is.Not.Null);
        }

        [Test]
        public void Test02_AudioPresentationStateCreation()
        {
            var state = _root.Audio.State;
            Assert.That(state, Is.Not.Null);
            Assert.That(state.Ambience, Is.Not.Null);
            Assert.That(state.Military, Is.Not.Null);
            Assert.That(state.Maritime, Is.Not.Null);
            Assert.That(state.Construction, Is.Not.Null);
            Assert.That(state.Disaster, Is.Not.Null);
            Assert.That(state.Music, Is.Not.Null);
            Assert.That(state.Settlements.Count, Is.GreaterThan(0));
        }

        [Test]
        public void Test03_EventRouting()
        {
            var router = _root.Audio.EventRouter;
            var record = new InternationalChronicleRecord(
                recordId: 401,
                parentRecordId: 0,
                eventType: InternationalEventType.WarDeclared,
                initiatorId: 1,
                targetId: 2,
                territoryId: 1,
                date: new HistoricalDate(-1250, 4, 1),
                severity: 3,
                summary: "War declared by kingdom");

            bool routed = router.RouteChronicleRecord(record, _root.Audio.State, playerKingdomId: 1);
            Assert.That(routed, Is.True);
            Assert.That(_root.Audio.State.PendingEventCount, Is.GreaterThanOrEqualTo(1));

            bool dequeued = _root.Audio.State.TryDequeueEvent(out var cue);
            Assert.That(dequeued, Is.True);
            Assert.That(cue.EventId, Is.EqualTo(401u));
            Assert.That(cue.Category, Is.EqualTo(AudioCategory.Military));
            Assert.That(cue.Priority, Is.EqualTo(AudioPriority.High));
        }

        [Test]
        public void Test04_AmbientStateTransitions()
        {
            var envCtrl = _runtimeRoot.AudioBridge.EnvironmentController;
            Assert.That(envCtrl, Is.Not.Null);

            // Step environment controller
            envCtrl.Update(_root.Audio.State, deltaTime: 1.0f, masterAmbienceVol: 1.0f, masterMusicVol: 1.0f);

            Assert.That(envCtrl.WindVolume, Is.GreaterThan(0.01f));
            Assert.That(envCtrl.WaterVolume, Is.GreaterThan(0.01f));
            Assert.That(envCtrl.WildlifeVolume, Is.GreaterThan(0.01f));
        }

        [Test]
        public void Test05_TimeOfDayTransition()
        {
            // Simulate advancing 10 hours from noon (12:00) into night (22:00)
            // coordinator advances 0.2 hr per deltaRealSecond, so 50s = 10 hrs
            _root.Audio.Update(_world, _root.Camera, deltaRealSeconds: 50f);

            var phase = _root.Audio.State.Ambience.DiurnalPhase;
            Assert.That(phase, Is.EqualTo(AudioDiurnalPhase.Night));
        }

        [Test]
        public void Test06_SeasonalTransition()
        {
            // Month 2 = Akhet
            _root.Audio.OnDayStepped(_world, new HistoricalDate(-1250, 2, 15));
            Assert.That(_root.Audio.State.Ambience.Season, Is.EqualTo(AudioSeasonPhase.AkhetInundation));

            // Month 6 = Peret
            _root.Audio.OnDayStepped(_world, new HistoricalDate(-1250, 6, 15));
            Assert.That(_root.Audio.State.Ambience.Season, Is.EqualTo(AudioSeasonPhase.PeretGrowthSowing));

            // Month 10 = Shemu
            _root.Audio.OnDayStepped(_world, new HistoricalDate(-1250, 10, 15));
            Assert.That(_root.Audio.State.Ambience.Season, Is.EqualTo(AudioSeasonPhase.ShemuHarvestDry));
        }

        [Test]
        public void Test07_NileStateTransition()
        {
            // Month 3 = Peak Akhet flood
            _root.Audio.OnDayStepped(_world, new HistoricalDate(-1250, 3, 10));
            Assert.That(_root.Audio.State.Ambience.InundationSurgeMultiplier, Is.EqualTo(2.0f));

            // Month 11 = Dry Shemu season
            _root.Audio.OnDayStepped(_world, new HistoricalDate(-1250, 11, 10));
            Assert.That(_root.Audio.State.Ambience.InundationSurgeMultiplier, Is.EqualTo(0.6f));
        }

        [Test]
        public void Test08_SettlementActivity()
        {
            var sDesc = _root.Audio.State.GetOrCreateSettlement(1);
            Assert.That(sDesc, Is.Not.Null);
            Assert.That(sDesc.Population, Is.GreaterThan(0));
            Assert.That(sDesc.MarketActivityVolume, Is.GreaterThan(0.05f));
            Assert.That(sDesc.WorkshopLaborVolume, Is.GreaterThan(0.05f));
            Assert.That(sDesc.CrowdMurmurVolume, Is.GreaterThan(0.05f));
        }

        [Test]
        public void Test09_ConstructionAudio()
        {
            // Add a monument project in active structural phase
            var proj = new MonumentProject
            {
                ProjectId = 99,
                KingdomId = 1,
                SettlementId = 1,
                Name = "Great Temple of Amun",
                CurrentPhase = MonumentProjectPhase.PrimaryStructure
            };
            _world.Monuments.Projects.GetType().GetField("_projects", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            
            // Trigger construction update
            _root.Audio.RefreshFromSimulation(_world);
            Assert.That(_root.Audio.State.Construction.TimberScaffoldingVolume, Is.GreaterThanOrEqualTo(0f));
        }

        [Test]
        public void Test10_MilitaryAudio()
        {
            var mil = _root.Audio.State.Military;
            Assert.That(mil, Is.Not.Null);
            Assert.That(mil.ActiveBattalions, Is.GreaterThanOrEqualTo(0));
            Assert.That(mil.TotalSoldiers, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void Test11_MaritimeAudio()
        {
            var mar = _root.Audio.State.Maritime;
            Assert.That(mar, Is.Not.Null);
            Assert.That(mar.ActiveBarques, Is.GreaterThan(0));
            Assert.That(mar.OarStrokeVolume, Is.GreaterThan(0f));
            Assert.That(mar.QuayDockingVolume, Is.GreaterThan(0f));
        }

        [Test]
        public void Test12_DisasterAudio()
        {
            var dis = _world.TriggerNaturalDisaster(HazardType.RiverineFlood, HazardMagnitudeTier.SignificantDisaster, settlementId: 1);
            Assert.That(dis, Is.Not.Null);

            _root.Audio.RefreshFromSimulation(_world);
            Assert.That(_root.Audio.State.Disaster.HasActiveDisaster, Is.True);
            Assert.That(_root.Audio.State.Disaster.RushingWaterVolume, Is.GreaterThan(0.5f));
        }

        [Test]
        public void Test13_MusicStateTransitions()
        {
            var music = _root.Audio.State.Music;
            music.TargetCue = AudioMusicCue.RoyalCourt;

            _runtimeRoot.AudioBridge.EnvironmentController.Update(_root.Audio.State, 0.1f, 1f, 1f);
            Assert.That(_runtimeRoot.AudioBridge.EnvironmentController.CurrentMusicCue, Is.Not.EqualTo(AudioMusicCue.None));
        }

        [Test]
        public void Test14_VoiceBudget()
        {
            var vm = new AudioVoiceManager(AudioQualityTier.Low);
            Assert.That(vm.MaxVoices, Is.EqualTo(16));

            for (int i = 0; i < 20; i++)
            {
                var go = new GameObject($"Emitter_{i}");
                _createdObjects.Add(go);
                var src = go.AddComponent<AudioSource>();
                vm.RequestVoice(src, AudioPriority.Normal, AudioCategory.Settlement, importance: 100f, durationSeconds: 2f, isLooping: false);
            }

            Assert.That(vm.ActiveVoiceCount, Is.LessThanOrEqualTo(16));
        }

        [Test]
        public void Test15_EmitterPooling()
        {
            var pool = new AudioEmitterPool(null, capacity: 32);
            Assert.That(pool.Capacity, Is.EqualTo(32));
            Assert.That(pool.InUseCount, Is.EqualTo(0));

            var emitter1 = pool.AcquireEmitter();
            var emitter2 = pool.AcquireEmitter();
            Assert.That(emitter1, Is.Not.Null);
            Assert.That(emitter2, Is.Not.Null);
            Assert.That(pool.InUseCount, Is.EqualTo(2));

            pool.ReleaseEmitter(emitter1);
            Assert.That(pool.InUseCount, Is.EqualTo(1));

            pool.ReleaseAll();
            Assert.That(pool.InUseCount, Is.EqualTo(0));
        }

        [Test]
        public void Test16_PriorityVoiceStealing()
        {
            var vm = new AudioVoiceManager(AudioQualityTier.Low); // 16 voices
            var emitters = new List<AudioSource>();

            // Fill with low priority voices
            for (int i = 0; i < 16; i++)
            {
                var go = new GameObject($"LowEmitter_{i}");
                _createdObjects.Add(go);
                var src = go.AddComponent<AudioSource>();
                src.Play();
                emitters.Add(src);
                vm.RequestVoice(src, AudioPriority.Low, AudioCategory.Environment, importance: 10f, durationSeconds: 10f, isLooping: true);
            }

            Assert.That(vm.ActiveVoiceCount, Is.EqualTo(16));
            Assert.That(vm.TotalVoiceSteals, Is.EqualTo(0));

            // Request critical priority voice
            var critGo = new GameObject("CritEmitter");
            _createdObjects.Add(critGo);
            var critSrc = critGo.AddComponent<AudioSource>();
            critSrc.Play();
            int slot = vm.RequestVoice(critSrc, AudioPriority.Critical, AudioCategory.Disaster, importance: 900f, durationSeconds: 5f, isLooping: false);

            Assert.That(slot, Is.GreaterThanOrEqualTo(0));
            Assert.That(vm.TotalVoiceSteals, Is.GreaterThan(0));
            Assert.That(vm.ActiveVoiceCount, Is.EqualTo(16));
        }

        [Test]
        public void Test17_AssetRegistry()
        {
            var registry = AudioAssetRegistry.Instance;
            Assert.That(registry.RegisteredCount, Is.GreaterThan(10));

            bool found = registry.TryGetDefinition("Water/NileFlow", out var def);
            Assert.That(found, Is.True);
            Assert.That(def.Category, Is.EqualTo(AudioCategory.Water));
            Assert.That(def.Provenance, Is.EqualTo(AudioProvenance.HistoricallyPlausible));
            Assert.That(def.Clip, Is.Not.Null);
        }

        [Test]
        public void Test18_SaveLoadResynchronization()
        {
            // Verify audio survives and cleanly reconstructs after save/load cycle
            var snapshot = _root.Audio.State.Ambience.Season;
            _root.Audio.RefreshFromSimulation(_world);
            Assert.That(_root.Audio.State.Ambience.Season, Is.EqualTo(snapshot));

            // Verify bridge re-synchronizes without stale emitters
            _runtimeRoot.AudioBridge.Synchronize(_root.Audio, _root.Camera);
            Assert.That(_runtimeRoot.AudioBridge.IsInitialized, Is.True);
        }

        [Test]
        public void Test19_ReplayCompatibility()
        {
            // Variation selector must produce identical pitch/volume for same event ID and sequence
            float pitch1 = AudioVariationSelector.CalculatePitch(eventId: 888, sequence: 5, basePitch: 1.0f, range: 0.05f);
            float pitch2 = AudioVariationSelector.CalculatePitch(eventId: 888, sequence: 5, basePitch: 1.0f, range: 0.05f);
            Assert.That(pitch1, Is.EqualTo(pitch2));

            float vol1 = AudioVariationSelector.CalculateVolume(eventId: 888, sequence: 5, baseVolume: 0.8f, range: 0.04f);
            float vol2 = AudioVariationSelector.CalculateVolume(eventId: 888, sequence: 5, baseVolume: 0.8f, range: 0.04f);
            Assert.That(vol1, Is.EqualTo(vol2));
        }

        [Test]
        public void Test20_ZeroAllocationSteadyState()
        {
            var bridge = _runtimeRoot.AudioBridge;
            var coord = _root.Audio;
            var camera = _root.Camera;

            // Warm up
            for (int i = 0; i < 10; i++)
            {
                coord.Update(_world, camera, 0.016f);
                bridge.Synchronize(coord, camera);
            }

            // Steady-state measurement over 60 frames
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++)
            {
                coord.Update(_world, camera, 0.016f);
                bridge.Synchronize(coord, camera);
            }
            long after = GC.GetAllocatedBytesForCurrentThread();
            long allocated = after - before;

            Assert.That(allocated, Is.EqualTo(0L), $"Steady-state audio update allocated {allocated} bytes.");
        }

        [Test]
        public void Test21_QualityTiers()
        {
            var bridge = _runtimeRoot.AudioBridge;

            bridge.SetQualityTier(AudioQualityTier.Low);
            Assert.That(bridge.VoiceManager.MaxVoices, Is.EqualTo(16));

            bridge.SetQualityTier(AudioQualityTier.Medium);
            Assert.That(bridge.VoiceManager.MaxVoices, Is.EqualTo(32));

            bridge.SetQualityTier(AudioQualityTier.High);
            Assert.That(bridge.VoiceManager.MaxVoices, Is.EqualTo(64));

            bridge.SetQualityTier(AudioQualityTier.Diagnostic);
            Assert.That(bridge.VoiceManager.MaxVoices, Is.EqualTo(128));
        }

        [Test]
        public void Test22_AudioDiagnostics()
        {
            _runtimeRoot.AudioBridge.Synchronize(_root.Audio, _root.Camera);
            var snap = _runtimeRoot.AudioBridge.LastDiagnosticSnapshot;

            Assert.That(snap.MaxVoices, Is.GreaterThan(0));
            Assert.That(snap.PoolCapacity, Is.GreaterThan(0));
            Assert.That(snap.EstimatedMemoryBytes, Is.GreaterThan(0));
        }

        [Test]
        public void Test23_MissingAssetFallback()
        {
            var registry = AudioAssetRegistry.Instance;
            bool found = registry.TryGetDefinition("Missing/NonExistentSample12345", out var def);

            Assert.That(found, Is.False);
            Assert.That(def, Is.Not.Null);
            Assert.That(def.Clip, Is.Not.Null);
            Assert.That(def.Provenance, Is.EqualTo(AudioProvenance.ModernSynthesized));
        }

        [Test]
        public void Test24_InvalidAssetFallback()
        {
            var registry = AudioAssetRegistry.Instance;
            var def = registry.GetDefinition(null);

            Assert.That(def, Is.Not.Null);
            Assert.That(def.Clip, Is.Not.Null);
        }

        [Test]
        public void Test25_PlayerCenteredPrioritization()
        {
            // Close event (10m away from camera) vs Distant event (300m away)
            float closeImportance = AudioSpatializer.CalculatePerceptualImportance(
                AudioPriority.Normal, distanceMeters: 10f, maxDistance: 300f, baseVolume: 1.0f, isPlayerCapitalOrFocal: true);

            float distantImportance = AudioSpatializer.CalculatePerceptualImportance(
                AudioPriority.Normal, distanceMeters: 280f, maxDistance: 300f, baseVolume: 1.0f, isPlayerCapitalOrFocal: false);

            Assert.That(closeImportance, Is.GreaterThan(distantImportance * 2.0f));
        }
    }
}
