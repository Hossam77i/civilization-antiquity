using System;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Core.Random;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class DeterministicRandomTests
    {
        private const ulong TestSeedA = 0x8A5C1B23F4E9D012UL;
        private const ulong TestSeedB = 0x123456789ABCDEF0UL;

        #region Core Determinism & Seeding

        [Test]
        public void SameSeed_ProducesIdenticalSequence()
        {
            var rng1 = new DeterministicRandom(RandomStreamId.Warfare, TestSeedA);
            var rng2 = new DeterministicRandom(RandomStreamId.Warfare, TestSeedA);

            for (int i = 0; i < 500; i++)
            {
                Assert.That(rng1.NextUInt64(), Is.EqualTo(rng2.NextUInt64()));
            }
        }

        [Test]
        public void DifferentSeeds_ProduceDivergentSequences()
        {
            var rng1 = new DeterministicRandom(RandomStreamId.Warfare, TestSeedA);
            var rng2 = new DeterministicRandom(RandomStreamId.Warfare, TestSeedB);

            int matchCount = 0;
            for (int i = 0; i < 100; i++)
            {
                if (rng1.NextUInt64() == rng2.NextUInt64())
                    matchCount++;
            }

            Assert.That(matchCount, Is.LessThan(5), "Different seeds should produce highly divergent sequences.");
        }

        [Test]
        public void SameRootSeed_ProducesIdenticalStreamInitialization()
        {
            var provider1 = new RandomStreamProvider(TestSeedA);
            var provider2 = new RandomStreamProvider(TestSeedA);

            foreach (RandomStreamId id in Enum.GetValues(typeof(RandomStreamId)))
            {
                var s1 = provider1.GetStream(id);
                var s2 = provider2.GetStream(id);

                Assert.That(s1.State.State0, Is.EqualTo(s2.State.State0));
                Assert.That(s1.State.State1, Is.EqualTo(s2.State.State1));
                Assert.That(s1.InvocationCount, Is.EqualTo(0UL));
            }
        }

        #endregion

        #region Stream Independence (CRITICAL INVARIANT)

        [Test]
        public void StreamIndependence_WarfareConsumption_DoesNotAlterClimate()
        {
            // Scenario A: Generate 100 Warfare, then 100 Climate
            var providerA = new RandomStreamProvider(TestSeedA);
            var warfareA = providerA.Warfare;
            var climateA = providerA.Climate;

            for (int i = 0; i < 100; i++) warfareA.NextUInt64();

            ulong[] climateResultsA = new ulong[100];
            for (int i = 0; i < 100; i++) climateResultsA[i] = climateA.NextUInt64();

            // Scenario B: Generate 500 Warfare, then 100 Climate
            var providerB = new RandomStreamProvider(TestSeedA);
            var warfareB = providerB.Warfare;
            var climateB = providerB.Climate;

            for (int i = 0; i < 500; i++) warfareB.NextUInt64();

            ulong[] climateResultsB = new ulong[100];
            for (int i = 0; i < 100; i++) climateResultsB[i] = climateB.NextUInt64();

            // Climate stream results MUST be 100% bit-exact identical between A and B
            for (int i = 0; i < 100; i++)
            {
                Assert.That(climateResultsB[i], Is.EqualTo(climateResultsA[i]), $"Mismatch at index {i}");
            }
        }

        [Test]
        public void StreamIndependence_ClimateConsumption_DoesNotAlterWarfare()
        {
            var providerA = new RandomStreamProvider(TestSeedA);
            var providerB = new RandomStreamProvider(TestSeedA);

            // Provider B consumes 1000 Climate numbers before Warfare runs
            for (int i = 0; i < 1000; i++) providerB.Climate.NextUInt64();

            // Warfare on both providers should generate identical sequences
            for (int i = 0; i < 100; i++)
            {
                Assert.That(providerB.Warfare.NextUInt64(), Is.EqualTo(providerA.Warfare.NextUInt64()));
            }
        }

        [Test]
        public void AllStreams_HaveUncorrelatedInitialStates()
        {
            var provider = new RandomStreamProvider(TestSeedA);
            var seenStates = new HashSet<ulong>();

            foreach (RandomStreamId id in Enum.GetValues(typeof(RandomStreamId)))
            {
                var stream = provider.GetStream(id);
                Assert.That(seenStates.Add(stream.State.State0), Is.True, $"Duplicate State0 detected for stream {id}");
            }
        }

        #endregion

        #region Serialization & Save/Load Determinism

        [Test]
        public void SaveLoad_SequenceContinuation_MatchesUninterruptedStream()
        {
            // Generator 1 runs 200 values uninterrupted
            var rngUninterrupted = new DeterministicRandom(RandomStreamId.Economy, TestSeedA);
            ulong[] expected = new ulong[200];
            for (int i = 0; i < 200; i++) expected[i] = rngUninterrupted.NextUInt64();

            // Generator 2 runs 100 values, saves state, restores, and runs remaining 100
            var rngRestored = new DeterministicRandom(RandomStreamId.Economy, TestSeedA);
            ulong[] actual = new ulong[200];
            for (int i = 0; i < 100; i++) actual[i] = rngRestored.NextUInt64();

            var savedState = rngRestored.State;
            Assert.That(savedState.InvocationCount, Is.EqualTo(100UL));

            var reloadedRng = new DeterministicRandom(RandomStreamId.Economy, savedState);
            for (int i = 100; i < 200; i++) actual[i] = reloadedRng.NextUInt64();

            // All 200 values must match
            for (int i = 0; i < 200; i++)
            {
                Assert.That(actual[i], Is.EqualTo(expected[i]), $"Mismatch at index {i}");
            }
        }

        [Test]
        public void FullSystem_SaveData_RoundTrip_RestoresAllStreams()
        {
            var provider = new RandomStreamProvider(TestSeedA);

            // Stagger consumption across streams
            for (int i = 0; i < 10; i++) provider.WorldGen.NextUInt64();
            for (int i = 0; i < 25; i++) provider.Climate.NextUInt64();
            for (int i = 0; i < 50; i++) provider.Warfare.NextUInt64();

            var saveData = provider.SaveState();
            Assert.That(saveData.Version, Is.EqualTo(1));
            Assert.That(saveData.RootSeed, Is.EqualTo(TestSeedA));

            var newProvider = new RandomStreamProvider(TestSeedB);
            newProvider.RestoreState(saveData);

            Assert.That(newProvider.RootSeed, Is.EqualTo(TestSeedA));
            Assert.That(newProvider.WorldGen.InvocationCount, Is.EqualTo(10UL));
            Assert.That(newProvider.Climate.InvocationCount, Is.EqualTo(25UL));
            Assert.That(newProvider.Warfare.InvocationCount, Is.EqualTo(50UL));

            // Continue generation and verify parity
            Assert.That(newProvider.Warfare.NextUInt64(), Is.EqualTo(provider.Warfare.NextUInt64()));
        }

        #endregion

        #region Numerical Ranges & Primitives

        [Test]
        public void IntegerRange_AdheresStrictlyToMinInclusive_MaxExclusive()
        {
            var rng = new DeterministicRandom(RandomStreamId.Population, TestSeedA);

            int min = 10;
            int max = 25;

            for (int i = 0; i < 1000; i++)
            {
                int val = rng.NextInt(min, max);
                Assert.That(val, Is.GreaterThanOrEqualTo(min));
                Assert.That(val, Is.LessThan(max));
            }

            // Min >= Max returns Min
            Assert.That(rng.NextInt(20, 20), Is.EqualTo(20));
            Assert.That(rng.NextInt(30, 20), Is.EqualTo(30));
        }

        [Test]
        public void FloatRange_AdheresStrictlyToZeroInclusive_OneExclusive()
        {
            var rng = new DeterministicRandom(RandomStreamId.Diplomacy, TestSeedA);

            for (int i = 0; i < 1000; i++)
            {
                float val = rng.NextFloat();
                Assert.That(val, Is.GreaterThanOrEqualTo(0.0f));
                Assert.That(val, Is.LessThan(1.0f));
            }
        }

        [Test]
        public void DoubleRange_AdheresStrictlyToZeroInclusive_OneExclusive()
        {
            var rng = new DeterministicRandom(RandomStreamId.Diplomacy, TestSeedA);

            for (int i = 0; i < 1000; i++)
            {
                double val = rng.NextDouble();
                Assert.That(val, Is.GreaterThanOrEqualTo(0.0));
                Assert.That(val, Is.LessThan(1.0));
            }
        }

        [Test]
        public void BooleanGeneration_And_RollChance_BehaveDeterministically()
        {
            var rng = new DeterministicRandom(RandomStreamId.Events, TestSeedA);

            Assert.That(rng.RollChance(0.0f), Is.False);
            Assert.That(rng.RollChance(1.0f), Is.True);
            Assert.That(rng.RollChance(-0.5f), Is.False);
            Assert.That(rng.RollChance(1.5f), Is.True);

            // Boolean sequence reproducibility
            var rng2 = new DeterministicRandom(RandomStreamId.Events, TestSeedA);
            for (int i = 0; i < 50; i++)
            {
                Assert.That(rng2.NextBool(0.7f), Is.EqualTo(rng.NextBool(0.7f)));
            }
        }

        #endregion

        #region Geometry & Vector Sampling

        [Test]
        public void UnitVector2D_LengthIsAlwaysApproximatelyOne()
        {
            var rng = new DeterministicRandom(RandomStreamId.WorldGeneration, TestSeedA);

            for (int i = 0; i < 100; i++)
            {
                rng.NextUnitVector2D(out float x, out float y);
                float sqrMag = (x * x) + (y * y);
                Assert.That(sqrMag, Is.EqualTo(1.0f).Within(0.001f));
            }
        }

        [Test]
        public void UnitVector3D_LengthIsAlwaysApproximatelyOne()
        {
            var rng = new DeterministicRandom(RandomStreamId.WorldGeneration, TestSeedA);

            for (int i = 0; i < 100; i++)
            {
                rng.NextUnitVector3D(out float x, out float y, out float z);
                float sqrMag = (x * x) + (y * y) + (z * z);
                Assert.That(sqrMag, Is.EqualTo(1.0f).Within(0.001f));
            }
        }

        #endregion

        #region Weighted Selection & Edge Cases

        [Test]
        public void WeightedSelection_ValidWeights_SelectsProperIndices()
        {
            var rng = new DeterministicRandom(RandomStreamId.Economy, TestSeedA);
            float[] weights = { 10f, 30f, 60f }; // Indices 0, 1, 2

            for (int i = 0; i < 100; i++)
            {
                int selected = rng.ChooseWeightedIndex(weights);
                Assert.That(selected, Is.InRange(0, 2));
            }
        }

        [Test]
        public void WeightedSelection_ZeroAndNegativeWeights_HandledGracefully()
        {
            var rng = new DeterministicRandom(RandomStreamId.Economy, TestSeedA);

            // All zeroes returns -1
            float[] allZero = { 0f, 0f, 0f };
            Assert.That(rng.ChooseWeightedIndex(allZero), Is.EqualTo(-1));

            // Empty returns -1
            Assert.That(rng.ChooseWeightedIndex(Array.Empty<float>()), Is.EqualTo(-1));

            // Negative weights ignored; only positive weight selected
            float[] negativeAndOnePositive = { -5f, 0f, 10f, -2f };
            for (int i = 0; i < 20; i++)
            {
                Assert.That(rng.ChooseWeightedIndex(negativeAndOnePositive), Is.EqualTo(2));
            }
        }

        #endregion

        #region Scale, Period & Statistical Sanity Checks

        [Test]
        public void HighVolumeGeneration_100kValues_RunsWithoutDegradation()
        {
            var rng = new DeterministicRandom(RandomStreamId.Warfare, TestSeedA);

            ulong sum = 0;
            for (int i = 0; i < 100_000; i++)
            {
                sum ^= rng.NextUInt64();
            }

            Assert.That(rng.InvocationCount, Is.EqualTo(100_000UL));
            Assert.That(sum, Is.Not.EqualTo(0UL));
        }

        [Test]
        public void StatisticalSanity_MeanOfNextFloat_IsNearHalf()
        {
            var rng = new DeterministicRandom(RandomStreamId.Characters, TestSeedA);

            double sum = 0;
            const int sampleCount = 20_000;
            for (int i = 0; i < sampleCount; i++)
            {
                sum += rng.NextFloat();
            }

            double mean = sum / sampleCount;
            // Mean of uniform [0, 1) is 0.50. Expect within +/- 0.02
            Assert.That(mean, Is.EqualTo(0.50).Within(0.02));
        }

        [Test]
        public void StatisticalSanity_WeightedSelection_ReflectsProportions()
        {
            var rng = new DeterministicRandom(RandomStreamId.Economy, TestSeedA);
            float[] weights = { 80f, 20f }; // 80% index 0, 20% index 1

            int count0 = 0;
            const int totalRolls = 10_000;
            for (int i = 0; i < totalRolls; i++)
            {
                if (rng.ChooseWeightedIndex(weights) == 0)
                    count0++;
            }

            double ratio0 = (double)count0 / totalRolls;
            // Expect approximately 0.80 within +/- 0.03
            Assert.That(ratio0, Is.EqualTo(0.80).Within(0.03));
        }

        #endregion
    }
}
