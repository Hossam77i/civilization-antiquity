using System;
using UnityEngine;

namespace Game.Presentation.Audio
{
    /// <summary>
    /// Manages continuous layered environmental ambience and music playback.
    /// Controls diurnal phase blending, seasonal Nile hydrology audio response,
    /// and music track crossfading with zero per-frame allocations.
    /// </summary>
    public sealed class AudioEnvironmentController
    {
        private readonly AudioSource _windSource;
        private readonly AudioSource _waterSource;
        private readonly AudioSource _wildlifeSource;
        private readonly AudioSource _musicSourceA;
        private readonly AudioSource _musicSourceB;

        private bool _activeMusicIsA = true;
        private AudioMusicCue _currentMusicCue = AudioMusicCue.NormalCivilization;
        private AudioMusicCue _targetMusicCue = AudioMusicCue.NormalCivilization;
        private float _crossfadeProgress = 1.0f;
        private const float CrossfadeDurationSeconds = 3.0f;

        public AudioMusicCue CurrentMusicCue => _currentMusicCue;
        public float WindVolume => _windSource != null ? _windSource.volume : 0f;
        public float WaterVolume => _waterSource != null ? _waterSource.volume : 0f;
        public float WildlifeVolume => _wildlifeSource != null ? _wildlifeSource.volume : 0f;

        public AudioEnvironmentController(Transform root)
        {
            var envGo = new GameObject("ContinuousAmbienceAndMusic");
            if (root != null)
            {
                envGo.transform.SetParent(root, false);
            }

            _windSource = Create2DLoopSource(envGo, "WindLayer", "Ambience/DesertWind");
            _waterSource = Create2DLoopSource(envGo, "WaterLayer", "Water/NileFlow");
            _wildlifeSource = Create2DLoopSource(envGo, "WildlifeLayer", "Ambience/WetlandWildlife");

            _musicSourceA = Create2DMusicSource(envGo, "MusicLayerA");
            _musicSourceB = Create2DMusicSource(envGo, "MusicLayerB");

            // Start ambient loops
            _windSource?.Play();
            _waterSource?.Play();
            _wildlifeSource?.Play();
        }

        private static AudioSource Create2DLoopSource(GameObject parent, string name, string assetId)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0.0f; // 2D ambient beds

            var def = AudioAssetRegistry.Instance.GetDefinition(assetId);
            if (def != null && def.Clip != null)
            {
                src.clip = def.Clip;
                src.volume = def.DefaultVolume;
            }
            return src;
        }

        private static AudioSource Create2DMusicSource(GameObject parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0.0f;
            src.volume = 0f;
            return src;
        }

        public void Update(AudioPresentationState state, float deltaTime, float masterAmbienceVol, float masterMusicVol)
        {
            if (state == null) return;

            // 1. Update continuous ambience targets based on diurnal phase and season
            var amb = state.Ambience;
            CalculateAmbientTargets(amb, out float targetWind, out float targetWater, out float targetWildlife);

            // Smooth interpolation (approx 5 Hz filter)
            float blendSpeed = Math.Clamp(deltaTime * 3.0f, 0.01f, 1.0f);
            if (_windSource != null)
            {
                _windSource.volume = Mathf.Lerp(_windSource.volume, targetWind * masterAmbienceVol, blendSpeed);
            }
            if (_waterSource != null)
            {
                _waterSource.volume = Mathf.Lerp(_waterSource.volume, targetWater * masterAmbienceVol, blendSpeed);
            }
            if (_wildlifeSource != null)
            {
                _wildlifeSource.volume = Mathf.Lerp(_wildlifeSource.volume, targetWildlife * masterAmbienceVol, blendSpeed);
            }

            // 2. Update music cue and crossfading
            UpdateMusicCrossfade(state.Music, deltaTime, masterMusicVol);
        }

