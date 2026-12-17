using System;
using NUnit.Framework;
using Game.Time;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class TimeTests
    {
        #region Date Conversions & Astronomical Year

        [Test]
        public void BceToAstronomicalYear_Conversion_CalculatesCorrectly()
        {
            // 1 BCE is astronomical year 0
            var date1Bce = HistoricalDate.FromBce(1, 1, 1);
            Assert.That(date1Bce.Year, Is.EqualTo(0));
            Assert.That(date1Bce.IsBce, Is.True);
            Assert.That(date1Bce.BceYear, Is.EqualTo(1));

            // 1250 BCE is astronomical year -1249
            var date1250Bce = HistoricalDate.FromBce(1250, 7, 15);
            Assert.That(date1250Bce.Year, Is.EqualTo(-1249));
            Assert.That(date1250Bce.IsBce, Is.True);
            Assert.That(date1250Bce.BceYear, Is.EqualTo(1250));
        }

        [Test]
        public void AstronomicalYearToBce_Conversion_MatchesHistoricalNotation()
        {
            // Astronomical year -1249 should convert back to 1250 BCE
            var date = new HistoricalDate(-1249, 1, 1);
            Assert.That(date.IsBce, Is.True);
            Assert.That(date.BceYear, Is.EqualTo(1250));
            Assert.That(date.CeYear, Is.EqualTo(0));

            // Astronomical year 0 is 1 BCE
            var zeroDate = new HistoricalDate(0, 1, 1);
            Assert.That(zeroDate.IsBce, Is.True);
            Assert.That(zeroDate.BceYear, Is.EqualTo(1));
        }

        [Test]
        public void CeDate_Formatting_OutputsExpectedString()
        {
            var dateCe = HistoricalDate.FromCe(1247, 5, 20);
            Assert.That(dateCe.Year, Is.EqualTo(1247));
            Assert.That(dateCe.IsBce, Is.False);
            Assert.That(dateCe.CeYear, Is.EqualTo(1247));
            Assert.That(dateCe.ToEraString(), Is.EqualTo("1247 CE"));
            Assert.That(dateCe.ToFormattedString(), Is.EqualTo("1247 CE, Month 5, Day 20"));
        }

        [Test]
        public void BceDate_Formatting_OutputsExpectedString()
        {
            var dateBce = HistoricalDate.FromBce(1250, 8, 12);
            Assert.That(dateBce.ToEraString(), Is.EqualTo("1250 BCE"));
            Assert.That(dateBce.ToFormattedString(), Is.EqualTo("1250 BCE, Month 8, Day 12"));
        }

        #endregion

        #region Rollover Mechanics

        [Test]
        public void DayRollover_EndOfMonth_AdvancesMonthAndResetsDayToOne()
        {
            // Month 1, Day 30 -> Next day is Month 2, Day 1
            var date = new HistoricalDate(100, 1, 30);
            var nextDay = date.AddDays(1);

            Assert.That(nextDay.Year, Is.EqualTo(100));
            Assert.That(nextDay.Month, Is.EqualTo(2));
            Assert.That(nextDay.Day, Is.EqualTo(1));
        }

        [Test]
        public void MonthRollover_EndOfYear_AdvancesYearAndResetsMonthToOne()
        {
            // Year 100, Month 12, Day 30 -> Next day is Year 101, Month 1, Day 1
            var date = new HistoricalDate(100, 12, 30);
            var nextDay = date.AddDays(1);

            Assert.That(nextDay.Year, Is.EqualTo(101));
            Assert.That(nextDay.Month, Is.EqualTo(1));
            Assert.That(nextDay.Day, Is.EqualTo(1));
        }

        [Test]
        public void YearRollover_AcrossBceCeBoundary_TransitionsWithoutZeroYearGlitch()
        {
            // Last day of 1 BCE (astro Year 0, Month 12, Day 30)
            var lastDay1Bce = new HistoricalDate(0, 12, 30);
            Assert.That(lastDay1Bce.IsBce, Is.True);
            Assert.That(lastDay1Bce.BceYear, Is.EqualTo(1));

            // Advancing 1 day should arrive at 1 CE (astro Year 1, Month 1, Day 1)
            var firstDay1Ce = lastDay1Bce.AddDays(1);
            Assert.That(firstDay1Ce.Year, Is.EqualTo(1));
            Assert.That(firstDay1Ce.IsBce, Is.False);
            Assert.That(firstDay1Ce.CeYear, Is.EqualTo(1));
            Assert.That(firstDay1Ce.Month, Is.EqualTo(1));
            Assert.That(firstDay1Ce.Day, Is.EqualTo(1));
        }

        #endregion

        #region Arithmetic & Comparisons

        [Test]
        public void DateComparison_Operators_BehaveMonotonically()
        {
            var dateA = HistoricalDate.FromBce(1250, 1, 1);
            var dateB = HistoricalDate.FromBce(1250, 1, 2);
            var dateC = HistoricalDate.FromBce(1249, 1, 1); // 1249 BCE is LATER than 1250 BCE
            var dateD = HistoricalDate.FromCe(1, 1, 1);

            Assert.That(dateA < dateB, Is.True);
            Assert.That(dateB < dateC, Is.True);
            Assert.That(dateC < dateD, Is.True);
            Assert.That(dateA == new HistoricalDate(-1249, 1, 1), Is.True);
            Assert.That(dateA != dateB, Is.True);
            Assert.That(dateB >= dateA, Is.True);
            Assert.That(dateA <= dateB, Is.True);
        }

        [Test]
        public void DateAddition_And_Subtraction_AreExactInverses()
        {
            var origin = HistoricalDate.FromBce(1250, 6, 15);
            var future = origin + 450; // 450 days = 1 year (360) + 3 months (90)
            var returned = future - 450;

            Assert.That(returned, Is.EqualTo(origin));
            Assert.That(future - origin, Is.EqualTo(450));
        }

        #endregion

        #region Serialization & Save/Load

        [Test]
        public void Serialization_RoundTrip_PreservesExactTimeAndAccumulator()
        {
            var clock = new TimeClock(HistoricalDate.FromBce(1250, 3, 10), SimulationSpeed.Speed2X);
            // Simulate fractional progress
            clock.Update(0.18f);

            var saveData = clock.SaveState();

            var restoredClock = new TimeClock(HistoricalDate.FromCe(1, 1, 1), SimulationSpeed.Paused);
            restoredClock.RestoreState(saveData);

            Assert.That(restoredClock.CurrentDate, Is.EqualTo(clock.CurrentDate));
            Assert.That(restoredClock.CurrentSpeed, Is.EqualTo(clock.CurrentSpeed));
            Assert.That(restoredClock.TotalDaysElapsed, Is.EqualTo(clock.TotalDaysElapsed));
            Assert.That(restoredClock.DayProgress, Is.EqualTo(clock.DayProgress).Within(0.001f));
        }

        #endregion

        #region Determinism & Irregular Frame Batching

        [Test]
        public void DeterministicProgression_IdenticalTicks_ProducesIdenticalHistory()
        {
            var clockA = new TimeClock(HistoricalDate.FromBce(1250, 1, 1), SimulationSpeed.Speed1X, baseSecondsPerDay: 1.0f);
            var clockB = new TimeClock(HistoricalDate.FromBce(1250, 1, 1), SimulationSpeed.Speed1X, baseSecondsPerDay: 1.0f);

            // Both step 360 days in increments of 1.0s
            for (int i = 0; i < 360; i++)
            {
                clockA.Update(1.0f);
                clockB.Update(1.0f);
            }

            Assert.That(clockA.CurrentDate, Is.EqualTo(clockB.CurrentDate));
            Assert.That(clockA.TotalDaysElapsed, Is.EqualTo(360UL));
            Assert.That(clockB.TotalDaysElapsed, Is.EqualTo(360UL));
            Assert.That(clockA.CurrentDate.Year, Is.EqualTo(-1248)); // 1249 BCE
        }

        [Test]
        public void DeterministicProgression_IrregularFrameBatching_ResultsAreIdentical()
        {
            // CRITICAL TEST: Run the exact same simulated period through different frame batching patterns.
            // Clock A updates via 600 small frames of 0.01s (6.0 seconds total = 6 simulation days at 1x)
            var clockA = new TimeClock(HistoricalDate.FromBce(1250, 1, 1), SimulationSpeed.Speed1X, baseSecondsPerDay: 1.0f);
            for (int i = 0; i < 600; i++)
            {
                clockA.Update(0.01f);
            }

            // Clock B updates via 6 large frames of 1.0s (6.0 seconds total)
            var clockB = new TimeClock(HistoricalDate.FromBce(1250, 1, 1), SimulationSpeed.Speed1X, baseSecondsPerDay: 1.0f);
            for (int i = 0; i < 6; i++)
            {
                clockB.Update(1.0f);
            }

            // Clock C updates via irregular, erratic hitching intervals totaling 6.0s
            var clockC = new TimeClock(HistoricalDate.FromBce(1250, 1, 1), SimulationSpeed.Speed1X, baseSecondsPerDay: 1.0f);
            float[] erraticFrames = { 0.05f, 0.45f, 1.20f, 0.02f, 0.08f, 2.10f, 0.10f, 1.50f, 0.50f }; // Sum = 6.00s
            foreach (var dt in erraticFrames)
            {
                clockC.Update(dt);
            }

            // ALL THREE MUST ARRIVE AT THE EXACT SAME SIMULATION DATE AND TOTAL DAYS
            Assert.That(clockA.CurrentDate, Is.EqualTo(clockB.CurrentDate));
            Assert.That(clockB.CurrentDate, Is.EqualTo(clockC.CurrentDate));
            Assert.That(clockA.TotalDaysElapsed, Is.EqualTo(6UL));
            Assert.That(clockB.TotalDaysElapsed, Is.EqualTo(6UL));
            Assert.That(clockC.TotalDaysElapsed, Is.EqualTo(6UL));
            Assert.That(clockA.CurrentDate, Is.EqualTo(new HistoricalDate(-1249, 1, 7)));
        }

        [Test]
        public void CatchUpBacklog_NeverDiscardsSimulationTime_ProcessesOverSubsequentFrames()
        {
            // If device hitches severely (e.g. 25 seconds of delta-time arrive in 1 frame)
            // with MaxTicksPerFrame = 5, the clock must NOT discard the remaining 20 days.
            var clock = new TimeClock(HistoricalDate.FromBce(1250, 1, 1), SimulationSpeed.Speed1X, baseSecondsPerDay: 1.0f, maxTicksPerFrame: 5);

            int firstFrameTicks = clock.Update(25.0f);
            Assert.That(firstFrameTicks, Is.EqualTo(5)); // Clamped to 5 to protect frame budget
            Assert.That(clock.TotalDaysElapsed, Is.EqualTo(5UL));

            // Subsequent normal frames consume the remaining accumulated backlog without needing extra delta-time
            int secondFrameTicks = clock.Update(0.0f); // 0 extra time, but processes pending backlog
            Assert.That(secondFrameTicks, Is.EqualTo(5));
            Assert.That(clock.TotalDaysElapsed, Is.EqualTo(10UL));

            int thirdFrameTicks = clock.Update(0.0f);
            Assert.That(thirdFrameTicks, Is.EqualTo(5));
            Assert.That(clock.TotalDaysElapsed, Is.EqualTo(15UL));

            int fourthFrameTicks = clock.Update(0.0f);
            Assert.That(fourthFrameTicks, Is.EqualTo(5));
            Assert.That(clock.TotalDaysElapsed, Is.EqualTo(20UL));

            int fifthFrameTicks = clock.Update(0.0f);
            Assert.That(fifthFrameTicks, Is.EqualTo(5));
            Assert.That(clock.TotalDaysElapsed, Is.EqualTo(25UL));

            // Backlog is now fully resolved; zero simulation time lost!
            int sixthFrameTicks = clock.Update(0.0f);
            Assert.That(sixthFrameTicks, Is.EqualTo(0));
            Assert.That(clock.TotalDaysElapsed, Is.EqualTo(25UL));
            Assert.That(clock.CurrentDate, Is.EqualTo(new HistoricalDate(-1249, 1, 26)));
        }

        #endregion

        #region Boundary & Edge Case Handling

        [Test]
        public void InvalidDateHandling_ConstructorsClampGracefully()
        {
            // Month 0 or Day 0 clamped to 1
            var clampedLow = new HistoricalDate(100, 0, 0);
            Assert.That(clampedLow.Month, Is.EqualTo((byte)1));
            Assert.That(clampedLow.Day, Is.EqualTo((byte)1));

            // Month 15 clamped to 12, Day 45 clamped to 30
            var clampedHigh = new HistoricalDate(100, 15, 45);
            Assert.That(clampedHigh.Month, Is.EqualTo((byte)12));
            Assert.That(clampedHigh.Day, Is.EqualTo((byte)30));

            // Invalid BCE year throws ArgumentOutOfRangeException
            Assert.Throws<ArgumentOutOfRangeException>(() => HistoricalDate.FromBce(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => HistoricalDate.FromBce(-5));
            Assert.Throws<ArgumentOutOfRangeException>(() => HistoricalDate.FromCe(0));
        }

        [Test]
        public void LargeDateBoundaries_ZeroAndNegativeYears_BehaveDeterministically()
        {
            // Year -5000 (approx 5001 BCE)
            var ancientDate = new HistoricalDate(-5000, 1, 1);
            Assert.That(ancientDate.IsBce, Is.True);
            Assert.That(ancientDate.BceYear, Is.EqualTo(5001));

            var advanced = ancientDate.AddDays(360 * 5000); // Add 5000 years
            Assert.That(advanced.Year, Is.EqualTo(0));      // 1 BCE
            Assert.That(advanced.BceYear, Is.EqualTo(1));
        }

        [Test]
        public void CalendarAbstraction_StandardHistoricalCalendar_MethodsMatchContract()
        {
            var calendar = StandardHistoricalCalendar.Instance;
            Assert.That(calendar.MonthsPerYear, Is.EqualTo(12));
            Assert.That(calendar.DaysInYear(100), Is.EqualTo(360));
            Assert.That(calendar.DaysPerMonth(100, 2), Is.EqualTo(30));

            var dateA = HistoricalDate.FromBce(1250, 1, 1);
            var dateB = calendar.AddDays(dateA, 45);
            Assert.That(dateB.Month, Is.EqualTo((byte)2));
            Assert.That(dateB.Day, Is.EqualTo((byte)16));
            Assert.That(calendar.DaysBetween(dateA, dateB), Is.EqualTo(45));
            Assert.That(calendar.IsValidDate(100, 12, 30), Is.True);
            Assert.That(calendar.IsValidDate(100, 13, 1), Is.False);
        }

        #endregion
    }
}
