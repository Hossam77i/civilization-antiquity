using System;
using Game.Core;

namespace Game.Time
{
    /// <summary>
    /// Autonomous, deterministic simulation clock.
    /// Operates independently of Unity GameObject lifecycles and frame rates.
    /// Accumulates delta time and executes discrete daily ticks with zero lost time.
    /// </summary>
    public sealed class TimeClock : ITimeView
    {
        public const float DefaultBaseSecondsPerDay = 1.0f; // 1 real second = 1 in-game day at 1x
        public const int DefaultMaxTicksPerFrame = 10;       // Frame budget cap to prevent hitching

        private HistoricalDate _currentDate;
        private SimulationSpeed _currentSpeed;
        private double _timeAccumulator;
        private ulong _totalDaysElapsed;
        private float _baseSecondsPerDay;
        private int _maxTicksPerFrame;

        // Epsilon threshold to prevent floating-point under-stepping on fractional frame accumulation
        private const double AccumulatorEpsilon = 1e-6;

        // Callback hooks for simulation and presentation listeners
        public event Action<DayPassedEvent> OnDayPassed;
        public event Action<MonthPassedEvent> OnMonthPassed;
        public event Action<YearPassedEvent> OnYearPassed;
        public event Action<SpeedChangedEvent> OnSpeedChanged;

        public TimeClock(HistoricalDate initialDate, SimulationSpeed initialSpeed = SimulationSpeed.Paused, float baseSecondsPerDay = DefaultBaseSecondsPerDay, int maxTicksPerFrame = DefaultMaxTicksPerFrame)
        {
            _currentDate = initialDate;
            _currentSpeed = initialSpeed;
            _baseSecondsPerDay = baseSecondsPerDay > 0.001f ? baseSecondsPerDay : DefaultBaseSecondsPerDay;
            _maxTicksPerFrame = maxTicksPerFrame > 0 ? maxTicksPerFrame : DefaultMaxTicksPerFrame;
            _timeAccumulator = 0f;
            _totalDaysElapsed = 0;
        }

        #region ITimeView Implementation

        public HistoricalDate CurrentDate => _currentDate;
        public SimulationSpeed CurrentSpeed => _currentSpeed;
        public bool IsPaused => _currentSpeed.IsPaused();
        public ulong TotalDaysElapsed => _totalDaysElapsed;
        public float SecondsPerDay => _baseSecondsPerDay;
        public int MaxTicksPerFrame => _maxTicksPerFrame;

        public float DayProgress
        {
            get
            {
                if (IsPaused) return 0f;
                float multiplier = _currentSpeed.ToMultiplier();
                double stepThreshold = _baseSecondsPerDay / multiplier;
                if (stepThreshold <= 0.0001) return 0f;

                double progress = _timeAccumulator / stepThreshold;
                return (float)(progress < 0.0 ? 0.0 : (progress > 1.0 ? 1.0 : progress));
            }
        }

        #endregion

        #region Clock Stepping & Catch-Up Backlog

        /// <summary>
        /// Updates the simulation clock by accumulating elapsed real-world time.
        /// Executes discrete daily simulation ticks when the accumulation threshold is met.
        /// Invariant: Catch-up limits NEVER discard simulation time.
        /// Backlog remains in the accumulator and is processed over subsequent updates.
        /// </summary>
        /// <param name="deltaTime">Elapsed real time in seconds since last update.</param>
        /// <returns>Number of discrete daily simulation ticks processed during this call.</returns>
        public int Update(float deltaTime)
        {
            if (_currentSpeed.IsPaused())
                return 0;

            if (deltaTime > 0f)
            {
                _timeAccumulator += deltaTime;
            }

            float multiplier = _currentSpeed.ToMultiplier();
            double stepThreshold = _baseSecondsPerDay / multiplier;
            if (stepThreshold <= 0.0001)
                return 0;

            int ticksProcessed = 0;
            while (_timeAccumulator >= (stepThreshold - AccumulatorEpsilon) && ticksProcessed < _maxTicksPerFrame)
            {
                _timeAccumulator -= stepThreshold;
                if (_timeAccumulator < 0.0) _timeAccumulator = 0.0;
                AdvanceOneDay();
                ticksProcessed++;
            }

            return ticksProcessed;
        }

        /// <summary>
        /// Manually forces a discrete number of simulation days to advance.
        /// Useful for debug stepping, test fixtures, and discrete turn advancing.
        /// </summary>
        public void StepDays(int days)
        {
            if (days <= 0) return;
            for (int i = 0; i < days; i++)
            {
                AdvanceOneDay();
            }
        }

        private void AdvanceOneDay()
        {
            byte previousMonth = _currentDate.Month;
            int previousYear = _currentDate.Year;

            _currentDate = _currentDate.AddDays(1);
            _totalDaysElapsed++;

            // Dispatch Day event
            var dayEvent = new DayPassedEvent(_currentDate, _totalDaysElapsed);
            OnDayPassed?.Invoke(dayEvent);
            EventBus.Raise(dayEvent);

            // Month rollover check
            if (_currentDate.Month != previousMonth)
            {
                var monthEvent = new MonthPassedEvent(_currentDate, previousMonth);
                OnMonthPassed?.Invoke(monthEvent);
                EventBus.Raise(monthEvent);
            }

            // Year rollover check
            if (_currentDate.Year != previousYear)
            {
                var yearEvent = new YearPassedEvent(_currentDate, previousYear);
                OnYearPassed?.Invoke(yearEvent);
                EventBus.Raise(yearEvent);
            }
        }

        #endregion

        #region Speed & Controls

        public void SetSpeed(SimulationSpeed newSpeed)
        {
            if (_currentSpeed == newSpeed) return;

            SimulationSpeed previous = _currentSpeed;
            _currentSpeed = newSpeed;

            var speedEvent = new SpeedChangedEvent(previous, newSpeed);
            OnSpeedChanged?.Invoke(speedEvent);
            EventBus.Raise(speedEvent);
        }

        public void Pause() => SetSpeed(SimulationSpeed.Paused);
        public void Resume(SimulationSpeed resumeSpeed = SimulationSpeed.Speed1X)
        {
            if (resumeSpeed.IsPaused()) resumeSpeed = SimulationSpeed.Speed1X;
            SetSpeed(resumeSpeed);
        }

        public void TogglePause()
        {
            if (IsPaused)
                Resume(SimulationSpeed.Speed1X);
            else
                Pause();
        }

        public void SetBaseSecondsPerDay(float seconds)
        {
            if (seconds > 0.001f)
                _baseSecondsPerDay = seconds;
        }

        public void SetMaxTicksPerFrame(int maxTicks)
        {
            if (maxTicks > 0)
                _maxTicksPerFrame = maxTicks;
        }

        #endregion

        #region Persistence / Serialization

        public TimeClockSaveData SaveState()
        {
            return new TimeClockSaveData
            {
                Version = 1,
                Year = _currentDate.Year,
                Month = _currentDate.Month,
                Day = _currentDate.Day,
                Speed = (byte)_currentSpeed,
                TimeAccumulator = _timeAccumulator,
                TotalDaysElapsed = _totalDaysElapsed
            };
        }

        public void RestoreState(TimeClockSaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            _currentDate = data.ToDate();
            _currentSpeed = data.ToSpeed();
            _timeAccumulator = data.TimeAccumulator;
            _totalDaysElapsed = data.TotalDaysElapsed;
        }

        #endregion
    }
}
