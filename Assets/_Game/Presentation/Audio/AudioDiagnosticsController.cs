using System;

namespace Game.Presentation.Audio
{
    /// <summary>
    /// Telemetry snapshot for the audio runtime diagnostic overlay.
    /// Value type to avoid heap allocations.
    /// </summary>
    public struct AudioDiagnosticSnapshot
    {
        public int ActiveVoices;
        public int MaxVoices;
        public int PoolCapacity;
        public int PoolInUse;
        public long TotalVoiceSteals;
        public long TotalDroppedVoices;
        public long TotalAllocatedVoices;
        public float EstimatedCpuMs;
        public long EstimatedMemoryBytes;
        public AudioMusicCue CurrentMusicCue;
        public AudioDiurnalPhase CurrentDiurnalPhase;
        public AudioSeasonPhase CurrentSeason;
    }

    /// <summary>
    /// Real-time diagnostic aggregator for the audio engine.
    /// Tracks memory budgets, CPU execution estimates, voice pool health,
    /// and ensures 0 managed heap allocations during monitoring.
    /// </summary>
    public sealed class AudioDiagnosticsController
    {
        public bool IsDiagnosticOverlayEnabled { get; set; } = false;

        public AudioDiagnosticSnapshot CaptureSnapshot(
            AudioVoiceManager voiceMgr,
            AudioEmitterPool pool,
            AudioEnvironmentController envCtrl,
            AudioPresentationState presentationState,
            float lastUpdateDurationMs)
        {
            var snap = new AudioDiagnosticSnapshot
            {
                ActiveVoices = voiceMgr?.ActiveVoiceCount ?? 0,
                MaxVoices = voiceMgr?.MaxVoices ?? 0,
                PoolCapacity = pool?.Capacity ?? 0,
                PoolInUse = pool?.InUseCount ?? 0,
                TotalVoiceSteals = voiceMgr?.TotalVoiceSteals ?? 0,
                TotalDroppedVoices = voiceMgr?.TotalDroppedVoices ?? 0,
                TotalAllocatedVoices = voiceMgr?.TotalAllocatedVoices ?? 0,
                EstimatedCpuMs = lastUpdateDurationMs,
                CurrentMusicCue = envCtrl?.CurrentMusicCue ?? AudioMusicCue.None,
                CurrentDiurnalPhase = presentationState?.Ambience?.DiurnalPhase ?? AudioDiurnalPhase.Midday,
                CurrentSeason = presentationState?.Ambience?.Season ?? AudioSeasonPhase.PeretGrowthSowing
            };

            // Estimate memory: ~44.1k * 4 bytes/sample * active sounds (approx 176KB per active clip)
            snap.EstimatedMemoryBytes = snap.ActiveVoices * 176_400L + (pool?.Capacity ?? 0) * 1024L;

            return snap;
        }
    }
}
