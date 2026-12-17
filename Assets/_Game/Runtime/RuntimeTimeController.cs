using System;
using Game.Presentation.World;
using Game.Simulation.World;
using Game.Time;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Coordinates between the non-deterministic Unity frame loop and deterministic simulation stepping.
    /// Unity Frame -> RuntimeTimeController -> SimulationClock -> Scheduled Simulation Tick -> Read Models -> Presentation Refresh.
    /// Supports: Pause, 1x, 2x, 5x, 10x, Step Day, Step Month.
    /// </summary>
    public sealed class RuntimeTimeController : MonoBehaviour
    {
        public const float BaseSecondsPerDay = 1.0f; // 1 second real time = 1 in-game day at 1x
        public const int MaxTicksPerFrame = 10;

        private SimulationWorld _world;
        private CivilizationPresentationRoot _presentation;
        private double _accumulator;

        public SimulationSpeed CurrentSpeed { get; private set; } = SimulationSpeed.Paused;
        public bool IsPaused => CurrentSpeed == SimulationSpeed.Paused;
        public float LastTickDurationMs { get; private set; }
        public int TotalTicksExecuted { get; private set; }

        public event Action<HistoricalDate> OnTickExecuted;
        public event Action<SimulationSpeed> OnSpeedChanged;

        public void Initialize(SimulationWorld world, CivilizationPresentationRoot presentation)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            _accumulator = 0;
            CurrentSpeed = SimulationSpeed.Speed1X; // Default to 1x on boot
        }

        public void RebindWorld(SimulationWorld world, CivilizationPresentationRoot presentation)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            _accumulator = 0;
        }

        public void SetSpeed(SimulationSpeed speed)
        {
            if (CurrentSpeed == speed) return;
            CurrentSpeed = speed;
            OnSpeedChanged?.Invoke(CurrentSpeed);
        }

        public void Pause() => SetSpeed(SimulationSpeed.Paused);
        public void Resume() => SetSpeed(SimulationSpeed.Speed1X);
        public void SetSpeed1X() => SetSpeed(SimulationSpeed.Speed1X);
        public void SetSpeed2X() => SetSpeed(SimulationSpeed.Speed2X);
        public void SetSpeed5X() => SetSpeed(SimulationSpeed.Speed5X);
        public void SetSpeed10X() => SetSpeed(SimulationSpeed.Speed10X);

        public void TogglePause()
        {
            if (IsPaused)
                Resume();
            else
                Pause();
        }

        /// <summary>
        /// Explicit single-day manual step, even when paused.
        /// </summary>
        public void StepSingleDay()
        {
            if (_world == null) return;
            ExecuteSingleTick();
        }

        /// <summary>
        /// Explicit 30-day manual month step, even when paused.
        /// </summary>
        public void StepMonth()
        {
            if (_world == null) return;
            for (int i = 0; i < 30; i++)
            {
                ExecuteSingleTick();
            }
        }

        /// <summary>
        /// Advances real-time accumulator and executes discrete simulation ticks.
        /// </summary>
        public void UpdateFrame(float deltaTime)
        {
            if (_world == null || IsPaused || deltaTime <= 0f) return;

            float multiplier = CurrentSpeed.ToMultiplier();
            double stepThreshold = BaseSecondsPerDay / multiplier;
            if (stepThreshold <= 0.0001) return;

            _accumulator += deltaTime;

            int ticksThisFrame = 0;
            while (_accumulator >= stepThreshold && ticksThisFrame < MaxTicksPerFrame)
            {
                _accumulator -= stepThreshold;
                ExecuteSingleTick();
                ticksThisFrame++;
            }

            // Prevent spiral of death on long frame hangs
            if (_accumulator > stepThreshold * 2.0)
            {
                _accumulator = 0;
            }
        }

        private void ExecuteSingleTick()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();

            // 1. Authoritative Simulation Step
            _world.StepDay();

            sw.Stop();
            LastTickDurationMs = (float)sw.Elapsed.TotalMilliseconds;
            TotalTicksExecuted++;

            // 2. Refresh Presentation Read Models
            _presentation?.RefreshAllViews();

            OnTickExecuted?.Invoke(_world.Clock.CurrentDate);
        }
    }
}
