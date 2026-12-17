using System;
using System.Diagnostics;
using Game.Presentation.Camera;
using UnityEngine;

namespace Game.Presentation.Audio
{
    /// <summary>
    /// Master Unity runtime bridge orchestrating the audio layer.
    /// Bridges pure C# AudioPresentationState to Unity AudioSource emitters,
    /// voice allocation, spatialization, dynamic ambience, and mixer hierarchies.
    /// Strictly guarantees unidirectional data flow with zero managed heap allocations in steady-state.
    /// </summary>
    public sealed class AudioRuntimeBridge : MonoBehaviour
    {
        public AudioVoiceManager VoiceManager { get; private set; }
        public AudioEmitterPool EmitterPool { get; private set; }
        public AudioEnvironmentController EnvironmentController { get; private set; }
        public AudioMixerController Mixer { get; private set; }
        public AudioDiagnosticsController Diagnostics { get; private set; }
        public AudioAssetRegistry Assets => AudioAssetRegistry.Instance;

        public bool IsInitialized { get; private set; }

        private readonly Stopwatch _frameTimer = new();
        private float _lastUpdateDurationMs = 0f;

        public AudioDiagnosticSnapshot LastDiagnosticSnapshot { get; private set; }

        public void Initialize(Transform root = null, AudioQualityTier qualityTier = AudioQualityTier.Medium)
        {
            var bridgeRoot = root != null ? root : transform;

            Mixer = new AudioMixerController();
            VoiceManager = new AudioVoiceManager(qualityTier);
            EmitterPool = new AudioEmitterPool(bridgeRoot, VoiceManager.MaxVoices * 2);
            EnvironmentController = new AudioEnvironmentController(bridgeRoot);
            Diagnostics = new AudioDiagnosticsController();

            IsInitialized = true;
        }

        public void SetQualityTier(AudioQualityTier tier)
        {
            VoiceManager?.Reset();
            EmitterPool?.ReleaseAll();
            if (VoiceManager != null)
            {
                VoiceManager.QualityTier = tier;
            }
        }

        /// <summary>
        /// Synchronizes the audio engine with presentation descriptors and camera listener position.
        /// Strictly 0 managed heap allocations.
        /// </summary>
        public void Synchronize(AudioPresentationCoordinator coordinator, CivilizationCameraController camera)
        {
            if (!IsInitialized || coordinator == null) return;

            _frameTimer.Restart();

            float dt = UnityEngine.Time.deltaTime;
            var state = coordinator.State;
            Vector3 listenerPos = camera != null ? new Vector3(camera.Position.X, 0f, camera.Position.Y) : Vector3.zero;

            // 1. Update continuous ambience and music
            float masterAmbienceVol = Mixer.GetEffectiveVolume(AudioCategory.Environment);
            float masterMusicVol = Mixer.GetEffectiveVolume(AudioCategory.Music);
            EnvironmentController.Update(state, dt, masterAmbienceVol, masterMusicVol);

            // 2. Step voice manager active voice timers
            VoiceManager.Update(dt);

            // 3. Process discrete event cues from the presentation ring buffer
            while (state.TryDequeueEvent(out var cue))
            {
                ProcessEventCue(cue, listenerPos);
            }

            _frameTimer.Stop();
            _lastUpdateDurationMs = (float)_frameTimer.Elapsed.TotalMilliseconds;

            // Capture telemetry snapshot
            LastDiagnosticSnapshot = Diagnostics.CaptureSnapshot(
                VoiceManager, EmitterPool, EnvironmentController, state, _lastUpdateDurationMs);
        }

