using System;
using Game.Time;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Development Diagnostics Controller.
    /// Gathers live telemetry on simulation speed, tick latency, entity counts, memory, and FPS.
    /// Removable/disabled in release builds.
    /// </summary>
    public sealed class RuntimeDiagnosticsController : MonoBehaviour
    {
        private GameBootstrap _bootstrap;
        private float _frameTimeAccumulator;
        private int _frameCount;

        public float CurrentFps { get; private set; }
        public float AverageFrameTimeMs { get; private set; }
        public long TotalAllocatedMemoryMb => GC.GetTotalMemory(false) / (1024 * 1024);
        public int SimulationInstanceCount => _bootstrap?.ActiveWorld != null ? 1 : 0;

        public void Initialize(GameBootstrap bootstrap)
        {
            _bootstrap = bootstrap ?? throw new ArgumentNullException(nameof(bootstrap));
        }

        public void RecordFrame(float deltaRealSeconds)
        {
            _frameTimeAccumulator += deltaRealSeconds;
            _frameCount++;

            if (_frameTimeAccumulator >= 0.5f)
            {
                CurrentFps = _frameCount / _frameTimeAccumulator;
                AverageFrameTimeMs = (_frameTimeAccumulator / _frameCount) * 1000f;
                _frameTimeAccumulator = 0f;
                _frameCount = 0;
            }
        }

        public RuntimeDiagnosticsSnapshot GetSnapshot()
        {
            var world = _bootstrap?.ActiveWorld;
            var time = _bootstrap?.TimeController;

            return new RuntimeDiagnosticsSnapshot
            {
                SimulationInstanceCount = SimulationInstanceCount,
                CurrentDate = world?.Clock.CurrentDate ?? default,
                CurrentSpeed = time?.CurrentSpeed ?? SimulationSpeed.Paused,
                IsPaused = time?.IsPaused ?? true,
                ActiveCampaignName = world?.Campaign?.State?.ActiveScenario.ToString() ?? "None",
                PlayerPolityId = _bootstrap?.PresentationRoot?.PlayerKingdomId ?? 0,
                SelectedSettlementId = _bootstrap?.PresentationRoot?.Selection?.SelectedId ?? 0,
                LastTickDurationMs = time?.LastTickDurationMs ?? 0f,
                RenderFps = CurrentFps,
                FrameTimeMs = AverageFrameTimeMs,
                MemoryMb = TotalAllocatedMemoryMb,
                TotalTicks = time?.TotalTicksExecuted ?? 0
            };
        }
    }

    public struct RuntimeDiagnosticsSnapshot
    {
        public int SimulationInstanceCount;
        public HistoricalDate CurrentDate;
        public SimulationSpeed CurrentSpeed;
        public bool IsPaused;
        public string ActiveCampaignName;
        public uint PlayerPolityId;
        public uint SelectedSettlementId;
        public float LastTickDurationMs;
        public float RenderFps;
        public float FrameTimeMs;
        public long MemoryMb;
        public int TotalTicks;
    }
}
