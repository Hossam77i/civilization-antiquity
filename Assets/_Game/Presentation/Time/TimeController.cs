using System;
using Game.Simulation.World;
using Game.Time;

namespace Game.Presentation.Time
{
    /// <summary>
    /// Supported simulation time advancement rates.
    /// </summary>
    public enum TimeSpeed : byte
    {
        Paused = 0,
        Slow = 1,       // 1 day per 2.0 real seconds
        Normal = 2,     // 1 day per 1.0 real second
        Fast = 5,       // 5 days per 1.0 real second
        VeryFast = 10   // 10 days per 1.0 real second
    }

    /// <summary>
    /// Controls simulation time advancement, pause states, and real-time step accumulation.
    /// Operates without skipping intermediate simulation days during fast-forward (catch-up safety).
    /// </summary>
    public sealed class TimeController
    {
        private TimeSpeed _currentSpeed = TimeSpeed.Normal;
        private float _accumulatorSeconds = 0f;
        private bool _isPaused = false;
        private float _speedMultiplier = 1.0f;

        public TimeSpeed CurrentSpeed => _currentSpeed;
        public bool IsPaused => _isPaused || _currentSpeed == TimeSpeed.Paused;
        public float SpeedMultiplier => IsPaused ? 0f : _speedMultiplier;

        public event Action<HistoricalDate> OnDayStepped;
        public event Action<TimeSpeed> OnSpeedChanged;

        public void SetSpeed(TimeSpeed speed)
        {
            _currentSpeed = speed;
            if (speed == TimeSpeed.Paused)
            {
                _isPaused = true;
            }
            else
            {
                _isPaused = false;
                _speedMultiplier = speed switch
                {
                    TimeSpeed.Slow => 0.5f,
                    TimeSpeed.Normal => 1.0f,
                    TimeSpeed.Fast => 5.0f,
                    TimeSpeed.VeryFast => 10.0f,
                    _ => 1.0f
                };
            }
            OnSpeedChanged?.Invoke(_currentSpeed);
        }

        public void SetSpeed(float multiplier)
        {
            if (multiplier <= 0f)
            {
                Pause();
            }
            else
            {
                _speedMultiplier = multiplier;
                Resume();
            }
        }

        public void TogglePause()
        {
            _isPaused = !_isPaused;
            OnSpeedChanged?.Invoke(IsPaused ? TimeSpeed.Paused : _currentSpeed);
        }

        public void Pause()
        {
            _isPaused = true;
            OnSpeedChanged?.Invoke(TimeSpeed.Paused);
        }

        public void Resume()
        {
            _isPaused = false;
            if (_currentSpeed == TimeSpeed.Paused) _currentSpeed = TimeSpeed.Normal;
            OnSpeedChanged?.Invoke(_currentSpeed);
        }

        public float GetSecondsPerDay()
        {
            return _currentSpeed switch
            {
                TimeSpeed.Slow => 2.0f,
                TimeSpeed.Normal => 1.0f,
                TimeSpeed.Fast => 0.20f,
                TimeSpeed.VeryFast => 0.10f,
                _ => float.PositiveInfinity
            };
        }

        /// <summary>
        /// Real-time frame update: accumulates delta seconds and steps simulation deterministically day-by-day.
        /// </summary>
        public void Update(SimulationWorld world, float deltaRealSeconds)
        {
            if (world == null || IsPaused || deltaRealSeconds <= 0f) return;

            float secPerDay = GetSecondsPerDay();
            if (float.IsInfinity(secPerDay)) return;

            _accumulatorSeconds += deltaRealSeconds;

            // Step in increments of full days (catch-up safety: never jump past systems)
            int maxDaysPerFrame = 14; // Cap single-frame step to prevent frame spikes on mobile
            int daysStepped = 0;

            while (_accumulatorSeconds >= secPerDay && daysStepped < maxDaysPerFrame)
            {
                world.StepDays(1);
                _accumulatorSeconds -= secPerDay;
                daysStepped++;
                OnDayStepped?.Invoke(world.Clock.CurrentDate);
            }

            if (daysStepped >= maxDaysPerFrame)
            {
                _accumulatorSeconds = 0f; // Discard excess lag to prevent death spirals
            }
        }

        /// <summary>
        /// Explicit manual step (e.g. "Next Day" or "Next Turn" button).
        /// </summary>
        public void StepExplicitDays(SimulationWorld world, int days)
        {
            if (world == null || days <= 0) return;
            for (int d = 0; d < days; d++)
            {
                world.StepDays(1);
                OnDayStepped?.Invoke(world.Clock.CurrentDate);
            }
        }
    }
}
