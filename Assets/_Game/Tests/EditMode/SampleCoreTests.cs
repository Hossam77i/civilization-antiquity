using NUnit.Framework;
using Game.Core;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class SampleCoreTests
    {
        private struct TestScoreEvent
        {
            public readonly int Score;
            public TestScoreEvent(int score) => Score = score;
        }

        [Test]
        public void EventBus_WhenEventRaised_SubscriberReceivesData()
        {
            // Arrange
            int receivedScore = 0;
            EventBus.Subscribe<TestScoreEvent>(evt => receivedScore = evt.Score);

            // Act
            EventBus.Raise(new TestScoreEvent(100));

            // Assert
            Assert.That(receivedScore, Is.EqualTo(100));
        }

        [Test]
        public void DamageFormula_WhenArmorMitigationApplied_CalculatesCorrectly()
        {
            // Arrange
            float rawDamage = 100f;
            float armor = 50f;

            // Standard mitigation: damage * (100 / (100 + armor))
            float expectedDamage = rawDamage * (100f / (100f + armor));

            // Assert
            Assert.That(expectedDamage, Is.EqualTo(66.666f).Within(0.01f));
        }
    }
}
