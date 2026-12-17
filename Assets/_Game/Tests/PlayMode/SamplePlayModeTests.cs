using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.PlayMode
{
    [TestFixture]
    public sealed class SamplePlayModeTests
    {
        private GameObject _testObject;

        [SetUp]
        public void SetUp()
        {
            _testObject = new GameObject("PlayMode_TestEntity");
        }

        [TearDown]
        public void TearDown()
        {
            if (_testObject != null)
            {
                Object.DestroyImmediate(_testObject);
            }
        }

        [UnityTest]
        public IEnumerator GameObject_TransformMovement_UpdatesPositionOverFrame()
        {
            // Arrange
            _testObject.transform.position = Vector3.zero;

            // Act
            _testObject.transform.position += Vector3.forward * 5f;
            yield return null; // Wait for one frame cycle

            // Assert
            Assert.That(_testObject.transform.position, Is.EqualTo(new Vector3(0f, 0f, 5f)));
        }
    }
}