        private static void CalculateAmbientTargets(
            WorldAmbienceDescriptor amb,
            out float targetWind,
            out float targetWater,
            out float targetWildlife)
        {
            // Base values
            targetWind = amb.DesertWindVolume;
            targetWater = amb.RiverFlowVolume * amb.InundationSurgeMultiplier;
            targetWildlife = amb.WildlifeVolume;

            // Diurnal modulation
            switch (amb.DiurnalPhase)
            {
                case AudioDiurnalPhase.Dawn:
                    targetWildlife *= 1.4f; // Morning birds / river fowl
                    targetWind *= 0.8f;
                    break;
                case AudioDiurnalPhase.Midday:
                    targetWind *= 1.2f;     // Afternoon desert thermal gusts
                    targetWildlife *= 0.6f; // Subdued heat
                    break;
                case AudioDiurnalPhase.Dusk:
                    targetWildlife *= 1.1f;
                    targetWind *= 0.9f;
                    break;
                case AudioDiurnalPhase.Night:
                    targetWind *= 0.7f;     // Cool calm desert night
                    targetWildlife *= 0.8f; // Crickets / night frogs
                    break;
            }

            // Seasonal modulation
            switch (amb.Season)
            {
                case AudioSeasonPhase.AkhetInundation:
                    targetWater *= 1.5f;    // Roaring Nile flood
                    targetWildlife *= 1.3f; // Abundant marsh birds
                    break;
                case AudioSeasonPhase.ShemuHarvestDry:
                    targetWater *= 0.6f;    // Low receding river
                    targetWind *= 1.4f;     // Dry Khamsin wind gusts
                    break;
                case AudioSeasonPhase.PeretGrowthSowing:
                    // Standard balanced levels
                    break;
            }
        }

        private void UpdateMusicCrossfade(MusicPresentationDescriptor music, float deltaTime, float masterMusicVol)
        {
            if (music == null) return;

            if (_targetMusicCue != music.TargetCue)
            {
                _targetMusicCue = music.TargetCue;
                _crossfadeProgress = 0f;

                // Select next music track
                string assetId = GetMusicAssetId(_targetMusicCue);
                var def = AudioAssetRegistry.Instance.GetDefinition(assetId);

                var nextSource = _activeMusicIsA ? _musicSourceB : _musicSourceA;
                if (nextSource != null && def != null && def.Clip != null)
                {
                    nextSource.clip = def.Clip;
                    nextSource.volume = 0f;
                    nextSource.Play();
                }
            }

            if (_crossfadeProgress < 1.0f)
            {
                _crossfadeProgress = Math.Min(1.0f, _crossfadeProgress + (deltaTime / CrossfadeDurationSeconds));

                var currentSource = _activeMusicIsA ? _musicSourceA : _musicSourceB;
                var nextSource = _activeMusicIsA ? _musicSourceB : _musicSourceA;

                float targetVol = music.MasterMusicVolume * masterMusicVol;

                if (currentSource != null)
                {
                    currentSource.volume = Mathf.Lerp(targetVol, 0f, _crossfadeProgress);
                }
                if (nextSource != null)
                {
                    nextSource.volume = Mathf.Lerp(0f, targetVol, _crossfadeProgress);
                }

                if (_crossfadeProgress >= 1.0f)
                {
                    currentSource?.Stop();
                    _activeMusicIsA = !_activeMusicIsA;
                    _currentMusicCue = _targetMusicCue;
                }
            }
            else
            {
                var activeSource = _activeMusicIsA ? _musicSourceA : _musicSourceB;
                if (activeSource != null)
                {
                    activeSource.volume = music.MasterMusicVolume * masterMusicVol;
                }
            }
        }

        private static string GetMusicAssetId(AudioMusicCue cue) => cue switch
        {
            AudioMusicCue.RoyalCourt => "Music/ThemeRoyalCourt",
            AudioMusicCue.CrisisFamine => "Music/ThemeCrisisFamine",
            AudioMusicCue.DisasterFlood => "Music/ThemeCrisisFamine",
            _ => "Music/ThemeNormalCivilization"
        };
    }
}
