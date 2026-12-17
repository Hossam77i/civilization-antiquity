using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Presentation.Audio
{
    /// <summary>
    /// Metadata definition for a registered sound effect, ambient loop, or musical cue.
    /// </summary>
    public sealed class AudioClipDefinition
    {
        public string AssetId { get; init; } = string.Empty;
        public AudioCategory Category { get; init; } = AudioCategory.Environment;
        public AudioPriority Priority { get; init; } = AudioPriority.Normal;
        public AudioSpatialMode SpatialMode { get; init; } = AudioSpatialMode.Spatial3D;
        public float DefaultVolume { get; init; } = 1.0f;
        public float PitchVariationRange { get; init; } = 0.05f;
        public float MinDistance { get; init; } = 5f;
        public float MaxDistance { get; init; } = 250f;
        public bool Loop { get; init; } = false;
        public AudioProvenance Provenance { get; init; } = AudioProvenance.HistoricallyPlausible;
        public AudioClip Clip { get; set; }
    }

    /// <summary>
    /// Data-driven registry mapping semantic sound IDs to sound definitions.
    /// Provides procedural audio synthesis fallbacks for missing or unassigned audio assets.
    /// Strictly guarantees graceful operation and zero crash on missing files.
    /// </summary>
    public sealed class AudioAssetRegistry
    {
        private static AudioAssetRegistry _instance;
        public static AudioAssetRegistry Instance => _instance ??= new AudioAssetRegistry();

        private readonly Dictionary<string, AudioClipDefinition> _definitions = new(128, StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, AudioClip> _proceduralFallbackCache = new(64, StringComparer.OrdinalIgnoreCase);

        public int RegisteredCount => _definitions.Count;

        public AudioAssetRegistry()
        {
            RegisterDefaultDefinitions();
        }

        public void Register(AudioClipDefinition definition)
        {
            if (definition == null || string.IsNullOrEmpty(definition.AssetId)) return;
            _definitions[definition.AssetId] = definition;
        }

        public bool TryGetDefinition(string assetId, out AudioClipDefinition definition)
        {
            if (string.IsNullOrEmpty(assetId))
            {
                definition = GetFallbackDefinition("Fallback/Generic");
                return false;
            }

            if (_definitions.TryGetValue(assetId, out definition))
            {
                EnsureClipLoaded(definition);
                return true;
            }

            definition = GetFallbackDefinition(assetId);
            return false;
        }

        public AudioClipDefinition GetDefinition(string assetId)
        {
            TryGetDefinition(assetId, out var def);
            return def;
        }

        private void EnsureClipLoaded(AudioClipDefinition def)
        {
            if (def.Clip != null) return;

            if (!string.IsNullOrEmpty(def.AssetId))
            {
                try
                {
                    var resourceClip = Resources.Load<AudioClip>("Audio/" + def.AssetId);
                    if (resourceClip != null)
                    {
                        def.Clip = resourceClip;
                        return;
                    }
                }
                catch
                {
                    // Headless .NET test runner has no Unity Resources native backend; fall through safely.
                }
            }

            // Silent fallback only when real audio resource is unavailable (eliminates legacy harsh synthetic noise).
            if (!_proceduralFallbackCache.TryGetValue(def.AssetId, out var fallbackClip))
            {
                fallbackClip = CreateSilentFallbackClip(def.AssetId);
                _proceduralFallbackCache[def.AssetId] = fallbackClip;
            }
            def.Clip = fallbackClip;
        }

        private static AudioClip CreateSilentFallbackClip(string name)
        {
            const int frequency = 44100;
            const int totalSamples = 512;
            float[] silentSamples = new float[totalSamples];
            var clip = AudioClip.Create(string.IsNullOrEmpty(name) ? "SilentFallback" : name, totalSamples, 1, frequency, false);
            clip.SetData(silentSamples, 0);
            return clip;
        }

        private AudioClipDefinition GetFallbackDefinition(string missingAssetId)
        {
            if (!_definitions.TryGetValue("Fallback/Generic", out var fallbackDef))
            {
                fallbackDef = new AudioClipDefinition
                {
                    AssetId = "Fallback/Generic",
                    Category = AudioCategory.Environment,
                    Priority = AudioPriority.Low,
                    SpatialMode = AudioSpatialMode.Spatial3D,
                    DefaultVolume = 0.5f,
                    Provenance = AudioProvenance.ModernSynthesized
                };
                EnsureClipLoaded(fallbackDef);
                _definitions["Fallback/Generic"] = fallbackDef;
            }
            return fallbackDef;
        }

        /// <summary>
        /// Generates a period-informed synthetic PCM audio clip for headless tests or missing assets.
        /// </summary>
        public static AudioClip GenerateProceduralClip(string name, AudioCategory category, float durationSec = 0.5f)
        {
            int frequency = 44100;
            int totalSamples = (int)(frequency * durationSec);
            if (totalSamples < 512) totalSamples = 512;

            float[] samples = new float[totalSamples];

            // Deterministic synthetic waveform based on category
            switch (category)
            {
                case AudioCategory.Ceremonial:
                case AudioCategory.Music:
                    // Pentatonic bell / sistrum rattle (metallic harmonic decay)
                    for (int i = 0; i < totalSamples; i++)
                    {
                        float t = (float)i / frequency;
                        float envelope = (float)Math.Exp(-6.0 * t);
                        samples[i] = (float)(Math.Sin(2.0 * Math.PI * 440.0 * t) * 0.6 +
                                             Math.Sin(2.0 * Math.PI * 880.0 * t) * 0.3) * envelope;
                    }
                    break;

                case AudioCategory.Construction:
                case AudioCategory.Industry:
                    // Percussive stone impact (quick attack, low resonance)
                    for (int i = 0; i < totalSamples; i++)
                    {
                        float t = (float)i / frequency;
                        float envelope = (float)Math.Exp(-20.0 * t);
                        samples[i] = (float)(Math.Sin(2.0 * Math.PI * 180.0 * t) +
                                             ((((i * 1103515245 + 12345) & 0x7FFF) / 32768.0f) * 0.4f - 0.2f)) * envelope;
                    }
                    break;

                case AudioCategory.Military:
                    // War drum & march cadence (pitch sweep 140Hz -> 50Hz + bronze transient)
                    for (int i = 0; i < totalSamples; i++)
                    {
                        float t = (float)i / frequency;
                        float envelope = (float)Math.Exp(-12.0 * t);
                        float freq = 50.0f + 90.0f * (float)Math.Exp(-25.0 * t);
                        float drum = (float)Math.Sin(2.0 * Math.PI * freq * t);
                        float transient = ((((i * 1103515245 + 12345) & 0x7FFF) / 32768.0f) * 0.3f - 0.15f) * (float)Math.Exp(-40.0 * t);
                        samples[i] = (drum * 0.8f + transient) * envelope;
                    }
                    break;

                case AudioCategory.Settlement:
                    // Bazaar crowd & market murmur (formant hum + filtered chatter)
                    float sLast = 0f;
                    for (int i = 0; i < totalSamples; i++)
                    {
                        float t = (float)i / frequency;
                        float white = ((((i * 1103515245 + 12345) & 0x7FFF) / 32768.0f) * 2.0f - 1.0f);
                        sLast = sLast + 0.15f * (white - sLast);
                        float hum = (float)(Math.Sin(2.0 * Math.PI * 180.0 * t) * 0.2 + Math.Sin(2.0 * Math.PI * 360.0 * t) * 0.1);
                        samples[i] = (sLast * 0.35f + hum) * 0.6f;
                    }
                    break;

                case AudioCategory.Agriculture:
                    // Sickles & threshing floor winnowing (fluttering high-frequency rustle)
                    for (int i = 0; i < totalSamples; i++)
                    {
                        float t = (float)i / frequency;
                        float flutter = 0.5f + 0.5f * (float)Math.Sin(2.0 * Math.PI * 8.0 * t);
                        float white = ((((i * 1103515245 + 12345) & 0x7FFF) / 32768.0f) * 2.0f - 1.0f);
                        samples[i] = white * flutter * 0.35f * (float)Math.Exp(-2.0 * t);
                    }
                    break;

                case AudioCategory.Maritime:
                    // Nile oar stroke & hull water lap (wave swell + gentle splash)
                    for (int i = 0; i < totalSamples; i++)
                    {
                        float t = (float)i / frequency;
                        float envelope = (float)Math.Exp(-5.0 * t);
                        float swell = (float)Math.Sin(2.0 * Math.PI * 1.5 * t);
                        float splash = ((((i * 1103515245 + 12345) & 0x7FFF) / 32768.0f) * 0.4f - 0.2f);
                        samples[i] = (splash * 0.5f + swell * 0.2f) * envelope;
                    }
                    break;

                case AudioCategory.Disaster:
                    // Low rumbling tremor / collapse surge (45Hz + filtered rumble)
                    float dLast = 0f;
                    for (int i = 0; i < totalSamples; i++)
                    {
                        float t = (float)i / frequency;
                        float white = ((((i * 1103515245 + 12345) & 0x7FFF) / 32768.0f) * 2.0f - 1.0f);
                        dLast = dLast + 0.05f * (white - dLast);
                        float rumble = (float)Math.Sin(2.0 * Math.PI * 45.0 * t);
                        samples[i] = (dLast * 0.6f + rumble * 0.4f);
                    }
                    break;

                case AudioCategory.Water:
                case AudioCategory.Environment:
                case AudioCategory.Wildlife:
                    // Low-pass filtered noise (wind / water surge)
                    float last = 0f;
                    for (int i = 0; i < totalSamples; i++)
                    {
                        float white = ((((i * 1103515245 + 12345) & 0x7FFF) / 32768.0f) * 2.0f - 1.0f);
                        last = last + 0.1f * (white - last);
                        samples[i] = last * 0.4f;
                    }
                    break;

                case AudioCategory.UI:
                    // Crisp UI blip (587Hz chime with rapid decay)
                    for (int i = 0; i < totalSamples; i++)
                    {
                        float t = (float)i / frequency;
                        float envelope = (float)Math.Exp(-25.0 * t);
                        samples[i] = (float)Math.Sin(2.0 * Math.PI * 587.33 * t) * envelope * 0.6f;
                    }
                    break;

                default:
                    // Soft acoustic click
                    for (int i = 0; i < totalSamples; i++)
                    {
                        float t = (float)i / frequency;
                        float envelope = (float)Math.Exp(-30.0 * t);
                        samples[i] = (float)Math.Sin(2.0 * Math.PI * 520.0 * t) * envelope * 0.5f;
                    }
                    break;
            }

            // Strictly clamp all synthesized samples to valid audio dynamic range [-1.0f, 1.0f]
            for (int i = 0; i < totalSamples; i++)
            {
                if (samples[i] > 1.0f) samples[i] = 1.0f;
                else if (samples[i] < -1.0f) samples[i] = -1.0f;
            }

            var clip = AudioClip.Create(name, totalSamples, 1, frequency, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void RegisterDefaultDefinitions()
        {
            // Water & Nile
            Register(new AudioClipDefinition { AssetId = "Water/NileFlow", Category = AudioCategory.Water, Loop = true, DefaultVolume = 0.28f, Provenance = AudioProvenance.HistoricallyPlausible });
            Register(new AudioClipDefinition { AssetId = "Water/FloodSurge", Category = AudioCategory.Water, Loop = true, DefaultVolume = 0.36f, Provenance = AudioProvenance.HistoricallyPlausible });
            Register(new AudioClipDefinition { AssetId = "Water/IrrigationLock", Category = AudioCategory.Water, Loop = false, DefaultVolume = 0.38f, Provenance = AudioProvenance.HistoricallyPlausible });

            // Environment
            Register(new AudioClipDefinition { AssetId = "Ambience/DesertWind", Category = AudioCategory.Environment, Loop = true, DefaultVolume = 0.22f, Provenance = AudioProvenance.HistoricallyPlausible });
            Register(new AudioClipDefinition { AssetId = "Ambience/WetlandWildlife", Category = AudioCategory.Wildlife, Loop = true, DefaultVolume = 0.18f, Provenance = AudioProvenance.HistoricallyPlausible });
            Register(new AudioClipDefinition { AssetId = "Ambience/NightInsects", Category = AudioCategory.Wildlife, Loop = true, DefaultVolume = 0.16f, Provenance = AudioProvenance.HistoricallyPlausible });

            // Settlement & Life
            Register(new AudioClipDefinition { AssetId = "Settlement/CrowdMurmur", Category = AudioCategory.Settlement, Loop = true, DefaultVolume = 0.20f, Provenance = AudioProvenance.HistoricallyPlausible });
            Register(new AudioClipDefinition { AssetId = "Settlement/MarketBazaar", Category = AudioCategory.Settlement, Loop = true, DefaultVolume = 0.24f, Provenance = AudioProvenance.HistoricallyPlausible });
            Register(new AudioClipDefinition { AssetId = "Settlement/WorkshopCopperChisel", Category = AudioCategory.Industry, Loop = false, DefaultVolume = 0.38f, Provenance = AudioProvenance.VerifiedHistoricallyAttested });
            Register(new AudioClipDefinition { AssetId = "Settlement/GrainThreshing", Category = AudioCategory.Agriculture, Loop = false, DefaultVolume = 0.40f, Provenance = AudioProvenance.VerifiedHistoricallyAttested });

            // Construction
            Register(new AudioClipDefinition { AssetId = "Construction/StoneHammer", Category = AudioCategory.Construction, Loop = false, DefaultVolume = 0.48f, Provenance = AudioProvenance.VerifiedHistoricallyAttested });
            Register(new AudioClipDefinition { AssetId = "Construction/HaulingChant", Category = AudioCategory.Construction, Loop = true, DefaultVolume = 0.32f, Provenance = AudioProvenance.HistoricallyPlausible });
            Register(new AudioClipDefinition { AssetId = "Construction/MonumentComplete", Category = AudioCategory.Construction, Priority = AudioPriority.High, Loop = false, DefaultVolume = 0.65f, Provenance = AudioProvenance.HistoricallyPlausible });

            // Military
            Register(new AudioClipDefinition { AssetId = "Military/MarchCadence", Category = AudioCategory.Military, Loop = true, DefaultVolume = 0.36f, Provenance = AudioProvenance.HistoricallyPlausible });
            Register(new AudioClipDefinition { AssetId = "Military/ChariotRattle", Category = AudioCategory.Military, Loop = true, DefaultVolume = 0.38f, Provenance = AudioProvenance.VerifiedHistoricallyAttested });
            Register(new AudioClipDefinition { AssetId = "Military/BronzeBattleClatter", Category = AudioCategory.Military, Priority = AudioPriority.High, Loop = true, DefaultVolume = 0.50f, Provenance = AudioProvenance.HistoricallyPlausible });
            Register(new AudioClipDefinition { AssetId = "Military/VictoryHorns", Category = AudioCategory.Military, Priority = AudioPriority.High, Loop = false, DefaultVolume = 0.65f, Provenance = AudioProvenance.VerifiedHistoricallyAttested });

            // Maritime
            Register(new AudioClipDefinition { AssetId = "Maritime/OarStroke", Category = AudioCategory.Maritime, Loop = false, DefaultVolume = 0.40f, Provenance = AudioProvenance.VerifiedHistoricallyAttested });
            Register(new AudioClipDefinition { AssetId = "Maritime/QuayCargoUnload", Category = AudioCategory.Maritime, Loop = false, DefaultVolume = 0.42f, Provenance = AudioProvenance.HistoricallyPlausible });

            // Ceremonial & Music
            Register(new AudioClipDefinition { AssetId = "Ceremonial/SistrumRattle", Category = AudioCategory.Ceremonial, Loop = false, DefaultVolume = 0.45f, Provenance = AudioProvenance.VerifiedHistoricallyAttested });
            Register(new AudioClipDefinition { AssetId = "Ceremonial/ArchedHarpStrum", Category = AudioCategory.Ceremonial, Loop = false, DefaultVolume = 0.50f, Provenance = AudioProvenance.VerifiedHistoricallyAttested });
            Register(new AudioClipDefinition { AssetId = "Music/ThemeNormalCivilization", Category = AudioCategory.Music, SpatialMode = AudioSpatialMode.Global2D, Loop = true, DefaultVolume = 0.34f, Provenance = AudioProvenance.ReconstructedFromArchaeology });
            Register(new AudioClipDefinition { AssetId = "Music/ThemeCrisisFamine", Category = AudioCategory.Music, SpatialMode = AudioSpatialMode.Global2D, Loop = true, DefaultVolume = 0.34f, Provenance = AudioProvenance.ReconstructedFromArchaeology });
            Register(new AudioClipDefinition { AssetId = "Music/ThemeRoyalCourt", Category = AudioCategory.Music, SpatialMode = AudioSpatialMode.Global2D, Loop = true, DefaultVolume = 0.36f, Provenance = AudioProvenance.ReconstructedFromArchaeology });

            // UI
            Register(new AudioClipDefinition { AssetId = "UI/ButtonHover", Category = AudioCategory.UI, SpatialMode = AudioSpatialMode.Global2D, Loop = false, DefaultVolume = 0.18f, Provenance = AudioProvenance.AbstractedNeutral });
            Register(new AudioClipDefinition { AssetId = "UI/ButtonSelect", Category = AudioCategory.UI, SpatialMode = AudioSpatialMode.Global2D, Loop = false, DefaultVolume = 0.32f, Provenance = AudioProvenance.AbstractedNeutral });
            Register(new AudioClipDefinition { AssetId = "UI/ConfirmOrder", Category = AudioCategory.UI, SpatialMode = AudioSpatialMode.Global2D, Loop = false, DefaultVolume = 0.42f, Provenance = AudioProvenance.AbstractedNeutral });
            Register(new AudioClipDefinition { AssetId = "UI/ButtonCancel", Category = AudioCategory.UI, SpatialMode = AudioSpatialMode.Global2D, Loop = false, DefaultVolume = 0.30f, Provenance = AudioProvenance.AbstractedNeutral });
            Register(new AudioClipDefinition { AssetId = "UI/NotificationAlert", Category = AudioCategory.UI, SpatialMode = AudioSpatialMode.Global2D, Priority = AudioPriority.High, Loop = false, DefaultVolume = 0.45f, Provenance = AudioProvenance.AbstractedNeutral });
            Register(new AudioClipDefinition { AssetId = "UI/Warning", Category = AudioCategory.UI, SpatialMode = AudioSpatialMode.Global2D, Priority = AudioPriority.High, Loop = false, DefaultVolume = 0.48f, Provenance = AudioProvenance.AbstractedNeutral });
            Register(new AudioClipDefinition { AssetId = "UI/Error", Category = AudioCategory.UI, SpatialMode = AudioSpatialMode.Global2D, Priority = AudioPriority.High, Loop = false, DefaultVolume = 0.50f, Provenance = AudioProvenance.AbstractedNeutral });
        }
    }
}