        private void ProcessEventCue(in AudioEventCue cue, Vector3 listenerPos)
        {
            if (!cue.IsValid) return;

            float distance = 0f;
            float attenuation = 1.0f;

            if (cue.SpatialMode == AudioSpatialMode.Spatial3D)
            {
                if (!AudioSpatializer.IsAudible(cue.Position, listenerPos, cue.MaxDistance, out distance))
                {
                    // Culled outside auditory horizon
                    return;
                }
                attenuation = AudioSpatializer.CalculateAttenuation(distance, cue.MinDistance, cue.MaxDistance);
            }

            float effectiveBusVol = Mixer.GetEffectiveVolume(cue.Category);
            float finalVolume = cue.Volume * effectiveBusVol * attenuation;

            if (finalVolume < AudioSpatializer.HearingThreshold)
            {
                return;
            }

            float importance = AudioSpatializer.CalculatePerceptualImportance(
                cue.Priority, distance, cue.MaxDistance, finalVolume, isPlayerCapitalOrFocal: cue.Priority <= AudioPriority.High);

            // Acquire reusable AudioSource from pool
            var emitter = EmitterPool.AcquireEmitter();
            if (emitter == null)
            {
                // Pool exhausted
                return;
            }

            // Resolve clip definition (with procedural fallback guarantee)
            var def = Assets.GetDefinition(cue.AssetId);
            var clip = def?.Clip ?? AudioAssetRegistry.GenerateProceduralClip(cue.AssetId, cue.Category);

            float duration = clip != null ? clip.length : 1.0f;

            int voiceSlot = VoiceManager.RequestVoice(
                emitter, cue.Priority, cue.Category, importance, duration, isLooping: false);

            if (voiceSlot < 0)
            {
                // Dropped by voice manager budget
                EmitterPool.ReleaseEmitter(emitter);
                return;
            }

            // Configure emitter
            emitter.clip = clip;
            emitter.volume = finalVolume;
            emitter.pitch = cue.Pitch;
            emitter.loop = false;
            emitter.spatialBlend = cue.SpatialMode == AudioSpatialMode.Spatial3D ? 1.0f : 0.0f;
            emitter.minDistance = cue.MinDistance;
            emitter.maxDistance = cue.MaxDistance;
            emitter.transform.position = cue.Position;

            emitter.Play();
        }

        /// <summary>
        /// One-shot UI audio feedback trigger.
        /// </summary>
        public void PlayUiSound(UiAudioCue cue)
        {
            if (!IsInitialized) return;

            string assetId = cue switch
            {
                UiAudioCue.Hover => "UI/ButtonHover",
                UiAudioCue.Select => "UI/ButtonSelect",
                UiAudioCue.Confirm => "UI/ConfirmOrder",
                UiAudioCue.Cancel => "UI/ButtonCancel",
                UiAudioCue.Warning => "UI/Warning",
                UiAudioCue.Error => "UI/Error",
                UiAudioCue.Notification => "UI/NotificationAlert",
                UiAudioCue.MajorDecision => "Ceremonial/SistrumRattle",
                UiAudioCue.SaveGame => "UI/ConfirmOrder",
                UiAudioCue.LoadGame => "UI/ConfirmOrder",
                UiAudioCue.MilestoneAchieved => "Military/VictoryHorns",
                _ => "UI/ButtonSelect"
            };

            var def = Assets.GetDefinition(assetId);
            float uiVol = Mixer.GetEffectiveVolume(AudioCategory.UI) * (def?.DefaultVolume ?? 0.5f);

            var emitter = EmitterPool.AcquireEmitter();
            if (emitter == null) return;

            var clip = def?.Clip ?? AudioAssetRegistry.GenerateProceduralClip(assetId, AudioCategory.UI);
            emitter.clip = clip;
            emitter.volume = uiVol;
            emitter.pitch = 1.0f;
            emitter.spatialBlend = 0.0f; // Global 2D UI
            emitter.loop = false;
            emitter.Play();
        }

        public void Cleanup()
        {
            VoiceManager?.Reset();
            EmitterPool?.ReleaseAll();
            IsInitialized = false;
        }

        public void OnDestroy()
        {
            Cleanup();
        }
    }
}
